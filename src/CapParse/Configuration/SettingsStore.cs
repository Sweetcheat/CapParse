using System.IO;
using System.Text.RegularExpressions;

namespace CapParse.Configuration;

/// <summary>Who asked for a save.</summary>
public enum SettingsSaveKind
{
    /// <summary>
    /// The application on its own (the first-run presentation): it may only
    /// write where nothing can be lost.
    /// </summary>
    Automatic,

    /// <summary>
    /// The user, in the settings window: it may replace content that was not
    /// understood, after a backup of it.
    /// </summary>
    Explicit
}

/// <summary>The state of a save.</summary>
public enum SettingsSaveStatus
{
    /// <summary>Everything but the final rename was done: the save can be committed.</summary>
    Ready,

    /// <summary>The file holds the new settings.</summary>
    Saved,

    /// <summary>The file changed since the settings being saved were read from it.</summary>
    Conflict,

    /// <summary>An automatic save was refused, because something could be lost.</summary>
    Protected,

    /// <summary>The file could not be read, so it cannot be replaced safely.</summary>
    Inaccessible,

    /// <summary>Another instance is saving the settings.</summary>
    Busy,

    /// <summary>The backup could not be created, so the file was left as it is.</summary>
    BackupFailed,

    /// <summary>The file could not be written; its previous content is kept.</summary>
    WriteFailed
}

/// <summary>
/// The outcome of a save. <see cref="Snapshot"/> is the file now, when it is
/// known: the new one (saved) or the one that was found (conflict).
/// <see cref="BackupPath"/> is the backup that holds the replaced content.
/// </summary>
public sealed record SettingsSaveResult(
    SettingsSaveStatus Status,
    SettingsSnapshot? Snapshot = null,
    string? BackupPath = null);

/// <summary>
/// The only code that reads or writes the settings file.
///
/// A save names the snapshot its settings are based on, and replaces the
/// file only while it still holds exactly that content. Content that would
/// be discarded is first copied to a backup, which is created under another
/// name, verified, and only then given its final one. A save has two
/// phases: <see cref="Prepare"/> does everything that can fail (the checks,
/// the backup, the new file) and <see cref="PreparedSave.Commit"/> renames.
///
/// Instances of the application exclude each other with a lock file. Other
/// programs do not know it: for them, the content is compared again right
/// before the rename, and only the instant between the two is not covered.
/// </summary>
public sealed class SettingsStore
{
    private const int ReadAttempts = 3;
    private const int LockAttempts = 10;
    private const int RenameAttempts = 4;
    private const int RetryMilliseconds = 30;
    private const int MaxBackupNames = 100;

    private static readonly Regex TemporaryName = new(@"\.[0-9a-f]{32}\.tmp$");

    private readonly string _path;
    private readonly string _directory;
    private readonly SettingsFileSystem _files;

    public SettingsStore(string path)
        : this(path, new SettingsFileSystem())
    {
    }

    internal SettingsStore(string path, SettingsFileSystem files)
    {
        _path = Path.GetFullPath(path);
        _directory = Path.GetDirectoryName(_path)!;
        _files = files;
    }

    /// <summary>The settings file location: <c>%LOCALAPPDATA%\CapParse\settings.json</c>.</summary>
    public static string DefaultPath
        => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CapParse", "settings.json");

