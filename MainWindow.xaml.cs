using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using RtspViewer.ViewModels;
using RtspViewer.Views;

namespace RtspViewer;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clockTimer;
    private readonly Services.ConfigService _configService = new();
    private MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();

        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += (s, e) =>
        {
            ClockText.Text = DateTime.Now.ToString("HH:mm:ss");
        };
        _clockTimer.Start();
        ClockText.Text = DateTime.Now.ToString("HH:mm:ss");

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (!_configService.ConfigExists())
        {
            var settingsWindow = new SettingsWindow
            {
                Owner = this
            };
            settingsWindow.ShowDialog();
        }

        ViewModel.LoadConfiguration();
        PopulateVideoCells();
        await ViewModel.InitializeStreamsAsync();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        ViewModel.CleanupCommand.Execute(null);
    }

    private void PopulateVideoCells()
    {
        VideoGrid.Children.Clear();
        VideoGrid.ColumnDefinitions.Clear();
        VideoGrid.RowDefinitions.Clear();

        var enabledStreams = ViewModel.Streams
            .Where(s => s.Config.IsEnabled && !string.IsNullOrWhiteSpace(s.Config.RtspUrl))
            .ToList();

        int count = enabledStreams.Count;
        if (count == 0) return;

        int columns, rows;

        if (count == 1)
        {
            columns = 1;
            rows = 1;
        }
        else if (count == 2)
        {
            columns = 2;
            rows = 1;
        }
        else if (count <= 4)
        {
            columns = 2;
            rows = 2;
        }
        else if (count <= 6)
        {
            columns = 3;
            rows = 2;
        }
        else
        {
            columns = 4;
            rows = 2;
        }

        for (int c = 0; c < columns; c++)
            VideoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        for (int r = 0; r < rows; r++)
            VideoGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        for (int i = 0; i < count; i++)
        {
            var stream = enabledStreams[i];
            stream.Index = i;

            int col = i % columns;
            int row = i / columns;

            var videoView = new VideoView(stream);

            Grid.SetColumn(videoView, col);
            Grid.SetRow(videoView, row);

            VideoGrid.Children.Add(videoView);
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private async void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow
        {
            Owner = this
        };
        settingsWindow.ShowDialog();

        // Reload configuration after settings change
        ViewModel.CleanupCommand.Execute(null);
        ViewModel.IsInitialized = false;
        ViewModel.LoadConfiguration();
        PopulateVideoCells();
        await ViewModel.InitializeStreamsAsync();
    }
}
