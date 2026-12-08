using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using CapParse.Configuration;
using CapParse.OCR;
using CapParse.Themes;
using CapParse.UI;
using Button = System.Windows.Controls.Button;
using TextBlock = System.Windows.Controls.TextBlock;

namespace CapParse.Tests;

// The main window's size, layout and feedback (beta.6 M-UX4): a compact
// preferred size with a minimum that keeps both panes usable, both fitted
// to the work area; the action buttons wrap instead of being cut at the
// pane's edges; every control stays inside its pane at the default width,
// a narrower one and the minimum, at 100% and 125%, in both themes; the
// status line and the inline feedback tell the truth about the run and the
// clipboard.
//
// The window cannot be constructed here (it needs the real App, and the
// test host has a plain Application), so its XAML source is loaded without
// the class and the event handlers: the layout under test is exactly the
// markup the application compiles. Shares the WpfApp collection with the
// other classes that load XAML into the shared Application.
[Collection("WpfApp")]
public class MainWindowLayoutTests
{
    // Window frame and caption of a standard window, in DIPs.
    private const double FrameWidth = 16;
    private const double FrameHeight = 39;

    private const double MinimumUsefulHeight = 48;

    private const string LongNotice =
        "As configurações não puderam ser lidas com segurança. O arquivo foi preservado e o CapParse está usando os valores padrão nesta sessão.";

    // ------------------------------------------------------------------
    // Size

    [Fact]
    public void Window_HasACompactPreferredSize_AMinimum_AndOpensCentered()
        => WithWindow(ResolvedTheme.Light, window =>
        {
            Assert.Equal(960, window.Width);
            Assert.Equal(560, window.Height);
            Assert.Equal(720, window.MinWidth);
            Assert.Equal(440, window.MinHeight);
            Assert.Equal(WindowStartupLocation.CenterScreen, window.WindowStartupLocation);
            Assert.Equal(ResizeMode.CanResize, window.ResizeMode);
        });

    [Theory]
    // 1080p at 100%, 125%, 150%: the preferred size fits as it is.
    [InlineData(1920, 1032, 960, 560, 720, 440)]
    [InlineData(1536, 826, 960, 560, 720, 440)]
    [InlineData(1280, 688, 960, 560, 720, 440)]
    // 1366×768 at 125%: still fits.
    [InlineData(1093, 576, 960, 560, 720, 440)]
    // 1280×720 at 150%: the height is fitted, the minimum still fits.
    [InlineData(853, 448, 853, 448, 720, 440)]
    // 1080p at 200%: the height is fitted to the work area.
    [InlineData(960, 516, 960, 516, 720, 440)]
    // A tiny work area: even the minimum yields, so nothing exceeds it.
    [InlineData(640, 400, 640, 400, 640, 400)]
    public void FitToWorkArea_NeverExceedsTheWorkArea(
        double workWidth, double workHeight,
        double width, double height, double minWidth, double minHeight)
    {
        var fitted = MainWindow.FitToWorkArea(
            new MainWindow.WindowSize(960, 560, 720, 440),
            new Size(workWidth, workHeight));

        Assert.Equal(new MainWindow.WindowSize(width, height, minWidth, minHeight), fitted);
        Assert.True(fitted.Width <= workWidth && fitted.Height <= workHeight);
        Assert.True(fitted.Width >= fitted.MinWidth && fitted.Height >= fitted.MinHeight);
    }

    // ------------------------------------------------------------------
    // Layout

