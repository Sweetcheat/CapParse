namespace CapParse.Configuration;

/// <summary>
/// The startup registration of the hotkeys: only the family of the committed
/// mode is registered — the traditional capture hotkey through the recovery
/// chain, or the configured direct slots — and nothing is shown. The caller
/// receives at most one warning describing what could not be registered,
/// and decides when (and whether) to show it. A combination that is taken
/// by another application is left unregistered; the configured value stays
/// in the settings.
/// </summary>
public static class StartupHotkeys
{
    public static string? Register(
        AppSettings settings,
        CaptureHotkeyCoordinator capture,
        Func<int, HotkeySetting, bool> tryRegisterDirect)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(tryRegisterDirect);

        if (HotkeyTransaction.RegisterCaptureAtStartup(settings))
        {
            capture.Start(settings);
            return CaptureWarning(settings.CaptureHotkey, capture.Active);
        }

        // Direct mode: a legacy installation (no combination configured)
        // registers nothing, so an update never activates the mode's
        // shortcuts on its own.
        var failures = new List<HotkeySetting>();
        foreach (var slot in HotkeySlots.Direct)
        {
            if (settings.DirectSlot(slot) is { } configured && !tryRegisterDirect(slot, configured))
            {
                failures.Add(configured);
            }
        }

        return failures.Count == 0
            ? null
            : $"O(s) atalho(s) {string.Join(", ", failures.Select(f => f.DisplayString))} não puderam ser registrados agora.\n" +
              "Outro aplicativo pode já estar usando essa(s) combinação(ões).\n\n" +
              "Os demais atalhos continuam ativos.";
    }

    private static string? CaptureWarning(HotkeySetting configured, HotkeySetting? active)
    {
        if (active is not null && active.Equals(configured))
        {
            return null;
        }

        if (active is not null)
        {
            // The saved combination is unavailable right now (another
            // application owns it); the default is active instead.
            return $"O atalho salvo ({configured.DisplayString}) não pôde ser registrado agora.\n" +
                   "Outro aplicativo pode já estar usando esse atalho.\n\n" +
                   $"O atalho padrão ({HotkeySetting.Default.DisplayString}) está ativo.";
        }

        // Nothing could be registered: the app keeps working through the
        // tray instead of retrying in a loop.
        return $"O CapParse não conseguiu registrar o atalho global {configured.DisplayString}.\n" +
               "Outro aplicativo pode já estar usando esse atalho.\n\n" +
               "A captura continua disponível pelo ícone da bandeja.";
    }
}
