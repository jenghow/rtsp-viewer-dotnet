# AGENTS.md — RTSP .NET Viewer

## Build & Run

```bash
dotnet build          # Build the project
dotnet run            # Run the application
```

**Target:** `net9.0-windows` (WPF app, requires Windows)

**NuGet packages:**
- `CommunityToolkit.Mvvm` — MVVM framework (ObservableProperty, RelayCommand source generators)
- `LibVLCSharp.WPF` — Video player control for RTSP streams
- `VideoLAN.LibVLC.Windows` — Native VLC binaries

## Architecture

**Pattern:** MVVM (Model-View-ViewModel)

```
Models/          → StreamConfig, AppConfig (data classes)
ViewModels/      → MainViewModel, StreamViewModel, SettingsViewModel
Views/           → MainWindow, SettingsWindow, VideoView, VideoPlayerView
Services/        → ConfigService (JSON), StreamService (LibVLC), RecordingService
```

**Config path:** `%AppData%/RtspViewer/config.json`
**Recording path:** Configurable, defaults to `MyVideos/RtspRecordings`

## Dynamic Layout

Grid adapts to number of enabled streams:
- 1 stream → 1x1
- 2 streams → 2x1
- 3-4 streams → 2x2
- 5-6 streams → 3x2
- 7-8 streams → 4x2

Only streams with `IsEnabled=true` and non-empty RTSP URL are shown.

## WPF-Specific Gotchas

- `MainWindow_Loaded` and `SettingsButton_Click` are **async void** — always use `await`
- LibVLC operations must run on background threads via `Task.Run()` to avoid UI freeze
- Use `[ObservableProperty]` / `[RelayCommand]` source generators — do NOT manually implement INPC
- `IsAlternating` is NOT valid on DataGridRow triggers — use `AlternationCount` on DataGrid
- `CornerRadius` is NOT a property on StackPanel — wrap in Border
- `vlc:VideoView` is a native HwndHost with white background — set `Visibility="Collapsed"` until player is assigned

## Key Gotchas We Hit

- `.Result` / `.Wait()` on async LibVLC operations causes deadlocks — use `await` with `TaskCreationOptions.RunContinuationsAsynchronously`
- `MediaPlayer` is ambiguous between `System.Windows.Media` and `LibVLCSharp.Shared` — fully qualify as `LibVLCSharp.Shared.MediaPlayer`
- Test connection button on video cells caused confusion with record button — removed; use settings screen instead

## Startup Flow

1. On first launch (no `config.json`), settings window opens automatically
2. User configures streams and clicks Save
3. After settings window closes, streams load and playback begins
4. Subsequent launches skip settings → straight to playback

## Key Files

| File | Purpose |
|---|---|
| `Services/StreamService.cs` | LibVLC lifecycle, player creation, connection events, test connection |
| `Services/RecordingService.cs` | Per-stream recording, 24h rolling cleanup timer |
| `Services/ConfigService.cs` | JSON config read/write, `ConfigExists()` check |
| `ViewModels/MainViewModel.cs` | Startup flow (`InitializeStreamsAsync`), master record toggle |
| `ViewModels/StreamViewModel.cs` | Per-stream state: recording, connection status, error message |
| `Views/MainWindow.xaml.cs` | Dynamic grid builder (`PopulateVideoCells`) |
| `Views/VideoView.xaml` | Stream cell: video + red cross overlay + error banner |
| `Views/VideoPlayerView.xaml` | LibVLCSharp VideoView wrapper (collapsed until player assigned) |
