using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DesktopMediaPlayer.Contracts;
using SeekOrigin = DesktopMediaPlayer.Contracts.SeekOrigin;
using DesktopMediaPlayer.Platform;
using DesktopMediaPlayer.Playback;
using Microsoft.Win32;

namespace DesktopMediaPlayer.Shell;

/// <summary>
/// Phase A Shell: UX-001 chrome through S19 (theme prefs Soft).
/// Facade-only. Blur OFF. No settings search / P1.
/// </summary>
public partial class MainWindow : Window, IPlaybackObserver, IAudioControlObserver, IVideoRenderObserver
{
    private readonly DispatcherTimer _positionTimer;
    private readonly DispatcherTimer _autoHideTimer;
    private readonly DispatcherTimer _scrubPreviewTimer;
    private readonly ScrubCoalescer _scrubCoalescer = new(ScrubCoalescer.DefaultThrottleTicks);
    private PlaybackFacade? _facade;
    private IPlaylistService? _playlist;
    private IResumeStore? _resume;
    private bool _renderAttached;
    private bool _seekDragging;
    private double _durationSeconds;
    private int _lastAudibleVolume = 80;
    private bool _muteUi;
    private bool _chromePinned;
    private Point _lastMovePos;
    private MediaTrackKind? _flyoutKind;
    private bool _suppressTrackSelection;
    private WindowState _windowStateBeforeFullscreen = WindowState.Normal;
    private WindowStyle _windowStyleBeforeFullscreen = WindowStyle.SingleBorderWindow;
    private AppThemeMode _theme = LoadInitialTheme();
    private string? _currentPath;
    private double? _pendingResumeSeconds;
    private SeekOrigin _pendingResumeOrigin = SeekOrigin.Resume;
    private DateTime _lastHoverUtc = DateTime.MinValue;
    private static readonly TimeSpan HoverThrottle = TimeSpan.FromMilliseconds(100);
    private double _subtitleOffsetSeconds;
    private readonly DispatcherTimer _osdHoldTimer;
    private const double SubtitleOffsetStepSeconds = 0.1;
    private static readonly TimeSpan OsdVisible = TimeSpan.FromSeconds(1.2);
    private UiPrefs _uiPrefs = UiPrefs.Default;
    private volatile bool _closed;
    private AudioPrefs _audioPrefs = AudioPrefs.Default;
    private AudioPreset _soundPreset = AudioPreset.Off;
    private VideoRenderPrefs _renderPrefs = VideoRenderPrefs.Default;
    private ToneMappingMode _requestedToneMapping = ToneMappingMode.Auto;
    private bool _toneMappingFailed;
    private bool _renderUiSync;
    private bool _soundPresetFailed;
    private bool _suppressSoundOptionEvent;
    private bool _audioErrorShown;
    private readonly AudioOutputNoticePolicy _audioNoticePolicy = new();
    private readonly DispatcherTimer _audioNoticeTimer;
    private bool _isDarkTheme = true;
    private bool _hwndInitialized;
    private bool _backdropFallbackLogged;
    private string? _lastBackdropAppliedLog;
    private bool _userPreferenceSubscribed;
    private FlyoutVisibilityState _flyoutState;
    private int _chromeAnimGen;
    private int _trackFlyoutAnimGen;
    private int _mediaInfoAnimGen;
    private int _playlistAnimGen;
    private int _osdAnimGen;
    private int _spinnerAnimGen;

    public MainWindow()
    {
        InitializeComponent();
        _positionTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };
        _positionTimer.Tick += (_, _) =>
        {
            PollPosition();
            SyncMuteFromEngine();
        };

