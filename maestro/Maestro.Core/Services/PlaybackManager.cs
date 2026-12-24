using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class PlaybackManager : IPlaybackManager
{
    private readonly IPlaybackSource _source;
    private readonly ErrorReporter _errors;
    private readonly List<Track> _playlist = [];
    private List<Track>? _shuffled;

    private List<Track> PlayOrder => _shuffled ?? _playlist;

    public bool Shuffle
    {
        get => _shuffled is not null;
        set
        {
            if (!value)
            {
                _shuffled = null;
                return;
            }

            var current = _playlist.Find(track => track.Id == Current?.Id);
            var others = _playlist.Where(track => track.Id != current?.Id).OrderBy(_ => Random.Shared.Next());
            _shuffled = current is null ? [.. others] : [current, .. others];
        }
    }

    public RepeatMode Repeat { get; set; }

    public event Action<Track?>? TrackChanged;
    public event Action<bool>? PlayingChanged;

    private Track? _current;
    public Track? Current
    {
        get => _current;
        private set
        {
            if (_current == value)
                return;
            _current = value;
            TrackChanged?.Invoke(value);
        }
    }

    public TimeSpan Position => _source.Position;

    private bool _playing;
    private bool Playing
    {
        get => _playing;
        set
        {
            if (_playing == value)
                return;
            _playing = value;
            PlayingChanged?.Invoke(value);
        }
    }

    public PlaybackManager(ITrackManager tracks, IPlaybackSource source, ErrorReporter errors)
    {
        _source = source;
        _errors = errors;

        tracks.TrackAdded += OnTrackAdded;
        tracks.TrackRemoved += OnTrackRemoved;
        _source.TrackFinished += OnTrackFinished;
    }

    public async Task PlayAsync(Track track)
    {
        await _source.PlayAsync(track);
        Current = track;
        Playing = true;
    }

    public async Task PlayAsync()
    {
        if (Playing)
            return;

        if (Current is not null)
        {
            await _source.ResumeAsync();
            Playing = true;
            return;
        }

        if (PlayOrder.Count > 0)
            await PlayAsync(PlayOrder[0]);
    }

    public async Task PauseAsync()
    {
        if (!Playing)
            return;

        await _source.PauseAsync();
        Playing = false;
    }

    public async Task NextAsync()
    {
        if (Current is not null)
            await PlayNextAsync(NextTrack);
    }

    public async Task PreviousAsync()
    {
        if (Current is not null)
            await PlayAsync(PreviousTrack ?? Current);
    }

    private void OnTrackFinished()
    {
        var next = Repeat == RepeatMode.One ? Current : NextTrack;
        _errors.Run(() => PlayNextAsync(next));
    }

    private void OnTrackAdded(Track track)
    {
        _playlist.Add(track);
        _shuffled?.Add(track);
    }
    public Task SeekAsync(TimeSpan position) => _source.SeekAsync(position);

    private void OnTrackRemoved(Track track)
    {
        var wasCurrent = track.Id == Current?.Id;
        var next = wasCurrent && NextTrack?.Id != track.Id ? NextTrack : null;
        _playlist.RemoveAll(entry => entry.Id == track.Id);
        _shuffled?.RemoveAll(entry => entry.Id == track.Id);

        if (wasCurrent)
            _errors.Run(() => PlayNextAsync(next));
    }

    private int CurrentIndex => PlayOrder.FindIndex(track => track.Id == Current?.Id);

    private Track? NextTrack
    {
        get
        {
            if (CurrentIndex < 0)
                return null;
            var nextIndex = CurrentIndex + 1;
            if (Repeat == RepeatMode.All)
                nextIndex %= PlayOrder.Count;
            return PlayOrder.ElementAtOrDefault(nextIndex);
        }
    }

    private Track? PreviousTrack => PlayOrder.ElementAtOrDefault(CurrentIndex - 1);

    private async Task PlayNextAsync(Track? next)
    {
        if (next is null)
        {
            await StopAsync();
            return;
        }

        try
        {
            await PlayAsync(next);
        }
        catch
        {
            await StopAsync();
            throw;
        }
    }

    private async Task StopAsync()
    {
        await _source.PauseAsync();
        Current = null;
        Playing = false;
    }
}
