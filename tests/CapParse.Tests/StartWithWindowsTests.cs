using System.IO;
using CapParse.Configuration;
using static CapParse.Tests.WindowsStartupManagerTests;

namespace CapParse.Tests;

// The preference in the settings file and the Windows entry stay consistent:
// the entry changes inside the settings transaction (after the save was
// prepared, before the file is written), and a failure on either side never
// reads as success. Real files in a temporary directory, a fake "Run" key.
public class StartWithWindowsTests
{
    private const string EnabledJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }, \"FirstRunPresented\": true, "
        + "\"StartWithWindowsEnabled\": true }";

    // ------------------------------------------------------------------
    // The settings file
    // ------------------------------------------------------------------

    [Fact]
    public void ALegacyFile_ReadsAsDisabled_AndASaveWritesTheField()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var session = new SettingsSession(directory.Store());

        Assert.False(session.Settings.StartWithWindowsEnabled);
        Assert.Equal(SettingsLoadStatus.Loaded, session.FileStatus);

        var edit = session.BeginEdit();
        edit.Pending.StartWithWindowsEnabled = true;
        Assert.Equal(SettingsApplyOutcome.Applied, session.Apply(edit, SettingsSaveKind.Explicit, _ => null).Outcome);

        Assert.Contains("\"StartWithWindowsEnabled\": true", File.ReadAllText(directory.SettingsPath));
        Assert.True(directory.Store().Load().Settings.StartWithWindowsEnabled);
    }

    [Fact]
    public void AValueThatIsNotUnderstood_DegradesOnlyItself()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write("{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }, \"StartWithWindowsEnabled\": \"yes\" }");

        var snapshot = directory.Store().Load();

        Assert.Equal(SettingsLoadStatus.Degraded, snapshot.Status);
        Assert.Contains("iniciar com o Windows", snapshot.Ignored);
        Assert.False(snapshot.Settings.StartWithWindowsEnabled);
    }

    // ------------------------------------------------------------------
    // Saving and canceling (the settings window's transaction)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(SettingsTestDirectory.LegacyJson, true)]
    [InlineData(EnabledJson, false)]
    public void Save_PersistsThePreference_AndChangesTheEntry(string json, bool enabled)
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(json);
        var key = new FakeStartupRegistry();
        if (!enabled)
        {
            key.Values[FakeStartupRegistry.Name] = Expected;
        }

        var app = new Harness(directory, key);
        var edit = app.Session.BeginEdit();
        edit.Pending.StartWithWindowsEnabled = enabled;

        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(edit).Outcome);

        Assert.Equal(enabled, directory.Store().Load().Settings.StartWithWindowsEnabled);
        Assert.Equal(enabled, key.Values.ContainsKey(FakeStartupRegistry.Name));
    }

    [Fact]
    public void Save_WindowsRefuses_RejectsEverything_AndTheFileIsUntouched()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry { WriteFailure = new UnauthorizedAccessException("denied") };
        var app = new Harness(directory, key);

        var edit = app.Session.BeginEdit();
        edit.Pending.StartWithWindowsEnabled = true;
        edit.Pending.ThemePreference = ThemePreference.Dark;
        var result = app.Apply(edit);

        Assert.Equal(SettingsApplyOutcome.Rejected, result.Outcome);
        Assert.Contains("Não foi possível adicionar o CapParse à inicialização do Windows.", result.Message);
        Assert.EndsWith("As configurações anteriores continuam ativas.", result.Message);
        Assert.False(app.Session.Settings.StartWithWindowsEnabled);
        Assert.Equal(ThemePreference.System, app.Session.Settings.ThemePreference);
        Assert.Empty(key.Values);
        directory.AssertUntouched(original);

        // The pending change survives, to be saved again.
        Assert.True(edit.Pending.StartWithWindowsEnabled);
    }

    [Fact]
    public void Save_FileCannotBeWritten_EntryHoldsForTheSession_AndTheNextStartFollowsTheFile()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry();
        var files = new FaultyFileSystem();
        var app = new Harness(directory, key, files);
        files.Before = (operation, _) =>
        {
            if (operation == "write")
            {
                throw new IOException("disk full");
            }
        };

        var edit = app.Session.BeginEdit();
        edit.Pending.StartWithWindowsEnabled = true;
        var result = app.Apply(edit);

        Assert.Equal(SettingsApplyOutcome.SaveFailed, result.Outcome);
        Assert.True(app.Session.Settings.StartWithWindowsEnabled);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
        directory.AssertUntouched(original);

        // Next start: the file still says no, so the entry goes away.
        files.Before = null;
        var restarted = new SettingsSession(directory.Store());
        Assert.Equal(SettingsLoadStatus.Loaded, restarted.FileStatus);
        Assert.Equal(StartupRegistrationState.NotRegistered, StartWithWindows.Reconcile(restarted.Settings, Manager(key)));
        Assert.Empty(key.Values);
    }

    [Fact]
    public void Save_Refused_NeverTouchesWindows()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry();
        var files = new FaultyFileSystem();
        var app = new Harness(directory, key, files);
        files.Before = (operation, _) =>
        {
            if (operation == "lock")
            {
                throw new IOException("held", unchecked((int)0x80070020));
            }
        };

        var edit = app.Session.BeginEdit();
        edit.Pending.StartWithWindowsEnabled = true;

        Assert.Equal(SettingsApplyOutcome.Refused, app.Apply(edit).Outcome);
        Assert.Equal(0, key.Writes);
        directory.AssertUntouched(original);
    }

    [Fact]
    public void Cancel_ChangesNeitherTheFileNorWindows()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry();
        var app = new Harness(directory, key);

        var edit = app.Session.BeginEdit();
        edit.Pending.StartWithWindowsEnabled = true;
        app.Session.EndEdit(edit);

        Assert.False(app.Session.Settings.StartWithWindowsEnabled);
        Assert.Equal(0, key.Writes + key.Deletes);
        directory.AssertUntouched(original);
    }

    [Fact]
    public void AnUnchangedPreference_NeverBlocksASave_EvenWhenWindowsFails()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(EnabledJson);
        var key = new FakeStartupRegistry { WriteFailure = new UnauthorizedAccessException("denied") };
        var app = new Harness(directory, key);

        var edit = app.Session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;

        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(edit).Outcome);
        Assert.Equal(ThemePreference.Dark, directory.Store().Load().Settings.ThemePreference);
    }

    [Fact]
    public void AnUnchangedPreference_RepairsADriftedEntry()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(EnabledJson);
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = "\"C:\\Old\\CapParse.exe\" --autostart";
        var app = new Harness(directory, key);

        var edit = app.Session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;

        Assert.Equal(SettingsApplyOutcome.Applied, app.Apply(edit).Outcome);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
    }

    // ------------------------------------------------------------------
    // The start: the entry follows the file
    // ------------------------------------------------------------------

    [Fact]
    public void Reconcile_ReRegistersAMovedExecutable()
    {
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = "\"C:\\Old\\CapParse.exe\" --autostart";

        var state = StartWithWindows.Reconcile(new AppSettings { StartWithWindowsEnabled = true }, Manager(key));

        Assert.Equal(StartupRegistrationState.Registered, state);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
    }

    [Fact]
    public void Reconcile_RemovesAnUnwantedEntry_AndLeavesInLineEntriesAlone()
    {
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = Expected;

        Assert.Equal(StartupRegistrationState.Registered,
            StartWithWindows.Reconcile(new AppSettings { StartWithWindowsEnabled = true }, Manager(key)));
        Assert.Equal(0, key.Writes);

        Assert.Equal(StartupRegistrationState.NotRegistered,
            StartWithWindows.Reconcile(new AppSettings(), Manager(key)));
        Assert.Empty(key.Values);
    }

    [Fact]
    public void Reconcile_ChangesNothing_WhenWindowsCannotBeRead_OrIsUnavailable()
    {
        var unreadable = new FakeStartupRegistry { ReadFailure = new IOException("x") };
        Assert.Equal(StartupRegistrationState.Unreadable,
            StartWithWindows.Reconcile(new AppSettings { StartWithWindowsEnabled = true }, Manager(unreadable)));
        Assert.Equal(0, unreadable.Writes + unreadable.Deletes);

        Assert.Equal(StartupRegistrationState.Unavailable,
            StartWithWindows.Reconcile(new AppSettings { StartWithWindowsEnabled = true }, new WindowsStartupManager(null, Exe, _ => true)));
    }

    // ------------------------------------------------------------------
    // Direct choices: the tray item and the first-run option
    // ------------------------------------------------------------------

    [Fact]
    public void Choose_Enable_GoesThroughTheTransaction_AndReportsWhatWindowsHas()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry();
        var app = new Harness(directory, key);

        var result = app.Choose(true);

        Assert.True(result.Enabled);
        Assert.Equal(SettingsApplyOutcome.Applied, result.Applied!.Outcome);
        Assert.Null(result.Message);
        Assert.True(directory.Store().Load().Settings.StartWithWindowsEnabled);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
    }

    [Fact]
    public void Choose_WindowsRefuses_IsNotReportedAsDone()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry { WriteFailure = new UnauthorizedAccessException("denied") };
        var app = new Harness(directory, key);

        var result = app.Choose(true);

        Assert.False(result.Enabled);
        Assert.Equal(SettingsApplyOutcome.Rejected, result.Applied!.Outcome);
        Assert.Contains("inicialização do Windows", result.Message);
        directory.AssertUntouched(original);
    }

    [Fact]
    public void Choose_FileCannotBeWritten_SaysItHoldsOnlyForTheSession()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var key = new FakeStartupRegistry();
        var files = new FaultyFileSystem();
        var app = new Harness(directory, key, files);
        files.Before = (operation, _) =>
        {
            if (operation == "write")
            {
                throw new IOException("disk full");
            }
        };

        var result = app.Choose(true);

        Assert.True(result.Enabled);
        Assert.Equal(SettingsApplyOutcome.SaveFailed, result.Applied!.Outcome);
        Assert.Contains("não pôde ser salva", result.Message);
    }

    [Fact]
    public void Choose_PreferenceAlreadyOn_ButEntryMissing_RepairsOnlyTheEntry()
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(EnabledJson);
        var key = new FakeStartupRegistry();
        var app = new Harness(directory, key);

        var result = app.Choose(true);

        Assert.True(result.Enabled);
        Assert.Null(result.Applied);
        Assert.Null(result.Message);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
        directory.AssertUntouched(original);
    }

    [Fact]
    public void Choose_PreferenceAlreadyOn_RepairFails_IsReported()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(EnabledJson);
        var key = new FakeStartupRegistry { WriteFailure = new UnauthorizedAccessException("denied") };
        var app = new Harness(directory, key);

        var result = app.Choose(true);

        Assert.False(result.Enabled);
        Assert.NotNull(result.Message);
    }

    [Fact]
    public void Choose_Disable_RemovesTheEntry_AndPersists()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(EnabledJson);
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = Expected;
        var app = new Harness(directory, key);

        var result = app.Choose(false);

        Assert.False(result.Enabled);
        Assert.Equal(SettingsApplyOutcome.Applied, result.Applied!.Outcome);
        Assert.False(directory.Store().Load().Settings.StartWithWindowsEnabled);
        Assert.Empty(key.Values);
    }

    [Fact]
    public void Choose_FromTheTray_WhileTheSettingsWindowIsOpen_TheWindowFollows()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(SettingsTestDirectory.LegacyJson);
        var app = new Harness(directory, new FakeStartupRegistry());
        var window = app.Session.BeginEdit();
        window.Pending.ThemePreference = ThemePreference.Dark;

        app.Choose(true);

        Assert.True(window.Pending.StartWithWindowsEnabled);
        Assert.Equal(ThemePreference.Dark, window.Pending.ThemePreference);
    }

    // ------------------------------------------------------------------
    // The settings window's note
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(true, StartupRegistrationState.Registered, null)]
    [InlineData(false, StartupRegistrationState.NotRegistered, null)]
    [InlineData(true, StartupRegistrationState.NotRegistered, "não está na inicialização")]
    [InlineData(true, StartupRegistrationState.Stale, "aponta para outro local")]
    [InlineData(false, StartupRegistrationState.Registered, "ainda está na inicialização")]
    [InlineData(false, StartupRegistrationState.Stale, "ainda está na inicialização")]
    [InlineData(true, StartupRegistrationState.Unreadable, "Não foi possível ler")]
    [InlineData(false, StartupRegistrationState.Unavailable, "Indisponível")]
    public void Note_TellsTheRealState_OnlyWhenItDiffers(bool saved, StartupRegistrationState state, string? contains)
    {
        var note = StartWithWindows.Note(saved, state);

        if (contains is null)
        {
            Assert.Null(note);
        }
        else
        {
            Assert.Contains(contains, note);
        }
    }

    /// <summary>The settings transaction with the startup step App runs after the hotkeys.</summary>
    private sealed class Harness
    {
        private readonly WindowsStartupManager _manager;

        public Harness(SettingsTestDirectory directory, FakeStartupRegistry key, FaultyFileSystem? files = null)
        {
            Session = new SettingsSession(directory.Store(files));
            _manager = Manager(key);
        }

        public SettingsSession Session { get; }

        public SettingsApplyResult Apply(SettingsEdit edit, SettingsSaveKind kind = SettingsSaveKind.Explicit)
            => Session.Apply(edit, kind, pending => StartWithWindows.Activate(Session.Settings, pending, _manager));

        public StartWithWindowsResult Choose(bool enabled)
            => StartWithWindows.Choose(Session, _manager, enabled, edit => Apply(edit, SettingsSaveKind.Automatic));
    }
}
