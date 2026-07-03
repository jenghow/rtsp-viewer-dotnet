using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using LibVLCSharp.Shared;
using RtspViewer.Models;

namespace RtspViewer.Services;

public class RecordingService : IDisposable
{
    private readonly ConcurrentDictionary<string, Recorder> _recorders = new();
    private readonly StreamService _streamService;
    private System.Threading.Timer? _cleanupTimer;
    private string _recordingPath = string.Empty;
    private int _maxRetentionHours = 24;

    public event Action<string, bool>? RecordingStateChanged;
    public bool IsAnyRecording => !_recorders.IsEmpty;

    public RecordingService(StreamService streamService)
    {
        _streamService = streamService;
    }

    public void Configure(string recordingPath, int maxRetentionHours)
    {
        _recordingPath = recordingPath;
        _maxRetentionHours = maxRetentionHours;
        Directory.CreateDirectory(_recordingPath);
    }

    public void StartCleanupTimer()
    {
        _cleanupTimer = new System.Threading.Timer(
            _ => CleanupOldRecordings(),
            null,
            TimeSpan.FromMinutes(5),
            TimeSpan.FromMinutes(5));
    }

    public bool StartRecording(StreamConfig stream)
    {
        if (_recorders.ContainsKey(stream.Id))
            return false;

        var libVLC = _streamService.GetLibVLC();
        var mrl = _streamService.GetStreamMRL(stream.Id);
        if (libVLC is null || mrl is null) return false;

        var safeName = string.Join("_",
            stream.Name.Split(Path.GetInvalidFileNameChars()));
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var fileName = $"{safeName}_{timestamp}.mp4";
        var filePath = Path.Combine(_recordingPath, fileName);

        var recorder = new Recorder(libVLC, mrl, filePath);
        if (recorder.Start())
        {
            _recorders[stream.Id] = recorder;
            RecordingStateChanged?.Invoke(stream.Id, true);
            return true;
        }

        recorder.Dispose();
        return false;
    }

    public bool StopRecording(string streamId)
    {
        if (!_recorders.TryRemove(streamId, out var recorder))
            return false;

        recorder.Stop();
        recorder.Dispose();
        RecordingStateChanged?.Invoke(streamId, false);
        return true;
    }

    public void StopAll()
    {
        foreach (var kvp in _recorders)
        {
            kvp.Value.Stop();
            kvp.Value.Dispose();
            RecordingStateChanged?.Invoke(kvp.Key, false);
        }
        _recorders.Clear();
    }

    public bool IsRecording(string streamId) => _recorders.ContainsKey(streamId);

    private void CleanupOldRecordings()
    {
        if (string.IsNullOrEmpty(_recordingPath) || !Directory.Exists(_recordingPath))
            return;

        var cutoff = DateTime.Now.AddHours(-_maxRetentionHours);
        var files = Directory.GetFiles(_recordingPath, "*.mp4");

        foreach (var file in files)
        {
            var fileInfo = new FileInfo(file);
            if (fileInfo.LastWriteTime < cutoff)
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to delete old recording: {ex.Message}");
                }
            }
        }
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
        StopAll();
    }
}

internal class Recorder : IDisposable
{
    private readonly LibVLC _libVLC;
    private readonly string _mrl;
    private readonly string _filePath;
    private MediaPlayer? _recordingPlayer;

    public Recorder(LibVLC libVLC, string mrl, string filePath)
    {
        _libVLC = libVLC;
        _mrl = mrl;
        _filePath = filePath;
    }

    public bool Start()
    {
        try
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var sout = $":sout=#transcode{{vcodec=h264,acodec=mpga,ab=128,channels=2,samplerate=44100}}:file{{dst={_filePath}}}";
            var media = new Media(_libVLC, new Uri(_mrl), sout);
            _recordingPlayer = new MediaPlayer(media);
            _recordingPlayer.Play();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public void Stop()
    {
        _recordingPlayer?.Stop();
    }

    public void Dispose()
    {
        _recordingPlayer?.Stop();
        _recordingPlayer?.Dispose();
        _recordingPlayer = null;
    }
}
