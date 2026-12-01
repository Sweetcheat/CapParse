using System.IO;
using CapParse.Configuration;
using static CapParse.Tests.SettingsTestDirectory;

namespace CapParse.Tests;

// The settings in force: the first run, applying a change, and what the
// user is told, over real files in a temporary directory.
public class SettingsSessionTests : IDisposable
{
    private readonly SettingsTestDirectory _directory = new();
    private readonly FaultyFileSystem _files = new();

    public void Dispose() => _directory.Dispose();

    private SettingsSession Session() => new(_directory.Store(_files));

    private SettingsSession LockedSession()
    {
        using (_directory.Lock())
        {
            return Session();
        }
    }

    private static SettingsApplyResult Apply(
        SettingsSession session, SettingsEdit edit, SettingsSaveKind kind = SettingsSaveKind.Explicit)
        => session.Apply(edit, kind, _ => null);

    private void FailWrites() => _files.Before = (operation, _) =>
    {
        if (operation == "write")
        {
            throw new IOException("disk full");
        }
    };

    // --------------------------------------------------------------------
    // First run
    // --------------------------------------------------------------------

    [Fact]
    public void FirstRun_NewInstallation_IsShownExactlyOnce()
    {
        var session = Session();
        Assert.True(session.BeginFirstRun());
        Assert.False(session.BeginFirstRun());
        Assert.Null(session.Notice);

        var next = Session();
        Assert.True(next.Settings.FirstRunPresented);
        Assert.False(next.BeginFirstRun());
    }

