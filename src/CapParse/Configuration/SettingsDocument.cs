using System.IO;
using System.Text;
using System.Text.Json;

namespace CapParse.Configuration;

/// <summary>What the settings file was found to be when it was read.</summary>
public enum SettingsLoadStatus
{
    /// <summary>There is no file: a new installation.</summary>
    Missing,

    /// <summary>Every value the application knows was understood.</summary>
    Loaded,

    /// <summary>
    /// The file is usable, but some known values were not understood and
    /// read as their defaults (see <see cref="SettingsSnapshot.Ignored"/>).
    /// </summary>
    Degraded,

    /// <summary>The content is not a settings document.</summary>
    Invalid,

    /// <summary>The document belongs to a format version this application does not understand.</summary>
    UnsupportedVersion,

    /// <summary>The file exists (or may exist) but could not be read.</summary>
    Inaccessible
}

/// <summary>
/// The format of the settings file, and nothing else: it turns bytes into
/// settings and settings into bytes, without touching the disk.
///
/// Writing edits the previous document instead of replacing it: a property
/// the application does not know (a newer version's, with the same format
/// version) is carried over unchanged, and so is a known value that did not
/// change.
/// </summary>
internal static class SettingsDocument
{
    private const int SupportedVersion = 1;
    private const string VersionName = "Version";

    private static readonly JsonWriterOptions WriterOptions = new() { Indented = true };

    /// <summary>
    /// Every persisted value, in the order a new file is written. It is the
    /// single place a new setting is added to: parsing, writing, merging
    /// and comparing all follow it.
    /// </summary>
    internal static readonly IReadOnlyList<SettingsField> Fields = new SettingsField[]
    {
        // Every version writes it, so its absence is damage.
        new SettingsField<HotkeySetting>(
            nameof(AppSettings.CaptureHotkey), "atalho de captura",
            s => s.CaptureHotkey, (s, v) => s.CaptureHotkey = v,
            TryReadHotkey, WriteHotkey, required: true),

        // A value that is not understood means that the application has
        // run before, so it never reads as a first run.
        new SettingsField<bool>(
            nameof(AppSettings.FirstRunPresented), "primeira execução",
            s => s.FirstRunPresented, (s, v) => s.FirstRunPresented = v,
            TryReadBoolean, WriteBoolean, whenIgnored: true),

        new SettingsField<ThemePreference>(
            nameof(AppSettings.ThemePreference), "tema",
            s => s.ThemePreference, (s, v) => s.ThemePreference = v,
            TryReadTheme, (w, v, _) => w.WriteStringValue(v.ToString().ToLowerInvariant())),

        new SettingsField<bool>(
            nameof(AppSettings.DirectModeEnabled), "Modo Direto",
            s => s.DirectModeEnabled, (s, v) => s.DirectModeEnabled = v,
            TryReadBoolean, WriteBoolean),

        new SettingsField<HotkeySetting?>(
            nameof(AppSettings.DirectCopyImageHotkey), "atalho de copiar imagem",
            s => s.DirectCopyImageHotkey, (s, v) => s.DirectCopyImageHotkey = v,
            TryReadHotkey!, WriteHotkey),

        new SettingsField<HotkeySetting?>(
            nameof(AppSettings.DirectCopyTextHotkey), "atalho de OCR + copiar texto",
            s => s.DirectCopyTextHotkey, (s, v) => s.DirectCopyTextHotkey = v,
            TryReadHotkey!, WriteHotkey),

        new SettingsField<HotkeySetting?>(
            nameof(AppSettings.DirectSaveImageHotkey), "atalho de salvar imagem",
            s => s.DirectSaveImageHotkey, (s, v) => s.DirectSaveImageHotkey = v,
            TryReadHotkey!, WriteHotkey),

        new SettingsField<ImageSavePolicy>(
            nameof(AppSettings.DirectSavePolicy), "política de salvamento",
            s => s.DirectSavePolicy, (s, v) => s.DirectSavePolicy = v,
            TryReadPolicy, (w, v, _) => w.WriteStringValue(v.ToString().ToLowerInvariant())),

        new SettingsField<string>(
            nameof(AppSettings.DirectSaveFolder), "pasta de salvamento",
            s => s.DirectSaveFolder, (s, v) => s.DirectSaveFolder = v,
            TryReadString, (w, v, _) => w.WriteStringValue(v)),

        new SettingsField<bool>(
            nameof(AppSettings.StartWithWindowsEnabled), "iniciar com o Windows",
            s => s.StartWithWindowsEnabled, (s, v) => s.StartWithWindowsEnabled = v,
            TryReadBoolean, WriteBoolean)
    };

