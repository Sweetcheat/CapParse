using System.Text;
using CapParse.Configuration;

namespace CapParse.Tests;

// The format of the settings file: what is understood, what is preserved.
public class SettingsDocumentTests
{
    private const string Hotkey = "\"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65 }";

    private static SettingsSnapshot Parse(string json) => SettingsDocument.Parse(Encoding.UTF8.GetBytes(json));

    private static string Compose(AppSettings settings, SettingsSnapshot? previous, bool replaceIgnored = false)
        => Encoding.UTF8.GetString(SettingsDocument.Compose(settings, previous, replaceIgnored));

    [Fact]
    public void EverySettingIsAField_WithItsOwnValue()
    {
        // A setting that is not a field would be lost by a copy, a merge
        // and a save alike.
        Assert.Equal(
            typeof(AppSettings).GetProperties().Select(p => p.Name).Order(),
            SettingsDocument.Fields.Select(f => f.Name).Order());

        var changed = new AppSettings
        {
            CaptureHotkey = new HotkeySetting(2, 65),
            FirstRunPresented = true,
            ThemePreference = ThemePreference.Dark,
            DirectModeEnabled = true,
            DirectCopyImageHotkey = new HotkeySetting(2, 66),
            DirectCopyTextHotkey = new HotkeySetting(2, 67),
            DirectSaveImageHotkey = new HotkeySetting(2, 68),
            DirectSavePolicy = ImageSavePolicy.Automatic,
            DirectSaveFolder = "C:\\Capturas ç \"x\"",
            StartWithWindowsEnabled = true
        };

        foreach (var field in SettingsDocument.Fields)
        {
            var one = new AppSettings();
            Assert.False(field.SameValue(one, changed));
            field.Copy(changed, one);
            Assert.True(field.SameValue(one, changed));
            Assert.Single(SettingsDocument.Fields, f => !f.SameValue(one, new AppSettings()));
        }

        Assert.True(changed.Clone().HasSameValues(changed));
        var read = SettingsDocument.Parse(SettingsDocument.Compose(changed, null, false));
        Assert.Equal(SettingsLoadStatus.Loaded, read.Status);
        Assert.True(read.Settings.HasSameValues(changed));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("1")]
    [InlineData("\0\0\0\0")]
    [InlineData("{ this is not json ")]
    [InlineData("{ }")]
    [InlineData("{ \"Version\": null }")]
    [InlineData("{ \"Version\": \"1\" }")]
    [InlineData("{ \"Version\": 1.5 }")]
    [InlineData("{ \"Version\": 1, " + Hotkey + " } trailing")]
    [InlineData("{ \"Version\": 1, " + Hotkey + ", \"Version\": 1 }")]
    [InlineData("{ \"Version\": 1, " + Hotkey + ", \"DirectSaveFolder\": \"\\ud800\" }")]
    [InlineData("{ \"Version\": 1, " + Hotkey + ", \"Unknown\": { \"deep\": \"\\ud800\" } }")]
    [InlineData("{ \"Version\": 1, " + Hotkey + ", \"\\ud800\": 1 }")]
    public void NotASettingsDocument_IsInvalid(string json)
    {
        var snapshot = Parse(json);

        Assert.Equal(SettingsLoadStatus.Invalid, snapshot.Status);
        Assert.False(snapshot.IsUsable);
        Assert.True(snapshot.Settings.HasSameValues(new AppSettings()));
    }

    [Theory]
    [InlineData("\"ThemePreference\": \"dark\", \"ThemePreference\": \"light\"")]
    [InlineData("\"Unknown\": 1, \"Unknown\": 1")]
    [InlineData("\"ThemePreference\": \"dark\", \"\\u0054hemePreference\": \"light\"")]
    [InlineData("\"DirectCopyImageHotkey\": { \"Modifiers\": 2, \"Modifiers\": 4, \"Key\": 65 }")]
    [InlineData("\"DirectCopyImageHotkey\": { \"Modifiers\": 2, \"Key\": 65, \"Note\": 1, \"Note\": 2 }")]
    [InlineData("\"Future\": { \"a\": { \"b\": { \"c\": 1, \"c\": 1 } } }")]
    [InlineData("\"Future\": { \"a\": 1, \"\\u0061\": 2 }")]
    [InlineData("\"Future\": [1, { \"a\": 1, \"a\": 2 }]")]
    [InlineData("\"Future\": [[{ \"x\": [{ \"a\": 1, \"a\": null }] }]]")]
    public void ARepeatedName_AtAnyLevel_IsInvalid(string property)
        => Assert.Equal(
            SettingsLoadStatus.Invalid,
            Parse($"{{ \"Version\": 1, {Hotkey}, {property} }}").Status);

