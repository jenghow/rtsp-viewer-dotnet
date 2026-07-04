using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LibVLCSharp.Shared;
using RtspViewer.ViewModels;

namespace RtspViewer.Views;

public partial class VideoPlayerView : UserControl
{
    private LibVLCSharp.Shared.MediaPlayer? _mediaPlayer;
    private StreamViewModel? _streamViewModel;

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
        Unloaded += VideoPlayerView_Unloaded;
        DataContextChanged += VideoPlayerView_DataContextChanged;
    }

    private void VideoPlayerView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is StreamViewModel oldVm)
        {
            oldVm.PropertyChanged -= StreamViewModel_PropertyChanged;
        }

        _streamViewModel = e.NewValue as StreamViewModel;

        if (_streamViewModel is not null)
        {
            _streamViewModel.PropertyChanged += StreamViewModel_PropertyChanged;
            TryAssignPlayer();
        }
    }

    private void VideoPlayerView_Loaded(object sender, RoutedEventArgs e)
    {
        TryAssignPlayer();
    }

    private void StreamViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(StreamViewModel.Player))
        {
            Dispatcher.InvokeAsync(TryAssignPlayer);
        }
    }

    private void TryAssignPlayer()
    {
        if (!IsLoaded) return;
        if (_streamViewModel?.Player is not { } player) return;
        if (_mediaPlayer == player) return;

        _mediaPlayer = player;
        VideoViewControl.Visibility = Visibility.Visible;
        VideoViewControl.MediaPlayer = _mediaPlayer;

        // Defer Play until after layout so the VideoView HwndHost has created its HWND.
        Dispatcher.InvokeAsync(() => _mediaPlayer?.Play(), DispatcherPriority.Render);
    }

    private void VideoPlayerView_Unloaded(object sender, RoutedEventArgs e)
    {
        if (_streamViewModel is not null)
        {
            _streamViewModel.PropertyChanged -= StreamViewModel_PropertyChanged;
            _streamViewModel = null;
        }

        VideoViewControl.MediaPlayer = null;
        _mediaPlayer = null;
    }
}
