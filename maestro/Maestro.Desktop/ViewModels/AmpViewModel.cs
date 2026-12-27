using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Services;
using Maestro.Desktop.Utils;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Maestro.Desktop.ViewModels;

public class AmpViewModel : BaseViewModel, INotifyPropertyChanged, IDisposable
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly AmpConnection _connection;
    private readonly IAmpManager _manager = GetRequiredService<IAmpManager>();
    private readonly ErrorReporter _errors = GetRequiredService<ErrorReporter>();
    
    private readonly Throttle _volumeThrottle;
    private readonly Throttle _gainThrottle;
    private readonly Throttle _delayThrottle;
    private readonly Throttle _crossoverThrottle;



    public Guid Id=> _connection.Amp.Id;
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

    private float _gainDb;
    public float GainDb
    {
        get => _gainDb;
        private set { if (_gainDb == value) return; _gainDb = value; OnPropertyChanged(); }
    }

    private float _delayMs;
    public float DelayMs
    {
        get => _delayMs;
        private set { if (_delayMs == value) return; _delayMs = value; OnPropertyChanged(); }
    }

    private float _crossoverHz;
    public float CrossoverHz
    {
        get => _crossoverHz;
        private set { if (_crossoverHz == value) return; _crossoverHz = value; OnPropertyChanged(); }
    }

    private bool _phase;
    public bool Phase
    {
        get => _phase;
        private set { if (_phase == value) return; _phase = value; OnPropertyChanged(); }
    }

    private bool _muted;
    public bool Muted
    {
        get => _muted;
        private set { if (_muted == value) return; _muted = value; OnPropertyChanged(); }
    }

    private bool _solo;
    public bool Solo
    {
        get => _solo;
        private set { if (_solo == value) return; _solo = value; OnPropertyChanged(); }
    }

    private bool _left;
    public bool Left
    {
        get => _left;
        private set { if (_left == value) return; _left = value; OnPropertyChanged(); }
    }

    private bool _right;
    public bool Right
    {
        get => _right;
        private set { if (_right == value) return; _right = value; OnPropertyChanged(); }
    }

    private bool _woofer;
    public bool Woofer
    {
        get => _woofer;
        private set { if (_woofer == value) return; _woofer = value; OnPropertyChanged(); }
    }

    private const int EqBandCount = 10;
    public ObservableCollection<EqBandViewModel> EqBands { get; } = new();

    internal AmpViewModel(AmpConnection connection)
    {
        _connection = connection;

        _volumeThrottle = new Throttle(() => _connection.SetSettingsAsync(new AmpTuning { VolumeDb = VolumeDb }));
        _gainThrottle = new Throttle(() => _connection.SetSettingsAsync(new AmpTuning { GainDb = GainDb }));
        _delayThrottle = new Throttle(() => _connection.SetSettingsAsync(new AmpTuning { DelayMs = DelayMs }));
        _crossoverThrottle = new Throttle(() => _connection.SetSettingsAsync(new AmpTuning { CrossoverHz = CrossoverHz }));

        for (uint index = 0; index < EqBandCount; index++)
        {
            EqBands.Add(new EqBandViewModel(connection, index));
        }

        _connection.StateChanged += OnStateChanged;
    }

    public void Dispose()
    {
        _connection.StateChanged -= OnStateChanged;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;

        _errors.Run(async () =>
        {
            try
            {
                await _manager.SetSettingsAsync(Id, new AmpTuning { Name = name.Trim() });
            }
            finally
            {
                OnPropertyChanged(nameof(Name));
            }
        });
    }

    public void SetVolume(float volumeDb)
    {
        VolumeDb = volumeDb;
        _volumeThrottle.Execute();
    }

    public void SetGain(float gainDb)
    {
        GainDb = gainDb;
        _gainThrottle.Execute();
    }

    public void SetDelay(float ms)
    {
        DelayMs = ms;
        _delayThrottle.Execute();
    }

    public void SetCrossoverFrequency(float hz)
    {
        CrossoverHz = hz;
        _crossoverThrottle.Execute();
    }

    public void SetPhase(bool phase)
    {
        Phase = phase;
        _ = _connection.SetSettingsAsync(new AmpTuning { Phase = phase });
    }

    public void SetMuted(bool muted)
    {
        Muted = muted;
        _ = _connection.SetSettingsAsync(new AmpTuning { Muted = muted });
    }

    public void SetSolo(bool solo)
    {
        Solo = solo;
        _ = _connection.SetSettingsAsync(new AmpTuning { Solo = solo });
    }

    public void SetLeft(bool left)
    {
        Left = left;
        _ = _connection.SetSettingsAsync(new AmpTuning { Left = left });
    }

    public void SetRight(bool right)
    {
        Right = right;
        _ = _connection.SetSettingsAsync(new AmpTuning { Right = right });
    }

    public void SetWoofer(bool woofer)
    {
        Woofer = woofer;
        _ = _connection.SetSettingsAsync(new AmpTuning { Woofer = woofer });
    }

    private void OnStateChanged(AmpState state)
    {
        IsOnline = state.IsOnline;

        if (state.Tuning is not { } tuning) return;

        if (tuning.VolumeDb is { } volumeDb) VolumeDb = volumeDb;
        if (tuning.GainDb is { } gainDb) GainDb = gainDb;
        if (tuning.DelayMs is { } delayMs) DelayMs = delayMs;
        if (tuning.CrossoverHz is { } crossoverHz) CrossoverHz = crossoverHz;
        if (tuning.Phase is { } phase) Phase = phase;
        if (tuning.Muted is { } muted) Muted = muted;
        if (tuning.Solo is { } solo) Solo = solo;
        if (tuning.Left is { } left) Left = left;
        if (tuning.Right is { } right) Right = right;
        if (tuning.Woofer is { } woofer) Woofer = woofer;

        foreach (var band in EqBands)
        {
            if (tuning.EqGainsDb.TryGetValue(band.Index, out var bandGainDb)) band.GainDb = bandGainDb;
        }
    }

    protected virtual void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