    [Fact]
    public void ARepeatedName_InTheCaptureHotkey_IsInvalid()
    {
        var snapshot = Parse(
            "{ \"Version\": 1, \"CaptureHotkey\": { \"Modifiers\": 2, \"Modifiers\": 4, \"Key\": 65 } }");

        Assert.Equal(SettingsLoadStatus.Invalid, snapshot.Status);
        Assert.True(snapshot.Settings.HasSameValues(new AppSettings()));
    }

    [Fact]
    public void TheSameName_InDifferentObjects_IsNotARepetition_AndIsPreserved()
    {
        var snapshot = Parse(
            $"{{ \"Version\": 1, {Hotkey}, \"DirectCopyImageHotkey\": {{ \"Modifiers\": 2, \"Key\": 66 }}, "
            + "\"Key\": 1, \"key\": 2, \"Future\": { \"Version\": 9, \"Key\": { \"Key\": [ { \"Key\": 1.50 }, { \"Key\": 2 } ] } } }");

        Assert.Equal(SettingsLoadStatus.Loaded, snapshot.Status);
        Assert.Equal(new HotkeySetting(2, 66), snapshot.Settings.DirectCopyImageHotkey);

        var settings = snapshot.Settings.Clone();
        settings.ThemePreference = ThemePreference.Dark;
        var written = Parse(Compose(settings, snapshot));
        Assert.Equal(SettingsLoadStatus.Loaded, written.Status);
        Assert.True(written.Settings.HasSameValues(settings));
        var key = written.Root!.Value.GetProperty("Future").GetProperty("Key").GetProperty("Key");
        Assert.Equal("1.50", key[0].GetProperty("Key").GetRawText());
        Assert.Equal(2, key[1].GetProperty("Key").GetInt32());
        Assert.Equal(2, written.Root!.Value.GetProperty("key").GetInt32());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(2147483647)]
    public void AnotherVersion_OlderOrNewer_IsUnsupported(int version)
        => Assert.Equal(
            SettingsLoadStatus.UnsupportedVersion,
            Parse($"{{ \"Version\": {version}, \"CaptureHotkey\": \"another shape\" }}").Status);

    [Fact]
    public void MalformedText_IsInvalid_InsteadOfReadingAsReplacementCharacters()
    {
        var bytes = Encoding.UTF8.GetBytes($"{{ \"Version\": 1, {Hotkey}, \"DirectSaveFolder\": \"C:?\" }}");
        bytes[Array.IndexOf(bytes, (byte)'?')] = 0xFF;

        Assert.Equal(SettingsLoadStatus.Invalid, SettingsDocument.Parse(bytes).Status);
    }

    [Fact]
    public void AByteOrderMark_IsAccepted()
    {
        var json = $"{{ \"Version\": 1, {Hotkey}, \"DirectSaveFolder\": \"ç\" }}";
        foreach (var encoding in new Encoding[]
        {
            new UTF8Encoding(true), new UnicodeEncoding(false, true), new UnicodeEncoding(true, true)
        })
        {
            var snapshot = SettingsDocument.Parse(encoding.GetPreamble().Concat(encoding.GetBytes(json)).ToArray());
            Assert.Equal(SettingsLoadStatus.Loaded, snapshot.Status);
            Assert.Equal("ç", snapshot.Settings.DirectSaveFolder);
        }
    }

    [Theory]
    [InlineData("\"ThemePreference\": \"sepia\"", "tema")]
    [InlineData("\"ThemePreference\": 3", "tema")]
    [InlineData("\"DirectSavePolicy\": \"cloud\"", "política de salvamento")]
    [InlineData("\"DirectSavePolicy\": []", "política de salvamento")]
    [InlineData("\"DirectModeEnabled\": \"yes\"", "Modo Direto")]
    [InlineData("\"DirectSaveFolder\": 5", "pasta de salvamento")]
    [InlineData("\"DirectCopyImageHotkey\": 5", "atalho de copiar imagem")]
    [InlineData("\"DirectCopyTextHotkey\": { \"Modifiers\": 4, \"Key\": 67 }", "atalho de OCR + copiar texto")]
    [InlineData("\"DirectSaveImageHotkey\": { \"Modifiers\": 2, \"Key\": -1 }", "atalho de salvar imagem")]
    [InlineData("\"DirectSaveImageHotkey\": { \"Modifiers\": \"2\", \"Key\": 67 }", "atalho de salvar imagem")]
    [InlineData("\"FirstRunPresented\": \"yes\"", "primeira execução")]
    public void AValueThatIsNotUnderstood_DegradesOnlyItself_AndIsKeptUnlessReplaced(
        string property, string label)
    {
        var snapshot = Parse($"{{ \"Version\": 1, {Hotkey}, {property} }}");

        Assert.Equal(SettingsLoadStatus.Degraded, snapshot.Status);
        Assert.Equal(new[] { label }, snapshot.Ignored);
        Assert.Equal(new HotkeySetting(2, 65), snapshot.Settings.CaptureHotkey);

        var kept = Parse(Compose(snapshot.Settings, snapshot));
        Assert.Equal(new[] { label }, kept.Ignored);

        var replaced = Parse(Compose(snapshot.Settings, snapshot, replaceIgnored: true));
        Assert.Equal(SettingsLoadStatus.Loaded, replaced.Status);
        Assert.True(replaced.Settings.HasSameValues(snapshot.Settings));
    }

