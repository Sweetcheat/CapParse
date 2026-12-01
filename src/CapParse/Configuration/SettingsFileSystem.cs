using System.IO;

namespace CapParse.Configuration;

/// <summary>
/// The file operations of <see cref="SettingsStore"/>. The members are
/// virtual so the tests can make any of them fail, or stop in the middle of
/// a save, which real files cannot do reliably.
/// </summary>
internal class SettingsFileSystem
{
    /// <summary>Far above any real settings file: a larger one is not read into memory.</summary>
    internal const int MaxLength = 4 * 1024 * 1024;

    public virtual byte[] Read(string path)
    {
        // No writer is tolerated while reading, so a file that is being
        // written is never read by halves.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (stream.Length > MaxLength)
        {
            throw new IOException("The settings file is too large.");
        }

        var content = new byte[stream.Length];
        stream.ReadExactly(content);
        return content;
    }

    /// <summary>Creates a new file (an existing one is never replaced) and flushes it to the disk.</summary>
    public virtual void WriteNew(string path, byte[] content)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(content);
        stream.Flush(flushToDisk: true);
    }

    /// <summary>A rename within a directory; with <paramref name="replace"/>, over an existing file.</summary>
    public virtual void Move(string source, string target, bool replace) => File.Move(source, target, replace);

    public virtual void Delete(string path) => File.Delete(path);

    public virtual void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public virtual string[] List(string directory, string pattern) => Directory.GetFiles(directory, pattern);

    /// <summary>Opens the lock file exclusively; the operating system releases it if the process dies.</summary>
    public virtual IDisposable OpenLock(string path)
        => new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    public virtual void Wait(int milliseconds) => Thread.Sleep(milliseconds);

    public virtual DateTime Now => DateTime.Now;

    internal static bool IsFailure(Exception exception)
        => exception is IOException or UnauthorizedAccessException or System.Security.SecurityException;

    /// <summary>Another process holds the file: the failure may pass in a moment.</summary>
    internal static bool IsSharingViolation(Exception exception)
        => exception is IOException && (exception.HResult & 0xFFFF) is 32 or 33;

    internal static bool IsMissing(Exception exception)
        => exception is FileNotFoundException or DirectoryNotFoundException;
}
