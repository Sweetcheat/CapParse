using System.IO;

namespace CapParse.Configuration;

/// <summary>
/// Decides which settings file the application uses. In a Release build it
/// is always the user's (<see cref="SettingsStore.DefaultPath"/>).
///
/// A Debug build can be isolated from the user's settings, to validate the
/// real application safely: a file named <c>CapParse.isolated</c> next to
/// the executable holds the full path of the directory to use instead. It
/// is a property of that copy of the application, however it is started,
/// and it fails closed: a marker that cannot be honored prevents the
/// application from starting, instead of falling back to the user's file.
/// </summary>
internal static class SettingsLocation
{
#if DEBUG
    internal const string MarkerName = "CapParse.isolated";

    // A second copy of the marker, inside the isolated directory, so that a
    // mistyped path can never select a directory that was not made for it.
    internal const string ProfileMarkerName = "CapParse.isolated-profile";

    /// <summary>The isolated directory of this copy of the application, or null.</summary>
    public static string? IsolatedDirectory { get; } = FindIsolatedDirectory(AppContext.BaseDirectory);

    public static string SettingsPath => PathFor(IsolatedDirectory);

    /// <summary>The settings file of the copy of the application in that directory.</summary>
    internal static string ResolvePath(string applicationDirectory)
        => PathFor(FindIsolatedDirectory(applicationDirectory));

    private static string PathFor(string? isolatedDirectory)
        => isolatedDirectory is null
            ? SettingsStore.DefaultPath
            : Path.Combine(isolatedDirectory, "settings.json");

    internal static string? FindIsolatedDirectory(string applicationDirectory)
    {
        if (ReadMarker(applicationDirectory) is not { } content)
        {
            return null;
        }

        var directory = content.Trim();
        if (!Path.IsPathFullyQualified(directory))
        {
            throw new InvalidOperationException($"{MarkerName}: '{directory}' is not a full path.");
        }

        directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        var users = Path.GetDirectoryName(SettingsStore.DefaultPath)!;
        if (directory.Equals(users, StringComparison.OrdinalIgnoreCase)
            || directory.StartsWith(users + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{MarkerName}: the user's settings directory cannot be used.");
        }

        // A link could lead anywhere, including to the user's directory.
        for (var current = new DirectoryInfo(directory); current is not null; current = current.Parent)
        {
            if (!current.Exists || current.LinkTarget is not null)
            {
                throw new InvalidOperationException($"{MarkerName}: '{current.FullName}' is missing or a link.");
            }
        }

        var settings = new FileInfo(Path.Combine(directory, "settings.json"));
        if (settings.LinkTarget is not null || !File.Exists(Path.Combine(directory, ProfileMarkerName)))
        {
            throw new InvalidOperationException($"{MarkerName}: '{directory}' is not an isolated profile.");
        }

        return directory;
    }

    /// <summary>
    /// The content of the marker, or null when there is none. Its absence
    /// has to be proved: an existence check also answers "no" when access
    /// is denied. It is absent only if opening it says so and the directory
    /// can be listed and does not have it (a link to nothing cannot be
    /// opened either). Any other failure is thrown.
    /// </summary>
    private static string? ReadMarker(string applicationDirectory)
    {
        try
        {
            return File.ReadAllText(Path.Combine(applicationDirectory, MarkerName));
        }
        catch (FileNotFoundException)
        {
            if (Directory.EnumerateFileSystemEntries(applicationDirectory, MarkerName).Any())
            {
                throw;
            }

            return null;
        }
    }
#else
    public static string SettingsPath => SettingsStore.DefaultPath;
#endif
}
