using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RtspViewer.Models;

namespace RtspViewer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly Services.ConfigService _configService = new();
    private readonly Services.StreamService _streamService = new();
    private readonly Services.RecordingService _recordingService;

    [ObservableProperty]
    private ObservableCollection<StreamViewModel> _streams = new();

    [ObservableProperty]
    private bool _isMasterRecording;

    [ObservableProperty]
    private string _currentTime = string.Empty;

    [ObservableProperty]
    private bool _isInitialized;

    public MainViewModel()
    {
        _recordingService = new Services.RecordingService(_streamService);
    }

    public void LoadConfiguration()
    {
        var config = _configService.Load();
        Streams.Clear();

        foreach (var stream in config.Streams)
        {
            var svm = new StreamViewModel(stream, _streamService, _recordingService);
            Streams.Add(svm);
        }

        _recordingService.Configure(config.RecordingPath, config.MaxRetentionHours);
        _recordingService.StartCleanupTimer();
    }

    public async Task InitializeStreamsAsync()
    {
        if (IsInitialized) return;

        await Task.Run(() =>
        {
            _streamService.Initialize();
        });

        IsInitialized = true;

        var enabledStreams = Streams
            .Where(s => s.Config.IsEnabled && !string.IsNullOrWhiteSpace(s.Config.RtspUrl))
            .ToList();

        foreach (var stream in enabledStreams)
        {
            var player = await Task.Run(() => _streamService.CreatePlayer(stream.Config));
            if (player is not null)
            {
                stream.Player = player;
                await Task.Run(() => player.Play());
                stream.Status = "Connecting...";
            }
        }
    }

    [RelayCommand]
    private void ToggleMasterRecording()
    {
        IsMasterRecording = !IsMasterRecording;

        foreach (var stream in Streams)
        {
            if (stream.Config.IsEnabled)
            {
                if (IsMasterRecording)
                    _recordingService.StartRecording(stream.Config);
                else
                    _recordingService.StopRecording(stream.Config.Id);
            }
        }
    }

    [RelayCommand]
    private void Cleanup()
    {
        _streamService.StopAll();
        _recordingService.StopAll();
        _recordingService.Dispose();
        _streamService.Dispose();
    }
}
