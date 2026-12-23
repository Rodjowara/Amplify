using System.Diagnostics;
using Maestro.Core.Errors;
using Maestro.Core.Models;
using Maestro.Core.Services.Playback;
using Maestro.Core.Services.Snapcast;
using Moq.AutoMock;

namespace Maestro.Core.Tests.Services.Playback;

public class LocalFileSourceTests : IDisposable
{
    private const int IntegrationTimeoutMilliseconds = 10_000;
    private const int TestAudioSeconds = 1;

    private readonly string _audioPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.wav");

    public void Dispose() => File.Delete(_audioPath);

    [Fact]
    public async Task PlayAsync_NonFileUri_ThrowsArgumentException()
    {
        await using var source = CreateSource();
        var track = new Track("id", "title", new Uri("spotify:track:123"));

        await Assert.ThrowsAsync<ArgumentException>(() => source.PlayAsync(track, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task PlayAsync_MissingFile_ThrowsFileNotFound()
    {
        await using var source = CreateSource();

        var exception = await Assert.ThrowsAsync<MaestroException>(() => source.PlayAsync(Track.FromFile(_audioPath), TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCode.FileNotFound, exception.Code);
    }

    [Fact(Timeout = IntegrationTimeoutMilliseconds)]
    public async Task PlayAsync_TrackPlaysToEnd_RaisesTrackFinished()
    {
        await GenerateTestAudioAsync();
        await using var source = CreateSource();
        var finished = new TaskCompletionSource();
        source.TrackFinished += () => finished.TrySetResult();

        await source.PlayAsync(Track.FromFile(_audioPath), TestContext.Current.CancellationToken);

        await finished.Task.WaitAsync(TestContext.Current.CancellationToken);
    }

    [Fact(Timeout = IntegrationTimeoutMilliseconds)]
    public async Task PauseThenResume_FinishesOnlyAfterResume()
    {
        var ct = TestContext.Current.CancellationToken;
        await GenerateTestAudioAsync();
        await using var source = CreateSource();
        var finished = new TaskCompletionSource();
        source.TrackFinished += () => finished.TrySetResult();

        await source.PlayAsync(Track.FromFile(_audioPath), ct);
        await source.PauseAsync(ct);
        await Task.Delay(TimeSpan.FromSeconds(TestAudioSeconds * 2), ct);
        Assert.False(finished.Task.IsCompleted);

        await source.ResumeAsync(ct);
        await finished.Task.WaitAsync(ct);
    }

    [Fact(Timeout = IntegrationTimeoutMilliseconds)]
    public async Task SeekWhilePaused_StaysPausedAtNewPosition()
    {
        var ct = TestContext.Current.CancellationToken;
        await GenerateTestAudioAsync();
        await using var source = CreateSource();
        var finished = new TaskCompletionSource();
        source.TrackFinished += () => finished.TrySetResult();
        var target = TimeSpan.FromSeconds(TestAudioSeconds / 2.0);

        await source.PlayAsync(Track.FromFile(_audioPath), ct);
        await source.PauseAsync(ct);
        await source.SeekAsync(target, ct);
        await Task.Delay(TimeSpan.FromSeconds(TestAudioSeconds * 2), ct);

        Assert.False(finished.Task.IsCompleted);
        Assert.Equal(target, source.Position);
    }

    [Fact(Timeout = IntegrationTimeoutMilliseconds)]
    public async Task ReadDurationAsync_AudioFile_ReturnsItsLength()
    {
        await GenerateTestAudioAsync();

        var duration = await LocalFileSource.ReadDurationAsync(_audioPath, TestContext.Current.CancellationToken);

        Assert.Equal(TestAudioSeconds, duration.TotalSeconds, precision: 1);
    }

    private async Task GenerateTestAudioAsync()
    {
        var info = new ProcessStartInfo("ffmpeg");
        foreach (var arg in new[] { "-loglevel", "error", "-f", "lavfi", "-i", $"sine=duration={TestAudioSeconds}", _audioPath })
            info.ArgumentList.Add(arg);
        using var ffmpeg = Process.Start(info)!;
        await ffmpeg.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, ffmpeg.ExitCode);
    }

    private static LocalFileSource CreateSource()
    {
        var mocker = new AutoMocker();
        mocker.Use(new SnapcastOptions { Port = 0 });
        mocker.Use(mocker.CreateInstance<SnapcastServer>());

        return mocker.CreateInstance<LocalFileSource>();
    }
}
