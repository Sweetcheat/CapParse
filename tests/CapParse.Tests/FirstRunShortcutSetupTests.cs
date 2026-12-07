using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CapParse.Configuration;
using CapParse.Themes;
using Button = System.Windows.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;

namespace CapParse.Tests;

// The first-run presentation after beta.6 M-UX3: two real decisions
// ("Começar" and "Usar o Modo Direto", no "Agora não"), a direct choice that
// leaves no working shortcut offering "Configurar atalhos" instead of a dead
// end, a direct mode that already works not asking for setup again, and the
// "start with Windows" switch writing its state. Built on an STA thread with
// the shared test Application; shares the WpfApp collection because some
// tests apply the theme dictionaries.
[Collection("WpfApp")]
public class FirstRunShortcutSetupTests
{
    private const string Outcome = "Modo Direto ativado. Defina pelo menos um atalho para começar a capturar.";

    [Fact]
    public void ChoiceCard_OffersExactlyTwoDecisions()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var window = new FirstRunWindow("x", false, _ => null);

            var choice = (Border)window.FindName("ChoiceCard");
            var buttons = Descendants(choice).OfType<Button>().Select(button => button.Name).ToList();

            Assert.Equal(new[] { "TraditionalButton", "DirectButton" }, buttons);
            Assert.Equal("Começar", ((Button)window.FindName("TraditionalButton")).Content);
            Assert.Equal("Usar o Modo Direto", ((Button)window.FindName("DirectButton")).Content);
            Assert.Null(window.FindName("DeferButton"));
            window.Close();
        });
    }

    [Fact]
    public void DirectChoice_WithoutAWorkingShortcut_OffersConfigureShortcuts()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var window = new FirstRunWindow(
                "x", false, _ => Outcome,
                needsShortcutSetup: () => true,
                configureShortcuts: () => { });

            Click(window, "DirectButton");

            var configure = (Button)window.FindName("ConfigureShortcutsButton");
            var close = (Button)window.FindName("CloseButton");
            Assert.Equal(Visibility.Visible, configure.Visibility);
            Assert.True(configure.IsDefault);
            Assert.False(close.IsDefault);
            Assert.Equal(Visibility.Visible, close.Visibility);
            Assert.Equal(Outcome, ((TextBlock)window.FindName("DirectConfirmationMessage")).Text);
            window.Close();
        });
    }

    [Fact]
    public void ConfigureShortcuts_ClosesThePresentation_AndOpensTheShortcutSettingsOnce()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var opened = 0;
            var closedBeforeOpening = false;
            FirstRunWindow window = null!;
            var closed = false;
            window = new FirstRunWindow(
                "x", false, _ => Outcome,
                needsShortcutSetup: () => true,
                configureShortcuts: () =>
                {
                    opened++;
                    closedBeforeOpening = closed;
                });
            window.Closed += (_, _) => closed = true;

            Click(window, "DirectButton");
            Click(window, "ConfigureShortcutsButton");

            Assert.Equal(1, opened);
            Assert.True(closed);
            Assert.True(closedBeforeOpening, "the presentation closes before the settings open");
            Assert.Equal(FirstRunModeChoice.Direct, window.Choice);
        });
    }

    [Fact]
    public void DirectChoice_ThatAlreadyWorks_DoesNotAskForSetupAgain()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var opened = 0;
            var window = new FirstRunWindow(
                "x", false, _ => "O Modo Direto já está ativo. Atalhos: Ctrl + Alt + T — OCR + copiar texto.",
                needsShortcutSetup: () => false,
                configureShortcuts: () => opened++);

            Click(window, "DirectButton");

            Assert.Equal(Visibility.Collapsed, ((Button)window.FindName("ConfigureShortcutsButton")).Visibility);
            Assert.True(((Button)window.FindName("CloseButton")).IsDefault);
            Click(window, "CloseButton");
            Assert.Equal(0, opened);
        });
    }

    [Fact]
    public void TraditionalOutcome_NeverOffersShortcutSetup()
    {
        // Choosing the traditional mode over an active direct mode shows its
        // outcome; it never points at the direct mode's shortcuts.
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var window = new FirstRunWindow(
                "x", true, _ => "Modo Tradicional ativado: o Modo Direto foi desativado.",
                needsShortcutSetup: () => true,
                configureShortcuts: () => throw new InvalidOperationException("opened"));

            Click(window, "TraditionalButton");

            Assert.Equal(Visibility.Collapsed, ((Button)window.FindName("ConfigureShortcutsButton")).Visibility);
            window.Close();
        });
    }

    [Fact]
    public void TraditionalChoice_OnANewInstallation_StillClosesAtOnce()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var window = new FirstRunWindow(
                "x", false, direct => direct ? throw new InvalidOperationException("direct") : null,
                needsShortcutSetup: () => true,
                configureShortcuts: () => throw new InvalidOperationException("opened"));
            var closed = false;
            window.Closed += (_, _) => closed = true;

            Click(window, "TraditionalButton");

            Assert.True(closed);
            Assert.Equal(FirstRunModeChoice.Traditional, window.Choice);
        });
    }

    [Fact]
    public void StartWithWindows_IsASwitchThatWritesItsState()
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            var enabled = false;
            var window = new FirstRunWindow(
                "x", false, _ => null, false, on =>
                {
                    enabled = on;
                    return new StartWithWindowsResult(on, null, null);
                });
            var toggle = (ToggleButton)window.FindName("StartWithWindowsToggle");
            toggle.ApplyTemplate();
            var state = (TextBlock)toggle.Template.FindName("StateText", toggle);

            Assert.Equal("Desativado", state.Text);
            toggle.IsChecked = true;
            Assert.True(enabled);
            Assert.Equal("Ativado", state.Text);
            window.Close();
        });
    }

    [Theory]
    [InlineData(ResolvedTheme.Light)]
    [InlineData(ResolvedTheme.Dark)]
    public void BothCards_LoadInBothThemes(ResolvedTheme theme)
    {
        FirstRunWindowTests.RunOnStaThread(() =>
        {
            TestApplication.Ensure();
            TestApplication.RemoveThemeDictionaries();
            try
            {
                var preference = theme == ResolvedTheme.Light ? ThemePreference.Light : ThemePreference.Dark;
                new ThemeService(new ThemeResolver(() => theme)).Apply(preference);

                var window = new FirstRunWindow(
                    "x", false, _ => Outcome, true, on => new StartWithWindowsResult(on, null, null),
                    () => true, () => { });
                var content = (FrameworkElement)window.Content;
                content.Measure(new Size(504, double.PositiveInfinity));
                Assert.True(content.DesiredSize.Height > 0);

                // The outcome card, with its two actions, instantiates too.
                Click(window, "DirectButton");
                content.Measure(new Size(504, double.PositiveInfinity));
                content.Arrange(new Rect(content.DesiredSize));
                Assert.True(((Button)window.FindName("ConfigureShortcutsButton")).ActualWidth > 0);
                window.Close();
            }
            finally
            {
                TestApplication.RemoveThemeDictionaries();
            }
        });
    }

    private static void Click(Window window, string name)
    {
        var button = (Button)window.FindName(name);
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }
}
