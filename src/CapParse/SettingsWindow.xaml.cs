using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CapParse.Configuration;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;

namespace CapParse;

/// <summary>
/// The settings window: the capture hotkey, the theme preference and,
/// since the direct mode, the three direct hotkey slots, the direct
/// mode's enabled flag, the save policy and the automatic save folder.
///
/// The window is transactional: every control edits only a pending copy
/// of the settings (a clone of the saved ones). Nothing is applied or
/// persisted while the window is open; "Salvar" commits the whole pending
/// change through <see cref="App.ApplySettings"/>, which validates it
/// (hotkey conflicts, the automatic policy's folder), applies it
/// (registrations, theme) and persists it as a unit — a failure restores
/// the previous state and persists nothing. "Cancelar", like closing the
/// window, discards the pending change and keeps the settings and the
/// registrations that were active before.
///
/// The hotkey slots are recorded with the same interaction: a focusable
/// dashed target captures the next valid key press (Esc cancels). One
/// shared recording target serves the capture slot, another serves the
/// direct slots; the slot that started the recording decides where the
/// recorded combination is stored.
/// </summary>
public partial class SettingsWindow : Window
{
    // The pending change the controls edit. It is committed to the
    // application only on "Salvar"; closing or canceling the window drops
    // it, so no control can change the active settings or registrations on
    // its own.
    private readonly SettingsEdit _edit;
    private readonly Func<SettingsEdit, SettingsApplyResult> _apply;

    // Told when the window starts and stops recording a combination.
    private readonly Action<bool> _recordingChanged;
    private bool _recording;

    // The slot whose combination is being recorded right now
    // (HotkeySlots.Capture or one of the direct slots); it decides which
    // of the two recording targets is shown and where the recorded
    // combination is stored.
    private int _recordingSlot = HotkeySlots.Capture;

    // Set while the constructor positions the controls on the saved
    // settings, so that initialisation does not count as a user change.
    private bool _initializing;

    internal SettingsWindow(
        SettingsEdit edit,
        Func<SettingsEdit, SettingsApplyResult> apply,
        Action<bool> recordingChanged)
    {
        _edit = edit;
        _apply = apply;
        _recordingChanged = recordingChanged;
        Closed += (_, _) => SetRecording(false);
        InitializeComponent();

        // The window sizes itself to its content (SizeToContent="Height")
        // but never beyond the available desktop area: past that height
        // only the sections scroll (the footer row is outside the
        // ScrollViewer), so Salvar and Cancelar stay visible on any screen.
        MaxHeight = SystemParameters.WorkArea.Height;

        // The reset action names the combination it restores.
        ResetButton.Content = $"Restaurar padrão ({HotkeySetting.Default.DisplayString})";

        _initializing = true;
        ShowState();
        _initializing = false;
        ShowNotice(_edit.Notice);

        // An edit that starts from a newer file may already change the mode.
        if (Pending.DirectModeEnabled != SavedSettings().DirectModeEnabled)
        {
            App?.SettingsWindowPendingDirectModeChanged(Pending.DirectModeEnabled);
        }
    }

    private AppSettings Pending => _edit.Pending;

    /// <summary>A copy of the settings in force (the pending ones without the application).</summary>
    private AppSettings SavedSettings()
        => App?.SavedSettingsSnapshot() ?? Pending.Clone();

    /// <summary>Settings were applied elsewhere: the pending change already followed them.</summary>
    internal void RefreshState()
    {
        ShowState();
        ShowNotice(null);
    }

    /// <summary>
    /// Shows this window's own notice, next to the footer, along with the
    /// application's notice about the settings file.
    /// </summary>
    private void ShowNotice(string? own)
    {
        var application = App?.SettingsNoticeText;
        var notice = own is null || application?.Contains(own) == true
            ? application
            : SettingsNotice.Join(own, application);

        SettingsNoticeText.Text = notice ?? string.Empty;
        SettingsNoticeText.Visibility = notice is null ? Visibility.Collapsed : Visibility.Visible;
        if (notice is not null)
        {
            SettingsNoticeText.BringIntoView();
        }
    }

    // Null when the window is constructed without the running application
    // (the test host creates a bare Application); production always has it.
    private App? App => Application.Current as App;

    // --------------------------------------------------------------------
    // Capture hotkey
    // --------------------------------------------------------------------

