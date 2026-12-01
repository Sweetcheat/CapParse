using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using CapParse.Configuration;
using CapParse.Platform;
using CapParse.Themes;
using Button = System.Windows.Controls.Button;
using ListBox = System.Windows.Controls.ListBox;

namespace CapParse.Tests;

// Recording a combination is independent of every other one: the hotkeys
// are out of the way while it is recorded, and whether the combinations can
// coexist is decided on save.
public class HotkeyRecordingTests
{
    private readonly List<string> _log = new();
    private readonly Queue<Action> _later = new();
    private bool _held;

    private HotkeyRecording New()
        => new(() => _log.Add("suspend"), () => _log.Add("resume"), () => _held, _later.Enqueue);

    [Fact]
    public void Begin_SuspendsOnce_End_Resumes()
    {
        var recording = New();
        recording.Begin();
        recording.Begin();
        Assert.Equal(new[] { "suspend" }, _log);

        recording.End();
        recording.End();
        recording.EndNow();
        Assert.Equal(new[] { "suspend", "resume" }, _log);
    }

    [Fact]
    public void End_WithAKeyHeld_WaitsForItsRelease()
    {
        // Otherwise the keyboard's auto-repeat fires what was just recorded.
        var recording = New();
        recording.Begin();
        _held = true;
        recording.End();
        _later.Dequeue()();
        Assert.Equal(new[] { "suspend" }, _log);

        _held = false;
        _later.Dequeue()();
        Assert.Equal(new[] { "suspend", "resume" }, _log);
        Assert.Empty(_later);
    }

    [Fact]
    public void ANewRecording_DuringTheWait_StaysSuspended()
    {
        var recording = New();
        recording.Begin();
        _held = true;
        recording.End();
        recording.Begin();
        _held = false;
        _later.Dequeue()();
        Assert.Equal(new[] { "suspend" }, _log);

        recording.End();
        Assert.Equal(new[] { "suspend", "resume" }, _log);
    }

    [Fact]
    public void EndNow_DoesNotWait_AndTheOldWaitDoesNothing()
    {
        var recording = New();
        recording.Begin();
        _held = true;
        recording.End();
        recording.EndNow();
        _held = false;
        _later.Dequeue()();
        Assert.Equal(new[] { "suspend", "resume" }, _log);
    }
}

// The exchange of combinations between slots, with the rule Windows applies:
// a combination has one owner at a time.
public class DirectHotkeyExchangeTests
{
    private static readonly HotkeySetting A = new(2, 65);
    private static readonly HotkeySetting B = new(2, 66);
    private static readonly HotkeySetting C = new(2, 67);

    private readonly Dictionary<int, HotkeySetting> _owned = new();
    private readonly HashSet<HotkeySetting> _external = new();

    private bool Register(int slot, HotkeySetting combination)
    {
        // Like GlobalHotkey: a failed replacement keeps the previous one.
        if (_external.Contains(combination) || _owned.Any(o => o.Key != slot && o.Value.Equals(combination)))
        {
            return false;
        }

        _owned[slot] = combination;
        return true;
    }

    private void Unregister(int slot) => _owned.Remove(slot);

    private static AppSettings Direct(HotkeySetting? image, HotkeySetting? text, HotkeySetting? save) => new()
    {
        DirectModeEnabled = true,
        DirectCopyImageHotkey = image,
        DirectCopyTextHotkey = text,
        DirectSaveImageHotkey = save
    };

    private DirectHotkeyState Seed(AppSettings settings)
    {
        var state = new DirectHotkeyState();
        foreach (var slot in HotkeySlots.Direct)
        {
            if (settings.DirectSlot(slot) is { } combination)
            {
                _owned[slot] = combination;
                state[slot] = new DirectSlotState(true, combination);
            }
        }

        return state;
    }

    private DirectApplyResult Apply(AppSettings desired, DirectHotkeyState before)
    {
        DirectHotkeyApplier.Release(desired, before, Unregister);
        return DirectHotkeyApplier.Apply(desired, before, Register, Unregister);
    }

    [Fact]
    public void ExchangingCombinations_IsApplied()
    {
        var before = Seed(Direct(A, B, C));

        Assert.True(Apply(Direct(B, C, A), before).Succeeded);
        Assert.Equal(B, _owned[HotkeySlots.DirectCopyImage]);
        Assert.Equal(C, _owned[HotkeySlots.DirectCopyText]);
        Assert.Equal(A, _owned[HotkeySlots.DirectSaveImage]);
    }

