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

    public SnapcastSession(TcpClient client)
    {
        _client = client;
        _queue = Channel.CreateBounded<byte[]>(MaxQueuedMessages);
    }

    public void Send(BaseMessage message)
    {
        message.SentMicroseconds = SnapcastClock.MicrosecondsNow();
        _queue.Writer.TryWrite(message.ToBytes());
    }

    internal async Task StartAsync(CancellationToken ct)
    {
        await Task.WhenAny(ReadMessagesAsync(ct), WriteMessagesAsync(ct));
    }

    private async Task WriteMessagesAsync(CancellationToken ct)
    {
        var network = _client.GetStream();

        await foreach (var message in _queue.Reader.ReadAllAsync(ct))
        {
            await network.WriteAsync(message, ct);
        }
    }

    private async Task ReadMessagesAsync(CancellationToken ct)
    {
        var network = _client.GetStream();
        var data = new byte[SnapcastHeader.Length];

        while (!ct.IsCancellationRequested)
        {
            await network.ReadExactlyAsync(data, ct);

            using var reader = new BinaryReader(new MemoryStream(data));
            var header = SnapcastHeader.Read(reader);
            var payload = new byte[header.Size];

            await network.ReadExactlyAsync(payload, ct);

            var received = SnapcastClock.MicrosecondsNow();

            switch (header.Type)
            {
                case MessageType.Hello:
                    Send(new ServerSettingsMessage()
                    {
                        RefersTo = header.Id
                    });

                    Send(new CodecHeaderMessage());
                    break;

                case MessageType.Time:
                    Send(new TimeMessage()
                    {
                        RefersTo = header.Id,
                        ReceivedMicroseconds = received,
                        LatencyMicroseconds = received - header.SentMicroseconds
                    });
                    break;
            }
        }
    }

    public void Dispose()
    {
        _client.Close();
        _client.Dispose();
    }

}
