using Maestro.Core.Errors;
using Maestro.Core.Models;
using Maestro.Core.Services.Playback;
using Maestro.Core.Services.Snapcast;
using Moq.AutoMock;

namespace Maestro.Core.Tests.Services.Playback;

public class LocalFileSourceTests : IDisposable
{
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

    private static LocalFileSource CreateSource()
    {
        var mocker = new AutoMocker();
        mocker.Use(new SnapcastOptions { Port = 0 });
        mocker.Use(mocker.CreateInstance<SnapcastServer>());

        return mocker.CreateInstance<LocalFileSource>();
    }
}
