using Maestro.Core.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

public class TrackViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    internal Track Track { get; }
    public string Id { get; }
    public string Title { get; }
    public string Artist { get; }
    public string Album { get; }
    public string Duration { get; }
    public string ArtUrl { get; }
    private bool _inPlaylist;
    public bool InPlaylist
    {
        get => _inPlaylist;
        set
        {
            if (_inPlaylist == value)
                return;
            _inPlaylist = value;
            OnPropertyChanged();
        }
    }

    public TrackViewModel(Track track)
    {
        Track = track;
        Id = track.Id;
        Title = track.Title;
        Artist = track.Artist;
        Album = track.Album;
        Duration = $"{(int)track.Duration.TotalMinutes}:{track.Duration.Seconds:00}";
        ArtUrl = track.ArtUrl;
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
