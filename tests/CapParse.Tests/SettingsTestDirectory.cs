using System.IO;
using CapParse.Configuration;

namespace CapParse.Tests;

/// <summary>
/// A temporary directory with a settings file. The user's real settings are
/// never involved in a test.
/// </summary>
internal sealed class SettingsTestDirectory : IDisposable
{
    public const string ValidJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }, \"FirstRunPresented\": true, "
        + "\"DirectModeEnabled\": true, \"DirectCopyImageHotkey\": { \"Modifiers\": 2, \"Key\": 67 }, "
        + "\"DirectSaveFolder\": \"C:\\\\x\" }";

    public const string LegacyJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 } }";

    public const string DegradedJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }, \"FirstRunPresented\": true, "
        + "\"ThemePreference\": \"sepia\", \"DirectCopyTextHotkey\": { \"Modifiers\": 4, \"Key\": 67 }, "
        + "\"Future\": { \"a\": [1.50, null] } }";

    public const string DegradedModeJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }, \"DirectModeEnabled\": \"maybe\" }";

    public const string NestedDuplicateJson =
        "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Modifiers\": 4, \"Key\": 65 } }";

    public const string InvalidJson = "{ this is not json ";

    public const string UnsupportedJson =
        "{ \"Version\": 2, \"CaptureHotkey\": \"another shape\", \"NewField\": [1] }";

    public string Root { get; } = Directory.CreateTempSubdirectory("capparse-settings-").FullName;

    public string SettingsPath => Path.Combine(Root, "settings.json");

    public void Dispose() => Directory.Delete(Root, recursive: true);

    public SettingsStore Store(SettingsFileSystem? files = null)
        => files is null ? new SettingsStore(SettingsPath) : new SettingsStore(SettingsPath, files);

    public byte[] Write(string content)
    {
        File.WriteAllText(SettingsPath, content);
        return Content();
    }

    public byte[] Content() => File.ReadAllBytes(SettingsPath);

    public string[] Backups() => Directory.GetFiles(Root, "*.bak");

    public string[] Temporaries() => Directory.GetFiles(Root, "*.tmp");

    public FileStream Lock() => new(SettingsPath, FileMode.Open, FileAccess.Read, FileShare.None);

    /// <summary>The file holds exactly this, and nothing else was left behind.</summary>
    public void AssertUntouched(byte[] original)
    {
        Assert.Equal(original, Content());
        Assert.Empty(Backups());
        Assert.Empty(Temporaries());
    }
}

/// <summary>
/// Real files with a fixed clock and no waiting, where any operation can be
/// observed, fail, or be the last thing the process does.
/// </summary>
internal sealed class FaultyFileSystem : SettingsFileSystem
{
    /// <summary>The process died: not a file failure, so nothing handles it.</summary>
    public sealed class Interrupted : Exception
    {
    }

    private bool _dead;

    /// <summary>The operations so far, each with the file name it acted on.</summary>
    public List<string> Operations { get; } = new();

    /// <summary>Runs before each operation; its exception is the operation's failure.</summary>
    public Action<string, string>? Before { get; set; }

    /// <summary>A failing write first leaves half of its content in the file.</summary>
    public bool HalfWrites { get; set; }

    public override DateTime Now => new(2026, 12, 1, 14, 5, 1);

    public override void Wait(int milliseconds)
    {
    }

    public override byte[] Read(string path)
    {
        Run("read", path);
        return base.Read(path);
    }

    public override void WriteNew(string path, byte[] content)
    {
        try
        {
            Run("write", path);
        }
        catch when (HalfWrites)
        {
            File.WriteAllBytes(path, content[..(content.Length / 2)]);
            throw;
        }

        base.WriteNew(path, content);
    }

    public override void Move(string source, string target, bool replace)
    {
        Run("move", target);
        base.Move(source, target, replace);
    }

    public override void Delete(string path)
    {
        // A dead process cleans nothing up.
        if (!_dead)
        {
            Run("delete", path);
            base.Delete(path);
        }
    }

    public override void CreateDirectory(string path)
    {
        Run("mkdir", path);
        base.CreateDirectory(path);
    }

    public override string[] List(string directory, string pattern)
    {
        Run("list", pattern);
        return base.List(directory, pattern);
    }

    public override IDisposable OpenLock(string path)
    {
        Run("lock", path);
        return base.OpenLock(path);
    }

    private void Run(string operation, string path)
    {
        Operations.Add($"{operation} {path[(path.LastIndexOf('\\') + 1)..]}");
        try
        {
            Before?.Invoke(operation, path);
        }
        catch (Interrupted)
        {
            _dead = true;
            throw;
        }
    }
}
