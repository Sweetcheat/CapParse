namespace CapParse.Configuration;

/// <summary>
/// What choosing a mode in the first-run presentation did: the result of the
/// settings transaction (null when the chosen mode was already in force and
/// nothing had to be applied) and the message for the user (null when there
/// is nothing to say and the presentation simply closes).
/// </summary>
public sealed record FirstRunModeResult(SettingsApplyResult? Applied, string? Message);

/// <summary>
/// Applies the mode chosen in the first-run presentation through the same
/// settings transaction the settings window uses, so what is announced is
/// what is in force and in the file. The presentation may appear over a file
/// that already has the direct mode enabled (it was never presented, or the
/// flag could not be saved), so the traditional choice must turn the mode
/// off as well — the only way the window's promise can be true.
/// </summary>
public static class FirstRunMode
{
    public static FirstRunModeResult Choose(
        SettingsSession session,
        bool direct,
        Func<SettingsEdit, SettingsApplyResult> apply)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(apply);

        if (session.Settings.DirectModeEnabled == direct)
        {
            // Already in force and loaded from the file (or the defaults of
            // a new installation): nothing is written.
            return new FirstRunModeResult(null, direct ? SettingsNotice.FirstRunDirectAlreadyActive : null);
        }

        var edit = session.BeginEdit();
        try
        {
            edit.Pending.DirectModeEnabled = direct;
            var result = apply(edit);
            return new FirstRunModeResult(
                result,
                direct
                    ? SettingsNotice.ForFirstRunDirectMode(result)
                    : SettingsNotice.ForFirstRunTraditionalMode(result));
        }
        finally
        {
            session.EndEdit(edit);
        }
    }

    /// <summary>
    /// The outcome of a direct choice, completed with how to capture now
    /// (read from the shortcuts in force after the choice was applied): the
    /// active direct shortcuts, or — when none can start a capture — what is
    /// missing. A choice that left the direct mode off (refused, rejected)
    /// keeps its message as it is.
    /// </summary>
    public static string WithDirectGuidance(string message, ShortcutStatus shortcuts)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(shortcuts);

        if (!shortcuts.DirectModeEnabled)
        {
            return message;
        }

        var active = shortcuts.ActiveDirectShortcuts;
        if (active.Count > 0)
        {
            return message + " Atalhos: " + string.Join(
                "; ",
                active.Select(slot => $"{slot.Combination!.DisplayString} — {DirectModeStatus.SlotName(slot.Slot)}")) + ".";
        }

        return shortcuts.AnyDirectSlotConfigured
            ? message + " Nenhum atalho do Modo Direto pôde ser ativado agora; confira-os em Configurações."
            : message + " Defina pelo menos um atalho para começar a capturar.";
    }
}
