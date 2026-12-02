namespace CapParse.Configuration;

/// <summary>
/// What a "start with Windows" change did: whether the entry is in force
/// afterwards (read back from Windows, not assumed from the preference), the
/// settings transaction (null when the preference did not change) and the
/// user-facing message of a failure (null on success).
/// </summary>
public sealed record StartWithWindowsResult(bool Enabled, SettingsApplyResult? Applied, string? Message);

/// <summary>
/// Keeps the preference (<see cref="AppSettings.StartWithWindowsEnabled"/>,
/// owned by <see cref="SettingsSession"/>) and the Windows entry (owned by
/// <see cref="WindowsStartupManager"/>) consistent. The entry is changed
/// inside the settings transaction, after the save was prepared and after
/// the hotkeys were activated, so a refused save touches nothing and a
/// failed entry rolls the whole change back; the file is written only after
/// the entry is in place. When only the file write fails, the change lasts
/// for the session (the existing rule), and the next start brings the entry
/// back in line with the file (<see cref="Reconcile"/>).
/// </summary>
public static class StartWithWindows
{
    /// <summary>
    /// The activation step of a settings transaction. A changed preference
    /// must reach Windows, or the change is rejected (the returned message).
    /// An unchanged preference never blocks a save: an entry that drifted
    /// is repaired when possible, and otherwise left as it is.
    /// </summary>
    public static string? Activate(AppSettings committed, AppSettings pending, WindowsStartupManager manager)
    {
        ArgumentNullException.ThrowIfNull(committed);
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(manager);

        if (pending.StartWithWindowsEnabled == committed.StartWithWindowsEnabled)
        {
            Reconcile(pending, manager);
            return null;
        }

        var result = manager.Apply(pending.StartWithWindowsEnabled);
        return result.Succeeded ? null : SettingsNotice.ForStartWithWindowsFailure(pending.StartWithWindowsEnabled, result.Message);
    }

    /// <summary>
    /// Brings the entry in line with a preference that was read from the
    /// file: re-registers a moved or replaced executable, removes an entry
    /// the preference does not want. Best effort and silent: nothing is
    /// changed when the state cannot be read or the copy may not use the
    /// startup list. Returns the state found afterwards.
    /// </summary>
    public static StartupRegistrationState Reconcile(AppSettings settings, WindowsStartupManager manager)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(manager);

        var state = manager.GetState();
        if (state is StartupRegistrationState.Unavailable or StartupRegistrationState.Unreadable
            || IsInLine(state, settings.StartWithWindowsEnabled))
        {
            return state;
        }

        return manager.Apply(settings.StartWithWindowsEnabled).State;
    }

    /// <summary>
    /// A direct choice (the tray item, the first-run option): the
    /// preference goes through the settings transaction when it changes;
    /// when it already says so, only the entry is brought in line — and
    /// that must succeed, so the choice is never reported as done when
    /// Windows does not have it.
    /// </summary>
    public static StartWithWindowsResult Choose(
        SettingsSession session,
        WindowsStartupManager manager,
        bool enabled,
        Func<SettingsEdit, SettingsApplyResult> apply)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(apply);

        if (session.Settings.StartWithWindowsEnabled == enabled)
        {
            var sync = manager.Apply(enabled);
            return new StartWithWindowsResult(
                IsEnabled(sync.State),
                null,
                sync.Succeeded ? null : SettingsNotice.ForStartWithWindowsFailure(enabled, sync.Message));
        }

        var edit = session.BeginEdit();
        try
        {
            edit.Pending.StartWithWindowsEnabled = enabled;
            var result = apply(edit);
            var message = result.Outcome switch
            {
                SettingsApplyOutcome.Applied => null,
                SettingsApplyOutcome.SaveFailed => SettingsNotice.ForStartWithWindowsSessionOnly(enabled),
                _ => result.Message
            };

            return new StartWithWindowsResult(IsEnabled(manager.GetState()), result, message);
        }
        finally
        {
            session.EndEdit(edit);
        }
    }

    /// <summary>
    /// The settings window's note about the entry, or null when it agrees
    /// with the saved preference.
    /// </summary>
    public static string? Note(bool savedPreference, StartupRegistrationState state) => state switch
    {
        StartupRegistrationState.Unavailable =>
            "Indisponível nesta cópia de desenvolvimento: o Registro do Windows não é alterado.",
        StartupRegistrationState.Unreadable =>
            "Não foi possível ler a inicialização do Windows.",
        _ when IsInLine(state, savedPreference) => null,
        StartupRegistrationState.Stale when savedPreference =>
            "A entrada na inicialização do Windows aponta para outro local do CapParse; ela é atualizada ao salvar.",
        _ when savedPreference =>
            "O CapParse não está na inicialização do Windows; ele é adicionado ao salvar.",
        _ =>
            "O CapParse ainda está na inicialização do Windows; a entrada é removida ao salvar."
    };

    /// <summary>The entry starts this executable.</summary>
    public static bool IsEnabled(StartupRegistrationState state) => state == StartupRegistrationState.Registered;

    private static bool IsInLine(StartupRegistrationState state, bool wanted)
        => wanted ? state == StartupRegistrationState.Registered : state == StartupRegistrationState.NotRegistered;
}
