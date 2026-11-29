using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using Maestro.Core.Interfaces;
using Maestro.Core.Models;
using Maestro.Core.Errors;
using Maestro.Core.Services.Snapcast;

namespace Maestro.Core.Services.Playback;

/// <summary>
/// Plays local audio files: ffmpeg decodes the file to raw PCM in the format described by
/// <see cref="SnapcastStreamOptions"/>, and <see cref="NativeSnapServer"/> streams it to the clients.
/// Needs <c>ffmpeg</c> on the PATH.
/// </summary>
public sealed class LocalFileSource(SnapcastStreamOptions stream, NativeSnapServer server) : IPlaybackSource, IAsyncDisposable
{
    private static readonly TimeSpan ChunkDuration = TimeSpan.FromMilliseconds(20);

    // Makes sure only one PlayAsync/Stop runs at a time.
    private readonly SemaphoreSlim _lock = new(1, 1);

    private CancellationTokenSource? _playback;
    private Task _pump = Task.CompletedTask;

    private Track? _track;
    // Frames of the current track sent to the server so far. Resume continues from here.
    private long _framesSent;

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
            _framesSent = 0;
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
            await StopCoreAsync();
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

    /// <summary>Plays <paramref name="track"/> from <see cref="_framesSent"/>.</summary>
    private void StartCore(Track track)
    {
        var ffmpeg = StartFfmpeg(track.Location.LocalPath, TimeSpan.FromSeconds((double)_framesSent / stream.SampleRate));
        _playback = new CancellationTokenSource();
        // Runs in the background until the track ends or is replaced/stopped.
        _pump = PumpAsync(ffmpeg, _playback.Token);
    }

    private async Task StopCoreAsync()
    {
        _playback?.Cancel();
        await _pump; // PumpAsync never throws, so this just waits for cleanup.
        _playback?.Dispose();
        _playback = null;
    }

    /// <summary>Starts ffmpeg so that it writes the decoded file, from <paramref name="startOffset"/> on, to stdout as raw PCM in the stream's format.</summary>
    private Process StartFfmpeg(string path, TimeSpan startOffset)
    {
        var info = new ProcessStartInfo("ffmpeg")
        {
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        };

        // -ss before -i: seek in the input, so resuming doesn't decode everything before the offset.
        // -vn: ignore video streams (e.g. album art embedded in mp3/m4a).
        string[] args =
        [
            "-hide_banner", "-loglevel", "error",
            "-ss", startOffset.TotalSeconds.ToString(CultureInfo.InvariantCulture),
            "-i", path, "-vn",
            "-f", $"s{stream.BitDepth}le",
            "-ar", stream.SampleRate.ToString(),
            "-ac", stream.Channels.ToString(),
            "pipe:1",
        ];
        foreach (var arg in args)
            info.ArgumentList.Add(arg);

        try
        {
            return Process.Start(info) ?? throw new InvalidOperationException("Could not start ffmpeg.");
        }
        catch (Win32Exception ex)
        {
            throw new MaestroException(ErrorCode.FfmpegNotFound, new { message = ex.Message }, ex);
        }
    }

    /// <summary>
    /// Sends ffmpeg's PCM to the server chunk by chunk until the file ends or playback is cancelled.
    /// The server paces the sends, so ffmpeg is held back by its full stdout pipe.
    /// </summary>
    private async Task PumpAsync(Process ffmpeg, CancellationToken ct)
    {
        using (ffmpeg)
        {
            try
            {
                var output = ffmpeg.StandardOutput.BaseStream;
                var chunk = new byte[(int)(stream.SampleRate * ChunkDuration.TotalSeconds) * stream.BytesPerFrame];
                while (true)
                {
                    var read = await output.ReadAtLeastAsync(chunk, chunk.Length, throwOnEndOfStream: false, ct);
                    var wholeFrameBytes = read - read % stream.BytesPerFrame;
                    if (wholeFrameBytes == 0)
                        break;
                    await server.SendAsync(chunk.AsMemory(0, wholeFrameBytes), ct);
                    _framesSent += wholeFrameBytes / stream.BytesPerFrame;
                }
            }
            catch (OperationCanceledException)
            {
                // Expects playback to be replaced or stopped
            }
            finally
            {
                if (!ffmpeg.HasExited)
                    ffmpeg.Kill(entireProcessTree: true);
            }
        }
    }
}
