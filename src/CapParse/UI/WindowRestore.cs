using System.Windows;

namespace CapParse.UI;

/// <summary>What presenting the main window has to do, given its current state.</summary>
public readonly record struct WindowRestorePlan(bool Unminimize, bool Show);

/// <summary>
/// The decision behind presenting the main window — the tray's "Abrir
/// CapParse", its double click, a traditional capture's result and a second
/// launch all go through it: a minimized window returns to the normal state,
/// a hidden one (the application in the tray) is shown, and the window is
/// then always activated. Pure, so it is testable without showing a window.
/// </summary>
public static class WindowRestore
{
    public static WindowRestorePlan Plan(WindowState state, bool isVisible)
        => new(Unminimize: state == WindowState.Minimized, Show: !isVisible);
}