    /// <summary>Interprets the content of a settings file. Never throws.</summary>
    internal static SettingsSnapshot Parse(byte[] content)
    {
        try
        {
            using var document = JsonDocument.Parse(Decode(content));
            var root = document.RootElement.Clone();

            if (root.ValueKind != JsonValueKind.Object || HasDuplicates(root)
                || !root.TryGetProperty(VersionName, out var version)
                || version.ValueKind != JsonValueKind.Number
                || !version.TryGetInt32(out var number))
            {
                return SettingsSnapshot.Unusable(SettingsLoadStatus.Invalid, content);
            }

            if (number != SupportedVersion)
            {
                return SettingsSnapshot.Unusable(SettingsLoadStatus.UnsupportedVersion, content);
            }

            var settings = new AppSettings();
            var ignored = Fields.Where(field => !field.Read(root, settings)).ToList();
            var snapshot = SettingsSnapshot.Usable(content, root, settings, ignored);

            // A document that cannot be written back (a string with a
            // malformed escape) could not be preserved by a later save.
            Compose(settings, snapshot, replaceIgnored: false);
            return snapshot;
        }
        catch (Exception exception) when (
            exception is JsonException or DecoderFallbackException or InvalidOperationException)
        {
            // Not JSON, not text, or a malformed escape (which the JSON
            // reader reports as an InvalidOperationException).
            return SettingsSnapshot.Unusable(SettingsLoadStatus.Invalid, content);
        }
    }

    /// <summary>
    /// The content of a file with <paramref name="settings"/>, as an edit of
    /// <paramref name="previous"/>'s document when it has a usable one.
    /// <paramref name="replaceIgnored"/> also replaces the values that were
    /// not understood; otherwise they are kept unless they changed.
    /// </summary>
    internal static byte[] Compose(AppSettings settings, SettingsSnapshot? previous, bool replaceIgnored)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            writer.WriteStartObject();
            var written = new HashSet<string>();

            if (previous?.Root is { } root)
            {
                foreach (var property in root.EnumerateObject())
                {
                    var field = Fields.FirstOrDefault(f => f.Name == property.Name);
                    if (field is null || KeepsValue(field, settings, previous, replaceIgnored))
                    {
                        property.WriteTo(writer);
                    }
                    else
                    {
                        writer.WritePropertyName(field.Name);
                        field.Write(writer, settings, property.Value);
                    }

                    written.Add(property.Name);
                }
            }

            if (!written.Contains(VersionName))
            {
                writer.WriteNumber(VersionName, SupportedVersion);
            }

            foreach (var field in Fields.Where(f => !written.Contains(f.Name)))
            {
                writer.WritePropertyName(field.Name);
                field.Write(writer, settings, null);
            }

            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static bool KeepsValue(
        SettingsField field, AppSettings settings, SettingsSnapshot previous, bool replaceIgnored)
        => field.SameValue(settings, previous.Settings)
            && !(replaceIgnored && previous.IgnoredFields.Contains(field));

