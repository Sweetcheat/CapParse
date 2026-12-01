namespace CapParse.Configuration;

/// <summary>The outcome of applying settings.</summary>
public enum SettingsApplyOutcome
{
    /// <summary>The new settings are active and persisted.</summary>
    Applied,

    /// <summary>
    /// The new settings are active, but the file could not be written: they
    /// last for this session and revert on the next launch.
    /// </summary>
    SaveFailed,

    /// <summary>The file cannot be replaced safely: nothing was applied or written.</summary>
    Refused,

    /// <summary>
    /// The settings are not valid, or could not be activated: the previous
    /// ones are kept, and nothing was written.
    /// </summary>
    Rejected
}

/// <summary>
/// The result of applying settings; <see cref="Message"/> is the user-facing
/// explanation of everything but <see cref="SettingsApplyOutcome.Applied"/>.
/// </summary>
public sealed record SettingsApplyResult(SettingsApplyOutcome Outcome, string? Message);

/// <summary>
/// The user's pending change: the values being edited, and the state of the
/// file they started from. It survives every failed attempt to apply it,
/// and follows changes made elsewhere without losing the user's own.
/// </summary>
public sealed class SettingsEdit
{
    internal SettingsEdit(SettingsSnapshot file, AppSettings pending, string? notice = null)
    {
        File = file;
        Pending = pending;
        Notice = notice;
    }

    /// <summary>An edit of these settings, with no file behind it.</summary>
    internal SettingsEdit(AppSettings settings)
        : this(SettingsSnapshot.Missing, settings.Clone())
    {
    }

    public AppSettings Pending { get; private set; }

    /// <summary>What the user must know about this edit, or null.</summary>
    public string? Notice { get; }

    internal SettingsSnapshot File { get; private set; }

    /// <summary>The file holds exactly the pending values now.</summary>
    internal void Saved(SettingsSnapshot file) => File = file;

    /// <summary>
    /// Moves the edit onto a newer file: the values the user did not change
    /// follow the file.
    /// </summary>
    internal void Rebase(SettingsSnapshot file)
    {
        Pending = AppSettings.Merge(File.Settings, Pending, file.Settings);
        File = file;
    }

    /// <summary>Follows settings that were applied elsewhere in this session.</summary>
    internal void Follow(
        AppSettings before, AppSettings after, SettingsSnapshot fileBefore, SettingsSnapshot fileAfter)
    {
        Pending = AppSettings.Merge(before, Pending, after);
        if (ReferenceEquals(File, fileBefore))
        {
            File = fileAfter;
        }
    }
}

/// <summary>
/// The settings in force: what the application runs with, what is known of
/// the file, and what the user must be told about it. Knows nothing of
/// windows or hotkeys: whoever applies a change passes how to activate it.
/// All members must be called on the UI thread.
/// </summary>
public sealed class SettingsSession
{
    private readonly SettingsStore _store;
    private readonly List<WeakReference<SettingsEdit>> _edits = new();
    private SettingsSnapshot _file;

    // The two are independent: a later failure must not hide that the
    // session is running on defaults.
    private string? _loadNotice;
    private string? _saveNotice;

    // The save notice is about a pending change, and ends with it.
    private bool _refused;

    public SettingsSession(SettingsStore store)
    {
        _store = store;
        _file = store.Load();
        _loadNotice = SettingsNotice.ForLoad(_file);
        Settings = _file.Settings.Clone();
    }

    /// <summary>The settings in force. Replaced, never modified, by a change.</summary>
    public AppSettings Settings { get; private set; }

    public SettingsLoadStatus FileStatus => _file.Status;

    /// <summary>What the user must be told about the settings file, or null.</summary>
    public string? Notice => SettingsNotice.Join(_saveNotice, _loadNotice);

    /// <summary>Raised when <see cref="Notice"/> may have changed.</summary>
    public event Action? NoticeChanged;

    /// <summary>Raised after new settings are in force, with the previous and the new ones.</summary>
    public event Action<AppSettings, AppSettings>? Changed;

    /// <summary>
    /// Starts an edit. The file is read again, so settings that changed or
    /// became readable since the session loaded them are offered to the
    /// user, instead of being in the way of the save.
    /// </summary>
    public SettingsEdit BeginEdit()
    {
        var edit = new SettingsEdit(_file, Settings.Clone());
        var disk = _store.Load();
        if (disk.IsUsable && !disk.IsSameFileAs(_file))
        {
            edit.Rebase(disk);
            edit = new SettingsEdit(
                disk,
                edit.Pending,
                SettingsNotice.Join(SettingsNotice.ReloadedForEdit, SettingsNotice.ForLoad(disk)));
        }

        _edits.Add(new WeakReference<SettingsEdit>(edit));
        return edit;
    }

