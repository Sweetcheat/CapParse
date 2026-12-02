using System.IO;
using System.Security;
using CapParse.Platform;

namespace CapParse.Configuration;

/// <summary>What Windows has for CapParse in its startup list right now.</summary>
public enum StartupRegistrationState
{
    /// <summary>No entry.</summary>
    NotRegistered,

    /// <summary>The entry starts this executable, minimized.</summary>
    Registered,

    /// <summary>
    /// CapParse's entry exists but starts something else: an executable
    /// that was moved or replaced, or another command line.
    /// </summary>
    Stale,

    /// <summary>The startup list could not be read.</summary>
    Unreadable,

    /// <summary>This copy of the application may not use the startup list (a Debug build).</summary>
    Unavailable
}

/// <summary>
/// The outcome of bringing the startup entry in line with what is wanted:
/// whether it now is, the state found afterwards, and the user-facing
/// explanation of a failure.
/// </summary>
public sealed record StartupSyncResult(bool Succeeded, StartupRegistrationState State, string? Message);

/// <summary>
/// The single owner of CapParse's Windows startup entry: it knows which
/// command line starts this executable minimized, reads what is registered,
/// and changes only CapParse's own value. It knows nothing of the settings:
/// the user's preference lives in <see cref="AppSettings.StartWithWindowsEnabled"/>,
/// and a preference is never taken as proof that the entry exists.
/// </summary>
public sealed class WindowsStartupManager
{
    /// <summary>The argument that marks a launch by Windows at sign-in.</summary>
    public const string AutostartArgument = "--autostart";

    private const string UnavailableMessage =
        "A inicialização com o Windows não está disponível nesta cópia de desenvolvimento do CapParse.";

    private readonly IStartupRegistry? _registry;

    /// <param name="registry">
    /// The startup list, or null when this copy may not use it.
    /// </param>
    /// <param name="executablePath">
    /// The running executable (<c>Environment.ProcessPath</c>), so the entry
    /// never depends on the working directory.
    /// </param>
    public WindowsStartupManager(IStartupRegistry? registry, string? executablePath, Func<string, bool>? fileExists = null)
    {
        _registry = registry;
        ExpectedCommand = CommandFor(executablePath, fileExists ?? File.Exists);
    }

    public bool IsAvailable => _registry is not null;

    /// <summary>
    /// The command line that starts this executable minimized, or null when
    /// the executable cannot be registered (unknown, not an .exe, run
    /// through the <c>dotnet</c> host, or missing).
    /// </summary>
    public string? ExpectedCommand { get; }

    public StartupRegistrationState GetState()
    {
        if (_registry is null)
        {
            return StartupRegistrationState.Unavailable;
        }

        return TryRead(out var current) ? Classify(current) : StartupRegistrationState.Unreadable;
    }

    /// <summary>
    /// Makes the entry exist (starting this executable) or not exist. Does
    /// nothing when it already is so; replaces a stale entry rather than
    /// adding a second one; removes only CapParse's value; and verifies the
    /// result by reading it back. A write that cannot be verified is undone,
    /// as far as possible, to what was there before.
    /// </summary>
    public StartupSyncResult Apply(bool enabled)
    {
        if (_registry is null)
        {
            return new StartupSyncResult(false, StartupRegistrationState.Unavailable, UnavailableMessage);
        }

        if (!TryRead(out var before))
        {
            return Failed(StartupRegistrationState.Unreadable,
                "Não foi possível ler a lista de inicialização do Windows.");
        }

        if (enabled)
        {
            if (ExpectedCommand is not { } command)
            {
                return Failed(Classify(before),
                    "O local do executável do CapParse não pôde ser determinado; a inicialização com o Windows não foi alterada.");
            }

            if (Matches(before, command))
            {
                return new StartupSyncResult(true, StartupRegistrationState.Registered, null);
            }

            return Change(() => _registry.Write(command), before, expected: command,
                "Não foi possível adicionar o CapParse à inicialização do Windows.");
        }

        if (before is null)
        {
            return new StartupSyncResult(true, StartupRegistrationState.NotRegistered, null);
        }

        return Change(_registry.Delete, before, expected: null,
            "Não foi possível remover o CapParse da inicialização do Windows.");
    }

    /// <summary>The command line for an executable, or null when it cannot be registered.</summary>
    internal static string? CommandFor(string? executablePath, Func<string, bool> fileExists)
    {
        if (string.IsNullOrWhiteSpace(executablePath)
            || !Path.IsPathFullyQualified(executablePath)
            || executablePath.Contains('"')
            || !string.Equals(Path.GetExtension(executablePath), ".exe", StringComparison.OrdinalIgnoreCase)
            // Started as "dotnet CapParse.dll": registering the host would
            // start the wrong program.
            || string.Equals(Path.GetFileName(executablePath), "dotnet.exe", StringComparison.OrdinalIgnoreCase)
            || !fileExists(executablePath))
        {
            return null;
        }

        // Quoted, so a path with spaces is one argument.
        return $"\"{executablePath}\" {AutostartArgument}";
    }

    private StartupSyncResult Change(Action change, string? before, string? expected, string failure)
    {
        try
        {
            change();
        }
        catch (Exception exception) when (IsFailure(exception))
        {
            return Failed(TryRead(out var now) ? Classify(now) : StartupRegistrationState.Unreadable, failure);
        }

        if (TryRead(out var after) && Matches(after, expected))
        {
            return new StartupSyncResult(true, Classify(after), null);
        }

        // The change did not take: put back what was there.
        try
        {
            if (before is null)
            {
                _registry!.Delete();
            }
            else
            {
                _registry!.Write(before);
            }
        }
        catch (Exception exception) when (IsFailure(exception))
        {
            // Reported through the state read below.
        }

        return Failed(TryRead(out var restored) ? Classify(restored) : StartupRegistrationState.Unreadable, failure);
    }

    private StartupRegistrationState Classify(string? current)
    {
        if (current is null)
        {
            return StartupRegistrationState.NotRegistered;
        }

        return ExpectedCommand is { } command && Matches(current, command)
            ? StartupRegistrationState.Registered
            : StartupRegistrationState.Stale;
    }

    private bool TryRead(out string? value)
    {
        try
        {
            value = _registry!.Read();
            return true;
        }
        catch (Exception exception) when (IsFailure(exception))
        {
            value = null;
            return false;
        }
    }

    // Windows paths are case-insensitive.
    private static bool Matches(string? current, string? expected)
        => string.Equals(current?.Trim(), expected, StringComparison.OrdinalIgnoreCase);

    private static StartupSyncResult Failed(StartupRegistrationState state, string message)
        => new(false, state, message);

    private static bool IsFailure(Exception exception)
        => exception is IOException or UnauthorizedAccessException or SecurityException;
}
