using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Desktop.Models;
using Maestro.Desktop.Utils;
using Qt.Quick;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class PlaybackViewModel : BaseViewModel, INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly IPlaybackManager _playback = GetRequiredService<IPlaybackManager>();
    private readonly ErrorReporter _errors = GetRequiredService<ErrorReporter>();
    private readonly IAmpManager _ampManager = GetRequiredService<IAmpManager>();
    private readonly Throttle _volumeThrottle;

    public PlaybackViewModel()
    {
        _volumeThrottle = new Throttle(() => _ampManager.SetVolumeAsync(_volume));

        _playback.TrackChanged += OnTrackChanged;
        _playback.PlayingChanged += OnPlayingChanged;
    }

    public void Dispose()
    {
        _playback.TrackChanged -= OnTrackChanged;
        _playback.PlayingChanged -= OnPlayingChanged;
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

    private float _volume;

    public void SetVolume(float volume)
    {
        _volume = volume;
        _volumeThrottle.Execute();
    }

    public void PlayTrack(TrackItem item) => _errors.Run(() => _playback.PlayAsync(item.Track));

    public void TogglePlaying() => _errors.Run(() => Playing ? _playback.PauseAsync() : _playback.PlayAsync());

    public void Next() => _errors.Run(_playback.NextAsync);

    public void Previous() => _errors.Run(_playback.PreviousAsync);

    public void SetShuffle(bool on) => _playback.Shuffle = on;

    public bool Repeat => _playback.Repeat != RepeatMode.Off;

    public bool RepeatOne => _playback.Repeat == RepeatMode.One;

    public void CycleRepeat()
    {
        _playback.Repeat = _playback.Repeat switch
        {
            RepeatMode.Off => RepeatMode.All,
            RepeatMode.All => RepeatMode.One,
            _ => RepeatMode.Off,
        };
        OnPropertyChanged(nameof(Repeat));
        OnPropertyChanged(nameof(RepeatOne));
    }

    private void OnTrackChanged(Track? track) => TrackTitle = track?.Title ?? "";

    private void OnPlayingChanged(bool playing) => Playing = playing;

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
