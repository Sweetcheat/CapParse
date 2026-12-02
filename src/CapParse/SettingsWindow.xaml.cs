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

        // The window sizes itself to its content (SizeToContent="Height"),
        // which keeps every pane visible. The ScrollViewer caps that
        // growth at the available desktop area: when the content is taller
        // than the screen, the window stops growing and scrolls instead of
        // extending past the work area (the first-run window's pattern).
        ContentScroller.MaxHeight =
            FirstRunWindow.ContentMaxHeight(SystemParameters.WorkArea.Height);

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

    private void DirectPolicySelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing)
        {
            return;
        }

        Pending.DirectSavePolicy = (ImageSavePolicy)DirectPolicySelector.SelectedIndex;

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

    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing)
        {
            return;
        }

        // The list items are in enum order (System, Light, Dark), so the
        // selected index is the preference. The selection is pending: the
        // theme is applied when the settings are saved.
        Pending.ThemePreference = (ThemePreference)ThemeSelector.SelectedIndex;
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

    // Cancel — and closing the window with the X — discard the pending
    // change: no setting is modified and no registration is touched.
    private void CancelButton_Click(object sender, RoutedEventArgs e)
        => Close();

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

        DirectContent.IsEnabled = Pending.DirectModeEnabled;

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

        if (DirectPolicySelector.SelectedIndex != (int)Pending.DirectSavePolicy)
        {
            DirectPolicySelector.SelectedIndex = (int)Pending.DirectSavePolicy;
        }

        // The folder row is shown (and required) only with the automatic
        // policy.
        var automatic = Pending.DirectSavePolicy == ImageSavePolicy.Automatic;
        DirectFolderPanel.Visibility = automatic ? Visibility.Visible : Visibility.Collapsed;
        if (DirectSaveFolderText.Text != Pending.DirectSaveFolder)
        {
            DirectSaveFolderText.Text = Pending.DirectSaveFolder;
        }

        if (ThemeSelector.SelectedIndex != (int)Pending.ThemePreference)
        {
            ThemeSelector.SelectedIndex = (int)Pending.ThemePreference;
        }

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
            note.Text = "Este atalho não pôde ser registrado; outro aplicativo pode estar usando essa combinação.";
            note.Visibility = Visibility.Visible;
        }
        else
        {
            note.Visibility = Visibility.Collapsed;
        }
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