    /// <summary>Reads the file. It is never modified, and a failure never throws.</summary>
    public SettingsSnapshot Load()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                // The open itself tells a missing file from an inaccessible
                // one: File.Exists is false for both.
                return SettingsDocument.Parse(_files.Read(_path));
            }
            catch (Exception exception) when (SettingsFileSystem.IsMissing(exception))
            {
                return SettingsSnapshot.Missing;
            }
            catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
            {
                if (attempt == ReadAttempts || !SettingsFileSystem.IsSharingViolation(exception))
                {
                    return SettingsSnapshot.Inaccessible;
                }
            }

            _files.Wait(RetryMilliseconds);
        }
    }

    /// <summary>Prepares and commits a save in one step.</summary>
    public SettingsSaveResult Save(AppSettings settings, SettingsSnapshot basis, SettingsSaveKind kind)
    {
        using var prepared = Prepare(settings, basis, kind);
        return prepared.Commit();
    }

    /// <summary>
    /// Does everything of a save except replacing the file. The result must
    /// be disposed; while it is not, the other instances cannot save.
    /// </summary>
    public PreparedSave Prepare(AppSettings settings, SettingsSnapshot basis, SettingsSaveKind kind)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(basis);

        var lockFailure = TryLock(out var fileLock);
        try
        {
            var prepared = PrepareLocked(settings, basis, kind, lockFailure, fileLock);
            fileLock = null;
            return prepared;
        }
        finally
        {
            // Only when the preparation did not take it over.
            fileLock?.Dispose();
        }
    }

    private PreparedSave PrepareLocked(
        AppSettings settings,
        SettingsSnapshot basis,
        SettingsSaveKind kind,
        SettingsSaveStatus? lockFailure,
        IDisposable? fileLock)
    {
        PreparedSave Refuse(SettingsSaveStatus status, SettingsSnapshot? snapshot = null, string? backup = null)
            => new(this, new SettingsSaveResult(status, snapshot, backup), fileLock);

        var disk = Load();
        if (FindRefusal(disk, settings, basis, kind) is { } refusal)
        {
            return Refuse(refusal, refusal == SettingsSaveStatus.Conflict ? disk : null);
        }

        if (lockFailure is { } failure)
        {
            return Refuse(failure);
        }

        DeleteAbandonedTemporaries();

        // A file that vanished or was damaged since the basis was read is
        // written again from the basis, which still knows every property.
        var previous = disk.IsUsable ? disk : basis;
        var replaceIgnored = kind == SettingsSaveKind.Explicit && disk.IsUsable;
        var content = SettingsDocument.Compose(settings, previous, replaceIgnored);

        var written = SettingsDocument.Parse(content);
        if (!written.IsUsable || !written.Settings.HasSameValues(settings))
        {
            // The settings cannot be represented in the file.
            return Refuse(SettingsSaveStatus.WriteFailed);
        }

        string? backup = null;
        if (disk.Content is { } replaced && (!disk.IsUsable || (replaceIgnored && disk.IgnoredFields.Count > 0)))
        {
            backup = TryBackup(replaced);
            if (backup is null)
            {
                return Refuse(SettingsSaveStatus.BackupFailed);
            }
        }

        var temporary = TryWriteTemporary(content);
        return temporary is null
            ? Refuse(SettingsSaveStatus.WriteFailed, backup: backup)
            : new PreparedSave(
                this,
                new SettingsSaveResult(SettingsSaveStatus.Ready, written, backup),
                fileLock,
                disk,
                temporary);
    }

    private static SettingsSaveStatus? FindRefusal(
        SettingsSnapshot disk, AppSettings settings, SettingsSnapshot basis, SettingsSaveKind kind)
    {
        if (disk.Status == SettingsLoadStatus.Inaccessible)
        {
            return SettingsSaveStatus.Inaccessible;
        }

        var unchanged = disk.IsSameFileAs(basis);
        if (disk.IsUsable && !unchanged)
        {
            return SettingsSaveStatus.Conflict;
        }

        if (kind == SettingsSaveKind.Automatic)
        {
            var usable = disk.IsUsable || disk.Status == SettingsLoadStatus.Missing;
            var keepsIgnored = disk.IgnoredFields.All(field => field.SameValue(settings, disk.Settings));
            if (!unchanged || !usable || !keepsIgnored)
            {
                return SettingsSaveStatus.Protected;
            }
        }

        return null;
    }

    /// <summary>The second phase (see <see cref="PreparedSave.Commit"/>).</summary>
    internal SettingsSaveResult Commit(SettingsSaveResult ready, SettingsSnapshot replaced, string temporary)
    {
        for (var attempt = 1; ; attempt++)
        {
            var disk = Load();
            if (attempt > 1 && disk.IsSameFileAs(ready.Snapshot!))
            {
                // The rename was reported as failed, but it happened.
                return ready with { Status = SettingsSaveStatus.Saved };
            }

            if (!disk.IsSameFileAs(replaced))
            {
                return disk.Status == SettingsLoadStatus.Inaccessible
                    ? new SettingsSaveResult(SettingsSaveStatus.Inaccessible, null, ready.BackupPath)
                    : new SettingsSaveResult(SettingsSaveStatus.Conflict, disk, ready.BackupPath);
            }

            try
            {
                // Where there was no file, one that appears now is not replaced.
                _files.Move(temporary, _path, replace: replaced.Content is not null);
                return ready with { Status = SettingsSaveStatus.Saved };
            }
            catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
            {
                // Typically a scanner that is looking at one of the files.
                if (attempt == RenameAttempts)
                {
                    return new SettingsSaveResult(SettingsSaveStatus.WriteFailed, null, ready.BackupPath);
                }
            }

            _files.Wait(RetryMilliseconds);
        }
    }

    internal void DeleteTemporary(string path)
    {
        try
        {
            _files.Delete(path);
        }
        catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
        {
            // Harmless: the next save deletes it.
        }
    }

    private SettingsSaveStatus? TryLock(out IDisposable? fileLock)
    {
        fileLock = null;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                _files.CreateDirectory(_directory);
                fileLock = _files.OpenLock(_path + ".lock");
                return null;
            }
            catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
            {
                if (!SettingsFileSystem.IsSharingViolation(exception))
                {
                    return SettingsSaveStatus.WriteFailed;
                }

                if (attempt == LockAttempts)
                {
                    return SettingsSaveStatus.Busy;
                }
            }

            _files.Wait(RetryMilliseconds);
        }
    }

    /// <summary>
    /// Makes sure a backup with exactly this content exists and returns its
    /// path, or null. A file that has the name of a backup is always
    /// complete, and is never replaced.
    /// </summary>
    private string? TryBackup(byte[] content)
    {
        try
        {
            // A save that is tried again needs no second copy.
            foreach (var existing in _files.List(_directory, Path.GetFileName(_path) + ".*.bak"))
            {
                if (Holds(existing, content))
                {
                    return existing;
                }
            }
        }
        catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
        {
            // A new backup does not depend on the older ones.
        }

        var temporary = TryWriteTemporary(content);
        if (temporary is null)
        {
            return null;
        }

        try
        {
            var stem = $"{_path}.{_files.Now:yyyyMMdd-HHmmss}";
            for (var number = 1; number <= MaxBackupNames; number++)
            {
                var candidate = number == 1 ? $"{stem}.bak" : $"{stem}-{number}.bak";
                try
                {
                    _files.Move(temporary, candidate, replace: false);
                    return Holds(candidate, content) ? candidate : null;
                }
                catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
                {
                    if (!Path.Exists(candidate))
                    {
                        return null;
                    }

                    // The name is taken: the next one.
                }
            }

            return null;
        }
        finally
        {
            DeleteTemporary(temporary);
        }
    }

    /// <summary>Writes a new file next to the settings and verifies it; null when that failed.</summary>
    private string? TryWriteTemporary(byte[] content)
    {
        var temporary = $"{_path}.{Guid.NewGuid():N}.tmp";
        var complete = false;
        try
        {
            _files.WriteNew(temporary, content);
            complete = Holds(temporary, content);
            return complete ? temporary : null;
        }
        catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
        {
            return null;
        }
        finally
        {
            if (!complete)
            {
                DeleteTemporary(temporary);
            }
        }
    }

    private bool Holds(string path, byte[] content)
    {
        try
        {
            return _files.Read(path).AsSpan().SequenceEqual(content);
        }
        catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes what an interrupted save left behind. Under the lock no save
    /// is in progress, and a temporary never holds the only copy of
    /// anything: it is a copy of the file, or settings that were never
    /// reported as saved.
    /// </summary>
    private void DeleteAbandonedTemporaries()
    {
        try
        {
            foreach (var file in _files.List(_directory, Path.GetFileName(_path) + ".*.tmp"))
            {
                if (TemporaryName.IsMatch(file))
                {
                    DeleteTemporary(file);
                }
            }
        }
        catch (Exception exception) when (SettingsFileSystem.IsFailure(exception))
        {
            // Harmless: the next save tries again.
        }
    }
}

