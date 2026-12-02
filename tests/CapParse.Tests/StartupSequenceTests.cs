using CapParse.Configuration;

namespace CapParse.Tests;

// T1: the startup used to show a modal warning in the middle of its hotkey
// registration and then carry on, even when the tray's "Sair" (or the end
// of the Windows session) had been processed while the warning was open: it
// went on to the next registration — with the GlobalHotkey already released
// by OnExit, so every one of them failed — showed a second warning, and
// could open the first-run presentation and write the settings of an
// application that was quitting. The lifecycle state and the startup
// sequence below are what App.OnStartup runs.
public class StartupSequenceTests
{
    [Fact]
    public void Lifecycle_StartsStarting_RunsAfterTheStartup_AndShutdownIsFinal()
    {
        var lifecycle = new AppLifecycle();
        Assert.Equal(AppPhase.Starting, lifecycle.Phase);
        Assert.False(lifecycle.IsShuttingDown);

        lifecycle.StartupCompleted();
        Assert.Equal(AppPhase.Running, lifecycle.Phase);

        Assert.True(lifecycle.BeginShutdown());
        Assert.False(lifecycle.BeginShutdown());
        lifecycle.StartupCompleted();
        Assert.Equal(AppPhase.ShuttingDown, lifecycle.Phase);
        Assert.True(lifecycle.IsShuttingDown);
    }

    [Fact]
    public void Lifecycle_AShutdownDuringTheStartup_NeverBecomesRunning()
    {
        var lifecycle = new AppLifecycle();
        lifecycle.BeginShutdown();
        lifecycle.StartupCompleted();
        Assert.Equal(AppPhase.ShuttingDown, lifecycle.Phase);
    }

    [Fact]
    public void Normal_RegistersThenPublishesThenShowsTheFirstRun_AndRuns()
    {
        var lifecycle = new AppLifecycle();
        var calls = new List<string>();

        StartupSequence.Run(lifecycle, Steps(calls, warning: null));

        Assert.Equal(new[] { "register", "publish", "first-run" }, calls);
        Assert.Equal(AppPhase.Running, lifecycle.Phase);
    }

    [Fact]
    public void Warning_IsShownOnce_AfterTheShortcutsArePublished_ThenTheFirstRun()
    {
        var lifecycle = new AppLifecycle();
        var calls = new List<string>();

        StartupSequence.Run(lifecycle, Steps(calls, warning: "ocupado"));

        Assert.Equal(new[] { "register", "publish", "warning ocupado", "first-run" }, calls);
        Assert.Equal(AppPhase.Running, lifecycle.Phase);
    }

    [Fact]
    public void ShutdownWhileTheWarningIsOpen_StopsTheStartup()
    {
        // The reproduction of T1: the user chooses "Sair" in the tray while
        // the warning is open.
        var lifecycle = new AppLifecycle();
        var calls = new List<string>();

        StartupSequence.Run(lifecycle, Steps(calls, "ocupado", onWarning: () => lifecycle.BeginShutdown()));

        Assert.Equal(new[] { "register", "publish", "warning ocupado" }, calls);
        Assert.Equal(AppPhase.ShuttingDown, lifecycle.Phase);
    }

    [Fact]
    public void ShutdownBeforeTheSequence_DoesNothing()
    {
        var lifecycle = new AppLifecycle();
        lifecycle.BeginShutdown();
        var calls = new List<string>();

        StartupSequence.Run(lifecycle, Steps(calls, "ocupado"));

        Assert.Empty(calls);
    }

    [Fact]
    public void WithTheRealRegistration_ShutdownDuringTheWarning_RegistersNothingMore_AndWarnsOnce()
    {
        // The whole startup hotkey path with the OS replaced: the saved
        // capture combination is taken, the warning is open when "Sair"
        // runs OnExit (which releases the registrations), and nothing is
        // registered or shown after it.
        var lifecycle = new AppLifecycle();
        var registry = new FakeRegistry { Taken = { Saved } };
        var capture = new CaptureHotkeyCoordinator(registry.TryRegisterCapture, registry.UnregisterCapture);
        var settings = new AppSettings { CaptureHotkey = Saved };
        var warnings = new List<string>();
        var firstRun = 0;
        var attemptsAtWarning = -1;

        StartupSequence.Run(lifecycle, new StartupSteps(
            RegisterHotkeys: () => StartupHotkeys.Register(settings, capture, registry.TryRegisterDirect),
            PublishShortcuts: () => { },
            ShowHotkeyWarning: warning =>
            {
                warnings.Add(warning);
                attemptsAtWarning = registry.Attempts.Count;
                lifecycle.BeginShutdown();
                registry.ReleaseAll();
            },
            ShowFirstRun: () => firstRun++));

        Assert.True(attemptsAtWarning > 0);
        Assert.Single(warnings);
        Assert.Contains("O atalho padrão", warnings[0]);
        Assert.Equal(0, firstRun);
        Assert.Empty(registry.Registered);
        Assert.Equal(attemptsAtWarning, registry.Attempts.Count);
        Assert.DoesNotContain(registry.Attempts, attempt => attempt.StartsWith("direct"));
    }

    // ------------------------------------------------------------------
    // StartupHotkeys: registration without UI, at most one warning
    // ------------------------------------------------------------------

