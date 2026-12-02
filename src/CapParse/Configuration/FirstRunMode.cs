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
}
