namespace Maestro.Core.Models;

/// <summary>
/// The snapcast stream Maestro serves. Every track is decoded to this one PCM format,
/// so the codec header never changes between tracks.
/// </summary>
/// <param name="Port">TCP port snapclients connect to.</param>
/// <param name="SampleRate">Sample rate in Hz.</param>
/// <param name="BitDepth">Bits per sample (16 = signed 16-bit little endian).</param>
/// <param name="Channels">Number of channels (2 = stereo).</param>
public sealed record SnapcastStreamOptions(
    int Port = 1704,
    int SampleRate = 48000,
    int BitDepth = 16,
    int Channels = 2)
{
    private const int BitsPerByte = 8;

    public int BytesPerFrame => Channels * BitDepth / BitsPerByte;
}
