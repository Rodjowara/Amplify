using System.Text;

namespace Maestro.Core.Services.Snapcast.Messages;

internal abstract class BaseMessage
{
    public abstract MessageType Type { get; }

    public ushort Id { get; set; }
    public ushort RefersTo { get; set; }
    public long ReceivedMicroseconds { get; set; }

    private const long MicrosecondsPerSecond = 1_000_000;

    protected abstract uint PayloadSize { get; }
    protected abstract void WritePayload(BinaryWriter writer);

    public void Serialize(Stream stream, long sentMicroseconds)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        writer.Write((ushort)Type);
        writer.Write(Id);
        writer.Write(RefersTo);

        WriteTimeval(writer, sentMicroseconds);
        WriteTimeval(writer, ReceivedMicroseconds);

        writer.Write(PayloadSize);

        WritePayload(writer);
    }

    public byte[] ToBytes(long sentMicroseconds = 0)
    {
        using var buffer = new MemoryStream(SnapcastHeader.Length + (int)PayloadSize);

        Serialize(buffer, sentMicroseconds);

        return buffer.ToArray();
    }

    protected static void WriteTimeval(BinaryWriter writer, long value)
    {
        long seconds = Math.DivRem(value, MicrosecondsPerSecond, out long microseconds);

        if (microseconds < 0)
        {
            seconds--;
            microseconds += MicrosecondsPerSecond;
        }

        writer.Write((int)seconds);
        writer.Write((int)microseconds);
    }

    protected static void WriteLengthPrefixed(BinaryWriter writer, ReadOnlySpan<byte> bytes)
    {
        writer.Write((uint)bytes.Length);
        writer.Write(bytes);
    }

}
