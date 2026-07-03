using System.Windows;
using System.Windows.Controls;
using LibVLCSharp.Shared;
using RtspViewer.ViewModels;

namespace RtspViewer.Views;

public partial class VideoPlayerView : UserControl
{
    private LibVLCSharp.Shared.MediaPlayer? _mediaPlayer;

    public static readonly DependencyProperty StreamIdProperty =
        DependencyProperty.Register(
            nameof(StreamId),
            typeof(string),
            typeof(VideoPlayerView),
            new PropertyMetadata(string.Empty));

    public string StreamId
    {
        get => (string)GetValue(StreamIdProperty);
        set => SetValue(StreamIdProperty, value);
    }

    public VideoPlayerView()
    {
        InitializeComponent();
        Loaded += VideoPlayerView_Loaded;
    }

    private void VideoPlayerView_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is StreamViewModel stream && stream.Player is not null)
        {
            _mediaPlayer = stream.Player;
            VideoViewControl.MediaPlayer = _mediaPlayer;
            VideoViewControl.Visibility = Visibility.Visible;
        }
    }
}
