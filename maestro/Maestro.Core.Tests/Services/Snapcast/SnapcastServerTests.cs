using Maestro.Core.Models;
using Maestro.Core.Services.Snapcast;
using Maestro.Core.Services.Snapcast.Messages;
using Moq.AutoMock;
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
