using System.ComponentModel;
using System.IO;
using System.Windows;
using CapParse.Capture;
using CapParse.Configuration;
using CapParse.OCR;
using CapParse.Platform;
using CapParse.Themes;
using CapParse.UI;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using WinForms = System.Windows.Forms;

namespace CapParse;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private readonly CaptureCoordinator _captureCoordinator = new();
    // The settings in force and the only path to their file, loaded once at
    // construction. A missing or unusable file yields the defaults, so this
    // never throws.
    private readonly SettingsSession _session;
    // Resolves the theme preference (V0.2) and applies the matching
    // token dictionary to the application resources. The resolver
    // consults the Windows "apps" light/dark setting only when the
    // preference is System.
    private readonly ThemeService _themeService =
        new(new ThemeResolver(WindowsSystemTheme.CurrentAppTheme));
    // The OCR engine is created lazily on the first recognition, so
    // starting the app costs nothing; the coordinator releases it on exit.
    private readonly OcrCoordinator _ocrCoordinator = new();
    // Explicit state of the OCR runs; the main window is a view of it.
    private readonly OcrRunState _ocrState = new();
    private WinForms.NotifyIcon? _trayIcon;
    // TEMPORARY diagnostics (opt-in CAPPARSE_TRACE): hidden message window
    // that logs the shell broadcasts which make WinForms' NotifyIcon
    // remove and re-add the tray icon. Created in OnStartup only when the
    // trace channel is active; it never affects behavior (see
    // TrayBroadcastTraceWindow).
    private WinForms.NativeWindow? _traceBroadcastWindow;
    // The tray icon's context menu (its items and their callbacks). The
    // "Capturar" item's enabled state is kept in sync with the mode that
    // is effectively in force (see UpdateTrayCaptureItem), so the direct
    // mode disables it visually and its guarded callback can never start
    // a traditional capture.
    private TrayMenu? _trayMenu;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private GlobalHotkey? _hotkey;
    // The operational owner of the traditional capture hotkey's
    // registration (the combination it is registered with, or null): it
    // starts at startup according to the mode, follows the settings
    // window's pending mode while the window is open (a pending direct
    // mode suspends it for the duration of the shortcut mapping), and is
    // the single source the views read through ActiveHotkey. Created in
    // OnStartup, like the other services that need the UI thread.
    private CaptureHotkeyCoordinator? _captureHotkey;
    // Suspends the hotkeys while a combination is being recorded.
    private HotkeyRecording? _hotkeyRecording;
    // The open settings window's pending direct mode (its toggle), or
    // false when no settings window is open: the traditional capture's
    // callback guard reads it, so a press of the traditional combination
    // while the window holds a pending direct mode can never start a
    // capture. Kept in the application — not the window — because the
    // guard runs in the hotkey callback, outside the window.
    private bool _settingsPendingDirectMode;
    private FrozenOverlaySession? _overlaySession;
    // The application's own transient confirmation (the toast): one
    // instance, created lazily on the first confirmed result and reused
    // for every later one (a new confirmation replaces the current one in
    // place). It is the single presentation of a capture operation's
    // result: the legacy tray balloon no longer mirrors a capture result
    // (presenting the same operation twice on screen was the duplication
    // fixed in §73) — it is kept only for the first-run mode notice.
    // Closed in ExitApplication so it can never outlive the process.
    private CaptureToastWindow? _toastWindow;
    // The last result that was confirmed (shown in the toast and
    // recorded for the tray tooltip's later query), or null while no
    // operation has produced a result. Only real results are recorded
    // here: a cancelled operation records nothing, and a later result
    // always replaces the earlier line, so the tooltip can never keep a
    // stale success standing after a failure.
    private CaptureConfirmation? _lastConfirmation;
    // True from the first trigger of a capture until the attempt ends
    // (session closed, or the attempt failed). Unlike _overlaySession,
    // which is only assigned after the constructor returns, this guard
    // also covers the construction: the constructor pumps the UI thread,
    // so a second hotkey/tray trigger can reenter StartCapture while one
    // is in flight.
    private bool _captureInFlight;
    private readonly LastCapture _lastCapture = new();
    // Cancellation token of the in-flight recognition, if any. A new
    // capture cancels it so a stale recognition can never publish its
    // result over a newer one.
    private CancellationTokenSource? _ocrCancellation;
    private OcrResult? _lastOcrResult;
    // The in-memory OCR history of the session. A run adds an entry only
    // when it completes validly (see RecognizeCropAsync), so a superseded or
    // cancelled run never records a stale result here.
    private readonly OcrHistory _history = new();
    // The services the direct capture actions use (direct mode). The
    // runner owns its own stateless clipboard and save-dialog services
    // (the main window keeps its copies); its recognition delegate is the
    // same core the traditional flow uses (see RunRecognitionAsync), so a
    // direct OCR run updates the shared run state and history exactly like
    // any other run — there is no second OCR pipeline. Its save delegate
    // composes the configured save policy at the moment of the action
    // (dialog, or the configured folder), so a settings change applies to
    // the next action without a restart. Created in OnStartup because a
    // field initializer cannot bind its delegates to this instance's
    // methods.
    private DirectActionRunner? _directRunner;
    // Single-instance guard: acquired on the UI thread in OnStartup and
    // released on the same thread in OnExit; the OS also reclaims the mutex
    // if the process terminates unexpectedly.
    private SingleInstanceGuard? _singleInstance;

    // The running instance's side of the restore channel: a second launch
    // signals it to present the main window. Created right after the mutex
    // is acquired, released first on shutdown (see InstanceRestoreChannel).
    private InstanceRestoreChannel.Listener? _restoreListener;
    // Starting → Running → ShuttingDown. Turns ShuttingDown when the
    // shutdown is requested, which WPF's own HasShutdownStarted does not
    // report until the dispatcher stops (see AppLifecycle).
    private readonly AppLifecycle _lifecycle = new();

    // The single owner of the Windows startup entry. Release: the user's
    // startup list; Debug: a file of the isolated profile, or nothing at all
    // (see StartupRegistryFactory), so a development copy is never
    // registered with Windows.
    private readonly WindowsStartupManager _startup =
        new(StartupRegistryFactory.Create(IsolatedProfileDirectory), Environment.ProcessPath);

    // How this process was started (manual, or by Windows at sign-in).
    private LaunchPlan _launch = new(Automatic: false);

    // A startup warning of a launch by Windows: shown when the user first
    // opens the main window instead of over the sign-in.
    private string? _deferredStartupWarning;

    // Stable, session-scoped (no "Global\" prefix) name for the single-
    // instance mutex. The suffix lets the name evolve if the semantics ever
    // change, without colliding with an older build.
    private const string SingleInstanceName = "CapParse.SingleInstance.v1";

    private static string InstanceName
    {
        get
        {
#if DEBUG
            // An isolated copy never competes with the user's instance, and two
            // of them stand for two Windows sessions over one settings file.
            if (SettingsLocation.IsolatedDirectory is not null)
            {
                return SingleInstanceName + ".Isolated." + Environment.GetEnvironmentVariable("CAPPARSE_ISOLATED_INSTANCE");
            }
#endif
            return SingleInstanceName;
        }
    }

    private static string? IsolatedProfileDirectory
    {
        get
        {
#if DEBUG
            return SettingsLocation.IsolatedDirectory;
#else
            return null;
#endif
        }
    }

    public App()
    {
#if DEBUG
        WriteIsolationEvidence();
#endif
        _session = new SettingsSession(new SettingsStore(SettingsLocation.SettingsPath));
        _session.Changed += OnSettingsChanged;
        _session.NoticeChanged += () => _mainWindow?.RefreshSettingsNotice();
    }

#if DEBUG
    // Which settings file an isolated copy uses, recorded before it is read.
    private static void WriteIsolationEvidence()
    {
        if (SettingsLocation.IsolatedDirectory is { } directory)
        {
            File.AppendAllText(
                Path.Combine(directory, "isolation.log"),
                $"{DateTime.Now:O} pid={Environment.ProcessId} exe={Environment.ProcessPath} settings={SettingsLocation.SettingsPath}{Environment.NewLine}");
        }
    }
