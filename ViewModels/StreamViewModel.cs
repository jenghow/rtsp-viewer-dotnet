using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using RtspViewer.Models;
using RtspViewer.Services;

namespace RtspViewer.ViewModels;

public partial class StreamViewModel : ObservableObject
{
    private readonly StreamService _streamService;
    private readonly RecordingService _recordingService;

    public StreamConfig Config { get; }
    public int Index { get; set; }

    [ObservableProperty]
    private MediaPlayer? _player;

    [ObservableProperty]
    private string _status = "Idle";

    [ObservableProperty]
    private bool _isRecording;

    [ObservableProperty]
    private bool _isConnected = true;

    [ObservableProperty]
    private bool _isTestingConnection;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public StreamViewModel(StreamConfig config, StreamService streamService, RecordingService recordingService)
    {
        Config = config;
        _streamService = streamService;
        _recordingService = recordingService;

        _recordingService.RecordingStateChanged += (id, recording) =>
        {
            if (id == Config.Id)
                IsRecording = recording;
        };

        _streamService.ConnectionStateChanged += (id, connected) =>
        {
            if (id == Config.Id)
            {
                IsConnected = connected;
                if (!connected)
                    ErrorMessage = "Connection failed";
                else
                    ErrorMessage = string.Empty;
            }
        };

        _streamService.StreamStatusChanged += (id, status) =>
        {
            if (id == Config.Id)
                Status = status;
        };
    }

    [RelayCommand]
    private void ToggleRecording()
    {
        if (IsRecording)
            _recordingService.StopRecording(Config.Id);
        else
            _recordingService.StartRecording(Config);
    }

    [RelayCommand]
    private void Play()
    {
        if (Player is not null)
        {
            IsConnected = true;
            Player.Play();
            Status = "Connecting...";
        }
    }

    [RelayCommand]
    private void Stop()
    {
        if (Player is not null)
        {
            Player.Stop();
            Status = "Stopped";
        }
    }

    [RelayCommand]
    private async Task TestConnection()
    {
        if (string.IsNullOrWhiteSpace(Config.RtspUrl))
        {
            IsConnected = false;
            Status = "No URL";
            return;
        }

        IsTestingConnection = true;
        Status = "Testing...";

        try
        {
            var result = await _streamService.TestConnectionAsync(Config.RtspUrl);
            IsConnected = result;
            Status = result ? "Connected" : "Failed";
        }
        catch
        {
            IsConnected = false;
            Status = "Failed";
        }
        finally
        {
            IsTestingConnection = false;
        }
    }
}
