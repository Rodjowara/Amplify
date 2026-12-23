using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Errors;
using Maestro.Core.Services.Snapcast;

namespace Maestro.Core.Services.Playback;

public sealed class LocalFileSource(SnapcastOptions stream, SnapcastServer server, ErrorReporter errors) : IPlaybackSource, IAsyncDisposable
{
    // Makes sure only one PlayAsync/Stop runs at a time.
    private readonly SemaphoreSlim _lock = new(1, 1);

    private CancellationTokenSource? _playback;
    private Task _pump = Task.CompletedTask;

    private Track? _track;
    private TimeSpan _startOffset;
    private readonly Stopwatch _sinceStart = new();

    public event Action? TrackFinished;

    public async Task PlayAsync(Track track, CancellationToken ct = default)
    {
        if (!track.Location.IsFile)
            throw new ArgumentException($"LocalFileSource can only play file URIs, got '{track.Location}'.", nameof(track));
        if (!File.Exists(track.Location.LocalPath))
            throw new MaestroException(ErrorCode.FileNotFound, new { path = track.Location.LocalPath });

        await _lock.WaitAsync(ct);
        try
        {
            await StopCoreAsync();
            _track = track;
            _startOffset = TimeSpan.Zero;
            StartCore(track);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task PauseAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_playback is null)
                return;
            var position = Position;
            await StopCoreAsync();
            _startOffset = position;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task ResumeAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (_track is null || _playback is not null)
                return;
            StartCore(_track);
        }
        finally
        {
            _lock.Release();
        }
    }

    public TimeSpan Position
    {
        get
        {
            if (_playback is null)
                return _startOffset;
            var played = _sinceStart.Elapsed - TimeSpan.FromMilliseconds(stream.BufferMilliseconds);
            return played > TimeSpan.Zero ? _startOffset + played : _startOffset;
        }
    }

    public async Task SeekAsync(TimeSpan position, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var wasPlaying = _playback is not null;
            await StopCoreAsync();
            _startOffset = position;
            if (wasPlaying && _track is not null)
                StartCore(_track);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Stops the current track, if any.</summary>
    public async Task StopAsync()
    {
        await _lock.WaitAsync();
        try
        {
            await StopCoreAsync();
            _track = null;
        }
        finally { _lock.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _lock.Dispose();
    }

    /// <summary>Plays <paramref name="track"/> from <see cref="_startOffset"/>.</summary>
    private void StartCore(Track track)
    {
        var ffmpeg = StartFfmpeg(track.Location.LocalPath, _startOffset);

        _sinceStart.Restart();
        _playback = new CancellationTokenSource();
        // Runs in the background until the track ends or is replaced/stopped.
        _pump = PumpAsync(ffmpeg, _playback.Token);
    }

    private async Task StopCoreAsync()
    {
        if (_playback is null)
            return;
        _playback.Cancel();
        await _pump;
        _playback.Dispose();
        _playback = null;
        server.Flush();
    }

    /// <summary>Reads the length of an audio file with ffprobe. Returns zero if ffprobe can't tell.</summary>
    public static async Task<TimeSpan> ReadDurationAsync(string path, CancellationToken ct = default)
    {
        using var ffprobe = StartProcess("ffprobe", ["-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path]);
        var output = await ffprobe.StandardOutput.ReadToEndAsync(ct);
        await ffprobe.WaitForExitAsync(ct);
        return double.TryParse(output, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            ? TimeSpan.FromSeconds(seconds)
            : TimeSpan.Zero;
    }

    /// <summary>Starts ffmpeg so that it writes the decoded file, from <paramref name="startOffset"/> on, to stdout as raw PCM in the stream's format.</summary>
    private Process StartFfmpeg(string path, TimeSpan startOffset)
    {
        // -re: read at real-time speed, so the whole file isn't pushed into the socket at once.
        // -ss before -i: seek in the input, so resuming doesn't decode everything before the offset.
        // -vn: ignore video streams (e.g. album art embedded in mp3/m4a).
        // s16le: signed 16-bit little-endian PCM, which matches sampleformat ...:16:...
        string[] args =
        [
            "-hide_banner", "-loglevel", "error",
            "-re", "-ss", startOffset.TotalSeconds.ToString(CultureInfo.InvariantCulture),
            "-i", path, "-vn",
            "-f", $"s{stream.BitDepth}le",
            "-ar", stream.SampleRate.ToString(),
            "-ac", stream.Channels.ToString(),
            "pipe:1",
        ];
        return StartProcess("ffmpeg", args);
    }

    private static Process StartProcess(string fileName, string[] args)
    {
        var info = new ProcessStartInfo(fileName)
        {
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        };
        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        try
        {
            return Process.Start(info) ?? throw new InvalidOperationException($"Could not start {fileName}.");
        }
        catch (Win32Exception ex)
        {
            throw new MaestroException(ErrorCode.FfmpegNotFound, new { message = ex.Message }, ex);
        }
    }

    private async Task PumpAsync(Process ffmpeg, CancellationToken ct)
    {
        var finished = false;
        using (ffmpeg)
        {
            try
            {
                await Task.Run(() => server.SendAsync(ffmpeg.StandardOutput.BaseStream, ct), ct);
                finished = !ct.IsCancellationRequested;
            }
            catch (OperationCanceledException)
            {
                // Expects playback to be replaced or stopped
            }
            catch (IOException ex)
            {
                errors.Report(new MaestroException(ErrorCode.StreamInterrupted, new { message = ex.Message }, ex));
            }
            finally
            {
                if (!ffmpeg.HasExited)
                    ffmpeg.Kill(entireProcessTree: true);
            }
        }

        if (finished)
            TrackFinished?.Invoke();
    }
}
