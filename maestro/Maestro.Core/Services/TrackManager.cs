using Maestro.Core.Errors;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;

namespace Maestro.Core.Services;

public class TrackManager : ITrackManager
{
    private readonly List<Track> _tracks = new();

    public event Action<Track>? TrackAdded;
    public event Action<Track, int>? TrackRemoved;

    public Task<List<Track>> GetListAsync()
    {
        return Task.FromResult(_tracks.ToList());
    }

    public Task AddAsync(Track track)
    {
        ValidateTrack(track);

        _tracks.Add(track);

        TrackAdded?.Invoke(track);

        return Task.CompletedTask;
    }

    // TODO: we use string id we got from spotify, but myb it would be better to use Guid?
    public Task RemoveAsync(string id)
    {
        var index = _tracks.FindIndex(x => x.Id == id);
        if (index >= 0)
        {
            var track = _tracks[index];
            _tracks.RemoveAt(index);

            TrackRemoved?.Invoke(track, index);
        }

        return Task.CompletedTask;
    }

    public Task<Track?> GetNextAsync(string currentId)
    {
        var currentIndex = _tracks.FindIndex(x => x.Id == currentId);
        var nextIndex = currentIndex + 1;
        if (currentIndex < 0 || nextIndex >= _tracks.Count)
            return Task.FromResult<Track?>(null);

        return Task.FromResult<Track?>(_tracks[nextIndex]);
    }

    internal void ValidateTrack(Track track)
    {
        if (_tracks.Any(x => x.Id == track.Id))
        {
            throw new MaestroException(ErrorCode.TRACK_AlreadyAdded, new { title = track.Title });
        }
    }
}
