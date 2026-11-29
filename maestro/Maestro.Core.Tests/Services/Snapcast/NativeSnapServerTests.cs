using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Maestro.Core.Models;
using Maestro.Core.Services.Snapcast;

namespace Maestro.Core.Tests.Services.Snapcast;

public class NativeSnapServerTests
{
    private const int TimeoutMilliseconds = 10_000;
    private const int ChunkBytes = 3840;
    private const ushort TimeRequestId = 9;
    private const long ClientSentMicroseconds = 1_000_000;
    private const long MicrosecondsPerSecond = 1_000_000;
    private const int IdOffset = 2;
    private const int SentOffset = 6;
    private const int ReceivedOffset = 14;
    private const int SizeOffset = 22;

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task TwoClients_AfterHandshake_ReceiveTheSameChunk()
    {
        await using var server = StartServer();
        using var first = await TestClient.ConnectAndHandshakeAsync(server.Port);
        using var second = await TestClient.ConnectAndHandshakeAsync(server.Port);
        var pcm = Enumerable.Range(0, ChunkBytes).Select(index => (byte)index).ToArray();

        await server.SendAsync(pcm, TestContext.Current.CancellationToken);

        var (firstHeader, firstPayload) = await first.ReadAsync();
        var (secondHeader, secondPayload) = await second.ReadAsync();
        Assert.Equal(SnapMessageType.WireChunk, TypeOf(firstHeader));
        Assert.Equal(SnapMessageType.WireChunk, TypeOf(secondHeader));
        Assert.Equal(firstPayload, secondPayload);
        Assert.Equal(pcm, firstPayload[(sizeof(long) + sizeof(uint))..]);
    }

    [Fact(Timeout = TimeoutMilliseconds)]
    public async Task TimeRequest_RepliesWithClientToServerLatency()
    {
        await using var server = StartServer();
        using var client = await TestClient.ConnectAsync(server.Port, TestContext.Current.CancellationToken);

        var (header, payload) = await client.RequestTimeAsync();

        var replyHeader = SnapMessages.ReadHeader(header, receivedMicroseconds: 0);
        var receivedMicroseconds = ReadTimeval(header.AsSpan(ReceivedOffset));
        Assert.Equal(TimeRequestId, replyHeader.RefersTo);
        Assert.Equal(receivedMicroseconds - ClientSentMicroseconds, ReadTimeval(payload));
        Assert.True(replyHeader.SentMicroseconds >= receivedMicroseconds);
    }

    private static NativeSnapServer StartServer()
    {
        var server = new NativeSnapServer(new SnapcastStreamOptions(Port: 0));
        server.Start();
        return server;
    }

    private static SnapMessageType TypeOf(byte[] header) => SnapMessages.ReadHeader(header, receivedMicroseconds: 0).Type;

    private static long ReadTimeval(ReadOnlySpan<byte> bytes) =>
        BinaryPrimitives.ReadInt32LittleEndian(bytes) * MicrosecondsPerSecond + BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);

    private sealed class TestClient(TcpClient tcp) : IDisposable
    {
        private readonly NetworkStream _network = tcp.GetStream();

        public static async Task<TestClient> ConnectAsync(int port, CancellationToken ct)
        {
            var tcp = new TcpClient();
            await tcp.ConnectAsync(IPAddress.Loopback, port, ct);
            return new TestClient(tcp);
        }

        /// <summary>
        /// Sends Hello and then a Time request. The server handles messages in order, so once the
        /// Time reply arrives the client is registered for chunks.
        /// </summary>
        public static async Task<TestClient> ConnectAndHandshakeAsync(int port)
        {
            var client = await ConnectAsync(port, TestContext.Current.CancellationToken);
            var json = Encoding.UTF8.GetBytes("""{"ID":"test","HostName":"test","ClientName":"test"}""");
            await client.WriteAsync(SnapMessageType.Hello, 0, BitConverter.GetBytes((uint)json.Length).Concat(json).ToArray());

            Assert.Equal(SnapMessageType.ServerSettings, TypeOf((await client.ReadAsync()).Header));
            Assert.Equal(SnapMessageType.CodecHeader, TypeOf((await client.ReadAsync()).Header));
            await client.RequestTimeAsync();
            return client;
        }

        public async Task<(byte[] Header, byte[] Payload)> RequestTimeAsync()
        {
            await WriteAsync(SnapMessageType.Time, TimeRequestId, new byte[sizeof(long)]);
            var reply = await ReadAsync();
            Assert.Equal(SnapMessageType.Time, TypeOf(reply.Header));
            return reply;
        }

        public async Task<(byte[] Header, byte[] Payload)> ReadAsync()
        {
            var header = new byte[SnapMessages.HeaderSize];
            await _network.ReadExactlyAsync(header, TestContext.Current.CancellationToken);
            var payload = new byte[SnapMessages.ReadHeader(header, receivedMicroseconds: 0).PayloadSize];
            await _network.ReadExactlyAsync(payload, TestContext.Current.CancellationToken);
            return (header, payload);
        }

        private async Task WriteAsync(SnapMessageType type, ushort id, byte[] payload)
        {
            var header = new byte[SnapMessages.HeaderSize];
            BinaryPrimitives.WriteUInt16LittleEndian(header, (ushort)type);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(IdOffset), id);
            BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(SentOffset), (int)(ClientSentMicroseconds / MicrosecondsPerSecond));
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(SizeOffset), (uint)payload.Length);
            await _network.WriteAsync(header.Concat(payload).ToArray(), TestContext.Current.CancellationToken);
        }

        public void Dispose() => tcp.Dispose();
    }
}
