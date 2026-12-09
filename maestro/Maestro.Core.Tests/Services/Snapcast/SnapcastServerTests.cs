using Maestro.Core.Models;
using Maestro.Core.Services.Snapcast;
using Maestro.Core.Services.Snapcast.Messages;
using Moq.AutoMock;
using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Net.Sockets;

namespace Maestro.Core.Tests.Services.Snapcast;

public class SnapcastServerTests
{
    private const int TimeoutMilliseconds = 5000;
    private const ushort RequestId = 9;
    private const long ClientSentMicroseconds = 1000000000;
    private const long MicrosecondsPerSecond = 1000000;
    private const int ChunkBytes = 3840;
    private const int WireChunkDataOffset = 12;
    private const int NotReadyWaitMilliseconds = 200;
    private const long ChunkMicroseconds = 20000;
    private const int PacedChunkCount = 3;
    private const int DelayToleranceMilliseconds = 1;
    private const long MaxLagMicroseconds = 500000;
    private const int StallMilliseconds = 700;



    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task Hello_RepliesWithServerSettingsAndCodecHeader()
    {
        var ct = TestContext.Current.CancellationToken;
        using var server = await CreateServerAsync(ct);
        using var client = await ConnectAsync(server, ct);
        var network = client.GetStream();

        await network.WriteAsync(CreateHelloHeader(RequestId), ct);

        var (settings, _) = await ReadMessageAsync(network, ct);
        var (codec, _) = await ReadMessageAsync(network, ct);

        Assert.Equal(MessageType.ServerSettings, settings.Type);
        Assert.Equal(RequestId, settings.RefersTo);
        Assert.Equal(MessageType.CodecHeader, codec.Type);
    }

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task TimeRequest_RepliesWithLatency()
    {
        var ct = TestContext.Current.CancellationToken;
        using var server = await CreateServerAsync(ct);
        using var client = await ConnectAsync(server, ct);
        var network = client.GetStream();

        var request = new TimeMessage { Id = RequestId };
        await network.WriteAsync(request.ToBytes(ClientSentMicroseconds), ct);

        var (reply, payload) = await ReadMessageAsync(network, ct);
        var latency = BitConverter.ToInt32(payload, 0) * MicrosecondsPerSecond + BitConverter.ToInt32(payload, 4);

        Assert.Equal(MessageType.Time, reply.Type);
        Assert.Equal(RequestId, reply.RefersTo);
        Assert.Equal(reply.ReceivedMicroseconds - ClientSentMicroseconds, latency);
    }

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task SendAsync_OnlyReadyClients_ReceiveChunk()
    {
        var ct = TestContext.Current.CancellationToken;
        using var server = await CreateServerAsync(ct);
        using var ready = await ConnectAsync(server, ct);
        using var notReady = await ConnectAsync(server, ct);
        var readyNetwork = ready.GetStream();

        await readyNetwork.WriteAsync(CreateHelloHeader(RequestId), ct);
        await readyNetwork.WriteAsync(new TimeMessage { Id = RequestId }.ToBytes(), ct);
        await ReadMessageAsync(readyNetwork, ct);
        await ReadMessageAsync(readyNetwork, ct);
        await ReadMessageAsync(readyNetwork, ct);

        var pcm = Enumerable.Range(0, ChunkBytes).Select(x => (byte)x).ToArray();
        await server.SendAsync(new MemoryStream(pcm), ct);

        var (chunk, payload) = await ReadMessageAsync(readyNetwork, ct);
        await Task.Delay(NotReadyWaitMilliseconds, ct);

        Assert.Equal(MessageType.WireChunk, chunk.Type);
        Assert.Equal(pcm, payload[WireChunkDataOffset..]);
        Assert.Equal(0, notReady.Available);
    }

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task SendAsync_PacesChunks_OnServerClock()
    {
        var ct = TestContext.Current.CancellationToken;
        using var server = await CreateServerAsync(ct);
        using var client = await ConnectReadyAsync(server, ct);
        var network = client.GetStream();

        var stopwatch = Stopwatch.StartNew();
        await server.SendAsync(new MemoryStream(new byte[ChunkBytes * PacedChunkCount]), ct);
        stopwatch.Stop();

        var timestamps = new List<long>();
        for (var i = 0; i < PacedChunkCount; i++)
        {
            var (_, payload) = await ReadMessageAsync(network, ct);
            timestamps.Add(ReadTimestamp(payload));
        }

        Assert.All(timestamps.Zip(timestamps.Skip(1)), pair => Assert.Equal(ChunkMicroseconds, pair.Second - pair.First));
        Assert.True(stopwatch.Elapsed >= TimeSpan.FromMicroseconds((PacedChunkCount - 1) * ChunkMicroseconds) - TimeSpan.FromMilliseconds(DelayToleranceMilliseconds));
    }

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task SendAsync_AfterStall_ResetsTimestampToNow()
    {
        var ct = TestContext.Current.CancellationToken;
        using var server = await CreateServerAsync(ct);
        using var client = await ConnectReadyAsync(server, ct);
        var network = client.GetStream();

        using var writer = new AnonymousPipeServerStream(PipeDirection.Out);
        using var reader = new AnonymousPipeClientStream(PipeDirection.In, writer.ClientSafePipeHandle);
        var sending = Task.Run(() => server.SendAsync(reader, ct), ct);

        await writer.WriteAsync(new byte[ChunkBytes], ct);
        await Task.Delay(StallMilliseconds, ct);
        await writer.WriteAsync(new byte[ChunkBytes], ct);
        writer.Dispose();
        await sending;

        var (_, first) = await ReadMessageAsync(network, ct);
        var (_, second) = await ReadMessageAsync(network, ct);

        Assert.True(ReadTimestamp(second) - ReadTimestamp(first) > MaxLagMicroseconds);
    }

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task Flush_OnlyReadyClients_ReceiveCodecHeader()
    {
        var ct = TestContext.Current.CancellationToken;
        using var server = await CreateServerAsync(ct);
        using var ready = await ConnectReadyAsync(server, ct);
        using var notReady = await ConnectAsync(server, ct);
        var readyNetwork = ready.GetStream();

        server.Flush();

        var (header, _) = await ReadMessageAsync(readyNetwork, ct);
        await Task.Delay(NotReadyWaitMilliseconds, ct);

        Assert.Equal(MessageType.CodecHeader, header.Type);
        Assert.Equal(0, notReady.Available);
    }

