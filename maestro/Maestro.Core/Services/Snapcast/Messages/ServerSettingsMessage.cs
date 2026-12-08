using System.Text.Json;

namespace Maestro.Core.Services.Snapcast.Messages;

internal class ServerSettingsMessage : BaseMessage
{
    public override MessageType Type => MessageType.ServerSettings;

    public int BufferMs { get; set; } = 1000;
    public int Latency { get; set; }
    public bool Muted { get; set; }
    public int Volume { get; set; } = 100;

    private byte[] Json => ToJsonBytes();

    protected override uint PayloadSize => 4 + (uint)Json.Length;

    protected override void WritePayload(BinaryWriter writer)
    {
        var json = Json;
        writer.Write((uint)json.Length);
        writer.Write(json);
    }


    private byte[] ToJsonBytes()
    {
        return JsonSerializer.SerializeToUtf8Bytes(new
        {
            bufferMs = BufferMs,
            latency = Latency,
            muted = Muted,
            volume = Volume
        });
    }
}