    [Fact]
    public void AFailedExchange_IsFullyRolledBack()
    {
        var before = Seed(Direct(A, B, null));
        var taken = new HotkeySetting(2, 68);
        _external.Add(taken);

        var result = Apply(Direct(B, A, taken), before);
        Assert.False(result.Succeeded);
        Assert.Equal(taken.DisplayString, result.FailureMessage);

        DirectHotkeyApplier.Restore(before, Register, Unregister);
        Assert.Equal(A, _owned[HotkeySlots.DirectCopyImage]);
        Assert.Equal(B, _owned[HotkeySlots.DirectCopyText]);
        Assert.Equal(2, _owned.Count);
    }
}

// Suspending the real registrations, on the real delivery pipeline
// (see GlobalHotkeyStaleMessageTests).
[Collection("Win32Hotkeys")]
public class GlobalHotkeySuspensionTests
{
    private const GlobalHotkey.Modifier CtrlAlt = GlobalHotkey.Modifier.Control | GlobalHotkey.Modifier.Alt;
    private const uint F16 = 0x7F;
    private const uint F17 = 0x80;

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static void Press(GlobalHotkey hotkey, int id)
    {
        Assert.True(PostMessage(hotkey.WindowHandle, 0x0312, (IntPtr)id, IntPtr.Zero));
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.Background, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    [Fact]
    public void Suspend_GivesTheCombinationBackToWindows_AndResumeTakesItAgain()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            using var hotkey = new GlobalHotkey();
            var fired = 0;
            Assert.True(hotkey.Register(1, CtrlAlt, F16, () => fired++));

            hotkey.Suspend();
            Assert.True(hotkey.IsRegistered(1));
            Press(hotkey, 1);
            Assert.Equal(0, fired);
            using (var other = new GlobalHotkey())
            {
                Assert.True(other.Register(1, CtrlAlt, F16, () => { }));
            }

            Assert.Empty(hotkey.Resume());
            Press(hotkey, 1);
            Assert.Equal(1, fired);
            using (var other = new GlobalHotkey())
            {
                Assert.False(other.Register(1, CtrlAlt, F16, () => { }));
            }
        });
    }

    [Fact]
    public void Resume_ReportsWhatWasTakenMeanwhile_AndKeepsTheRest()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            using var hotkey = new GlobalHotkey();
            using var other = new GlobalHotkey();
            Assert.True(hotkey.Register(1, CtrlAlt, F16, () => { }));
            Assert.True(hotkey.Register(2, CtrlAlt, F17, () => { }));

            hotkey.Suspend();
            Assert.True(other.Register(1, CtrlAlt, F17, () => { }));

            Assert.Equal(new[] { 2 }, hotkey.Resume());
            Assert.True(hotkey.IsRegistered(1));
            Assert.False(hotkey.IsRegistered(2));
            Assert.Empty(hotkey.Resume());
        });
    }

    [Fact]
    public void Unregister_WhileSuspended_IsNotBroughtBack()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            using var hotkey = new GlobalHotkey();
            Assert.True(hotkey.Register(1, CtrlAlt, F16, () => { }));
            hotkey.Suspend();
            hotkey.Unregister(1);
            Assert.Empty(hotkey.Resume());

            using var other = new GlobalHotkey();
            Assert.True(other.Register(1, CtrlAlt, F16, () => { }));
        });
    }
}

// The whole edit in the real window: record, show, refuse on save, keep,
// cancel, save. The settings file is a temporary one.
[Collection("WpfApp")]
public class SettingsWindowRecordingTests
{
    private const string Json =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 6, \"Key\": 88 }, \"FirstRunPresented\": true, "
        + "\"ThemePreference\": \"dark\", \"DirectModeEnabled\": true, "
        + "\"DirectCopyImageHotkey\": { \"Modifiers\": 3, \"Key\": 55 }, "
        + "\"DirectCopyTextHotkey\": { \"Modifiers\": 3, \"Key\": 56 }, "
        + "\"DirectSaveImageHotkey\": { \"Modifiers\": 3, \"Key\": 57 } }";

    private sealed class Fixture
    {
        public required SettingsTestDirectory Directory { get; init; }
        public required byte[] Original { get; init; }
        public required SettingsSession Session { get; init; }
        public required SettingsEdit Edit { get; init; }
        public required SettingsWindow Window { get; init; }
        public required List<bool> Recording { get; init; }
        public bool Closed { get; set; }