    /// <summary>
    /// Applies the edit: the save is prepared first, so a file that cannot
    /// be replaced safely refuses the change before anything is activated;
    /// then <paramref name="activate"/> runs, which returns the explanation
    /// of a rejection (having undone its own work) or null; and only then
    /// the file is replaced. A file that just cannot be written does not
    /// prevent the settings from being used in this session.
    /// </summary>
    public SettingsApplyResult Apply(
        SettingsEdit edit, SettingsSaveKind kind, Func<AppSettings, string?> activate)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(activate);

        var settings = edit.Pending.Clone();
        using var prepared = _store.Prepare(settings, edit.File, kind);
        if (prepared.Result.Status is not (SettingsSaveStatus.Ready or SettingsSaveStatus.WriteFailed))
        {
            if (prepared.Result is { Status: SettingsSaveStatus.Conflict, Snapshot: { } found })
            {
                edit.Rebase(found);
            }

            var refusal = SettingsNotice.ForRefusal(prepared.Result);
            SetSaveNotice(refusal, refused: true);
            return new SettingsApplyResult(SettingsApplyOutcome.Refused, refusal);
        }

        if (activate(settings) is { } rejection)
        {
            return new SettingsApplyResult(SettingsApplyOutcome.Rejected, rejection);
        }

        var result = prepared.Commit();
        var saved = result.Status == SettingsSaveStatus.Saved;
        var before = Settings;
        var fileBefore = _file;
        Settings = settings;
        if (saved)
        {
            _file = result.Snapshot!;
            _loadNotice = SettingsNotice.ForLoad(_file);
            edit.Saved(_file);
        }

        var notice = SettingsNotice.ForSave(result);
        SetSaveNotice(notice);
        FollowElsewhere(edit, before, fileBefore);
        Changed?.Invoke(before, Settings);

        return saved
            ? new SettingsApplyResult(SettingsApplyOutcome.Applied, null)
            : new SettingsApplyResult(SettingsApplyOutcome.SaveFailed, notice);
    }

    /// <summary>
    /// Marks the first-run presentation as shown and returns whether it is
    /// due. A file that exists but is not usable means that the application
    /// has run before: nothing is shown or written.
    /// </summary>
    public bool BeginFirstRun()
    {
        if (Settings.FirstRunPresented)
        {
            return false;
        }

        var before = Settings;
        Settings = before.Clone();
        Settings.FirstRunPresented = true;

        if (!_file.IsUsable && _file.Status != SettingsLoadStatus.Missing)
        {
            return false;
        }

        var fileBefore = _file;
        var result = _store.Save(Settings, _file, SettingsSaveKind.Automatic);
        if (result.Status == SettingsSaveStatus.Saved)
        {
            _file = result.Snapshot!;
        }

        SetSaveNotice(SettingsNotice.ForFirstRun(result.Status));
        FollowElsewhere(null, before, fileBefore);

        // A file that could not be written only makes the presentation
        // appear once more. Any other refusal means that there is a file
        // this session did not load.
        return result.Status is SettingsSaveStatus.Saved or SettingsSaveStatus.WriteFailed;
    }

    /// <summary>Tells the user something about the settings that no result of a save tells.</summary>
    public void Report(string notice) => SetSaveNotice(notice);

    /// <summary>
    /// The edit was saved or given up: a refusal to save it no longer
    /// matters. What is known of the file itself still does.
    /// </summary>
    public void EndEdit(SettingsEdit edit)
    {
        _edits.RemoveAll(reference => !reference.TryGetTarget(out var open) || ReferenceEquals(open, edit));
        if (_refused)
        {
            SetSaveNotice(null);
        }
    }

    private void SetSaveNotice(string? notice, bool refused = false)
    {
        _saveNotice = notice;
        _refused = refused;
        NoticeChanged?.Invoke();
    }

    private void FollowElsewhere(SettingsEdit? own, AppSettings before, SettingsSnapshot fileBefore)
    {
        _edits.RemoveAll(reference => !reference.TryGetTarget(out _));
        foreach (var reference in _edits)
        {
            if (reference.TryGetTarget(out var edit) && !ReferenceEquals(edit, own))
            {
                edit.Follow(before, Settings, fileBefore, _file);
            }
        }
    }
}
