using System.IO;

namespace RtspViewer.Models;

public class AppConfig
{
    public List<StreamConfig> Streams { get; set; } = new();
    public string RecordingPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
        "RtspRecordings");
    public int MaxRetentionHours { get; set; } = 24;
}
