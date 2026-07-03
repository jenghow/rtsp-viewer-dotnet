using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RtspViewer.Models;

namespace RtspViewer.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly Services.ConfigService _configService = new();
    private AppConfig _config = new();

    [ObservableProperty]
    private ObservableCollection<StreamConfig> _streams = new();

    public string RecordingPath
    {
        get => _config.RecordingPath;
        set { _config.RecordingPath = value; OnPropertyChanged(); }
    }

    [RelayCommand]
    private void Load()
    {
        _config = _configService.Load();
        Streams.Clear();
        foreach (var stream in _config.Streams)
        {
            Streams.Add(stream);
        }
    }

    [RelayCommand]
    private void AddStream()
    {
        if (Streams.Count >= 8) return;

        var stream = new StreamConfig
        {
            Id = Guid.NewGuid().ToString(),
            Name = $"Stream {Streams.Count + 1}",
            RtspUrl = string.Empty,
            IsEnabled = false
        };
        Streams.Add(stream);
        _config.Streams.Add(stream);
    }

    [RelayCommand]
    private void RemoveStream(StreamConfig? stream)
    {
        if (stream is null) return;
        Streams.Remove(stream);
        _config.Streams.Remove(stream);
    }

    [RelayCommand]
    private void Save()
    {
        _config.Streams.Clear();
        foreach (var stream in Streams)
        {
            _config.Streams.Add(stream);
        }
        _configService.Save(_config);
    }
}
