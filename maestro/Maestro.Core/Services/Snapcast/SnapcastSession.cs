using System.Net.Sockets;
using System.Threading.Channels;
using Maestro.Core.Services.Snapcast.Messages;

namespace Maestro.Core.Services.Snapcast;

internal class SnapcastSession : IDisposable
{
    private readonly TcpClient _client;
    private readonly Channel<BaseMessage> _queue;
    private readonly SnapcastOptions _options;
    private volatile bool _isReady;

    private const int MaxQueuedMessages = 50;
    private const int MaxPayloadSize = 1000000;

    public bool IsReady => _isReady;

    public SnapcastSession(TcpClient client, SnapcastOptions options)
    {
        _client = client;
        _options = options;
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
        var read = ReadMessagesAsync(ct);
        var write = WriteMessagesAsync(ct);

        // NOTE: when one loop ends, stop the other and await both, so neither leaks
        await Task.WhenAny(read, write);
        _queue.Writer.TryComplete();
        _client.Client.Close();

        await Task.WhenAll(read, write);
    }

    private async Task WriteMessagesAsync(CancellationToken ct)
    {
        var network = _client.GetStream();

        await foreach (var message in _queue.Reader.ReadAllAsync(ct))
        {
            var timestamp = SnapcastClock.MicrosecondsNow();

            await network.WriteAsync(message.ToBytes(timestamp), ct);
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
                case MessageType.Hello when !_isReady:
                    Send(new ServerSettingsMessage()
                    {
                        RefersTo = header.Id,
                        BufferMs = _options.BufferMilliseconds
                    });

                    Send(new CodecHeaderMessage()
                    {
                        SampleRate = _options.SampleRate,
                        Bits = (short)_options.BitDepth,
                        Channels = (short)_options.Channels
                    });

                    _isReady = true;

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
        _queue.Writer.TryComplete();
        _client.Dispose();
    }
}
