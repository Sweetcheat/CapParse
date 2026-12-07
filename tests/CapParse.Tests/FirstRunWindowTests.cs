using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using CapParse;
using CapParse.Configuration;

namespace CapParse.Tests;

// Regression tests for the first-run window's sizing (ui.md §23): the
// window must never clip its content. The layout is a SizeToContent=Height
// window whose content is capped at the available desktop area by a
// ScrollViewer, so the tests assert exactly those properties on the real
// window (constructed, never shown) plus the pure height-cap function.
//
// Shares the WpfApp collection with the other classes that load compiled
// XAML: WPF's resource package is not safe for concurrent loads from
// several STA threads (InitializeComponent racing in PackagePart).
[Collection("WpfApp")]
public class FirstRunWindowTests
{
    [Theory]
    [InlineData(768, 708)]   // a typical 1080p work area at 100% scale
    [InlineData(1040, 980)]  // a taller screen
    [InlineData(400, 340)]   // a low screen
    public void ContentMaxHeight_ReservesTheWindowChrome(
        double workAreaHeight,
        double expected)
    {
        Assert.Equal(expected, FirstRunWindow.ContentMaxHeight(workAreaHeight));
    }

    [Fact]
    public void ContentMaxHeight_AbsurdlySmallWorkArea_KeepsAMinimum()
    {
        // A work area smaller than the chrome reserve must not collapse the
        // content to zero: the window demands at least its minimum height.
        Assert.Equal(120, FirstRunWindow.ContentMaxHeight(100));
        Assert.Equal(120, FirstRunWindow.ContentMaxHeight(0));
    }

    [Fact]
    public void Window_SizesToContentHeight_AndCapsAtWorkArea()
    {
        // WPF windows require an STA thread; xUnit's test threads are MTA,
        // so the window is constructed on a dedicated STA thread.
        RunOnStaThread(() =>
        {
            var window = NewWindow();

            // The fixed 300 DIP height that clipped the content is gone:
            // the window grows with its content instead.
            Assert.Equal(SizeToContent.Height, window.SizeToContent);
            Assert.True(double.IsNaN(window.Height), "the window must not carry a fixed height");

            // The width is the one established by the design.
            Assert.Equal(520, window.Width);
            Assert.Equal(ResizeMode.NoResize, window.ResizeMode);

            // The content sits in a scroll viewer that caps its growth at
            // the available desktop area: extreme font/DPI combinations
            // scroll instead of extending the window past the screen.
            var scroller = Assert.IsType<ScrollViewer>(window.Content);
            Assert.Equal(ScrollBarVisibility.Auto, scroller.VerticalScrollBarVisibility);
            Assert.Equal(ScrollBarVisibility.Disabled, scroller.HorizontalScrollBarVisibility);

            if (SystemParameters.WorkArea.Height > 0)
            {
                var max = FirstRunWindow.ContentMaxHeight(SystemParameters.WorkArea.Height);
                Assert.Equal(max, scroller.MaxHeight);
                Assert.InRange(scroller.MaxHeight, 120, SystemParameters.WorkArea.Height);
            }
        });
    }

    [Fact]
    public void Choice_DefaultsToDeferred_WhenTheWindowIsClosedWithoutChoosing()
    {
        // Closing the presentation without choosing (the X button, Esc)
        // keeps the traditional mode: the choice stays Deferred, so a
        // dismissed presentation never changes a setting.
        RunOnStaThread(() =>
        {
            var window = NewWindow();

            Assert.Equal(FirstRunModeChoice.Deferred, window.Choice);

            window.Close();

            Assert.Equal(FirstRunModeChoice.Deferred, window.Choice);
        });
    }

