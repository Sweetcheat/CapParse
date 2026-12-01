using System.IO;
using System.Text;
using CapParse.Configuration;
using static CapParse.Tests.SettingsTestDirectory;

namespace CapParse.Tests;

// The protection of the settings file against loss, on real files in a
// temporary directory.
public class SettingsStoreTests : IDisposable
{
    private readonly SettingsTestDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private string FirstBackup => _directory.SettingsPath + ".20261201-140501.bak";

    private static AppSettings With(SettingsSnapshot snapshot, ThemePreference theme = ThemePreference.Dark)
    {
        var settings = snapshot.Settings.Clone();
        settings.ThemePreference = theme;
        return settings;
    }

    // --------------------------------------------------------------------
    // Load
    // --------------------------------------------------------------------

    [Fact]
    public void Load_ReportsWhatTheFileIs_AndNeverTouchesIt()
    {
        Assert.Equal(SettingsLoadStatus.Missing, _directory.Store().Load().Status);
        Assert.Empty(Directory.GetFileSystemEntries(_directory.Root));
        Assert.Equal(
            SettingsLoadStatus.Missing,
            new SettingsStore(Path.Combine(_directory.Root, "absent", "settings.json")).Load().Status);

        foreach (var (content, status) in new[]
        {
            (ValidJson, SettingsLoadStatus.Loaded),
            (LegacyJson, SettingsLoadStatus.Loaded),
            (DegradedJson, SettingsLoadStatus.Degraded),
            (InvalidJson, SettingsLoadStatus.Invalid),
            (UnsupportedJson, SettingsLoadStatus.UnsupportedVersion)
        })
        {
            var original = _directory.Write(content);
            Assert.Equal(status, _directory.Store().Load().Status);
            _directory.AssertUntouched(original);
        }
    }

    [Fact]
    public void Load_AccessDenied_IsInaccessible_NotMissing()
    {
        // Opening a directory as a file is an access-denied failure, for
        // which File.Exists answers false.
        Directory.CreateDirectory(_directory.SettingsPath);
        Assert.Equal(SettingsLoadStatus.Inaccessible, _directory.Store().Load().Status);
    }

    [Fact]
    public void Load_LockedFile_IsTriedAgain_AndThenInaccessible()
    {
        _directory.Write(ValidJson);
        var files = new FaultyFileSystem();
        using (_directory.Lock())
        {
            Assert.Equal(SettingsLoadStatus.Inaccessible, _directory.Store(files).Load().Status);
        }

        Assert.Equal(3, files.Operations.Count);

        // Released between two attempts.
        var held = _directory.Lock();
        var passing = new FaultyFileSystem();
        passing.Before = (_, _) =>
        {
            if (passing.Operations.Count == 2)
            {
                held.Dispose();
            }
        };
        Assert.Equal(SettingsLoadStatus.Loaded, _directory.Store(passing).Load().Status);
    }

    [Fact]
    public void Load_FileOpenForWriting_IsInaccessible_NotReadByHalves()
    {
        _directory.Write(ValidJson);
        using var writer = new FileStream(
            _directory.SettingsPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);

        Assert.Equal(SettingsLoadStatus.Inaccessible, _directory.Store().Load().Status);
    }

    [Fact]
    public void Load_HugeFile_IsInaccessible_AndNeverReplaced()
    {
        File.WriteAllBytes(_directory.SettingsPath, new byte[SettingsFileSystem.MaxLength + 1]);
        var store = _directory.Store();
        var snapshot = store.Load();

        Assert.Equal(SettingsLoadStatus.Inaccessible, snapshot.Status);
        Assert.Equal(
            SettingsSaveStatus.Inaccessible,
            store.Save(new AppSettings(), snapshot, SettingsSaveKind.Explicit).Status);
        Assert.Equal(SettingsFileSystem.MaxLength + 1, new FileInfo(_directory.SettingsPath).Length);
    }

    // --------------------------------------------------------------------
    // Saves
    // --------------------------------------------------------------------

