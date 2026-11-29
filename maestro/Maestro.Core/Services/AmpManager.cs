using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using System.Net;
using System.Net.Sockets;

namespace Maestro.Core.Services;

public class AmpManager : IAmpManager, IDisposable
{
    private readonly Dictionary<Guid, AmpConnection> _connections = new();
    public event Action<AmpConnection>? Added;
    public event Action<AmpConnection>? Removed;

    public Task AddAsync(string name, string ip)
    {
        ValidateIpAddress(ip);

        var amp = new Amp(name, ip);

        var connection = new AmpConnection(amp, new AmpConnectionOptions
        {
            ConnectionString = new Uri($"http://{ip}:50051"),
            SnapcastPort = 1704
        });

        _connections.Add(connection.Amp.Id, connection);

        Added?.Invoke(connection);

        _ = connection.MonitorStateAsync();

        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid id)
    {
        if (!_connections.Remove(id, out var connection)) return Task.CompletedTask;

        connection.Dispose();

        Removed?.Invoke(connection);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        foreach (var connection in _connections.Values)
        {
            connection.Dispose();
        }

        _connections.Clear();
    }

    // TODO: test
    private void ValidateIpAddress(string ip)
    {
        if (!IPAddress.TryParse(ip, out var address)
            || address.AddressFamily != AddressFamily.InterNetwork
            || address.ToString() != ip)
        {
            throw new MaestroException(ErrorCode.AMP_InvalidAddress, new { address = ip });
        }

        if (_connections.Values.Any(x => x.Amp.Ip == ip))
        {
            throw new MaestroException(ErrorCode.AMP_AlreadyAdded, new { address = ip });
        }
    }
}
