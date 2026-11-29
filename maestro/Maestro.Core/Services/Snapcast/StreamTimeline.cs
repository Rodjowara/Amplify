using System.Diagnostics;

namespace Maestro.Core.Services.Snapcast;

/// <summary>
/// Stamps chunks from the number of frames sent, not from when they were read, so timestamps
/// never drift. Re-anchors to now + lead when the stream fell behind real time (start, pause,
/// a gap between tracks), which keeps timestamps continuous otherwise.
/// </summary>
public sealed class StreamTimeline(int sampleRate, TimeSpan lead)
{
    private const long MicrosecondsPerSecond = 1_000_000;

    private readonly long _leadMicroseconds = (long)lead.TotalMicroseconds;
    private long _anchorMicroseconds;
    private long _framesSinceAnchor;
    private bool _anchored;

    /// <summary>Microseconds on the monotonic clock every protocol timestamp uses.</summary>
    public static long NowMicroseconds() =>
        (long)((Int128)Stopwatch.GetTimestamp() * MicrosecondsPerSecond / Stopwatch.Frequency);

    /// <summary>Returns the timestamp of the next <paramref name="frames"/> frames and advances past them.</summary>
    public long Stamp(long nowMicroseconds, int frames)
    {
        var timestamp = _anchorMicroseconds + _framesSinceAnchor * MicrosecondsPerSecond / sampleRate;
        if (!_anchored || timestamp < nowMicroseconds)
        {
            _anchored = true;
            _anchorMicroseconds = timestamp = nowMicroseconds + _leadMicroseconds;
            _framesSinceAnchor = 0;
        }
        _framesSinceAnchor += frames;
        return timestamp;
    }
}
