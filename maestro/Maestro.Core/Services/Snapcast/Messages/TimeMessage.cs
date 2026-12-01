namespace Maestro.Core.Services.Snapcast.Messages;

internal class TimeMessage(long latencyMicroseconds) : BaseMessage
{
    public override MessageType Type => MessageType.Time;

    protected override uint PayloadSize => 8;

    protected override void WritePayload(BinaryWriter writer)
    {
        WriteTimeval(writer, latencyMicroseconds);
    }
}