    [Theory]
    [InlineData("")]
    [InlineData(", \"CaptureHotkey\": null")]
    [InlineData(", \"CaptureHotkey\": { \"Modifiers\": 4, \"Key\": 88 }")]
    public void TheCaptureHotkey_IsRequired_AndFallsBackToTheDefault(string property)
    {
        var snapshot = Parse($"{{ \"Version\": 1, \"ThemePreference\": \"dark\"{property} }}");

        Assert.Equal(new[] { "atalho de captura" }, snapshot.Ignored);
        Assert.Equal(HotkeySetting.Default, snapshot.Settings.CaptureHotkey);
        Assert.Equal(ThemePreference.Dark, snapshot.Settings.ThemePreference);
    }

    [Fact]
    public void AFirstRunFlagThatIsNotUnderstood_IsNotAFirstRun()
        => Assert.True(Parse($"{{ \"Version\": 1, {Hotkey}, \"FirstRunPresented\": 7 }}").Settings.FirstRunPresented);

    [Fact]
    public void Writing_KeepsUnknownProperties_AndTheTextOfUnchangedValues()
    {
        var snapshot = Parse(
            "{ \"Future\": { \"n\": 1.50, \"list\": [1, null, \"ç\"] }, \"Version\": 1, "
            + "\"CaptureHotkey\": { \"Modifiers\": 2, \"Key\": 65, \"Note\": \"mine\", \"IsValid\": true, \"DisplayString\": \"Ctrl + A\" }, "
            + "\"ThemePreference\": \"  DaRk \" }");
        Assert.Equal(SettingsLoadStatus.Loaded, snapshot.Status);

        var settings = snapshot.Settings.Clone();
        settings.CaptureHotkey = new HotkeySetting(2, 66);
        var json = Compose(settings, snapshot, replaceIgnored: true);

        Assert.Contains("1.50", json);
        Assert.Contains("\"  DaRk \"", json);
        Assert.Contains("\"Note\": \"mine\"", json);
        // Derived from the previous combination: it would be wrong now.
        Assert.DoesNotContain("Ctrl + A", json);

        var read = Parse(json);
        Assert.True(read.Settings.HasSameValues(settings));
        Assert.Equal("ç", read.Root!.Value.GetProperty("Future").GetProperty("list")[2].GetString());

        // Editing twice loses nothing either.
        settings.ThemePreference = ThemePreference.Light;
        Assert.Contains("1.50", Compose(settings, read, replaceIgnored: true));
    }

    [Fact]
    public void NamesAreCaseSensitive_AndADifferentCaseIsPreserved()
    {
        var snapshot = Parse($"{{ \"Version\": 1, {Hotkey}, \"themePreference\": \"dark\" }}");

        Assert.Equal(ThemePreference.System, snapshot.Settings.ThemePreference);
        Assert.Contains("\"themePreference\": \"dark\"", Compose(snapshot.Settings, snapshot, true));
    }

    [Fact]
    public void Merge_AppliesOnlyWhatChanged()
    {
        var basis = new AppSettings();
        var mine = new AppSettings { ThemePreference = ThemePreference.Dark };
        var theirs = new AppSettings { DirectSaveFolder = "C:\\theirs", DirectModeEnabled = true };

        var merged = AppSettings.Merge(basis, mine, theirs);

        Assert.Equal(ThemePreference.Dark, merged.ThemePreference);
        Assert.Equal("C:\\theirs", merged.DirectSaveFolder);
        Assert.True(merged.DirectModeEnabled);
    }
}
