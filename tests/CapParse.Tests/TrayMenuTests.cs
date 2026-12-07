using System.Windows.Forms;
using CapParse.UI;

namespace CapParse.Tests;

// The tray menu's behavior, verified on the real WinForms items (constructed
// on an STA thread, like the other window tests): the "Capturar" item
// starts the traditional capture, the application disables it while the
// direct mode is in force (SetCaptureEnabled is what the application calls,
// passing the same guard the capture entry point applies), and the other
// items (settings, exit) are mode-independent. The mode decision itself
// (which of the committed/pending states disables the item) is the pure
// guard already covered by HotkeyTransactionTests; here the control's real
// behavior is exercised: the enabled state and the click dispatch.
public class TrayMenuTests
{
    [Fact]
    public void CaptureItem_IsEnabledByDefault()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var menu = NewMenu(() => { }, () => { }, () => { });

            Assert.True(menu.CaptureItem.Enabled);
        });
    }

    [Fact]
    public void SetCaptureEnabled_False_DisablesTheCaptureItem_AndTrueReenablesIt()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var menu = NewMenu(() => { }, () => { }, () => { });

            menu.SetCaptureEnabled(false);
            Assert.False(menu.CaptureItem.Enabled);

            menu.SetCaptureEnabled(true);
            Assert.True(menu.CaptureItem.Enabled);
        });
    }

    [Fact]
    public void CaptureItem_Click_InvokesTheCaptureCallback()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var captures = 0;
            var menu = NewMenu(() => captures++, () => { }, () => { });

            menu.CaptureItem.PerformClick();

            Assert.Equal(1, captures);
        });
    }

    [Fact]
    public void OtherItems_KeepWorking_WhileTheCaptureItemIsDisabled()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var captures = 0;
            var settings = 0;
            var exits = 0;
            var menu = NewMenu(() => captures++, () => settings++, () => exits++);

            // The direct mode: the "Capturar" item is disabled, but the
            // remaining items are mode-independent and always available.
            menu.SetCaptureEnabled(false);
            menu.SettingsItem.PerformClick();
            menu.ExitItem.PerformClick();

            Assert.Equal(0, captures);
            Assert.Equal(1, settings);
            Assert.Equal(1, exits);
            Assert.False(menu.CaptureItem.Enabled);
        });
    }

    [Fact]
    public void Menu_HasTheItemsInTheDesignedOrder()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var menu = NewMenu(() => { }, () => { }, () => { });

            Assert.Equal(
                new[] { "Abrir CapParse", "Capturar", "Configurar atalhos do Modo Direto…", "", "Iniciar com o Windows", "Configurações", "", "Sair" },
                menu.Menu.Items.Cast<ToolStripItem>().Select(item => item is ToolStripSeparator ? "" : item.Text));
        });
    }

    [Fact]
    public void OpenItem_Click_InvokesTheOpenCallback()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var opens = 0;
            var menu = NewMenu(() => { }, () => { }, () => { }, onOpen: () => opens++);

            menu.OpenItem.PerformClick();

            Assert.Equal(1, opens);
        });
    }

    [Fact]
    public void StartWithWindowsItem_ShowsTheStateItIsGiven_AndAClickDoesNotCheckItByItself()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var toggles = 0;
            var menu = NewMenu(() => { }, () => { }, () => { }, onToggle: () => toggles++);

            Assert.False(menu.StartWithWindowsItem.Checked);
            Assert.False(menu.StartWithWindowsItem.CheckOnClick);

            menu.StartWithWindowsItem.PerformClick();
            Assert.Equal(1, toggles);
            Assert.False(menu.StartWithWindowsItem.Checked);

            menu.SetStartWithWindows(enabled: true, available: true);
            Assert.True(menu.StartWithWindowsItem.Checked);
            Assert.True(menu.StartWithWindowsItem.Enabled);

            menu.SetStartWithWindows(enabled: false, available: false);
            Assert.False(menu.StartWithWindowsItem.Checked);
            Assert.False(menu.StartWithWindowsItem.Enabled);
        });
    }

    private static TrayMenu NewMenu(
        Action onCapture,
        Action onSettings,
        Action onExit,
        Action? onOpen = null,
        Action? onToggle = null,
        Action? onConfigureShortcuts = null)
        => new(onOpen ?? (() => { }), onCapture, onToggle ?? (() => { }), onSettings, onExit,
            onConfigureShortcuts ?? (() => { }));

    [Fact]
    public void ShortcutSetupItem_IsHiddenByDefault_AndFollowsTheContext()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var menu = NewMenu(() => { }, () => { }, () => { });
            Assert.False(menu.ConfigureShortcutsItem.Available);
            Assert.Equal("Capturar", menu.CaptureItem.Text);

            menu.SetCaptureContext("Capturar — Modo Direto ativo, sem atalhos", offerShortcutSetup: true);
            Assert.Equal("Capturar — Modo Direto ativo, sem atalhos", menu.CaptureItem.Text);
            Assert.True(menu.ConfigureShortcutsItem.Available);

            menu.SetCaptureContext("Capturar", offerShortcutSetup: false);
            Assert.Equal("Capturar", menu.CaptureItem.Text);
            Assert.False(menu.ConfigureShortcutsItem.Available);
        });
    }

    [Fact]
    public void ShortcutSetupItem_OpensTheShortcutSettings_AndSitsRightAfterCapture()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var opened = 0;
            var menu = NewMenu(() => { }, () => { }, () => { }, onConfigureShortcuts: () => opened++);
            menu.SetCaptureContext("Capturar — Modo Direto ativo, sem atalhos", offerShortcutSetup: true);

            menu.ConfigureShortcutsItem.PerformClick();

            Assert.Equal(1, opened);
            Assert.Equal(
                menu.Menu.Items.IndexOf(menu.CaptureItem) + 1,
                menu.Menu.Items.IndexOf(menu.ConfigureShortcutsItem));
        });
    }
}
