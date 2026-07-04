# AGENTS.md — RTSP .NET Viewer

## Build & Run

```bash
dotnet build          # Build the WPF app
dotnet run            # Run the application (Windows only)
```

**Target:** `net9.0-windows` (WPF app, requires Windows).

If a build fails with a missing generated file such as `RtspViewer_Content.g.cs`, run `dotnet clean` first.

**Publish:** `publish.bat` builds a self-contained `win-x64` release and packages it as `RtspViewer-win-x64.zip`.

**Release workflow:** `.github/workflows/release.yml` triggers on `v*.*.*` tags, runs `dotnet publish`, zips the output as `RtspViewer-<tag>-win-x64.zip`, and creates a GitHub Release with the zip attached.

**NuGet packages:**
- `CommunityToolkit.Mvvm` 8.4.0 — MVVM source generators (`[ObservableProperty]`, `[RelayCommand]`)
- `LibVLCSharp.WPF` 3.9.3 — WPF `VideoView` control
- `VideoLAN.LibVLC.Windows` 3.0.21 — native VLC binaries

## Architecture

**Pattern:** MVVM.

```
Models/          → AppConfig, StreamConfig
ViewModels/      → MainViewModel, SettingsViewModel, StreamViewModel
Views/           → MainWindow, SettingsWindow, VideoView, VideoPlayerView
Services/        → ConfigService, StreamService
```

**App entry point:** `App.xaml` → `MainWindow.xaml`.

**Config path:** `%AppData%/RtspViewer/config.json`.
`ConfigService` creates the directory and a default config with 8 disabled streams if the file is missing.

> **Note:** `config.example.json` includes `RecordingPath` and `MaxRetentionHours`, but `AppConfig` only deserializes `Streams`. Those fields are currently unused.

## Startup Flow

1. `MainWindow_Loaded` checks whether `config.json` exists.
2. If missing, it opens `SettingsWindow` modally.
3. `MainViewModel.LoadConfiguration()` loads the config into `StreamViewModel`s.
4. `MainWindow.PopulateVideoCells()` builds the video grid from enabled streams.
5. `MainViewModel.InitializeStreamsAsync()` initializes LibVLC and creates/assigns players.

Settings changes call `Cleanup()`, reset `IsInitialized`, then rerun load → populate → initialize.

## Dynamic Layout

Grid columns/rows are computed from enabled streams (`IsEnabled=true` and non-empty `RtspUrl`):

- 1 stream → 1×1
- 2 streams → 2×1
- 3–4 streams → 2×2
- 5–6 streams → 3×2
- 7–8 streams → 4×2

Max 8 streams total (enforced in `SettingsViewModel.AddStream`).

## WPF / LibVLC Gotchas

- `MainWindow_Loaded` and `SettingsButton_Click` are `async void` — always `await` the view-model calls.
- Initialize LibVLC on a background thread (`Task.Run`) to avoid blocking the UI.
- Use `[ObservableProperty]` / `[RelayCommand]` source generators for view-models. Do **not** manually implement `INotifyPropertyChanged` in new view-model code.
  - Exception: `StreamConfig` implements `INotifyPropertyChanged` manually so the settings `DataGrid` two-way bindings work.
- `MediaPlayer` is ambiguous between `System.Windows.Media` and `LibVLCSharp.Shared` — fully qualify as `LibVLCSharp.Shared.MediaPlayer`.
- `.Result` / `.Wait()` on async LibVLC operations causes deadlocks; use `await` with `TaskCreationOptions.RunContinuationsAsynchronously` where needed.
- `vlc:VideoView` is a native `HwndHost` with a white background. Keep `Visibility="Collapsed"` until a `MediaPlayer` is assigned.
- `VideoPlayerView` assigns the player only after the control is loaded and defers `Play()` with `DispatcherPriority.Render` so the `HwndHost` HWND exists first.
- `DataGrid` row alternation is controlled with `AlternationCount`, not `IsAlternating`.
- `CornerRadius` is a `Border` property, not `StackPanel` — wrap panels in a `Border` when rounding corners.
- Settings save relies on the code-behind `SaveButton_Click` setting `DialogResult = true`; the `SaveCommand` only writes the JSON.