/// <summary>
/// A save whose only remaining step is the rename — or one that was refused
/// or failed, which <see cref="Commit"/> then simply reports. Disposing it
/// without a commit leaves the file as it was.
/// </summary>
public sealed class PreparedSave : IDisposable
{
    private readonly SettingsStore _store;
    private readonly SettingsSnapshot? _replaced;
    private readonly IDisposable? _lock;
    private string? _temporary;

    internal PreparedSave(
        SettingsStore store,
        SettingsSaveResult result,
        IDisposable? fileLock,
        SettingsSnapshot? replaced = null,
        string? temporary = null)
    {
        _store = store;
        Result = result;
        _lock = fileLock;
        _replaced = replaced;
        _temporary = temporary;
    }

    public SettingsSaveResult Result { get; private set; }

    /// <summary>Replaces the file. Anything but a ready save is returned as it is.</summary>
    public SettingsSaveResult Commit()
    {
        if (Result.Status == SettingsSaveStatus.Ready)
        {
            Result = _store.Commit(Result, _replaced!, _temporary!);
            if (Result.Status == SettingsSaveStatus.Saved)
            {
                _temporary = null;
            }
        }

        return Result;
    }

    public void Dispose()
    {
        if (_temporary is { } temporary)
        {
            _temporary = null;
            _store.DeleteTemporary(temporary);
        }

        _lock?.Dispose();
    }
}
