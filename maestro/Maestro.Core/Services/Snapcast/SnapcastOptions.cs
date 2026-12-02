namespace Maestro.Core.Services.Snapcast;

public class SnapcastOptions
{
    public int Port { get; init; } = 1704;
    public int SampleRate { get; init; } = 48000;
    public int BitDepth { get; init; } = 16;
    public int Channels { get; init; } = 2;
}
