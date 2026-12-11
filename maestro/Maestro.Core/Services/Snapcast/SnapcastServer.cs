using Maestro.Core.Errors;
using Maestro.Core.Services.Snapcast.Messages;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Sockets;

namespace Maestro.Core.Services.Snapcast;

// REF: https://github.com/snapcast/snapcast/tree/develop/server
public class SnapcastServer(SnapcastOptions options, ErrorReporter errors, ILogger<SnapcastServer> logger) : IHostedService
{
    private const int MillisecondsPerSecond = 1000;
    private const long MicrosecondsPerMillisecond = 1000;
    private const long MicrosecondsPerSecond = 1_000_000;
    private const int BitsPerByte = 8;
    private const int BufferToMaxLagRatio = 2;

    private int FramesPerChunk => options.SampleRate * options.ChunkMilliseconds / MillisecondsPerSecond;
    private long MaxLagMicroseconds => options.BufferMilliseconds * MicrosecondsPerMillisecond / BufferToMaxLagRatio;
    private int BytesPerFrame => options.Channels * options.BitDepth / BitsPerByte;
    private int BytesPerChunk => FramesPerChunk * BytesPerFrame;

    private readonly object _lock = new();
    private readonly TcpListener _listener = new(IPAddress.Any, options.Port);
    private readonly List<SnapcastSession> _sessions = new();
    private readonly CancellationTokenSource _cancellation = new();

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public Task StartAsync(CancellationToken ct)
    {
        try
        {
            _listener.Start();
            _ = StartAcceptAsync(_cancellation.Token);
        }
        catch (SocketException ex)
        {
            errors.ShowErrorPage(new MaestroException(ErrorCode.SNAPCAST_PortInUse, new { port = options.Port }, ex));
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct)
    {
        _cancellation.Cancel();
        _listener.Stop();

        lock (_lock)
        {
            _sessions.ForEach(x => x.Dispose());
        }

        return Task.CompletedTask;
    }

    private async Task StartAcceptAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(ct);
                client.NoDelay = true;

                var session = new SnapcastSession(client, options);
                lock (_lock) _sessions.Add(session);

                _ = HandleAcceptAsync(session, ct);
            }
            catch (OperationCanceledException) { return; }
            catch (SocketException ex)
            {
                logger.LogWarning(ex, "Failed to accept snapcast client");
            }
        }
    }

    private async Task HandleAcceptAsync(SnapcastSession session, CancellationToken ct)
    {
        try
        {
            await session.StartAsync(ct);
        }
        catch (IOException) { }
        catch (InvalidDataException) { }
        catch (OperationCanceledException) { }
        catch (ObjectDisposedException) { }
        catch (SocketException) { }
        finally
        {
            lock (_lock) _sessions.Remove(session);
            session.Dispose();
        }
    }

    public async Task SendAsync(Stream stream, CancellationToken ct)
    {
        var start = SnapcastClock.MicrosecondsNow();
        long frame = 0;

        while (!ct.IsCancellationRequested)
        {
            var data = new byte[BytesPerChunk];
            // TODO: remove log before merging
            var readStart = SnapcastClock.MicrosecondsNow();
            var size = await stream.ReadAtLeastAsync(data, BytesPerChunk, false, ct);
            var readMs = (SnapcastClock.MicrosecondsNow() - readStart) / MicrosecondsPerMillisecond;
            if (size == 0) return;

            var timestamp = start + frame * MicrosecondsPerSecond / options.SampleRate;
            var now = SnapcastClock.MicrosecondsNow();

            var lateMs = (now - timestamp) / MicrosecondsPerMillisecond;
            if (lateMs > options.ChunkMilliseconds)
                Console.Error.WriteLine($"[stutter] chunk {lateMs} ms late, read took {readMs} ms, thread {Environment.CurrentManagedThreadId}, ctx {SynchronizationContext.Current?.GetType().Name ?? "none"}{(lateMs * MicrosecondsPerMillisecond > MaxLagMicroseconds ? "  -> CLOCK RESET (audible gap)" : "")}");

            if (now - timestamp > MaxLagMicroseconds)
            {
                start = now;
                frame = 0;
                timestamp = now;
            }
            else if (timestamp > now)
            {
                await Task.Delay(TimeSpan.FromMicroseconds(timestamp - now), ct);
            }

            frame += size / BytesPerFrame;

            // OLD
            //var now = SnapcastClock.MicrosecondsNow();
            //var timestamp = start + frame * MicrosecondsPerSecond / options.SampleRate;

            //if (now - timestamp > MaxLagMicroseconds)
            //{
            //    start = now;
            //    frame = 0;
            //    timestamp = start;
            //}

            var message = new WireChunkMessage
            {
                TimestampMicroseconds = timestamp,
                Data = data[..size]
            };

            lock (_lock)
            {
                foreach (var session in _sessions)
                {
                    if (session.IsReady)
                        session.Send(message);
                }
            }

        }
    }


    public void Flush()
    {
        var header = new CodecHeaderMessage
        {
            SampleRate = options.SampleRate,
            Bits = (short)options.BitDepth,
            Channels = (short)options.Channels
        };

        lock (_lock)
        {
            foreach (var session in _sessions)
            {
                if (session.IsReady)
                    session.Send(header);
            }
        }
    }
}
