using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using CapParse.Configuration;

namespace CapParse.Tests;

// Which settings file the application uses. Only paths are computed here:
// the user's settings are never opened.
public class SettingsLocationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("capparse-location-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void WithoutIsolation_IsTheUsersFile()
        => Assert.Equal(SettingsStore.DefaultPath, SettingsLocation.SettingsPath);

#if DEBUG
    private string Application(string? marker)
    {
        var directory = Directory.CreateDirectory(Path.Combine(_root, "app")).FullName;
        if (marker is not null)
        {
            File.WriteAllText(Path.Combine(directory, SettingsLocation.MarkerName), marker);
        }

        return directory;
    }

    private string Profile(string name = "profile")
    {
        var directory = Directory.CreateDirectory(Path.Combine(_root, name)).FullName;
        File.WriteAllText(Path.Combine(directory, SettingsLocation.ProfileMarkerName), "");
        return directory;
    }

    [Fact]
    public void NoMarker_IsTheUsersFile()
    {
        var application = Application(null);
        Assert.Null(SettingsLocation.FindIsolatedDirectory(application));
        Assert.Equal(SettingsStore.DefaultPath, SettingsLocation.ResolvePath(application));
    }

    [Fact]
    public void AMarkerOfAProfile_IsIsolated()
    {
        var profile = Profile();
        Assert.Equal(profile, SettingsLocation.FindIsolatedDirectory(Application(profile + "\\\r\n")));
        Assert.Equal(
            Path.Combine(profile, "settings.json"),
            SettingsLocation.ResolvePath(Path.Combine(_root, "app")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("relative")]
    [InlineData("C:relative")]
    [InlineData("\\rooted")]
    [InlineData("%TEMP%\\x")]
    public void AMarkerThatIsNotAFullPath_FailsInsteadOfUsingTheUsersFile(string marker)
        => AssertNoPathAtAll(Application(marker));

    [Fact]
    public void AnUnusableMarker_FailsInsteadOfUsingTheUsersFile()
    {
        var plain = Directory.CreateDirectory(Path.Combine(_root, "plain")).FullName;
        var users = Path.GetDirectoryName(SettingsStore.DefaultPath)!;
        foreach (var marker in new[]
        {
            Path.Combine(_root, "absent"),
            plain,
            users,
            users.ToUpperInvariant() + "\\",
            users + "\\sub",
            Path.Combine(users, "sub", "..")
        })
        {
            AssertNoPathAtAll(Application(marker));
        }

        // A marker that exists but cannot be read is not "no marker".
        var application = Application(null);
        File.Delete(Path.Combine(application, SettingsLocation.MarkerName));
        Directory.CreateDirectory(Path.Combine(application, SettingsLocation.MarkerName));
        AssertNoPathAtAll(application);
    }

    [Theory]
    [InlineData("\0")]
    [InlineData("C:\\\0x")]
    [InlineData("C:\\a|b")]
    [InlineData("{ \"directory\": 1 }")]
    public void AMarkerThatCannotBeInterpreted_SelectsNoPathAtAll(string marker)
        => AssertNoPathAtAll(Application(marker));

    [Fact]
    public void AMarkerHeldByAnotherProcess_SelectsNoPathAtAll()
    {
        var application = Application(Profile());
        using (new FileStream(
            Path.Combine(application, SettingsLocation.MarkerName), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            AssertNoPathAtAll(application);
        }

        Assert.NotEqual(SettingsStore.DefaultPath, SettingsLocation.ResolvePath(application));
    }

    [Fact]
    public void AMarkerThatMayNotBeRead_SelectsNoPathAtAll()
    {
        var application = Application(Profile());
        using (Deny(Path.Combine(application, SettingsLocation.MarkerName)))
        {
            AssertNoPathAtAll(application);
        }
    }

    [Fact]
    public void AMarkerThatCannotEvenBeSeen_SelectsNoPathAtAll()
    {
        // Neither the file nor its directory answers: exactly the case in
        // which an existence check says "it does not exist".
        var application = Application(Profile());
        var marker = Path.Combine(application, SettingsLocation.MarkerName);
        using (Deny(marker))
        using (Deny(application))
        {
            Assert.False(Path.Exists(marker));
            AssertNoPathAtAll(application);
        }
    }

    [Fact]
    public void ADirectoryThatCannotBeListed_DoesNotProveThatThereIsNoMarker()
    {
        var application = Application(null);
        using (Deny(application))
        {
            AssertNoPathAtAll(application);
        }

        Assert.Equal(SettingsStore.DefaultPath, SettingsLocation.ResolvePath(application));
    }

    [Fact]
    public void AMarkerThatIsALinkToNothing_SelectsNoPathAtAll()
    {
        // A junction needs no privilege; its target is then removed.
        var application = Application(null);
        var target = Directory.CreateDirectory(Path.Combine(_root, "target")).FullName;
        var marker = Path.Combine(application, SettingsLocation.MarkerName);
        using (var process = Process.Start(new ProcessStartInfo(
            "cmd.exe", $"/c mklink /J \"{marker}\" \"{target}\"") { CreateNoWindow = true, RedirectStandardOutput = true })!)
        {
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            Assert.Equal(0, process.ExitCode);
        }

        Directory.Delete(target);
        try
        {
            AssertNoPathAtAll(application);
        }
        finally
        {
            Directory.Delete(marker);
        }
    }

    // Throwing is what keeps the application from starting; and whatever
    // happens, the user's file is not what comes out.
    private static void AssertNoPathAtAll(string application)
    {
        string? path = null;
        Assert.ThrowsAny<Exception>(() => path = SettingsLocation.ResolvePath(application));
        Assert.Null(path);
    }

    // Denies reading (and listing) to the current user until disposed.
    private static IDisposable Deny(string path)
    {
        var rule = new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!,
            FileSystemRights.ReadData | FileSystemRights.ReadAttributes | FileSystemRights.ReadExtendedAttributes,
            AccessControlType.Deny);
        Change(path, security => security.AddAccessRule(rule));
        return new Undo(() => Change(path, security => security.RemoveAccessRuleSpecific(rule)));
    }

    private static void Change(string path, Action<FileSystemSecurity> change)
    {
        if (File.GetAttributes(path).HasFlag(FileAttributes.Directory))
        {
            var directory = new DirectoryInfo(path);
            var security = directory.GetAccessControl(AccessControlSections.Access);
            change(security);
            directory.SetAccessControl(security);
        }
        else
        {
            var file = new FileInfo(path);
            var security = file.GetAccessControl(AccessControlSections.Access);
            change(security);
            file.SetAccessControl(security);
        }
    }

    private sealed class Undo : IDisposable
    {
        private readonly Action _undo;

        public Undo(Action undo) => _undo = undo;

        public void Dispose() => _undo();
    }
#endif
}
