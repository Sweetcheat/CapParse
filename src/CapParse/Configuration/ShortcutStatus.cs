namespace CapParse.Configuration;

/// <summary>A direct slot as it is in force: its saved combination and whether the OS has it registered.</summary>
public sealed record DirectShortcut(int Slot, HotkeySetting? Combination, bool Registered);

/// <summary>
/// The shortcuts in force right now, and the texts that describe them. It is
/// built on demand from the committed settings and the live registrations —
/// it is never stored — so every view that reads it (the main window's hint,
/// the first-run presentation, the settings window's capture note, the tray
/// menu and tooltip) describes the same state: never a value from before a
/// registration, and never an edit that was not saved. The application
/// raises <c>ShortcutsChanged</c> whenever one of its inputs changes.
/// </summary>
public sealed class ShortcutStatus
{
    public ShortcutStatus(
        AppSettings committed,
        bool pendingDirectMode,
        HotkeySetting? activeCapture,
        Func<int, bool> isDirectRegistered)
    {
        ArgumentNullException.ThrowIfNull(committed);
        ArgumentNullException.ThrowIfNull(isDirectRegistered);

        DirectModeEnabled = committed.DirectModeEnabled;
        TraditionalCaptureAllowed =
            HotkeyTransaction.TraditionalCaptureAllowed(committed.DirectModeEnabled, pendingDirectMode);
        SavedCapture = committed.CaptureHotkey;
        ActiveCapture = activeCapture;
        DirectSlots = HotkeySlots.Direct
            .Select(slot => new DirectShortcut(
                slot,
                committed.DirectSlot(slot),
                committed.DirectModeEnabled && isDirectRegistered(slot)))
            .ToList();
    }

    /// <summary>The committed mode.</summary>
    public bool DirectModeEnabled { get; }

    /// <summary>
    /// The traditional capture may start: the committed mode is traditional
    /// and the open settings window holds no pending direct mode.
    /// </summary>
    public bool TraditionalCaptureAllowed { get; }

    /// <summary>The saved traditional combination (a preference, kept in direct mode).</summary>
    public HotkeySetting SavedCapture { get; }

    /// <summary>The traditional combination registered right now, or null.</summary>
    public HotkeySetting? ActiveCapture { get; }

    /// <summary>The direct slots, in <see cref="HotkeySlots.Direct"/> order.</summary>
    public IReadOnlyList<DirectShortcut> DirectSlots { get; }

    public bool AnyDirectSlotConfigured => DirectSlots.Any(slot => slot.Combination is not null);

    /// <summary>The direct shortcuts that can start a capture right now (configured and registered).</summary>
    public IReadOnlyList<DirectShortcut> ActiveDirectShortcuts
        => DirectSlots.Where(slot => slot.Registered && slot.Combination is not null).ToList();

    /// <summary>
    /// The direct mode is in force but no direct shortcut can start a capture
    /// (none configured, or none registered): the traditional capture is off
    /// by design, so the user has no way to capture until a shortcut works.
    /// </summary>
    public bool DirectModeNeedsShortcuts => DirectModeEnabled && ActiveDirectShortcuts.Count == 0;

    /// <summary>
    /// The tray's "Capturar" item text: plain while the traditional capture
    /// may start; otherwise it says why the item is unavailable, so a
    /// disabled item never stands without context.
    /// </summary>
    public string TrayCaptureText
    {
        get
        {
            if (TraditionalCaptureAllowed)
            {
                return "Capturar";
            }

            if (!DirectModeEnabled)
            {
                return "Capturar — pausado enquanto o Modo Direto é editado";
            }

            return DirectModeNeedsShortcuts
                ? "Capturar — Modo Direto ativo, sem atalhos"
                : "Capturar — Modo Direto ativo: use os atalhos";
        }
    }

    /// <summary>
    /// The main window's hint: how a capture can be started right now. It
    /// only points at the tray menu when its "Capturar" item is enabled.
    /// </summary>
    public string MainWindowHint
    {
        get
        {
            if (DirectModeEnabled)
            {
                return DirectModeHint();
            }

            if (!TraditionalCaptureAllowed)
            {
                return "A captura fica pausada enquanto o Modo Direto não for salvo ou cancelado nas Configurações.";
            }

            return ActiveCapture is { } active
                ? $"Capture uma região ({active.DisplayString}) para reconhecer o texto."
                : "Capture uma região pelo menu da bandeja para reconhecer o texto.";
        }
    }

    /// <summary>The first-run presentation's line about how to start a capture.</summary>
    public string FirstRunHowTo
    {
        get
        {
            if (DirectModeEnabled)
            {
                return DirectModeHint();
            }

            return ActiveCapture is { } active
                ? $"Inicie uma captura com {active.DisplayString}, ou pelo menu do ícone na bandeja (Capturar)."
                : "Inicie uma captura pelo menu do ícone na bandeja (Capturar).";
        }
    }

    /// <summary>
    /// The settings window's note about the traditional capture hotkey's
    /// registration, or null. <paramref name="pendingDirectMode"/> is the
    /// window's own toggle: in direct mode the hotkey is unregistered by
    /// design, which is not a failure.
    /// </summary>
    public string? CaptureNote(bool pendingDirectMode)
    {
        if (pendingDirectMode)
        {
            return "Desativado no Modo Direto; a combinação fica guardada.";
        }

        if (DirectModeEnabled)
        {
            return "Volta a funcionar quando o Modo Tradicional for salvo.";
        }

        if (ActiveCapture is null)
        {
            return "Não foi possível ativar o atalho; " +
                   "a captura continua disponível pelo menu da bandeja.";
        }

        return ActiveCapture.Equals(SavedCapture)
            ? null
            : $"Não foi possível ativar {SavedCapture.DisplayString}; " +
              $"o atalho em vigor é {ActiveCapture.DisplayString}.";
    }

    // In direct mode the tray's "Capturar" is disabled: only the registered
    // direct shortcuts start a capture, so the hint names exactly those.
    private string DirectModeHint()
    {
        var registered = DirectSlots.Where(slot => slot.Registered && slot.Combination is not null).ToList();

        if (registered.Count == 0)
        {
            return AnyDirectSlotConfigured
                ? "Modo Direto ativo, mas nenhum atalho pôde ser registrado agora; veja as Configurações."
                : "Modo Direto ativo: defina os atalhos em Configurações para capturar.";
        }

        var hint = "Modo Direto: " + string.Join(
            "; ",
            registered.Select(slot => $"{slot.Combination!.DisplayString} — {DirectModeStatus.SlotName(slot.Slot)}")) + ".";

        var failed = DirectSlots.Any(slot => slot.Combination is not null && !slot.Registered);
        return failed
            ? hint + " Alguns atalhos não puderam ser registrados; veja as Configurações."
            : hint;
    }
}
