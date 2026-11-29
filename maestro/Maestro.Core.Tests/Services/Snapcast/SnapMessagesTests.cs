using System.Text;
using Maestro.Core.Services.Snapcast;

namespace Maestro.Core.Tests.Services.Snapcast;

public class SnapMessagesTests
{
    [Fact]
    public void ReadHeader_ClientTimeRequest_ReadsEveryField()
    {
        var bytes = Convert.FromHexString(
            "0400" + "0700" + "0000" + "0A000000" + "14000000" + "00000000" + "00000000" + "08000000");

        var header = SnapMessages.ReadHeader(bytes, receivedMicroseconds: 42);

        Assert.Equal(new SnapHeader(SnapMessageType.Time, 7, 0, 10_000_020, 42, 8), header);
    }

    [Fact]
    public void ReadJson_Hello_ReadsClientIdentity()
    {
        var json = Encoding.UTF8.GetBytes(
            """{"Arch":"x86_64","ClientName":"Snapclient","HostName":"pi","ID":"00:11:22:33:44:55","Instance":1,"MAC":"00:11:22:33:44:55","OS":"Linux","SnapStreamProtocolVersion":2,"Version":"0.32.0"}""");
        var payload = BitConverter.GetBytes((uint)json.Length).Concat(json).ToArray();

        var hello = SnapMessages.ReadJson<SnapHello>(payload);

        Assert.Equal(new SnapHello("00:11:22:33:44:55", "pi", "Snapclient"), hello);
    }

    [Fact]
    public void ServerSettings_MatchesProtocolBytes()
    {
        var message = SnapMessages.ServerSettings(new SnapServerSettings(BufferMs: 1000, Latency: 0, Muted: false, Volume: 100));

        var expected = Convert.FromHexString(
            "0300" + "0000" + "0000" + "0000000000000000" + "0000000000000000" + "3C000000" + "38000000")
            .Concat(Encoding.UTF8.GetBytes("""{"bufferMs":1000,"latency":0,"muted":false,"volume":100}"""));
        Assert.Equal(expected, message);
    }

    [Fact]
    public void PcmCodecHeader_MatchesProtocolBytes()
    {
        var message = SnapMessages.PcmCodecHeader(sampleRate: 48000, bitDepth: 16, channels: 2);

        var expected = Convert.FromHexString(
            "0100" + "0000" + "0000" + "0000000000000000" + "0000000000000000" + "37000000"
            + "03000000" + "70636D" // "pcm"
            + "2C000000"
            + "52494646" + "24000000" + "57415645" // "RIFF", 36, "WAVE"
            + "666D7420" + "10000000" + "0100" + "0200" // "fmt ", 16, PCM, 2 channels
            + "80BB0000" + "00EE0200" + "0400" + "1000" // 48000 Hz, 192000 B/s, block 4, 16 bit
            + "64617461" + "00000000"); // "data", 0
        Assert.Equal(expected, message);
    }

    [Fact]
    public void WireChunk_MatchesProtocolBytes()
    {
        var message = SnapMessages.WireChunk(timestampMicroseconds: 12_345_678, pcm: [1, 2, 3, 4]);

        var expected = Convert.FromHexString(
            "0200" + "0000" + "0000" + "0000000000000000" + "0000000000000000" + "10000000"
            + "0C000000" + "4E460500" + "04000000" + "01020304");
        Assert.Equal(expected, message);
    }

    [Fact]
    public void TimeReply_StampedOnSend_MatchesProtocolBytes()
    {
        var request = new SnapHeader(SnapMessageType.Time, Id: 7, RefersTo: 0, SentMicroseconds: 1_500_000, ReceivedMicroseconds: 3_250_000, PayloadSize: 8);

        var message = SnapMessages.TimeReply(request);
        SnapMessages.StampSent(message, sentMicroseconds: 4_000_001);

        var expected = Convert.FromHexString(
            "0400" + "0000" + "0700" + "04000000" + "01000000" + "03000000" + "90D00300" + "08000000"
            + "01000000" + "B0710B00");
        Assert.Equal(expected, message);
    }

    [Fact]
    public void TimeReply_ClientClockAhead_WritesNegativeLatency()
    {
        var request = new SnapHeader(SnapMessageType.Time, Id: 1, RefersTo: 0, SentMicroseconds: 3_250_000, ReceivedMicroseconds: 2_000_000, PayloadSize: 8);

        var message = SnapMessages.TimeReply(request);

        Assert.Equal(Convert.FromHexString("FFFFFFFF" + "702FFCFF"), message[SnapMessages.HeaderSize..]);
    }
}
