namespace Maestro.Core.Services.Snapcast.Messages;

internal class CodecHeaderMessage : BaseMessage
{
    public override MessageType Type => MessageType.CodecHeader;

    public int SampleRate { get; set; } = 48000;
    public short Bits { get; set; } = 16;
    public short Channels { get; set; } = 2;

    protected override uint PayloadSize => 4 + 3 + 4 + 44;

    protected override void WritePayload(BinaryWriter writer)
    {
        writer.Write(3u);
        writer.Write("pcm"u8);

        writer.Write(44u);

        short align = (short)(Channels * Bits / 8);

        writer.Write("RIFF"u8);
        writer.Write(36u);
        writer.Write("WAVE"u8);

        writer.Write("fmt "u8);
        writer.Write(16u);

        writer.Write((short)1);
        writer.Write(Channels);
        writer.Write(SampleRate);
        writer.Write(SampleRate * align);
        writer.Write(align);
        writer.Write(Bits);

        writer.Write("data"u8);
        writer.Write(0u);
    }
}
