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

    private uint _volume;
    public uint Volume { 
        get => _volume; 
        private set { if (_volume == value) return; _volume = value; OnPropertyChanged(); } 
    }

    internal AmpViewModel(AmpConnection connection)
    {
        _connection = connection;

        _volumeThrottle = new Throttle(() => _connection.SetVolumeAsync(Volume));

        _connection.StateChanged += OnStateChanged;
    }

    public void Dispose()
    {
        _connection.StateChanged -= OnStateChanged;
    }

    public void SetVolume(uint volume)
    {
        Volume = volume;
        _volumeThrottle.Execute();
    }

    private void OnStateChanged(AmpState state)
    {
        IsOnline = state.IsOnline;

        if (state.Volume != null) Volume = state.Volume.Value;
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
