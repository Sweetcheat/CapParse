namespace CapParse.Configuration;

/// <summary>
/// What makes pending settings unacceptable, decided only when they are
/// saved: recording a combination never depends on the others.
/// </summary>
internal static class SettingsValidation
{
    /// <summary>
    /// The user-facing explanation of the problem, or null. Only the
    /// hotkeys that will be active in the destination mode participate in
    /// the check: in direct mode the direct slots check against each other
    /// (the traditional capture hotkey is not registered, so its saved
    /// combination does not block a direct slot); in traditional mode the
    /// capture hotkey stands alone (the direct slots are not registered),
    /// so a combination saved in both modes is valid in both.
    /// </summary>
    public static string? FindProblem(AppSettings settings, Func<string, bool> directoryExists)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(directoryExists);

        // A conflicting combination would make one shortcut fire two actions.
        var conflicts = HotkeyTransaction.FindConflicts(settings);
        if (conflicts.Count > 0)
        {
            return $"Dois atalhos usam a mesma combinação: {string.Join(", ", conflicts.Select(c => c.DisplayString))}.\n" +
                "Escolha combinações diferentes para aplicar as alterações.";
        }

        // The automatic policy without a usable folder would fail on every save.
        if (settings.DirectSavePolicy == ImageSavePolicy.Automatic
            && (string.IsNullOrWhiteSpace(settings.DirectSaveFolder) || !directoryExists(settings.DirectSaveFolder)))
        {
            return "A política de salvamento automático exige uma pasta de destino válida.\n" +
                "Escolha uma pasta existente ou use a política manual.";
        }

        return null;
    }
}