#endif

    /// <summary>
    /// The notice about the settings file (it could not be loaded or saved
    /// safely, or it was replaced after a backup), or null. Views show it
    /// inline.
    /// </summary>
    public string? SettingsNoticeText => _session.Notice;

    // Replaced, never modified, when a change is applied.
    private AppSettings CurrentSettings => _session.Settings;

    public CaptureCoordinator CaptureCoordinator => _captureCoordinator;

    /// <summary>
    /// The traditional capture hotkey that is currently registered
    /// globally, or null when no combination could be registered (or the
    /// direct mode is in force, which keeps it unregistered for the whole
    /// session). Views read this to display the active shortcut.
    /// </summary>
    public HotkeySetting? ActiveHotkey => _captureHotkey?.Active;

    /// <summary>
    /// The shortcuts in force right now: the committed settings, the open
    /// settings window's pending mode and the live registrations. Built on
    /// every read, so it can never be stale; views read it when they are
    /// created and again on <see cref="ShortcutsChanged"/>.
    /// </summary>
    public ShortcutStatus Shortcuts => new(
        CurrentSettings,
        _settingsPendingDirectMode,
        ActiveHotkey,
        slot => _hotkey is not null && _hotkey.IsRegistered(slot));

    /// <summary>
    /// Raised on the UI thread whenever <see cref="Shortcuts"/> may have
    /// changed: after the startup registration, after settings are applied
    /// or a change is rolled back, when the settings window's pending mode
    /// changes or the window closes, and when a registration is lost.
    /// </summary>
    public event EventHandler? ShortcutsChanged;

    /// <summary>
    /// What Windows has for CapParse in its startup list right now — read
    /// each time, never assumed from the preference.
    /// </summary>
    public StartupRegistrationState StartWithWindowsState => _startup.GetState();

    /// <summary>The application is quitting: start no work, open nothing.</summary>
    private bool IsShuttingDown => _lifecycle.IsShuttingDown || Dispatcher.HasShutdownStarted;

    /// <summary>
    /// A full copy of the settings in force.
    /// </summary>
    public AppSettings SavedSettingsSnapshot() => CurrentSettings.Clone();

    /// <summary>
    /// The operational state of a direct-mode slot (see
    /// <see cref="DirectSlotState"/>): registered with the OS, and with
    /// which combination, right now. Views read this to note a configured
    /// slot whose combination could not be registered.
    /// </summary>
    public DirectSlotState DirectSlotOperationalState(int slot)
    {
        var registered = _hotkey is not null && _hotkey.IsRegistered(slot);
        return registered
            ? new DirectSlotState(true, CurrentSettings.DirectSlot(slot))
            : DirectSlotState.Off;
    }

    /// <summary>
    /// The selection of the last capture that produced a crop, in
    /// virtual-desktop physical coordinates, or null if none did yet. A
    /// cancelled selection keeps the previous one (see LastCapture).
    /// </summary>
    public System.Drawing.Rectangle? LastSelection => _lastCapture.Selection;

    /// <summary>
    /// The cropped bitmap of the last capture that produced one (32bpp
    /// ARGB, exactly the selection's size), or null if none did yet. The
    /// application owns the bitmap: a new crop disposes the previous one, a
    /// cancelled, empty or failed selection keeps it (decision D3), and the
    /// application disposes it on exit.
    /// </summary>
    public System.Drawing.Bitmap? LastCrop => _lastCapture.Crop;

    /// <summary>
    /// The OCR result of the last capture whose crop was recognized,
    /// or null if none has completed yet, its recognition was cancelled,
    /// or it failed. A capture without a crop (a cancelled selection)
    /// keeps the previous result (decision D3). An image without
    /// text is a valid, empty result and is exposed like any other.
    /// M8-B presents this result to the user.
    /// </summary>
    public OcrResult? LastOcrResult => _lastOcrResult;

    /// <summary>
    /// The explicit state of the OCR runs (initial, processing, text,
    /// no text, failed). Views read it; only <see cref="RecognizeCropAsync"/>
    /// changes it.
    /// </summary>
    public OcrRunState OcrState => _ocrState;

    /// <summary>
    /// The in-memory OCR history of the session: the recognized results of
    /// previous captures, most recent first, at most
    /// <see cref="OcrHistory.MaxEntries"/> entries. Independent of
    /// <see cref="LastOcrResult"/> and <see cref="OcrState"/>: consulting a
    /// history entry never changes the current result or the run state. The
    /// main window is a view of this.
    /// </summary>
    public OcrHistory History => _history;

    /// <summary>
    /// Raised on the UI thread whenever <see cref="OcrState"/> changes, so
    /// views can refresh. Recognition completes on a thread-pool thread,
    /// so the publication is marshaled to the dispatcher.
    /// </summary>
    public event EventHandler? OcrStateChanged;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Diagnostics (opt-in CAPPARSE_TRACE): record the channel's state
        // at the earliest point. The log file's very existence at startup
        // confirms the process inherited the variable (a missing file after
        // launch means it did not reach the process — variable set in
        // another shell, GUI launch, user/machine scope), and the echoed
        // path exposes typos such as a literal %TEMP%.
        var tracePath = Environment.GetEnvironmentVariable("CAPPARSE_TRACE");
        if (tracePath is not null)
        {
            FrozenOverlaySession.Trace($"App: CAPPARSE_TRACE active, path '{tracePath}'");
        }

        FrozenOverlaySession.Trace($"Settings: load status {_session.FileStatus}");

        _launch = LaunchPlan.From(e.Args);
        FrozenOverlaySession.Trace($"App: launch {(_launch.Automatic ? "automatic (Windows sign-in)" : "manual")}");

        // Single instance per user/session: acquire the guard on this (UI)
        // thread before any exclusive resource (window, tray, hotkey) is
        // created. A second launch never starts a functional instance: a
        // manual one asks the running instance to present its main window
        // and leaves; one started by Windows leaves silently (nothing to
        // tell, nothing to show at sign-in).
        _singleInstance = new SingleInstanceGuard(InstanceName);
        if (!_singleInstance.TryAcquire() && !ResolveSecondLaunch())
        {
            _lifecycle.BeginShutdown();
            Shutdown();
            return;
        }

        // From here this process is the instance: it listens for later
        // launches. Created right after the mutex, so a second launch finds
        // it almost at once (and retries for a bounded time otherwise).
        StartRestoreListener();

        // The Windows entry follows the preference read from the file: a
        // moved or replaced executable is registered again, an entry the
        // preference does not want is removed. Only a file that was read
        // completely can say what the user wants; with defaults (missing,
        // damaged or partly understood file) the entry is left alone.
        if (_session.FileStatus == SettingsLoadStatus.Loaded)
        {
            var startupState = StartWithWindows.Reconcile(CurrentSettings, _startup);
            FrozenOverlaySession.Trace($"Startup: Windows entry {startupState}");
        }

        // Tray utility: the app keeps running while the main window is closed.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // The theme is resolved and applied before any window is created,
        // so no window is ever shown with the default (unresolved) colors.
        _themeService.Apply(CurrentSettings.ThemePreference);

        var imageSaver = new CropImageSaver(new WpfCropImageSaveDialog());

        _directRunner = new DirectActionRunner(
            new CropImageCopier(new WpfImageClipboard()),
            // The raw Win32 writer is the application's single
            // text-clipboard channel (shared with the traditional mode,
            // through MainWindow's own OcrTextCopier): it puts the same
            // CF_UNICODETEXT data the WPF (OLE) path would, without that
            // path's internal 10 × 100 ms retry loop on the UI thread —
            // the loop that, stacked with the outer policy, turned an
            // unopenable clipboard into the multi-second stall of the
            // direct-mode "copy text" defect (see docs/development.md
            // §76).
            new OcrTextCopier(new Win32TextClipboard()),
            // The save policy is consulted when the action runs, not when
            // the runner is created: a settings change (manual/automatic,
            // the folder) applies to the next action without a restart.
            (crop, dpi) => CurrentSettings.DirectSavePolicy == ImageSavePolicy.Automatic
                ? imageSaver.TrySaveToFolder(crop, dpi, CurrentSettings.DirectSaveFolder)
                : imageSaver.TrySave(crop, dpi),
            crop => RunRecognitionAsync(crop),
            OnDirectFeedback);

        _mainWindow = new MainWindow();
        _mainWindow.Closing += OnMainWindowClosing;
#if DEBUG
        if (SettingsLocation.IsolatedDirectory is not null)
        {
            _mainWindow.Title += " — PERFIL ISOLADO";
        }
