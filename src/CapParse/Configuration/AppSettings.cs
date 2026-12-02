namespace CapParse.Configuration;

/// <summary>
/// The application's persisted settings. V0.1 persists a single value —
/// the capture hotkey — in a small JSON file under the user's local
/// application data folder (<c>%LOCALAPPDATA%\CapParse\settings.json</c>).
/// The file contains no personal data and no captured content.
///
/// This class is only the values: their format belongs to
/// <see cref="SettingsDocument"/>, and the file to <see cref="SettingsStore"/>.
/// </summary>
public sealed class AppSettings
{
    public AppSettings()
    {
    }

    /// <summary>The capture hotkey (the default when nothing is persisted).</summary>
    public HotkeySetting CaptureHotkey { get; set; } = HotkeySetting.Default;

    /// <summary>
    /// True once the first-run presentation (<c>ui.md</c> §23) has been
    /// shown: it must never appear a second time. False in a missing or
    /// legacy file that predates the flag, which is exactly the first-run
    /// condition. Not personal data.
    /// </summary>
    public bool FirstRunPresented { get; set; }

    /// <summary>
    /// The theme preference (V0.2), as chosen in the settings. A missing
    /// or legacy file — one written before the preference existed — reads
    /// as <see cref="ThemePreference.System"/>, which is the only reading
    /// that does not change the appearance of an upgrading user. An
    /// invalid persisted value falls back to the same default; it never
    /// invalidates the rest of the file. Not personal data.
    /// </summary>
    public ThemePreference ThemePreference { get; set; } = ThemePreference.System;

    /// <summary>
    /// Whether the direct mode (direct capture actions) is enabled, as
    /// chosen in the settings. A missing or legacy file — one written
    /// before the setting existed — reads as <c>false</c>, so an existing
    /// installation never enters the direct mode after an update. The
    /// flag only controls the registrations: the configured combinations
    /// below are preserved while the mode is disabled.
    /// </summary>
    public bool DirectModeEnabled { get; set; }

    /// <summary>
    /// The direct-mode hotkey that copies the captured region as an image,
    /// or null when the slot is unset (the default: nothing is registered
    /// for it). An invalid persisted value reads as null (see
    /// <see cref="ValidHotkey">); the slot is never left on a combination
    /// the user did not configure.
    /// </summary>
    public HotkeySetting? DirectCopyImageHotkey { get; set; }

    /// <summary>The direct-mode hotkey that runs OCR and copies the text, or null when unset.</summary>
    public HotkeySetting? DirectCopyTextHotkey { get; set; }

    /// <summary>The direct-mode hotkey that saves the captured image, or null when unset.</summary>
    public HotkeySetting? DirectSaveImageHotkey { get; set; }

    /// <summary>
    /// How the direct "save image" action stores the image: ask for a
    /// location on every action (<see cref="ImageSavePolicy.Manual"/>, the
    /// default for missing and legacy files) or write to
    /// <see cref="DirectSaveFolder"/> (<see cref="ImageSavePolicy.Automatic").
    /// An invalid persisted value falls back to
    /// <see cref="ImageSavePolicy.Manual"/>; it never invalidates the rest of
    /// the file.
    /// </summary>
    public ImageSavePolicy DirectSavePolicy { get; set; } = ImageSavePolicy.Manual;

    /// <summary>
    /// The folder the automatic save policy writes to (empty when not
    /// chosen). A user-chosen location, like the hotkey combinations: no
    /// personal data and no captured content. The application validates
    /// the folder before accepting the automatic policy (see the settings
    /// application in the application layer).
    /// </summary>
    public string DirectSaveFolder { get; set; } = string.Empty;

    /// <summary>
    /// Whether the user wants CapParse to start with Windows (minimized in
    /// the tray). The user's preference only: whether Windows really has
    /// the entry is <see cref="WindowsStartupManager.GetState"/>. A missing
    /// or legacy file reads as <c>false</c>, so an update never adds the
    /// application to the Windows startup on its own.
    /// </summary>
    public bool StartWithWindowsEnabled { get; set; }

    /// <summary>
    /// A full copy of the current values: the settings window edits a
    /// clone (the pending change) and commits it to the application only
    /// when the user saves, so canceling can never modify the active
    /// configuration.
    /// </summary>
    public AppSettings Clone()
    {
        var clone = new AppSettings();
        foreach (var field in SettingsDocument.Fields)
        {
            field.Copy(this, clone);
        }

        return clone;
    }

    /// <summary>True when every value is the same.</summary>
    internal bool HasSameValues(AppSettings other)
        => SettingsDocument.Fields.All(field => field.SameValue(this, other));

    /// <summary>
    /// Applies to <paramref name="theirs"/> the values that
    /// <paramref name="mine"/> changed since <paramref name="basis"/>.
    /// </summary>
    internal static AppSettings Merge(AppSettings basis, AppSettings mine, AppSettings theirs)
    {
        var merged = theirs.Clone();
        foreach (var field in SettingsDocument.Fields.Where(field => !field.SameValue(basis, mine)))
        {
            field.Copy(mine, merged);
        }

        return merged;
    }

    /// <summary>
    /// The configured direct-mode hotkey of <paramref name="slot"/> (null
    /// when the slot is unset).
    /// </summary>
    public HotkeySetting? DirectSlot(int slot) => slot switch
    {
        HotkeySlots.DirectCopyImage => DirectCopyImageHotkey,
        HotkeySlots.DirectCopyText => DirectCopyTextHotkey,
        HotkeySlots.DirectSaveImage => DirectSaveImageHotkey,
        _ => null
    };

    /// <summary>
    /// Sets the configured direct-mode hotkey of <paramref name="slot"/>
    /// (null clears the slot). Clearing a slot never touches the other
    /// settings: disabling the direct mode keeps every configured
    /// combination.
    /// </summary>
    public void SetDirectSlot(int slot, HotkeySetting? value)
    {
        switch (slot)
        {
            case HotkeySlots.DirectCopyImage:
                DirectCopyImageHotkey = value;
                break;

            case HotkeySlots.DirectCopyText:
                DirectCopyTextHotkey = value;
                break;

            case HotkeySlots.DirectSaveImage:
                DirectSaveImageHotkey = value;
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(slot));
        }
    }
}
