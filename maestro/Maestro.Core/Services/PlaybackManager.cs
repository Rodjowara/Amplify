using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class PlaybackManager : IPlaybackManager
{
    private readonly ITrackManager _tracks;
    private readonly IPlaybackSource _source;
    private readonly ErrorReporter _errors;

    private Track? _current;
    private bool _playing;

    public event Action<Track?>? TrackChanged;
    public event Action<bool>? PlayingChanged;

    public PlaybackManager(ITrackManager tracks, IPlaybackSource source, ErrorReporter errors)
    {
        _tracks = tracks;
        _source = source;
        _errors = errors;

        _source.TrackFinished += OnTrackFinished;
        _tracks.TrackRemoved += OnTrackRemoved;
    }

    public async Task PlayAsync(Track track)
    {
        await _source.PlayAsync(track);
        SetCurrent(track);
        SetPlaying(true);
    }

    public async Task PlayAsync()
    {
        if (_playing)
            return;

        if (_current is not null)
        {
            await _source.ResumeAsync();
            SetPlaying(true);
            return;
        }

        var tracks = await _tracks.GetListAsync();
        if (tracks.Count > 0)
            await PlayAsync(tracks[0]);
    }

    public async Task PauseAsync()
    {
        if (!_playing)
            return;

        await _source.PauseAsync();
        SetPlaying(false);
    }

    private void OnTrackFinished() => _errors.Run(async () =>
    {
        var finished = _current;
        SetPlaying(false);
        SetCurrent(null);
        if (finished is null)
            return;

        var next = await _tracks.GetNextAsync(finished.Id);
        if (next is not null)
            await PlayAsync(next);
    });

    private void OnTrackRemoved(Track track, int index) => _errors.Run(async () =>
    {
        if (track.Id != _current?.Id)
            return;

        var tracks = await _tracks.GetListAsync();
        if (index < tracks.Count)
        {
            await PlayAsync(tracks[index]);
            return;
        }

        await _source.PauseAsync();
        SetPlaying(false);
        SetCurrent(null);
    });

    private void SetCurrent(Track? track)
    {
        if (_current == track)
            return;
        _current = track;
        TrackChanged?.Invoke(track);
    }

    private void SetPlaying(bool playing)
    {
        if (_playing == playing)
            return;
        _playing = playing;
        PlayingChanged?.Invoke(playing);
    }
}
