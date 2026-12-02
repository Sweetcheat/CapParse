using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CapParse.Configuration;
using CapParse.Themes;
using static CapParse.Tests.WindowsStartupManagerTests;
using Button = System.Windows.Controls.Button;

namespace CapParse.Tests;

// The "Iniciar com o Windows" option in the first-run presentation and in
// the settings window, on the real windows (constructed, never shown).
[Collection("WpfApp")]
public class StartWithWindowsWindowTests
{
    // ------------------------------------------------------------------
    // First run
    // ------------------------------------------------------------------

    [Fact]
    public void FirstRun_OptionIsOffByDefault_AndIndependentOfTheModeChoice()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var window = new FirstRunWindow("x", false, _ => null, false, _ => new StartWithWindowsResult(true, null, null));

            var toggle = Toggle(window);
            Assert.False(toggle.IsChecked == true);
            Assert.True(toggle.IsEnabled);
            Assert.Equal(Visibility.Visible, ((Border)window.FindName("ChoiceCard")).Visibility);
            Assert.Equal(FirstRunModeChoice.Deferred, window.Choice);
        });
    }

    [Fact]
    public void FirstRun_ShowsTheRealState_AndIsDisabledWithoutTheFeature()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var on = new FirstRunWindow("x", false, _ => null, true, _ => throw new InvalidOperationException());
            Assert.True(Toggle(on).IsChecked == true);

            var unavailable = new FirstRunWindow("x", false, _ => null);
            Assert.False(Toggle(unavailable).IsEnabled);
        });
    }

    [Fact]
    public void FirstRun_Toggling_AppliesRightAway_WithoutChoosingAMode()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var requests = new List<bool>();
            var window = new FirstRunWindow("x", false, _ => throw new InvalidOperationException("mode"), false, enabled =>
            {
                requests.Add(enabled);
                return new StartWithWindowsResult(enabled, null, null);
            });
            var closed = false;
            window.Closed += (_, _) => closed = true;

            Toggle(window).IsChecked = true;

            Assert.Equal(new[] { true }, requests);
            Assert.True(Toggle(window).IsChecked == true);
            Assert.Equal(Visibility.Collapsed, Message(window).Visibility);
            Assert.False(closed);
            Assert.Equal(FirstRunModeChoice.Deferred, window.Choice);
        });
    }

    [Fact]
    public void FirstRun_AFailure_MovesTheToggleBack_AndSaysWhy()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var calls = 0;
            var window = new FirstRunWindow("x", false, _ => null, false, _ =>
            {
                calls++;
                return new StartWithWindowsResult(false, null, "Não foi possível adicionar.");
            });

            Toggle(window).IsChecked = true;

            Assert.Equal(1, calls);
            Assert.False(Toggle(window).IsChecked == true);
            Assert.Equal("Não foi possível adicionar.", Message(window).Text);
            Assert.Equal(Visibility.Visible, Message(window).Visibility);
        });
    }

    [Fact]
    public void FirstRun_RealPersistence_ThenTheModeChoice_KeepsBoth()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var session = new SettingsSession(directory.Store());
        Assert.True(session.BeginFirstRun());
        var key = new FakeStartupRegistry();
        var manager = Manager(key);
        SettingsApplyResult Apply(SettingsEdit edit)
            => session.Apply(edit, SettingsSaveKind.Automatic, pending => StartWithWindows.Activate(session.Settings, pending, manager));

        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var window = new FirstRunWindow(
                "x",
                false,
                direct => FirstRunMode.Choose(session, direct, Apply).Message,
                false,
                enabled => StartWithWindows.Choose(session, manager, enabled, Apply));

            Toggle(window).IsChecked = true;
            ((Button)window.FindName("DirectButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });

        var saved = directory.Store().Load().Settings;
        Assert.True(saved.StartWithWindowsEnabled);
        Assert.True(saved.DirectModeEnabled);
        Assert.True(saved.FirstRunPresented);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
    }

    // ------------------------------------------------------------------
    // Settings window
    // ------------------------------------------------------------------

    [Fact]
    public void Settings_ToggleShowsThePendingPreference_AndAChangeIsOnlyPending()
    {
        var applied = 0;
        WithSettings(new SettingsEdit(new AppSettings { StartWithWindowsEnabled = true }), _ =>
        {
            applied++;
            return new SettingsApplyResult(SettingsApplyOutcome.Applied, null);
        }, (window, edit) =>
        {
            var toggle = (ToggleButton)window.FindName("StartWithWindowsToggle");
            Assert.True(toggle.IsChecked == true);

            toggle.IsChecked = false;

            // Without the running application there is no saved state to
            // compare with (the window falls back to the pending values),
            // so only the edit itself is checked here.
            Assert.False(edit.Pending.StartWithWindowsEnabled);
            Assert.Equal(0, applied);
            Assert.True(toggle.IsEnabled);
        });
    }

    [Fact]
    public void Settings_Save_SendsThePreference_AndCancelSendsNothing()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry();
        var manager = Manager(key);
        var session = new SettingsSession(directory.Store());
        SettingsApplyResult Apply(SettingsEdit edit)
            => session.Apply(edit, SettingsSaveKind.Explicit, pending => StartWithWindows.Activate(session.Settings, pending, manager));

        // Cancel: the toggle was moved, nothing reaches the file or Windows.
        WithSettings(session.BeginEdit(), Apply, (window, _) =>
            ((ToggleButton)window.FindName("StartWithWindowsToggle")).IsChecked = true);
        directory.AssertUntouched(original);
        Assert.Empty(key.Values);

        // Save: both are changed.
        WithSettings(session.BeginEdit(), Apply, (window, _) =>
        {
            ((ToggleButton)window.FindName("StartWithWindowsToggle")).IsChecked = true;
            ((Button)window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        });
        Assert.True(directory.Store().Load().Settings.StartWithWindowsEnabled);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
    }

    [Fact]
    public void Settings_WindowsRefuses_TheWindowStaysOpen_WithTheChangeAndTheReason()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry { WriteFailure = new UnauthorizedAccessException("denied") };
        var manager = Manager(key);
        var session = new SettingsSession(directory.Store());

        WithSettings(
            session.BeginEdit(),
            edit => session.Apply(edit, SettingsSaveKind.Explicit, pending => StartWithWindows.Activate(session.Settings, pending, manager)),
            (window, edit) =>
            {
                var closed = false;
                window.Closed += (_, _) => closed = true;
                ((ToggleButton)window.FindName("StartWithWindowsToggle")).IsChecked = true;
                ((Button)window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

                Assert.False(closed);
                Assert.True(edit.Pending.StartWithWindowsEnabled);
                Assert.Contains("inicialização do Windows", ((TextBlock)window.FindName("SettingsNoticeText")).Text);
            });

        directory.AssertUntouched(original);
        Assert.Empty(key.Values);
    }

    private static ToggleButton Toggle(FirstRunWindow window) => (ToggleButton)window.FindName("StartWithWindowsToggle");

    private static TextBlock Message(FirstRunWindow window) => (TextBlock)window.FindName("StartWithWindowsMessage");

    private static void WithSettings(
        SettingsEdit edit,
        Func<SettingsEdit, SettingsApplyResult> apply,
        Action<SettingsWindow, SettingsEdit> test)
        => FirstRunWindowTests.RunOnStaThread(() =>
        {
            TestApplication.Ensure();
            TestApplication.RemoveThemeDictionaries();
            try
            {
                new ThemeService(new ThemeResolver(() => ResolvedTheme.Light)).Apply(ThemePreference.Light);
                var window = new SettingsWindow(edit, apply, _ => { });
                test(window, edit);
                window.Close();
            }
            finally
            {
                TestApplication.RemoveThemeDictionaries();
            }
        });
}