        public T Find<T>(string name) where T : class => Assert.IsType<T>(Window.FindName(name));

        public void Click(string name)
            => Find<Button>(name).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        // The "Alterar" buttons of the slots carry the slot in their tag.
        public void Change(int slot)
            => Window.StartRecording(slot);

        public void Press(Key key, ModifierKeys modifiers = ModifierKeys.Control | ModifierKeys.Alt)
            => Window.Record(key, Key.None, modifiers);

        public string Notice => Find<TextBlock>("SettingsNoticeText").Text;
    }

    private static void WithWindow(Action<Fixture> test)
        => FirstRunWindowTests.RunOnStaThread(() =>
        {
            using var directory = new SettingsTestDirectory();
            var original = directory.Write(Json);
            TestApplication.Ensure();
            TestApplication.RemoveThemeDictionaries();
            try
            {
                new ThemeService(new ThemeResolver(() => ResolvedTheme.Light)).Apply(ThemePreference.Light);
                var session = new SettingsSession(directory.Store(new FaultyFileSystem()));
                var edit = session.BeginEdit();
                var recording = new List<bool>();

                // What the application does on save, without the hotkeys.
                var window = new SettingsWindow(
                    edit,
                    pending => SettingsValidation.FindProblem(pending.Pending, System.IO.Directory.Exists) is { } problem
                        ? new SettingsApplyResult(SettingsApplyOutcome.Rejected, problem)
                        : session.Apply(pending, SettingsSaveKind.Explicit, _ => null),
                    recording.Add);
                var fixture = new Fixture
                {
                    Directory = directory, Original = original, Session = session,
                    Edit = edit, Window = window, Recording = recording
                };
                window.Closed += (_, _) => fixture.Closed = true;
                test(fixture);
                window.Close();
            }
            finally
            {
                TestApplication.RemoveThemeDictionaries();
            }
        });

    [Fact]
    public void ACombinationOfAnotherAction_IsRecorded_AndShownAsPending()
        => WithWindow(f =>
        {
            f.Change(HotkeySlots.DirectCopyText);
            Assert.Equal(new[] { true }, f.Recording);
            Assert.Equal(Visibility.Visible, f.Find<Grid>("DirectRecordingPanel").Visibility);

            f.Press(Key.D7);

            Assert.Equal(new[] { true, false }, f.Recording);
            Assert.Equal(Visibility.Collapsed, f.Find<Grid>("DirectRecordingPanel").Visibility);
            Assert.Equal("Ctrl + Alt + 7", f.Find<TextBlock>("DirectCopyTextText").Text);
            Assert.Equal("Ctrl + Alt + 7", f.Find<TextBlock>("DirectCopyImageText").Text);
            Assert.Equal(string.Empty, f.Notice);
            f.Directory.AssertUntouched(f.Original);
        });

    [Fact]
    public void Saving_ADuplicate_IsRejectedInline_AndEveryPendingChangeStays()
        => WithWindow(f =>
        {
            f.Find<ListBox>("ThemeSelector").SelectedIndex = (int)ThemePreference.Light;
            f.Change(HotkeySlots.DirectCopyText);
            f.Press(Key.D7);

            f.Click("SaveButton");

            Assert.False(f.Closed);
            Assert.StartsWith("Dois atalhos usam a mesma combinação: Ctrl + Alt + 7.", f.Notice);
            Assert.Equal(Visibility.Visible, f.Find<TextBlock>("SettingsNoticeText").Visibility);
            Assert.Equal("Ctrl + Alt + 7", f.Find<TextBlock>("DirectCopyTextText").Text);
            Assert.Equal((int)ThemePreference.Light, f.Find<ListBox>("ThemeSelector").SelectedIndex);
            Assert.Equal(ThemePreference.Dark, f.Session.Settings.ThemePreference);
            f.Directory.AssertUntouched(f.Original);

            // Corrected in the same window.
            f.Change(HotkeySlots.DirectCopyText);
            f.Press(Key.D6);
            f.Click("SaveButton");
            Assert.True(f.Closed);
            var saved = f.Directory.Store().Load().Settings;
            Assert.Equal(new HotkeySetting(3, 0x36), saved.DirectCopyTextHotkey);
            Assert.Equal(ThemePreference.Light, saved.ThemePreference);
        });

