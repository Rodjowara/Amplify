using Maestro.Core.Models;
using Maestro.Core.Services;
using Maestro.Desktop.Utils;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

public class EqBandViewModel : BaseViewModel, INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly Throttle _gainThrottle;

    public uint Index { get; }

    private int _gainDb;
    public int GainDb
    {
        get => _gainDb;
        set { if (_gainDb == value) return; _gainDb = value; OnPropertyChanged(); }
    }

    internal EqBandViewModel(AmpConnection connection, uint index)
    {
        Index = index;
        _gainThrottle = new Throttle(() => connection.SetSettingsAsync(new AmpTuning { EqGainsDb = { [index] = GainDb } }));
    }

    public void SetGain(int gainDb)
    {
        GainDb = gainDb;
        _gainThrottle.Execute();
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
