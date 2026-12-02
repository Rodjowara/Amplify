namespace Maestro.Core.Services.Snapcast.Messages;

internal class WireChunkMessage : BaseMessage
{
    public override MessageType Type => MessageType.WireChunk;

    public long TimestampMicroseconds { get; set; }
    public byte[] Data { get; set; } = [];

    protected override uint PayloadSize => 8 + 4 + (uint)Data.Length;

    protected override void WritePayload(BinaryWriter writer)
    {
        WriteTimeval(writer, TimestampMicroseconds);
        WriteLengthPrefixed(writer, Data);
    }
}
