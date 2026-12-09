using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Desktop.Models;
using Qt.Quick;
using System.Collections.ObjectModel;
namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class PlaylistViewModel : BaseViewModel, IDisposable
{
    public ObservableCollection<TrackItem> Tracks { get; } = new();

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

    public void Add(TrackItem track) => _ = AddAsync(track);

    private async Task AddAsync(TrackItem track)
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

    public void AddFile(string path) => _errors.Run(() => _trackManager.AddAsync(Track.FromFile(path.Trim())));

    public void Remove(TrackItem track) => _ = RemoveAsync(track);

    private async Task RemoveAsync(TrackItem track)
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

    private void OnTrackAdded(Track track) => Tracks.Add(new TrackItem(track));

    private void OnTrackRemoved(Track track, int index)
    {
        foreach (var item in Tracks.Where(x => x.Id == track.Id).ToList())
            Tracks.Remove(item);
    }
}