    [Fact]
    public void FirstRun_DirectChoice_IsPersisted()
    {
        var session = Session();
        session.BeginFirstRun();
        var edit = session.BeginEdit();
        edit.Pending.DirectModeEnabled = true;

        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit, SettingsSaveKind.Automatic).Outcome);
        Assert.True(Session().Settings.DirectModeEnabled);
        Assert.Empty(_directory.Backups());
    }

    [Fact]
    public void FirstRun_LegacyFile_IsShown_AndKeepsTheOtherSettings()
    {
        _directory.Write(LegacyJson);
        Assert.True(Session().BeginFirstRun());

        var next = Session();
        Assert.True(next.Settings.FirstRunPresented);
        Assert.Equal(new HotkeySetting(2, 65), next.Settings.CaptureHotkey);
    }

    [Theory]
    [InlineData(InvalidJson)]
    [InlineData(UnsupportedJson)]
    [InlineData("")]
    public void FirstRun_UnusableFile_IsNotShown_AndTheFileIsUntouched(string content)
    {
        var original = _directory.Write(content);
        var session = Session();

        Assert.False(session.BeginFirstRun());
        Assert.NotNull(session.Notice);
        _directory.AssertUntouched(original);
    }

    [Fact]
    public void FirstRun_UnreadableFile_IsNotShown_AndTheFileIsUntouched()
    {
        var original = _directory.Write(LegacyJson);
        var session = LockedSession();

        Assert.False(session.BeginFirstRun());
        Assert.NotNull(session.Notice);
        _directory.AssertUntouched(original);
    }

    [Fact]
    public void FirstRun_FileThatAppearsAfterTheLoad_IsUntouched_AndTheUserIsTold()
    {
        var session = Session();
        var original = _directory.Write(ValidJson);

        Assert.False(session.BeginFirstRun());
        Assert.Equal(SettingsNotice.ForFirstRun(SettingsSaveStatus.Conflict), session.Notice);
        _directory.AssertUntouched(original);

        // The settings window then offers the file's settings.
        var edit = session.BeginEdit();
        Assert.Equal(SettingsNotice.ReloadedForEdit, edit.Notice);
        Assert.Equal(new HotkeySetting(2, 65), edit.Pending.CaptureHotkey);
    }

    [Fact]
    public void FirstRun_ThatCannotBeSaved_IsShown_AndTheUserIsTold()
    {
        var session = Session();
        FailWrites();

        Assert.True(session.BeginFirstRun());
        Assert.Equal(SettingsNotice.ForFirstRun(SettingsSaveStatus.WriteFailed), session.Notice);
        Assert.False(File.Exists(_directory.SettingsPath));
    }

    // --------------------------------------------------------------------
    // Apply
    // --------------------------------------------------------------------

    [Fact]
    public void Apply_ActivatesThenPersists_AndRaisesTheChange()
    {
        var original = _directory.Write(ValidJson);
        var session = Session();
        var before = session.Settings;
        (AppSettings Before, AppSettings After)? raised = null;
        session.Changed += (b, a) => raised = (b, a);
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;

        var result = session.Apply(edit, SettingsSaveKind.Explicit, settings =>
        {
            Assert.Equal(ThemePreference.Dark, settings.ThemePreference);
            Assert.Equal(original, _directory.Content());
            Assert.Same(before, session.Settings);
            return null;
        });

        Assert.Equal(new SettingsApplyResult(SettingsApplyOutcome.Applied, null), result);
        Assert.Same(before, raised!.Value.Before);
        Assert.Same(session.Settings, raised.Value.After);
        Assert.Equal(ThemePreference.Dark, Session().Settings.ThemePreference);
        Assert.Null(session.Notice);

        // The window's object is not the settings in force.
        edit.Pending.ThemePreference = ThemePreference.Light;
        Assert.Equal(ThemePreference.Dark, session.Settings.ThemePreference);
    }

    [Fact]
    public void Apply_Rejected_ChangesNothing_AndKeepsTheEdit()
    {
        var original = _directory.Write(ValidJson);
        var session = Session();
        var before = session.Settings;
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;

        var result = session.Apply(edit, SettingsSaveKind.Explicit, _ => "combinação em uso");

        Assert.Equal(new SettingsApplyResult(SettingsApplyOutcome.Rejected, "combinação em uso"), result);
        Assert.Same(before, session.Settings);
        Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);
        _directory.AssertUntouched(original);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
    }

    [Fact]
    public void Apply_ActivationThatThrows_LeavesNothingBehind()
    {
        var original = _directory.Write(ValidJson);
        var session = Session();

        Assert.Throws<InvalidOperationException>(() => session.Apply(
            session.BeginEdit(), SettingsSaveKind.Explicit, _ => throw new InvalidOperationException()));
        _directory.AssertUntouched(original);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, session.BeginEdit()).Outcome);
    }

    [Fact]
    public void Apply_RefusedBeforeAnythingIsActivated_AndKeepsTheEdit()
    {
        var original = _directory.Write(ValidJson);
        var session = Session();
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;

        SettingsApplyResult result;
        using (_directory.Lock())
        {
            result = session.Apply(
                edit, SettingsSaveKind.Explicit, _ => throw new InvalidOperationException("activated"));
        }

        Assert.Equal(SettingsApplyOutcome.Refused, result.Outcome);
        Assert.Equal(result.Message, session.Notice);
        Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);
        _directory.AssertUntouched(original);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
        Assert.Null(session.Notice);
    }

    [Fact]
    public void Apply_BackupThatFails_IsRefusedBeforeAnythingIsActivated()
    {
        var original = _directory.Write(InvalidJson);
        var session = Session();
        FailWrites();

        var result = session.Apply(
            session.BeginEdit(), SettingsSaveKind.Explicit, _ => throw new InvalidOperationException("activated"));

        Assert.Equal(SettingsApplyOutcome.Refused, result.Outcome);
        Assert.Equal(SettingsNotice.ForRefusal(SettingsSaveStatus.BackupFailed), result.Message);
        _directory.AssertUntouched(original);
    }

    [Fact]
    public void Apply_ThatCannotBeWritten_IsForTheSession_AndCanBeSavedLater()
    {
        var original = _directory.Write(ValidJson);
        var session = Session();
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;
        FailWrites();

        var result = Apply(session, edit);

        Assert.Equal(SettingsApplyOutcome.SaveFailed, result.Outcome);
        Assert.Equal(result.Message, session.Notice);
        Assert.Equal(ThemePreference.Dark, session.Settings.ThemePreference);
        _directory.AssertUntouched(original);

        // Also from another window, opened later.
        _files.Before = null;
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, session.BeginEdit()).Outcome);
        Assert.Equal(ThemePreference.Dark, Session().Settings.ThemePreference);
        Assert.Null(session.Notice);
    }

    [Fact]
    public void Apply_SessionOnlySettings_SurviveALaterConflict()
    {
        _directory.Write(ValidJson);
        var session = Session();
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;
        FailWrites();
        Apply(session, edit);
        _files.Before = null;

        _directory.Write(LegacyJson);
        Assert.Equal(SettingsApplyOutcome.Refused, Apply(session, edit).Outcome);
        Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
        Assert.Equal(ThemePreference.Dark, Session().Settings.ThemePreference);
    }

    [Fact]
    public void Apply_FileChangedElsewhere_ReloadsItUnderTheEdit_AndTheSecondSaveKeepsBoth()
    {
        _directory.Write(ValidJson);
        var session = Session();
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;
        var external = _directory.Write(ValidJson.Replace("C:\\\\x", "C:\\\\other"));

        var result = Apply(session, edit);

        Assert.Equal(SettingsApplyOutcome.Refused, result.Outcome);
        Assert.Equal(SettingsNotice.ForRefusal(SettingsSaveStatus.Conflict), result.Message);
        _directory.AssertUntouched(external);
        Assert.Equal("C:\\other", edit.Pending.DirectSaveFolder);
        Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);

        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
        var settings = Session().Settings;
        Assert.Equal("C:\\other", settings.DirectSaveFolder);
        Assert.Equal(ThemePreference.Dark, settings.ThemePreference);
        Assert.Empty(_directory.Backups());
    }

    [Fact]
    public void Apply_FileChangedWhileActivating_IsForTheSession_AndTheFileIsKept()
    {
        _directory.Write(ValidJson);
        var session = Session();
        var edit = session.BeginEdit();
        edit.Pending.ThemePreference = ThemePreference.Dark;
        byte[]? external = null;

        var result = session.Apply(edit, SettingsSaveKind.Explicit, _ =>
        {
            external = _directory.Write(LegacyJson);
            return null;
        });

        Assert.Equal(SettingsApplyOutcome.SaveFailed, result.Outcome);
        Assert.NotNull(result.Message);
        _directory.AssertUntouched(external!);
    }

    [Fact]
    public void Edit_FileThatBecameReadable_OffersItsSettings_InsteadOfTheDefaults()
    {
        _directory.Write(ValidJson);
        var session = LockedSession();
        Assert.Equal(HotkeySetting.Default, session.Settings.CaptureHotkey);

        var edit = session.BeginEdit();

        Assert.Equal(SettingsNotice.ReloadedForEdit, edit.Notice);
        Assert.Equal(new HotkeySetting(2, 65), edit.Pending.CaptureHotkey);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
        Assert.Equal(new HotkeySetting(2, 65), session.Settings.CaptureHotkey);
        Assert.Null(session.Notice);
        Assert.Empty(_directory.Backups());
    }

    [Fact]
    public void Edit_AndConflict_OverADegradedFile_NameWhatWasNotUnderstood()
    {
        _directory.Write(ValidJson);
        var session = Session();
        var edit = session.BeginEdit();
        _directory.Write(DegradedJson);

        Assert.Contains("tema", session.BeginEdit().Notice);
        Assert.Contains("tema", Apply(session, edit).Message);
    }

    [Fact]
    public void Edit_OpenWhileTheFileIsLocked_IsRebasedWhenItBecomesReadable()
    {
        _directory.Write(ValidJson);
        SettingsSession session;
        SettingsEdit edit;
        using (_directory.Lock())
        {
            session = Session();
            edit = session.BeginEdit();
            edit.Pending.ThemePreference = ThemePreference.Dark;
        }

        Assert.Equal(SettingsApplyOutcome.Refused, Apply(session, edit).Outcome);
        Assert.Equal(new HotkeySetting(2, 65), edit.Pending.CaptureHotkey);
        Assert.Equal(ThemePreference.Dark, edit.Pending.ThemePreference);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
        Assert.True(Session().Settings.DirectModeEnabled);
    }

    [Fact]
    public void Edit_InOneWindow_FollowsAChangeAppliedInAnother()
    {
        _directory.Write(ValidJson);
        var session = Session();
        var settingsWindow = session.BeginEdit();
        settingsWindow.Pending.ThemePreference = ThemePreference.Dark;

        var other = session.BeginEdit();
        other.Pending.DirectModeEnabled = false;
        Apply(session, other);

        // The other window's choice is not undone, and there is no conflict.
        Assert.False(settingsWindow.Pending.DirectModeEnabled);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, settingsWindow).Outcome);
        var settings = Session().Settings;
        Assert.False(settings.DirectModeEnabled);
        Assert.Equal(ThemePreference.Dark, settings.ThemePreference);
    }

    [Fact]
    public void Edit_OpenDuringTheFirstRun_DoesNotConflictWithItsSave()
    {
        var session = Session();
        var edit = session.BeginEdit();
        session.BeginFirstRun();

        Assert.True(edit.Pending.FirstRunPresented);
        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, edit).Outcome);
    }

    [Theory]
    [InlineData(InvalidJson)]
    [InlineData(UnsupportedJson)]
    [InlineData(DegradedJson)]
    public void Apply_ReplacingAFileThatWasNotUnderstood_TellsWhereTheBackupIs(string content)
    {
        var original = _directory.Write(content);
        var session = Session();
        session.BeginFirstRun();
        Assert.NotNull(session.Notice);
        _directory.AssertUntouched(original);

        Assert.Equal(SettingsApplyOutcome.Applied, Apply(session, session.BeginEdit()).Outcome);

        var backup = Assert.Single(_directory.Backups());
        Assert.Equal(original, File.ReadAllBytes(backup));
        Assert.Contains(Path.GetFileName(backup), session.Notice);
        Assert.DoesNotContain(_directory.Root, session.Notice);
        Assert.Null(Session().Notice);
        Assert.False(Session().BeginFirstRun());
    }

    // --------------------------------------------------------------------
    // Notices
    // --------------------------------------------------------------------

    [Fact]
    public void Notice_OfAFailedSave_DoesNotHideThatTheDefaultsAreInUse()
    {
        _directory.Write(ValidJson);
        var session = LockedSession();
        var load = session.Notice!;
        var raised = 0;
        session.NoticeChanged += () => raised++;

        using (_directory.Lock())
        {
            var result = Apply(session, session.BeginEdit());
            Assert.Equal(SettingsApplyOutcome.Refused, result.Outcome);
            Assert.Contains(result.Message!, session.Notice);
        }

        Assert.Contains(load, session.Notice);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Notice_OfARefusal_EndsWithTheEdit_AndOtherNoticesDoNot()
    {
        _directory.Write(ValidJson);
        var session = LockedSession();
        var load = session.Notice;
        var edit = session.BeginEdit();
        using (_directory.Lock())
        {
            Apply(session, edit);
        }

        session.EndEdit(edit);
        Assert.Equal(load, session.Notice);

        edit = session.BeginEdit();
        FailWrites();
        var failed = Apply(session, edit);
        session.EndEdit(edit);
        Assert.Equal(SettingsApplyOutcome.SaveFailed, failed.Outcome);
        Assert.Contains(failed.Message!, session.Notice);
    }

    [Fact]
    public void Notice_OfADegradedFile_NamesWhatWasNotUnderstood()
    {
        _directory.Write(DegradedJson);
        var notice = Session().Notice;

        Assert.Contains("tema", notice);
        Assert.Contains("atalho de OCR + copiar texto", notice);
    }

    [Fact]
    public void Notice_ExistsForEveryFailure_AndForNothingElse()
    {
        foreach (var status in Enum.GetValues<SettingsSaveStatus>())
        {
            Assert.NotEmpty(SettingsNotice.ForRefusal(status));
            var expectsNone = status == SettingsSaveStatus.Saved;
            Assert.Equal(expectsNone, SettingsNotice.ForSave(new SettingsSaveResult(status)) is null);
            Assert.Equal(expectsNone, SettingsNotice.ForFirstRun(status) is null);
        }
    }
}
