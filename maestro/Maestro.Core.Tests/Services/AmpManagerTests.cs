using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Services;
using Moq;

namespace Maestro.Core.Tests.Services;

public class AmpManagerTests : IDisposable
{
    private readonly AmpManager _manager = new(Mock.Of<IPlaybackManager>(), new ErrorReporter());
    private readonly List<AmpConnection> _added = [];

    public AmpManagerTests() => _manager.Added += _added.Add;

    public void Dispose() => _manager.Dispose();

    [Theory]
    [InlineData("")]
    [InlineData("amp")]
    [InlineData("256.0.0.1")]
    [InlineData("192.168.1")]
    [InlineData("::1")]
    [InlineData(" 10.0.0.1")]
    [InlineData("10.0.0.1:5000")]
    public async Task AddAsync_InvalidIp_ThrowsInvalidAddress(string ip)
    {
        var exception = await Assert.ThrowsAsync<MaestroException>(() => _manager.AddAsync("amp", ip));

        Assert.Equal(ErrorCode.AMP_InvalidAddress, exception.Code);
        Assert.Empty(_added);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AddAsync_EmptyName_ThrowsEmptyName(string name)
    {
        var exception = await Assert.ThrowsAsync<MaestroException>(() => _manager.AddAsync(name, "127.0.0.1"));

        Assert.Equal(ErrorCode.AMP_EmptyName, exception.Code);
        Assert.Empty(_added);
    }

    [Fact]
    public async Task AddAsync_DuplicateIp_ThrowsAlreadyAdded()
    {
        await _manager.AddAsync("left", "127.0.0.1");

        var exception = await Assert.ThrowsAsync<MaestroException>(() => _manager.AddAsync("right", "127.0.0.1"));

        Assert.Equal(ErrorCode.AMP_AlreadyAdded, exception.Code);
        Assert.Single(_added);
    }

    [Fact]
    public async Task AddAsync_DuplicateNameIgnoringCase_ThrowsNameTaken()
    {
        await _manager.AddAsync("Left", "127.0.0.1");

        var exception = await Assert.ThrowsAsync<MaestroException>(() => _manager.AddAsync("left", "127.0.0.2"));

        Assert.Equal(ErrorCode.AMP_NameTaken, exception.Code);
        Assert.Single(_added);
    }

    [Fact]
    public async Task AddAsync_UnreachableAmp_IsAddedAsOffline()
    {
        await _manager.AddAsync("left", "127.0.0.1");

        var connection = Assert.Single(_added);
        Assert.False(connection.IsConnected);
    }
}
