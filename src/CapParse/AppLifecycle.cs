namespace CapParse;

/// <summary>The phase of the application's life.</summary>
public enum AppPhase
{
    /// <summary><c>OnStartup</c> has not finished yet.</summary>
    Starting,

    /// <summary>The startup finished and no shutdown was requested.</summary>
    Running,

    /// <summary>
    /// A shutdown was requested. Final: nothing may register resources,
    /// open windows or show messages from here on.
    /// </summary>
    ShuttingDown
}

/// <summary>
/// The application's explicit lifecycle state. It exists because WPF's own
/// signal, <c>Dispatcher.HasShutdownStarted</c>, only turns true when the
/// dispatcher itself starts shutting down — after <c>OnExit</c> — while
/// <c>Application.Shutdown()</c> merely posts the request. Between the two,
/// and inside any modal message (which pumps messages while the startup's
/// own call stack is suspended), the tray's "Sair" or the end of the Windows
/// session may already have released the hotkeys and the mutex. This state
/// turns <see cref="AppPhase.ShuttingDown"/> the moment the shutdown is
/// requested, so every later step can see it. Call on the UI thread.
/// </summary>
public sealed class AppLifecycle
{
    public AppPhase Phase { get; private set; } = AppPhase.Starting;

    public bool IsShuttingDown => Phase == AppPhase.ShuttingDown;

    /// <summary>
    /// The startup finished. Ignored once the shutdown was requested: the
    /// application never goes back to running.
    /// </summary>
    public void StartupCompleted()
    {
        if (Phase == AppPhase.Starting)
        {
            Phase = AppPhase.Running;
        }
    }

    /// <summary>
    /// Records that the shutdown was requested. Returns true only the first
    /// time, so the shutdown work runs once however many paths request it.
    /// </summary>
    public bool BeginShutdown()
    {
        if (IsShuttingDown)
        {
            return false;
        }

        Phase = AppPhase.ShuttingDown;
        return true;
    }
}

/// <summary>
/// How this process was started, and what its startup shows. Windows starts
/// CapParse at sign-in with <see cref="Configuration.WindowsStartupManager.AutostartArgument"/>:
/// that launch stays in the tray — no main window, no first-run
/// presentation (it waits for the next manual launch), no modal message
/// over the user's sign-in (a startup warning waits until the main window
/// is opened). Everything else (tray, hotkeys, settings) starts exactly as
/// in a manual launch, which keeps today's behavior.
/// </summary>
public sealed record LaunchPlan(bool Automatic)
{
    public static LaunchPlan From(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return new LaunchPlan(args.Any(arg => string.Equals(
            arg, Configuration.WindowsStartupManager.AutostartArgument, StringComparison.OrdinalIgnoreCase)));
    }

    public bool ShowMainWindow => !Automatic;

    public bool ShowFirstRun => !Automatic;

    public bool ShowWarningsNow => !Automatic;
}

/// <summary>
/// The steps of the startup that come after the windows and the tray exist,
/// in the order <see cref="StartupSequence.Run"/> runs them. Delegates, so
/// the order and its interaction with the lifecycle are testable without
/// the application.
/// </summary>
internal sealed record StartupSteps(
    // Registers the hotkeys of the committed mode without any message, and
    // returns the single warning to show, or null.
    Func<string?> RegisterHotkeys,
    // Tells the views which shortcuts are in force now.
    Action PublishShortcuts,
    // Shows the warning modally.
    Action<string> ShowHotkeyWarning,
    // Shows the first-run presentation when it is due.
    Action ShowFirstRun);

/// <summary>
/// The end of the startup. Registering never shows a message, so the hotkeys
/// of both families are settled before the user can interact with anything,
/// and at most one warning is shown. The warning is modal: while it is open
/// the tray stays usable, so the shutdown may be requested from there (or by
/// the end of the Windows session), and the startup stops right after it
/// instead of opening the first-run presentation or writing the settings of
/// an application that is quitting.
/// </summary>
internal static class StartupSequence
{
    public static void Run(AppLifecycle lifecycle, StartupSteps steps)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(steps);

        if (lifecycle.IsShuttingDown)
        {
            return;
        }

        var warning = steps.RegisterHotkeys();
        steps.PublishShortcuts();

        if (warning is not null)
        {
            steps.ShowHotkeyWarning(warning);
            if (lifecycle.IsShuttingDown)
            {
                return;
            }
        }

        steps.ShowFirstRun();
        lifecycle.StartupCompleted();
    }
}