    public static TheoryData<ResolvedTheme, double, double, double, string, bool> Scenarios()
    {
        var data = new TheoryData<ResolvedTheme, double, double, double, string, bool>();
        foreach (var theme in new[] { ResolvedTheme.Light, ResolvedTheme.Dark })
        {
            foreach (var scale in new[] { 1.0, 1.25 })
            {
                foreach (var state in new[] { "idle", "processing", "failed", "result" })
                {
                    data.Add(theme, 960, 560, scale, state, false);   // preferred size
                    data.Add(theme, 760, 560, scale, state, false);   // narrower
                    data.Add(theme, 720, 440, scale, state, true);    // minimum, with the notice
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public void EveryControl_StaysInsideItsPane(
        ResolvedTheme theme, double width, double height, double scale, string state, bool notice)
        => WithLayout(theme, width, height, scale, state, notice, (root, find) =>
        {
            foreach (var element in Shown(root).Where(IsChecked))
            {
                var bounds = BoundsIn(element, root);
                var pane = PaneBounds(element, root);
                Assert.True(Contains(pane, bounds),
                    $"{Label(element)} {bounds} is outside {pane} ({theme}, {width}×{height}, {scale:P0}, {state})");

                if (element is Button button)
                {
                    Assert.True(button.ActualWidth + 0.5 >= button.DesiredSize.Width - button.Margin.Left - button.Margin.Right,
                        $"{button.Name} is compressed");
                }
            }

            foreach (var name in new[] { "ResultPanel", "HistoryList" })
            {
                var element = find(name);
                if (IsShown(element, root))
                {
                    Assert.True(element.ActualHeight >= MinimumUsefulHeight,
                        $"{name} is {element.ActualHeight:0} DIP high ({width}×{height}, {scale:P0}, {state})");
                }
            }
        });

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    public void Actions_ShareOneLineAtThePreferredWidth(double scale)
        => WithLayout(ResolvedTheme.Light, 960, 560, scale, "result", false, (root, find) =>
        {
            var tops = ActionButtons(find).Select(b => Math.Round(BoundsIn(b, root).Top)).Distinct();
            Assert.Single(tops);
        });

    [Theory]
    [InlineData(760, 1.0)]
    [InlineData(720, 1.0)]
    [InlineData(720, 1.25)]
    public void Actions_WrapIntoTwoCenteredLines_WhenThePaneIsNarrower(double width, double scale)
        => WithLayout(ResolvedTheme.Light, width, 440, scale, "result", true, (root, find) =>
        {
            var copy = BoundsIn(find("CopyButton"), root);
            var copyImage = BoundsIn(find("CopyImageButton"), root);
            var save = BoundsIn(find("SaveImageButton"), root);

            // "Copiar texto" and "Copiar imagem" share the first line;
            // "Salvar imagem" is alone on the second.
            Assert.Equal(Math.Round(copy.Top), Math.Round(copyImage.Top));
            Assert.True(save.Top >= copy.Bottom, $"Salvar imagem {save} is not below Copiar texto {copy}");

            // Each line is centered in the pane, not only the row as a
            // whole: a WrapPanel centers the block and leaves the shorter
            // second line at its left edge.
            var pane = PaneBounds(find("ActionRow"), root);
            var paneCentre = (pane.Left + pane.Right) / 2;
            Assert.InRange((copy.Left + copyImage.Right) / 2 - paneCentre, -1, 1);
            Assert.InRange((save.Left + save.Right) / 2 - paneCentre, -1, 1);
        });

    [Fact]
    public void ReadOnlyAreas_ApplyTheirPaddingOnce()
        => WithLayout(ResolvedTheme.Light, 960, 560, 1.0, "result", false, (_, find) =>
        {
            // WPF already applies a TextBox's Padding inside its content
            // host; a template that also binds the host's margin to it
            // spends twice the padding on every side.
            foreach (var name in new[] { "ResultText", "HistoryText" })
            {
                var box = (TextBox)find(name);
                var expected = box.ActualHeight - box.Padding.Top - box.Padding.Bottom;
                Assert.InRange(Viewport(box).ViewportHeight, expected - 0.5, expected + 0.5);
            }
        });

    [Theory]
    [InlineData(1.0, true)]
    [InlineData(1.25, true)]
    [InlineData(1.0, false)]
    [InlineData(1.25, false)]
    public void TextAreas_ShowWholeLines_AtTheMinimumSize(double scale, bool notice)
        => WithLayout(ResolvedTheme.Light, 720, 440, scale, "result", notice, (_, find) =>
        {
            // The minimum size, with the settings notice and the actions on
            // two lines, still shows the text itself: three lines of the
            // result and two of the selected history entry, the rest a
            // scroll away.
            foreach (var (name, lines) in new[] { ("ResultText", 3), ("HistoryText", 2) })
            {
                var box = (TextBox)find(name);
                var lineHeight = box.FontFamily.LineSpacing * box.FontSize;
                var viewport = Viewport(box).ViewportHeight;
                Assert.True(viewport >= lines * lineHeight,
                    $"{name} shows {viewport / lineHeight:0.00} lines, fewer than {lines} ({scale:P0}, notice {notice})");
            }
        });

    [Fact]
    public void AccentAndNeutralButtons_HaveTheSameHeight()
        => WithLayout(ResolvedTheme.Light, 960, 560, 1.0, "result", false, (_, find) =>
        {
            var heights = ActionButtons(find).Append((Button)find("HistoryCopyButton"))
                .Select(b => b.ActualHeight).Distinct();
            Assert.Single(heights);
        });

    [Fact]
    public void FeedbackAndStatus_AreLiveRegions_AndEveryButtonHasAName()
        => WithLayout(ResolvedTheme.Light, 960, 560, 1.0, "result", false, (root, find) =>
        {
            foreach (var name in new[] { "StatusText", "CopyFeedback", "ImageCopyFeedback", "ImageSaveFeedback", "HistoryCopyFeedback" })
            {
                Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(find(name)));
            }

            foreach (var button in Descendants(root).OfType<Button>())
            {
                var name = AutomationProperties.GetName(button);
                Assert.False(string.IsNullOrWhiteSpace(name) && button.Content is not string { Length: > 0 },
                    $"{button.Name} has no accessible name");
            }
        });

    // ------------------------------------------------------------------
    // Status line

    [Fact]
    public void Status_DescribesEachPhase()
    {
        Assert.Equal("Ainda não há resultado.", ResultStatus.For(OcrPhase.Idle, false));
        Assert.Equal("Reconhecendo a região selecionada…", ResultStatus.For(OcrPhase.Processing, true));
        Assert.Equal("Nenhum texto foi reconhecido nesta região.", ResultStatus.For(OcrPhase.NoText, false));
        Assert.Equal("Não foi possível reconhecer o texto na região capturada.", ResultStatus.For(OcrPhase.Failed, false));
        Assert.Null(ResultStatus.For(OcrPhase.Succeeded, true));
    }

    [Theory]
    [InlineData(OcrPhase.NoText)]
    [InlineData(OcrPhase.Failed)]
    public void Status_WithoutText_SaysTheImageIsStillAvailable_OnlyWhenItIs(OcrPhase phase)
    {
        Assert.EndsWith(ResultStatus.ImageStillAvailable, ResultStatus.For(phase, true));
        Assert.DoesNotContain(ResultStatus.ImageStillAvailable, ResultStatus.For(phase, false));
    }

    [Fact]
    public void Status_LeavesHowToCaptureToTheShortcutHint()
    {
        // The hint under the title knows the mode and the shortcuts in
        // force; a second, generic instruction would contradict it in the
        // direct mode.
        foreach (var phase in Enum.GetValues<OcrPhase>())
        {
            foreach (var hasImage in new[] { false, true })
            {
                Assert.DoesNotContain("Capture", ResultStatus.For(phase, hasImage) ?? string.Empty);
            }
        }
    }

    [Theory]
    [InlineData("OcrFailureMessage", ResultStatus.Failed)]
    [InlineData("NoTextMessage", ResultStatus.NoText)]
    public void Status_UsesTheSameSentenceAsTheDirectModeFeedback(string directConstant, string status)
    {
        // One outcome, one wording: the direct mode reports the same
        // outcomes through the toast.
        var direct = typeof(DirectActionRunner)
            .GetField(directConstant, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?.GetRawConstantValue();

        Assert.Equal(direct, status);
    }

    // ------------------------------------------------------------------
    // Inline feedback

    [Fact]
    public void Feedback_ACopyClearsTheOtherClipboardFeedback_ButNotTheSavedFile()
        => FirstRunWindowTests.RunOnStaThread(() =>
        {
            var text = new TextBlock();
            var image = new TextBlock();
            var history = new TextBlock();
            var saved = new TextBlock();
            var feedback = new ActionFeedback(text, image, history);

            feedback.Show(text, "Texto copiado!");
            feedback.Show(saved, "Imagem salva!");
            Assert.Equal("Texto copiado!", text.Text);

            feedback.Show(image, "Imagem copiada!");
            Assert.Equal(string.Empty, text.Text);
            Assert.Equal("Imagem copiada!", image.Text);
            Assert.Equal("Imagem salva!", saved.Text);

            feedback.Show(history, "Texto copiado!");
            Assert.Equal(string.Empty, image.Text);
            Assert.Equal("Texto copiado!", history.Text);
            Assert.Equal("Imagem salva!", saved.Text);
        });

    [Fact]
    public void Feedback_ClearsOnlyItsSlot_AndRefusesAnEmptyMessage()
        => FirstRunWindowTests.RunOnStaThread(() =>
        {
            var text = new TextBlock();
            var saved = new TextBlock();
            var feedback = new ActionFeedback(text);
            feedback.Show(text, "Texto copiado!");
            feedback.Show(saved, "Imagem salva!");

            ActionFeedback.Clear(text);

            Assert.Equal(string.Empty, text.Text);
            Assert.Equal("Imagem salva!", saved.Text);
            Assert.Throws<ArgumentException>(() => feedback.Show(text, string.Empty));
        });

    [Fact]
    public void EveryAction_ClearsItsFeedbackBeforeTrying()
    {
        // A failure is reported by a dialog; the slot must not keep the
        // "copied"/"saved" of an earlier attempt next to it.
        var source = File.ReadAllText(Locate("MainWindow.xaml.cs"));
        foreach (var (handler, slot) in new[]
                 {
                     ("CopyText_Click", "CopyFeedback"), ("CopyImage_Click", "ImageCopyFeedback"),
                     ("SaveImage_Click", "ImageSaveFeedback"), ("HistoryCopy_Click", "HistoryCopyFeedback")
                 })
        {
            var body = source[source.IndexOf($"void {handler}(", StringComparison.Ordinal)..];
            var clear = body.IndexOf($"ActionFeedback.Clear({slot});", StringComparison.Ordinal);
            var attempt = body.IndexOf(".Try", StringComparison.Ordinal);
            Assert.True(clear >= 0 && clear < attempt, $"{handler} must clear {slot} before trying");
        }
    }

    // ------------------------------------------------------------------

    private static IEnumerable<Button> ActionButtons(Func<string, FrameworkElement> find)
        => new[] { "CopyButton", "CopyImageButton", "SaveImageButton" }.Select(n => (Button)find(n));

    private static ScrollViewer Viewport(TextBox box)
        => Descendants(box).OfType<ScrollViewer>().First();

    private static bool IsChecked(FrameworkElement element)
        => element is Button || (element is TextBlock text && text.Name.Length > 0);

    private static string Label(FrameworkElement element)
        => element.Name.Length > 0 ? element.Name : element.GetType().Name;

    private static bool Contains(Rect outer, Rect inner)
        => inner.Left >= outer.Left - 0.5 && inner.Top >= outer.Top - 0.5
           && inner.Right <= outer.Right + 0.5 && inner.Bottom <= outer.Bottom + 0.5;

    private static Rect BoundsIn(FrameworkElement element, Visual root)
        => element.TransformToAncestor(root).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

    // The rounded surface (a pane, or the root for the title rows) the
    // element is drawn on: whatever crosses its edges is cut or overlaps.
    private static Rect PaneBounds(FrameworkElement element, FrameworkElement root)
    {
        for (var current = VisualTreeHelper.GetParent(element); current is not null && current != root; current = VisualTreeHelper.GetParent(current))
        {
            if (current is Border { CornerRadius.TopLeft: 8 } pane && pane.Name.Length == 0)
            {
                return BoundsIn(pane, root);
            }
        }

        return new Rect(0, 0, root.ActualWidth, root.ActualHeight);
    }

    private static IEnumerable<FrameworkElement> Shown(FrameworkElement root)
        => Descendants(root).OfType<FrameworkElement>().Where(e => IsShown(e, root));

    // Not connected to a presentation source, so IsVisible is always false:
    // an element is shown when it and its ancestors are Visible.
    private static bool IsShown(DependencyObject element, DependencyObject root)
    {
        for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }

            if (current == root)
            {
                return true;
            }
        }

        return true;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

    /// <summary>
    /// The window's content laid out in a client area of a
    /// <paramref name="width"/> × <paramref name="height"/> window at
    /// <paramref name="scale"/>, with the window in <paramref name="state"/>
    /// as MainWindow.xaml.cs would put it.
    /// </summary>
    private static void WithLayout(
        ResolvedTheme theme, double width, double height, double scale, string state, bool notice,
        Action<FrameworkElement, Func<string, FrameworkElement>> test)
        => WithWindow(theme, window =>
        {
            FrameworkElement Find(string name)
                => window.FindName(name) as FrameworkElement ?? throw new InvalidOperationException($"{name} not found");

            Present(Find, state, notice);

            var content = (UIElement)window.Content;
            window.Content = null;
            var root = new Border
            {
                Child = content,
                Width = width - FrameWidth,
                Height = height - FrameHeight,
                Resources = window.Resources
            };
            VisualTreeHelper.SetRootDpi(root, new DpiScale(scale, scale));
            root.Measure(new Size(root.Width, root.Height));
            root.Arrange(new Rect(0, 0, root.Width, root.Height));
            root.UpdateLayout();

            test(root, Find);
        });

    private static void Present(Func<string, FrameworkElement> find, string state, bool notice)
    {
        ((TextBlock)find("HintText")).Text = "Capture uma região (Ctrl + Shift + X) para reconhecer o texto.";
        if (notice)
        {
            var text = (TextBlock)find("SettingsNoticeText");
            text.Text = LongNotice;
            text.Visibility = Visibility.Visible;
        }

        var hasImage = state != "idle";
        find("CopyImageButton").IsEnabled = hasImage;
        find("SaveImageButton").IsEnabled = hasImage;
        var status = (TextBlock)find("StatusText");

        switch (state)
        {
            case "idle":
                status.Text = ResultStatus.For(OcrPhase.Idle, false);
                break;

            case "processing":
                status.Text = ResultStatus.For(OcrPhase.Processing, true);
                find("ProcessingBar").Visibility = Visibility.Visible;
                break;

            case "failed":
                status.Text = ResultStatus.For(OcrPhase.Failed, true);
                break;

            case "result":
                status.Visibility = Visibility.Collapsed;
                find("ResultPanel").Visibility = Visibility.Visible;
                ((TextBox)find("ResultText")).Text = "Relatório trimestral\nReceita: R$ 1.250.000\nDespesas: R$ 830.000";
                find("CopyButton").IsEnabled = true;
                ((TextBlock)find("CopyFeedback")).Text = "Texto copiado!";
                ((TextBlock)find("ImageSaveFeedback")).Text = "Imagem salva!";
                var list = (ListBox)find("HistoryList");
                list.ItemsSource = new[]
                {
                    new { DisplayTime = "14:32:10", Preview = "Relatório trimestral Receita: R$ 1.250.000 Despesas" },
                    new { DisplayTime = "14:20:03", Preview = "Erro 0x80070005: acesso negado" }
                };
                list.SelectedIndex = 1;
                find("HistoryEmpty").Visibility = Visibility.Collapsed;
                var history = (TextBox)find("HistoryText");
                history.Text = "Erro 0x80070005: acesso negado";
                history.Visibility = Visibility.Visible;
                find("HistoryCopyButton").IsEnabled = true;
                ((TextBlock)find("HistoryCopyFeedback")).Text = "Texto copiado!";
                break;
        }
    }

    private static void WithWindow(ResolvedTheme theme, Action<Window> test)
        => FirstRunWindowTests.RunOnStaThread(() =>
        {
            TestApplication.Ensure();
            TestApplication.RemoveThemeDictionaries();
            try
            {
                var preference = theme == ResolvedTheme.Light ? ThemePreference.Light : ThemePreference.Dark;
                new ThemeService(new ThemeResolver(() => theme)).Apply(preference);

                // The class and the handlers belong to the compiled window;
                // the markup alone is the layout. The compiled markup names
                // its own types without an assembly (the markup compiler
                // rejects its own assembly there); a loose XamlReader needs
                // it.
                var xaml = Regex.Replace(
                    File.ReadAllText(Locate("MainWindow.xaml")),
                    @"\s(x:Class|Click|SelectionChanged|Icon)=""[^""]*""",
                    string.Empty)
                    .Replace(@"""clr-namespace:CapParse.UI""", @"""clr-namespace:CapParse.UI;assembly=CapParse""", StringComparison.Ordinal);
                test((Window)XamlReader.Parse(xaml));
            }
            finally
            {
                TestApplication.RemoveThemeDictionaries();
            }
        });

    // The XAML and code sources are not copied next to the test binary:
    // resolve them from the repository layout.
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
