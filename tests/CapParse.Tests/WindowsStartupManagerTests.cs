using System.IO;
using System.Security;
using CapParse.Configuration;
using CapParse.Platform;

namespace CapParse.Tests;

// The owner of the Windows startup entry, over a fake "Run" key: no test
// reads or writes the real registry.
public class WindowsStartupManagerTests
{
    internal const string Exe = @"C:\Program Files\CapParse Beta\CapParse.exe";
    internal const string Expected = "\"" + Exe + "\" --autostart";

    [Fact]
    public void Initially_NotRegistered_AndNothingIsWritten()
    {
        var key = new FakeStartupRegistry();
        var manager = Manager(key);

        Assert.Equal(StartupRegistrationState.NotRegistered, manager.GetState());
        Assert.Equal(0, key.Writes + key.Deletes);
    }

    [Fact]
    public void Enable_RegistersTheQuotedExecutable_WithTheAutostartArgument()
    {
        var key = new FakeStartupRegistry();
        var result = Manager(key).Apply(true);

        Assert.True(result.Succeeded);
        Assert.Equal(StartupRegistrationState.Registered, result.State);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
    }

    [Fact]
    public void PathWithSpaces_IsOneQuotedArgument()
    {
        Assert.Equal(Expected, WindowsStartupManager.CommandFor(Exe, _ => true));
        Assert.StartsWith("\"C:\\Program Files\\CapParse Beta\\CapParse.exe\"", Expected);
    }

