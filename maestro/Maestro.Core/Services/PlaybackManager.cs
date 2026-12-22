using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class PlaybackManager : IPlaybackManager
{
    private readonly IPlaybackSource _source;
    private readonly ErrorReporter _errors;
    private readonly List<Track> _queue = [];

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

        tracks.TrackAdded += _queue.Add;
        tracks.TrackRemoved += OnTrackRemoved;
        _source.TrackFinished += () => _errors.Run(() => PlayNextAsync(NextTrack));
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

        if (_queue.Count > 0)
            await PlayAsync(_queue[0]);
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

    public Task SeekAsync(TimeSpan position) => _source.SeekAsync(position);

    private void OnTrackRemoved(Track track)
    {
        var wasCurrent = track.Id == Current?.Id;
        var next = wasCurrent ? NextTrack : null;
        _queue.RemoveAll(queued => queued.Id == track.Id);

        if (wasCurrent)
            _errors.Run(() => PlayNextAsync(next));
    }

    private int CurrentIndex => _queue.FindIndex(queued => queued.Id == Current?.Id);

    private Track? NextTrack => CurrentIndex < 0 ? null : _queue.ElementAtOrDefault(CurrentIndex + 1);

    private Track? PreviousTrack => _queue.ElementAtOrDefault(CurrentIndex - 1);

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
