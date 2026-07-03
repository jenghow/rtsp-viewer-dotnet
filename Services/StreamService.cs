using LibVLCSharp.Shared;
using RtspViewer.Models;

namespace RtspViewer.Services;

public class StreamService : IDisposable
{
    private LibVLC? _libVLC;
    private readonly Dictionary<string, MediaPlayer> _players = new();

    public event Action<string, string>? StreamStatusChanged;
    public event Action<string, bool>? ConnectionStateChanged;

    public void Initialize()
    {
        Core.Initialize();
        _libVLC = new LibVLC(
            "--network-caching=300",
            "--rtsp-tcp",
            "--no-video-title-show"
        );
    }

    public MediaPlayer? CreatePlayer(StreamConfig stream)
    {
        if (_libVLC is null) return null;

        if (string.IsNullOrWhiteSpace(stream.RtspUrl))
            return null;

        var media = new Media(_libVLC, new Uri(stream.RtspUrl));
        var player = new MediaPlayer(media);

        player.Playing += (s, e) =>
        {
            ConnectionStateChanged?.Invoke(stream.Id, true);
            StreamStatusChanged?.Invoke(stream.Id, "Playing");
        };

        player.Stopped += (s, e) =>
        {
            StreamStatusChanged?.Invoke(stream.Id, "Stopped");
        };

        player.EncounteredError += (s, e) =>
        {
            ConnectionStateChanged?.Invoke(stream.Id, false);
            StreamStatusChanged?.Invoke(stream.Id, "Connection Failed");
        };

        _players[stream.Id] = player;
        return player;
    }

    public void Play(string streamId)
    {
        if (_players.TryGetValue(streamId, out var player))
        {
            player.Play();
            StreamStatusChanged?.Invoke(streamId, "Connecting...");
        }
    }

    public void Stop(string streamId)
    {
        if (_players.TryGetValue(streamId, out var player))
        {
            player.Stop();
        }
    }

    public void StopAll()
    {
        foreach (var player in _players.Values)
        {
            player.Stop();
        }
    }

    public MediaPlayer? GetPlayer(string streamId)
    {
        return _players.TryGetValue(streamId, out var player) ? player : null;
    }

    public LibVLC? GetLibVLC() => _libVLC;

    public string? GetStreamMRL(string streamId)
    {
        if (_players.TryGetValue(streamId, out var player) && player.Media is not null)
            return player.Media.Mrl;
        return null;
    }

    public async Task<bool> TestConnectionAsync(string rtspUrl, CancellationToken cancellationToken = default)
    {
        if (_libVLC is null || string.IsNullOrWhiteSpace(rtspUrl))
            return false;

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Media? media = null;
        MediaPlayer? testPlayer = null;

        try
        {
            media = new Media(_libVLC, new Uri(rtspUrl));
            testPlayer = new MediaPlayer(media);

            var timeout = TimeSpan.FromSeconds(5);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(timeout);

            testPlayer.Playing += (s, e) =>
            {
                tcs.TrySetResult(true);
            };

            testPlayer.EncounteredError += (s, e) =>
            {
                tcs.TrySetResult(false);
            };

            cts.Token.Register(() =>
            {
                tcs.TrySetResult(false);
            });

            testPlayer.Play();

            return await tcs.Task.ConfigureAwait(false);
        }
        catch
        {
            return false;
        }
        finally
        {
            testPlayer?.Stop();
            testPlayer?.Dispose();
            media?.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var player in _players.Values)
        {
            player.Stop();
            player.Dispose();
        }
        _players.Clear();
        _libVLC?.Dispose();
        _libVLC = null;
    }
}