    private void ChangeButton_Click(object sender, RoutedEventArgs e)
        => StartRecording(HotkeySlots.Capture);

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        Pending.CaptureHotkey = HotkeySetting.Default;
        ShowState();
    }

    // --------------------------------------------------------------------
    // Direct mode
    // --------------------------------------------------------------------

    private void DirectModeToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing)
        {
            return;
        }

        // Toggling the mode only flips the flag: the configured
        // combinations are kept (the mode controls the registrations,
        // never the stored combinations), and everything stays pending
        // until the user saves.
        Pending.DirectModeEnabled = DirectModeToggle.IsChecked == true;

        // The traditional capture hotkey follows the pending mode
        // immediately: a pending direct mode suspends it for the duration
        // of the mapping (pressing its combination then records the slot
        // instead of starting a capture), a pending traditional mode
        // restores it when the committed mode is traditional. Saving
        // commits the state; canceling the window reverts it, as the
        // committed mode prescribes.
        App?.SettingsWindowPendingDirectModeChanged(Pending.DirectModeEnabled);

        ShowState();
    }

    private void SlotChangeButton_Click(object sender, RoutedEventArgs e)
    {
        if (SlotOf(sender) is { } slot)
        {
            StartRecording(slot);
        }
    }

    private void SlotClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (SlotOf(sender) is { } slot)
        {
            Pending.SetDirectSlot(slot, null);
            ShowState();
        }
    }

    private void DirectPolicyOption_Checked(object sender, RoutedEventArgs e)
    {
        var policy = sender == PolicyAutomaticOption
            ? ImageSavePolicy.Automatic
            : ImageSavePolicy.Manual;

        // ShowState checks the option of the pending policy itself: that
        // echo is not a user change.
        if (_initializing || Pending.DirectSavePolicy == policy)
        {
            return;
        }

        Pending.DirectSavePolicy = policy;

        // The folder row is only relevant (and required) with the
        // automatic policy.
        ShowState();
    }

    private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Escolha a pasta de salvamento automático"
        };

        if (!string.IsNullOrWhiteSpace(Pending.DirectSaveFolder))
        {
            dialog.InitialDirectory = Pending.DirectSaveFolder;
        }

        if (dialog.ShowDialog(this) == true)
        {
            Pending.DirectSaveFolder = dialog.FolderName;
            ShowState();
        }
    }

    // --------------------------------------------------------------------
    // Theme
    // --------------------------------------------------------------------

    private void ThemeOption_Checked(object sender, RoutedEventArgs e)
    {
        if (_initializing || sender is not FrameworkElement { Tag: string tag })
        {
            return;
        }

        // Each option's Tag is its ThemePreference value. The choice is
        // pending: the theme is applied when the settings are saved.
        Pending.ThemePreference = (ThemePreference)int.Parse(tag);
    }

    // --------------------------------------------------------------------
    // The transaction's footer
    // --------------------------------------------------------------------

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var result = _apply(_edit);
        if (result.Outcome == SettingsApplyOutcome.Applied)
        {
            // Everything is active and persisted: the window has done its
            // job.
            Close();
            return;
        }

        // Every other outcome keeps the window open with the pending
        // change, so the user can correct it or try to save it again (a
        // conflict also brought in the values of the changed file).
        ShowState();
        ShowNotice(result.Message);
    }

    // Cancel — like Esc and closing the window with the X — discards the
    // pending change: no setting is modified and no registration is touched.
    private void CancelButton_Click(object sender, RoutedEventArgs e)
        => Close();

    /// <summary>
    /// Esc cancels the window, like "Cancelar". A key press that a control
    /// already handled never gets here — the recording targets handle every
    /// key in PreviewKeyDown, so the Esc that cancels a recording only ends
    /// the recording — and no Esc closes the window while a recording is in
    /// progress. Enter has no window-wide meaning on purpose: an Enter must
    /// never save every pending change by accident.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (!e.Handled && CancelWithEscape(e.Key))
        {
            e.Handled = true;
        }
    }

    /// <summary>Closes the window (a cancel) for an Esc outside a recording.</summary>
    internal bool CancelWithEscape(Key key)
    {
        if (key != Key.Escape || _recording)
        {
            return false;
        }

        Close();
        return true;
    }

    // --------------------------------------------------------------------
    // State display and recording
    // --------------------------------------------------------------------

    /// <summary>
    /// Refreshes every control from the pending settings and the
    /// application's operational state (the active capture hotkey, the
    /// direct slots that are registered right now). Called after any
    /// user change and after a rejected save; the controls set from here
    /// never trigger handlers (the "only when different" guards and
    /// <c>_initializing</c>), so the display and the user's edits cannot
    /// feed back into each other.
    /// </summary>
    private void ShowState()
    {
        var app = App;
        var saved = SavedSettings();

        // Capture hotkey: the pending combination, with notes about the
        // operational state (a saved combination that could not be
        // registered) and about the pending change itself.
        var pendingCapture = Pending.CaptureHotkey;
        CurrentHotkeyText.Text = pendingCapture.DisplayString;

        // Nothing to restore while the pending hotkey is the default.
        ResetButton.IsEnabled = !pendingCapture.Equals(HotkeySetting.Default);

        // The registration note comes from the application's shortcut
        // status, the source the main window and the tray also read: in
        // direct mode (committed or pending here) the hotkey is off by
        // design, which is not reported as a failure.
        var notes = new List<string>();
        if (app?.Shortcuts.CaptureNote(Pending.DirectModeEnabled) is { } registrationNote)
        {
            notes.Add(registrationNote);
        }

        if (!pendingCapture.Equals(saved.CaptureHotkey))
        {
            notes.Add("O novo atalho será aplicado ao salvar as configurações.");
        }

        CurrentNote.Text = string.Join("\n", notes);
        CurrentNote.Visibility = notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        // Back to the normal display (also exits a recording in progress).
        SetRecording(false);
        CurrentPanel.Visibility = Visibility.Visible;
        RecordingPanel.Visibility = Visibility.Collapsed;
        DirectSlotsPanel.Visibility = Visibility.Visible;
        DirectRecordingPanel.Visibility = Visibility.Collapsed;

        // Direct mode.
        if (DirectModeToggle.IsChecked != Pending.DirectModeEnabled)
        {
            DirectModeToggle.IsChecked = Pending.DirectModeEnabled;
        }

        // While the mode is off its shortcuts and save policy take no
        // space: the section keeps only its header, the switch and the
        // explanation of what the mode does.
        DirectContent.Visibility = Pending.DirectModeEnabled ? Visibility.Visible : Visibility.Collapsed;

        // The dynamic state of the direct mode: what the pending
        // configuration contains and which registrations are live, so the
        // user sees what is configured and what is missing (the per-slot
        // notes carry the individual registration failures). Hidden while
        // the mode is off.
        var status = DirectModeStatus.Message(
            Pending.DirectModeEnabled,
            PendingDirectSlots(),
            slot => app?.DirectSlotOperationalState(slot).Registered ?? false);
        DirectModeStateText.Text = status ?? string.Empty;
        DirectModeStateText.Visibility =
            Pending.DirectModeEnabled ? Visibility.Visible : Visibility.Collapsed;

        ShowSlot(HotkeySlots.DirectCopyImage, DirectCopyImageText, DirectCopyImageClearButton, DirectCopyImageNote);
        ShowSlot(HotkeySlots.DirectCopyText, DirectCopyTextText, DirectCopyTextClearButton, DirectCopyTextNote);
        ShowSlot(HotkeySlots.DirectSaveImage, DirectSaveImageText, DirectSaveImageClearButton, DirectSaveImageNote);

        // The folder row is shown (and required) only with the automatic
        // policy.
        var automatic = Pending.DirectSavePolicy == ImageSavePolicy.Automatic;
        CheckOption(automatic ? PolicyAutomaticOption : PolicyManualOption);
        DirectFolderPanel.Visibility = automatic ? Visibility.Visible : Visibility.Collapsed;
        ShowFolder(Pending.DirectSaveFolder);

        CheckOption(Pending.ThemePreference switch
        {
            ThemePreference.Light => ThemeLightOption,
            ThemePreference.Dark => ThemeDarkOption,
            _ => ThemeSystemOption
        });

        ShowStartWithWindows(app, saved);
    }

    /// <summary>
    /// The pending "start with Windows" preference, with what Windows really
    /// has when it differs from the saved preference: the toggle shows the
    /// edit, the note the real state.
    /// </summary>
    private void ShowStartWithWindows(App? app, AppSettings saved)
    {
        if (StartWithWindowsToggle.IsChecked != Pending.StartWithWindowsEnabled)
        {
            StartWithWindowsToggle.IsChecked = Pending.StartWithWindowsEnabled;
        }

        // Null without the running application (the test host).
        var state = app?.StartWithWindowsState;
        StartWithWindowsToggle.IsEnabled = state != StartupRegistrationState.Unavailable;

        var notes = new List<string>();
        if (state is { } real && StartWithWindows.Note(saved.StartWithWindowsEnabled, real) is { } note)
        {
            notes.Add(note);
        }

        if (Pending.StartWithWindowsEnabled != saved.StartWithWindowsEnabled)
        {
            notes.Add("A alteração é aplicada ao salvar as configurações.");
        }

        StartWithWindowsNote.Text = string.Join("\n", notes);
        StartWithWindowsNote.Visibility = notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void StartWithWindowsToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_initializing)
        {
            return;
        }

        // Pending, like every other edit: Windows is changed only by Save.
        Pending.StartWithWindowsEnabled = StartWithWindowsToggle.IsChecked == true;
        ShowStartWithWindows(App, SavedSettings());
    }

    /// <summary>
    /// Shows one direct slot: its pending combination (or "not
    /// configured"), the clear action (only when something is configured)
    /// and a note when the mode is enabled and the slot is configured but
    /// its combination is not registered right now (another application
    /// owns it).
    /// </summary>
    private void ShowSlot(int slot, TextBlock display, Button clearButton, TextBlock note)
    {
        var combination = Pending.DirectSlot(slot);
        display.Text = combination?.DisplayString ?? "Não configurado";
        display.Foreground = combination is null
            ? (System.Windows.Media.Brush)FindResource("TextMutedBrush")
            : (System.Windows.Media.Brush)FindResource("TextPrimaryBrush");
        clearButton.IsEnabled = combination is not null;

        // The warning reflects the running application's state — the
        // committed settings and the registration the OS holds right now
        // — not the pending edit: a not-yet-saved combination cannot have
        // failed to register, and a slot that registered successfully must
        // not keep showing a previous failure.
        var app = App;
        var saved = SavedSettings();
        var registered = app?.DirectSlotOperationalState(slot).Registered ?? false;
        if (DirectModeStatus.SlotWarningVisible(
            saved.DirectModeEnabled, saved.DirectSlot(slot), registered))
        {
            note.Text = "Não foi possível ativar; outro aplicativo pode estar usando esta combinação.";
            note.Visibility = Visibility.Visible;
        }
        else
        {
            note.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// Brings the direct mode's shortcuts forward — called when the window is
    /// opened to configure them (the first-run outcome, the tray): the section
    /// is scrolled into view and the focus waits on the first shortcut's
    /// "Alterar" (or on the switch while the mode is off in this window).
    /// The focus is set as the window's logical focus, which Windows turns
    /// into the keyboard focus when the window is activated. Nothing is
    /// edited: the pending change stays exactly as it was.
    /// </summary>
    internal void ShowDirectShortcuts()
    {
        var target = Pending.DirectModeEnabled
            ? (IInputElement)DirectCopyImageChangeButton
            : DirectModeToggle;
        FocusManager.SetFocusedElement(this, target);
        target.Focus();

        if (IsLoaded)
        {
            DirectModeCard.BringIntoView();
        }
        else
        {
            RoutedEventHandler? reveal = null;
            reveal = (_, _) =>
            {
                Loaded -= reveal;
                DirectModeCard.BringIntoView();
            };
            Loaded += reveal;
        }
    }

    /// <summary>
    /// Checks one option of a group (the group unchecks the others) only
    /// when it is not checked yet, so the display never echoes a change.
    /// </summary>
    private static void CheckOption(System.Windows.Controls.RadioButton option)
    {
        if (option.IsChecked != true)
        {
            option.IsChecked = true;
        }
    }

    /// <summary>The automatic save folder, or a muted placeholder when none was chosen.</summary>
    private void ShowFolder(string folder)
    {
        var chosen = !string.IsNullOrWhiteSpace(folder);
        DirectSaveFolderText.Text = chosen ? folder : "Nenhuma pasta escolhida";
        DirectSaveFolderText.ToolTip = chosen ? folder : null;
        DirectSaveFolderText.SetResourceReference(
            TextBlock.ForegroundProperty, chosen ? "TextPrimaryBrush" : "TextMutedBrush");
    }

    /// <summary>The pending direct-slot configuration, as the status message consumes it.</summary>
    private static Dictionary<int, HotkeySetting?> PendingSlotsOf(AppSettings settings)
        => new()
        {
            [HotkeySlots.DirectCopyImage] = settings.DirectSlot(HotkeySlots.DirectCopyImage),
            [HotkeySlots.DirectCopyText] = settings.DirectSlot(HotkeySlots.DirectCopyText),
            [HotkeySlots.DirectSaveImage] = settings.DirectSlot(HotkeySlots.DirectSaveImage)
        };

    /// <summary>The pending direct-slot configuration of this window.</summary>
    private Dictionary<int, HotkeySetting?> PendingDirectSlots() => PendingSlotsOf(Pending);

    /// <summary>The slot id a tagged button carries (its XAML Tag).</summary>
    private static int? SlotOf(object? sender)
        => sender is FrameworkElement { Tag: string tag }
           && int.TryParse(tag, out var slot)
           ? slot
           : null;

    /// <summary>The human-readable name of a direct slot, for the recording prompt.</summary>
    private static string SlotLabel(int slot)
        => slot == HotkeySlots.Capture
            ? "captura"
            : DirectModeStatus.SlotName(slot);

    /// <summary>
    /// Starts recording a new combination for <paramref name="slot"/>:
    /// the matching dashed target receives the keyboard focus and the
    /// next valid key press is recorded (Esc cancels). The capture slot
    /// uses the capture pane's target; the direct slots share the direct
    /// pane's target.
    /// </summary>
    internal void StartRecording(int slot)
    {
        _recordingSlot = slot;
        SetRecording(true);

        if (slot == HotkeySlots.Capture)
        {
            RecordingError.Text = string.Empty;
            RecordingError.Visibility = Visibility.Collapsed;

            CurrentPanel.Visibility = Visibility.Collapsed;
            RecordingPanel.Visibility = Visibility.Visible;

            KeyCaptureTarget.Focus();
        }
        else
        {
            RecordingDirectError.Text = string.Empty;
            RecordingDirectError.Visibility = Visibility.Collapsed;

            RecordingDirectText.Text =
                $"Pressione a combinação de teclas do novo atalho de {SlotLabel(slot)}.";

            DirectSlotsPanel.Visibility = Visibility.Collapsed;
            DirectRecordingPanel.Visibility = Visibility.Visible;

            KeyCaptureTargetDirect.Focus();
        }
    }

    /// <summary>
    /// Handles a key press while recording a new combination. The
    /// interpretation (key/system key/modifier state → decision) lives in
    /// <see cref="HotkeyInput"/> so it is testable without a window; this
    /// handler only applies the decision to the window's states. The
    /// recorded combination is stored in the slot that started the
    /// recording — as a pending change, like every other edit.
    /// </summary>
    private void RecordingTarget_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        Record(e.Key, e.SystemKey, Keyboard.Modifiers);
    }

    // The hotkeys are suspended exactly while the target receives the keys:
    // the user may leave it (or the window) in the middle of a recording.
    private void RecordingTarget_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        => SetRecording(true);

    private void RecordingTarget_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        => SetRecording(false);

    private void SetRecording(bool recording)
    {
        if (_recording != recording)
        {
            _recording = recording;
            _recordingChanged(recording);
        }
    }

    /// <summary>
    /// Applies a key press to the recording. Any valid combination is
    /// accepted as a pending change, including one another action already
    /// has: whether the combinations can coexist is decided on save.
    /// </summary>
    internal void Record(Key key, Key systemKey, ModifierKeys modifiers)
    {
        switch (HotkeyInput.Interpret(key, systemKey, modifiers, out var candidate))
        {
            case HotkeyInput.Interpretation.Waiting:
                break;

            case HotkeyInput.Interpretation.Canceled:
                ShowState();
                break;

            case HotkeyInput.Interpretation.Invalid:
                ShowRecordingError();
                break;

            case HotkeyInput.Interpretation.Recorded:
                // Interpret only reports Recorded with a valid candidate.
                if (candidate is not { } recorded)
                {
                    break;
                }

                if (_recordingSlot == HotkeySlots.Capture)
                {
                    Pending.CaptureHotkey = recorded;
                }
                else
                {
                    Pending.SetDirectSlot(_recordingSlot, recorded);
                }

                ShowState();
                break;
        }
    }

    private void ShowRecordingError()
    {
        var message =
            "Combinação inválida. Use Ctrl, Alt ou Windows com uma letra, um número ou uma tecla F.";

        if (_recordingSlot != HotkeySlots.Capture)
        {
            RecordingDirectError.Text = message;
            RecordingDirectError.Visibility = Visibility.Visible;
            KeyCaptureTargetDirect.Focus();
        }
        else
        {
            RecordingError.Text = message;
            RecordingError.Visibility = Visibility.Visible;
            KeyCaptureTarget.Focus();
        }
    }
}
