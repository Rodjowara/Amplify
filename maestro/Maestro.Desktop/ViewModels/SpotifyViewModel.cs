using Maestro.Core.Interfaces;
using Maestro.Core.Errors;
using Maestro.Core.Services;
using Qt.Quick;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Maestro.Desktop.ViewModels;

[QmlElement]
public class SpotifyViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private const int SearchResultLimit = 10;

    private SpotifyConnection _connection;
    private ITrackSearch _trackSearch;
    private ErrorReporter _errors;

    public SpotifyViewModel()
    {
        _connection = GetRequiredService<SpotifyConnection>();
        _trackSearch = GetRequiredService<ITrackSearch>();
        _errors = GetRequiredService<ErrorReporter>();
    }

    private string _result = "";
    public string Result
    {
        get => _result;
        private set
        {
            if (_result == value)
                return;
            _result = value;
            OnPropertyChanged();
        }
    }

    public bool IsConnected => _connection.IsConnected;
    public string DisplayName => _connection.DisplayName;

    public void Connect() => _errors.Run(ConnectAsync);

    private async Task ConnectAsync()
    {
        await _connection.ConnectAsync();
        RefreshConnection();
    }

    public void Disconnect()
    {
        _connection.Disconnect();
        RefreshConnection();
    }

    private void RefreshConnection()
    {
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(DisplayName));
    }

    public void Search(string query) => _ = SearchAsync(query);

    private async Task SearchAsync(string query)
    {
        try
        {
            var tracks = await _trackSearch.SearchTracksAsync(query, SearchResultLimit);
            Result = JsonSerializer.Serialize(tracks);
        }
        catch (Exception ex)
        {
            Result = ex.Message;
        }
        RefreshConnection();
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
