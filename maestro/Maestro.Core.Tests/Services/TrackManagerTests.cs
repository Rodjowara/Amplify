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
}
