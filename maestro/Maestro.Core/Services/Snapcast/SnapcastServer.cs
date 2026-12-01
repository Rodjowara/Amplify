using System.Net;
using System.Net.Sockets;

namespace Maestro.Core.Services.Snapcast;

// REF: https://github.com/snapcast/snapcast/tree/develop/server
public class SnapcastServer : IDisposable
{
    private const int Port = 1705;

    private readonly object _lock = new();
    private readonly TcpListener _listener = new(IPAddress.Any, Port);
    private readonly List<SnapcastSession> _sessions = new();
    private readonly CancellationTokenSource _cancellation = new();

    public void Start()
    {
        _listener.Start();
        _ = StartAcceptAsync(_cancellation.Token);
    }

    private async Task StartAcceptAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(ct);
                client.NoDelay = true;

                var session = new SnapcastSession(client);
                lock (_lock) _sessions.Add(session);

                _ = HandleAcceptAsync(session, ct);
            }
            catch (OperationCanceledException) { return; }
            catch (SocketException ex)
            {
                // TODO: log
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
        finally
        {
            lock (_lock) _sessions.Remove(session);
            session.Dispose();
        }
    }



    public void Dispose()
    {
        _cancellation.Cancel();
        _listener.Stop();

        lock (_lock)
        {
            _sessions.ForEach(x => x.Dispose());
        }

        _cancellation.Dispose();
    }
}
