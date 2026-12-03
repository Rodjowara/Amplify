namespace Maestro.Core.Services.Snapcast.Messages;

internal class TimeMessage : BaseMessage
{
    public override MessageType Type => MessageType.Time;

    public long LatencyMicroseconds { get; set; }

    protected override uint PayloadSize => 8;

    protected override void WritePayload(BinaryWriter writer)
    {
        WriteTimeval(writer, LatencyMicroseconds);
    }
}
