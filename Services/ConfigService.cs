using System.IO;
using System.Text.Json;
using RtspViewer.Models;

namespace RtspViewer.Services;

public class ConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _configPath;

    public ConfigService()
    {
        var appDataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "RtspViewer");
        Directory.CreateDirectory(appDataPath);
        _configPath = Path.Combine(appDataPath, "config.json");
    }

    public bool ConfigExists() => File.Exists(_configPath);

    public AppConfig Load()
    {
        if (!File.Exists(_configPath))
            return CreateDefaultConfig();

        var json = File.ReadAllText(_configPath);
        return JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? CreateDefaultConfig();
    }

    public void Save(AppConfig config)
    {
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(_configPath, json);
    }

    private static AppConfig CreateDefaultConfig()
    {
        var config = new AppConfig();
        for (int i = 0; i < 8; i++)
        {
            config.Streams.Add(new StreamConfig
            {
                Id = Guid.NewGuid().ToString(),
                Name = $"Stream {i + 1}",
                RtspUrl = string.Empty,
                IsEnabled = false
            });
        }
        return config;
    }
}
