using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Qt.Quick;
using System.Collections.ObjectModel;
namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class PlaylistViewModel : BaseViewModel, IDisposable
{
    public ObservableCollection<TrackViewModel> Tracks { get; } = new();

    private readonly ITrackManager _trackManager;

    public PlaylistViewModel()
    {
        _trackManager = GetRequiredService<ITrackManager>();

        _trackManager.TrackAdded += OnTrackAdded;
        _trackManager.TrackRemoved += OnTrackRemoved;
    }

    public void Dispose()
    {
        _trackManager.TrackAdded -= OnTrackAdded;
        _trackManager.TrackRemoved -= OnTrackRemoved;
    }

    public void Remove(int index) => _ = _trackManager.RemoveAsync(Tracks[index].Id);

    private void OnTrackAdded(Track track) => Tracks.Add(new TrackViewModel(track));

    private void OnTrackRemoved(Track track)
    {
        foreach (var item in Tracks.Where(x => x.Id == track.Id).ToList())
            Tracks.Remove(item);
    }
}
