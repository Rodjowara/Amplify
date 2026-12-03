using Maestro.Core.Errors;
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
    private readonly ErrorReporter _errors;

    public PlaylistViewModel()
    {
        _trackManager = GetRequiredService<ITrackManager>();
        _errors = GetRequiredService<ErrorReporter>();

        _trackManager.TrackAdded += OnTrackAdded;
        _trackManager.TrackRemoved += OnTrackRemoved;
    }

    public void Dispose()
    {
        _trackManager.TrackAdded -= OnTrackAdded;
        _trackManager.TrackRemoved -= OnTrackRemoved;
    }

    public void Add(TrackViewModel track) => _ = AddAsync(track);

    private async Task AddAsync(TrackViewModel track)
    {
        try
        {
            await _trackManager.AddAsync(track.Track);
        }
        catch (Exception exception)
        {
            _errors.Report(exception);
        }
    }

    public void Remove(TrackViewModel track) => _ = RemoveAsync(track);

    private async Task RemoveAsync(TrackViewModel track)
    {
        try
        {
            await _trackManager.RemoveAsync(track.Id);
        }
        catch (Exception exception)
        {
            _errors.Report(exception);
        }
    }

    private void OnTrackAdded(Track track) => Tracks.Add(new TrackViewModel(track));

    private void OnTrackRemoved(Track track)
    {
        foreach (var item in Tracks.Where(x => x.Id == track.Id).ToList())
            Tracks.Remove(item);
    }
}