#endif
        // A launch by Windows stays in the tray: the window exists (the tray
        // opens it) but is never shown — not shown minimized either, which
        // would leave it on the taskbar.
        if (_launch.ShowMainWindow)
        {
            _mainWindow.Show();
        }

        CreateTrayIcon();

        // TEMPORARY diagnostics (opt-in CAPPARSE_TRACE): watch the shell
        // broadcasts that make WinForms re-add the tray icon (a re-add
        // closes a displayed balloon), so a trace can attribute an early
        // close to that path instead of to the shell closing the balloon
        // on its own. Created only when the trace channel is active.
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CAPPARSE_TRACE")))
        {
            _traceBroadcastWindow = new TrayBroadcastTraceWindow();
            // No parent, no WS_VISIBLE: a hidden top-level window, enough
            // to receive the shell's session-wide broadcasts.
            _traceBroadcastWindow.CreateHandle(new WinForms.CreateParams());
        }

        // One hidden window serves every hotkey slot in both modes.
        _hotkey = new GlobalHotkey();
        _captureHotkey = new CaptureHotkeyCoordinator(
            TryRegisterHotkey,
            () => _hotkey?.Unregister(HotkeySlots.Capture));
        _hotkeyRecording = new HotkeyRecording(
            _hotkey.Suspend,
            ResumeHotkeys,
            _hotkey.AnyKeyHeld,
            RunLater);

        // The mode decides which hotkey family is registered (in direct
        // mode the traditional capture hotkey stays unregistered and its
        // saved combination is kept). Registering shows nothing: the single
        // warning is shown afterwards, and the startup stops there if the
        // shutdown was requested while it was open (see StartupSequence).
        StartupSequence.Run(_lifecycle, new StartupSteps(
            RegisterHotkeys: () => StartupHotkeys.Register(
                CurrentSettings, _captureHotkey, TryRegisterDirectHotkey),
            PublishShortcuts: PublishShortcuts,
            ShowHotkeyWarning: ShowStartupWarning,
            ShowFirstRun: ShowFirstRunPresentationIfDue));
        FrozenOverlaySession.Trace($"App: startup ended in phase {_lifecycle.Phase}");
    }

    /// <summary>
    /// A launch that did not get the mutex at once. Returns true only when
    /// the mutex became free in the meantime (the running instance had just
    /// left) and this launch is the instance now. Otherwise this launch
    /// leaves: a manual one has asked the running instance to present its
    /// window — or, when it never answered within the bound, says that it
    /// is already running; one started by Windows leaves silently, without
    /// waiting and without presenting anything. Runs before any window,
    /// tray or hotkey exists, so a launch that leaves created none of them.
    /// </summary>
    private bool ResolveSecondLaunch()
    {
        if (_launch.Automatic)
        {
            FrozenOverlaySession.Trace("App: second launch by Windows, leaving silently");
            return false;
        }

        var channel = InstanceRestoreChannel.NameFor(InstanceName);
        var outcome = InstanceHandoff.Resolve(
            _singleInstance!.TryAcquire,
            () => InstanceRestoreChannel.TrySignal(channel),
            Thread.Sleep,
            InstanceHandoff.Attempts,
            InstanceHandoff.Delay,
            // This launch, started by the user, can usually set the
            // foreground; the running instance cannot. Passing the right on
            // lets its Activate() bring an already visible window to the
            // front (see ForegroundHandoff). A refused grant changes nothing.
            GrantForegroundToRunningInstance);
        FrozenOverlaySession.Trace($"App: second launch → {outcome}");

        switch (outcome)
        {
            case SecondLaunchOutcome.BecamePrimary:
                return true;

            case SecondLaunchOutcome.NoAnswer:
                MessageBox.Show(
                    "Já existe uma instância do CapParse em execução.",
                    "CapParse",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return false;

            default:
                return false;
        }
    }

    private static void GrantForegroundToRunningInstance()
    {
        // Only the exception's type is recorded: its message could carry
        // process names or paths.
        var outcome = ForegroundHandoff.GrantToRunningInstance(exception =>
            FrozenOverlaySession.Trace($"App: foreground grant failed unexpectedly ({exception.GetType().FullName})"));

        var label = outcome switch
        {
            ForegroundGrantOutcome.Granted => "granted",
            ForegroundGrantOutcome.Denied => "denied",
            ForegroundGrantOutcome.NoUniqueInstance => "no unique instance",
            _ => null
        };

        if (label is not null)
        {
            FrozenOverlaySession.Trace($"App: foreground grant {label}");
        }
    }

    /// <summary>
    /// Starts listening for later launches. A listener that cannot be
    /// created costs only the restore: the instance works normally, and a
    /// later launch falls back to the "already running" message.
    /// </summary>
    private void StartRestoreListener()
    {
        try
        {
            _restoreListener = InstanceRestoreChannel.Listen(
                InstanceRestoreChannel.NameFor(InstanceName), OnRestoreRequested);
        }
        catch (Exception exception) when (exception is IOException
                                              or UnauthorizedAccessException
                                              or WaitHandleCannotBeOpenedException)
        {
            FrozenOverlaySession.Trace($"App: restore listener unavailable: {exception.Message}");
        }
    }

    /// <summary>
    /// A later launch asked to present the main window. Called on a
    /// thread-pool thread: the request is handed to the UI thread, where it
    /// goes through the same <see cref="RestoreMainWindow"/> as the tray —
    /// and is dropped once the shutdown was requested, so a request that
    /// raced "Sair" never shows a window of an application in teardown.
    /// </summary>
    private void OnRestoreRequested()
    {
        if (Dispatcher.HasShutdownStarted)
        {
            return;
        }

        Dispatcher.BeginInvoke(() =>
        {
            if (IsShuttingDown)
            {
                return;
            }

            FrozenOverlaySession.Trace("App: restore requested by another launch");
            RestoreMainWindow();
        });
    }

    /// <summary>Stops listening for later launches (first step of every shutdown path).</summary>
    private void StopRestoreListener()
    {
        _restoreListener?.Dispose();
        _restoreListener = null;
    }

    /// <summary>
    /// The startup's hotkey warning. Owned by the main window, so the
    /// shutdown — which closes the main window — also ends the message
    /// instead of leaving the process waiting for it to be dismissed.
    /// </summary>
    private void ShowStartupWarning(string warning)
    {
        if (IsShuttingDown)
        {
            return;
        }

        if (!_launch.ShowWarningsNow)
        {
            // No modal message over the sign-in: the warning waits for the
            // main window (RestoreMainWindow), whose hint already shows how
            // to capture with what was registered.
            _deferredStartupWarning = warning;
            return;
        }

        if (_mainWindow is { IsVisible: true } owner)
        {
            MessageBox.Show(owner, warning, "CapParse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        else
        {
            MessageBox.Show(warning, "CapParse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>
    /// Shows the short, non-mandatory first-run presentation (ui.md §23)
    /// exactly once: the flag is marked as soon as the presentation is
    /// shown, so a later launch - even if the window was never dismissed -
    /// never shows it again. A settings write failure is only reported: the
    /// presentation simply appears one more time on the next launch, which
    /// is a harmless degradation, never a startup failure. An existing file
    /// that could not be used suppresses the presentation and is never
    /// written from here (see <see cref="SettingsSession.BeginFirstRun"/>). The mode the
    /// user chooses in the presentation is applied when it is chosen (see
    /// <see cref="ApplyFirstRunMode"/>); closing it without choosing
    /// changes nothing.
    /// </summary>
    private void ShowFirstRunPresentationIfDue()
    {
        // A launch by Windows does not even mark the presentation as shown:
        // it appears on the next manual launch.
        if (IsShuttingDown || !_launch.ShowFirstRun || !_session.BeginFirstRun())
        {
            return;
        }

        // The file may already have the direct mode enabled: the texts
        // describe the mode in force, not the one of a new installation.
        new FirstRunWindow(
            Shortcuts.FirstRunHowTo,
            CurrentSettings.DirectModeEnabled,
            ApplyFirstRunMode,
            StartWithWindows.IsEnabled(_startup.GetState()),
            _startup.IsAvailable ? SetStartWithWindows : null,
            () => Shortcuts.DirectModeNeedsShortcuts,
            ShowDirectShortcutSettings).Show();
    }

    /// <summary>
    /// The "start with Windows" choice of the tray item and the first-run
    /// option: the same transaction as the settings window (automatic save:
    /// never replaces content that was not understood), and the result says
    /// what Windows has afterwards.
    /// </summary>
    private StartWithWindowsResult SetStartWithWindows(bool enabled)
    {
        if (IsShuttingDown)
        {
            return new StartWithWindowsResult(StartWithWindows.IsEnabled(_startup.GetState()), null, null);
        }

        var result = StartWithWindows.Choose(
            _session, _startup, enabled, edit => ApplySettings(edit, SettingsSaveKind.Automatic));
        FrozenOverlaySession.Trace(
            $"Startup: choice {enabled} → outcome {result.Applied?.Outcome.ToString() ?? "entry only"}, in force {result.Enabled}");

        // A choice that only repaired the entry raises no settings change.
        UpdateTrayStartWithWindows();
        _settingsWindow?.RefreshState();
        return result;
    }

    /// <summary>The tray item: asks for the opposite of what Windows has now.</summary>
    private void ToggleStartWithWindows()
    {
        if (IsShuttingDown)
        {
            return;
        }

        var result = SetStartWithWindows(!StartWithWindows.IsEnabled(_startup.GetState()));
        if (result.Message is { } message && !IsShuttingDown)
        {
            MessageBox.Show(message, "CapParse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UpdateTrayStartWithWindows()
        => _trayMenu?.SetStartWithWindows(StartWithWindows.IsEnabled(_startup.GetState()), _startup.IsAvailable);

    /// <summary>
    /// Applies the mode chosen in the first-run presentation through the
    /// existing settings transaction (see <see cref="FirstRunMode"/>): the
    /// direct choice turns the mode on, the traditional choice turns it off
    /// — a file can have it on before the presentation — and a mode already
    /// in force writes nothing. The presentation never creates a hotkey on
    /// its own. Returns what really happened, for the presentation to show,
    /// or null when nothing changed.
    /// </summary>
    private string? ApplyFirstRunMode(bool direct)
    {
        if (IsShuttingDown)
        {
            return null;
        }

        // Automatic: the presentation may never replace content that was
        // not understood, not even after a backup.
        var choice = FirstRunMode.Choose(
            _session, direct, edit => ApplySettings(edit, SettingsSaveKind.Automatic));

        // A direct choice also says how to capture now, from the shortcuts
        // in force after it was applied — or what is still missing.
        var outcome = direct && choice.Message is { } directMessage
            ? FirstRunMode.WithDirectGuidance(directMessage, Shortcuts)
            : choice.Message;

        if (choice is { Applied: { } result } && outcome is { } message)
        {
            switch (result.Outcome)
            {
                case SettingsApplyOutcome.Applied:
                    ShowTrayNotification("CapParse", message, WinForms.ToolTipIcon.Info);
                    break;

                case SettingsApplyOutcome.SaveFailed:
                    // The main window also shows why it was not saved.
                    ShowTrayNotification("CapParse", message, WinForms.ToolTipIcon.Warning);
                    break;

                default:
                    // Nothing was applied: the main window keeps saying so
                    // after the presentation is closed.
                    _session.Report(message);
                    break;
            }
        }

        return outcome;
    }

    private async void StartCapture(DirectAction action = DirectAction.None)
    {
        // While a capture attempt is in flight (GDI capture, session
        // construction, active overlays) further triggers are ignored
        // until it ends (Idle -> Capturing). The async session construction
        // yields the UI thread between its steps, so a second trigger can
        // arrive in the middle of it: this guard, set before the attempt
        // starts, is what keeps it from reentering. The guard is shared by
        // the traditional flow and the direct actions: no second capture
        // of any kind can start while one is in flight. Nor while quitting:
        // a WM_HOTKEY queued before "Sair" is processed after it, while
        // the hotkeys are still registered until OnExit.
        if (_captureInFlight || IsShuttingDown)
        {
            return;
        }

        _captureInFlight = true;

        try
        {
            FrozenOverlaySession.Trace("StartCapture: capturing desktop");
            var result = _captureCoordinator.StartCapture();
            FrozenOverlaySession.Trace("StartCapture: desktop captured");

            // TEMPORARY diagnostic (black-flash investigation): with
            // CAPPARSE_NO_OVERLAY=1 the desktop is captured and logged but
            // no overlay window is created at all. If the black frame still
            // appears in this mode it cannot come from the overlay windows.
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CAPPARSE_NO_OVERLAY")))
            {
                FrozenOverlaySession.Trace("StartCapture: NO_OVERLAY diagnostic mode, no session created");
                result.Dispose();
                _captureInFlight = false;
                return;
            }

            var session = await FrozenOverlaySession.CreateAsync(result, (selection, crop) =>
            {
                _overlaySession = null;
                _captureInFlight = false;

                // Only a crop replaces the previous capture (disposing its
                // image). A cancelled, empty or failed selection means
                // nothing happened (decision D3): the previous image, its
                // selection and its text all stay available.
                if (_lastCapture.Complete(selection, crop))
                {
                    _lastOcrResult = null;

                    // The text described the image just replaced. A crop
                    // that is recognized starts a run right below (which
                    // publishes again); one that is not (a direct image
                    // action) must not leave the previous text shown and
                    // copiable next to the new image.
                    _ocrState.Reset();
                    if (!IsShuttingDown)
                    {
                        PublishOcrState();
                    }
                }

                // The action this capture was started with rides in this
                // closure — explicitly, so the capture can never execute
                // the action of another trigger.
                switch (CaptureCompletionPolicy.Decide(action, crop is not null))
                {
                    case CaptureCompletion.ShowTraditionalResult:
                        // Starting the recognition moves the run state to
                        // Processing synchronously, so the window presented
                        // below already shows "Reconhecendo…".
                        RecognizeCropAsync(crop!);

                        // The traditional flow confirms the capture itself
                        // (see CaptureConfirmationPolicy): the crop exists
                        // and the result window owns the image from this
                        // moment. The message claims exactly that — not
                        // the OCR, which is still running, and not a
                        // file, which this mode never writes.
                        ShowConfirmation(CaptureConfirmationPolicy.ForTraditionalCapture(true));

                        // The result lives in the main window: present it
                        // even when the app sits hidden in the tray, so the
                        // user never has to go looking for it. The overlays
                        // are already closed and this process still owns
                        // the foreground, so the activation is honored.
                        RestoreMainWindow();
                        break;

                    case CaptureCompletion.RunDirectAction:
                        // The direct flow confirms through its own
                        // feedback (OnDirectFeedback), which reports only
                        // what the action really produced; it never
                        // presents the main window.
                        HandleDirectActionAsync(action, selection, crop!);
                        break;

                    default:
                        // No crop (cancelled or empty selection): nothing
                        // was produced, so nothing is confirmed or shown —
                        // a cancelled operation never shows a success
                        // message. Nothing changed either (the previous
                        // capture was kept above), so there is no state to
                        // publish: the views keep the image, the text and
                        // the copy feedback they show.
                        break;
                }
            });

            // A deferred close (Esc during the async construction) may have
            // already run the callback above: in that case no live session
            // remains, so do not keep a stale reference.
            _overlaySession = session.Closed ? null : session;
            FrozenOverlaySession.Trace("StartCapture: session constructed");
        }
        catch
        {
            // The session cleaned up after itself (overlays closed, captured
            // bitmap disposed, closed callback run). Reset the guard here
            // too, so a failed attempt can never leave the app permanently
            // blocked. Show a user-friendly message with a retry; technical
            // details are intentionally not shown.
            _overlaySession = null;
            _captureInFlight = false;

            // The attempt failed: record it as the last result (the tray
            // tooltip is the later query) without a second visual — the
            // dialog below is the user-facing feedback for this failure,
            // and a toast under a modal dialog would only be noise.
            NoteConfirmation(CaptureConfirmationPolicy.ForFailedCapture());

            // A failure that raced the app's own shutdown (the tray "Sair"
            // can be processed while a session step is in flight) must not
            // pop an error dialog over an app that is quitting: the user
            // asked to exit, not to capture.
            if (!IsShuttingDown)
            {
                // WPF's MessageBox has no Retry button; OK is the retry
                // (Cancel dismisses the message and keeps the app idle).
                var response = MessageBox.Show(
                    "Não foi possível capturar a tela.\n\nPressione OK para tentar novamente.",
                    "CapParse",
                    MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning);

                // The retry keeps this attempt's action, so a direct
                // capture never comes back as a traditional one (which
                // would present the main window), and the mode is checked
                // again: the dialog pumps messages, so the settings or
                // "Sair" may have changed things while it was open.
                if (CaptureRetryPolicy.Decide(
                        action,
                        response == MessageBoxResult.OK,
                        IsShuttingDown,
                        CurrentSettings.DirectModeEnabled,
                        _settingsPendingDirectMode) is { } retryAction)
                {
                    StartCapture(retryAction);
                }
            }
        }
    }

    /// <summary>
    /// Runs the OCR engine over the crop of a finished capture without
    /// blocking the UI thread: the engine is created lazily (first use
    /// only) and the recognition itself is asynchronous.
    ///
    /// The run goes through the shared core <see cref="RunRecognitionAsync"/>,
    /// which tracks it in <see cref="OcrState"/> by the id
    /// <see cref="OcrRunState.BeginRun"/> returns: a recognition already in
    /// flight is cancelled first, and only the most recent run may complete
    /// or fail the state, so a stale (superseded or cancelled) recognition
    /// can never overwrite a newer one, and a cancellation never leaves the
    /// interface stuck in the processing state.
    ///
    /// Cancellation (a new capture superseded this one) is not an error and
    /// is reported silently. A real failure is shown in the window's state
    /// and as a failure toast — never a modal dialog, which stays reserved
    /// for the capture itself failing; the captured text and image are
    /// never logged.
    /// </summary>
    private async void RecognizeCropAsync(System.Drawing.Bitmap crop)
    {
        // The final session cleanup of an exiting application can run the
        // closed callback on the UI thread during shutdown: do not start a
        // new recognition (and a possible error dialog) in an app that is
        // quitting.
        if (IsShuttingDown)
        {
            return;
        }

        var outcome = await RunRecognitionAsync(crop);

        // A failed recognition is an ordinary outcome, not an interruption:
        // the main window already shows the failure state (and keeps the
        // image to copy or save), and the toast replaces "Captura pronta"
        // with the failure, so no success is left standing. No modal
        // dialog. ShowConfirmation drops it during shutdown.
        ShowConfirmation(CaptureConfirmationPolicy.ForTraditionalRecognition(outcome));
    }

    /// <summary>
    /// The recognition core shared by the traditional flow and the direct
    /// actions: it starts the run in <see cref="OcrState"/>, cancels any
    /// recognition already in flight, recognizes the crop and records the
    /// result in <see cref="LastOcrResult"/> and <see cref="History"/> when
    /// the run validly completes. Returns what happened to this run
    /// specifically: its result, a failure (only when this run is the one
    /// that recorded it), or neither when it was superseded or cancelled.
    /// The direct actions consume this outcome to decide their feedback; a
    /// superseded run must stay silent.
    /// </summary>
    private async Task<OcrRunOutcome> RunRecognitionAsync(System.Drawing.Bitmap crop)
    {
        // Called on the UI thread (the session's closed callback), so the
        // state move to Processing is observed by the window immediately.
        var runId = _ocrState.BeginRun();
        PublishOcrState();

        _ocrCancellation?.Cancel();
        _ocrCancellation?.Dispose();
        var cancellation = new CancellationTokenSource();
        _ocrCancellation = cancellation;

        try
        {
            // Diagnostics (opt-in CAPPARSE_TRACE): the recognition duration
            // of the shared core, so a trace can compare the OCR stage of
            // the direct and the traditional flows. No image data is
            // recorded, only the size of the crop.
            var ocrStartedAt = Environment.TickCount64;
            FrozenOverlaySession.Trace(
                $"RunRecognitionAsync: started (crop {crop.Width}x{crop.Height}, run {runId})");

            var result = await _ocrCoordinator.RecognizeAsync(
                new ImageData(crop), cancellation.Token);
            FrozenOverlaySession.Trace(
                $"RunRecognitionAsync: engine finished after " +
                $"{Environment.TickCount64 - ocrStartedAt} ms " +
                $"(text chars: {result.Text.Length}, cancelled: {cancellation.IsCancellationRequested})");

            if (cancellation.IsCancellationRequested)
            {
                return new OcrRunOutcome(null, false);
            }

            if (_ocrState.CompleteRun(runId, result))
            {
                _lastOcrResult = result;

                // Only a run that validly completes the state records an
                // entry: a superseded or cancelled run returns false above
                // and is never added, and a run adds at most one entry, so
                // the history can never grow from stale or repeated results.
                _history.Add(runId, result.Text, DateTime.Now);

                PublishOcrState();
                return new OcrRunOutcome(result, false);
            }

            // Superseded by a newer run: it owns the state now.
            return new OcrRunOutcome(null, false);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer capture: nothing to report.
            return new OcrRunOutcome(null, false);
        }
        catch (Exception) when (!cancellation.IsCancellationRequested)
        {
            // The token check keeps a failure that raced the cancellation
            // (for example the previous crop being disposed while the
            // engine was still reading it) from surfacing as an error.
            // Only this run failing it — being the most recent — makes the
            // outcome a failure; a run that was superseded in the meantime
            // must not be reported as one.
            if (_ocrState.FailRun(runId))
            {
                if (!IsShuttingDown)
                {
                    PublishOcrState();
                }

                return new OcrRunOutcome(null, true);
            }

            return new OcrRunOutcome(null, false);
        }
        finally
        {
            if (ReferenceEquals(_ocrCancellation, cancellation))
            {
                _ocrCancellation = null;
            }

            cancellation.Dispose();
        }
    }

    /// <summary>
    /// Runs a direct capture action (direct mode) on the finished
    /// selection: the action happens right away, with tray feedback
    /// instead of the result window. The CopyText action goes through the
    /// same recognition core as the traditional flow, so the shared run
    /// state and history update exactly as they do for any capture. A
    /// cancelled selection (no crop) never reaches here: the session
    /// callback starts the action only when a crop exists.
    /// </summary>
    private async void HandleDirectActionAsync(
        DirectAction action,
        System.Drawing.Rectangle? selection,
        System.Drawing.Bitmap crop)
    {
        // The runner is created in OnStartup; the direct actions can only
        // be triggered through the hotkeys and tray created there, so this
        // is a defensive check, not an expected path.
        var runner = _directRunner;
        if (runner is null || IsShuttingDown)
        {
            return;
        }

        // The same DPI convention the result window's buttons use: the
        // effective DPI of the monitor the selection came from, 96 when the
        // selection is unknown.
        var dpi = selection is { } s
            ? MonitorDiscovery.GetEffectiveDpiForSelection(s)
            : 96;

        // Diagnostics (opt-in CAPPARSE_TRACE): the whole direct-action
        // span (action start to the last stage) — the clipboard stages
        // inside it are timed by the copier and the runner themselves.
        var startedAt = Environment.TickCount64;
        FrozenOverlaySession.Trace(
            $"HandleDirectActionAsync: action {action} started " +
            $"(selection {selection?.ToString() ?? "none"}, dpi {dpi})");

        try
        {
            await runner.RunAsync(action, crop, dpi);
            FrozenOverlaySession.Trace(
                $"HandleDirectActionAsync: action {action} finished after " +
                $"{Environment.TickCount64 - startedAt} ms");
        }
        catch
        {
            // The runner reports the failures of the services it wraps as
            // feedback; anything escaping it is unexpected (for example a
            // crop disposed by a newer capture mid-action) and must not
            // take the application down.
            OnDirectFeedback(new DirectFeedback(
                DirectFeedbackKind.Error,
                "Não foi possível concluir a ação."));
        }
    }

    /// <summary>
    /// Presents a direct action's feedback through the application's own
    /// transient confirmation (the toast) — the single presentation of
    /// the action's result: the legacy tray balloon is fire-and-forget
    /// (observed to be missed and to close early, see
    /// docs/development.md §71.3), and presenting the same operation
    /// through a second channel shows it twice on screen (the duplication
    /// fixed in §73). The balloon is kept for the first-run mode notice,
    /// which is an independent event, not a capture result. A notice that
    /// cannot be shown (for example during shutdown) is dropped silently:
    /// the action itself already happened, and the application must never
    /// fail because of its own feedback.
    /// </summary>
    private void OnDirectFeedback(DirectFeedback feedback)
    {
        if (IsShuttingDown)
        {
            return;
        }

        ShowConfirmation(CaptureConfirmation.FromDirectFeedback(feedback));
    }

    /// <summary>
    /// Confirms a real result of a capture operation: it is recorded as
    /// the last result (the tray tooltip is the later query — the toast
    /// disappears, the tooltip stays) and shown as the application's own
    /// transient confirmation. A new confirmation replaces any previous
    /// one in the same window, so an older message can never survive a
    /// newer operation's result. A null confirmation (nothing to
    /// communicate) is dropped, as is a result that cannot be shown (for
    /// example during shutdown): the operation itself already happened,
    /// and the application must never fail because of its own feedback.
    /// Call on the UI thread.
    /// </summary>
    private void ShowConfirmation(CaptureConfirmation? confirmation)
    {
        if (confirmation is null || IsShuttingDown)
        {
            return;
        }

        _lastConfirmation = confirmation;
        UpdateTrayTooltip();

        try
        {
            _toastWindow ??= new CaptureToastWindow();
            _toastWindow.Present(confirmation);
            FrozenOverlaySession.Trace(
                $"Confirmation: toast shown (kind {confirmation.Kind}, message '{confirmation.Message}')");
        }
        catch (Exception exception)
        {
            // The confirmation is best-effort feedback: the result is
            // already recorded in the tray tooltip, and the application
            // must not crash because of its own feedback (the same
            // degradation the tray balloon applies). The original
            // exception goes to the opt-in CAPPARSE_TRACE log.
            FrozenOverlaySession.Trace(
                $"Confirmation: toast failed to show (kind {confirmation.Kind}): {exception}");
        }
    }

    /// <summary>
    /// Records a result for the tray tooltip without the transient toast:
    /// for results that are already communicated by a modal message (the
    /// capture failure's dialog), so the later query is truthful without
    /// piling a second, redundant visual on top of it. A null
    /// confirmation records nothing. Call on the UI thread.
    /// </summary>
    private void NoteConfirmation(CaptureConfirmation? confirmation)
    {
        if (confirmation is null || IsShuttingDown)
        {
            return;
        }

        _lastConfirmation = confirmation;
        UpdateTrayTooltip();
        FrozenOverlaySession.Trace(
            $"Confirmation: recorded for the tray tooltip (kind {confirmation.Kind}, message '{confirmation.Message}')");
    }

    private void ShowTrayNotification(
        string title,
        string message,
        WinForms.ToolTipIcon icon)
    {
        // Diagnostic guards (opt-in CAPPARSE_TRACE): without these lines a
        // dropped notice leaves no trace, and the failure shapes (absent
        // icon, hidden icon, swallowed exception) are indistinguishable in
        // the log from a balloon the shell suppressed on its own.
        if (_trayIcon is null)
        {
            FrozenOverlaySession.Trace(
                $"ShowTrayNotification: tray icon absent, notice '{title}' dropped");
            return;
        }

        if (!_trayIcon.Visible)
        {
            FrozenOverlaySession.Trace(
                $"ShowTrayNotification: tray icon not visible, notice '{title}' dropped");
            return;
        }

        try
        {
            FrozenOverlaySession.Trace(
                $"ShowTrayNotification: calling ShowBalloonTip (title '{title}', icon {icon}, duration 3000 ms)");
            _trayIcon.ShowBalloonTip(3000, title, message, icon);
            // The call returning is NOT proof the user saw the balloon:
            // ShowBalloonTip is fire-and-forget and the shell may still
            // suppress the display. The BalloonTipShown event (subscribed
            // in CreateTrayIcon) is the only display evidence.
            FrozenOverlaySession.Trace(
                $"ShowTrayNotification: ShowBalloonTip returned (title '{title}')");
        }
        catch (Exception exception)
        {
            // ShowBalloonTip can fail when the tray is unavailable (for
            // example while the application is shutting down): dropping the
            // notice is the right degradation, never a crash. The original
            // exception is recorded in the opt-in CAPPARSE_TRACE log so a
            // failed balloon can be diagnosed without exposing technical
            // details in the interface.
            FrozenOverlaySession.Trace(
                $"ShowTrayNotification: ShowBalloonTip threw (title '{title}'), " +
                $"HRESULT {exception.HResult:X8}: {exception}");
        }
    }

    /// <summary>
    /// Notifies the views that <see cref="OcrState"/> changed. Recognition
    /// completes on a thread-pool thread, so the notification is marshaled
    /// to the WPF dispatcher: subscribers always run on the UI thread.
    /// </summary>
    private void PublishOcrState()
    {
        void Raise() => OcrStateChanged?.Invoke(this, EventArgs.Empty);

        if (Dispatcher.CheckAccess())
        {
            Raise();
        }
        else
        {
            Dispatcher.BeginInvoke(Raise);
        }
    }

    /// <summary>
    /// Tells the tray and the views that <see cref="Shortcuts"/> may have
    /// changed. The tray menu and tooltip follow first, so every consumer
    /// of the event sees a tray that already agrees with it.
    /// </summary>
    private void PublishShortcuts()
    {
        UpdateTrayCaptureItem();
        UpdateTrayTooltip();
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool TryRegisterHotkey(HotkeySetting setting)
        => _hotkey is not null
            && _hotkey.Register(
                HotkeySlots.Capture,
                (GlobalHotkey.Modifier)setting.Modifiers,
                setting.Key,
                TryStartTraditionalCapture);

    /// <summary>
    /// The single entry point of a traditional capture: the traditional
    /// mode must be effectively in force — the committed mode is
    /// traditional and the open settings window is not holding a pending
    /// direct mode (which suspends the hotkey registration for the
    /// duration of the shortcut mapping) — or the trigger is dropped. This
    /// is the second line of the isolation: a stale WM_HOTKEY queued
    /// before the suspension, a registration that should not exist, or a
    /// click on the tray menu's "Capturar" item (whose callback is this
    /// method, mirroring the tray item's disabled state) can never start
    /// a traditional capture while the direct mode is in effect. Both the
    /// traditional capture hotkey and the tray menu call it.
    /// </summary>
    private void TryStartTraditionalCapture()
    {
        if (!HotkeyTransaction.TraditionalCaptureAllowed(
            CurrentSettings.DirectModeEnabled, _settingsPendingDirectMode))
        {
            return;
        }

        StartCapture();
    }

    /// <summary>
    /// Registers a direct-mode slot with the given combination. The slot's
    /// action (copy image, OCR + copy text, save image) is bound at
    /// registration time, so the hotkey can never run the action of
    /// another slot.
    /// </summary>
    private bool TryRegisterDirectHotkey(int slot, HotkeySetting setting)
        => _hotkey is not null
            && _hotkey.Register(
                slot,
                (GlobalHotkey.Modifier)setting.Modifiers,
                setting.Key,
                () => StartCapture(ActionForSlot(slot)));

    /// <summary>The direct action a hotkey slot triggers.</summary>
    private static DirectAction ActionForSlot(int slot) => slot switch
    {
        HotkeySlots.DirectCopyImage => DirectAction.CopyImage,
        HotkeySlots.DirectCopyText => DirectAction.CopyText,
        HotkeySlots.DirectSaveImage => DirectAction.SaveImage,
        _ => DirectAction.None
    };

    /// <summary>
    /// The operational state of the direct-mode slots right now (what is
    /// registered with the OS): the snapshot a settings transaction takes
    /// before it changes anything, so a failed change can be rolled back
    /// to exactly this state.
    /// </summary>
    private DirectHotkeyState CurrentDirectState()
    {
        var state = new DirectHotkeyState();
        foreach (var slot in HotkeySlots.Direct)
        {
            state[slot] = DirectSlotOperationalState(slot);
        }

        return state;
    }

    /// <summary>
    /// Transactionally applies the settings the user chose in the settings
    /// window: the change is validated first (hotkey conflicts between the
    /// capture and the direct slots, the automatic save policy's folder),
    /// then applied (the capture hotkey through the recovery chain, the
    /// direct-mode registrations, the theme), and only then persisted.
    /// Any failure restores the operational state the application had
    /// before the attempt and persists nothing, so a failed change can
    /// never leave a partial configuration or an orphan registration
    /// behind. A settings file that cannot be replaced safely refuses the
    /// change before anything is touched. Call on the UI thread.
    /// </summary>
    public SettingsApplyResult ApplySettings(
        SettingsEdit edit,
        SettingsSaveKind kind = SettingsSaveKind.Explicit)
    {
        ArgumentNullException.ThrowIfNull(edit);

        // Validate before touching anything.
        if (SettingsValidation.FindProblem(edit.Pending, Directory.Exists) is { } problem)
        {
            return new SettingsApplyResult(SettingsApplyOutcome.Rejected, problem);
        }

        var result = _session.Apply(edit, kind, ActivateSettings);
        FrozenOverlaySession.Trace($"Settings: apply outcome {result.Outcome}");
        return result;
    }

    /// <summary>
    /// Registers the hotkeys of the new settings. Returns null, or — having
    /// restored the registrations that were active before — the
    /// explanation of the failure.
    /// </summary>
    private string? ActivateSettings(AppSettings pending)
    {
        // The registrations below work on the live ones.
        _hotkeyRecording?.EndNow();

        // 1) Snapshot of the operational state, for the rollback.
        var beforeDirect = CurrentDirectState();
        var beforeCapture = _captureHotkey?.Active;

        // 2) Release the direct-mode registrations the destination state
        // does not want, before the capture side runs: RegisterHotKey
        // refuses a combination that any live registration of the
        // process already holds, so a direct slot that is about to go
        // off must give up its combination before the traditional capture
        // hotkey — which may carry the very same combination, the modes
        // being mutually exclusive — is registered. Without this release
        // first, the direct-to-traditional switch with a shared
        // combination would fail against the process's own registration
        // and roll back for no external reason. Unregistering cannot
        // fail; the rollback in step 5 restores the released slots.
        DirectHotkeyApplier.Release(
            pending,
            beforeDirect,
            slot => _hotkey?.Unregister(slot));

        // 3) The capture hotkey follows the mode (see
        // HotkeyTransaction.PlanCapture): direct mode unregisters it (the
        // saved combination stays in the settings and becomes free for a
        // direct slot); traditional mode registers the combination when it
        // changed, through the recovery chain. While the settings window
        // held a pending direct mode the registration is already
        // suspended, so the direct-mode plan is a no-op; unregistering
        // cannot fail, and a failed registration is rolled back with the
        // snapshot taken in step 1, and in direct mode that snapshot has
        // no capture registration, so the recovery chain can never bring
        // the traditional hotkey back while the mode is on.
        // The views are told after the commit (OnSettingsChanged) or after
        // the rollback below, never with the half-applied state.
        var captureOk = _captureHotkey is { } captureCoordinator
            ? captureCoordinator.ApplyPlan(CurrentSettings, pending)
            : true;

        // 4) The direct-mode registrations: disabled mode unregisters every
        // slot (the configured combinations are preserved in the settings);
        // enabled mode registers only the configured combinations. The slots
        // step 2 released are already off (re-releasing them is a no-op),
        // and in the other direction the capture hotkey is suspended by
        // step 3 before any direct slot is registered — so a registration
        // here can never collide with the process's own other family.
        var direct = DirectHotkeyApplier.Apply(
            pending,
            beforeDirect,
            (slot, combination) => TryRegisterDirectHotkey(slot, combination),
            slot => _hotkey?.Unregister(slot));

        // 5) The Windows startup entry, last: it is the only step outside
        // the process, and it runs only when every hotkey is in place. A
        // changed preference that Windows does not take rejects the whole
        // change (the manager has already put the entry back).
        string? failure = null;
        if (!captureOk || !direct.Succeeded)
        {
            failure = !direct.Succeeded && direct.FailureMessage is { } failed
                ? $"A combinação {failed} não pôde ser registrada. Outro aplicativo pode já estar usando essa combinação.\n" +
                  "As configurações anteriores continuam ativas."
                : "O novo atalho de captura não pôde ser registrado. Outro aplicativo pode já estar usando essa combinação.\n" +
                  "As configurações anteriores continuam ativas.";
        }
        else
        {
            failure = StartWithWindows.Activate(CurrentSettings, pending, _startup);
        }

        // 6) Done, or roll everything back.
        if (failure is null)
        {
            return null;
        }

        // A failure anywhere in the transaction: the direct slots and the
        // capture hotkey go back to the state they had before the attempt,
        // and the settings file is left untouched.
        DirectHotkeyApplier.Restore(
            beforeDirect,
            (slot, combination) => TryRegisterDirectHotkey(slot, combination),
            slot => _hotkey?.Unregister(slot));
        _captureHotkey?.Restore(beforeCapture);
        // The recovery chain may have restored a different combination.
        PublishShortcuts();
        UpdateTrayStartWithWindows();

        return failure;
    }

    private void ResumeHotkeys()
    {
        var lost = _hotkey?.Resume() ?? Array.Empty<int>();
        if (lost.Contains(HotkeySlots.Capture))
        {
            // Another application took it while it was suspended: the
            // usual recovery decides what becomes active.
            _captureHotkey?.Restore(null);
            _captureHotkey?.SyncWithCommittedMode(CurrentSettings);
        }

        if (lost.Count > 0)
        {
            PublishShortcuts();
            _settingsWindow?.RefreshState();
        }
    }

    private static void RunLater(Action action)
    {
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();
    }

    /// <summary>
    /// The settings window started or stopped recording a combination.
    /// </summary>
    private void HotkeyRecordingChanged(bool recording)
    {
        if (recording)
        {
            _hotkeyRecording?.Begin();
        }
        else
        {
            _hotkeyRecording?.End();
        }
    }

    /// <summary>
    /// New settings are in force: the views and the theme follow. Only
    /// raised when the whole transaction succeeded, so a rejected change
    /// never re-skins the application.
    /// </summary>
    private void OnSettingsChanged(AppSettings before, AppSettings after)
    {
        // The committed mode or shortcuts may just have changed: the tray
        // menu's "Capturar" item, the tooltip and the views follow right
        // away (no restart needed) — applying settings is the only way the
        // committed mode or the direct slots change at runtime.
        PublishShortcuts();
        UpdateTrayStartWithWindows();

        if (after.ThemePreference != before.ThemePreference)
        {
            // The single, centralized way to change the theme: the windows
            // that consume the shared tokens update without a restart.
            _themeService.Apply(after.ThemePreference);
        }

        _settingsWindow?.RefreshState();
    }

    /// <summary>
    /// The settings window's pending direct-mode change (its toggle): the
    /// traditional capture hotkey follows the pending mode immediately —
    /// a pending direct mode suspends it for the duration of the shortcut
    /// mapping (so its combination can be recorded into a direct slot
    /// without starting a capture), a pending traditional mode restores it
    /// only when the committed mode is traditional. The saved combination
    /// is never touched. Call on the UI thread.
    /// </summary>
    internal void SettingsWindowPendingDirectModeChanged(bool pendingDirectMode)
    {
        _hotkeyRecording?.EndNow();
        _settingsPendingDirectMode = pendingDirectMode;
        _captureHotkey?.ApplyPendingMode(CurrentSettings, pendingDirectMode);
        PublishShortcuts();
    }

    /// <summary>
    /// The settings window closed: the pending mode no longer exists, and
    /// the traditional capture hotkey goes back to the state the committed
    /// mode prescribes (registered in traditional mode, unregistered in
    /// direct mode). A canceled session thus never leaves a suspended
    /// registration behind, and a saved mode needs no re-application. Call
    /// on the UI thread.
    /// </summary>
    internal void SettingsWindowClosed()
    {
        _hotkeyRecording?.EndNow();
        _settingsPendingDirectMode = false;

        // The shutdown closes the window too: re-registering a hotkey
        // that OnExit is about to release would be work for nothing.
        if (IsShuttingDown)
        {
            return;
        }

        _captureHotkey?.SyncWithCommittedMode(CurrentSettings);
        PublishShortcuts();
    }

    private void CreateTrayIcon()
    {
        // The "Capturar" item calls the same guarded entry point the
        // traditional capture hotkey uses: while the direct mode is in
        // force the guard refuses the capture, whatever the item's visual
        // state a stale trigger may see.
        _trayMenu = new TrayMenu(
            RestoreMainWindow,
            TryStartTraditionalCapture,
            ToggleStartWithWindows,
            ShowSettings,
            ExitApplication,
            ShowDirectShortcutSettings);

        _trayIcon = new WinForms.NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = "CapParse",
            ContextMenuStrip = _trayMenu.Menu,
            Visible = true
        };

        // Left double-click on the tray icon restores the main window
        // (the capture workflow stays on the global hotkey and the menu).
        _trayIcon.DoubleClick += (_, _) => RestoreMainWindow();

        FrozenOverlaySession.Trace("TrayIcon: created (visible)");

        // Diagnostics (opt-in CAPPARSE_TRACE): ShowBalloonTip is
        // fire-and-forget, so these events are the only evidence of
        // whether the shell actually displayed a balloon (or suppressed
        // it). Subscribed once here, where the icon is created.
        _trayIcon.BalloonTipShown += (_, _) =>
            FrozenOverlaySession.Trace(
                "TrayIcon: BalloonTipShown (shell displayed the balloon)");
        _trayIcon.BalloonTipClosed += (_, _) =>
            FrozenOverlaySession.Trace("TrayIcon: BalloonTipClosed");
        // Without this line a user click on the balloon is invisible in
        // the trace (a click closes the balloon and is the only benign
        // explanation for an early close).
        _trayIcon.BalloonTipClicked += (_, _) =>
            FrozenOverlaySession.Trace("TrayIcon: BalloonTipClicked (user clicked the balloon)");

        // The "Capturar" item starts reflecting the mode that is
        // effectively in force at startup (enabled in the traditional
        // mode, disabled in the direct mode), and the tooltip starts
        // reflecting it too.
        UpdateTrayCaptureItem();
        UpdateTrayTooltip();
        UpdateTrayStartWithWindows();
    }

    /// <summary>
    /// Keeps the tray menu's "Capturar" item in sync with the mode that is
    /// effectively in force: disabled while the direct mode is in effect
    /// (committed, or pending in the open settings window — the same
    /// guard the traditional capture's entry point applies), enabled in
    /// the traditional mode. The item's callback applies the very same
    /// guard, so the visual state and the action can never disagree. Call
    /// on the UI thread, whenever the committed mode or the pending mode
    /// changes.
    /// </summary>
    private void UpdateTrayCaptureItem()
    {
        if (_trayMenu is { } menu)
        {
            var shortcuts = Shortcuts;
            menu.SetCaptureEnabled(shortcuts.TraditionalCaptureAllowed);

            // A disabled "Capturar" says why, and the direct mode with no
            // working shortcut offers the way to configure one.
            menu.SetCaptureContext(shortcuts.TrayCaptureText, shortcuts.DirectModeNeedsShortcuts);
        }
    }

    /// <summary>
    /// Keeps the tray icon's tooltip in sync with the committed state and
    /// the last confirmed result: while the direct mode is in force with
    /// no direct shortcut configured, the tooltip points at configuring
    /// the shortcuts (the nudge wins over a stale result line); otherwise
    /// the last confirmed result is named — the passive, always-available
    /// companion of the transient toast, which disappears after a few
    /// seconds; with no result yet, the plain application name is shown.
    /// It reflects the committed settings and the recorded result only: a
    /// pending mode in the open settings window is not in force until
    /// saved, so it never changes the tooltip. Call on the UI thread,
    /// whenever the committed mode, the direct slot configuration or the
    /// last confirmed result changes.
    /// </summary>
    private void UpdateTrayTooltip()
    {
        if (_trayIcon is not { } icon)
        {
            return;
        }

        var shortcuts = Shortcuts;
        icon.Text = DirectModeStatus.TrayTooltip(
            shortcuts.DirectModeEnabled,
            shortcuts.AnyDirectSlotConfigured,
            _lastConfirmation?.Message);
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        // The approved mascot, shared with the main window icon: one WPF
        // Resource, no second copy of the identity. Icon(Stream) copies the
        // data, so the stream can be released right after construction; the
        // Icon itself is disposed in ExitApplication.
        var resource = Application.GetResourceStream(new Uri("Assets/capparse.ico", UriKind.Relative));
        using var stream = resource.Stream;
        return new System.Drawing.Icon(stream);
    }

    private void OnMainWindowClosing(object? sender, CancelEventArgs e)
    {
        if (IsShuttingDown)
        {
            return;
        }

        // Closing the window only hides it; the app stays available from the tray.
        e.Cancel = true;
        _mainWindow?.Hide();
    }

    /// <summary>
    /// Restores the main window from the tray: a hidden window is shown again,
    /// a minimized one returns to the normal state, and the window is
    /// activated so the user can immediately return to the app. Double-clicking
    /// the tray icon calls this instead of starting a capture. It touches only
    /// the window's visibility/state and never the OCR result, history, or run
    /// state. Safe when no window exists: nothing is created and no capture is
    /// started.
    /// </summary>
    private void RestoreMainWindow()
    {
        // The NotifyIcon events fire on the UI thread, so the window can be
        // manipulated directly without a dispatcher hop.
        if (_mainWindow is null || IsShuttingDown)
        {
            return;
        }

        var plan = WindowRestore.Plan(_mainWindow.WindowState, _mainWindow.IsVisible);
        if (plan.Unminimize)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        if (plan.Show)
        {
            _mainWindow.Show();
        }

        _mainWindow.Activate();

        // The warning a launch by Windows kept from the sign-in, once.
        if (_deferredStartupWarning is { } warning)
        {
            _deferredStartupWarning = null;
            MessageBox.Show(_mainWindow, warning, "CapParse", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>
    /// Opens the settings window — called by the tray menu and by the
    /// main window's title-row button, so both routes share one entry
    /// point. One window at a time: a request while one is already open
    /// activates that window; it is not recreated and its state is not
    /// re-read (the window shows the state it was created with).
    /// </summary>
    internal void ShowSettings()
    {
        if (IsShuttingDown)
        {
            return;
        }

        if (_settingsWindow is null)
        {
            var edit = _session.BeginEdit();
            _settingsWindow = new SettingsWindow(
                edit, pending => ApplySettings(pending), HotkeyRecordingChanged);
            _settingsWindow.Closed += (_, _) =>
            {
                _settingsWindow = null;
                _session.EndEdit(edit);
                SettingsWindowClosed();
            };
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }

    /// <summary>
    /// Opens the settings window at the direct mode's shortcuts — the way out
    /// of a direct mode with no working shortcut, offered by the first-run
    /// outcome and by the tray. The same single window as
    /// <see cref="ShowSettings"/>: nothing is applied until the user saves,
    /// and cancelling keeps the settings in force.
    /// </summary>
    private void ShowDirectShortcutSettings()
    {
        ShowSettings();
        _settingsWindow?.ShowDirectShortcuts();
    }

    /// <summary>
    /// The tray's "Sair". Recording the shutdown first is what stops a
    /// startup suspended in a modal message, a queued hotkey or a later
    /// step from doing anything once the user asked to quit; a repeated
    /// request (a second queued click) does nothing.
    /// </summary>
    private void ExitApplication()
    {
        if (!_lifecycle.BeginShutdown())
        {
            return;
        }

        FrozenOverlaySession.Trace("App: shutdown requested (tray exit)");

        // A later launch must find no listener from here on: it either gets
        // the mutex once this process is gone, or says it is still running.
        StopRestoreListener();
        DisposeTrayIcon();

        if (_traceBroadcastWindow is not null)
        {
            _traceBroadcastWindow.ReleaseHandle();
            _traceBroadcastWindow = null;
        }

        // The toast window is the application's own: it is closed here so
        // it can never survive the process (a hidden toast left behind
        // would be an orphan window with no owner left to dismiss it).
        if (_toastWindow is not null)
        {
            _toastWindow.Close();
            _toastWindow = null;
        }

        Shutdown();
    }

    private void DisposeTrayIcon()
    {
        if (_trayIcon is null)
        {
            return;
        }

        var icon = _trayIcon.Icon;
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayIcon = null;
        icon?.Dispose();

        // Diagnostic: the only path that hides/disposes the icon. If a
        // trace shows a BalloonTipClosed right after this line, the
        // close came from the exit, not from the shell.
        FrozenOverlaySession.Trace("TrayIcon: hidden and disposed (application exit)");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // A shutdown that did not come from the tray (the end of the
        // Windows session, for example) is recorded here, so nothing that
        // still runs during the cleanup starts new work.
        if (_lifecycle.BeginShutdown())
        {
            FrozenOverlaySession.Trace("App: shutdown without the tray exit");
        }

        // No later launch is answered by an application in teardown (the
        // tray exit already did this; the listener is released before the
        // mutex below).
        StopRestoreListener();

        // Safety net, like the trace and toast windows below: the tray
        // icon never outlives the process.
        DisposeTrayIcon();

        // Stop any in-flight recognition before its engine is released
        // below. The library cancels between its pipeline stages, so the
        // native inference is normally interrupted promptly; if it is
        // still running when the process terminates, the process exit is
        // the final cleanup.
        _ocrCancellation?.Cancel();
        _ocrCancellation?.Dispose();
        _ocrCancellation = null;

        // End any active capture session before the process terminates.
        _overlaySession?.Dispose();
        _overlaySession = null;

        // Release the OCR engine (and the models it loaded) if it was
        // ever created.
        _ocrCoordinator.Dispose();

        // Release the last crop; the session dispose above may have just
        // stored a new one through the callback.
        _lastCapture.Dispose();

        // Release the global hotkey before the process terminates.
        _hotkey?.Dispose();
        _hotkey = null;

        // Release the single-instance mutex on the owning (UI) thread. The OS
        // would also reclaim it on process exit, so this additionally covers
        // the crash path.
        _singleInstance?.Dispose();
        _singleInstance = null;

        // Safety net for a shutdown that did not go through ExitApplication.
        _traceBroadcastWindow?.ReleaseHandle();
        _traceBroadcastWindow = null;

        // The toast window, like the trace window, must not outlive the
        // process: a shutdown path that skipped ExitApplication still
        // leaves no orphan window behind.
        _toastWindow?.Close();
        _toastWindow = null;

        base.OnExit(e);
    }

    /// <summary>
    /// TEMPORARY diagnostics (opt-in CAPPARSE_TRACE): a hidden top-level
    /// (message) window that logs the shell broadcasts which make
    /// WinForms' NotifyIcon remove and re-add the tray icon — a setting
    /// change, a display change, or a taskbar restart. A re-add while a
    /// balloon is displayed closes the balloon, so these lines let a
    /// trace attribute an early close to that path instead of to the
    /// shell closing the balloon on its own. Created only when
    /// CAPPARSE_TRACE is set (see OnStartup); it logs and never affects
    /// behavior. The message constants are the Win32 values used by the
    /// shell's broadcast: WM_SETTINGCHANGE, WM_DISPLAYCHANGE and
    /// WM_TASKBARCREATED (WM_USER + 7).
    /// </summary>
    private sealed class TrayBroadcastTraceWindow : WinForms.NativeWindow
    {
        private const int WmSettingChange = 0x001A;
        private const int WmDisplayChange = 0x007E;
        private const int WmTaskbarCreated = 0x0407;

        protected override void WndProc(ref WinForms.Message message)
        {
            switch (message.Msg)
            {
                case WmSettingChange:
                    // LParam names the setting that changed (ANSI string;
                    // null on some broadcasts). The name identifies what
                    // the shell reacted to right before a balloon closed.
                    string? setting = message.LParam is { } param && param != IntPtr.Zero
                        ? System.Runtime.InteropServices.Marshal.PtrToStringAnsi(param)
                        : null;
                    FrozenOverlaySession.Trace(
                        $"TrayIcon: WM_SETTINGCHANGE broadcast (setting '{setting}')");
                    break;

                case WmDisplayChange:
                    FrozenOverlaySession.Trace("TrayIcon: WM_DISPLAYCHANGE broadcast");
                    break;

                case WmTaskbarCreated:
                    FrozenOverlaySession.Trace(
                        "TrayIcon: WM_TASKBARCREATED broadcast (taskbar restarted; the icon is re-added, which closes a displayed balloon)");
                    break;
            }

            base.WndProc(ref message);
        }
    }
}
