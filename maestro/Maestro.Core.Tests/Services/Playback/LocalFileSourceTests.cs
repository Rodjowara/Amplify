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
    private const int TestAudioSeconds = 5;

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

    [Fact]
    public async Task PauseAndResume_NothingPlaying_DoNothing()
    {
        await using var source = CreateSource();

        await source.PauseAsync(TestContext.Current.CancellationToken);
        await source.ResumeAsync(TestContext.Current.CancellationToken);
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
    public async Task PauseAsync_WhilePlaying_DoesNotRaiseTrackFinished()
    {
        await GenerateTestAudioAsync();
        await using var source = CreateSource();
        var finished = false;
        source.TrackFinished += () => finished = true;

        await source.PlayAsync(Track.FromFile(_audioPath), TestContext.Current.CancellationToken);
        await source.PauseAsync(TestContext.Current.CancellationToken);

        Assert.False(finished);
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
