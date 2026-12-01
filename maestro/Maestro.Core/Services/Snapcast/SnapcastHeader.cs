using Maestro.Core.Services.Snapcast.Messages;

namespace Maestro.Core.Services.Snapcast;

internal class SnapcastHeader
{
    public const int Length = 26;

    public MessageType Type { get; init; }
    public ushort Id { get; init; }
    public ushort RefersTo { get; init; }
    public long SentMicroseconds { get; init; }
    public long ReceivedMicroseconds { get; init; }
    public uint Size { get; init; }

    public static SnapcastHeader Read(BinaryReader reader)
    {
        var type = (MessageType)reader.ReadUInt16();
        var id = reader.ReadUInt16();
        var refersTo = reader.ReadUInt16();
        var sentUs = reader.ReadInt32() * 1_000_000L + reader.ReadInt32();
        var receivedUs = reader.ReadInt32() * 1_000_000L + reader.ReadInt32();
        var size = reader.ReadUInt32();

        return new SnapcastHeader
        {
            Type = type,
            Id = id,
            RefersTo = refersTo,
            SentMicroseconds = sentUs,
            ReceivedMicroseconds = receivedUs,
            Size = size
        };
    }
}
