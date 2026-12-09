using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Services;

namespace Maestro.Core.Tests.Services;

public class PlaybackManagerTests
{
    private readonly FakePlaybackSource _source = new();
    private readonly TrackManager _tracks = new();
    private readonly PlaybackManager _manager;
    private readonly Track _first = new("first", "First", new Uri("file:///first.mp3"));
    private readonly Track _second = new("second", "Second", new Uri("file:///second.mp3"));
    private bool _playing;

    public PlaybackManagerTests()
    {
        _manager = new PlaybackManager(_tracks, _source, new ErrorReporter());
        _manager.PlayingChanged += playing => _playing = playing;
    }

    [Fact]
    public async Task TrackFinished_PlaysNextTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        _source.Finish();

        Assert.Equal([_first, _second], _source.Played);
        Assert.True(_playing);
    }

    [Fact]
    public async Task TogglePlaying_AfterLastTrackFinished_StartsFromTop()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_second);
        _source.Finish();
        Assert.False(_playing);

        await _manager.TogglePlayingAsync();

        Assert.Equal([_second, _first], _source.Played);
        Assert.True(_playing);
    }

    [Fact]
    public async Task TogglePlaying_WhilePlaying_PausesThenResumes()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _manager.TogglePlayingAsync();
        Assert.False(_playing);
        Assert.Equal(1, _source.PauseCount);

        await _manager.TogglePlayingAsync();
        Assert.True(_playing);
        Assert.Equal(1, _source.ResumeCount);
    }

    [Fact]
    public async Task RemoveCurrentTrack_PlaysNextTrack()
    {
        await AddTracksAsync();
        await _manager.PlayAsync(_first);

        await _tracks.RemoveAsync(_first.Id);

        Assert.Equal([_first, _second], _source.Played);
        Assert.True(_playing);
    }

    private async Task AddTracksAsync()
    {
        await _tracks.AddAsync(_first);
        await _tracks.AddAsync(_second);
    }

    private sealed class FakePlaybackSource : IPlaybackSource
    {
        public event Action? TrackFinished;

        public List<Track> Played { get; } = [];
        public int PauseCount { get; private set; }
        public int ResumeCount { get; private set; }

        public Task PlayAsync(Track track, CancellationToken ct = default)
        {
            Played.Add(track);
            return Task.CompletedTask;
        }

        public Task PauseAsync(CancellationToken ct = default)
        {
            PauseCount++;
            return Task.CompletedTask;
        }

        public Task ResumeAsync(CancellationToken ct = default)
        {
            ResumeCount++;
            return Task.CompletedTask;
        }

        public void Finish() => TrackFinished?.Invoke();
    }
}
