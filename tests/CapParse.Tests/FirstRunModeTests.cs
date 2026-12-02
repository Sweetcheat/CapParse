using System.IO;
using CapParse.Configuration;

namespace CapParse.Tests;

// T3: the mode chosen in the first-run presentation is the mode in force and
// in the file. The presentation can appear over a file that already has the
// direct mode enabled (FirstRunPresented absent), where choosing the
// traditional mode used to change nothing. Real files in a temporary
// directory; the application's activation is replaced by a delegate.
public class FirstRunModeTests
{
    // A file that already enabled the direct mode, with the presentation
    // still due.
    internal const string DirectPendingFirstRunJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }, \"DirectModeEnabled\": true }";

    [Fact]
    public void Traditional_OverAnActiveDirectMode_TurnsItOff_InForceAndInTheFile()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(DirectPendingFirstRunJson);
        var session = new SettingsSession(directory.Store());
        Assert.True(session.BeginFirstRun());
        Assert.True(session.Settings.DirectModeEnabled);

        AppSettings? activated = null;
        var choice = FirstRunMode.Choose(session, direct: false, edit => session.Apply(
            edit, SettingsSaveKind.Automatic, pending =>
            {
                activated = pending;
                return null;
            }));

        Assert.Equal(SettingsApplyOutcome.Applied, choice.Applied!.Outcome);
        Assert.StartsWith("Modo Tradicional ativado", choice.Message);

        // The application was asked to activate the traditional mode (it
        // releases the direct slots and registers the capture hotkey).
        Assert.False(activated!.DirectModeEnabled);
        Assert.False(session.Settings.DirectModeEnabled);

        var saved = directory.Store().Load().Settings;
        Assert.False(saved.DirectModeEnabled);
        Assert.True(saved.FirstRunPresented);
        Assert.Equal(new HotkeySetting(2, 65), saved.CaptureHotkey);
    }

    [Theory]
    [InlineData("write", SettingsApplyOutcome.SaveFailed, "Modo Tradicional ativado apenas nesta sessão", false)]
    [InlineData("lock", SettingsApplyOutcome.Refused, "O Modo Tradicional não foi ativado", true)]
    [InlineData("reject", SettingsApplyOutcome.Rejected, "O Modo Tradicional não foi ativado; o Modo Direto continua ativo. em uso", true)]
    public void Traditional_OverAnActiveDirectMode_Failures_SayWhatIsInForce_AndKeepTheFile(
        string failure, SettingsApplyOutcome expected, string text, bool directStillInForce)
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(DirectPendingFirstRunJson);
        var files = new FaultyFileSystem();
        var session = new SettingsSession(directory.Store(files));
        Assert.True(session.BeginFirstRun());
        var afterPresentation = directory.Content();

        files.Before = (operation, _) =>
        {
            if (operation == failure)
            {
                throw operation == "lock"
                    ? new IOException("held", unchecked((int)0x80070020))
                    : new IOException("disk full");
            }
        };

        var choice = FirstRunMode.Choose(session, direct: false, edit => session.Apply(
            edit, SettingsSaveKind.Automatic, _ => failure == "reject" ? "em uso" : null));

        Assert.Equal(expected, choice.Applied!.Outcome);
        Assert.StartsWith(text, choice.Message);
        Assert.Equal(directStillInForce, session.Settings.DirectModeEnabled);

        // No false success: the file still has the direct mode, and nothing
        // else was left behind.
        Assert.Equal(afterPresentation, directory.Content());
        Assert.Empty(directory.Temporaries());
        files.Before = null;
        Assert.True(directory.Store().Load().Settings.DirectModeEnabled);
    }

    [Theory]
    [InlineData(SettingsTestDirectory.LegacyJson, false, null)]
    [InlineData(DirectPendingFirstRunJson, true, SettingsNotice.FirstRunDirectAlreadyActive)]
    public void TheModeAlreadyInForce_WritesNothing_AndActivatesNothing(string json, bool direct, string? message)
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(json);
        var session = new SettingsSession(directory.Store());
        Assert.True(session.BeginFirstRun());
        var afterPresentation = directory.Content();

        var choice = FirstRunMode.Choose(
            session, direct, _ => throw new InvalidOperationException("nothing to apply"));

        Assert.Null(choice.Applied);
        Assert.Equal(message, choice.Message);
        Assert.Equal(direct, session.Settings.DirectModeEnabled);
        directory.AssertUntouched(afterPresentation);
    }

    [Fact]
    public void ARestart_AfterTheTraditionalChoice_StartsInTheTraditionalMode_WithoutThePresentation()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(DirectPendingFirstRunJson);
        var session = new SettingsSession(directory.Store());
        Assert.True(session.BeginFirstRun());
        FirstRunMode.Choose(session, direct: false, edit => session.Apply(edit, SettingsSaveKind.Automatic, _ => null));

        var restarted = new SettingsSession(directory.Store());

        Assert.False(restarted.Settings.DirectModeEnabled);
        Assert.False(restarted.BeginFirstRun());
    }

    [Fact]
    public void TheEditIsEnded_SoARefusalDoesNotOutliveTheChoice()
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(DirectPendingFirstRunJson);
        var files = new FaultyFileSystem();
        var session = new SettingsSession(directory.Store(files));
        Assert.True(session.BeginFirstRun());
        files.Before = (operation, _) =>
        {
            if (operation == "lock")
            {
                throw new IOException("held", unchecked((int)0x80070020));
            }
        };

        FirstRunMode.Choose(session, direct: false, edit => session.Apply(edit, SettingsSaveKind.Automatic, _ => null));

        // The refusal belonged to the presentation's edit, which is over;
        // the application reports the outcome itself (SettingsSession.Report).
        Assert.Null(session.Notice);
    }
}