    [Theory]
    [InlineData(SettingsSaveKind.Automatic)]
    [InlineData(SettingsSaveKind.Explicit)]
    public void Save_NewInstallation_CreatesTheFile_AndItsDirectory(SettingsSaveKind kind)
    {
        var path = Path.Combine(_directory.Root, "new", "sub", "settings.json");
        var store = new SettingsStore(path);
        var settings = new AppSettings { ThemePreference = ThemePreference.Dark };

        var result = store.Save(settings, store.Load(), kind);

        Assert.Equal(SettingsSaveStatus.Saved, result.Status);
        Assert.True(store.Load().Settings.HasSameValues(settings));
        Assert.True(store.Load().IsSameFileAs(result.Snapshot!));
    }

    [Theory]
    [InlineData(SettingsSaveKind.Automatic)]
    [InlineData(SettingsSaveKind.Explicit)]
    public void Save_KnownFile_SavesWithoutABackup_Repeatedly(SettingsSaveKind kind)
    {
        _directory.Write(ValidJson.Replace("{ \"Version\"", "{ \"Future\": 1.50, \"Version\""));
        var store = _directory.Store();
        var snapshot = store.Load();

        foreach (var theme in new[] { ThemePreference.Dark, ThemePreference.Light })
        {
            var result = store.Save(With(snapshot, theme), snapshot, kind);
            Assert.Equal(SettingsSaveStatus.Saved, result.Status);
            Assert.Null(result.BackupPath);
            snapshot = result.Snapshot!;
        }

        Assert.Equal(ThemePreference.Light, store.Load().Settings.ThemePreference);
        Assert.Equal(new HotkeySetting(2, 67), store.Load().Settings.DirectCopyImageHotkey);
        Assert.Contains("1.50", Encoding.UTF8.GetString(_directory.Content()));
        Assert.Empty(_directory.Backups());
        Assert.Empty(_directory.Temporaries());
    }

    [Theory]
    [InlineData(InvalidJson)]
    [InlineData(UnsupportedJson)]
    [InlineData("")]
    [InlineData(NestedDuplicateJson)]
    [InlineData(DegradedJson)]
    public void ExplicitSave_ContentThatWouldBeDiscarded_IsBackedUpExactly_Once(string content)
    {
        var original = _directory.Write(content);
        var store = _directory.Store(new FaultyFileSystem());
        var snapshot = store.Load();

        var result = store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit);

        Assert.Equal(SettingsSaveStatus.Saved, result.Status);
        Assert.Equal(FirstBackup, result.BackupPath);
        Assert.Equal(original, File.ReadAllBytes(FirstBackup));
        Assert.Equal(SettingsLoadStatus.Loaded, store.Load().Status);
        Assert.Equal(ThemePreference.Dark, store.Load().Settings.ThemePreference);