        _uiPrefs = UiPrefsStore.LoadOrCreate(log: LogUiPrefs);
        _audioPrefs = AudioPrefsStore.LoadOrCreate(log: LogAudioPrefs);
        _soundPreset = _audioPrefs.SoundPreset;
        _renderPrefs = VideoRenderPrefsStore.LoadOrCreate(log: LogRenderPrefs);
        _requestedToneMapping = _renderPrefs.ToneMapping;
        _audioNoticeTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(AudioOutputNoticePolicy.CoalesceWindowMs)
        };
        _audioNoticeTimer.Tick += AudioNoticeTimer_Tick;
        _osdHoldTimer = new DispatcherTimer
        {
            Interval = OsdVisible
        };
        _osdHoldTimer.Tick += OsdHoldTimer_Tick;
        _autoHideTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(2.5)
        };
        _autoHideTimer.Tick += (_, _) => TryAutoHideChrome();

        _scrubPreviewTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(25)
        };
        _scrubPreviewTimer.Tick += ScrubPreviewTimer_Tick;

        Loaded += OnLoaded;
        SizeChanged += (_, _) =>
        {
            ResizeRenderHost();
            if (IsLoaded)
            {
                WindowBoundsStore.Persist(this);
            }
        };
        LocationChanged += (_, _) =>
        {
            if (IsLoaded)
            {
                WindowBoundsStore.Persist(this);
            }
        };
        StateChanged += (_, _) =>
        {
            if (IsLoaded)
            {
                WindowBoundsStore.Persist(this);
            }
        };
        DpiChanged += (_, _) => ResizeRenderHost();
        // S70 Soft: Slider marks its own mouse-down/up as handled, so XAML attribute handlers never fire on a bar click;
        // register with handledEventsToo=true (LostMouseCapture stays in XAML; no racing Up lambda).
        SeekSlider.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(SeekSlider_DragStarted), true);
        SeekSlider.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent, new MouseButtonEventHandler(SeekSlider_Committed), true);
        SeekSlider.ValueChanged += SeekSlider_ValueChanged;
        SeekSlider.MouseEnter += (_, _) => UpdateSeekThumbOpacity();
        SeekSlider.MouseLeave += (_, _) => UpdateSeekThumbOpacity();
        SeekSlider.GotKeyboardFocus += (_, _) => UpdateSeekThumbOpacity();
        SeekSlider.LostKeyboardFocus += (_, _) => UpdateSeekThumbOpacity();
        SeekSlider.GotMouseCapture += (_, _) => UpdateSeekThumbOpacity();
        SeekSlider.LostMouseCapture += (_, _) => UpdateSeekThumbOpacity();
        // S96 Soft: same handledEventsToo registration for the volume bar (IsMoveToPoint handles the Down before the thumb can capture).
        VolumeSlider.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(VolumeSlider_DragStarted), true);
        ApplyTheme(_theme);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _hwndInitialized = true;
        if (!_userPreferenceSubscribed)
        {
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            _userPreferenceSubscribed = true;
        }

        ApplyWindowBackdrop();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        WindowBoundsStore.TryRestore(this);
        var app = (App)Application.Current;
        _facade = app.Facade;
        _playlist = app.Playlist;
        _resume = app.ResumeStore;
        if (_facade is null)
        {
            ShowError("Playback facade was not composed.");
            return;
        }

        _facade.AddObserver(this);
        _facade.AddAudioObserver(this);
        _facade.SetSoundPreset(_soundPreset);
        _facade.AddRenderObserver(this);
        _facade.SetToneMapping(_requestedToneMapping);
        RefreshTransportEnabled();
        ApplyPersistedVolumePrefs();
        ApplyPersistedPlaylistPrefs();
        RefreshThemeButton();

        TryAttachRenderHost();
        ResizeRenderHost();
        UpdateTimeLabels(0, 0);
        ShowChrome();
        ApplyPersistedChromePinPrefs();
        ApplyPersistedTopmostPrefs();
        ApplyPersistedPlaylistPanelPrefs();

        if (!_facade.TryProbe(out var detail))
        {
            ShowError(
                "libmpv-2.dll not found. Place LGPL binaries under native/win-x64 or set DMP_LIBMPV_PATH. "
                + (detail ?? string.Empty));
            LogStartupArg(app, StartupOpenOutcome.ProbeFailed, null);
        }
        else
        {
            StatusText.Text = "Ready — open a local media file.";
            if (app.StartupMediaPath is { } startupPath)
            {
                var failure = TryOpenStartupFile(startupPath);
                LogStartupArg(app, failure is null ? StartupOpenOutcome.Opened : StartupOpenOutcome.OpenFailed, failure);
            }
            else
            {
                LogStartupArg(app, StartupArgsLog.NoPathOutcome(app.StartupArgCount), null);
            }
        }
    }

    /// <summary>CLI startup arg: one line, extension only (no full path, privacy).</summary>
    private static void LogStartupArg(App app, StartupOpenOutcome outcome, string? reason)
    {
        var ext = app.StartupMediaPath is { } p ? System.IO.Path.GetExtension(p) : string.Empty;
        app.Logger?.Log("info", "startup_args", StartupArgsLog.Format(app.StartupArgCount, outcome, reason, ext));
    }

    /// <summary>KI-CLIARG-01: startup open with a real result. Returns null on success, else not_found/exception.
    /// Async load errors (e.g. unsupported format) surface later via engine events, not here.</summary>
    private string? TryOpenStartupFile(string path)
    {
        if (!System.IO.File.Exists(path))
        {
            return "not_found";
        }

        try
        {
            OpenMediaFiles(new[] { path });
            return null;
        }
        catch (System.Exception ex)
        {
            (Application.Current as App)?.Logger?.Log("warn", "startup_args_open_error", ex.GetType().Name);
            return "exception";
        }
    }

    private void TryAttachRenderHost()
    {
        if (_renderAttached || _facade?.RenderHost is null)
        {
            return;
        }

        var hwnd = VideoHost.ChildHwnd;
        if (hwnd == nint.Zero)
        {
            Dispatcher.BeginInvoke(TryAttachRenderHost, DispatcherPriority.Loaded);
            return;
        }

        _facade.RenderHost.Attach(hwnd);
        _renderAttached = true;
    }

    private void ResizeRenderHost()
    {
        if (_facade?.RenderHost is null || VideoHost.ActualWidth <= 0 || VideoHost.ActualHeight <= 0)
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        var width = (int)Math.Round(VideoHost.ActualWidth * dpi.DpiScaleX);
        var height = (int)Math.Round(VideoHost.ActualHeight * dpi.DpiScaleY);
        if (width > 0 && height > 0)
        {
            _facade.RenderHost.Resize(width, height);
        }
    }

    private static readonly HashSet<string> MediaExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".avi", ".mov", ".webm", ".ts", ".m4v", ".wmv",
        ".flac", ".mp3", ".m4a", ".aac", ".wav", ".ogg"
    };

    // S55 Soft: same list as the Sub button dialog filter.
    private static readonly HashSet<string> SubtitleExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".srt", ".ass", ".ssa", ".vtt", ".sub"
    };

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Open media file",
            Filter = "Media files|*.mp4;*.mkv;*.avi;*.mov;*.webm;*.ts;*.m4v;*.wmv|All files|*.*",
            Multiselect = true
        };

        // S40 Soft: OpenFileDialog InitialDirectory from LocalAppData Soft prefs.
        if (LastOpenDirectoryPrefsStore.TryLoad(out var lastDir) && Directory.Exists(lastDir))
        {
            dlg.InitialDirectory = lastDir;
        }

        if (dlg.ShowDialog(this) != true || dlg.FileNames.Length == 0)
        {
            return;
        }

        try
        {
            var dir = Path.GetDirectoryName(dlg.FileNames[0]);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                LastOpenDirectoryPrefsStore.Persist(dir);
            }
        }
        catch (System.Exception ex)
        {
            // Soft ignore path/IO failures.
            (Application.Current as App)?.Logger?.Log("warn", "last_open_dir_persist_failed", $"{ex.GetType().Name}: {ex.Message}");
        }

        OpenMediaFiles(dlg.FileNames);
    }

    // --- S12 Drag-Drop Open Soft ---

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        // S55 Soft: subtitle-only drop also allowed when a subtitle can actually be loaded; same predicate as Drop.
        e.Effects = HasDroppableMedia(e.Data) || CanDropSubtitle(e.Data)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (!TryGetDroppedMediaPaths(e.Data, out var paths) || paths.Count == 0)
        {
            // S55 Soft: no media in drop → first subtitle file only Soft (mixed drops keep OpenMediaFiles path).
            if (CanDropSubtitle(e.Data) && TryGetDroppedSubtitlePath(e.Data, out var sub))
            {
                SoftLoadDroppedSubtitle(sub);
                e.Handled = true;
            }

            return;
        }

        OpenMediaFiles(paths);
        e.Handled = true;
    }

    /// <summary>S55 Soft: subtitle drop only when no media in drop, facade present and media loaded (not Idle/Opening/Stopped/Error).</summary>
    private bool CanDropSubtitle(IDataObject data)
    {
        try
        {
            if (_facade is null || HasDroppableMedia(data))
            {
                return false;
            }

            var state = _facade.GetState();
            if (state is PlaybackState.Idle or PlaybackState.Opening or PlaybackState.Stopped or PlaybackState.Error)
            {
                return false;
            }

            return TryGetDroppedSubtitlePath(data, out _);
        }
        catch
        {
            return false;
        }
    }

    private static bool TryGetDroppedSubtitlePath(IDataObject data, out string path)
    {
        path = string.Empty;
        if (data is null
            || !data.GetDataPresent(DataFormats.FileDrop)
            || data.GetData(DataFormats.FileDrop) is not string[] files)
        {
            return false;
        }

        foreach (var file in files)
        {
            if (!string.IsNullOrWhiteSpace(file)
                && File.Exists(file)
                && SubtitleExtensions.Contains(Path.GetExtension(file)))
            {
                path = file;
                return true;
            }
        }

        return false;
    }

    /// <summary>S55 Soft: existing LoadExternalSubtitle + PopulateTrackList(Subtitle); no facade or exception Soft no-op.</summary>
    private void SoftLoadDroppedSubtitle(string path)
    {
        try
        {
            if (_facade is null)
            {
                return;
            }

            _facade.LoadExternalSubtitle(path);
            PopulateTrackList(MediaTrackKind.Subtitle);
        }
        catch (System.Exception ex)
        {
            // Soft no-op.
            (Application.Current as App)?.Logger?.Log("warn", "subtitle_drop_load_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    private static bool HasDroppableMedia(IDataObject data) =>
        TryGetDroppedMediaPaths(data, out var paths) && paths.Count > 0;

    private static bool TryGetDroppedMediaPaths(IDataObject data, out List<string> paths)
    {
        paths = new List<string>();
        if (data is null || !data.GetDataPresent(DataFormats.FileDrop))
        {
            return false;
        }

        if (data.GetData(DataFormats.FileDrop) is not string[] files)
        {
            return false;
        }

        foreach (var file in files)
        {
            if (string.IsNullOrWhiteSpace(file) || !File.Exists(file))
            {
                continue;
            }

            var ext = Path.GetExtension(file);
            if (MediaExtensions.Contains(ext))
            {
                paths.Add(file);
            }
        }

        return paths.Count > 0;
    }

    /// <summary>Same path as Open: playlist Add+PlayAt first, else Facade Open. No new engine API.</summary>
    private void OpenMediaFiles(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        ErrorText.Visibility = Visibility.Collapsed;
        TryAttachRenderHost();
        PersistResume();

        CancelScrub();
        var first = paths[0];
        _currentPath = first;
        _subtitleOffsetSeconds = 0;
        ArmPendingResume(_currentPath, SeekOrigin.Resume);

        if (_playlist is not null)
        {
            var startIndex = _playlist.Items.Count;
            foreach (var path in paths)
            {
                _playlist.Add(path);
            }

            _playlist.PlayAt(startIndex);
            SyncCurrentPathFromPlaylist(SeekOrigin.Resume);
        }
        else
        {
            _facade?.Open(first);
        }

        RefreshTransportEnabled();
        RefreshPlaylistUi();
        PersistPlaylistPrefs();
        _positionTimer.Start();
        ArmAutoHide();
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        _ = TryHandlePlayRequest();
    }

    // D3 (P1-2-F1): returns true only when an actual play/open action occurred,
    // so Space/MediaPlayPause does not show "Play" OSD on NoOpUnloaded (empty playlist).
    private bool TryHandlePlayRequest()
    {
        if (_facade is null)
        {
            return false;
        }

        // C1: When unloaded (Idle/Stopped/Error), open the selected playlist item instead of sending Play to an idle engine.
        var action = PlayRequestPolicy.Decide(
            _facade.GetState(),
            _playlist?.Items.Count ?? 0,
            _playlist?.CurrentIndex ?? -1,
            out var targetIndex);

        if (action == PlayRequestAction.OpenPlaylistItem)
        {
            PlayPlaylistItemAt(targetIndex);
            return true;
        }

        if (action == PlayRequestAction.NoOpUnloaded)
        {
            return false;
        }

        // S75 Soft: Play at EOF (within 0.25s of end) restarts from 0 (keep-open pause release hypothesis).
        var duration = _facade.GetDuration();
        if (duration > 0 && _facade.GetPosition() >= duration - 0.25)
        {
            _facade.Seek(0, new SeekTag(_facade.NextSeekSeq(), SeekOrigin.EofRestart, Stopwatch.GetTimestamp()));
        }

        _facade.Play();
        _positionTimer.Start();
        ArmAutoHide();
        return true;
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        _facade?.Pause();
        PersistResume();
        ShowChrome();
        _autoHideTimer.Stop();
    }

    // S74 Soft: PlayButton toggles Play/Pause (PauseButton Collapsed); reuses Play_Click/Pause_Click.
    private void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        if (_facade?.GetState() == PlaybackState.Playing) { Pause_Click(sender, e); }
        else { Play_Click(sender, e); }
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        CancelScrub();
        PersistResume();
        _facade?.Stop();
        UpdateTimeLabels(0, _durationSeconds);
        if (!_seekDragging)
        {
            SeekSlider.Value = 0;
        }

        RefreshTransportEnabled();
        ShowStoppedOsd();
        ShowChrome();
        _autoHideTimer.Stop();
    }

    private void Prev_Click(object sender, RoutedEventArgs e)
    {
        PersistResume();
        _playlist?.PlayPrevious();
        SyncCurrentPathFromPlaylist();
        RefreshTransportEnabled();
        RefreshPlaylistUi();
        ShowPlaylistPositionOsd();
        PersistPlaylistPrefs();
        _positionTimer.Start();
        ArmAutoHide();
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        PersistResume();
        _playlist?.PlayNext();
        SyncCurrentPathFromPlaylist();
        RefreshTransportEnabled();
        RefreshPlaylistUi();
        ShowPlaylistPositionOsd();
        PersistPlaylistPrefs();
        _positionTimer.Start();
        ArmAutoHide();
    }

    private void SyncCurrentPathFromPlaylist(SeekOrigin resumeOrigin = SeekOrigin.Switch)
    {
        if (_playlist is null || _playlist.CurrentIndex < 0 || _playlist.CurrentIndex >= _playlist.Items.Count)
        {
            return;
        }

        CancelScrub();
        _currentPath = _playlist.Items[_playlist.CurrentIndex];
        _subtitleOffsetSeconds = 0;
        ArmPendingResume(_currentPath, resumeOrigin);
    }

    private void RefreshTransportEnabled()
    {
        if (_playlist is null)
        {
            PrevButton.IsEnabled = false;
            NextButton.IsEnabled = false;
            return;
        }

        PrevButton.IsEnabled = _playlist.CanPlayPrevious;
        NextButton.IsEnabled = _playlist.CanPlayNext;
    }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_facade is null || !IsLoaded)
        {
            return;
        }

        var volume = (int)Math.Round(e.NewValue);
        _facade.SetVolume(volume);
        if (volume > 0)
        {
            _lastAudibleVolume = volume;
            if (_muteUi)
            {
                _facade.SetMute(false);
                _muteUi = false;
            }
        }

        RefreshMuteGlyph();
        PersistVolumePrefs();
    }

    private void Mute_Click(object sender, RoutedEventArgs e)
    {
        if (_facade is null)
        {
            return;
        }

        _muteUi = !_muteUi;
        _facade.SetMute(_muteUi);
        if (_muteUi)
        {
            if (VolumeSlider.Value > 0)
            {
                _lastAudibleVolume = (int)Math.Round(VolumeSlider.Value);
            }
        }
        else if (VolumeSlider.Value <= 0)
        {
            VolumeSlider.Value = Math.Clamp(_lastAudibleVolume, 1, 100);
        }

        RefreshMuteGlyph();
        PersistVolumePrefs();
        ShowMuteOsd();
    }

    private void VolumeGroup_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        AdjustVolumeByWheel(e.Delta);
        e.Handled = true;
    }

    // --- S14 Window mousewheel volume Soft ---

    private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Volume group already handles its own wheel; skip double-step when source is there.
        if (e.OriginalSource is DependencyObject d
            && IsDescendantOf(d, VolumeGroup))
        {
            return;
        }

        AdjustVolumeByWheel(e.Delta);
        e.Handled = true;
    }

    private void AdjustVolumeByWheel(int wheelDelta) =>
        AdjustVolumeBySteps(wheelDelta > 0 ? 5 : -5);

    /// <summary>S15 Soft: shared volume path (±5) → slider → Facade SetVolume + S14 OSD.</summary>
    private void AdjustVolumeBySteps(int step)
    {
        VolumeSlider.Value = Math.Clamp(VolumeSlider.Value + step, 0, 100);
        // VolumeSlider_ValueChanged → Facade SetVolume
        ShowVolumeOsd();
    }

    private static bool IsDescendantOf(DependencyObject? node, DependencyObject ancestor)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }


    // --- S16 Always-on-top Soft ---

    private void ToggleAlwaysOnTop()
    {
        Topmost = !Topmost;
        PersistTopmostPrefs();
        ShowTopmostOsd();
    }

    private void ShowTopmostOsd() => ShowOsd(Topmost ? "Always on top: On" : "Always on top: Off");

    private void ShowVolumeOsd() => ShowOsd($"Volume {(int)Math.Round(VolumeSlider.Value)}");

    /// <summary>S25 Soft: Mute On/Off Opacity OSD (same Soft path as ShowVolumeOsd).</summary>
    private void ShowMuteOsd() => ShowOsd(_muteUi ? "Mute On" : "Mute Off");

    /// <summary>S30 Soft: copy current media path to Clipboard; missing path Soft no-op.</summary>
    private void SoftCopyCurrentPath()
    {
        string? path = null;
        if (_playlist is not null
            && _playlist.CurrentIndex >= 0
            && _playlist.CurrentIndex < _playlist.Items.Count)
        {
            path = _playlist.Items[_playlist.CurrentIndex];
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            path = _currentPath;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            Clipboard.SetText(path);
            ShowOsd("Path copied");
        }
        catch (System.Exception ex)
        {
            // Soft ignore clipboard failures.
            (Application.Current as App)?.Logger?.Log("warn", "clipboard_copy_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>S47 Soft: copy current media filename Soft to Clipboard; missing Soft no-op.</summary>
    private void SoftCopyCurrentFilename()
    {
        string? path = null;
        if (_playlist is not null
            && _playlist.CurrentIndex >= 0
            && _playlist.CurrentIndex < _playlist.Items.Count)
        {
            path = _playlist.Items[_playlist.CurrentIndex];
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            path = _currentPath;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var name = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            Clipboard.SetText(name);
            ShowOsd("Filename copied");
        }
        catch (System.Exception ex)
        {
            // Soft ignore clipboard failures.
            (Application.Current as App)?.Logger?.Log("warn", "clipboard_copy_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>S48 Soft: copy current media directory path Soft to Clipboard; missing Soft no-op.</summary>
    private void SoftCopyDirectoryPath()
    {
        string? path = null;
        if (_playlist is not null
            && _playlist.CurrentIndex >= 0
            && _playlist.CurrentIndex < _playlist.Items.Count)
        {
            path = _playlist.Items[_playlist.CurrentIndex];
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            path = _currentPath;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var dir = Path.GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }

        try
        {
            Clipboard.SetText(dir);
            ShowOsd("Folder copied");
        }
        catch (System.Exception ex)
        {
            // Soft ignore clipboard failures.
            (Application.Current as App)?.Logger?.Log("warn", "clipboard_copy_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>S49 Soft: copy media title Soft to Clipboard; missing Soft no-op.</summary>
    private void SoftCopyMediaTitle()
    {
        string? title = null;
        try
        {
            if (_facade is not null)
            {
                title = _facade.GetMediaInfo().Title;
            }
        }
        catch (System.Exception ex)
        {
            // Soft ignore GetMediaInfo failures.
            (Application.Current as App)?.Logger?.Log("warn", "media_info_read_failed", $"{ex.GetType().Name}: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            string? path = null;
            if (_playlist is not null
                && _playlist.CurrentIndex >= 0
                && _playlist.CurrentIndex < _playlist.Items.Count)
            {
                path = _playlist.Items[_playlist.CurrentIndex];
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                path = _currentPath;
            }

            if (!string.IsNullOrWhiteSpace(path))
            {
                title = Path.GetFileNameWithoutExtension(path);
            }
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        try
        {
            Clipboard.SetText(title);
            ShowOsd("Title copied");
        }
        catch (System.Exception ex)
        {
            // Soft ignore clipboard failures.
            (Application.Current as App)?.Logger?.Log("warn", "clipboard_copy_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>S50 Soft: copy playback position Soft FormatTime to Clipboard; missing Soft no-op.</summary>
    private void SoftCopyTimestamp()
    {
        if (_facade is null) return;
        double pos;
        try { pos = _facade.GetPosition(); }
        catch { return; }
        if (double.IsNaN(pos) || pos < 0) return;
        var text = FormatTime(pos, durationKnown: true); // existing Shell FormatTime Soft; 0 → "00:00"
        if (string.IsNullOrWhiteSpace(text) || text == "--:--") return;
        try {
          Clipboard.SetText(text);
          ShowOsd("Time copied");
        } catch { /* Soft ignore clipboard Soft */ }
    }

    /// <summary>S51 Soft: copy media duration Soft FormatTime to Clipboard; unknown/invalid Soft no-op.</summary>
    private void SoftCopyDuration()
    {
        if (_facade is null) return;
        double dur;
        try { dur = _facade.GetDuration(); }
        catch { return; }
        if (double.IsNaN(dur) || double.IsInfinity(dur) || dur <= 0) return;
        var text = FormatTime(dur, durationKnown: true); // existing Shell FormatTime Soft
        if (string.IsNullOrWhiteSpace(text) || text == "--:--") return;
        try {
          Clipboard.SetText(text);
          ShowOsd("Length copied");
        } catch { /* Soft ignore clipboard Soft */ }
    }

    /// <summary>S52 Soft: copy remaining time Soft (duration - position, min 0) FormatTime to Clipboard; invalid Soft no-op.</summary>
    private void SoftCopyRemaining()
    {
        if (_facade is null) return;
        double dur;
        double pos;
        try { dur = _facade.GetDuration(); pos = _facade.GetPosition(); }
        catch { return; }
        if (double.IsNaN(dur) || double.IsInfinity(dur) || dur <= 0) return;
        if (double.IsNaN(pos) || pos < 0) return;
        var remaining = Math.Max(0, dur - pos);
        var text = FormatTime(remaining, durationKnown: true); // existing Shell FormatTime Soft
        if (string.IsNullOrWhiteSpace(text) || text == "--:--") return;
        try {
          Clipboard.SetText(text);
          ShowOsd("Remaining copied");
        } catch { /* Soft ignore clipboard Soft */ }
    }

    /// <summary>S53 Soft: Backspace → reset subtitle offset to 0 Soft via existing Facade SetSubtitleOffset + OSD; already 0 or no facade Soft no-op.</summary>
    private void SoftResetSubtitleOffset()
    {
        try
        {
            if (_facade is null || _subtitleOffsetSeconds == 0)
            {
                return;
            }

            _subtitleOffsetSeconds = 0;
            _facade.SetSubtitleOffset(0);
            ShowSubtitleOffsetOsd();
        }
        catch (System.Exception ex)
        {
            // Soft no-op.
            (Application.Current as App)?.Logger?.Log("warn", "subtitle_offset_reset_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>S39 Soft: Explorer /select current media path Soft; missing path Soft no-op.</summary>
    private void SoftShowInFolder()
    {
        string? path = null;
        if (_playlist is not null
            && _playlist.CurrentIndex >= 0
            && _playlist.CurrentIndex < _playlist.Items.Count)
        {
            path = _playlist.Items[_playlist.CurrentIndex];
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            path = _currentPath;
        }

        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "/select," + '"' + path + '"',
                UseShellExecute = true
            });
            ShowOsd("Shown in folder");
        }
        catch (System.Exception ex)
        {
            // Soft ignore explorer launch failures.
            (Application.Current as App)?.Logger?.Log("warn", "explorer_launch_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    /// <summary>S42 Soft: cycle audio tracks Soft via ListTracks+SelectTrack Soft wrap; no flyout Soft open.</summary>
    private void SoftCycleAudioTrack()
    {
        if (_facade is null)
        {
            return;
        }

        var tracks = _facade.ListTracks()
            .Where(t => t.Kind == MediaTrackKind.Audio)
            .ToList();
        if (tracks.Count == 0)
        {
            return;
        }

        var selectedIdx = -1;
        for (var i = 0; i < tracks.Count; i++)
        {
            if (tracks[i].IsSelected)
            {
                selectedIdx = i;
                break;
            }
        }

        var nextIdx = selectedIdx < 0 ? 0 : (selectedIdx + 1) % tracks.Count;
        var next = tracks[nextIdx];
        _facade.SelectTrack(MediaTrackKind.Audio, next.Id);

        var label = next.Title ?? next.Language ?? ("#" + next.Id);
        ShowOsd("Audio " + label);
    }

    /// <summary>S43 Soft: cycle subtitle tracks Soft via ListTracks+SelectTrack Soft wrap; no flyout Soft open.</summary>
    private void SoftCycleSubtitleTrack()
    {
        if (_facade is null)
        {
            return;
        }

        var tracks = _facade.ListTracks()
            .Where(t => t.Kind == MediaTrackKind.Subtitle)
            .ToList();
        if (tracks.Count == 0)
        {
            return;
        }

        var selectedIdx = -1;
        for (var i = 0; i < tracks.Count; i++)
        {
            if (tracks[i].IsSelected)
            {
                selectedIdx = i;
                break;
            }
        }

        var nextIdx = selectedIdx < 0 ? 0 : (selectedIdx + 1) % tracks.Count;
        var next = tracks[nextIdx];
        _facade.SelectTrack(MediaTrackKind.Subtitle, next.Id);

        var label = next.Title ?? next.Language ?? ("#" + next.Id);
        ShowOsd("Subtitle " + label);
    }

    /// <summary>S44 Soft: cycle video tracks Soft via ListTracks+SelectTrack Soft wrap; no flyout Soft open.</summary>
    private void SoftCycleVideoTrack()
    {
        if (_facade is null)
        {
            return;
        }

        var tracks = _facade.ListTracks()
            .Where(t => t.Kind == MediaTrackKind.Video)
            .ToList();
        if (tracks.Count == 0)
        {
            return;
        }

        var selectedIdx = -1;
        for (var i = 0; i < tracks.Count; i++)
        {
            if (tracks[i].IsSelected)
            {
                selectedIdx = i;
                break;
            }
        }

        var nextIdx = selectedIdx < 0 ? 0 : (selectedIdx + 1) % tracks.Count;
        var next = tracks[nextIdx];
        _facade.SelectTrack(MediaTrackKind.Video, next.Id);

        var label = next.Title ?? next.Language ?? ("#" + next.Id);
        ShowOsd("Video " + label);
    }

    /// <summary>S35 Soft: toggle chrome pin Soft (no persist).</summary>
    private void SoftToggleChromePin()
    {
        _chromePinned = !_chromePinned;
        if (_chromePinned)
        {
            ShowChrome();
            _autoHideTimer.Stop();
        }
        else
        {
            ArmAutoHide();
        }

        PersistChromePinPrefs();
        ShowOsd(_chromePinned ? "Chrome pinned" : "Chrome unpinned");
    }

    private void RefreshMuteGlyph()
    {
        var muted = _muteUi || VolumeSlider.Value <= 0;
        if (TryFindResource(muted ? "Lumen.Icon.VolumeOff" : "Lumen.Icon.VolumeOn") is Geometry icon) MuteButton.Content = icon;
        MuteButton.ToolTip = muted ? "Unmute" : "Mute";
    }

    private void SyncMuteFromEngine()
    {
        if (_facade is null)
        {
            return;
        }

        var engineMute = _facade.GetMute();
        if (engineMute != _muteUi)
        {
            _muteUi = engineMute;
            RefreshMuteGlyph();
        }
    }

    // KI-024 Soft: unify PreviewMouse drag/commit; keep _seekDragging until after Facade Seek
    // so ApplyTimeline/OnPositionChanged cannot overwrite the thumb mid-drag.
    private void SeekSlider_DragStarted(object sender, MouseButtonEventArgs e)
    {
        var inputTs = Stopwatch.GetTimestamp();
        _seekDragging = true;
        _scrubCoalescer.OnPress(SeekSlider.Value, inputTs);
        _scrubPreviewTimer.Start();
        // S71 Soft: Slider already jumped to the clicked point and handled the Down; after layout puts the thumb there,
        // hand the Down to the thumb so holding and moving drags it (release still commits once via SeekSlider_Committed).
        if (e.Handled && SeekSlider.Template.FindName("PART_Track", SeekSlider) is System.Windows.Controls.Primitives.Track { Thumb: { } thumb })
        {
            SeekSlider.UpdateLayout();
            thumb.RaiseEvent(new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = thumb });
        }
    }

    private void SeekSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_seekDragging || _facade is null)
        {
            return;
        }

        var decision = _scrubCoalescer.OnMove(e.NewValue, Stopwatch.GetTimestamp());
        if (decision.Kind == ScrubActionKind.IssuePreview)
        {
            IssuePreviewSeek(decision);
        }
    }

    private void ScrubPreviewTimer_Tick(object? sender, EventArgs e)
    {
        if (!_seekDragging || _facade is null)
        {
            _scrubPreviewTimer.Stop();
            return;
        }

        var decision = _scrubCoalescer.OnTick(Stopwatch.GetTimestamp());
        if (decision.Kind == ScrubActionKind.IssuePreview)
        {
            IssuePreviewSeek(decision);
        }
    }

    private void IssuePreviewSeek(ScrubDecision decision)
    {
        if (_facade is null)
        {
            return;
        }

        var tag = new SeekTag(_facade.NextSeekSeq(), SeekOrigin.UserDrag, decision.InputTimestamp, decision.CoalescedCount);
        _facade.SeekPreview(decision.TargetSeconds, tag);
    }

    private void CancelScrub()
    {
        _scrubPreviewTimer.Stop();
        _scrubCoalescer.Cancel();
        // P1-3-F2: cancellation also ends the drag so timeline updates are not frozen.
        // The normal drag-end path (EndSeekDrag) does not call CancelScrub and keeps KI-024 release order.
        _seekDragging = false;
    }

    private void VolumeSlider_DragStarted(object sender, MouseButtonEventArgs e)
    {
        // S96 Soft: after the click jump, hand the Down to the thumb so holding and moving keeps dragging.
        if (e.Handled && VolumeSlider.Template.FindName("PART_Track", VolumeSlider) is System.Windows.Controls.Primitives.Track { Thumb: { } thumb })
        {
            VolumeSlider.UpdateLayout();
            thumb.RaiseEvent(new MouseButtonEventArgs(e.MouseDevice, e.Timestamp, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = thumb });
        }
    }

    private void SeekSlider_Committed(object sender, MouseButtonEventArgs e)
    {
        EndSeekDrag();
    }

    private void SeekSlider_LostCapture(object sender, MouseEventArgs e)
    {
        EndSeekDrag();
    }

    private void EndSeekDrag()
    {
        if (!_seekDragging)
        {
            return;
        }

        _scrubPreviewTimer.Stop();
        var decision = _scrubCoalescer.OnRelease(SeekSlider.Value, Stopwatch.GetTimestamp());
        if (decision.Kind == ScrubActionKind.IssueFinal)
        {
            CommitSeek(decision);
        }

        _seekDragging = false;
    }


    // --- S9 buffer / hover time ---

    private void SeekArea_MouseMove(object sender, MouseEventArgs e)
    {
        if (_durationSeconds <= 0 || SeekSlider.ActualWidth <= 0)
        {
            HoverTimePopup.IsOpen = false;
            return;
        }

        var now = DateTime.UtcNow;
        if (now - _lastHoverUtc < HoverThrottle)
        {
            return;
        }

        _lastHoverUtc = now;
        var x = e.GetPosition(SeekSlider).X;
        var ratio = Math.Clamp(x / SeekSlider.ActualWidth, 0, 1);
        var seconds = ratio * _durationSeconds;
        HoverTimeText.Text = FormatTime(seconds, durationKnown: true);
        HoverTimePopup.HorizontalOffset = Math.Clamp(x - 20, 0, SeekSlider.ActualWidth - 40);
        HoverTimePopup.VerticalOffset = -28;
        HoverTimePopup.IsOpen = true;
    }

    private void SeekArea_MouseLeave(object sender, MouseEventArgs e)
    {
        HoverTimePopup.IsOpen = false;
    }


    // --- S10 subtitle offset + OSD ---

    private void AdjustSubtitleOffset(double deltaSeconds)
    {
        if (_facade is null)
        {
            return;
        }

        _subtitleOffsetSeconds += deltaSeconds;
        _subtitleOffsetSeconds = Math.Round(_subtitleOffsetSeconds, 1);
        _facade.SetSubtitleOffset(_subtitleOffsetSeconds);
        ShowSubtitleOffsetOsd();
    }

    private void ShowSubtitleOffsetOsd()
    {
        var sign = _subtitleOffsetSeconds >= 0 ? "+" : "";
        ShowOsd($"Subtitle {sign}{_subtitleOffsetSeconds:0.0}s");
    }

    /// <summary>Phase C-1 G3: unified OSD display with time-based Opacity fade-out (no 50ms stepping).</summary>
    private void ShowOsd(string text)
    {
        _osdAnimGen++;
        _osdHoldTimer.Stop();
        SubtitleOsdText.BeginAnimation(UIElement.OpacityProperty, null);
        SubtitleOsdText.Text = text;
        SubtitleOsdText.Opacity = 1;
        _osdHoldTimer.Start();
    }

    private void OsdHoldTimer_Tick(object? sender, EventArgs e)
    {
        _osdHoldTimer.Stop();
        var gen = _osdAnimGen;
        AnimateOpacity(
            SubtitleOsdText,
            0.0,
            MotionPolicy.OsdFadeOutMs,
            easeOut: null,
            onCompleted: () =>
            {
                if (_osdAnimGen != gen)
                {
                    return;
                }

                SubtitleOsdText.Text = "";
            });
    }

    private void CommitSeek(ScrubDecision decision)
    {
        if (_facade is not null)
        {
            var tag = new SeekTag(_facade.NextSeekSeq(), SeekOrigin.UserClick, decision.InputTimestamp, decision.CoalescedCount);
            _facade.Seek(decision.TargetSeconds, tag);
        }

        PersistResume();
    }

    /// <summary>S22 Soft: PageUp/PageDown ±60s via existing Facade Seek, duration-clamped Soft.</summary>
    private void SoftSeekBySeconds(double deltaSeconds)
    {
        if (_facade is null)
        {
            return;
        }

        var inputTs = Stopwatch.GetTimestamp();
        CancelScrub();
        var position = _facade.GetPosition();
        var duration = _facade.GetDuration();
        var target = position + deltaSeconds;
        if (duration > 0)
        {
            target = Math.Clamp(target, 0, duration);
        }
        else
        {
            target = Math.Max(0, target);
        }

        _facade.SeekRelative(target - position, SeekPrecision.Keyframe, new SeekTag(_facade.NextSeekSeq(), SeekOrigin.UserKey, inputTs));
        ShowSeekOsd(target, duration);
    }

    /// <summary>S57 Soft: OSD "position / duration" after keyboard seek; display only.</summary>
    private void ShowSeekOsd(double target, double duration) =>
        ShowOsd($"{FormatTime(target, true)} / {FormatTime(duration, duration > 0)}");

    /// <summary>S60 Soft: OSD "Paused"/"Play" after Space/MediaPlayPause key; display only.</summary>
    private void ShowPlayPauseOsd(bool paused) => ShowOsd(paused ? "Paused" : "Play");

    /// <summary>S63 Soft: OSD "n / total" after previous/next track; display only.</summary>
    private void ShowPlaylistPositionOsd()
    {
        if (_playlist is null || _playlist.CurrentIndex < 0 || _playlist.CurrentIndex >= _playlist.Items.Count)
        {
            return;
        }

        ShowOsd($"{_playlist.CurrentIndex + 1} / {_playlist.Items.Count}");
    }

    /// <summary>S64 Soft: OSD "Stopped" after Stop (button/Ctrl+S/MediaStop); display only.</summary>
    private void ShowStoppedOsd() => ShowOsd("Stopped");

    /// <summary>S61 Soft: OSD "Frame +1"/"Frame -1" after frame-step key; display only.</summary>
    private void ShowFrameStepOsd(int delta) => ShowOsd(delta > 0 ? "Frame +1" : "Frame -1");

    /// <summary>S23 Soft: Home → Seek(0) via existing Facade Seek.</summary>
    private void SoftSeekHome()
    {
        if (_facade is null)
        {
            return;
        }

        var inputTs = Stopwatch.GetTimestamp();
        CancelScrub();
        _facade.Seek(0, new SeekTag(_facade.NextSeekSeq(), SeekOrigin.UserKey, inputTs));
        ShowSeekOsd(0, _facade.GetDuration());
    }

    /// <summary>S23 Soft: End → Seek(duration); duration≤0 Soft no-op.</summary>
    private void SoftSeekEnd()
    {
        if (_facade is null)
        {
            return;
        }

        var inputTs = Stopwatch.GetTimestamp();
        CancelScrub();
        var duration = _facade.GetDuration();
        if (duration <= 0)
        {
            return;
        }

        _facade.Seek(duration, new SeekTag(_facade.NextSeekSeq(), SeekOrigin.UserKey, inputTs));
        ShowSeekOsd(duration, duration);
    }

    /// <summary>S24 Soft: D0–D9 / NumPad → Seek(duration * n / 10); duration≤0 Soft no-op.</summary>
    private void SoftSeekFraction(int tenth)
    {
        if (_facade is null)
        {
            return;
        }

        var inputTs = Stopwatch.GetTimestamp();
        CancelScrub();
        var duration = _facade.GetDuration();
        if (duration <= 0)
        {
            return;
        }

        var n = Math.Clamp(tenth, 0, 9);
        var target = duration * n / 10.0;
        _facade.Seek(target, new SeekTag(_facade.NextSeekSeq(), SeekOrigin.UserKey, inputTs));
        ShowSeekOsd(target, duration);
    }

    private void PollPosition()
    {
        if (_facade is null)
        {
            return;
        }

        var state = _facade.GetState();
        if (state is PlaybackState.Idle or PlaybackState.Stopped or PlaybackState.Error)
        {
            return;
        }

        ApplyTimeline(_facade.GetPosition(), _facade.GetDuration());
    }

    private void ApplyTimeline(double positionSeconds, double durationSeconds)
    {
        _durationSeconds = durationSeconds > 0 ? durationSeconds : _durationSeconds;
        UpdateTimeLabels(positionSeconds, _durationSeconds);
        UpdateBufferBar(positionSeconds);

        // KI-024 Soft: never write SeekSlider.Value while user is dragging/committing.
        if (_seekDragging)
        {
            return;
        }

        if (_durationSeconds > 0)
        {
            SeekSlider.Maximum = _durationSeconds;
            SeekSlider.Value = Math.Clamp(positionSeconds, 0, _durationSeconds);
        }
    }

    private void UpdateBufferBar(double positionSeconds)
    {
        if (_facade is null || BufferBar is null)
        {
            return;
        }

        if (_durationSeconds <= 0)
        {
            BufferBar.Value = 0;
            return;
        }

        var bufferedEnd = _facade.GetBufferedEndSeconds();
        BufferBar.Maximum = 1;
        // Soft: 0 from Facade (no cache) → empty bar; never invent from position.
        if (bufferedEnd <= 0)
        {
            BufferBar.Value = 0;
            return;
        }

        BufferBar.Value = Math.Clamp(bufferedEnd / _durationSeconds, 0, 1);
    }

    private void UpdateTimeLabels(double positionSeconds, double durationSeconds)
    {
        CurrentTimeText.Text = FormatTime(positionSeconds, durationKnown: durationSeconds > 0 || positionSeconds > 0);
        TotalTimeText.Text = FormatTime(durationSeconds, durationKnown: durationSeconds > 0);
    }

    private static string FormatTime(double seconds, bool durationKnown)
    {
        if (!durationKnown || double.IsNaN(seconds) || seconds < 0)
        {
            return "--:--";
        }

        var whole = (int)Math.Floor(seconds);
        var h = whole / 3600;
        var m = (whole % 3600) / 60;
        var s = whole % 60;
        return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
    }

    private void ShowError(string message)
    {
        _audioErrorShown = false;
        SetOpeningSpinner(false);
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        StatusText.Text = "Error";
        ShowChrome();
        if (ErrorText.Style is null)
        {
            // ensure error remains visible in both themes
        }
    }

    // --- S5 panels ---

    private void Fullscreen_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

    private void VideoArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleFullscreen();
            e.Handled = true;
        }
    }

    // S76 Soft: a focused Button consumes Space in KeyDown; route Space to Window_KeyDown first and mark it handled (no double Click).
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space) { return; }
        Window_KeyDown(sender, e);
        e.Handled = true;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (_facade is null)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Space:
            case Key.MediaPlayPause:
                // S26 Soft: hardware MediaPlayPause → existing Play/Pause toggle Soft.
                if (_facade.GetState() == PlaybackState.Playing)
                {
                    Pause_Click(sender, e);
                    ShowPlayPauseOsd(true);
                }
                else
                {
                    if (TryHandlePlayRequest())
                    {
                        ShowPlayPauseOsd(false);
                    }
                }

                e.Handled = true;
                break;
            case Key.Left when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S37 Soft: Ctrl+Shift+Left → Seek(pos-30) Soft, duration-clamped.
                SoftSeekBySeconds(-30);
                e.Handled = true;
                break;
            case Key.Left when (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift:
                // S33 Soft: Shift+Left → Seek(pos-10) Soft, duration-clamped.
                SoftSeekBySeconds(-10);
                e.Handled = true;
                break;
            case Key.Left when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                // S34 Soft: Ctrl+Left → existing PlayPrevious Soft (no wrap).
                Prev_Click(sender, e);
                e.Handled = true;
                break;
            case Key.Left:
                SoftSeekBySeconds(-5);
                e.Handled = true;
                break;
            case Key.Right when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S37 Soft: Ctrl+Shift+Right → Seek(pos+30) Soft, duration-clamped.
                SoftSeekBySeconds(30);
                e.Handled = true;
                break;
            case Key.Right when (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift:
                // S33 Soft: Shift+Right → Seek(pos+10) Soft, duration-clamped.
                SoftSeekBySeconds(10);
                e.Handled = true;
                break;
            case Key.Right when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                // S34 Soft: Ctrl+Right → existing PlayNext Soft (no wrap).
                Next_Click(sender, e);
                e.Handled = true;
                break;
            case Key.Right:
                SoftSeekBySeconds(5);
                e.Handled = true;
                break;
            case Key.PageUp:
                SoftSeekBySeconds(60);
                e.Handled = true;
                break;
            case Key.PageDown:
                SoftSeekBySeconds(-60);
                e.Handled = true;
                break;
            case Key.Home:
                SoftSeekHome();
                e.Handled = true;
                break;
            case Key.End:
                SoftSeekEnd();
                e.Handled = true;
                break;
            case Key.D0:
            case Key.NumPad0:
                SoftSeekFraction(0);
                e.Handled = true;
                break;
            case Key.D1:
            case Key.NumPad1:
                SoftSeekFraction(1);
                e.Handled = true;
                break;
            case Key.D2:
            case Key.NumPad2:
                SoftSeekFraction(2);
                e.Handled = true;
                break;
            case Key.D3:
            case Key.NumPad3:
                SoftSeekFraction(3);
                e.Handled = true;
                break;
            case Key.D4:
            case Key.NumPad4:
                SoftSeekFraction(4);
                e.Handled = true;
                break;
            case Key.D5:
            case Key.NumPad5:
                SoftSeekFraction(5);
                e.Handled = true;
                break;
            case Key.D6:
            case Key.NumPad6:
                SoftSeekFraction(6);
                e.Handled = true;
                break;
            case Key.D7:
            case Key.NumPad7:
                SoftSeekFraction(7);
                e.Handled = true;
                break;
            case Key.D8:
            case Key.NumPad8:
                SoftSeekFraction(8);
                e.Handled = true;
                break;
            case Key.D9:
            case Key.NumPad9:
                SoftSeekFraction(9);
                e.Handled = true;
                break;
            case Key.Up when Keyboard.Modifiers == ModifierKeys.Shift:
                // S54 Soft: Shift+Up → fine volume +1 Soft via existing AdjustVolumeBySteps; Shift only Soft.
                AdjustVolumeBySteps(1);
                e.Handled = true;
                break;
            case Key.Down when Keyboard.Modifiers == ModifierKeys.Shift:
                // S54 Soft: Shift+Down → fine volume -1 Soft via existing AdjustVolumeBySteps; Shift only Soft.
                AdjustVolumeBySteps(-1);
                e.Handled = true;
                break;
            case Key.Up:
                AdjustVolumeBySteps(5);
                e.Handled = true;
                break;
            case Key.Down:
                AdjustVolumeBySteps(-5);
                e.Handled = true;
                break;
            case Key.M:
                Mute_Click(sender, e);
                e.Handled = true;
                break;
            case Key.A:
                // S42 Soft: cycle audio tracks Soft (wrap Soft); flyout Soft not opened.
                SoftCycleAudioTrack();
                e.Handled = true;
                break;
            case Key.V:
                // S44 Soft: cycle video tracks Soft (wrap Soft); flyout Soft not opened.
                SoftCycleVideoTrack();
                e.Handled = true;
                break;
            case Key.F:
            case Key.F11:
                ToggleFullscreen();
                e.Handled = true;
                break;
            case Key.Escape:
                // S31 Soft: dismiss Track/MediaInfo flyouts first; fullscreen Exit Soft only if none open.
                if (SoftTryDismissFlyouts())
                {
                    e.Handled = true;
                    break;
                }

                if (WindowStyle == WindowStyle.None)
                {
                    ToggleFullscreen();
                    e.Handled = true;
                }

                break;
            case Key.O when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                Open_Click(sender, e);
                e.Handled = true;
                break;
            case Key.C when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S30 Soft: Ctrl+Shift+C → current media path Clipboard Soft.
                SoftCopyCurrentPath();
                e.Handled = true;
                break;
            case Key.N when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S47 Soft: Ctrl+Shift+N → current media filename Clipboard Soft.
                SoftCopyCurrentFilename();
                e.Handled = true;
                break;
            case Key.D when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S48 Soft: Ctrl+Shift+D → current media directory path Clipboard Soft.
                SoftCopyDirectoryPath();
                e.Handled = true;
                break;
            case Key.H when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S35 Soft: Ctrl+Shift+H → Soft Pin Chrome toggle (no persist).
                SoftToggleChromePin();
                e.Handled = true;
                break;
            case Key.E when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S39 Soft: Ctrl+Shift+E → Explorer /select current media Soft.
                SoftShowInFolder();
                e.Handled = true;
                break;
            case Key.S when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                Stop_Click(sender, e);
                e.Handled = true;
                break;
            case Key.S:
                // S43 Soft: bare S → cycle subtitle tracks Soft (wrap Soft); Ctrl+S Stop Soft unchanged.
                SoftCycleSubtitleTrack();
                e.Handled = true;
                break;
            case Key.Enter:
                // S65 Soft: Enter on playlist list → same as double-click (PlaySelectedPlaylistItem).
                if (e.OriginalSource is DependencyObject src && IsDescendantOf(src, PlaylistList))
                {
                    PlaySelectedPlaylistItem();
                    e.Handled = true;
                }

                break;
            case Key.MediaStop:
                // S26 Soft: hardware MediaStop → existing Stop Soft.
                Stop_Click(sender, e);
                e.Handled = true;
                break;
            case Key.MediaNextTrack:
                // S27 Soft: hardware MediaNextTrack → existing PlayNext Soft (no wrap).
                Next_Click(sender, e);
                e.Handled = true;
                break;
            case Key.MediaPreviousTrack:
                // S27 Soft: hardware MediaPreviousTrack → existing PlayPrevious Soft (no wrap).
                Prev_Click(sender, e);
                e.Handled = true;
                break;
            case Key.VolumeUp:
                // S28 Soft: hardware VolumeUp → existing AdjustVolumeBySteps(+5) Soft.
                AdjustVolumeBySteps(5);
                e.Handled = true;
                break;
            case Key.VolumeDown:
                // S28 Soft: hardware VolumeDown → existing AdjustVolumeBySteps(-5) Soft.
                AdjustVolumeBySteps(-5);
                e.Handled = true;
                break;
            case Key.VolumeMute:
                // S29 Soft: hardware VolumeMute → existing Mute toggle Soft (SetMute/ShowMuteOsd).
                Mute_Click(sender, e);
                e.Handled = true;
                break;
            case Key.R when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S52 Soft: Ctrl+Shift+R → remaining time Clipboard Soft.
                SoftCopyRemaining();
                e.Handled = true;
                break;
            case Key.L when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S51 Soft: Ctrl+Shift+L → media duration Clipboard Soft.
                SoftCopyDuration();
                e.Handled = true;
                break;
            case Key.P when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S50 Soft: Ctrl+Shift+P → playback timestamp Clipboard Soft.
                SoftCopyTimestamp();
                e.Handled = true;
                break;
            case Key.P when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                Playlist_Click(sender, e);
                e.Handled = true;
                break;
            case Key.T when (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == (ModifierKeys.Control | ModifierKeys.Shift):
                // S49 Soft: Ctrl+Shift+T → media title Clipboard Soft.
                SoftCopyMediaTitle();
                e.Handled = true;
                break;
            case Key.T when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                Theme_Click(sender, e);
                e.Handled = true;
                break;
            case Key.T:
                ToggleAlwaysOnTop();
                e.Handled = true;
                break;
            case Key.OemPeriod:
            case Key.Decimal:
                _facade.FrameStep(1);
                ShowFrameStepOsd(1);
                e.Handled = true;
                break;
            case Key.OemComma:
                _facade.FrameStep(-1);
                ShowFrameStepOsd(-1);
                e.Handled = true;
                break;
            case Key.Back:
                // S53 Soft: Backspace → reset subtitle offset Soft; text input Soft skip.
                if (e.OriginalSource is System.Windows.Controls.TextBox)
                {
                    break;
                }

                SoftResetSubtitleOffset();
                e.Handled = true;
                break;
            case Key.OemOpenBrackets:
                AdjustSubtitleOffset(-SubtitleOffsetStepSeconds);
                e.Handled = true;
                break;
            case Key.OemCloseBrackets:
                AdjustSubtitleOffset(SubtitleOffsetStepSeconds);
                e.Handled = true;
                break;
            case Key.F12:
                Screenshot_Click(sender, e);
                e.Handled = true;
                break;
            case Key.I when (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control:
                Info_Click(sender, e);
                e.Handled = true;
                break;
        }

        ArmAutoHide();
    }

    private void ToggleFullscreen()
    {
        if (WindowStyle != WindowStyle.None)
        {
            _windowStateBeforeFullscreen = WindowState;
            _windowStyleBeforeFullscreen = WindowStyle;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            FullscreenButton.ToolTip = "Exit fullscreen";
        }
        else
        {
            WindowStyle = _windowStyleBeforeFullscreen;
            ResizeMode = ResizeMode.CanResize;
            WindowState = _windowStateBeforeFullscreen;
            FullscreenButton.ToolTip = "Fullscreen";
        }

        ApplyWindowBackdrop();
        Dispatcher.BeginInvoke(ResizeRenderHost, DispatcherPriority.Loaded);
        ArmAutoHide();
    }

    private void Sub_Click(object sender, RoutedEventArgs e)
    {
        ToggleTrackFlyout(MediaTrackKind.Subtitle, "Subtitles (engine layer)");
        LoadSubButton.Visibility = Visibility.Visible;
        AudioSoundSection.Visibility = Visibility.Collapsed;
    }

    private void Audio_Click(object sender, RoutedEventArgs e)
    {
        ToggleTrackFlyout(MediaTrackKind.Audio, "Audio tracks");
        LoadSubButton.Visibility = Visibility.Collapsed;
        AudioSoundSection.Visibility = Visibility.Visible;
        RefreshAudioSoundSection();
    }

    private void AudioSoundOption_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressSoundOptionEvent || _facade is null)
        {
            return;
        }

        AudioPreset requested;
        if (ReferenceEquals(sender, AudioSoundNightOption))
        {
            requested = AudioPreset.Night;
        }
        else if (ReferenceEquals(sender, AudioSoundDialogueOption))
        {
            requested = AudioPreset.Voice;
        }
        else if (ReferenceEquals(sender, AudioSoundLoudnessOption))
        {
            requested = AudioPreset.Loudness;
        }
        else
        {
            requested = AudioPreset.Off;
        }

        if (!_soundPresetFailed && requested == _soundPreset)
        {
            return;
        }

        AudioSoundCurrentText.Text = "적용 중";
        var effective = _facade.SetSoundPreset(requested);
        _soundPreset = effective;
        if (effective == requested)
        {
            _soundPresetFailed = false;
            _audioPrefs = new AudioPrefs(effective);
            AudioPrefsStore.Persist(_audioPrefs, log: LogAudioPrefs);
            RefreshAudioSoundSection();
            ShowOsd(AudioOutputNoticePolicy.FormatPresetOsd(effective));
        }
        else
        {
            _soundPresetFailed = true;
            RefreshAudioSoundSection();
        }
    }

    private void RefreshAudioSoundSection()
    {
        var state = _facade?.GetAudioControlState();
        var effective = state?.EffectivePreset ?? _soundPreset;
        var failed = state?.FilterFailed ?? _soundPresetFailed;
        var unavailable = state?.OutputUnavailable ?? false;
        var playbackState = state?.PlaybackState ?? PlaybackState.Idle;
        var hasAudioTrack = state?.HasAudioTrack ?? false;

        _suppressSoundOptionEvent = true;
        try
        {
            AudioSoundOffOption.IsChecked = effective == AudioPreset.Off;
            AudioSoundNightOption.IsChecked = effective == AudioPreset.Night;
            AudioSoundDialogueOption.IsChecked = effective == AudioPreset.Voice;
            AudioSoundLoudnessOption.IsChecked = effective == AudioPreset.Loudness;
            AudioSoundCurrentText.Text = AudioOutputNoticePolicy.FormatPresetLabel(effective);
            AudioOutputDeviceText.Text = $"출력: {DeviceNameFormatter.MiddleEllipsis(state?.CurrentOutputDescription)}";

            bool optionsEnabled;
            string? statusMessage = null;
            if (unavailable)
            {
                optionsEnabled = false;
                statusMessage = AudioOutputNoticePolicy.UnavailableErrorMessage;
            }
            else if (playbackState is PlaybackState.Idle or PlaybackState.Stopped)
            {
                optionsEnabled = false;
                statusMessage = "미디어를 열면 사운드 설정을 바꿀 수 있습니다";
            }
            else if (playbackState == PlaybackState.Opening)
            {
                optionsEnabled = false;
            }
            else if (!hasAudioTrack)
            {
                optionsEnabled = false;
                statusMessage = "오디오 트랙이 없습니다";
            }
            else
            {
                optionsEnabled = true;
                if (failed)
                {
                    statusMessage = AudioOutputNoticePolicy.PresetFallbackMessage;
                }
            }

            AudioSoundOffOption.IsEnabled = optionsEnabled;
            AudioSoundNightOption.IsEnabled = optionsEnabled;
            AudioSoundDialogueOption.IsEnabled = optionsEnabled;
            AudioSoundLoudnessOption.IsEnabled = optionsEnabled;

            if (string.IsNullOrEmpty(statusMessage))
            {
                AudioSoundStatusText.Text = string.Empty;
                AudioSoundStatusText.Visibility = Visibility.Collapsed;
            }
            else
            {
                AudioSoundStatusText.Text = statusMessage;
                AudioSoundStatusText.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            _suppressSoundOptionEvent = false;
        }
    }

    public void OnAudioOutputChanged(AudioOutputChange change)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_flyoutKind == MediaTrackKind.Audio && _flyoutState.TrackOpen)
            {
                RefreshAudioSoundSection();
            }

            if (_audioNoticePolicy.Enqueue(change))
            {
                _audioNoticeTimer.Stop();
                _audioNoticeTimer.Start();
            }
        });
    }

    public void OnSoundPresetFallback(AudioPreset requested, AudioPreset effective, SoundPresetFallbackReason reason)
    {
        Dispatcher.BeginInvoke(() =>
        {
            _soundPreset = effective;
            _soundPresetFailed = true;
            if (_flyoutKind == MediaTrackKind.Audio && _flyoutState.TrackOpen)
            {
                RefreshAudioSoundSection();
            }

            if (ErrorText.Visibility != Visibility.Visible)
            {
                ShowOsd(AudioOutputNoticePolicy.PresetFallbackMessage);
            }
        });
    }

    private void AudioNoticeTimer_Tick(object? sender, EventArgs e)
    {
        _audioNoticeTimer.Stop();
        var decision = _audioNoticePolicy.FlushImmediate(ErrorText.Visibility == Visibility.Visible);
        switch (decision.Kind)
        {
            case AudioNoticeActionKind.ShowErrorText:
                _audioErrorShown = true;
                ErrorText.Text = decision.Message ?? AudioOutputNoticePolicy.UnavailableErrorMessage;
                ErrorText.Visibility = Visibility.Visible;
                ShowChrome();
                break;
            case AudioNoticeActionKind.ClearErrorTextAndShowOsd:
                if (_audioErrorShown)
                {
                    ErrorText.Text = string.Empty;
                    ErrorText.Visibility = Visibility.Collapsed;
                    _audioErrorShown = false;
                }

                if (ErrorText.Visibility != Visibility.Visible && !string.IsNullOrEmpty(decision.Message))
                {
                    ShowOsd(decision.Message);
                }

                break;
            case AudioNoticeActionKind.ShowOsd:
                if (ErrorText.Visibility != Visibility.Visible && !string.IsNullOrEmpty(decision.Message))
                {
                    ShowOsd(decision.Message);
                }

                break;
        }

        if (_flyoutKind == MediaTrackKind.Audio && _flyoutState.TrackOpen)
        {
            RefreshAudioSoundSection();
        }
    }

    private static void LogAudioPrefs(string level, string code, string detail)
    {
        (Application.Current as App)?.Logger?.Log(level, code, detail);
    }

    private static void LogRenderPrefs(string level, string code, string detail)
    {
        (Application.Current as App)?.Logger?.Log(level, code, detail);
    }

    private void RenderToneMapOption_Checked(object sender, RoutedEventArgs e)
    {
        if (_renderUiSync || _facade is null || _closed)
        {
            return;
        }

        ToneMappingMode requested;
        if (ReferenceEquals(sender, RenderToneMapBt2390Option))
        {
            requested = ToneMappingMode.Bt2390;
        }
        else if (ReferenceEquals(sender, RenderToneMapSplineOption))
        {
            requested = ToneMappingMode.Spline;
        }
        else if (ReferenceEquals(sender, RenderToneMapReinhardOption))
        {
            requested = ToneMappingMode.Reinhard;
        }
        else if (ReferenceEquals(sender, RenderToneMapClipOption))
        {
            requested = ToneMappingMode.Clip;
        }
        else
        {
            requested = ToneMappingMode.Auto;
        }

        if (!_toneMappingFailed && requested == _requestedToneMapping)
        {
            return;
        }

        _requestedToneMapping = requested;
        _ = _facade.SetToneMapping(requested);
        var state = _facade.GetVideoRenderState();
        _toneMappingFailed = state.ApplyFailed;
        if (!state.ApplyFailed && state.FallbackReason != ToneMappingFallbackReason.RendererUnsupported)
        {
            _renderPrefs = new VideoRenderPrefs(requested);
            VideoRenderPrefsStore.Persist(_renderPrefs, log: LogRenderPrefs);
            RefreshRenderSection();
            ShowOsd(RenderSectionPresenter.FormatOsd(state.EffectiveMode));
        }
        else
        {
            RefreshRenderSection();
        }
    }

    private void RefreshRenderSection()
    {
        var state = _facade?.GetVideoRenderState()
            ?? new VideoRenderState(
                _requestedToneMapping,
                _requestedToneMapping,
                "auto",
                RendererKind.Unknown,
                HdrTransferKind.Unknown,
                OutputTransferKind.Unknown,
                false,
                false,
                ToneMappingFallbackReason.None,
                _toneMappingFailed,
                false,
                PlaybackState.Idle);

        var view = RenderSectionPresenter.Present(state);
        _renderUiSync = true;
        try
        {
            RenderRendererText.Text = view.RendererText;
            RenderContentText.Text = view.ContentText;
            RenderDisplayText.Text = view.DisplayText;
            RenderProcessingText.Text = view.ProcessingText;

            RenderToneMapAutoOption.IsChecked = state.RequestedMode == ToneMappingMode.Auto;
            RenderToneMapBt2390Option.IsChecked = state.RequestedMode == ToneMappingMode.Bt2390;
            RenderToneMapSplineOption.IsChecked = state.RequestedMode == ToneMappingMode.Spline;
            RenderToneMapReinhardOption.IsChecked = state.RequestedMode == ToneMappingMode.Reinhard;
            RenderToneMapClipOption.IsChecked = state.RequestedMode == ToneMappingMode.Clip;

            RenderToneMapAutoOption.IsEnabled = view.OptionsEnabled;
            RenderToneMapBt2390Option.IsEnabled = view.OptionsEnabled;
            RenderToneMapSplineOption.IsEnabled = view.OptionsEnabled;
            RenderToneMapReinhardOption.IsEnabled = view.OptionsEnabled;
            RenderToneMapClipOption.IsEnabled = view.OptionsEnabled;

            if (string.IsNullOrEmpty(view.ReasonText))
            {
                RenderReasonText.Text = string.Empty;
                RenderReasonText.Visibility = Visibility.Collapsed;
            }
            else
            {
                RenderReasonText.Text = view.ReasonText;
                RenderReasonText.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            _renderUiSync = false;
        }
    }

    public void OnVideoRenderChanged(VideoRenderChange change)
    {
        if (_closed)
        {
            return;
        }

        Dispatcher.BeginInvoke(() =>
        {
            if (_closed)
            {
                return;
            }

            _toneMappingFailed = change.State.ApplyFailed;
            if (_flyoutState.MediaInfoOpen)
            {
                RefreshRenderSection();
            }
        });
    }

    public void OnToneMappingFallback(ToneMappingMode requested, ToneMappingMode effective, ToneMappingFallbackReason reason)
    {
        if (_closed)
        {
            return;
        }

        Dispatcher.BeginInvoke(() =>
        {
            if (_closed)
            {
                return;
            }

            if (reason == ToneMappingFallbackReason.SetRejected)
            {
                _toneMappingFailed = true;
            }

            if (_flyoutState.MediaInfoOpen)
            {
                RefreshRenderSection();
            }
        });
    }

    private void CloseTrackFlyout_Click(object sender, RoutedEventArgs e)
    {
        ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.Close(_flyoutState, FlyoutSlot.Track));
        _flyoutKind = null;
        ArmAutoHide();
    }

    /// <summary>S31 Soft: close TrackFlyout / MediaInfoFlyout / PlaylistPanel if visible. Returns true if any dismissed.</summary>
    private bool SoftTryDismissFlyouts()
    {
        // PC1-F3: also absorb Escape while a flyout/panel is still visible during its close animation.
        var absorbed = FlyoutMutualExclusionPolicy.ShouldAbsorbEscape(
            _flyoutState,
            TrackFlyout.Visibility == Visibility.Visible,
            MediaInfoFlyout.Visibility == Visibility.Visible,
            PlaylistPanel.Visibility == Visibility.Visible);
        if (!absorbed)
        {
            return false;
        }

        if (!_flyoutState.AnyOpen)
        {
            return true;
        }

        ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.DismissAll());
        _flyoutKind = null;
        ArmAutoHide();
        return true;
    }

    private void ToggleTrackFlyout(MediaTrackKind kind, string title)
    {
        if (_flyoutKind == kind && _flyoutState.TrackOpen)
        {
            ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.Close(_flyoutState, FlyoutSlot.Track));
            _flyoutKind = null;
            ArmAutoHide();
            return;
        }

        _flyoutKind = kind;
        TrackFlyoutTitle.Text = title;
        PopulateTrackList(kind);
        ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.Open(_flyoutState, FlyoutSlot.Track));
        ShowChrome();
        _autoHideTimer.Stop();
    }

    private void PopulateTrackList(MediaTrackKind kind)
    {
        if (_facade is null)
        {
            return;
        }

        _suppressTrackSelection = true;
        TrackList.Items.Clear();
        TrackList.Items.Add(new TrackListItem("Off", id: 0, kind));
        foreach (var track in _facade.ListTracks().Where(t => t.Kind == kind))
        {
            var label = $"{track.Id}: {track.Title ?? track.Language ?? kind.ToString()}";
            var item = new TrackListItem(label, track.Id, kind);
            TrackList.Items.Add(item);
            if (track.IsSelected)
            {
                TrackList.SelectedItem = item;
            }
        }

        _suppressTrackSelection = false;
    }

    private void TrackList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressTrackSelection || _facade is null || TrackList.SelectedItem is not TrackListItem item)
        {
            return;
        }

        _facade.SelectTrack(item.Kind, item.Id);
        StatusText.Text = $"Selected {item.Kind} #{item.Id}";
    }

    private void LoadExternalSub_Click(object sender, RoutedEventArgs e)
    {
        if (_facade is null)
        {
            return;
        }

        var dlg = new OpenFileDialog
        {
            Title = "Load external subtitle",
            Filter = "Subtitles|*.srt;*.ass;*.ssa;*.vtt;*.sub|All files|*.*"
        };

        // S41 Soft: reuse LastOpenDirectoryPrefsStore Soft (same prefs as Open media Soft).
        if (LastOpenDirectoryPrefsStore.TryLoad(out var lastDir) && Directory.Exists(lastDir))
        {
            dlg.InitialDirectory = lastDir;
        }

        if (dlg.ShowDialog(this) == true)
        {
            try
            {
                var dir = Path.GetDirectoryName(dlg.FileName);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    LastOpenDirectoryPrefsStore.Persist(dir);
                }
            }
            catch (System.Exception ex)
            {
                // Soft ignore path/IO failures.
                (Application.Current as App)?.Logger?.Log("warn", "last_open_dir_persist_failed", $"{ex.GetType().Name}: {ex.Message}");
            }

            _facade.LoadExternalSubtitle(dlg.FileName);
            PopulateTrackList(MediaTrackKind.Subtitle);
        }
    }

    private void Playlist_Click(object sender, RoutedEventArgs e)
    {
        var open = !_flyoutState.PlaylistOpen;
        var next = open
            ? FlyoutMutualExclusionPolicy.Open(_flyoutState, FlyoutSlot.Playlist)
            : FlyoutMutualExclusionPolicy.Close(_flyoutState, FlyoutSlot.Playlist);
        if (open)
        {
            _flyoutKind = null;
            RefreshPlaylistUi();
            ApplyFlyoutVisibility(next);
            ShowChrome();
            _autoHideTimer.Stop();
        }
        else
        {
            ApplyFlyoutVisibility(next);
            ArmAutoHide();
        }
    }

    private void PlaylistList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        PlaySelectedPlaylistItem();
    }

    private void PlaySelectedPlaylistItem()
    {
        if (PlaylistList.SelectedIndex < 0)
        {
            return;
        }

        PlayPlaylistItemAt(PlaylistList.SelectedIndex);
    }

    private void PlayPlaylistItemAt(int index)
    {
        if (_playlist is null || index < 0 || index >= _playlist.Items.Count)
        {
            return;
        }

        PersistResume();
        _playlist.PlayAt(index);
        SyncCurrentPathFromPlaylist();
        RefreshTransportEnabled();
        RefreshPlaylistUi();
        PersistPlaylistPrefs();
        _positionTimer.Start();
        ArmAutoHide();
    }

    private void RefreshPlaylistUi()
    {
        if (_playlist is null)
        {
            if (PlaylistClearButton is not null)
            {
                PlaylistClearButton.IsEnabled = false;
            }

            return;
        }

        PlaylistList.Items.Clear();
        var items = _playlist.Items;
        PlaylistEmpty.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (PlaylistClearButton is not null)
        {
            // S21 Soft: Clear disabled when empty.
            PlaylistClearButton.IsEnabled = items.Count > 0;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var marker = i == _playlist.CurrentIndex ? "▶ " : "  ";
            PlaylistList.Items.Add($"{marker}{System.IO.Path.GetFileName(items[i])}");
        }

        // S66 Soft: select + scroll to current item (out of range: no selection).
        if (_playlist.CurrentIndex >= 0 && _playlist.CurrentIndex < items.Count)
        {
            PlaylistList.SelectedIndex = _playlist.CurrentIndex;
            PlaylistList.ScrollIntoView(PlaylistList.SelectedItem);
        }
    }

    // --- S21 Soft Playlist Clear ---

    private void PlaylistClear_Click(object sender, RoutedEventArgs e)
    {
        if (_playlist is null || _playlist.Items.Count == 0)
        {
            return;
        }

        PersistResume();
        _playlist.Clear();
        PlaylistList.SelectedIndex = -1;
        RefreshPlaylistUi();
        RefreshTransportEnabled();
        PersistPlaylistPrefs();
        ArmAutoHide();
    }

    // --- S6 theme / auto-hide / resume ---

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        _theme = _theme switch
        {
            AppThemeMode.Dark => AppThemeMode.Light,
            AppThemeMode.Light => AppThemeMode.System,
            _ => AppThemeMode.Dark
        };
        ApplyTheme(_theme);
        PersistThemePrefs();
        RefreshThemeButton();
    }

    private void RefreshThemeButton()
    {
        ThemeButton.ToolTip = $"Theme: {_theme} (click to cycle)";
        var key = _theme switch
        {
            AppThemeMode.Dark => "Lumen.Icon.ThemeDark",
            AppThemeMode.Light => "Lumen.Icon.ThemeLight",
            _ => "Lumen.Icon.ThemeSystem"
        };
        if (TryFindResource(key) is Geometry icon) ThemeButton.Content = icon;
    }

    private void ApplyTheme(AppThemeMode mode)
    {
        var useDark = mode switch
        {
            AppThemeMode.Dark => true,
            AppThemeMode.Light => false,
            AppThemeMode.System => !IsSystemLightTheme(),
            _ => true
        };

        _isDarkTheme = useDark;
        ((App)Application.Current).ApplyColorTheme(useDark);
        if (_hwndInitialized)
        {
            ApplyWindowBackdrop();
        }
    }

    private static bool IsSystemLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int i && i == 1;
        }
        catch (System.Exception ex)
        {
            (Application.Current as App)?.Logger?.Log("warn", "system_theme_read_failed", $"{ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    private void Root_MouseMove(object sender, MouseEventArgs e)
    {
        var pos = e.GetPosition(this);
        if (pos == _lastMovePos)
        {
            return;
        }

        _lastMovePos = pos;
        ShowChrome();
        ArmAutoHide();
    }

    private void ShowChrome()
    {
        _chromeAnimGen++;
        BottomChrome.Visibility = Visibility.Visible;
        BottomChrome.IsHitTestVisible = true;
        AnimateOpacity(BottomChrome, 1.0, MotionPolicy.ChromeShowMs, easeOut: true);
    }

    private void TryAutoHideChrome()
    {
        _autoHideTimer.Stop();
        if (ShouldPauseAutoHide())
        {
            return;
        }

        if (_facade?.GetState() != PlaybackState.Playing)
        {
            return;
        }

        // Phase C-1 G3: pure time-based Opacity fade-out (180ms, 0ms under Reduce Motion).
        var gen = ++_chromeAnimGen;
        AnimateOpacity(
            BottomChrome,
            0.0,
            MotionPolicy.ChromeHideMs,
            easeOut: false,
            onCompleted: () =>
            {
                if (_chromeAnimGen != gen)
                {
                    return;
                }

                BottomChrome.IsHitTestVisible = false;
                if (WindowStyle == WindowStyle.None)
                {
                    // S77 F2: fullscreen only; free the Auto row so no bottom band remains.
                    BottomChrome.Visibility = Visibility.Collapsed;
                }
            });
    }

    private bool ShouldPauseAutoHide() =>
        _chromePinned
        || _flyoutState.AnyOpen
        || BottomChrome.IsMouseOver
        || ErrorText.Visibility == Visibility.Visible;

    // --- Phase C-1: DWM backdrop, pure Opacity motion, and flyout mutual exclusion ---

    private static void LogUiPrefs(string level, string evt, string detail) =>
        (Application.Current as App)?.Logger?.Log(level, evt, detail);

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (_theme == AppThemeMode.System)
            {
                ApplyTheme(_theme);
            }
            else if (_hwndInitialized)
            {
                ApplyWindowBackdrop();
            }
        });
    }

    // Path-free / PII-free: only logs enum names, OS build, and boolean state flags.
    private void LogBackdropApplied(EffectiveBackdrop effective)
    {
        var detail = $"requested={_uiPrefs.Backdrop} effective={effective} motion={_uiPrefs.Motion}"
            + $" os_build={Environment.OSVersion.Version.Build} high_contrast={SystemParameters.HighContrast}"
            + $" fullscreen={WindowStyle == WindowStyle.None}";
        if (detail == _lastBackdropAppliedLog)
        {
            return;
        }

        _lastBackdropAppliedLog = detail;
        (Application.Current as App)?.Logger?.Log("info", "backdrop_applied", detail);
    }

    private void ApplyWindowBackdrop()
    {
        var os = Environment.OSVersion.Version;
        var isFullscreen = WindowStyle == WindowStyle.None;
        var effective = WindowBackdropPolicy.Resolve(
            _uiPrefs.Backdrop,
            os.Major,
            os.Build,
            SystemParameters.HighContrast,
            isFullscreen);
        var supportsDark = WindowBackdropPolicy.SupportsImmersiveDarkMode(os.Major, os.Build);
        var supportsBackdrop = WindowBackdropPolicy.SupportsSystemBackdrop(os.Major, os.Build);

        LogBackdropApplied(effective);

        var hwnd = new WindowInteropHelper(this).Handle;
        var applied = DwmWindowBackdrop.TryApply(
            hwnd,
            _isDarkTheme,
            supportsDark,
            effective,
            supportsBackdrop,
            out var hresult);

        if (effective != EffectiveBackdrop.None && applied)
        {
            Background = Brushes.Transparent;
            if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } compositionTarget)
            {
                compositionTarget.BackgroundColor = Colors.Transparent;
            }

            BottomChrome.SetResourceReference(Border.BackgroundProperty, "Lumen.Surface.ChromeBackdropBrush");
            PlaylistPanel.SetResourceReference(Border.BackgroundProperty, "Lumen.Surface.PanelBackdropBrush");
            return;
        }

        SetResourceReference(BackgroundProperty, "Lumen.Surface.WindowBrush");
        BottomChrome.SetResourceReference(Border.BackgroundProperty, "Lumen.Surface.ChromeBrush");
        PlaylistPanel.SetResourceReference(Border.BackgroundProperty, "Lumen.Surface.RaisedBrush");

        if (effective != EffectiveBackdrop.None && !applied && !_backdropFallbackLogged)
        {
            _backdropFallbackLogged = true;
            (Application.Current as App)?.Logger?.Log(
                "info",
                "backdrop_fallback",
                $"reason=hresult_0x{unchecked((uint)hresult):X8}");
        }
    }

    private IEasingFunction? ResolveEase(bool? easeOut)
    {
        if (easeOut is null)
        {
            return null;
        }

        var key = easeOut.Value ? "Lumen.Ease.Out" : "Lumen.Ease.In";
        return TryFindResource(key) as IEasingFunction
            ?? new CubicEase { EasingMode = easeOut.Value ? EasingMode.EaseOut : EasingMode.EaseIn };
    }

    private void AnimateOpacity(
        UIElement element,
        double toOpacity,
        int nominalMs,
        bool? easeOut,
        Action? onCompleted = null)
    {
        var durationMs = MotionPolicy.ResolveDurationMs(
            nominalMs,
            _uiPrefs.Motion,
            SystemParameters.ClientAreaAnimation);

        if (durationMs <= 0)
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = toOpacity;
            onCompleted?.Invoke();
            return;
        }

        var anim = new DoubleAnimation(toOpacity, new Duration(TimeSpan.FromMilliseconds(durationMs)))
        {
            EasingFunction = ResolveEase(easeOut),
            FillBehavior = FillBehavior.HoldEnd
        };

        if (onCompleted is not null)
        {
            anim.Completed += (_, _) => onCompleted();
        }

        element.BeginAnimation(UIElement.OpacityProperty, anim, HandoffBehavior.SnapshotAndReplace);
    }

    private void UpdateSeekThumbOpacity()
    {
        if (SeekSlider.Template?.FindName("SeekThumb", SeekSlider) is not Thumb thumb)
        {
            return;
        }

        var show = SeekSlider.IsMouseOver || SeekSlider.IsMouseCaptureWithin || SeekSlider.IsKeyboardFocused;
        AnimateOpacity(thumb, show ? 1.0 : 0.0, MotionPolicy.SeekThumbMs, easeOut: show);
    }

    private void ApplyFlyoutVisibility(FlyoutVisibilityState next)
    {
        var prev = _flyoutState;
        _flyoutState = next;

        if (next.TrackOpen != prev.TrackOpen)
        {
            if (next.TrackOpen)
            {
                OpenFadeElement(TrackFlyout, ref _trackFlyoutAnimGen);
            }
            else
            {
                CloseFadeElement(TrackFlyout, ref _trackFlyoutAnimGen);
            }
        }

        if (next.MediaInfoOpen != prev.MediaInfoOpen)
        {
            if (next.MediaInfoOpen)
            {
                OpenFadeElement(MediaInfoFlyout, ref _mediaInfoAnimGen);
            }
            else
            {
                CloseFadeElement(MediaInfoFlyout, ref _mediaInfoAnimGen);
            }
        }

        if (next.PlaylistOpen != prev.PlaylistOpen)
        {
            if (next.PlaylistOpen)
            {
                SideColumn.Width = new GridLength(300);
                OpenFadeElement(PlaylistPanel, ref _playlistAnimGen);
            }
            else
            {
                CloseFadeElement(PlaylistPanel, ref _playlistAnimGen, onCollapsed: () =>
                {
                    SideColumn.Width = new GridLength(0);
                });
            }

            PersistPlaylistPanelPrefs();
        }
    }

    private void OpenFadeElement(UIElement element, ref int animGen)
    {
        animGen++;
        if (element.Visibility != Visibility.Visible)
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = 0;
            element.Visibility = Visibility.Visible;
        }

        AnimateOpacity(element, 1.0, MotionPolicy.FlyoutOpenMs, easeOut: true);
    }

    private void CloseFadeElement(UIElement element, ref int animGen, Action? onCollapsed = null)
    {
        var gen = ++animGen;
        if (element.Visibility != Visibility.Visible)
        {
            onCollapsed?.Invoke();
            return;
        }

        // Capture generation check via element tag/closure so rapid reopen cancels collapse.
        AnimateOpacity(
            element,
            0.0,
            MotionPolicy.FlyoutCloseMs,
            easeOut: false,
            onCompleted: () =>
            {
                var currentGen = ReferenceEquals(element, TrackFlyout) ? _trackFlyoutAnimGen
                    : ReferenceEquals(element, MediaInfoFlyout) ? _mediaInfoAnimGen
                    : _playlistAnimGen;
                if (currentGen != gen)
                {
                    return;
                }

                element.Visibility = Visibility.Collapsed;
                onCollapsed?.Invoke();
            });
    }

    private void ArmAutoHide()
    {
        ShowChrome();
        _autoHideTimer.Stop();
        if (!ShouldPauseAutoHide() && _facade?.GetState() == PlaybackState.Playing)
        {
            _autoHideTimer.Start();
        }
    }

    // S73 U1-a: re-arm auto-hide once the pointer leaves the bottom chrome.
    private void BottomChrome_MouseLeave(object sender, MouseEventArgs e) => ArmAutoHide();



    // --- S19 Theme prefs Soft ---

    private static AppThemeMode LoadInitialTheme() =>
        ThemePrefsStore.TryLoad(out var theme) ? theme : AppThemeMode.Dark;

    private void PersistThemePrefs() => ThemePrefsStore.Persist(_theme);

    // --- S36 Chrome pin prefs Soft ---

    private void ApplyPersistedChromePinPrefs()
    {
        if (!ChromePinPrefsStore.TryLoad(out var pinned) || !pinned)
        {
            return;
        }

        _chromePinned = true;
        ShowChrome();
        _autoHideTimer.Stop();
    }

    private void PersistChromePinPrefs() => ChromePinPrefsStore.Persist(_chromePinned);

    // --- S45 Playlist panel prefs Soft ---

    private void ApplyPersistedPlaylistPanelPrefs()
    {
        if (!PlaylistPanelPrefsStore.TryLoad(out var open) || !open)
        {
            return;
        }

        RefreshPlaylistUi();
        _flyoutState = FlyoutMutualExclusionPolicy.Open(_flyoutState, FlyoutSlot.Playlist);
        PlaylistPanel.Opacity = 1;
        PlaylistPanel.Visibility = Visibility.Visible;
        SideColumn.Width = new GridLength(300);
        ShowChrome();
        _autoHideTimer.Stop();
    }

    private void PersistPlaylistPanelPrefs() =>
        PlaylistPanelPrefsStore.Persist(_flyoutState.PlaylistOpen);

    // --- S38 Topmost prefs Soft ---

    private void ApplyPersistedTopmostPrefs()
    {
        if (!TopmostPrefsStore.TryLoad(out var topmost))
        {
            return;
        }

        Topmost = topmost;
    }

    private void PersistTopmostPrefs() => TopmostPrefsStore.Persist(Topmost);

    // --- S18 Volume prefs Soft ---

    private void ApplyPersistedVolumePrefs()
    {
        if (_facade is null)
        {
            return;
        }

        if (!VolumePrefsStore.TryLoad(out var volume, out var mute))
        {
            volume = 80;
            mute = false;
        }

        VolumeSlider.Value = volume;
        _lastAudibleVolume = volume > 0 ? volume : 80;
        _facade.SetVolume(volume);
        _muteUi = mute;
        _facade.SetMute(mute);
        RefreshMuteGlyph();
    }

    private void PersistVolumePrefs()
    {
        var volume = (int)Math.Round(Math.Clamp(VolumeSlider.Value, 0, 100));
        VolumePrefsStore.Persist(volume, _muteUi);
    }

    // --- S20 Playlist prefs Soft ---

    private void ApplyPersistedPlaylistPrefs()
    {
        if (_playlist is null)
        {
            return;
        }

        if (!PlaylistPrefsStore.TryLoad(out var paths, out var savedIndex))
        {
            return;
        }

        var existsCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        bool Keep(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            if (!existsCache.TryGetValue(path, out var exists))
            {
                exists = System.IO.File.Exists(path);
                existsCache[path] = exists;
            }

            return exists;
        }

        _playlist.Clear();
        foreach (var path in paths)
        {
            if (!Keep(path))
            {
                // Soft skip missing / blank paths — no auto Open/Play.
                continue;
            }

            _playlist.Add(path);
        }

        // A1: restore selection index only — never Open or auto-play.
        var restoredIndex = PlaylistRestoreMap.MapIndex(paths, savedIndex, Keep);
        _playlist.RestoreCurrent(restoredIndex);
        RefreshPlaylistUi();
        RefreshTransportEnabled();
    }

    private void PersistPlaylistPrefs()
    {
        if (_playlist is null)
        {
            PlaylistPrefsStore.Persist(Array.Empty<string>(), -1);
            return;
        }

        PlaylistPrefsStore.Persist(_playlist.Items, _playlist.CurrentIndex);
    }

    private void PersistResume()
    {
        if (_resume is null || string.IsNullOrWhiteSpace(_currentPath) || _facade is null)
        {
            return;
        }

        _resume.Save(_currentPath, _facade.GetPosition(), _facade.GetDuration());
    }

    /// <summary>S8 Soft: queue resume position; seek only after first frame (opening race).</summary>
    private void ArmPendingResume(string path, SeekOrigin origin = SeekOrigin.Resume)
    {
        _pendingResumeSeconds = null;
        _pendingResumeOrigin = origin;
        if (_resume is null || string.IsNullOrWhiteSpace(path) || !_resume.TryLoad(path, out var pos) || pos < 1)
        {
            return;
        }

        _pendingResumeSeconds = pos;
    }

    private void ApplyPendingResumeAtFirstFrame()
    {
        if (_facade is null || _pendingResumeSeconds is not double pos)
        {
            return;
        }

        var origin = _pendingResumeOrigin;
        _pendingResumeSeconds = null;
        _facade.Seek(pos, new SeekTag(_facade.NextSeekSeq(), origin, 0));
        StatusText.Text = $"Resumed at {FormatTime(pos, true)}";
    }


    // --- S11 Opening spinner Soft ---

    private void SetOpeningSpinner(bool visible)
    {
        if (OpeningSpinner is null)
        {
            return;
        }

        var gen = ++_spinnerAnimGen;
        if (visible)
        {
            if (OpeningSpinner.Visibility != Visibility.Visible)
            {
                OpeningSpinner.BeginAnimation(UIElement.OpacityProperty, null);
                OpeningSpinner.Opacity = 0;
                OpeningSpinner.Visibility = Visibility.Visible;
            }

            OpeningSpinner.IsIndeterminate = true;
            AnimateOpacity(OpeningSpinner, 0.9, MotionPolicy.FastMs, easeOut: true);
            return;
        }

        if (OpeningSpinner.Visibility != Visibility.Visible)
        {
            OpeningSpinner.IsIndeterminate = false;
            return;
        }

        AnimateOpacity(
            OpeningSpinner,
            0.0,
            MotionPolicy.FastMs,
            easeOut: false,
            onCompleted: () =>
            {
                if (_spinnerAnimGen != gen)
                {
                    return;
                }

                OpeningSpinner.Visibility = Visibility.Collapsed;
                OpeningSpinner.IsIndeterminate = false;
            });
    }

    public void OnFirstFrame()
    {
        Dispatcher.Invoke(() =>
        {
            SetOpeningSpinner(false);
            StatusText.Text = "First frame";
            ResizeRenderHost();
            _positionTimer.Start();
            PollPosition();
            if (_flyoutKind is MediaTrackKind kind)
            {
                PopulateTrackList(kind);
            }

            RefreshPlaylistUi();
            ArmAutoHide();
            ApplyPendingResumeAtFirstFrame();
            SoftUpdateWindowTitle();
#if DMP_DIAG
            (Application.Current as App)?.DiagSeek?.Start();
#endif
        });
    }

    // S56 Soft: window title = "<file> - Desktop Media Player"; read-only on _currentPath, no-op on failure.
    private void SoftUpdateWindowTitle()
    {
        try
        {
            var name = string.IsNullOrWhiteSpace(_currentPath) ? null : Path.GetFileName(_currentPath);
            if (!string.IsNullOrEmpty(name))
            {
                Title = $"{name} - Desktop Media Player";
            }
        }
        catch (System.Exception ex)
        {
            (Application.Current as App)?.Logger?.Log("warn", "window_title_update_failed", $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    public void OnStateChanged(PlaybackState state)
    {
        Dispatcher.Invoke(() =>
        {
            StatusText.Text = $"State: {state}";
            if (state == PlaybackState.Opening)
            {
                _durationSeconds = 0;
            }
            SetOpeningSpinner(state == PlaybackState.Opening);

            if (state is PlaybackState.Playing or PlaybackState.Opening or PlaybackState.Paused)
            {
                _positionTimer.Start();
            }

            if (state is PlaybackState.Paused or PlaybackState.Stopped or PlaybackState.Ended)
            {
                PersistResume();
                ShowChrome();
                _autoHideTimer.Stop();
            }
            else if (state == PlaybackState.Playing)
            {
                ArmAutoHide();
            }

            if (state is PlaybackState.Stopped or PlaybackState.Ended or PlaybackState.Error
                or PlaybackState.Idle)
            {
                SetOpeningSpinner(false);
            }

            var playing = state == PlaybackState.Playing;
            if (TryFindResource(playing ? "Lumen.Icon.Pause" : "Lumen.Icon.Play") is Geometry icon) PlayButton.Content = icon;
            PlayButton.ToolTip = playing ? "Pause" : "Play";
            if (state == PlaybackState.Playing)
            {
                _audioNoticePolicy.MarkFirstMediaLoaded();
            }

            if (_flyoutKind == MediaTrackKind.Audio && _flyoutState.TrackOpen)
            {
                RefreshAudioSoundSection();
            }

            RefreshTransportEnabled();
            RefreshPlaylistUi();
            SyncMuteFromEngine();
        });
    }

    public void OnError(string code, string message, bool recoverable)
    {
        Dispatcher.Invoke(() => ShowError($"[{code}] {message} (recoverable={recoverable})"));
    }

    public void OnHardwareAccelChanged(bool active, string reason)
    {
        Dispatcher.Invoke(() =>
        {
            StatusText.Text = active
                ? $"HW accel active: {reason}"
                : $"HW accel inactive: {reason}";
        });
    }

    public void OnPositionChanged(double positionSeconds, double durationSeconds)
    {
        Dispatcher.Invoke(() => ApplyTimeline(positionSeconds, durationSeconds));
    }


    // --- S7 ---

    private void FrameStep_Click(object sender, RoutedEventArgs e)
    {
        _facade?.FrameStep(1);
        _facade?.Pause();
        ShowChrome();
        _autoHideTimer.Stop();
    }

    private void FrameBack_Click(object sender, RoutedEventArgs e)
    {
        _facade?.FrameStep(-1);
        _facade?.Pause();
        ShowChrome();
        _autoHideTimer.Stop();
    }

    /// <summary>S62 Soft: OSD "Screenshot → file" after screenshot save; display only.</summary>
    private void ShowScreenshotOsd(string path) => ShowOsd($"Screenshot → {Path.GetFileName(path)}");

    private void Screenshot_Click(object sender, RoutedEventArgs e)
    {
        if (_facade is null)
        {
            return;
        }

        var dlg = new SaveFileDialog
        {
            Title = "Save screenshot",
            Filter = "PNG image|*.png|JPEG image|*.jpg",
            FileName = $"capture-{DateTime.Now:yyyyMMdd-HHmmss}.png"
        };

        // S46 Soft: reuse LastOpenDirectoryPrefsStore Soft (same prefs Soft as Open/Sub Soft).
        if (LastOpenDirectoryPrefsStore.TryLoad(out var lastDir) && Directory.Exists(lastDir))
        {
            dlg.InitialDirectory = lastDir;
        }

        if (dlg.ShowDialog(this) == true)
        {
            try
            {
                var dir = Path.GetDirectoryName(dlg.FileName);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    LastOpenDirectoryPrefsStore.Persist(dir);
                }
            }
            catch (System.Exception ex)
            {
                // Soft ignore path/IO failures.
                (Application.Current as App)?.Logger?.Log("warn", "last_open_dir_persist_failed", $"{ex.GetType().Name}: {ex.Message}");
            }

            _facade.Screenshot(dlg.FileName);
            StatusText.Text = $"Screenshot → {dlg.FileName}";
            ShowScreenshotOsd(dlg.FileName);
        }
    }

    private void Info_Click(object sender, RoutedEventArgs e)
    {
        if (_facade is null)
        {
            return;
        }

        if (_flyoutState.MediaInfoOpen)
        {
            ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.Close(_flyoutState, FlyoutSlot.MediaInfo));
            ArmAutoHide();
            return;
        }

        var info = _facade.GetMediaInfo();
        MediaInfoText.Text =
            "Path: " + (info.Path ?? "-") + "\n" +
            "Title: " + (info.Title ?? "-") + "\n" +
            "Format: " + (info.Format ?? "-") + "\n" +
            "Video: " + (info.VideoCodec ?? "-") + " " + info.Width + "x" + info.Height + "\n" +
            "Audio: " + (info.AudioCodec ?? "-") + "\n" +
            "Duration: " + FormatTime(info.DurationSeconds, info.DurationSeconds > 0);
        RefreshRenderSection();
        _flyoutKind = null;
        ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.Open(_flyoutState, FlyoutSlot.MediaInfo));
        ShowChrome();
        _autoHideTimer.Stop();
    }

    private void CloseInfo_Click(object sender, RoutedEventArgs e)
    {
        ApplyFlyoutVisibility(FlyoutMutualExclusionPolicy.Close(_flyoutState, FlyoutSlot.MediaInfo));
        ArmAutoHide();
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
#if DMP_DIAG
        (Application.Current as App)?.DiagSeek?.Stop();
#endif
        WindowBoundsStore.Persist(this);
        PersistVolumePrefs();
        PersistThemePrefs();
        PersistChromePinPrefs();
        PersistPlaylistPanelPrefs();
        PersistTopmostPrefs();
        PersistPlaylistPrefs();
        PersistResume();
        CancelScrub();
        if (_userPreferenceSubscribed)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            _userPreferenceSubscribed = false;
        }

        _positionTimer.Stop();
        _autoHideTimer.Stop();
        _osdHoldTimer.Stop();
        _audioNoticeTimer.Stop();
        _audioNoticePolicy.ResetPending();
        SetOpeningSpinner(false);
        try
        {
            _facade?.RenderHost?.Detach();
            _facade?.RemoveRenderObserver(this);
            _facade?.RemoveAudioObserver(this);
            _facade?.RemoveObserver(this);
        }
        catch (System.Exception ex)
        {
            // ignore
            (Application.Current as App)?.Logger?.Log("warn", "window_teardown_failed", $"{ex.GetType().Name}: {ex.Message}");
        }

        base.OnClosed(e);
    }

    private sealed class TrackListItem
    {
        public TrackListItem(string label, int id, MediaTrackKind kind)
        {
            Label = label;
            Id = id;
            Kind = kind;
        }

        public string Label { get; }
        public int Id { get; }
        public MediaTrackKind Kind { get; }
        public override string ToString() => Label;
    }
}
