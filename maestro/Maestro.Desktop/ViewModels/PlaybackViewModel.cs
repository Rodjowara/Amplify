using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Errors;
using Maestro.Core.Services.Playback;
using Maestro.Desktop.Models;
using Qt.Quick;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class PlaybackViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly IPlaybackSource _source = GetRequiredService<LocalFileSource>();
    private readonly ErrorReporter _errors = GetRequiredService<ErrorReporter>();
    private readonly ITrackManager _trackManager = GetRequiredService<ITrackManager>();

    private string? _currentTrackId;

    public PlaybackViewModel()
    {
        _source.TrackFinished += OnTrackFinished;
    }

    private string _trackTitle = "";
    /// <summary>Title of the current track, shown in the playback dock.</summary>
    public string TrackTitle
    {
        get => _trackTitle;
        private set
        {
            if (_trackTitle == value)
                return;
            _trackTitle = value;
            OnPropertyChanged();
        }
    }

    private bool _playing;
    public bool Playing
    {
        get => _playing;
        private set
        {
            if (_playing == value)
                return;
            _playing = value;
            OnPropertyChanged();
        }
    }

    public void PlayTrack(TrackItem item) => _errors.Run(() => PlayAsync(item.Track));

    private async Task PlayAsync(Track track)
    {
        await _source.PlayAsync(track);
        _currentTrackId = track.Id;
        TrackTitle = track.Title;
        Playing = true;
    }

    private void OnTrackFinished() => _errors.Run(async () =>
    {
        Playing = false;
        if (_currentTrackId is null)
            return;
        var next = await _trackManager.GetNextAsync(_currentTrackId);
        if (next is null)
            _currentTrackId = null;
        else
            await PlayAsync(next);
    });

    public void TogglePlaying()
    {
        if (Playing)
        {
            _errors.Run(async () =>
            {
                await _source.PauseAsync();
                Playing = false;
            });
            return;
        }

        _errors.Run(async () =>
        {
            if (_currentTrackId is not null)
            {
                await _source.ResumeAsync();
                Playing = true;
                return;
            }

            var tracks = await _trackManager.GetListAsync();
            if (tracks.Count > 0)
                await PlayAsync(tracks[0]);
        });
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
