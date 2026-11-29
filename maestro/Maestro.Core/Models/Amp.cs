using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Core.Models;

public class Amp : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; }
    public string Ip { get; set; }

    private bool _isOnline;
    public bool IsOnline
    {
        get => _isOnline;
        set
        {
            if (_isOnline == value) return;
            _isOnline = value;
            OnPropertyChanged();
        }
    }

    public uint _volume;
    public uint Volume { 
        get => _volume; 
        set { if (_volume == value) return; _volume = value; OnPropertyChanged(); }
    }

    internal Amp(string name, string ip)
    {
        Name = name;
        Ip = ip;
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
