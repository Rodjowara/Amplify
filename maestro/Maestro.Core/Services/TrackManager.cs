using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class TrackManager : ITrackManager
{
    private readonly List<Track> _tracks = new();

    public event Action<Track>? TrackAdded;
    public event Action<Track>? TrackRemoved;

    public Task<Track?> GetAsync(string id)
    {
        var track = _tracks.Find(x => x.Id == id);

        return Task.FromResult(track);
    }

    public Task AddAsync(Track track)
    {
        ValidateTrack(track);

        _tracks.Add(track);

        TrackAdded?.Invoke(track);

        return Task.CompletedTask;
    }

    // TODO: we use string id we get from spotify, but myb it would be better to use Guid?
    public Task RemoveAsync(string id)
    {
        var track = _tracks.Find(x => x.Id == id);
        if (track is not null)
        {
            _tracks.Remove(track);

            TrackRemoved?.Invoke(track);
        }

        return Task.CompletedTask;
    }

    internal void ValidateTrack(Track track)
    {
        if (_tracks.Any(x => x.Id == track.Id))
        {
            throw new MaestroException(ErrorCode.TRACK_AlreadyAdded, new { title = track.Title });
        }
    }
}
