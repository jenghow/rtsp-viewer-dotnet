using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RtspViewer.Models;

namespace RtspViewer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly Services.ConfigService _configService = new();
    private readonly Services.StreamService _streamService = new();

    [ObservableProperty]
    private ObservableCollection<StreamViewModel> _streams = new();

    [ObservableProperty]
    private bool _isInitialized;

    public void LoadConfiguration()
    {
        var config = _configService.Load();
        Streams.Clear();

        foreach (var stream in config.Streams)
        {
            var svm = new StreamViewModel(stream, _streamService);
            Streams.Add(svm);
        }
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
                stream.Status = "Connecting...";
            }
        }
    }

    public void Cleanup()
    {
        _streamService.StopAll();
        _streamService.Dispose();
    }
}
