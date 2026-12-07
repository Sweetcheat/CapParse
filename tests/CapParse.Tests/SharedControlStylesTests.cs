using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Button = System.Windows.Controls.Button;

namespace CapParse.Tests;

// Themes/Controls.xaml (beta.6 M-UX0) is the single definition of the
// control styles the three windows share. Each window merges it into its own
// Window.Resources: the dictionary must load from the compiled assembly,
// carry every shared style, be merged by every window, and never be shadowed
// by a second, window-local definition of the same resource.
//
// Shares the WpfApp collection: loading the compiled dictionary must not
// race with the window tests in WPF's resource package.
[Collection("WpfApp")]
public class SharedControlStylesTests
{
    private const string SharedSource = "/CapParse;component/Themes/Controls.xaml";

    private static readonly string[] Windows =
    {
        "MainWindow.xaml", "SettingsWindow.xaml", "FirstRunWindow.xaml"
    };

    private static readonly string[] SharedKeys =
    {
        "ButtonTemplate", "AccentButtonStyle", "ListBoxItemTemplate", "PaneHeaderStyle",
        "SwitchTemplate", "SwitchStyle", "OptionRadioTemplate", "OptionRadioStyle"
    };

    // The implicit (TargetType-keyed) styles of the shared dictionary.
    private static readonly string[] SharedImplicitTargets = { "Button", "ListBoxItem" };

    [Fact]
    public void SharedDictionary_LoadsFromTheAssembly_WithEverySharedStyle()
    {
        TestApplication.Ensure();
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var dictionary = new ResourceDictionary
            {
                Source = new Uri(SharedSource, UriKind.Relative)
            };

            foreach (var key in SharedKeys)
            {
                Assert.True(dictionary.Contains(key), $"Controls.xaml does not define {key}");
            }

            Assert.IsType<ControlTemplate>(dictionary["ButtonTemplate"]);
            Assert.IsType<ControlTemplate>(dictionary["SwitchTemplate"]);
            Assert.Equal(typeof(Button), ((Style)dictionary["AccentButtonStyle"]).TargetType);
            Assert.Equal(typeof(ToggleButton), ((Style)dictionary["SwitchStyle"]).TargetType);
            Assert.False(dictionary.Contains("ToggleSwitchStyle"), "the old toggle style was replaced by SwitchStyle");
            Assert.Equal(typeof(Button), ((Style)dictionary[typeof(Button)]).TargetType);
            Assert.Equal(typeof(ListBoxItem), ((Style)dictionary[typeof(ListBoxItem)]).TargetType);
        });
    }

    [Theory]
    [InlineData("MainWindow.xaml")]
    [InlineData("SettingsWindow.xaml")]
    [InlineData("FirstRunWindow.xaml")]
    public void EveryWindow_MergesTheSharedDictionary(string window)
    {
        Assert.Contains($"Source=\"{SharedSource}\"", ReadSource(window));
    }

    [Theory]
    [InlineData("MainWindow.xaml")]
    [InlineData("SettingsWindow.xaml")]
    [InlineData("FirstRunWindow.xaml")]
    public void NoWindow_RedefinesASharedResource(string window)
    {
        var xaml = ReadSource(window);

        foreach (var key in SharedKeys)
        {
            Assert.DoesNotContain($"x:Key=\"{key}\"", xaml);
        }

        foreach (var target in SharedImplicitTargets)
        {
            Assert.DoesNotContain($"<Style TargetType=\"{target}\">", xaml);
        }
    }

    [Fact]
    public void TheWindowList_CoversEveryWindow()
    {
        // A new top-level window XAML must decide whether it merges the
        // shared styles; this keeps the list above honest.
        var directory = Path.GetDirectoryName(Locate("MainWindow.xaml"))!;
        var found = Directory.GetFiles(directory, "*Window.xaml")
            .Select(Path.GetFileName)
            .OrderBy(name => name);

        Assert.Equal(Windows.OrderBy(name => name), found);
    }

    private static string ReadSource(string file) => File.ReadAllText(Locate(file));

    // The XAML sources are compiled to BAML, not copied next to the test
    // binary: resolve them from the repository layout.
    private static string Locate(string file)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (var depth = 0; directory is not null && depth < 8; depth++)
        {
            var candidate = Path.Combine(directory.FullName, "src", "CapParse", file);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException($"{file} not found above the test output directory.");
    }
}
