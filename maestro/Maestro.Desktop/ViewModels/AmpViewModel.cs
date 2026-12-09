using Maestro.Core.Models;
using Maestro.Core.Services;
using Maestro.Desktop.Utils;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

public class AmpViewModel : BaseViewModel, INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly AmpConnection _connection;
    private readonly Throttle _volumeThrottle;

    internal Guid Id => _connection.Amp.Id;
    public string Name => _connection.Amp.Name;
    public string Ip => _connection.Amp.Ip;

    private bool _isOnline;
    public bool IsOnline {
        get => _isOnline;
        private set { if (_isOnline == value) return; _isOnline = value; OnPropertyChanged(); }
    }

    private float _volumeDb;
    public float VolumeDb { 
        get => _volumeDb; 
        private set { if (_volumeDb == value) return; _volumeDb = value; OnPropertyChanged(); } 
    }

    internal AmpViewModel(AmpConnection connection)
    {
        _connection = connection;

        _volumeThrottle = new Throttle(() => _connection.SetVolumeAsync(VolumeDb));

        _connection.StateChanged += OnStateChanged;
    }

    public void Dispose()
    {
        _connection.StateChanged -= OnStateChanged;
    }

    public void SetVolume(float volumeDb)
    {
        VolumeDb = volumeDb;
        _volumeThrottle.Execute();
    }

    private void OnStateChanged(AmpState state)
    {
        IsOnline = state.IsOnline;

        if (state.VolumeDb != null) VolumeDb = state.VolumeDb.Value;
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
