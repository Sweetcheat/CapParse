using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using CapParse.Configuration;
using CapParse.Themes;
using Button = System.Windows.Controls.Button;
using RadioButton = System.Windows.Controls.RadioButton;
using TextBlock = System.Windows.Controls.TextBlock;

namespace CapParse.Tests;

// The settings window's layout and interaction (beta.6 M-UX2): the footer
// stays outside the scrolling sections, the switches write their state, the
// direct mode's options take no space while it is off, Esc cancels (but
// never in the middle of a recording), the option buttons edit only the
// pending change, every action has its own accessible name, and the content
// fits the work area of a 1080p screen at 125% in both themes.
//
// Built on an STA thread with the shared test Application; shares the
// WpfApp collection with the other classes that touch its resources.
[Collection("WpfApp")]
public class SettingsWindowLayoutTests
{
    // 1080p at 125%: 864 DIP minus a 48 DIP taskbar is a 756 DIP work area;
    // the window's caption and frame take about 39 DIP of it.
    private const double ContentBudgetAt125Percent = 756 - 39;

    [Fact]
    public void Footer_IsOutsideTheScrollingSections_AndTheWindowIsCappedByTheWorkArea()
        => WithWindow(new AppSettings(), (window, _, _) =>
        {
            var scroller = Find<ScrollViewer>(window, "ContentScroller");

            foreach (var name in new[] { "SaveButton", "CancelButton", "SettingsNoticeText" })
            {
                Assert.False(IsInside(Find<FrameworkElement>(window, name), scroller),
                    $"{name} must not scroll with the sections");
            }

            Assert.True(IsInside(Find<FrameworkElement>(window, "DirectModeToggle"), scroller));
            Assert.Equal(SystemParameters.WorkArea.Height, window.MaxHeight);
        });

    [Theory]
    [InlineData("DirectModeToggle")]
    [InlineData("StartWithWindowsToggle")]
    public void Switch_WritesItsState(string name)
        => WithWindow(new AppSettings(), (window, _, _) =>
        {
            var toggle = Find<ToggleButton>(window, name);
            toggle.ApplyTemplate();
            var state = (TextBlock)toggle.Template.FindName("StateText", toggle);

            Assert.Equal("Desativado", state.Text);
            toggle.IsChecked = true;
            Assert.Equal("Ativado", state.Text);
            toggle.IsChecked = false;
            Assert.Equal("Desativado", state.Text);
        });

    [Fact]
    public void DirectMode_TakesNoSpaceWhileOff_AndExpandsWhenTurnedOn()
        => WithWindow(new AppSettings(), (window, edit, _) =>
        {
            var content = Find<FrameworkElement>(window, "DirectContent");
            var toggle = Find<ToggleButton>(window, "DirectModeToggle");
            Assert.Equal(Visibility.Collapsed, content.Visibility);

            toggle.IsChecked = true;
            Assert.Equal(Visibility.Visible, content.Visibility);
            Assert.True(edit.Pending.DirectModeEnabled);

            toggle.IsChecked = false;
            Assert.Equal(Visibility.Collapsed, content.Visibility);
            Assert.False(edit.Pending.DirectModeEnabled);
        });

    [Fact]
    public void Escape_CancelsTheWindow_WithoutApplyingThePendingChange()
        => WithWindow(new AppSettings(), (window, edit, applied) =>
        {
            var closed = false;
            window.Closed += (_, _) => closed = true;
            Find<RadioButton>(window, "ThemeDarkOption").IsChecked = true;

            Assert.True(window.CancelWithEscape(Key.Escape));

            Assert.True(closed);
            Assert.Equal(0, applied());
        });

    [Fact]
    public void OtherKeys_DoNotCloseTheWindow_AndEnterNeverSaves()
        => WithWindow(new AppSettings(), (window, _, applied) =>
        {
            var closed = false;
            window.Closed += (_, _) => closed = true;

            Assert.False(window.CancelWithEscape(Key.Enter));
            Assert.False(window.CancelWithEscape(Key.Space));

            Assert.False(closed);
            Assert.Equal(0, applied());
        });

