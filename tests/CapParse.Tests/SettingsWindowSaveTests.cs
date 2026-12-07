using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CapParse.Configuration;
using CapParse.Themes;
using Button = System.Windows.Controls.Button;

namespace CapParse.Tests;

// What the save button does with each outcome: only a save that was really
// applied closes the window, and every other one keeps the user's pending
// change and says why, without a modal dialog (which would hang the test).
[Collection("WpfApp")]
public class SettingsWindowSaveTests
{
    [Theory]
    [InlineData(SettingsApplyOutcome.Applied)]
    [InlineData(SettingsApplyOutcome.SaveFailed)]
    [InlineData(SettingsApplyOutcome.Refused)]
    [InlineData(SettingsApplyOutcome.Rejected)]
    public void Save_ClosesOnlyWhenApplied_AndOtherwiseKeepsThePendingChange(SettingsApplyOutcome outcome)
        => WithWindow(
            new SettingsEdit(new AppSettings()),
            _ => new SettingsApplyResult(
                outcome, outcome == SettingsApplyOutcome.Applied ? null : "por este motivo"),
            (window, edit) =>
            {
                var closed = false;
                window.Closed += (_, _) => closed = true;
                var theme = (System.Windows.Controls.RadioButton)window.FindName("ThemeDarkOption");
                theme.IsChecked = true;

                Save(window);

                var applied = outcome == SettingsApplyOutcome.Applied;
                Assert.Equal(applied, closed);
                Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);
                Assert.True(theme.IsChecked == true);
                Assert.Equal(applied ? string.Empty : "por este motivo", Notice(window).Text);
                Assert.Equal(applied ? Visibility.Collapsed : Visibility.Visible, Notice(window).Visibility);
            });

    [Fact]
    public void Save_Conflict_ShowsTheReloadedValues_WithTheUsersChange()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var session = new SettingsSession(directory.Store(new FaultyFileSystem()));

        WithWindow(
            session.BeginEdit(),
            edit => session.Apply(edit, SettingsSaveKind.Explicit, _ => null),
            (window, _) =>
            {
                var closed = false;
                window.Closed += (_, _) => closed = true;
                var theme = (System.Windows.Controls.RadioButton)window.FindName("ThemeDarkOption");
                theme.IsChecked = true;
                directory.Write(SettingsTestDirectory.ValidJson);

                Save(window);

                Assert.False(closed);
                Assert.True(theme.IsChecked == true);
                Assert.True(((ToggleButton)window.FindName("DirectModeToggle")).IsChecked == true);
                Assert.Contains("recarregadas", Notice(window).Text);

                Save(window);

                Assert.True(closed);
                var settings = directory.Store().Load().Settings;
                Assert.Equal(ThemePreference.Dark, settings.ThemePreference);
                Assert.True(settings.DirectModeEnabled);
            });
    }

    [Fact]
    public void Open_ShowsTheNoticeOfTheEdit()
        => WithWindow(
            new SettingsEdit(SettingsSnapshot.Missing, new AppSettings(), SettingsNotice.ReloadedForEdit),
            _ => throw new InvalidOperationException(),
            (window, _) => Assert.Equal(SettingsNotice.ReloadedForEdit, Notice(window).Text));

    private static TextBlock Notice(SettingsWindow window) => (TextBlock)window.FindName("SettingsNoticeText");

    private static void Save(SettingsWindow window)
        => ((Button)window.FindName("SaveButton")).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    private static void WithWindow(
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
