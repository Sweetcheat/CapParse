using System.Windows;
using CapParse.Configuration;

namespace CapParse;

/// <summary>
/// The mode the first-run presentation lets the user choose (ui.md §23):
/// the traditional flow (the result window and its manual actions), the
/// direct mode (an action runs right after the selection) or deferring the
/// decision (the traditional mode keeps being used; the choice can be made
/// later in the settings).
/// </summary>
public enum FirstRunModeChoice
{
    /// <summary>
    /// No choice was made (the window was closed without a choice):
    /// the mode in force is kept — the traditional mode, unless
    /// the settings file already had the direct mode enabled.
    /// </summary>
    Deferred,

    /// <summary>
    /// The traditional flow: the result window and its buttons. Over an
    /// active direct mode, choosing it turns the direct mode off.
    /// </summary>
    Traditional,

    /// <summary>
    /// The direct mode: an action runs right after the selection. The
    /// presentation never creates a hotkey for it — the shortcuts are
    /// configured later in the settings.
    /// </summary>
    Direct
}

/// <summary>
/// The short, non-mandatory first-run presentation (ui.md §23): what the
/// application does, how to start a capture (the active hotkey and the
/// tray menu) and the choice between the traditional mode and the direct
/// mode (or deferring the decision). It is shown only on the first run
/// (the app records that) and is skippable: closing the window without
/// choosing keeps the mode in force, so a dismissed presentation never
/// changes a setting, never creates a hotkey and never blocks the normal
/// use of the application.
/// </summary>
public partial class FirstRunWindow : Window
{
    // Reserve of the window chrome (title bar) plus a small buffer, so the
    // window — chrome included, not just its content — always fits inside
    // the available desktop area. The window is centered on screen, so the
    // primary screen's work area is the one that matters.
    private const double ChromeReserve = 60;

    // The smallest content height the window is allowed to demand, so an
    // absurdly small work area (a very low screen at a large scale) cannot
    // collapse the content to nothing; below this the window simply cannot
    // fit and the screen is the limiting factor, not the content.
    private const double MinimumContentHeight = 120;

    // The mode the user chose in the presentation. Deferred is the
    // default: closing the window without choosing (the X button, Esc)
    // keeps the mode in force, so the presentation can never leave a
    // partial change behind.
    public FirstRunModeChoice Choice { get; private set; } = FirstRunModeChoice.Deferred;

    // Applies the chosen mode (true: direct) and returns what really
    // happened, or null when nothing had to change.
    private readonly Func<bool, string?> _applyMode;

    // Applies the "start with Windows" choice; independent of the mode.
    private readonly Func<bool, StartWithWindowsResult>? _setStartWithWindows;

    // Set while the toggle is moved to the real state, so that is not
    // taken as a new choice.
    private bool _showingStartWithWindows;

    // Read after a direct choice was applied: the direct mode is in force
    // with no shortcut that can start a capture.
    private readonly Func<bool>? _needsShortcutSetup;

    // Opens the settings at the direct mode's shortcuts.
    private readonly Action? _configureShortcuts;

    /// <param name="howToCapture">
    /// The line that tells the user how to start a capture, already
    /// adapted to the shortcuts in force.
    /// </param>
    /// <param name="directModeActive">
    /// The direct mode is already in force (the settings file had it
    /// enabled): closing the window keeps it, and the note says so.
    /// </param>
    /// <param name="applyMode">
    /// Applies the chosen mode (true: direct, false: traditional) and
    /// returns the message that describes the outcome, successful or not,
    /// or null when the mode was already in force and nothing changed.
    /// </param>
    /// <param name="startWithWindows">
    /// Whether Windows starts CapParse now (the option starts there; off on
    /// a new installation).
    /// </param>
    /// <param name="setStartWithWindows">
    /// Applies the "start with Windows" choice and returns what Windows has
    /// afterwards; null leaves the option disabled.
    /// </param>
    /// <param name="needsShortcutSetup">
    /// Read after a direct choice was applied: true when the direct mode is
    /// in force with no shortcut that can start a capture.
    /// </param>
    /// <param name="configureShortcuts">
    /// Opens the settings at the direct mode's shortcuts. With
    /// <paramref name="needsShortcutSetup"/>, it turns the direct outcome
    /// into a way forward ("Configurar atalhos") instead of a dead end.
    /// </param>
    public FirstRunWindow(
        string howToCapture,
        bool directModeActive,
        Func<bool, string?> applyMode,
        bool startWithWindows = false,
        Func<bool, StartWithWindowsResult>? setStartWithWindows = null,
        Func<bool>? needsShortcutSetup = null,
        Action? configureShortcuts = null)
    {
        _applyMode = applyMode;
        _setStartWithWindows = setStartWithWindows;
        _needsShortcutSetup = needsShortcutSetup;
        _configureShortcuts = configureShortcuts;
        InitializeComponent();
        HowToCaptureText.Text = howToCapture;
        ShowStartWithWindows(startWithWindows);
        StartWithWindowsToggle.IsEnabled = setStartWithWindows is not null;
        if (directModeActive)
        {
            DeferNoteText.Text =
                "O Modo Direto já está ativo: fechar esta janela o mantém. Você pode mudar essa escolha em Configurações.";
        }

        // The window sizes itself to its content (SizeToContent="Height"),
        // which keeps every paragraph and the button visible. The
        // ScrollViewer caps that growth at the available desktop area:
        // when the content is taller than the screen, the window stops
        // growing and scrolls instead of extending past the work area.
        ContentScroller.MaxHeight = ContentMaxHeight(SystemParameters.WorkArea.Height);
    }

