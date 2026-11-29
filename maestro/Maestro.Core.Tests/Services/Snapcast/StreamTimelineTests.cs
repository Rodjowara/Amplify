using Maestro.Core.Services.Snapcast;

namespace Maestro.Core.Tests.Services.Snapcast;

public class StreamTimelineTests
{
    private const int SampleRate = 48000;
    private const int ChunkFrames = 960;
    private const long StartMicroseconds = 5_000_000;
    private static readonly TimeSpan Lead = TimeSpan.FromMilliseconds(150);
    private static readonly long LeadMicroseconds = (long)Lead.TotalMicroseconds;

    [Fact]
    public void Stamp_TenMinutesOfChunks_DoesNotDrift()
    {
        var timeline = new StreamTimeline(SampleRate, Lead);
        var tenMinutes = TimeSpan.FromMinutes(10);
        var chunkCount = (int)(tenMinutes.TotalSeconds * SampleRate / ChunkFrames);

        var first = timeline.Stamp(StartMicroseconds, ChunkFrames);
        for (var chunk = 1; chunk < chunkCount; chunk++)
            timeline.Stamp(StartMicroseconds, ChunkFrames);
        var afterLast = timeline.Stamp(StartMicroseconds, ChunkFrames);

        Assert.Equal(StartMicroseconds + LeadMicroseconds, first);
        Assert.Equal(first + (long)tenMinutes.TotalMicroseconds, afterLast);
    }

    [Fact]
    public void Stamp_FellBehindRealTime_ReanchorsToNowPlusLead()
    {
        var timeline = new StreamTimeline(SampleRate, Lead);
        timeline.Stamp(StartMicroseconds, ChunkFrames);
        var resumedAt = StartMicroseconds + 10_000_000;

        Assert.Equal(resumedAt + LeadMicroseconds, timeline.Stamp(resumedAt, ChunkFrames));
    }

    [Fact]
    public void Stamp_StillAheadOfRealTime_StaysContinuous()
    {
        var timeline = new StreamTimeline(SampleRate, Lead);
        var first = timeline.Stamp(StartMicroseconds, ChunkFrames);
        var chunkMicroseconds = ChunkFrames * 1_000_000L / SampleRate;

        Assert.Equal(first + chunkMicroseconds, timeline.Stamp(StartMicroseconds + chunkMicroseconds, ChunkFrames));
    }
}
