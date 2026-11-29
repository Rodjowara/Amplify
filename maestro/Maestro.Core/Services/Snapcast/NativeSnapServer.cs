using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading.Channels;
using Maestro.Core.Errors;
using Maestro.Core.Models;

namespace Maestro.Core.Services.Snapcast;

/// <summary>
/// Snapcast server for the official snapclient and the amp's snapcast-client. Every client that
/// sent Hello gets the same timestamped chunks; a client that joins late starts at the next chunk.
/// </summary>
public sealed class NativeSnapServer(SnapcastStreamOptions stream) : IAsyncDisposable
{
    private const int BitsPerByte = 8;
    private const int BufferMs = 1000;
    private const int MaxVolume = 100;
    private const int MaxQueuedMessages = 50;
    private const int StatsIntervalChunks = 500;
    private static readonly TimeSpan Lead = TimeSpan.FromMilliseconds(150);

    private readonly StreamTimeline _timeline = new(stream.SampleRate, Lead);
    private readonly ConcurrentDictionary<Client, bool> _listeningClients = new();
    private readonly CancellationTokenSource _shutdown = new();
    private readonly int _bytesPerFrame = stream.Channels * stream.BitDepth / BitsPerByte;
    private TcpListener? _listener;
    private Task _acceptLoop = Task.CompletedTask;
    private long _chunksSent;

    public int Port => ((IPEndPoint)_listener!.LocalEndpoint).Port;

    public void Start()
    {
        _listener = new TcpListener(IPAddress.Any, stream.Port);
        try
        {
            _listener.Start();
        }
        catch (SocketException exception)
        {
            throw new MaestroException(ErrorCode.SnapserverStartFailed, new { message = exception.Message }, exception);
        }
        _acceptLoop = AcceptLoopAsync(_shutdown.Token);
    }

    /// <summary>
    /// Stamps <paramref name="pcm"/>, waits until it is <see cref="Lead"/> ahead of real time and
    /// queues it to every client. Awaiting it paces the caller at real-time speed.
    /// </summary>
    public async Task SendAsync(ReadOnlyMemory<byte> pcm, CancellationToken ct)
    {
        var timestamp = _timeline.Stamp(StreamTimeline.NowMicroseconds(), pcm.Length / _bytesPerFrame);
        var wait = TimeSpan.FromMicroseconds(timestamp - Lead.TotalMicroseconds - StreamTimeline.NowMicroseconds());
        if (wait > TimeSpan.Zero)
            await Task.Delay(wait, ct);

        var chunk = SnapMessages.WireChunk(timestamp, pcm.Span);
        foreach (var client in _listeningClients.Keys)
        {
            if (!client.Queue.Writer.TryWrite(chunk))
            {
                Trace.WriteLine($"snapserver: dropping {client.Name}, more than {MaxQueuedMessages} messages behind");
                client.Close();
            }
        }

        if (++_chunksSent % StatsIntervalChunks == 0)
            LogStats();
    }

    public async ValueTask DisposeAsync()
    {
        _shutdown.Cancel();
        _listener?.Stop();
        await _acceptLoop;
        foreach (var client in _listeningClients.Keys)
            client.Close();
        _shutdown.Dispose();
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient tcp;
            try
            {
                tcp = await _listener!.AcceptTcpClientAsync(ct);
            }
            catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }
            _ = ServeAsync(new Client(tcp), ct);
        }
    }

    private async Task ServeAsync(Client client, CancellationToken ct)
    {
        Trace.WriteLine($"snapserver: {client.Name} connected");
        var writeLoop = WriteLoopAsync(client);
        try
        {
            await ReadLoopAsync(client, ct);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException or ObjectDisposedException or EndOfStreamException or System.Text.Json.JsonException)
        {
        }
        finally
        {
            _listeningClients.TryRemove(client, out _);
            client.Close();
            await writeLoop;
            client.Tcp.Dispose();
            Trace.WriteLine($"snapserver: {client.Name} disconnected");
        }
    }

    private async Task ReadLoopAsync(Client client, CancellationToken ct)
    {
        var network = client.Tcp.GetStream();
        var headerBytes = new byte[SnapMessages.HeaderSize];
        while (true)
        {
            await network.ReadExactlyAsync(headerBytes, ct);
            var header = SnapMessages.ReadHeader(headerBytes, StreamTimeline.NowMicroseconds());
            var payload = new byte[header.PayloadSize];
            await network.ReadExactlyAsync(payload, ct);

            switch (header.Type)
            {
                case SnapMessageType.Hello:
                    var hello = SnapMessages.ReadJson<SnapHello>(payload);
                    client.Name = $"{hello.HostName} ({hello.ID}, {client.Tcp.Client.RemoteEndPoint})";
                    Trace.WriteLine($"snapserver: hello from {client.Name}");
                    client.Queue.Writer.TryWrite(SnapMessages.ServerSettings(new SnapServerSettings(BufferMs, Latency: 0, Muted: false, MaxVolume)));
                    client.Queue.Writer.TryWrite(SnapMessages.PcmCodecHeader(stream.SampleRate, stream.BitDepth, stream.Channels));
                    _listeningClients.TryAdd(client, true);
                    break;
                case SnapMessageType.Time:
                    Interlocked.Increment(ref client.TimeRequests);
                    if (!client.Queue.Writer.TryWrite(SnapMessages.TimeReply(header)))
                        return;
                    break;
                case SnapMessageType.ClientInfo:
                    client.Info = SnapMessages.ReadJson<SnapClientInfo>(payload);
                    break;
            }
        }
    }

    private static async Task WriteLoopAsync(Client client)
    {
        try
        {
            var network = client.Tcp.GetStream();
            await foreach (var message in client.Queue.Reader.ReadAllAsync())
            {
                if (SnapMessages.IsTime(message))
                    SnapMessages.StampSent(message, StreamTimeline.NowMicroseconds());
                await network.WriteAsync(message);
            }
        }
        catch (Exception exception) when (exception is IOException or SocketException or ObjectDisposedException)
        {
            client.Close();
        }
    }

    private void LogStats()
    {
        foreach (var client in _listeningClients.Keys)
        {
            var timeRequests = Interlocked.Exchange(ref client.TimeRequests, 0);
            Trace.WriteLine($"snapserver: {client.Name} queue={client.Queue.Reader.Count} timeRequests={timeRequests} in the last {StatsIntervalChunks} chunks");
        }
    }

    private sealed class Client(TcpClient tcp)
    {
        public TcpClient Tcp { get; } = tcp;
        public Channel<byte[]> Queue { get; } = Channel.CreateBounded<byte[]>(MaxQueuedMessages);
        public string Name { get; set; } = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";
        public SnapClientInfo? Info { get; set; }
        public int TimeRequests;

        public void Close()
        {
            Queue.Writer.TryComplete();
            Tcp.Client.Close();
        }
    }
}
