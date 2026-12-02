namespace Maestro.Core.Models;

/// <summary>
/// PCM format of the audio sent to the snapcast server.
/// </summary>
/// <param name="SampleRate">Sample rate in Hz.</param>
/// <param name="BitDepth">Bits per sample (16 = signed 16-bit little endian).</param>
/// <param name="Channels">Number of channels (2 = stereo).</param>
public sealed record SnapcastStreamOptions(
    int SampleRate = 48000,
    int BitDepth = 16,
    int Channels = 2);
