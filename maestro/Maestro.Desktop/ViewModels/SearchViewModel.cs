using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Services;
using Qt.Quick;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class SearchViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private const int SearchResultLimit = 20;

    private readonly SpotifyConnection _spotify;
    private readonly DummyTrackSearch _dummySearch;
    private readonly ErrorReporter _errors;
    private int _latestSearchId;
    private string _query = "";

    public SearchViewModel()
    {
        _spotify = GetRequiredService<SpotifyConnection>();
        _dummySearch = GetRequiredService<DummyTrackSearch>();
        _errors = GetRequiredService<ErrorReporter>();
    }

    public ObservableCollection<TrackItem> Results { get; } = new();

    public bool IsSpotifyConnected => _spotify.IsConnected;

    private bool _isConnecting;
    public bool IsConnecting
    {
        get => _isConnecting;
        private set
        {
            if (_isConnecting == value)
                return;
            _isConnecting = value;
            OnPropertyChanged();
        }
    }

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
        IsConnecting = true;
        try
        {
            await _spotify.ConnectAsync();
            OnPropertyChanged(nameof(IsSpotifyConnected));
            await SearchAsync(_query);
        }
        catch (Exception exception)
        {
            _errors.Report(exception);
        }
        finally
        {
            IsConnecting = false;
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

        ITrackSearch source = _spotify.IsConnected ? _spotify : _dummySearch;
        IsSearching = true;
        try
        {
            var tracks = await source.SearchTracksAsync(_query, SearchResultLimit);
            if (searchId != _latestSearchId)
                return;

            Results.Clear();
            foreach (var track in tracks)
                Results.Add(new TrackItem(track));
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

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
