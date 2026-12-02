using System.IO;
using CapParse.Configuration;
using CapParse.Platform;

namespace CapParse.Tests;

// How a launch by Windows differs from a manual one, and which startup list
// each build may use: a Debug copy must never reach the user's real entry.
public class StartupLaunchTests
{
    [Fact]
    public void ManualLaunch_KeepsTodaysBehavior()
    {
        var plan = LaunchPlan.From(Array.Empty<string>());

        Assert.False(plan.Automatic);
        Assert.True(plan.ShowMainWindow);
        Assert.True(plan.ShowFirstRun);
        Assert.True(plan.ShowWarningsNow);
    }

    [Theory]
    [InlineData("--autostart")]
    [InlineData("--AUTOSTART")]
    public void LaunchByWindows_StaysInTheTray(string argument)
    {
        var plan = LaunchPlan.From(new[] { argument });

        Assert.True(plan.Automatic);
        Assert.False(plan.ShowMainWindow);
        Assert.False(plan.ShowFirstRun);
        Assert.False(plan.ShowWarningsNow);
    }

    [Fact]
    public void TheRegisteredCommand_IsWhatTheLaunchRecognizes()
    {
        var command = WindowsStartupManager.CommandFor(WindowsStartupManagerTests.Exe, _ => true)!;
        var arguments = command[(command.LastIndexOf('"') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);

        Assert.True(LaunchPlan.From(arguments).Automatic);
    }

    [Theory]
    [InlineData("--other")]
    [InlineData("autostart")]
    public void OtherArguments_AreAManualLaunch(string argument)
        => Assert.False(LaunchPlan.From(new[] { argument }).Automatic);

    [Fact]
    public void TheStartupSequence_OfALaunchByWindows_NeitherWarnsNorPresents()
    {
        // What App wires for a launch by Windows: the warning is deferred and
        // the first-run step does nothing, while the hotkeys are registered
        // and published as in a manual launch.
        var plan = LaunchPlan.From(new[] { WindowsStartupManager.AutostartArgument });
        var calls = new List<string>();
        string? deferred = null;

        StartupSequence.Run(new AppLifecycle(), new StartupSteps(
            RegisterHotkeys: () =>
            {
                calls.Add("register");
                return "ocupado";
            },
            PublishShortcuts: () => calls.Add("publish"),
            ShowHotkeyWarning: warning =>
            {
                if (plan.ShowWarningsNow)
                {
                    calls.Add("warning");
                }
                else
                {
                    deferred = warning;
                }
            },
            ShowFirstRun: () =>
            {
                if (plan.ShowFirstRun)
                {
                    calls.Add("first-run");
                }
            }));

        Assert.Equal(new[] { "register", "publish" }, calls);
        Assert.Equal("ocupado", deferred);
    }

#if DEBUG
    [Fact]
    public void Debug_WithoutAnIsolatedProfile_HasNoStartupList()
    {
        Assert.Null(StartupRegistryFactory.Create(null));

        var manager = new WindowsStartupManager(StartupRegistryFactory.Create(null), WindowsStartupManagerTests.Exe, _ => true);
        Assert.Equal(StartupRegistrationState.Unavailable, manager.GetState());
        Assert.False(manager.Apply(true).Succeeded);
    }

    [Fact]
    public void Debug_AnIsolatedProfile_KeepsTheEntryInItsOwnFile()
    {
        var root = Directory.CreateTempSubdirectory("capparse-startup-").FullName;
        try
        {
            var registry = Assert.IsType<IsolatedStartupRegistry>(StartupRegistryFactory.Create(root));
            Assert.Equal(Path.Combine(root, IsolatedStartupRegistry.FileName), registry.FilePath);

            var manager = new WindowsStartupManager(registry, WindowsStartupManagerTests.Exe, _ => true);
            Assert.True(manager.Apply(true).Succeeded);
            Assert.Equal(WindowsStartupManagerTests.Expected, File.ReadAllText(registry.FilePath));
            Assert.Equal(StartupRegistrationState.Registered, manager.GetState());

            Assert.True(manager.Apply(false).Succeeded);
            Assert.False(File.Exists(registry.FilePath));
            Assert.Empty(Directory.GetFileSystemEntries(root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
#else
    [Fact]
    public void Release_UsesTheUsersStartupList_WithoutTouchingItOnCreation()
    {
        // Only the type is checked: creating it opens nothing.
        Assert.IsType<RunKeyStartupRegistry>(StartupRegistryFactory.Create(null));
        Assert.IsType<RunKeyStartupRegistry>(StartupRegistryFactory.Create(@"C:\any"));
    }
#endif

    [Fact]
    public void TheRealEntry_IsTheUsersRunKey_UnderAStableName()
    {
        Assert.Equal(@"Software\Microsoft\Windows\CurrentVersion\Run", RunKeyStartupRegistry.KeyPath);
        Assert.Equal("CapParse", RunKeyStartupRegistry.ValueName);
    }
}
