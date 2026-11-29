using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Maestro.Core.Errors;
using Maestro.Core.Models;
using Maestro.Core.Services.Playback;
using Maestro.Core.Services.Snapcast;

namespace Maestro.Core.Tests.Services.Playback;

public class LocalFileSourceTests : IDisposable
{
    private const int IntegrationTimeoutMilliseconds = 10_000;
    private const int TestAudioSeconds = 5;
    private const long MicrosecondsPerSecond = 1_000_000;
    private static readonly TimeSpan PauseDuration = TimeSpan.FromMilliseconds(500);
    private static readonly SnapcastStreamOptions Stream = new(Port: 0);

    private readonly string _audioPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.wav");

    public void Dispose() => File.Delete(_audioPath);

    [Fact]
    public async Task PlayAsync_NonFileUri_ThrowsArgumentException()
    {
        await using var server = StartServer();
        await using var source = new LocalFileSource(Stream, server);
        var track = new Track("id", "title", new Uri("spotify:track:123"));

        await Assert.ThrowsAsync<ArgumentException>(() => source.PlayAsync(track, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PlayAsync_MissingFile_ThrowsFileNotFound()
    {
        await using var server = StartServer();
        await using var source = new LocalFileSource(Stream, server);

        var exception = await Assert.ThrowsAsync<MaestroException>(() => source.PlayAsync(Track.FromFile(_audioPath), TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCode.FileNotFound, exception.Code);
    }

    [Fact]
    public async Task PauseAndResume_NothingPlaying_DoNothing()
    {
        await using var server = StartServer();
        await using var source = new LocalFileSource(Stream, server);

        await source.PauseAsync(TestContext.Current.CancellationToken);
        await source.ResumeAsync(TestContext.Current.CancellationToken);
    }

    [Fact(Timeout = IntegrationTimeoutMilliseconds)]
    public async Task PlayPauseResume_StreamsChunksToClients()
    {
        await GenerateTestAudioAsync();
        await using var server = StartServer();
        using var client = await ConnectClientAsync(server.Port);
        await using var source = new LocalFileSource(Stream, server);

        await source.PlayAsync(Track.FromFile(_audioPath), TestContext.Current.CancellationToken);
        var beforePause = await ReadWireChunkTimestampAsync(client);

        await source.PauseAsync(TestContext.Current.CancellationToken);
        await Task.Delay(PauseDuration, TestContext.Current.CancellationToken);
        await source.ResumeAsync(TestContext.Current.CancellationToken);

        var timestamp = beforePause;
        while (timestamp - beforePause < PauseDuration.TotalMicroseconds)
            timestamp = await ReadWireChunkTimestampAsync(client);
    }

    private static NativeSnapServer StartServer()
    {
        var server = new NativeSnapServer(Stream);
        server.Start();
        return server;
    }

    private static async Task<NetworkStream> ConnectClientAsync(int port)
    {
        var tcp = new TcpClient();
        await tcp.ConnectAsync(IPAddress.Loopback, port, TestContext.Current.CancellationToken);
        var json = Encoding.UTF8.GetBytes("""{"ID":"test","HostName":"test","ClientName":"test"}""");
        var hello = new byte[SnapMessages.HeaderSize];
        hello[0] = (byte)SnapMessageType.Hello;
        BitConverter.GetBytes((uint)(sizeof(uint) + json.Length)).CopyTo(hello, SnapMessages.HeaderSize - sizeof(uint));
        var network = tcp.GetStream();
        await network.WriteAsync(hello.Concat(BitConverter.GetBytes((uint)json.Length)).Concat(json).ToArray(), TestContext.Current.CancellationToken);
        return network;
    }

    private static async Task<long> ReadWireChunkTimestampAsync(NetworkStream network)
    {
        var header = new byte[SnapMessages.HeaderSize];
        while (true)
        {
            await network.ReadExactlyAsync(header, TestContext.Current.CancellationToken);
            var parsed = SnapMessages.ReadHeader(header, receivedMicroseconds: 0);
            var payload = new byte[parsed.PayloadSize];
            await network.ReadExactlyAsync(payload, TestContext.Current.CancellationToken);
            if (parsed.Type == SnapMessageType.WireChunk)
                return BitConverter.ToInt32(payload) * MicrosecondsPerSecond + BitConverter.ToInt32(payload, sizeof(int));
        }
    }

    private async Task GenerateTestAudioAsync()
    {
        var info = new ProcessStartInfo("ffmpeg");
        foreach (var arg in new[] { "-loglevel", "error", "-f", "lavfi", "-i", $"sine=duration={TestAudioSeconds}", _audioPath })
            info.ArgumentList.Add(arg);
        using var ffmpeg = Process.Start(info)!;
        await ffmpeg.WaitForExitAsync();
        Assert.Equal(0, ffmpeg.ExitCode);
    }
}