    private static async Task<SnapcastServer> CreateServerAsync(CancellationToken ct)
    {
        var mocker = new AutoMocker();
        mocker.Use(new SnapcastOptions { Port = 0 });

        var server = mocker.CreateInstance<SnapcastServer>();
        await server.StartAsync(ct);

        return server;
    }

    private static async Task<TcpClient> ConnectAsync(SnapcastServer server, CancellationToken ct)
    {
        var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, server.Port, ct);

        return client;
    }

    private static async Task<TcpClient> ConnectReadyAsync(SnapcastServer server, CancellationToken ct)
    {
        var client = await ConnectAsync(server, ct);
        var network = client.GetStream();

        await network.WriteAsync(CreateHelloHeader(RequestId), ct);
        await network.WriteAsync(new TimeMessage { Id = RequestId }.ToBytes(), ct);
        await ReadMessageAsync(network, ct);
        await ReadMessageAsync(network, ct);
        await ReadMessageAsync(network, ct);

        return client;
    }

    private static long ReadTimestamp(byte[] wireChunkPayload) =>
        BitConverter.ToInt32(wireChunkPayload, 0) * MicrosecondsPerSecond + BitConverter.ToInt32(wireChunkPayload, 4);

    private static byte[] CreateHelloHeader(ushort id)
    {
        var bytes = new byte[SnapcastHeader.Length];
        using var writer = new BinaryWriter(new MemoryStream(bytes));

        writer.Write((ushort)MessageType.Hello);
        writer.Write(id);

        return bytes;
    }

    private static async Task<(SnapcastHeader Header, byte[] Payload)> ReadMessageAsync(NetworkStream network, CancellationToken ct)
    {
        var headerBytes = new byte[SnapcastHeader.Length];
        await network.ReadExactlyAsync(headerBytes, ct);

        using var reader = new BinaryReader(new MemoryStream(headerBytes));
        var header = SnapcastHeader.Read(reader);

        var payload = new byte[header.Size];
        await network.ReadExactlyAsync(payload, ct);

        return (header, payload);
    }
}