    [Fact]
    public void Escape_DuringARecording_OnlyEndsTheRecording()
        => WithWindow(new AppSettings(), (window, _, applied) =>
        {
            var closed = false;
            window.Closed += (_, _) => closed = true;
            window.StartRecording(HotkeySlots.Capture);
            Assert.Equal(Visibility.Visible, Find<FrameworkElement>(window, "RecordingPanel").Visibility);

            // While the recording is in progress no Esc closes the window;
            // the recording target receives the Esc and cancels the
            // recording itself (the key press is handled there).
            Assert.False(window.CancelWithEscape(Key.Escape));
            window.Record(Key.Escape, Key.None, ModifierKeys.None);

            Assert.False(closed);
            Assert.Equal(Visibility.Collapsed, Find<FrameworkElement>(window, "RecordingPanel").Visibility);

            // The next Esc cancels the window.
            Assert.True(window.CancelWithEscape(Key.Escape));
            Assert.True(closed);
            Assert.Equal(0, applied());
        });

    [Fact]
    public void ShowDirectShortcuts_WaitsOnTheFirstShortcut_AndCancellingAppliesNothing()
        => WithWindow(new AppSettings { DirectModeEnabled = true }, (window, edit, applied) =>
        {
            window.ShowDirectShortcuts();

            Assert.Same(
                Find<Button>(window, "DirectCopyImageChangeButton"),
                FocusManager.GetFocusedElement(window));
            Assert.Equal(Visibility.Visible, Find<FrameworkElement>(window, "DirectContent").Visibility);

            // Opening at the shortcuts edits nothing; cancelling applies nothing.
            Assert.True(edit.Pending.DirectModeEnabled);
            Assert.Null(edit.Pending.DirectCopyImageHotkey);
            Assert.True(window.CancelWithEscape(Key.Escape));
            Assert.Equal(0, applied());
        });

    [Fact]
    public void ShowDirectShortcuts_WithTheModeOffInTheWindow_WaitsOnTheSwitch()
        => WithWindow(new AppSettings(), (window, edit, _) =>
        {
            window.ShowDirectShortcuts();

            Assert.Same(Find<ToggleButton>(window, "DirectModeToggle"), FocusManager.GetFocusedElement(window));
            Assert.False(edit.Pending.DirectModeEnabled);
        });

