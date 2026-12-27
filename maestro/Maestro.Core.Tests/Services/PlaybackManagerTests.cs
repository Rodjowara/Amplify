using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Services;
using Moq;
using Moq.AutoMock;

namespace Maestro.Core.Tests.Services;

public class PlaybackManagerTests
{
    private readonly AutoMocker _mocker = new();
    private readonly TrackManager _tracks = new();
    private readonly Mock<IPlaybackSource> _source;
    private readonly PlaybackManager _manager;
    private readonly Track _first = new("first", "First", new Uri("file:///first.mp3"));
    private readonly Track _second = new("second", "Second", new Uri("file:///second.mp3"));
    private readonly Track _third = new("third", "Third", new Uri("file:///third.mp3"));
    private bool _playing;

    public PlaybackManagerTests()
    {
        _mocker.Use<ITrackManager>(_tracks);
        _mocker.Use(new ErrorReporter());
        _source = _mocker.GetMock<IPlaybackSource>();
        _manager = _mocker.CreateInstance<PlaybackManager>();
        _manager.PlayingChanged += playing => _playing = playing;
    }

    [Fact]
    public async Task TrackFinished_PlaysNextTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        FinishTrack();

        VerifyPlayed(_second);
        Assert.True(_playing);
    }

    [Fact]
    public async Task PlayAsync_AfterLastTrackFinished_StartsFromTop()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_second);
        FinishTrack();
        Assert.False(_playing);

        await _manager.PlayAsync();

        VerifyPlayed(_first);
        Assert.True(_playing);
    }

    [Fact]
    public async Task PauseThenPlay_PausesThenResumes()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _manager.PauseAsync();
        Assert.False(_playing);
        _source.Verify(source => source.PauseAsync(It.IsAny<CancellationToken>()), Times.Once);

        await _manager.PlayAsync();
        Assert.True(_playing);
        _source.Verify(source => source.ResumeAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PauseAndPlay_CalledTwice_ReachSourceOnce()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _manager.PauseAsync();
        await _manager.PauseAsync();
        await _manager.PlayAsync();
        await _manager.PlayAsync();

        _source.Verify(source => source.PauseAsync(It.IsAny<CancellationToken>()), Times.Once);
        _source.Verify(source => source.ResumeAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveCurrentTrack_PlaysNextTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _tracks.RemoveAsync(_first.Id);

        VerifyPlayed(_second);
        Assert.True(_playing);
    }

    [Fact]
    public async Task RemoveCurrentTrack_WhenLast_StopsPlayback()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_second);

        await _tracks.RemoveAsync(_second.Id);

        _source.Verify(source => source.PauseAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(_playing);
    }

    [Fact]
    public async Task TrackFinished_NextTrackFails_StopsPlayback()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);
        _source.Setup(source => source.PlayAsync(_second, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException());

        FinishTrack();

        Assert.False(_playing);
    }

    [Fact]
    public async Task NextAsync_PlaysNextTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _manager.NextAsync();

        VerifyPlayed(_second);
        Assert.True(_playing);
    }

    [Fact]
    public async Task NextAsync_OnLastTrack_StopsPlayback()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_second);

        await _manager.NextAsync();

        _source.Verify(source => source.PauseAsync(It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(_playing);
    }

    [Fact]
    public async Task PreviousAsync_PlaysPreviousTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_second);

        await _manager.PreviousAsync();

        VerifyPlayed(_first);
        Assert.True(_playing);
    }

    [Fact]
    public async Task PreviousAsync_OnFirstTrack_RestartsIt()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _manager.PreviousAsync();

        _source.Verify(source => source.PlayAsync(_first, It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.True(_playing);
    }

    [Fact]
    public async Task TrackFinished_RepeatAllOnLastTrack_PlaysFirstTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_second);
        _manager.Repeat = RepeatMode.All;

        FinishTrack();

        VerifyPlayed(_first);
        Assert.True(_playing);
    }

    [Fact]
    public async Task TrackFinished_RepeatOne_ReplaysCurrentTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);
        _manager.Repeat = RepeatMode.One;

        FinishTrack();

        _source.Verify(source => source.PlayAsync(_first, It.IsAny<CancellationToken>()), Times.Exactly(2));
        _source.Verify(source => source.PlayAsync(_second, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveOnlyTrack_RepeatAll_StopsPlayback()
    {
        await _tracks.AddAsync(_first);
        await _manager.PlayAsync(_first);
        _manager.Repeat = RepeatMode.All;

        await _tracks.RemoveAsync(_first.Id);

        _source.Verify(source => source.PlayAsync(_first, It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(_playing);
    }

    [Fact]
    public async Task Shuffle_PlaysEveryTrackOnceThenStops()
    {
        await AddTracksAsync();
        await _tracks.AddAsync(_third);
        await _manager.PlayAsync(_first);
        _manager.Shuffle = true;

        FinishTrack();
        FinishTrack();
        Assert.True(_playing);
        FinishTrack();

        VerifyPlayed(_first);
        VerifyPlayed(_second);
        VerifyPlayed(_third);
        Assert.False(_playing);
    }

    [Fact]
    public async Task ShuffleOff_ContinuesInPlaylistOrder()
    {
        await AddTracksAsync();
        await _tracks.AddAsync(_third);
        await _manager.PlayAsync(_second);
        _manager.Shuffle = true;
        _manager.Shuffle = false;

        await _manager.NextAsync();

        VerifyPlayed(_third);
    }

    private async Task AddTracksAsync()
    {
        await _tracks.AddAsync(_first);
        await _tracks.AddAsync(_second);
    }

    private void FinishTrack() => _source.Raise(source => source.TrackFinished += null);

    private void VerifyPlayed(Track track) =>
        _source.Verify(source => source.PlayAsync(track, It.IsAny<CancellationToken>()), Times.Once);
}
