using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Services;
using Maestro.Desktop.Models;
using Qt.Quick;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class SearchViewModel : BaseViewModel, INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private const int SearchResultLimit = 10;

    private readonly SpotifyConnection _spotify;
    private readonly ITrackSearch _trackSearch;
    private readonly ErrorReporter _errors;
    private readonly ITrackManager _trackManager;
    private int _latestSearchId;
    private string _query = "";

    public SearchViewModel()
    {
        _spotify = GetRequiredService<SpotifyConnection>();
        _trackSearch = GetRequiredService<ITrackSearch>();
        _errors = GetRequiredService<ErrorReporter>();
        _trackManager = GetRequiredService<ITrackManager>();
        _spotify.Changed += () =>
        {
            OnPropertyChanged(nameof(IsSpotifyConnected));
            OnPropertyChanged(nameof(IsConnecting));
        };

        _trackManager.TrackAdded += OnTrackAdded;
        _trackManager.TrackRemoved += OnTrackRemoved;
    }

    public void Dispose()
    {
        _trackManager.TrackAdded -= OnTrackAdded;
        _trackManager.TrackRemoved -= OnTrackRemoved;
    }

    public ObservableCollection<TrackSearchItem> Results { get; } = new();

    public bool IsSpotifyConnected => _spotify.IsConnected;

    public bool IsConnecting => _spotify.IsConnecting;

    private bool _isSearching;
    public bool IsSearching
    {
        get => _isSearching;
        private set
        {
            if (_isSearching == value)
                return;
            _isSearching = value;
            OnPropertyChanged();
        }
    }

    public void ConnectSpotify() => _ = ConnectSpotifyAsync();

    private async Task ConnectSpotifyAsync()
    {
        try
        {
            await _spotify.ConnectAsync();
            await SearchAsync(_query);
        }
        catch (Exception exception)
        {
            _errors.Report(exception);
        }
    }

    public void AddToLibrary(string fileUrl) => _ = AddToLibraryAsync(fileUrl);

    private async Task AddToLibraryAsync(string fileUrl)
    {
        try
        {
            await LocalFileSearch.AddFileAsync(new Uri(fileUrl).LocalPath);
            await SearchAsync(_query);
        }
        catch (Exception exception)
        {
            _errors.Report(exception);
        }
    }

    public void Search(string query) => _ = SearchAsync(query);

    private async Task SearchAsync(string query)
    {
        _query = query.Trim();
        var searchId = ++_latestSearchId;

        if (_query == "")
        {
            Results.Clear();
            IsSearching = false;
            return;
        }

        IsSearching = true;
        try
        {
            var tracks = await _trackSearch.SearchTracksAsync(_query, SearchResultLimit);
            var playlistIdSet = (await _trackManager.GetListAsync()).Select(x => x.Id).ToHashSet();
            
            if (searchId != _latestSearchId)
                return;

            Results.Clear();

            foreach (var track in tracks)
                Results.Add(new TrackSearchItem(track) { 
                    InPlaylist = playlistIdSet.Contains(track.Id) 
                });
        }
        catch (Exception exception)
        {
            if (searchId == _latestSearchId)
                _errors.Report(exception);
        }
        finally
        {
            if (searchId == _latestSearchId)
                IsSearching = false;
        }
    }

    private void OnTrackAdded(Track track) => SetInPlaylist(track.Id, true);

    private void OnTrackRemoved(Track track) => SetInPlaylist(track.Id, false);

    private void SetInPlaylist(string id, bool inPlaylist)
    {
        foreach (var result in Results.Where(x => x.Id == id))
            result.InPlaylist = inPlaylist;
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
