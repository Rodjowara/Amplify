using System.Net.Sockets;
using System.Threading.Channels;
using Maestro.Core.Services.Snapcast.Messages;

namespace Maestro.Core.Services.Snapcast;

internal class SnapcastSession : IDisposable
{
    public TcpClient _client;
    public Channel<byte[]> _queue;

    private const int MaxQueuedMessages = 50;
    private const int MaxPayloadSize = 1_000_000;

    public SnapcastSession(TcpClient client, int maxQueuedMessages)
    {
        _client = client;
        _queue = Channel.CreateBounded<byte[]>(maxQueuedMessages);
    }

    // TODO: send

    internal async Task StartAsync(CancellationToken ct)
    {

    }

    public void Send(BaseMessage message)
    {
        message.SentMicroseconds = SnapcastClock.MicrosecondsNow();
        _queue.Writer.TryWrite(message.ToBytes());
    }

    public void Dispose()
    {
        _client.Close();
        _client.Dispose();
    }

}