    [Fact]
    public void Disable_RemovesOnlyCapParsesValue()
    {
        var key = new FakeStartupRegistry();
        key.Values["OtherApp"] = "\"C:\\Other\\other.exe\"";
        key.Values[FakeStartupRegistry.Name] = Expected;

        var result = Manager(key).Apply(false);

        Assert.True(result.Succeeded);
        Assert.Equal(StartupRegistrationState.NotRegistered, result.State);
        Assert.False(key.Values.ContainsKey(FakeStartupRegistry.Name));
        Assert.Equal("\"C:\\Other\\other.exe\"", key.Values["OtherApp"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Apply_IsIdempotent_TheSecondCallChangesNothing(bool enabled)
    {
        var key = new FakeStartupRegistry();
        var manager = Manager(key);
        Assert.True(manager.Apply(enabled).Succeeded);
        var changes = key.Writes + key.Deletes;

        var again = manager.Apply(enabled);

        Assert.True(again.Succeeded);
        Assert.Equal(changes, key.Writes + key.Deletes);
        Assert.Equal(enabled ? 1 : 0, key.Values.Count);
    }

    [Fact]
    public void ExistingEntry_ForThisExecutable_IsRegistered_RegardlessOfCase()
    {
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = Expected.ToUpperInvariant();

        Assert.Equal(StartupRegistrationState.Registered, Manager(key).GetState());
        Assert.True(Manager(key).Apply(true).Succeeded);
        Assert.Equal(0, key.Writes);
    }

    [Theory]
    [InlineData("\"C:\\Old Place\\CapParse.exe\" --autostart")]  // moved
    [InlineData("\"C:\\Program Files\\CapParse Beta\\CapParse.exe\"")]  // without the argument
    public void StaleEntry_IsReportedAndReplacedInPlace_NeverDuplicated(string stale)
    {
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = stale;
        var manager = Manager(key);

        Assert.Equal(StartupRegistrationState.Stale, manager.GetState());
        Assert.True(manager.Apply(true).Succeeded);
        Assert.Equal(Expected, key.Values[FakeStartupRegistry.Name]);
        Assert.Single(key.Values);
    }

    [Fact]
    public void StaleEntry_IsRemovedWhenDisabled()
    {
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = "\"C:\\Old\\CapParse.exe\" --autostart";

        Assert.True(Manager(key).Apply(false).Succeeded);
        Assert.Empty(key.Values);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadFailure_IsUnreadable_AndNothingIsChanged(bool enabled)
    {
        var key = new FakeStartupRegistry { ReadFailure = new SecurityException("denied") };
        var manager = Manager(key);

        Assert.Equal(StartupRegistrationState.Unreadable, manager.GetState());
        var result = manager.Apply(enabled);
        Assert.False(result.Succeeded);
        Assert.Equal(StartupRegistrationState.Unreadable, result.State);
        Assert.Contains("ler", result.Message);
        Assert.Equal(0, key.Writes + key.Deletes);
    }

    [Fact]
    public void WriteFailure_FailsWithAMessage_AndLeavesThePreviousEntry()
    {
        var key = new FakeStartupRegistry { WriteFailure = new UnauthorizedAccessException("denied") };
        key.Values[FakeStartupRegistry.Name] = "\"C:\\Old\\CapParse.exe\" --autostart";

        var result = Manager(key).Apply(true);

        Assert.False(result.Succeeded);
        Assert.Equal(StartupRegistrationState.Stale, result.State);
        Assert.Contains("adicionar", result.Message);
        Assert.Equal("\"C:\\Old\\CapParse.exe\" --autostart", key.Values[FakeStartupRegistry.Name]);
    }

    [Fact]
    public void DeleteFailure_FailsWithAMessage_AndReportsTheEntryStillThere()
    {
        var key = new FakeStartupRegistry { DeleteFailure = new IOException("busy") };
        key.Values[FakeStartupRegistry.Name] = Expected;

        var result = Manager(key).Apply(false);

        Assert.False(result.Succeeded);
        Assert.Equal(StartupRegistrationState.Registered, result.State);
        Assert.Contains("remover", result.Message);
    }

    [Fact]
    public void AWriteThatDoesNotTake_IsUndone_AndReportedAsAFailure()
    {
        // The write "succeeds" but reading it back shows something else.
        var key = new FakeStartupRegistry { CorruptWrites = true };
        key.Values[FakeStartupRegistry.Name] = "\"C:\\Old\\CapParse.exe\" --autostart";

        var result = Manager(key).Apply(true);

        Assert.False(result.Succeeded);
        Assert.Equal("\"C:\\Old\\CapParse.exe\" --autostart", key.Values[FakeStartupRegistry.Name]);
    }

    [Fact]
    public void AWriteThatDoesNotTake_OverNoEntry_LeavesNoEntry()
    {
        var key = new FakeStartupRegistry { CorruptWrites = true };

        var result = Manager(key).Apply(true);

        Assert.False(result.Succeeded);
        Assert.Equal(StartupRegistrationState.NotRegistered, result.State);
        Assert.Empty(key.Values);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"CapParse.exe")]                       // relative: would depend on the working directory
    [InlineData(@"C:\Tools\CapParse.dll")]              // not an executable
    [InlineData(@"C:\Program Files\dotnet\dotnet.exe")] // started through the host
    [InlineData("C:\\Tools\\Cap\"Parse.exe")]           // cannot be quoted
    public void InvalidExecutable_IsNeverRegistered(string? path)
    {
        Assert.Null(WindowsStartupManager.CommandFor(path, _ => true));

        var key = new FakeStartupRegistry();
        var result = new WindowsStartupManager(key, path, _ => true).Apply(true);

        Assert.False(result.Succeeded);
        Assert.Contains("local do executável", result.Message);
        Assert.Empty(key.Values);
    }

    [Fact]
    public void MissingExecutable_IsNeverRegistered()
    {
        var key = new FakeStartupRegistry();
        var result = new WindowsStartupManager(key, Exe, _ => false).Apply(true);

        Assert.False(result.Succeeded);
        Assert.Empty(key.Values);
    }

    [Fact]
    public void InvalidExecutable_CanStillRemoveTheEntry()
    {
        var key = new FakeStartupRegistry();
        key.Values[FakeStartupRegistry.Name] = Expected;
        var manager = new WindowsStartupManager(key, null, _ => true);

        Assert.Equal(StartupRegistrationState.Stale, manager.GetState());
        Assert.True(manager.Apply(false).Succeeded);
        Assert.Empty(key.Values);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WithoutAStartupList_IsUnavailable_AndNeverSucceeds(bool enabled)
    {
        var manager = new WindowsStartupManager(null, Exe, _ => true);

        Assert.False(manager.IsAvailable);
        Assert.Equal(StartupRegistrationState.Unavailable, manager.GetState());
        var result = manager.Apply(enabled);
        Assert.False(result.Succeeded);
        Assert.Equal(StartupRegistrationState.Unavailable, result.State);
        Assert.Contains("desenvolvimento", result.Message);
    }

    internal static WindowsStartupManager Manager(IStartupRegistry key) => new(key, Exe, _ => true);
}

/// <summary>
/// A per-user "Run" key in memory: other applications' values, CapParse's
/// value, and failures on demand.
/// </summary>
internal sealed class FakeStartupRegistry : IStartupRegistry
{
    public const string Name = RunKeyStartupRegistry.ValueName;

    public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Exception? ReadFailure { get; set; }
    public Exception? WriteFailure { get; set; }
    public Exception? DeleteFailure { get; set; }

    /// <summary>A write that reports success but stores something else.</summary>
    public bool CorruptWrites { get; set; }

    public int Writes { get; private set; }
    public int Deletes { get; private set; }

    public string? Read()
    {
        if (ReadFailure is not null)
        {
            throw ReadFailure;
        }

        return Values.TryGetValue(Name, out var value) ? value : null;
    }

    public void Write(string command)
    {
        Writes++;
        if (WriteFailure is not null)
        {
            throw WriteFailure;
        }

        Values[Name] = CorruptWrites ? command + " (altered)" : command;
        if (CorruptWrites)
        {
            // Only the first write is corrupted: the undo must work.
            CorruptWrites = false;
        }
    }

    public void Delete()
    {
        Deletes++;
        if (DeleteFailure is not null)
        {
            throw DeleteFailure;
        }

        Values.Remove(Name);
    }
}