    [Theory]
    [InlineData("TraditionalButton", FirstRunModeChoice.Traditional)]
    public void ChoiceButton_SetsTheChoice_AndClosesTheWindow(
        string buttonName,
        FirstRunModeChoice expected)
    {
        // The traditional mode and the deferred decision close the
        // presentation on the spot and carry no activation confirmation.
        RunOnStaThread(() =>
        {
            var window = NewWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;

            var button = Assert.IsType<Button>(window.FindName(buttonName));
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));

            Assert.True(closed, "the choice button must close the presentation");
            Assert.Equal(expected, window.Choice);
        });
    }

    [Fact]
    public void DirectButton_SetsTheChoice_ShowsTheConfirmation_WithoutClosing()
    {
        // Choosing the direct mode acknowledges the activation in the
        // window itself before it closes: the choice card is replaced by
        // the confirmation card, and the window stays open until the user
        // dismisses it — no arbitrary delay, no new dialog. The tray
        // balloon that reports the same fact is a redundant, best-effort
        // signal and can never be the only one.
        RunOnStaThread(() =>
        {
            var window = NewWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;

            var direct = Assert.IsType<Button>(window.FindName("DirectButton"));
            direct.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, direct));

            Assert.False(closed, "the confirmation must be seen before the window closes");
            Assert.Equal(FirstRunModeChoice.Direct, window.Choice);

            var choiceCard = Assert.IsType<Border>(window.FindName("ChoiceCard"));
            var confirmation = Assert.IsType<Border>(window.FindName("DirectConfirmationCard"));
            Assert.Equal(Visibility.Collapsed, choiceCard.Visibility);
            Assert.Equal(Visibility.Visible, confirmation.Visibility);
        });
    }

    [Fact]
    public void DirectMode_IsAppliedOnce_BeforeAnythingIsAnnounced_AndNotByClosing()
    {
        RunOnStaThread(() =>
        {
            FirstRunWindow window = null!;
            var applied = 0;
            window = new FirstRunWindow("x", false, direct =>
            {
                Assert.True(direct);
                applied++;
                var card = (Border)window.FindName("DirectConfirmationCard");
                var message = (TextBlock)window.FindName("DirectConfirmationMessage");
                Assert.Equal(Visibility.Collapsed, card.Visibility);
                Assert.Equal(string.Empty, message.Text);
                return Outcome;
            });

            Click(window, "DirectButton");
            Assert.Equal(1, applied);
            Click(window, "CloseButton");
            Assert.Equal(1, applied);
        });
    }

    [Theory]
    [InlineData("TraditionalButton")]
    [InlineData(null)]
    public void OtherChoices_NeverApplyTheDirectMode(string? button)
    {
        RunOnStaThread(() =>
        {
            var window = new FirstRunWindow(
                "x", false, direct => direct ? throw new InvalidOperationException("applied") : null);
            if (button is not null)
            {
                Click(window, button);
            }

            window.Close();
        });
    }

    [Theory]
    [InlineData(SettingsTestDirectory.LegacyJson, null, SettingsApplyOutcome.Applied, "Modo Direto ativado.")]
    [InlineData(SettingsTestDirectory.LegacyJson, "write", SettingsApplyOutcome.SaveFailed, "Modo Direto ativado apenas nesta sessão")]
    [InlineData(SettingsTestDirectory.LegacyJson, "lock", SettingsApplyOutcome.Refused, "O Modo Direto não foi ativado")]
    [InlineData(SettingsTestDirectory.LegacyJson, "reject", SettingsApplyOutcome.Rejected, "O Modo Direto não foi ativado. em uso")]
    [InlineData(SettingsTestDirectory.DegradedModeJson, null, SettingsApplyOutcome.Refused, "O Modo Direto não foi ativado")]
    public void DirectMode_TheCardTellsTheRealOutcome_OfTheRealPersistence(
        string json, string? failure, SettingsApplyOutcome expected, string text)
    {
        using var directory = new SettingsTestDirectory();
        var original = directory.Write(json);
        var files = new FaultyFileSystem();
        var session = new SettingsSession(directory.Store(files));
        files.Before = (operation, _) =>
        {
            if (operation == failure)
            {
                throw operation == "lock"
                    ? new System.IO.IOException("held", unchecked((int)0x80070020))
                    : new System.IO.IOException("disk full");
            }
        };

        RunOnStaThread(() =>
        {
            SettingsApplyResult? result = null;
            var window = new FirstRunWindow("x", false, direct =>
            {
                var choice = FirstRunMode.Choose(session, direct, edit => session.Apply(
                    edit, SettingsSaveKind.Automatic, _ => failure == "reject" ? "em uso" : null));
                result = choice.Applied;
                return choice.Message;
            });
            Click(window, "DirectButton");

            Assert.Equal(expected, result!.Outcome);
            var message = ((TextBlock)window.FindName("DirectConfirmationMessage")).Text;
            Assert.StartsWith(text, message);

            // What is announced is what is in force and in the file.
            var active = expected is SettingsApplyOutcome.Applied or SettingsApplyOutcome.SaveFailed;
            Assert.Equal(active, message.StartsWith("Modo Direto ativado"));
            Assert.Equal(active, session.Settings.DirectModeEnabled);
            if (expected == SettingsApplyOutcome.Applied)
            {
                Assert.True(directory.Store().Load().Settings.DirectModeEnabled);
            }
            else
            {
                directory.AssertUntouched(original);
            }
        });
    }

    [Fact]
    public void Traditional_ThatHadToBeApplied_ShowsTheOutcome_WithoutClosing()
    {
        // T3: over an active direct mode, the traditional choice is applied
        // like the direct one, and the card tells what really happened.
        RunOnStaThread(() =>
        {
            bool? requested = null;
            var window = new FirstRunWindow("x", true, direct =>
            {
                requested = direct;
                return "Modo Tradicional ativado: o Modo Direto foi desativado.";
            });
            var closed = false;
            window.Closed += (_, _) => closed = true;

            Click(window, "TraditionalButton");

            Assert.False(requested);
            Assert.False(closed);
            Assert.Equal(FirstRunModeChoice.Traditional, window.Choice);
            Assert.Equal(Visibility.Collapsed, ((Border)window.FindName("ChoiceCard")).Visibility);
            Assert.Equal(
                "Modo Tradicional ativado: o Modo Direto foi desativado.",
                ((TextBlock)window.FindName("DirectConfirmationMessage")).Text);
        });
    }

    [Theory]
    [InlineData(false, "Você pode mudar essa escolha depois, em Configurações.")]
    [InlineData(true, "O Modo Direto já está ativo: fechar esta janela o mantém.")]
    public void DeferNote_DescribesTheModeThatIsKept(bool directModeActive, string start)
    {
        // There is no "Agora não" button any more: closing the window is
        // the deferred decision, and it applies nothing.
        RunOnStaThread(() =>
        {
            var window = new FirstRunWindow("x", directModeActive, _ => throw new InvalidOperationException("applied"));

            Assert.StartsWith(start, ((TextBlock)window.FindName("DeferNoteText")).Text);
            window.Close();
            Assert.Equal(FirstRunModeChoice.Deferred, window.Choice);
        });
    }

    [Theory]
    [InlineData(null, SettingsApplyOutcome.Applied, false)]
    [InlineData("write", SettingsApplyOutcome.SaveFailed, false)]
    [InlineData("lock", SettingsApplyOutcome.Refused, true)]
    public void Traditional_OverADirectModeFile_TheCardTellsTheRealOutcome(
        string? failure, SettingsApplyOutcome expected, bool directAfter)
    {
        using var directory = new SettingsTestDirectory();
        directory.Write(FirstRunModeTests.DirectPendingFirstRunJson);
        var files = new FaultyFileSystem();
        var session = new SettingsSession(directory.Store(files));
        Assert.True(session.BeginFirstRun());
        files.Before = (operation, _) =>
        {
            if (operation == failure)
            {
                throw operation == "lock"
                    ? new System.IO.IOException("held", unchecked((int)0x80070020))
                    : new System.IO.IOException("disk full");
            }
        };

        RunOnStaThread(() =>
        {
            SettingsApplyResult? result = null;
            var window = new FirstRunWindow("x", session.Settings.DirectModeEnabled, direct =>
            {
                var choice = FirstRunMode.Choose(session, direct, edit => session.Apply(
                    edit, SettingsSaveKind.Automatic, _ => null));
                result = choice.Applied;
                return choice.Message;
            });
            Click(window, "TraditionalButton");

            Assert.Equal(expected, result!.Outcome);
            var message = ((TextBlock)window.FindName("DirectConfirmationMessage")).Text;
            Assert.Equal(!directAfter, message.StartsWith("Modo Tradicional ativado"));
            Assert.Equal(directAfter, session.Settings.DirectModeEnabled);
        });

        files.Before = null;
        Assert.Equal(expected != SettingsApplyOutcome.Applied, directory.Store().Load().Settings.DirectModeEnabled);
    }

    [Fact]
    public void DirectConfirmation_ShowsTheOutcome_AndClosesTheWindow()
    {
        // The card says what the activation returned, and the close button
        // ends the presentation.
        RunOnStaThread(() =>
        {
            var window = NewWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;

            var direct = Assert.IsType<Button>(window.FindName("DirectButton"));
            direct.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, direct));

            var message = Assert.IsType<TextBlock>(window.FindName("DirectConfirmationMessage"));
            Assert.Equal(Outcome, message.Text);

            var close = Assert.IsType<Button>(window.FindName("CloseButton"));
            close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, close));

            Assert.True(closed, "the close button must close the presentation");
            Assert.Equal(FirstRunModeChoice.Direct, window.Choice);
        });
    }

    [Fact]
    public void Window_ExplainsBothModes_WithTheShortcutNote()
    {
        // The presentation explains the two modes and that the direct
        // mode's shortcuts are configured in the settings: it never
        // invents a combination on the user's behalf.
        RunOnStaThread(() =>
        {
            var window = NewWindow();

            Assert.Equal(
                "Inicie uma captura com Ctrl + Shift + X.",
                window.HowToCaptureText.Text);

            var traditional = Assert.IsType<TextBlock>(
                window.FindName("TraditionalModeDescriptionText"));
            Assert.Contains("Recomendado", traditional.Text);

            var direct = Assert.IsType<TextBlock>(
                window.FindName("DirectModeDescriptionText"));
            Assert.Contains("Configurações", direct.Text);

            // The traditional mode is the default choice: Enter confirms it.
            Assert.True(Assert.IsType<Button>(window.FindName("TraditionalButton")).IsDefault);
        });
    }

    private const string Outcome = "resultado real";

    private static FirstRunWindow NewWindow()
        => new("Inicie uma captura com Ctrl + Shift + X.", false, direct => direct ? Outcome : null);

    private static void Click(FirstRunWindow window, string button)
        => ((Button)window.FindName(button)).RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    /// <summary>
    /// Runs <paramref name="action"/> on a dedicated STA thread with a WPF
    /// message pump (WPF UI components require STA). The pump lets the
    /// window process the messages its construction needs; any exception
    /// (including assertion failures) is propagated back to the test thread.
    /// </summary>
    internal static void RunOnStaThread(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                var frame = new DispatcherFrame();
                dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        action();
                    }
                    catch (Exception ex)
                    {
                        // A dispatcher operation swallows callback
                        // exceptions (they only surface through
                        // Dispatcher.UnhandledException, which nothing
                        // subscribes to here): capture the error so the
                        // test thread can rethrow it and the test can fail.
                        error = ex;
                    }
                    finally
                    {
                        frame.Continue = false;
                    }
                });
                Dispatcher.PushFrame(frame);
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join();

        if (error is not null)
        {
            ExceptionDispatchInfo.Capture(error).Throw();
        }
    }
}
