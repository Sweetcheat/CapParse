using System.Windows.Forms;

namespace CapParse.UI;

/// <summary>
/// The tray icon's context menu and the operational state of its items.
///
/// The "Capturar" item starts the traditional capture workflow. The direct
/// mode disables it: the application keeps its enabled state in sync with
/// the mode that is effectively in force (<see cref="SetCaptureEnabled"/>),
/// and the item's callback is the application's guarded traditional-capture
/// entry point, which applies the same guard — so the visual state and the
/// action can never disagree: a disabled item reached by a stale click, an
/// old callback, or any other path can never start a traditional capture
/// while the direct mode is in force. The other items (open, start with
/// Windows, settings, exit) are mode-independent; "Iniciar com o Windows"
/// shows the state Windows really has (<see cref="SetStartWithWindows"/>).
///
/// All items are plain <see cref="ToolStripMenuItem"/>s with injected
/// callbacks, so the menu's real behavior (which item does what, the
/// enabled state, the click dispatch) is testable on an STA thread without
/// the application and without the tray icon (the application keeps the
/// <c>NotifyIcon</c> and attaches <see cref="Menu"/> to it).
/// </summary>
public sealed class TrayMenu
{
    public TrayMenu(
        Action onOpen,
        Action onCapture,
        Action onToggleStartWithWindows,
        Action onSettings,
        Action onExit,
        Action onConfigureShortcuts)
    {
        ArgumentNullException.ThrowIfNull(onOpen);
        ArgumentNullException.ThrowIfNull(onCapture);
        ArgumentNullException.ThrowIfNull(onToggleStartWithWindows);
        ArgumentNullException.ThrowIfNull(onSettings);
        ArgumentNullException.ThrowIfNull(onExit);
        ArgumentNullException.ThrowIfNull(onConfigureShortcuts);

        // The way back to the main window when the application started
        // minimized with Windows (the double click does the same).
        OpenItem = new ToolStripMenuItem("Abrir CapParse");
        OpenItem.Click += (_, _) => onOpen();

        CaptureItem = new ToolStripMenuItem("Capturar");
        CaptureItem.Click += (_, _) => onCapture();

        // Offered only while the direct mode is in force with no shortcut that
        // can start a capture (see SetCaptureContext): the way out of that
        // state, straight to the direct mode's shortcuts in the settings.
        ConfigureShortcutsItem = new ToolStripMenuItem("Configurar atalhos do Modo Direto…") { Available = false };
        ConfigureShortcutsItem.Click += (_, _) => onConfigureShortcuts();

        // Not CheckOnClick: the check mark is set by the application from
        // what Windows really has after the change, never assumed.
        StartWithWindowsItem = new ToolStripMenuItem("Iniciar com o Windows");
        StartWithWindowsItem.Click += (_, _) => onToggleStartWithWindows();

        SettingsItem = new ToolStripMenuItem("Configurações");
        SettingsItem.Click += (_, _) => onSettings();

        ExitItem = new ToolStripMenuItem("Sair");
        ExitItem.Click += (_, _) => onExit();

        Menu.Items.Add(OpenItem);
        Menu.Items.Add(CaptureItem);
        Menu.Items.Add(ConfigureShortcutsItem);
        Menu.Items.Add(new ToolStripSeparator());
        Menu.Items.Add(StartWithWindowsItem);
        Menu.Items.Add(SettingsItem);
        Menu.Items.Add(new ToolStripSeparator());
        Menu.Items.Add(ExitItem);
    }

    /// <summary>The "Abrir CapParse" item: it restores the main window.</summary>
    public ToolStripMenuItem OpenItem { get; }

    /// <summary>
    /// The "Iniciar com o Windows" item: checked when Windows starts this
    /// executable at sign-in; a click asks for the opposite.
    /// </summary>
    public ToolStripMenuItem StartWithWindowsItem { get; }

    /// <summary>
    /// Shows whether Windows starts CapParse; an unavailable feature (a
    /// Debug copy without an isolated profile) disables the item.
    /// </summary>
    public void SetStartWithWindows(bool enabled, bool available)
    {
        StartWithWindowsItem.Checked = enabled;
        StartWithWindowsItem.Enabled = available;
    }

    /// <summary>The menu the application attaches to the tray icon.</summary>
    public ContextMenuStrip Menu { get; } = new();

    /// <summary>
    /// The "Capturar" item: it starts the traditional capture. The
    /// application disables it while the direct mode is effectively in
    /// force and enables it in the traditional mode.
    /// </summary>
    public ToolStripMenuItem CaptureItem { get; }

    /// <summary>The "Configurações" item: it opens the settings window.</summary>
    public ToolStripMenuItem SettingsItem { get; }

    /// <summary>The "Sair" item: it terminates the application.</summary>
    public ToolStripMenuItem ExitItem { get; }

    /// <summary>
    /// Sets the "Capturar" item's enabled state: enabled in the traditional
    /// mode, disabled while the direct mode is in force.
    /// </summary>
    public void SetCaptureEnabled(bool enabled)
        => CaptureItem.Enabled = enabled;

    /// <summary>
    /// The "Configurar atalhos do Modo Direto…" item: available only while
    /// the direct mode has no shortcut that can start a capture.
    /// </summary>
    public ToolStripMenuItem ConfigureShortcutsItem { get; }

    /// <summary>
    /// Sets the "Capturar" item's text — which says why the item is
    /// unavailable while it is (see <c>ShortcutStatus.TrayCaptureText</c>) —
    /// and whether the shortcut setup item is offered.
    /// </summary>
    public void SetCaptureContext(string text, bool offerShortcutSetup)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        CaptureItem.Text = text;
        ConfigureShortcutsItem.Available = offerShortcutSetup;
    }
}