        var second = store.Save(With(result.Snapshot!, ThemePreference.Light), result.Snapshot!, SettingsSaveKind.Explicit);
        Assert.Null(second.BackupPath);
        Assert.Single(_directory.Backups());
    }

    [Fact]
    public void ExplicitSave_DegradedFile_KeepsTheUnknownProperties()
    {
        _directory.Write(DegradedJson);
        var store = _directory.Store();
        var snapshot = store.Load();

        store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit);

        Assert.Contains("1.50", Encoding.UTF8.GetString(_directory.Content()));
    }

    [Fact]
    public void AutomaticSave_DegradedFile_KeepsEveryValueThatWasNotUnderstood()
    {
        _directory.Write(DegradedJson.Replace("\"FirstRunPresented\": true, ", ""));
        var store = _directory.Store();
        var snapshot = store.Load();
        var settings = snapshot.Settings.Clone();
        settings.FirstRunPresented = true;

        Assert.Equal(
            SettingsSaveStatus.Saved,
            store.Save(settings, snapshot, SettingsSaveKind.Automatic).Status);

        var after = store.Load();
        Assert.True(after.Settings.FirstRunPresented);
        Assert.Equal(snapshot.Ignored, after.Ignored);
        var json = Encoding.UTF8.GetString(_directory.Content());
        Assert.Contains("sepia", json);
        Assert.Contains("1.50", json);
    }

    [Fact]
    public void AutomaticSave_ThatWouldReplaceAValueThatWasNotUnderstood_IsRefused()
    {
        var original = _directory.Write(DegradedJson);
        var store = _directory.Store();
        var snapshot = store.Load();

        Assert.Equal(
            SettingsSaveStatus.Protected,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Automatic).Status);
        _directory.AssertUntouched(original);
    }

    [Theory]
    [InlineData(InvalidJson)]
    [InlineData(UnsupportedJson)]
    [InlineData("")]
    [InlineData(NestedDuplicateJson)]
    public void AutomaticSave_UnusableFile_IsRefused(string content)
    {
        var original = _directory.Write(content);
        var store = _directory.Store();
        var snapshot = store.Load();

        Assert.Equal(
            SettingsSaveStatus.Protected,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Automatic).Status);
        _directory.AssertUntouched(original);
    }

    [Fact]
    public void AutomaticSave_FileThatIsGoneOrDamagedSinceTheLoad_IsRefused()
    {
        _directory.Write(ValidJson);
        var store = _directory.Store();
        var snapshot = store.Load();

        var damaged = _directory.Write(InvalidJson);
        Assert.Equal(
            SettingsSaveStatus.Protected,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Automatic).Status);
        _directory.AssertUntouched(damaged);

        File.Delete(_directory.SettingsPath);
        Assert.Equal(
            SettingsSaveStatus.Protected,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Automatic).Status);
        Assert.False(File.Exists(_directory.SettingsPath));
    }

    [Fact]
    public void ExplicitSave_FileThatIsGoneOrDamagedSinceTheLoad_KeepsEverythingTheBasisKnew()
    {
        _directory.Write(DegradedJson);
        var store = _directory.Store();
        var snapshot = store.Load();

        File.Delete(_directory.SettingsPath);
        Assert.Equal(
            SettingsSaveStatus.Saved,
            store.Save(snapshot.Settings, snapshot, SettingsSaveKind.Explicit).Status);
        Assert.Equal(snapshot.Ignored, store.Load().Ignored);

        var damaged = _directory.Write(InvalidJson);
        var result = store.Save(snapshot.Settings, snapshot, SettingsSaveKind.Explicit);
        Assert.Equal(SettingsSaveStatus.Saved, result.Status);
        Assert.Equal(damaged, File.ReadAllBytes(result.BackupPath!));
        Assert.Equal(snapshot.Ignored, store.Load().Ignored);
        Assert.Contains("1.50", Encoding.UTF8.GetString(_directory.Content()));
    }

    [Fact]
    public void Save_FileThatCannotBeRead_IsRefused_AndWorksOnceReleased()
    {
        var original = _directory.Write(ValidJson);
        var store = _directory.Store(new FaultyFileSystem());
        var snapshot = store.Load();

        using (_directory.Lock())
        {
            Assert.Equal(
                SettingsSaveStatus.Inaccessible,
                store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
        }

        _directory.AssertUntouched(original);
        Assert.Equal(
            SettingsSaveStatus.Saved,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
    }

    [Fact]
    public void Save_ReadOnlyFile_FailsAndKeepsTheContent()
    {
        var original = _directory.Write(ValidJson);
        var store = _directory.Store(new FaultyFileSystem());
        var snapshot = store.Load();
        File.SetAttributes(_directory.SettingsPath, FileAttributes.ReadOnly);
        try
        {
            Assert.Equal(
                SettingsSaveStatus.WriteFailed,
                store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
            _directory.AssertUntouched(original);
        }
        finally
        {
            File.SetAttributes(_directory.SettingsPath, FileAttributes.Normal);
        }
    }

    [Fact]
    public void Save_SettingsTheFileCannotRepresent_FailInsteadOfBeingSavedAsSomethingElse()
    {
        var original = _directory.Write(ValidJson);
        var store = _directory.Store();
        var snapshot = store.Load();
        var settings = snapshot.Settings.Clone();

        settings.DirectSaveFolder = "\ud800";
        Assert.Equal(
            SettingsSaveStatus.WriteFailed,
            store.Save(settings, snapshot, SettingsSaveKind.Explicit).Status);

        settings.DirectSaveFolder = string.Empty;
        settings.CaptureHotkey = new HotkeySetting(0, 0);
        Assert.Equal(
            SettingsSaveStatus.WriteFailed,
            store.Save(settings, snapshot, SettingsSaveKind.Explicit).Status);
        _directory.AssertUntouched(original);
    }

    [Fact]
    public void Prepare_ThatIsNotCommitted_LeavesTheFileAsItWas()
    {
        var original = _directory.Write(ValidJson);
        var store = _directory.Store();
        var snapshot = store.Load();

        using (var prepared = store.Prepare(With(snapshot), snapshot, SettingsSaveKind.Explicit))
        {
            Assert.Equal(SettingsSaveStatus.Ready, prepared.Result.Status);
            Assert.Equal(original, _directory.Content());
        }

        _directory.AssertUntouched(original);
    }

    // --------------------------------------------------------------------
    // Concurrency
    // --------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData(InvalidJson)]
    [InlineData(ValidJson)]
    public void Save_ValidSettingsThatAppearedSinceTheLoad_AreAConflict_NotReplaced(string? before)
    {
        if (before is not null)
        {
            _directory.Write(before);
        }

        var store = _directory.Store();
        var snapshot = store.Load();
        var external = _directory.Write(LegacyJson);

        foreach (var kind in new[] { SettingsSaveKind.Automatic, SettingsSaveKind.Explicit })
        {
            var result = store.Save(With(snapshot), snapshot, kind);
            Assert.Equal(SettingsSaveStatus.Conflict, result.Status);
            Assert.Equal(external, result.Snapshot!.Content);
            _directory.AssertUntouched(external);
        }
    }

    [Fact]
    public void Save_FileThatBecameReadableSinceTheLoad_IsAConflict_NotReplacedByTheDefaults()
    {
        var original = _directory.Write(ValidJson);
        var store = _directory.Store(new FaultyFileSystem());
        SettingsSnapshot snapshot;
        using (_directory.Lock())
        {
            snapshot = store.Load();
        }

        Assert.Equal(
            SettingsSaveStatus.Conflict,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
        _directory.AssertUntouched(original);
    }

    [Theory]
    [InlineData(ValidJson, "write")]
    [InlineData(InvalidJson, "write")]
    [InlineData(InvalidJson, "move")]
    [InlineData(DegradedJson, "move")]
    [InlineData(null, "write")]
    public void Save_FileChangedByAnotherProgramDuringTheSave_IsNotReplaced(string? before, string moment)
    {
        if (before is not null)
        {
            _directory.Write(before);
        }

        // The other program saves right before the first file is written,
        // or right before the backup gets its name: after the first reading.
        byte[]? external = null;
        var files = new FaultyFileSystem();
        files.Before = (operation, _) =>
        {
            if (operation == moment && external is null)
            {
                external = _directory.Write(LegacyJson);
            }
        };
        var store = _directory.Store(files);
        var snapshot = store.Load();

        var result = store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit);

        Assert.Equal(SettingsSaveStatus.Conflict, result.Status);
        Assert.NotNull(external);
        Assert.Equal(external, _directory.Content());
        Assert.Empty(_directory.Temporaries());
    }

    [Fact]
    public void Save_FileThatAppearsInTheLastInstant_IsNotReplaced()
    {
        // After the last comparison: only the rename itself can refuse.
        byte[]? external = null;
        var files = new FaultyFileSystem();
        files.Before = (operation, _) =>
        {
            if (operation == "move")
            {
                external ??= _directory.Write(ValidJson);
            }
        };
        var store = _directory.Store(files);

        var result = store.Save(new AppSettings(), store.Load(), SettingsSaveKind.Explicit);

        Assert.Equal(SettingsSaveStatus.Conflict, result.Status);
        Assert.Equal(external, _directory.Content());
    }

    [Fact]
    public void Save_WhileAnotherInstanceIsSaving_IsBusy_AndWorksAfterwards()
    {
        var original = _directory.Write(ValidJson);
        var first = _directory.Store();
        var second = _directory.Store(new FaultyFileSystem());
        var snapshot = first.Load();

        using (first.Prepare(With(snapshot), snapshot, SettingsSaveKind.Explicit))
        {
            Assert.Equal(
                SettingsSaveStatus.Busy,
                second.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);

            // The other instance's unfinished file was not taken as abandoned.
            Assert.Single(_directory.Temporaries());
        }

        _directory.AssertUntouched(original);
        Assert.Equal(
            SettingsSaveStatus.Saved,
            second.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
    }

    [Fact]
    public void TwoInstances_TheSecondSaveIsAConflict()
    {
        _directory.Write(ValidJson);
        var first = _directory.Store();
        var second = _directory.Store();
        var firstBasis = first.Load();
        var secondBasis = second.Load();

        var saved = first.Save(With(firstBasis), firstBasis, SettingsSaveKind.Explicit);
        var result = second.Save(
            With(secondBasis, ThemePreference.Light), secondBasis, SettingsSaveKind.Explicit);

        Assert.Equal(SettingsSaveStatus.Conflict, result.Status);
        Assert.True(result.Snapshot!.IsSameFileAs(saved.Snapshot!));
        Assert.Equal(ThemePreference.Dark, first.Load().Settings.ThemePreference);
    }

    [Fact]
    public async Task ManyConcurrentInstances_NeverLoseAnUpdate()
    {
        // Every instance adds its own letter to the latest value it read;
        // a lost update would lose a letter that was reported as saved.
        _directory.Write(ValidJson);
        const int instances = 6;
        const int updates = 8;

        await Task.WhenAll(Enumerable.Range(0, instances).Select(instance => Task.Run(() =>
        {
            var store = _directory.Store();
            for (var done = 0; done < updates;)
            {
                var snapshot = store.Load();
                if (!snapshot.IsUsable)
                {
                    Assert.Equal(SettingsLoadStatus.Inaccessible, snapshot.Status);
                    continue;
                }

                var settings = snapshot.Settings.Clone();
                settings.DirectSaveFolder += (char)('a' + instance);
                var result = store.Save(settings, snapshot, SettingsSaveKind.Explicit);
                if (result.Status == SettingsSaveStatus.Saved)
                {
                    done++;
                }
            }
        })));

        var folder = _directory.Store().Load().Settings.DirectSaveFolder["C:\\x".Length..];
        Assert.Equal(instances * updates, folder.Length);
        Assert.All(folder.GroupBy(c => c), letters => Assert.Equal(updates, letters.Count()));
        Assert.Empty(_directory.Temporaries());
        Assert.Empty(_directory.Backups());
    }

    // --------------------------------------------------------------------
    // Backups
    // --------------------------------------------------------------------

    [Fact]
    public void Backup_NeverReplacesAnotherOne()
    {
        var original = _directory.Write(InvalidJson);
        File.WriteAllText(FirstBackup, "older");
        Directory.CreateDirectory(_directory.SettingsPath + ".20261201-140501-2.bak");
        var store = _directory.Store(new FaultyFileSystem());
        var snapshot = store.Load();

        var result = store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit);

        Assert.Equal(_directory.SettingsPath + ".20261201-140501-3.bak", result.BackupPath);
        Assert.Equal(original, File.ReadAllBytes(result.BackupPath!));
        Assert.Equal("older", File.ReadAllText(FirstBackup));
    }

    [Fact]
    public void Backup_WithNoFreeName_RefusesTheSave()
    {
        var original = _directory.Write(InvalidJson);
        for (var i = 1; i <= 100; i++)
        {
            File.WriteAllText(
                _directory.SettingsPath + (i == 1 ? ".20261201-140501.bak" : $".20261201-140501-{i}.bak"), "older");
        }

        var store = _directory.Store(new FaultyFileSystem());
        var snapshot = store.Load();

        Assert.Equal(
            SettingsSaveStatus.BackupFailed,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
        Assert.Equal(original, _directory.Content());
        Assert.All(_directory.Backups(), backup => Assert.Equal("older", File.ReadAllText(backup)));
        Assert.Empty(_directory.Temporaries());
    }

    [Fact]
    public void Backup_OfTheSameContent_IsReusedWhenTheSaveIsTriedAgain()
    {
        _directory.Write(InvalidJson);
        var files = new FaultyFileSystem();
        files.Before = (operation, path) =>
        {
            if (operation == "move" && path == _directory.SettingsPath)
            {
                throw new IOException("disk full");
            }
        };
        var store = _directory.Store(files);
        var snapshot = store.Load();

        for (var i = 0; i < 3; i++)
        {
            var failed = store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit);
            Assert.Equal(SettingsSaveStatus.WriteFailed, failed.Status);
            Assert.Equal(FirstBackup, failed.BackupPath);
        }

        Assert.Single(_directory.Backups());
    }

    [Fact]
    public void Backup_ThatDoesNotHoldTheContent_RefusesTheSave()
    {
        var original = _directory.Write(InvalidJson);
        var files = new FaultyFileSystem();
        files.Before = (operation, path) =>
        {
            // Something truncates the backup right after it got its name.
            if (operation == "read" && path.EndsWith(".bak"))
            {
                File.WriteAllText(path, "{");
            }
        };
        var store = _directory.Store(files);
        var snapshot = store.Load();

        Assert.Equal(
            SettingsSaveStatus.BackupFailed,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
        Assert.Equal(original, _directory.Content());
    }

    // --------------------------------------------------------------------
    // Temporaries
    // --------------------------------------------------------------------

    [Fact]
    public void Temporaries_OfAnInterruptedSave_AreDeletedByTheNextOne_AndNothingElseIs()
    {
        _directory.Write(ValidJson);
        var abandoned = _directory.SettingsPath + $".{Guid.NewGuid():N}.tmp";
        var others = new[]
        {
            _directory.SettingsPath + ".tmp",
            _directory.SettingsPath + ".mine.tmp",
            Path.Combine(_directory.Root, $"other.json.{Guid.NewGuid():N}.tmp"),
            _directory.SettingsPath + ".20200101-000000.bak"
        };
        foreach (var file in others.Append(abandoned))
        {
            File.WriteAllText(file, "x");
        }

        var store = _directory.Store();
        var snapshot = store.Load();
        Assert.True(File.Exists(abandoned));

        Assert.Equal(
            SettingsSaveStatus.Saved,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
        Assert.False(File.Exists(abandoned));
        Assert.All(others, file => Assert.Equal("x", File.ReadAllText(file)));
    }

    [Fact]
    public void Temporaries_HaveUniqueNames()
    {
        _directory.Write(ValidJson);
        var names = new HashSet<string>();
        var files = new FaultyFileSystem();
        files.Before = (operation, path) =>
        {
            if (operation == "write")
            {
                Assert.True(names.Add(path));
            }
        };
        var store = _directory.Store(files);
        var snapshot = store.Load();
        for (var i = 0; i < 5; i++)
        {
            var theme = i % 2 == 0 ? ThemePreference.Dark : ThemePreference.Light;
            snapshot = store.Save(With(snapshot, theme), snapshot, SettingsSaveKind.Explicit).Snapshot!;
        }

        Assert.Equal(5, names.Count);
    }

    [Fact]
    public void Temporaries_NeverReplaceAFileTheyCollideWith()
    {
        var taken = Path.Combine(_directory.Root, "taken");
        File.WriteAllText(taken, "someone else's");

        Assert.Throws<IOException>(() => new SettingsFileSystem().WriteNew(taken, new byte[] { 1 }));
        Assert.Equal("someone else's", File.ReadAllText(taken));
    }

    [Fact]
    public void Rename_HeldByAScannerForAMoment_IsTriedAgain()
    {
        _directory.Write(ValidJson);
        var failures = 2;
        var files = new FaultyFileSystem();
        files.Before = (operation, _) =>
        {
            if (operation == "move" && failures-- > 0)
            {
                throw new UnauthorizedAccessException();
            }
        };
        var store = _directory.Store(files);
        var snapshot = store.Load();

        Assert.Equal(
            SettingsSaveStatus.Saved,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
    }

    // --------------------------------------------------------------------
    // Every operation, one at a time
    // --------------------------------------------------------------------

    public static TheoryData<string?> Files => new()
    {
        null, ValidJson, LegacyJson, DegradedJson, InvalidJson, UnsupportedJson, ""
    };

    [Theory]
    [MemberData(nameof(Files))]
    public void AnyOperationThatFails_LosesNothing_AndIsNeverReportedAsSaved(string? content)
        => ForEveryOperation(content, interrupt: false);

    [Theory]
    [MemberData(nameof(Files))]
    public void AnyOperationThatIsTheLastOne_LosesNothing_AndTheNextLaunchRecovers(string? content)
        => ForEveryOperation(content, interrupt: true);

    private static void ForEveryOperation(string? content, bool interrupt)
    {
        var total = CountOperations(content);
        Assert.True(total >= 8);

        for (var failing = 1; failing <= total; failing++)
        {
            foreach (var persistent in interrupt ? new[] { true } : new[] { true, false })
            {
                RunWithFailure(content, failing, interrupt, persistent);
            }
        }
    }

    private static int CountOperations(string? content)
    {
        using var directory = new SettingsTestDirectory();
        if (content is not null)
        {
            directory.Write(content);
        }

        var files = new FaultyFileSystem();
        var store = directory.Store(files);
        var snapshot = store.Load();
        files.Operations.Clear();
        Assert.Equal(
            SettingsSaveStatus.Saved,
            store.Save(With(snapshot), snapshot, SettingsSaveKind.Explicit).Status);
        return files.Operations.Count;
    }

    private static void RunWithFailure(string? content, int failing, bool interrupt, bool persistent)
    {
        using var directory = new SettingsTestDirectory();
        var original = content is null ? null : directory.Write(content);
        var files = new FaultyFileSystem { HalfWrites = true };
        var store = directory.Store(files);
        var snapshot = store.Load();
        var desired = With(snapshot);
        files.Operations.Clear();
        files.Before = (_, _) =>
        {
            if (files.Operations.Count == failing || (persistent && files.Operations.Count > failing))
            {
                throw interrupt ? new FaultyFileSystem.Interrupted() : new IOException("simulated");
            }
        };

        SettingsSaveResult? result = null;
        try
        {
            result = store.Save(desired, snapshot, SettingsSaveKind.Explicit);
            Assert.False(interrupt);
        }
        catch (FaultyFileSystem.Interrupted)
        {
            Assert.True(interrupt);
        }

        var context = $"operation {failing} ({files.Operations[^1]}), persistent {persistent}, {result?.Status}";
        var now = File.Exists(directory.SettingsPath) ? directory.Content() : null;
        var isNew = now is not null && SettingsDocument.Parse(now) is { Status: SettingsLoadStatus.Loaded } parsed
            && parsed.Settings.HasSameValues(desired);

        // The file is the old one or the whole new one, and only the new
        // one is reported as saved.
        Assert.True(isNew || Same(now, original), context);
        Assert.True(result is null || (result.Status == SettingsSaveStatus.Saved) == isNew, context);

        // Everything that has the name of a backup is complete, and what
        // was discarded has one.
        Assert.All(directory.Backups(), backup => Assert.Equal(original, File.ReadAllBytes(backup)));
        if (isNew && original is not null && snapshot.Status != SettingsLoadStatus.Loaded)
        {
            Assert.NotEmpty(directory.Backups());
        }

        // The next launch works, and leaves nothing of the failure behind.
        var next = directory.Store();
        var basis = next.Load();
        Assert.Equal(
            SettingsSaveStatus.Saved,
            next.Save(With(basis, ThemePreference.Light), basis, SettingsSaveKind.Explicit).Status);
        Assert.Empty(directory.Temporaries());
        Assert.True(directory.Backups().Length <= 1, context);
    }

    private static bool Same(byte[]? first, byte[]? second)
        => first is null || second is null ? first == second : first.AsSpan().SequenceEqual(second);
}