    /// <summary>
    /// The maximum height the window's content may demand, given the
    /// available desktop area: the work area minus the window chrome
    /// reserve, never below <see cref="MinimumContentHeight"/>. Pure so it
    /// is testable without a desktop session.
    /// </summary>
    internal static double ContentMaxHeight(double workAreaHeight)
        => Math.Max(MinimumContentHeight, workAreaHeight - ChromeReserve);

    private void TraditionalButton_Click(object sender, RoutedEventArgs e)
        => Choose(FirstRunModeChoice.Traditional);

    private void DirectButton_Click(object sender, RoutedEventArgs e)
        => Choose(FirstRunModeChoice.Direct);

    /// <summary>
    /// A mode choice is applied right away. When something had to be
    /// applied, the window does not close: the choice card is replaced by
    /// the outcome, so the user sees what really happened (the tray balloon
    /// that reports the same fact is fire-and-forget and easy to miss).
    /// Nothing is announced before the mode was applied, and closing the
    /// window applies nothing. A choice that was already in force closes
    /// the presentation.
    /// </summary>
    private void Choose(FirstRunModeChoice choice)
    {
        Choice = choice;
        var outcome = _applyMode(choice == FirstRunModeChoice.Direct);
        if (outcome is null)
        {
            Close();
            return;
        }

        DirectConfirmationMessage.Text = outcome;
        ChoiceCard.Visibility = Visibility.Collapsed;
        DirectConfirmationCard.Visibility = Visibility.Visible;

        // A direct mode that cannot capture yet (no shortcut works) is
        // never a dead end: "Configurar atalhos" becomes the primary action
        // and "Fechar" a secondary one.
        if (choice == FirstRunModeChoice.Direct
            && _configureShortcuts is not null
            && _needsShortcutSetup?.Invoke() == true)
        {
            ConfigureShortcutsButton.Visibility = Visibility.Visible;
            ConfigureShortcutsButton.IsDefault = true;
            CloseButton.IsDefault = false;
            CloseButton.ClearValue(StyleProperty);
            ConfigureShortcutsButton.Focus();
            return;
        }

        CloseButton.Focus();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
        => Close();

    /// <summary>
    /// Closes the presentation and opens the settings at the direct mode's
    /// shortcuts. The choice stays the direct mode; nothing else is applied
    /// until the user saves the settings.
    /// </summary>
    private void ConfigureShortcutsButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
        _configureShortcuts?.Invoke();
    }

    /// <summary>
    /// The "start with Windows" option is applied when it is toggled (the
    /// mode choice is not involved), and the toggle then shows what Windows
    /// really has: a failure moves it back and says why.
    /// </summary>
    private void StartWithWindowsToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_showingStartWithWindows || _setStartWithWindows is null)
        {
            return;
        }

        var result = _setStartWithWindows(StartWithWindowsToggle.IsChecked == true);
        ShowStartWithWindows(result.Enabled);
        StartWithWindowsMessage.Text = result.Message ?? string.Empty;
        StartWithWindowsMessage.Visibility = result.Message is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void ShowStartWithWindows(bool enabled)
    {
        _showingStartWithWindows = true;
        StartWithWindowsToggle.IsChecked = enabled;
        _showingStartWithWindows = false;
    }
}
