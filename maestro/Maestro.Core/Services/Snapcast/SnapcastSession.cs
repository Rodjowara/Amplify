using System.Net.Sockets;
using System.Threading.Channels;
using Maestro.Core.Services.Snapcast.Messages;

namespace Maestro.Core.Services.Snapcast;

internal class SnapcastSession : IDisposable
{
    public TcpClient _client;
    public Channel<BaseMessage> _queue;

    private const int MaxQueuedMessages = 50;
    private const int MaxPayloadSize = 1_000_000;

    public bool IsReady { get; private set; }

    public SnapcastSession(TcpClient client)
    {
        _client = client;
        _queue = Channel.CreateBounded<BaseMessage>(MaxQueuedMessages);
    }

    public void Send(BaseMessage message)
    {
        if (!_queue.Writer.TryWrite(message))
        {
            _queue.Writer.TryComplete();
            _client.Client.Close();
        }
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
            message.SentMicroseconds = SnapcastClock.MicrosecondsNow();

            await network.WriteAsync(message.ToBytes(), ct);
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

            if (header.Size > MaxPayloadSize)
                throw new InvalidDataException($"Payload too large: {header.Size}");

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
                    IsReady = true;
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
