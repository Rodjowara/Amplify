using Maestro.Core.Models;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.Models;

public class TrackSearchItem : TrackItem, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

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

    public TrackSearchItem(Track track) : base(track)
    {
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
