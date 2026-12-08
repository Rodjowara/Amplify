using System.Diagnostics;

namespace Maestro.Core.Services.Snapcast;

internal static class SnapcastClock
{
    private const long MicrosecondsPerSecond = 1_000_000;

    public static long MicrosecondsNow()
    {
        var timestamp = Stopwatch.GetTimestamp();
        var frequency = Stopwatch.Frequency;

        return (long)((Int128)timestamp * MicrosecondsPerSecond / frequency);
    }
}
