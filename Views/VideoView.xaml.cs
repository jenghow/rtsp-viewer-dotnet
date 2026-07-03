using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RtspViewer.ViewModels;

namespace RtspViewer.Views;

public partial class VideoView : UserControl
{
    public VideoView(StreamViewModel stream)
    {
        InitializeComponent();
        DataContext = stream;

        stream.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(StreamViewModel.IsRecording))
            {
                RecordIndicator.Fill = stream.IsRecording
                    ? Brushes.Red
                    : Brushes.Gray;
            }
            else if (e.PropertyName == nameof(StreamViewModel.IsConnected))
            {
                ConnectionFailedOverlay.Visibility = stream.IsConnected
                    ? Visibility.Collapsed
                    : Visibility.Visible;

                StatusText.Foreground = stream.IsConnected
                    ? Brushes.LightGreen
                    : Brushes.Red;

                UpdateErrorMessage(stream);
            }
            else if (e.PropertyName == nameof(StreamViewModel.ErrorMessage))
            {
                UpdateErrorMessage(stream);
            }
        };

        // Set initial state
        ConnectionFailedOverlay.Visibility = stream.IsConnected
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void UpdateErrorMessage(StreamViewModel stream)
    {
        if (!stream.IsConnected && !string.IsNullOrEmpty(stream.ErrorMessage))
        {
            ErrorMessageText.Text = stream.ErrorMessage;
            ErrorMessageBorder.Visibility = Visibility.Visible;
        }
        else
        {
            ErrorMessageBorder.Visibility = Visibility.Collapsed;
        }
    }
}
