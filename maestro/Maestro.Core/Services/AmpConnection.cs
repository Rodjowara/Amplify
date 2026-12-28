using Amplify.Amp;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Grpc.Net.Client;
using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Mappers;
using Maestro.Core.Models;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Maestro.Core.Services;

internal class AmpConnectionOptions
{
    public Uri ConnectionString { get; init; } = null!;
    public string Host => ConnectionString.Host;
    public uint SnapcastPort { get; set; }
}

public class AmpConnection : IDisposable
{
    private readonly AmpConnectionOptions _options;
    private readonly GrpcChannel _channel;
    private readonly AmpService.AmpServiceClient _client;
    private readonly CancellationTokenSource _cancellation = new();

    private static DateTime Deadline => DateTime.UtcNow.Add(TimeSpan.FromSeconds(3));

    public Amp Amp { get; }
    public bool IsConnected { get; private set; }
    public bool IsWoofer { get; private set; }
    public bool IsSolo { get; private set; }

    public event Action<AmpState>? StateChanged;
    internal event Action? StatusChanged;

    internal AmpConnection(Amp amp, AmpConnectionOptions options)
    {
        Amp = amp;
        _options = options;

        var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(3),
            PooledConnectionIdleTimeout = Timeout.InfiniteTimeSpan,
            KeepAlivePingDelay = TimeSpan.FromSeconds(10),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(5),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
            EnableMultipleHttp2Connections = true
        };

        _channel = GrpcChannel.ForAddress(_options.ConnectionString, new GrpcChannelOptions
        {
            HttpHandler = handler,
            InitialReconnectBackoff = TimeSpan.FromMilliseconds(500),
            MaxReconnectBackoff = TimeSpan.FromSeconds(2),
        });

        var interceptor = new AmpConnectionInterceptor(_options.Host);
        var invoker = _channel.Intercept(interceptor);

        _client = new AmpService.AmpServiceClient(invoker);
    }

    public void Dispose()
    {
        _cancellation.Cancel();
        _channel.Dispose();
    }

    // TODO: add IPlaybackManager to constructor
    internal async Task WatchStateAsync(IPlaybackManager playback)
    {
        var ct = _cancellation.Token;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var request = new WatchStateRequest
                {
                    SnapcastHost = GetLocalIpAddress(),
                    SnapcastPort = _options.SnapcastPort,
                    AmpName = Amp.Name,
                    Track = playback.Current?.ToTrackDto(),
                };

                using var call = _client.WatchState(request, cancellationToken: ct);
                await foreach (var response in call.ResponseStream.ReadAllAsync(ct))
                {
                    SetStatus(true, response.Settings.Woofer, response.Settings.Solo);

                    var state = new AmpState
                    {
                        IsOnline = true,
                        Tuning = new AmpTuning
                        {
                            VolumeDb = response.Settings.VolumeDb,
                            GainDb = response.Settings.GainTenthsDb / 10f,
                            DelayMs = response.Settings.DelayUsec / 1000f,
                            Phase = response.Settings.Phase,
                            Muted = response.Settings.Muted,
                            Left = response.Settings.Left,
                            Right = response.Settings.Right,
                            Woofer = response.Settings.Woofer,
                            Solo = response.Settings.Solo,
                            CrossoverHz = response.Settings.CrossoverHz,
                            EqGainsDb = new(response.Settings.EqGainsDb)
                        }
                    };

                    StateChanged?.Invoke(state);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (MaestroException) { }

            SetStatus(false, false, false);
            StateChanged?.Invoke(new AmpState { IsOnline = false });

            try { await Task.Delay(TimeSpan.FromMilliseconds(500), ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    public async Task SetSettingsAsync(AmpTuning setting, CancellationToken ct = default)
    {
        var request = new AmpSettings();

        if (setting.Name is { } name) request.Name = name;
        if (setting.VolumeDb is { } volumeDb) request.VolumeDb = volumeDb;
        if (setting.GainDb is { } gainDb) request.GainTenthsDb = (int)MathF.Round(gainDb * 10);
        if (setting.DelayMs is { } delayMs) request.DelayUsec = (uint)(delayMs * 1000);
        if (setting.Phase is { } phase) request.Phase = phase;
        if (setting.Muted is { } muted) request.Muted = muted;
        if (setting.Left is { } left) request.Left = left;
        if (setting.Right is { } right) request.Right = right;
        if (setting.Woofer is { } woofer) request.Woofer = woofer;
        if (setting.WooferExists is { } wooferExists) request.WooferExists = wooferExists;
        if (setting.Solo is { } solo) request.Solo = solo;
        if (setting.SoloExists is { } soloExists) request.SoloExists = soloExists;
        if (setting.CrossoverHz is { } crossoverHz) request.CrossoverHz = crossoverHz;

        request.EqGainsDb.Add(setting.EqGainsDb);

        await _client.SetSettingsAsync(request, null, Deadline, ct);

        SetStatus(IsConnected, setting.Woofer ?? IsWoofer, setting.Solo ?? IsSolo);
    }

    private void SetStatus(bool isConnected, bool isWoofer, bool isSolo)
    {
        if (IsConnected == isConnected && IsWoofer == isWoofer && IsSolo == isSolo) return;

        IsConnected = isConnected;
        IsWoofer = isWoofer;
        IsSolo = isSolo;
        StatusChanged?.Invoke();
    }

    public async Task SetTrackAsync(Track? track, CancellationToken ct)
    {
        var request = new SetTrackRequest
        {
            Track = track?.ToTrackDto()
        };

        await _client.SetTrackAsync(request, null, Deadline, ct);
    }

    public async Task SetMasterVolumeAsync(float volume, CancellationToken ct)
    {
        var request = new SetMasterVolumeRequest
        {
            MasterVolumePercent = (uint)MathF.Round(volume * 100)
        };

        await _client.SetMasterVolumeAsync(request, null, Deadline, ct);
    }

    private string GetLocalIpAddress()
    {
        var address = NetworkInterface.GetAllNetworkInterfaces()
          .Where(x => x.OperationalStatus == OperationalStatus.Up)
          .Where(x => x.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211)
          .Select(x => x.GetIPProperties())
          .OrderByDescending(x => x.GatewayAddresses.Any(y => !y.Address.Equals(IPAddress.Any)))
          .SelectMany(x => x.UnicastAddresses)
          .Select(x => x.Address)
          .Where(x => x.AddressFamily == AddressFamily.InterNetwork)
          .Where(x => !IPAddress.IsLoopback(x))
          .Where(x => !x.ToString().StartsWith("169.254"))
          .FirstOrDefault();

        if (address is null) return "127.0.0.1";

        return address.IsIPv4MappedToIPv6
          ? address.MapToIPv4().ToString()
          : address.ToString();
    }
}
