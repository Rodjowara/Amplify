using Amplify.Amp;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Grpc.Net.Client;
using Maestro.Core.Errors;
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
    public event Action<AmpState>? StateChanged;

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

    private async Task HandshakeAsync(CancellationToken ct)
    {
        // TODO: IOptions?
        var request = new HandshakeRequest
        {
            SnapcastHost = GetLocalIpAddress(),
            SnapcastPort = _options.SnapcastPort,
        };

        var response = await _client.HandshakeAsync(request, deadline: Deadline, cancellationToken: ct);

        if (!response.Success)
            throw new MaestroException(ErrorCode.AMP_Unexpected, new { amp = _options.Host, message = response.Error });
    }

    internal async Task MonitorStateAsync()
    {
        var ct = _cancellation.Token;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await _channel.ConnectAsync(ct);

                await HandshakeAsync(ct);

                using var call = _client.MonitorState(new MonitorStateRequest(), cancellationToken: ct);
                await foreach (var response in call.ResponseStream.ReadAllAsync(ct))
                {
                    var state = new AmpState
                    {
                        IsOnline = true,
                        Volume = response.Volume
                    };

                    StateChanged?.Invoke(state);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (MaestroException) { }

            StateChanged?.Invoke(new AmpState { IsOnline = false });

            try { await Task.Delay(TimeSpan.FromMicroseconds(500), ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    public async Task SetVolumeAsync(uint volume, CancellationToken ct = default)
    {
        var request = new SetVolumeRequest()
        {
            Volume = volume
        };

        await _client.SetVolumeAsync(
            request,
            deadline: Deadline,
            cancellationToken: ct
        );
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
