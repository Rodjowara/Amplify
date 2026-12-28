using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using System.Net;
using System.Net.Sockets;

namespace Maestro.Core.Services;

public class AmpManager : IAmpManager, IDisposable
{
    private readonly IPlaybackManager _playback;
    private readonly ErrorReporter _errors;
    private readonly Dictionary<Guid, AmpConnection> _connections = new();

    public event Action<AmpConnection>? Added;
    public event Action<AmpConnection>? Removed;

    public AmpManager(IPlaybackManager playback, ErrorReporter errors)
    {
        _playback = playback;
        _errors = errors;

        _playback.TrackChanged += OnTrackChanged;
    }

    public void Dispose()
    {
        _playback.TrackChanged -= OnTrackChanged;

        foreach (var connection in _connections.Values)
        {
            connection.Dispose();
        }

        _connections.Clear();
    }

    private void OnTrackChanged(Track? track) => _errors.Run(() => SetTrackAsync(track));

    public Task AddAsync(string name, string ip)
    {
        var amps = _connections.Values.Select(x => x.Amp).ToList();
        ValidateName(name, amps);
        ValidateIpAddress(ip, amps);

        var amp = new Amp(name, ip);

        var connection = new AmpConnection(amp, new AmpConnectionOptions
        {
            ConnectionString = new Uri($"http://{ip}:50051"),
            SnapcastPort = 1704
        });

        _connections.Add(connection.Amp.Id, connection);
        connection.StatusChanged += () => _errors.Run(SyncWooferExistsAsync);
        connection.StatusChanged += () => _errors.Run(SyncSoloExistsAsync);

        Added?.Invoke(connection);

        _ = connection.WatchStateAsync(_playback);

        return Task.CompletedTask;
    }

    public async Task RemoveAsync(Guid id)
    {
        if (!_connections.Remove(id, out var connection)) return;

        connection.Dispose();

        Removed?.Invoke(connection);

        await Task.WhenAll(SyncWooferExistsAsync(), SyncSoloExistsAsync());
    }

    public async Task UpdateAsync(Guid id, AmpTuning tuning, CancellationToken ct = default)
    {
        if (!_connections.TryGetValue(id, out var connection)) return;

        if (tuning.Name is { } name)
        {
            var amps = _connections.Values.Select(x => x.Amp).Where(x => x.Id != id);
            ValidateName(name, amps);

            connection.Amp.Name = name;
        }

        // TODO: we might want this for specific setting
        if (!connection.IsConnected) return;

        await connection.SetSettingsAsync(tuning, ct);
    }

    private Task SyncWooferExistsAsync()
    {
        var wooferExists = _connections.Values.Any(x => x.IsConnected && x.IsWoofer);

        var tasks = _connections.Values
            .Where(x => x.IsConnected)
            .Select(x => x.SetSettingsAsync(new AmpTuning { WooferExists = wooferExists }));

        return Task.WhenAll(tasks);
    }

    private Task SyncSoloExistsAsync()
    {
        var soloExists = _connections.Values.Any(x => x.IsConnected && x.IsSolo);

        var tasks = _connections.Values
            .Where(x => x.IsConnected)
            .Select(x => x.SetSettingsAsync(new AmpTuning { SoloExists = soloExists }));

        return Task.WhenAll(tasks);
    }

    private Task SetTrackAsync(Track? track, CancellationToken ct = default)
    {
        var tasks = _connections.Values
            .Where(connection => connection.IsConnected)
            .Select(connection => connection.SetTrackAsync(track, ct));

        return Task.WhenAll(tasks);
    }

    public Task SetVolumeAsync(float volume, CancellationToken ct = default)
    {
        var tasks = _connections.Values
            .Where(connection => connection.IsConnected)
            .Select(connection => connection.SetMasterVolumeAsync(volume, ct));

        return Task.WhenAll(tasks);
    }

    internal static void ValidateName(string name, IEnumerable<Amp> amps)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new MaestroException(ErrorCode.AMP_EmptyName);
        }

        if (amps.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new MaestroException(ErrorCode.AMP_NameTaken, new { name });
        }
    }

    internal static void ValidateIpAddress(string ip, IEnumerable<Amp> amps)
    {
        if (!IPAddress.TryParse(ip, out var address)
            || address.AddressFamily != AddressFamily.InterNetwork
            || address.ToString() != ip)
        {
            throw new MaestroException(ErrorCode.AMP_InvalidAddress, new { address = ip });
        }

        if (amps.Any(x => x.Ip == ip))
        {
            throw new MaestroException(ErrorCode.AMP_AlreadyAdded, new { address = ip });
        }
    }
}
