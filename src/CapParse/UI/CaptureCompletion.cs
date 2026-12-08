using CapParse.Capture;
using CapParse.Configuration;

namespace CapParse.UI;

/// <summary>
/// What the application does once a capture session has ended.
/// </summary>
public enum CaptureCompletion
{
    /// <summary>
    /// No crop exists (the selection was cancelled, had no area, or could
    /// not be cropped): nothing was produced, so nothing is recognized,
    /// confirmed or shown.
    /// </summary>
    Nothing,

    /// <summary>
    /// A traditional capture produced a crop: it is recognized and the
    /// main window is presented, so the user sees the processing state and
    /// then the result without going through the tray.
    /// </summary>
    ShowTraditionalResult,

    /// <summary>
    /// A direct capture produced a crop: its action runs with the toast as
    /// the only feedback; the main window is never presented.
    /// </summary>
    RunDirectAction
}

/// <summary>
/// The decision of what follows a finished capture session. Pure, so it is
/// testable without the application: only a crop counts as a confirmed
/// selection, and only the traditional flow presents the main window — the
/// direct mode exists precisely to act without it.
/// </summary>
public static class CaptureCompletionPolicy
{
    public static CaptureCompletion Decide(DirectAction action, bool hasCrop)
    {
        if (!hasCrop)
        {
            return CaptureCompletion.Nothing;
        }

        return action == DirectAction.None
            ? CaptureCompletion.ShowTraditionalResult
            : CaptureCompletion.RunDirectAction;
    }
}

/// <summary>
/// What the capture failure dialog's retry starts. Pure, so it is testable
/// without the application. The retry keeps the action of the attempt that
/// failed — a direct action never turns into a traditional capture (which
/// would present the main window) and a traditional capture never turns
/// into a direct action — and runs only when a fresh trigger of that
/// action would still be honored now: the dialog pumps messages, so the
/// mode may have been changed while it was open, and then the retry is
/// dropped like any stale trigger.
/// </summary>
public static class CaptureRetryPolicy
{
    /// <summary>
    /// The action to start the retry with, or null when nothing is started.
    /// The traditional capture follows the guard of its entry point (a
    /// pending direct mode suspends it too). A direct action follows the
    /// committed mode alone: the direct slots are registered and released
    /// only when settings are saved, so a pending mode in the open settings
    /// window does not change whether its hotkey would fire.
    /// </summary>
    public static DirectAction? Decide(
        DirectAction failedAction,
        bool retryConfirmed,
        bool shuttingDown,
        bool committedDirectMode,
        bool pendingDirectMode)
    {
        if (!retryConfirmed || shuttingDown)
        {
            return null;
        }

        var allowed = failedAction == DirectAction.None
            ? HotkeyTransaction.TraditionalCaptureAllowed(committedDirectMode, pendingDirectMode)
            : committedDirectMode;

        return allowed ? failedAction : null;
    }
}