    /// <summary>
    /// Decodes strictly: malformed text would otherwise read as replacement
    /// characters and be written back as them. A byte order mark (a file
    /// edited by hand) selects the encoding.
    /// </summary>
    private static string Decode(byte[] content)
    {
        if (content.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }))
        {
            return new UnicodeEncoding(false, true, throwOnInvalidBytes: true).GetString(content, 2, content.Length - 2);
        }

        if (content.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }))
        {
            return new UnicodeEncoding(true, true, throwOnInvalidBytes: true).GetString(content, 2, content.Length - 2);
        }

        var start = content.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? Encoding.UTF8.Preamble.Length : 0;
        return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(content, start, content.Length - start);
    }

    // With a repeated name, at any level, there is no telling which value is
    // the user's. Names are compared as the parser does: unescaped, and
    // with their case.
    private static bool HasDuplicates(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Any(HasDuplicates);
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        return element.EnumerateObject().Any(property => !names.Add(property.Name) || HasDuplicates(property.Value));
    }

    private static bool TryReadBoolean(JsonElement element, out bool value)
    {
        value = element.ValueKind == JsonValueKind.True;
        return element.ValueKind is JsonValueKind.True or JsonValueKind.False;
    }

    private static bool TryReadString(JsonElement element, out string value)
    {
        value = element.ValueKind == JsonValueKind.String ? element.GetString()! : string.Empty;
        return element.ValueKind == JsonValueKind.String;
    }

    private static bool TryReadTheme(JsonElement element, out ThemePreference value)
    {
        value = ThemePreference.System;
        if (!TryReadString(element, out var text))
        {
            return false;
        }

        switch (text.Trim().ToLowerInvariant())
        {
            case "" or "system":
                return true;
            case "light":
                value = ThemePreference.Light;
                return true;
            case "dark":
                value = ThemePreference.Dark;
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadPolicy(JsonElement element, out ImageSavePolicy value)
    {
        value = ImageSavePolicy.Manual;
        if (!TryReadString(element, out var text))
        {
            return false;
        }

        switch (text.Trim().ToLowerInvariant())
        {
            case "" or "manual":
                return true;
            case "automatic":
                value = ImageSavePolicy.Automatic;
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadHotkey(JsonElement element, out HotkeySetting value)
    {
        value = HotkeySetting.Default;
        if (element.ValueKind != JsonValueKind.Object
            || !TryReadNumber(element, nameof(HotkeySetting.Modifiers), out var modifiers)
            || !TryReadNumber(element, nameof(HotkeySetting.Key), out var key))
        {
            return false;
        }

        value = new HotkeySetting(modifiers, key);
        return value.IsValid;
    }

    private static bool TryReadNumber(JsonElement element, string name, out uint value)
    {
        value = 0;
        return element.TryGetProperty(name, out var number)
            && number.ValueKind == JsonValueKind.Number
            && number.TryGetUInt32(out value);
    }

    private static void WriteBoolean(Utf8JsonWriter writer, bool value, JsonElement? previous)
        => writer.WriteBooleanValue(value);

    private static void WriteHotkey(Utf8JsonWriter writer, HotkeySetting? value, JsonElement? previous)
    {
        if (value is null)
        {
            writer.WriteNullValue();
            return;
        }

        writer.WriteStartObject();
        writer.WriteNumber(nameof(HotkeySetting.Modifiers), value.Modifiers);
        writer.WriteNumber(nameof(HotkeySetting.Key), value.Key);

        // Properties this version does not know; the last two are derived
        // from the combination and were written by earlier versions.
        if (previous is { ValueKind: JsonValueKind.Object } element)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Name is not (nameof(HotkeySetting.Modifiers) or nameof(HotkeySetting.Key)
                    or nameof(HotkeySetting.IsValid) or nameof(HotkeySetting.DisplayString)))
                {
                    property.WriteTo(writer);
                }
            }
        }

        writer.WriteEndObject();
    }
}

/// <summary>One persisted value of the settings.</summary>
internal abstract class SettingsField
{
    protected SettingsField(string name, string label)
    {
        Name = name;
        Label = label;
    }

    /// <summary>The name of the property, in the file and in <see cref="AppSettings"/>.</summary>
    public string Name { get; }

    /// <summary>The user-facing name.</summary>
    public string Label { get; }

    /// <summary>Reads the value into the settings; false when it was present (or required) and not understood.</summary>
    public abstract bool Read(JsonElement root, AppSettings settings);

    public abstract void Write(Utf8JsonWriter writer, AppSettings settings, JsonElement? previous);

    public abstract bool SameValue(AppSettings first, AppSettings second);

    public abstract void Copy(AppSettings from, AppSettings to);
}