    [Fact]
    public void Options_EditOnlyThePendingChange()
        => WithWindow(new AppSettings { DirectModeEnabled = true }, (window, edit, applied) =>
        {
            Assert.True(Find<RadioButton>(window, "ThemeSystemOption").IsChecked);
            Assert.True(Find<RadioButton>(window, "PolicyManualOption").IsChecked);
            Assert.Equal(Visibility.Collapsed, Find<FrameworkElement>(window, "DirectFolderPanel").Visibility);

            Find<RadioButton>(window, "ThemeDarkOption").IsChecked = true;
            Find<RadioButton>(window, "PolicyAutomaticOption").IsChecked = true;

            Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);
            Assert.Equal(ImageSavePolicy.Automatic, edit.Pending.DirectSavePolicy);
            Assert.Equal(Visibility.Visible, Find<FrameworkElement>(window, "DirectFolderPanel").Visibility);
            Assert.Equal("Nenhuma pasta escolhida", Find<TextBlock>(window, "DirectSaveFolderText").Text);
            Assert.False(Find<RadioButton>(window, "ThemeSystemOption").IsChecked);
            Assert.False(Find<RadioButton>(window, "PolicyManualOption").IsChecked);

            Find<RadioButton>(window, "PolicyManualOption").IsChecked = true;
            Assert.Equal(ImageSavePolicy.Manual, edit.Pending.DirectSavePolicy);
            Assert.Equal(Visibility.Collapsed, Find<FrameworkElement>(window, "DirectFolderPanel").Visibility);
            Assert.Equal(0, applied());
        });

    [Fact]
    public void Window_ShowsTheSavedValues()
        => WithWindow(
            new AppSettings
            {
                DirectModeEnabled = true,
                DirectSavePolicy = ImageSavePolicy.Automatic,
                DirectSaveFolder = @"C:\Capturas",
                ThemePreference = ThemePreference.Light,
                StartWithWindowsEnabled = true
            },
            (window, edit, _) =>
            {
                Assert.True(Find<ToggleButton>(window, "DirectModeToggle").IsChecked);
                Assert.True(Find<ToggleButton>(window, "StartWithWindowsToggle").IsChecked);
                Assert.Equal(Visibility.Visible, Find<FrameworkElement>(window, "DirectContent").Visibility);
                Assert.True(Find<RadioButton>(window, "PolicyAutomaticOption").IsChecked);
                Assert.True(Find<RadioButton>(window, "ThemeLightOption").IsChecked);
                Assert.Equal(@"C:\Capturas", Find<TextBlock>(window, "DirectSaveFolderText").Text);

                // Showing the values is not an edit.
                Assert.Equal(ImageSavePolicy.Automatic, edit.Pending.DirectSavePolicy);
                Assert.Equal(ThemePreference.Light, edit.Pending.ThemePreference);
                Assert.Equal(@"C:\Capturas", edit.Pending.DirectSaveFolder);
            });

    [Fact]
    public void Reset_NamesTheDefault_AndIsOnlyEnabledWhenItChangesSomething()
        => WithWindow(new AppSettings { CaptureHotkey = new HotkeySetting(3, 0x51) }, (window, edit, _) =>
        {
            var reset = Find<Button>(window, "ResetButton");
            Assert.Equal($"Restaurar padrão ({HotkeySetting.Default.DisplayString})", reset.Content);
            Assert.True(reset.IsEnabled);

            reset.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

            Assert.Equal(HotkeySetting.Default, edit.Pending.CaptureHotkey);
            Assert.False(reset.IsEnabled);
        });

    [Fact]
    public void EveryAction_HasItsOwnAccessibleName()
        => WithWindow(new AppSettings { DirectModeEnabled = true }, (window, _, _) =>
        {
            var names = Descendants(window)
                .OfType<ButtonBase>()
                .Select(control => AutomationProperties.GetName(control) is { Length: > 0 } name
                    ? name
                    : control.Content as string)
                .ToList();

            Assert.All(names, name => Assert.False(string.IsNullOrWhiteSpace(name)));
            Assert.Equal(names.Count, names.Distinct().Count());
            Assert.True(names.Count >= 16, $"expected every action, found {names.Count}");
        });

    [Theory]
    [InlineData(ResolvedTheme.Light)]
    [InlineData(ResolvedTheme.Dark)]
    public void Content_FitsA1080pScreenAt125Percent(ResolvedTheme theme)
    {
        // The default state, and the tallest ordinary state: the direct
        // mode on, the automatic policy with its folder, one shortcut set
        // (whose "could not be activated" note shows without the running
        // application) and the start-with-Windows switch on.
        var tallest = new AppSettings
        {
            DirectModeEnabled = true,
            DirectSavePolicy = ImageSavePolicy.Automatic,
            DirectSaveFolder = @"C:\Users\usuario\Pictures\Capturas do CapParse",
            DirectCopyTextHotkey = new HotkeySetting(3, 0x54),
            StartWithWindowsEnabled = true
        };

        WithWindow(new AppSettings(), (window, _, _) =>
            Assert.InRange(ContentHeight(window), 1, 560), theme);
        WithWindow(tallest, (window, _, _) =>
            Assert.InRange(ContentHeight(window), 1, ContentBudgetAt125Percent), theme);
    }

    // ------------------------------------------------------------------

    private static double ContentHeight(Window window)
    {
        // Measured with an unbounded height, so the scrolling sections
        // report their full height (the window itself is never shown).
        var content = (FrameworkElement)window.Content;
        content.Measure(new Size(window.Width - 16, double.PositiveInfinity));
        return content.DesiredSize.Height;
    }

    private static T Find<T>(Window window, string name) where T : class
        => window.FindName(name) as T ?? throw new InvalidOperationException($"{name} not found");

    private static bool IsInside(DependencyObject element, DependencyObject container)
    {
        for (var current = element; current is not null; current = LogicalTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, container))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

    private static void WithWindow(
        AppSettings settings,
        Action<SettingsWindow, SettingsEdit, Func<int>> test,
        ResolvedTheme theme = ResolvedTheme.Light)
        => FirstRunWindowTests.RunOnStaThread(() =>
        {
            TestApplication.Ensure();
            TestApplication.RemoveThemeDictionaries();
            try
            {
                var preference = theme == ResolvedTheme.Light ? ThemePreference.Light : ThemePreference.Dark;
                new ThemeService(new ThemeResolver(() => theme)).Apply(preference);

                var applied = 0;
                var edit = new SettingsEdit(settings);
                var window = new SettingsWindow(
                    edit,
                    _ =>
                    {
                        applied++;
                        return new SettingsApplyResult(SettingsApplyOutcome.Applied, null);
                    },
                    _ => { });
                test(window, edit, () => applied);
                window.Close();
            }
            finally
            {
                TestApplication.RemoveThemeDictionaries();
            }
        });
}
