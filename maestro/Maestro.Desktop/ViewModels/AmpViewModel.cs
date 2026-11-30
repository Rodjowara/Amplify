using Maestro.Core.Models;
using Maestro.Core.Services;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

public class AmpViewModel : BaseViewModel, INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly AmpConnection _connection;

    internal Guid Id => _connection.Amp.Id;
    public string Name => _connection.Amp.Name;
    public string Ip => _connection.Amp.Ip;
    public bool IsOnline => _connection.Amp.IsOnline;
    public uint Volume => _connection.Amp.Volume;

    internal AmpViewModel(AmpConnection connection)
    {
        _connection = connection;
        _connection.Amp.PropertyChanged += OnAmpPropertyChanged;
    }

    public void Dispose()
    {
        _connection.Amp.PropertyChanged -= OnAmpPropertyChanged;
    }

    public void SetVolume(uint volume) => _ = _connection.SetVolumeAsync(volume);

    private void OnAmpPropertyChanged(object? sender, PropertyChangedEventArgs e)
        => OnPropertyChanged(e.PropertyName);

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