internal delegate bool TryReadValue<T>(JsonElement element, out T value);

internal sealed class SettingsField<T> : SettingsField
{
    private readonly Func<AppSettings, T> _get;
    private readonly Action<AppSettings, T> _set;
    private readonly TryReadValue<T> _tryRead;
    private readonly Action<Utf8JsonWriter, T, JsonElement?> _write;
    private readonly bool _required;
    private readonly T? _whenIgnored;

    public SettingsField(
        string name,
        string label,
        Func<AppSettings, T> get,
        Action<AppSettings, T> set,
        TryReadValue<T> tryRead,
        Action<Utf8JsonWriter, T, JsonElement?> write,
        bool required = false,
        T? whenIgnored = default)
        : base(name, label)
    {
        _get = get;
        _set = set;
        _tryRead = tryRead;
        _write = write;
        _required = required;
        _whenIgnored = whenIgnored;
    }

    public override bool Read(JsonElement root, AppSettings settings)
    {
        // An absent value is a file that predates it: the default.
        if (!root.TryGetProperty(Name, out var element) || element.ValueKind == JsonValueKind.Null)
        {
            return !_required;
        }

        if (_tryRead(element, out var value))
        {
            _set(settings, value);
            return true;
        }

        if (_whenIgnored is not null)
        {
            _set(settings, _whenIgnored);
        }

        return false;
    }

    public override void Write(Utf8JsonWriter writer, AppSettings settings, JsonElement? previous)
        => _write(writer, _get(settings), previous);

    public override bool SameValue(AppSettings first, AppSettings second)
        => EqualityComparer<T>.Default.Equals(_get(first), _get(second));

    public override void Copy(AppSettings from, AppSettings to) => _set(to, _get(from));
}

/// <summary>
/// The settings file as it was read at one moment: what it was, the
/// settings it holds, and the exact content, which identifies that state
/// of the file in a later save.
/// </summary>
public sealed class SettingsSnapshot
{
    private SettingsSnapshot(
        SettingsLoadStatus status,
        byte[]? content,
        JsonElement? root,
        AppSettings settings,
        IReadOnlyList<SettingsField> ignored)
    {
        Status = status;
        Content = content;
        Root = root;
        Settings = settings;
        IgnoredFields = ignored;
    }

    public SettingsLoadStatus Status { get; }

    /// <summary>The settings of the file; the defaults when it is not usable.</summary>
    public AppSettings Settings { get; }

    /// <summary>The user-facing names of the values that were not understood.</summary>
    public IReadOnlyList<string> Ignored => IgnoredFields.Select(field => field.Label).ToList();

    public bool IsUsable => Status is SettingsLoadStatus.Loaded or SettingsLoadStatus.Degraded;

    internal byte[]? Content { get; }

    internal JsonElement? Root { get; }

    internal IReadOnlyList<SettingsField> IgnoredFields { get; }

    internal static SettingsSnapshot Missing => Unusable(SettingsLoadStatus.Missing, null);

    internal static SettingsSnapshot Inaccessible => Unusable(SettingsLoadStatus.Inaccessible, null);

    internal static SettingsSnapshot Unusable(SettingsLoadStatus status, byte[]? content)
        => new(status, content, null, new AppSettings(), Array.Empty<SettingsField>());

    internal static SettingsSnapshot Usable(
        byte[] content, JsonElement root, AppSettings settings, IReadOnlyList<SettingsField> ignored)
        => new(
            ignored.Count == 0 ? SettingsLoadStatus.Loaded : SettingsLoadStatus.Degraded,
            content, root, settings, ignored);

    /// <summary>
    /// True when both describe the same state of the file. The state of a
    /// file that could not be read is unknown, so it equals nothing.
    /// </summary>
    internal bool IsSameFileAs(SettingsSnapshot other)
    {
        if (Status == SettingsLoadStatus.Inaccessible || other.Status == SettingsLoadStatus.Inaccessible)
        {
            return false;
        }

        return Content is null || other.Content is null
            ? Content is null && other.Content is null
            : Content.AsSpan().SequenceEqual(other.Content);
    }
}
