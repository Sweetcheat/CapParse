using CapParse.Configuration;
using static CapParse.Tests.StartupSequenceTests;

namespace CapParse.Tests;

// T2: the main window's hint was computed when the window was created —
// before the startup registered any hotkey — and refreshed only on the next
// OCR state publication, so it could name the tray menu while a shortcut was
// active; in direct mode it pointed at the tray's "Capturar", which the mode
// disables. ShortcutStatus is now the single description of the shortcuts
// in force, built from the committed settings and the live registrations,
// and every view reads it. The harness below wires real settings files, the
// real coordinators and the transaction's hotkey steps to a fake OS table,
// the way App does.
public class ShortcutStatusTests
{
    // ------------------------------------------------------------------
    // Opening and restart
    // ------------------------------------------------------------------

    [Fact]
    public void Opening_TheHintPublishedByTheStartup_NamesTheRegisteredShortcut()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);

        // What a window created before the registration would show.
        Assert.Equal("Capture uma região pelo menu da bandeja para reconhecer o texto.", app.Status().MainWindowHint);

        string? published = null;
        StartupSequence.Run(new AppLifecycle(), new StartupSteps(
            RegisterHotkeys: app.RegisterAtStartup,
            PublishShortcuts: () => published = app.Status().MainWindowHint,
            ShowHotkeyWarning: _ => { },
            ShowFirstRun: () => { }));

        Assert.Equal($"Capture uma região ({Saved.DisplayString}) para reconhecer o texto.", published);
    }

    [Fact]
    public void Restart_ShowsWhatWasSaved()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);
        app.RegisterAtStartup();
        var edit = app.Session.BeginEdit();
        edit.Pending.DirectModeEnabled = true;
        edit.Pending.SetDirectSlot(HotkeySlots.DirectCopyText, SlotB);
        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(edit).Outcome);
        var before = app.Status().MainWindowHint;

        var restarted = new Harness(directory);
        restarted.RegisterAtStartup();

        Assert.Equal(before, restarted.Status().MainWindowHint);
        Assert.Equal($"Modo Direto: {SlotB.DisplayString} — OCR + copiar texto.", before);
    }

    // ------------------------------------------------------------------
    // Saving and canceling
    // ------------------------------------------------------------------

    [Fact]
    public void Saved_TheNotificationCarriesTheNewShortcut()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);
        app.RegisterAtStartup();
        string? hintAtNotification = null;
        app.Session.Changed += (_, _) => hintAtNotification = app.Status().MainWindowHint;

        var edit = app.Session.BeginEdit();
        edit.Pending.CaptureHotkey = SlotA;
        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(edit).Outcome);

        Assert.Equal($"Capture uma região ({SlotA.DisplayString}) para reconhecer o texto.", hintAtNotification);
    }

    [Fact]
    public void Canceled_APendingEdit_NeverReachesTheViews()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);
        app.RegisterAtStartup();
        var before = app.Status().MainWindowHint;

        var edit = app.Session.BeginEdit();
        edit.Pending.CaptureHotkey = SlotA;
        edit.Pending.DirectModeEnabled = true;
        Assert.Equal(before, app.Status().MainWindowHint);

        app.Session.EndEdit(edit);
        app.WindowClosed();

        Assert.Equal(before, app.Status().MainWindowHint);
        Assert.Equal(Saved, app.Capture.Active);
    }

    [Fact]
    public void PendingDirectMode_PausesTheCapture_AndTheHintSaysSo_UntilTheWindowCloses()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);
        app.RegisterAtStartup();

        app.PendingDirectMode(true);
        var paused = app.Status();
        Assert.False(paused.TraditionalCaptureAllowed);
        Assert.StartsWith("A captura fica pausada", paused.MainWindowHint);
        Assert.DoesNotContain("bandeja", paused.MainWindowHint);

        app.WindowClosed();
        Assert.Equal($"Capture uma região ({Saved.DisplayString}) para reconhecer o texto.", app.Status().MainWindowHint);
    }

    [Fact]
    public void RejectedChange_KeepsDescribingThePreviousShortcuts()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);
        app.RegisterAtStartup();
        app.Registry.Taken.Add(SlotA);
        app.Registry.Taken.Add(HotkeySetting.Default);

        var edit = app.Session.BeginEdit();
        edit.Pending.CaptureHotkey = SlotA;
        Assert.Equal(SettingsApplyOutcome.Rejected, app.Apply(edit).Outcome);

        Assert.Equal($"Capture uma região ({Saved.DisplayString}) para reconhecer o texto.", app.Status().MainWindowHint);
    }

    // ------------------------------------------------------------------
    // Switching modes
    // ------------------------------------------------------------------

    [Fact]
    public void TraditionalToDirectAndBack_TheHintFollowsTheModeInForce()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory);
        app.RegisterAtStartup();

        var toDirect = app.Session.BeginEdit();
        toDirect.Pending.DirectModeEnabled = true;
        toDirect.Pending.SetDirectSlot(HotkeySlots.DirectCopyImage, SlotA);
        toDirect.Pending.SetDirectSlot(HotkeySlots.DirectSaveImage, SlotC);
        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(toDirect).Outcome);
        app.Session.EndEdit(toDirect);
        app.WindowClosed();

        var direct = app.Status();
        Assert.Equal(
            $"Modo Direto: {SlotA.DisplayString} — copiar imagem; {SlotC.DisplayString} — salvar imagem.",
            direct.MainWindowHint);
        Assert.DoesNotContain("bandeja", direct.MainWindowHint);
        Assert.False(direct.TraditionalCaptureAllowed);
        Assert.Null(app.Capture.Active);

        var back = app.Session.BeginEdit();
        back.Pending.DirectModeEnabled = false;
        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(back).Outcome);
        app.Session.EndEdit(back);
        app.WindowClosed();

        Assert.Equal($"Capture uma região ({Saved.DisplayString}) para reconhecer o texto.", app.Status().MainWindowHint);
        Assert.True(app.Status().TraditionalCaptureAllowed);
    }

    // ------------------------------------------------------------------
    // The texts
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(false, false, "Modo Direto ativo: defina os atalhos em Configurações para capturar.")]
    [InlineData(true, false, "Modo Direto ativo, mas nenhum atalho pôde ser registrado agora; veja as Configurações.")]
    public void Direct_WithoutARegisteredShortcut_NeverPointsAtTheTray(bool configured, bool registered, string expected)
    {
        var settings = new AppSettings { DirectModeEnabled = true };
        if (configured)
        {
            settings.SetDirectSlot(HotkeySlots.DirectCopyImage, SlotA);
        }

        var status = new ShortcutStatus(settings, false, null, _ => registered);

        Assert.Equal(expected, status.MainWindowHint);
        Assert.Equal(expected, status.FirstRunHowTo);
    }

    [Fact]
    public void Direct_SomeRegistrationsFailed_NamesTheWorkingOnes_AndPointsAtTheSettings()
    {
        var settings = new AppSettings { DirectModeEnabled = true };
        settings.SetDirectSlot(HotkeySlots.DirectCopyImage, SlotA);
        settings.SetDirectSlot(HotkeySlots.DirectCopyText, SlotB);

        var status = new ShortcutStatus(settings, false, null, slot => slot == HotkeySlots.DirectCopyText);

        Assert.Equal(
            $"Modo Direto: {SlotB.DisplayString} — OCR + copiar texto. Alguns atalhos não puderam ser registrados; veja as Configurações.",
            status.MainWindowHint);
    }

    [Fact]
    public void Traditional_DirectSlotsSavedButNotInForce_AreNotMentioned()
    {
        var settings = new AppSettings { CaptureHotkey = Saved };
        settings.SetDirectSlot(HotkeySlots.DirectCopyImage, SlotA);

        var status = new ShortcutStatus(settings, false, Saved, _ => true);

        Assert.All(status.DirectSlots, slot => Assert.False(slot.Registered));
        Assert.Equal($"Inicie uma captura com {Saved.DisplayString}, ou pelo menu do ícone na bandeja (Capturar).", status.FirstRunHowTo);
    }

    [Fact]
    public void Traditional_NoHotkey_PointsAtTheTray_WhoseCaptureItemIsEnabled()
    {
        var status = new ShortcutStatus(new AppSettings(), false, null, _ => false);

        Assert.True(status.TraditionalCaptureAllowed);
        Assert.Equal("Capture uma região pelo menu da bandeja para reconhecer o texto.", status.MainWindowHint);
        Assert.Equal("Inicie uma captura pelo menu do ícone na bandeja (Capturar).", status.FirstRunHowTo);
    }

    [Theory]
    // committed direct, pending direct, active, expected start (null: no note)
    [InlineData(false, false, "saved", null)]
    [InlineData(false, false, "default", "O atalho salvo")]
    [InlineData(false, false, "none", "O atalho global não pôde ser registrado")]
    [InlineData(false, true, "none", "No Modo Direto este atalho fica desativado")]
    [InlineData(true, true, "none", "No Modo Direto este atalho fica desativado")]
    [InlineData(true, false, "none", "Este atalho será registrado quando o Modo Tradicional for salvo.")]
    public void SettingsCaptureNote_ReportsAFailureOnlyWhenTheHotkeyShouldBeRegistered(
        bool committedDirect, bool pendingDirect, string active, string? start)
    {
        var settings = new AppSettings { CaptureHotkey = Saved, DirectModeEnabled = committedDirect };
        var activeCapture = active switch
        {
            "saved" => Saved,
            "default" => HotkeySetting.Default,
            _ => null
        };

        var note = new ShortcutStatus(settings, pendingDirect, activeCapture, _ => false).CaptureNote(pendingDirect);

        if (start is null)
        {
            Assert.Null(note);
        }
        else
        {
            Assert.StartsWith(start, note);
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TrayAndViews_ReadTheSameGuard(bool committedDirect, bool pendingDirect)
    {
        var status = new ShortcutStatus(new AppSettings { DirectModeEnabled = committedDirect }, pendingDirect, null, _ => false);

        Assert.Equal(
            HotkeyTransaction.TraditionalCaptureAllowed(committedDirect, pendingDirect),
            status.TraditionalCaptureAllowed);
        Assert.Equal(status.TraditionalCaptureAllowed, status.MainWindowHint.Contains("bandeja"));
    }

    [Fact]
    public void TrayTooltip_FromTheStatus_NudgesOnlyInDirectModeWithoutShortcuts()
    {
        var bare = new ShortcutStatus(new AppSettings { DirectModeEnabled = true }, false, null, _ => false);
        Assert.Equal(
            "CapParse — Modo Direto ativo; configure os atalhos",
            DirectModeStatus.TrayTooltip(bare.DirectModeEnabled, bare.AnyDirectSlotConfigured, null));

        var settings = new AppSettings { DirectModeEnabled = true };
        settings.SetDirectSlot(HotkeySlots.DirectCopyText, SlotB);
        var configured = new ShortcutStatus(settings, false, null, _ => true);
        Assert.Equal(
            "CapParse",
            DirectModeStatus.TrayTooltip(configured.DirectModeEnabled, configured.AnyDirectSlotConfigured, null));
    }

    /// <summary>
    /// The parts of App that decide the shortcuts in force, over a real
    /// settings file and a fake OS hotkey table.
    /// </summary>
    private sealed class Harness
    {
        private bool _pendingDirectMode;

        public Harness(SettingsTestDirectory directory)
        {
            Session = new SettingsSession(directory.Store());
            Capture = new CaptureHotkeyCoordinator(Registry.TryRegisterCapture, Registry.UnregisterCapture);
        }

        public FakeRegistry Registry { get; } = new();
        public SettingsSession Session { get; }
        public CaptureHotkeyCoordinator Capture { get; }

        public ShortcutStatus Status()
            => new(Session.Settings, _pendingDirectMode, Capture.Active, Registry.IsDirectRegistered);

        public string? RegisterAtStartup()
            => StartupHotkeys.Register(Session.Settings, Capture, Registry.TryRegisterDirect);

        public void PendingDirectMode(bool pending)
        {
            _pendingDirectMode = pending;
            Capture.ApplyPendingMode(Session.Settings, pending);
        }

        public void WindowClosed()
        {
            _pendingDirectMode = false;
            Capture.SyncWithCommittedMode(Session.Settings);
        }

        // App.ActivateSettings' hotkey steps, with its rollback.
        public SettingsApplyResult Apply(SettingsEdit edit)
            => Session.Apply(edit, SettingsSaveKind.Explicit, pending =>
            {
                var beforeDirect = new DirectHotkeyState();
                foreach (var slot in HotkeySlots.Direct)
                {
                    beforeDirect[slot] = Registry.IsDirectRegistered(slot)
                        ? new DirectSlotState(true, Session.Settings.DirectSlot(slot))
                        : DirectSlotState.Off;
                }

                var beforeCapture = Capture.Active;
                DirectHotkeyApplier.Release(pending, beforeDirect, Registry.UnregisterDirect);
                var captureOk = Capture.ApplyPlan(Session.Settings, pending);
                var direct = DirectHotkeyApplier.Apply(pending, beforeDirect, Registry.TryRegisterDirect, Registry.UnregisterDirect);
                if (captureOk && direct.Succeeded)
                {
                    return null;
                }

                DirectHotkeyApplier.Restore(beforeDirect, Registry.TryRegisterDirect, Registry.UnregisterDirect);
                Capture.Restore(beforeCapture);
                return "rejeitado";
            });
    }
}
