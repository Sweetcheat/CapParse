using System.IO;
using System.Security;
using Microsoft.Win32;

namespace CapParse.Platform;

/// <summary>
/// The one value through which Windows starts CapParse when the user signs
/// in: its command line, or nothing. An interface because it is a platform
/// boundary that tests and the Debug isolated profile must replace — no test
/// and no development copy may write the user's real startup entry.
/// Failures are thrown as <see cref="IOException"/>,
/// <see cref="UnauthorizedAccessException"/> or
/// <see cref="SecurityException"/>.
/// </summary>
public interface IStartupRegistry
{
    /// <summary>The registered command line, or null when there is none.</summary>
    string? Read();

    /// <summary>Registers this command line, replacing CapParse's previous one.</summary>
    void Write(string command);

    /// <summary>Removes CapParse's entry; nothing happens when there is none.</summary>
    void Delete();
}

/// <summary>
/// The per-user startup list,
/// <c>HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run</c>:
/// no administrator rights are needed, and only the value named
/// <see cref="ValueName"/> is ever read, written or deleted. The key is
/// opened per operation, never at construction, so creating this object has
/// no effect.
/// </summary>
public sealed class RunKeyStartupRegistry : IStartupRegistry
{
    internal const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Stable across versions, so an update replaces its own entry instead of adding one.</summary>
    public const string ValueName = "CapParse";

    public string? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: false);
        return key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    }

    public void Write(string command)
    {
        ArgumentException.ThrowIfNullOrEmpty(command);
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true)
            ?? throw new IOException("The startup key could not be opened.");
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }

    public void Delete()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}

#if DEBUG
/// <summary>
/// Debug only: the startup entry of an isolated development copy, kept in a
/// file of its isolated profile instead of the Windows startup list, so the
/// whole feature can be exercised without the copy ever being started by
/// Windows or touching the user's real entry. Not compiled in Release.
/// </summary>
public sealed class IsolatedStartupRegistry : IStartupRegistry
{
    public const string FileName = "startup-registry.txt";

    public IsolatedStartupRegistry(string profileDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(profileDirectory);
        FilePath = Path.Combine(profileDirectory, FileName);
    }

    public string FilePath { get; }

    public string? Read() => File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;

    public void Write(string command)
    {
        ArgumentException.ThrowIfNullOrEmpty(command);
        File.WriteAllText(FilePath, command);
    }

    public void Delete() => File.Delete(FilePath);
}
#endif

/// <summary>Which startup list this copy of the application may use.</summary>
public static class StartupRegistryFactory
{
    /// <summary>
    /// Release: the user's real startup list. Debug: an isolated copy gets
    /// a file in its profile, and any other Debug copy gets nothing (null),
    /// so a development build can never be registered as the user's startup
    /// application by accident.
    /// </summary>
    public static IStartupRegistry? Create(string? isolatedDirectory)
    {
#if DEBUG
        return isolatedDirectory is null ? null : new IsolatedStartupRegistry(isolatedDirectory);
#else
        return new RunKeyStartupRegistry();
#endif
    }
}