    [Fact]
    public void Cancelling_AfterARejection_PersistsNothing()
        => WithWindow(f =>
        {
            f.Find<ListBox>("ThemeSelector").SelectedIndex = (int)ThemePreference.Light;
            f.Change(HotkeySlots.DirectCopyText);
            f.Press(Key.D7);
            f.Click("SaveButton");

            f.Click("CancelButton");

            Assert.True(f.Closed);
            Assert.Equal(ThemePreference.Dark, f.Session.Settings.ThemePreference);
            Assert.Equal(new HotkeySetting(3, 56), f.Session.Settings.DirectCopyTextHotkey);
            f.Directory.AssertUntouched(f.Original);
        });

    [Fact]
    public void Exchanging_TwoCombinations_PassesThroughADuplicate_AndIsSaved()
        => WithWindow(f =>
        {
            f.Change(HotkeySlots.DirectCopyImage);
            f.Press(Key.D8);
            f.Change(HotkeySlots.DirectCopyText);
            f.Press(Key.D7);

            f.Click("SaveButton");

            Assert.True(f.Closed);
            var saved = f.Directory.Store().Load().Settings;
            Assert.Equal(new HotkeySetting(3, 56), saved.DirectCopyImageHotkey);
            Assert.Equal(new HotkeySetting(3, 55), saved.DirectCopyTextHotkey);
        });

    [Fact]
    public void Recording_EndsOnEscape_OnClose_AndOnlyThen()
        => WithWindow(f =>
        {
            f.Change(HotkeySlots.DirectCopyText);
            f.Press(Key.LeftCtrl, ModifierKeys.Control);
            f.Press(Key.Q, ModifierKeys.None);
            Assert.Equal(new[] { true }, f.Recording);
            Assert.Equal(Visibility.Visible, f.Find<TextBlock>("RecordingDirectError").Visibility);

            f.Press(Key.Escape, ModifierKeys.None);
            Assert.Equal(new[] { true, false }, f.Recording);
            Assert.Equal("Ctrl + Alt + 8", f.Find<TextBlock>("DirectCopyTextText").Text);

            f.Click("ChangeButton");
            Assert.Equal(new[] { true, false, true }, f.Recording);
            f.Window.Close();
            Assert.Equal(new[] { true, false, true, false }, f.Recording);
        });

    [Theory]
    [InlineData("KeyCaptureTarget", HotkeySlots.Capture)]
    [InlineData("KeyCaptureTargetDirect", HotkeySlots.DirectCopyText)]
    public void Recording_FollowsTheKeyboardFocusOfItsTarget(string target, int slot)
        => WithWindow(f =>
        {
            void Raise(RoutedEvent routed)
                => f.Find<Grid>(target).RaiseEvent(
                    new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, null) { RoutedEvent = routed });

            f.Change(slot);
            Raise(Keyboard.LostKeyboardFocusEvent);
            Raise(Keyboard.GotKeyboardFocusEvent);
            Assert.Equal(new[] { true, false, true }, f.Recording);
        });
}

// What is refused on save, apart from any window.
public class SettingsValidationTests
{
    private static AppSettings Settings(bool direct) => new()
    {
        CaptureHotkey = new HotkeySetting(3, 55),
        DirectModeEnabled = direct,
        DirectCopyImageHotkey = new HotkeySetting(3, 55),
        DirectCopyTextHotkey = new HotkeySetting(3, 55)
    };

    [Fact]
    public void OnlyTheShortcutsOfTheDestinationMode_AreCompared()
    {
        Assert.Contains("Ctrl + Alt + 7", SettingsValidation.FindProblem(Settings(direct: true), _ => true));
        Assert.Null(SettingsValidation.FindProblem(Settings(direct: false), _ => true));

        var unique = Settings(direct: true);
        unique.DirectCopyTextHotkey = new HotkeySetting(3, 56);
        Assert.Null(SettingsValidation.FindProblem(unique, _ => true));
    }

    [Theory]
    [InlineData("", true, false)]
    [InlineData("C:\\absent", false, false)]
    [InlineData("C:\\there", true, true)]
    public void TheAutomaticPolicy_NeedsAnExistingFolder(string folder, bool exists, bool accepted)
        => Assert.Equal(accepted, SettingsValidation.FindProblem(
            new AppSettings { DirectSavePolicy = ImageSavePolicy.Automatic, DirectSaveFolder = folder },
            _ => exists) is null);
}
