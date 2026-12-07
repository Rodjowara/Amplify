using Maestro.Core.Errors;
using Maestro.Core.Models;
using Maestro.Core.Services;

namespace Maestro.Core.Tests.Services;

public class TrackManagerTests
{
    private readonly TrackManager _manager = new();
    private readonly List<Track> _added = [];

    public TrackManagerTests()
    {
        _manager.TrackAdded += _added.Add;
    }

    [Fact]
    public async Task AddAsync_SameTrackTwice_ThrowsAlreadyAdded()
    {
        var track = new Track("id", "title", new Uri("spotify:track:123"));
        await _manager.AddAsync(track);

        var exception = await Assert.ThrowsAsync<MaestroException>(() => _manager.AddAsync(track));

        Assert.Equal(ErrorCode.TRACK_AlreadyAdded, exception.Code);
        Assert.Single(_added);
    }

    [Fact]
    public async Task GetNextAsync_ReturnsTrackAfterCurrent()
    {
        var first = new Track("first", "First", new Uri("spotify:track:1"));
        var second = new Track("second", "Second", new Uri("spotify:track:2"));
        await _manager.AddAsync(first);
        await _manager.AddAsync(second);

        Assert.Equal(second, await _manager.GetNextAsync(first.Id));
    }

    [Fact]
    public async Task GetNextAsync_LastTrack_ReturnsNull()
    {
        var track = new Track("id", "title", new Uri("spotify:track:123"));
        await _manager.AddAsync(track);

        Assert.Null(await _manager.GetNextAsync(track.Id));
    }

    [Fact]
    public async Task GetNextAsync_UnknownTrack_ReturnsNull()
    {
        await _manager.AddAsync(new Track("id", "title", new Uri("spotify:track:123")));

        Assert.Null(await _manager.GetNextAsync("unknown"));
    }
}
