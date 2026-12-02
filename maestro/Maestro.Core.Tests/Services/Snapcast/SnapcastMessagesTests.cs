using Maestro.Core.Services.Snapcast;
using Maestro.Core.Services.Snapcast.Messages;
using System.Text;
using System.Text.Json;

namespace Maestro.Core.Tests.Services.Snapcast;

public class SnapcastMessagesTests
{
    private const int HeaderSize = 26;
    private const int RiffStart = HeaderSize + 4 + 3 + 4;

    [Fact]
    public void TimeMessage_NegativeLatency_WritesTimeval()
    {
        var bytes = new TimeMessage { LatencyMicroseconds = -1500000 }.ToBytes();

        Assert.Equal(HeaderSize + 8, bytes.Length);
        Assert.Equal(-2, BitConverter.ToInt32(bytes, HeaderSize));
        Assert.Equal(500000, BitConverter.ToInt32(bytes, HeaderSize + 4));
    }

    [Fact]
    public void SnapcastHeader_RoundTrip_ReadsEveryField()
    {
        var message = new TimeMessage
        {
            Id = 7,
            RefersTo = 3,
            SentMicroseconds = 1795730000123456,
            ReceivedMicroseconds = 42000001
        };

        using var reader = new BinaryReader(new MemoryStream(message.ToBytes()));
        var header = SnapcastHeader.Read(reader);

        Assert.Equal(MessageType.Time, header.Type);
        Assert.Equal(7, header.Id);
        Assert.Equal(3, header.RefersTo);
        Assert.Equal(1795730000123456, header.SentMicroseconds);
        Assert.Equal(42000001, header.ReceivedMicroseconds);
        Assert.Equal(8u, header.Size);
    }

    [Fact]
    public void ServerSettingsMessage_WritesLengthPrefixedJson()
    {
        var bytes = new ServerSettingsMessage
        {
            RefersTo = 5,
            BufferMs = 750,
            Latency = 20,
            Muted = true,
            Volume = 42
        }.ToBytes();

        var jsonLength = BitConverter.ToInt32(bytes, HeaderSize);
        var json = JsonDocument.Parse(bytes.AsMemory(HeaderSize + 4, jsonLength)).RootElement;

        Assert.Equal(5, BitConverter.ToUInt16(bytes, 4));
        Assert.Equal(HeaderSize + 4 + jsonLength, bytes.Length);
        Assert.Equal(750, json.GetProperty("bufferMs").GetInt32());
        Assert.Equal(20, json.GetProperty("latency").GetInt32());
        Assert.True(json.GetProperty("muted").GetBoolean());
        Assert.Equal(42, json.GetProperty("volume").GetInt32());
    }

    [Fact]
    public void CodecHeaderMessage_WritesPcmAndRiffHeader()
    {
        var bytes = new CodecHeaderMessage
        {
            SampleRate = 44100,
            Bits = 16,
            Channels = 1
        }.ToBytes();

        Assert.Equal(RiffStart + 44, bytes.Length);
        Assert.Equal(3, BitConverter.ToInt32(bytes, HeaderSize));
        Assert.Equal("pcm", Encoding.ASCII.GetString(bytes, HeaderSize + 4, 3));
        Assert.Equal(44, BitConverter.ToInt32(bytes, HeaderSize + 7));
        Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, RiffStart, 4));
        Assert.Equal("WAVE", Encoding.ASCII.GetString(bytes, RiffStart + 8, 4));
        Assert.Equal("fmt ", Encoding.ASCII.GetString(bytes, RiffStart + 12, 4));
        Assert.Equal(1, BitConverter.ToInt16(bytes, RiffStart + 20));
        Assert.Equal(1, BitConverter.ToInt16(bytes, RiffStart + 22));
        Assert.Equal(44100, BitConverter.ToInt32(bytes, RiffStart + 24));
        Assert.Equal(44100 * 2, BitConverter.ToInt32(bytes, RiffStart + 28));
        Assert.Equal(2, BitConverter.ToInt16(bytes, RiffStart + 32));
        Assert.Equal(16, BitConverter.ToInt16(bytes, RiffStart + 34));
        Assert.Equal("data", Encoding.ASCII.GetString(bytes, RiffStart + 36, 4));
    }

    [Fact]
    public void WireChunkMessage_WritesTimestampAndData()
    {
        byte[] data = [1, 2, 3, 4];

        var bytes = new WireChunkMessage { TimestampMicroseconds = 1500000, Data = data }.ToBytes();

        Assert.Equal((ushort)MessageType.WireChunk, BitConverter.ToUInt16(bytes, 0));
        Assert.Equal(HeaderSize + 12 + data.Length, bytes.Length);
        Assert.Equal(1, BitConverter.ToInt32(bytes, HeaderSize));
        Assert.Equal(500000, BitConverter.ToInt32(bytes, HeaderSize + 4));
        Assert.Equal(data.Length, BitConverter.ToInt32(bytes, HeaderSize + 8));
        Assert.Equal(data, bytes[(HeaderSize + 12)..]);
    }
}