    [Fact]
    public void Traditional_SavedCombinationFree_RegistersItOnly_WithoutWarning()
    {
        var registry = new FakeRegistry();
        var capture = new CaptureHotkeyCoordinator(registry.TryRegisterCapture, registry.UnregisterCapture);
        var settings = new AppSettings { CaptureHotkey = Saved };
        settings.SetDirectSlot(HotkeySlots.DirectCopyImage, SlotA);

        Assert.Null(StartupHotkeys.Register(settings, capture, registry.TryRegisterDirect));

        Assert.Equal(Saved, capture.Active);
        Assert.Equal(new[] { $"capture {Saved}" }, registry.Attempts);
    }

    [Fact]
    public void Traditional_SavedTaken_FallsBackToTheDefault_WithOneWarning()
    {
        var registry = new FakeRegistry { Taken = { Saved } };
        var capture = new CaptureHotkeyCoordinator(registry.TryRegisterCapture, registry.UnregisterCapture);

        var warning = StartupHotkeys.Register(new AppSettings { CaptureHotkey = Saved }, capture, registry.TryRegisterDirect);

        Assert.Equal(HotkeySetting.Default, capture.Active);
        Assert.Contains($"O atalho salvo ({Saved.DisplayString})", warning);
    }

    [Fact]
    public void Traditional_NothingFree_WarnsThatTheTrayRemains()
    {
        var registry = new FakeRegistry { Taken = { Saved, HotkeySetting.Default } };
        var capture = new CaptureHotkeyCoordinator(registry.TryRegisterCapture, registry.UnregisterCapture);

        var warning = StartupHotkeys.Register(new AppSettings { CaptureHotkey = Saved }, capture, registry.TryRegisterDirect);

        Assert.Null(capture.Active);
        Assert.Contains("ícone da bandeja", warning);
    }

    [Fact]
    public void Direct_RegistersOnlyTheConfiguredSlots_NeverTheCapture_AndListsEveryFailureInOneWarning()
    {
        var registry = new FakeRegistry { Taken = { SlotA, SlotC } };
        var capture = new CaptureHotkeyCoordinator(registry.TryRegisterCapture, registry.UnregisterCapture);
        var settings = new AppSettings { DirectModeEnabled = true };
        settings.SetDirectSlot(HotkeySlots.DirectCopyImage, SlotA);
        settings.SetDirectSlot(HotkeySlots.DirectSaveImage, SlotC);
        settings.SetDirectSlot(HotkeySlots.DirectCopyText, SlotB);

        var warning = StartupHotkeys.Register(settings, capture, registry.TryRegisterDirect);

        Assert.Null(capture.Active);
        Assert.DoesNotContain(registry.Attempts, attempt => attempt.StartsWith("capture"));
        Assert.Equal(new[] { $"direct {HotkeySlots.DirectCopyText}" }, registry.Registered);
        Assert.Contains(SlotA.DisplayString, warning);
        Assert.Contains(SlotC.DisplayString, warning);
        Assert.Contains("Os demais atalhos continuam ativos.", warning);
    }

    [Fact]
    public void Direct_LegacyWithoutSlots_RegistersNothing_AndSaysNothing()
    {
        var registry = new FakeRegistry();
        var capture = new CaptureHotkeyCoordinator(registry.TryRegisterCapture, registry.UnregisterCapture);

        Assert.Null(StartupHotkeys.Register(new AppSettings { DirectModeEnabled = true }, capture, registry.TryRegisterDirect));
        Assert.Empty(registry.Attempts);
    }

    internal static readonly HotkeySetting Saved = new(2, 0x41);   // Ctrl + A
    internal static readonly HotkeySetting SlotA = new(2, 0x31);   // Ctrl + 1
    internal static readonly HotkeySetting SlotB = new(2, 0x32);   // Ctrl + 2
    internal static readonly HotkeySetting SlotC = new(2, 0x33);   // Ctrl + 3

    private static StartupSteps Steps(List<string> calls, string? warning, Action? onWarning = null)
        => new(
            RegisterHotkeys: () =>
            {
                calls.Add("register");
                return warning;
            },
            PublishShortcuts: () => calls.Add("publish"),
            ShowHotkeyWarning: shown =>
            {
                calls.Add("warning " + shown);
                onWarning?.Invoke();
            },
            ShowFirstRun: () => calls.Add("first-run"));

    /// <summary>The OS hotkey table: combinations other applications hold, and this process's registrations.</summary>
    internal sealed class FakeRegistry
    {
        public HashSet<HotkeySetting> Taken { get; } = new();
        public List<string> Attempts { get; } = new();
        public List<string> Registered { get; } = new();

        public bool TryRegisterCapture(HotkeySetting combination)
        {
            Attempts.Add($"capture {combination}");
            if (Taken.Contains(combination))
            {
                return false;
            }

            Registered.Remove("capture");
            Registered.Add("capture");
            return true;
        }

        public void UnregisterCapture() => Registered.Remove("capture");

        public bool TryRegisterDirect(int slot, HotkeySetting combination)
        {
            Attempts.Add($"direct {slot}");
            if (Taken.Contains(combination))
            {
                return false;
            }

            Registered.Remove($"direct {slot}");
            Registered.Add($"direct {slot}");
            return true;
        }

        public void UnregisterDirect(int slot) => Registered.Remove($"direct {slot}");

        public bool IsDirectRegistered(int slot) => Registered.Contains($"direct {slot}");

        public void ReleaseAll() => Registered.Clear();
    }
}
