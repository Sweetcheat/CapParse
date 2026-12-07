using CapParse.Capture;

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
