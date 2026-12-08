using System.Drawing;
using System.IO;
using CapParse.Capture;
using CapParse.UI;

namespace CapParse.Tests;

// Decision D3 (beta.6 M-UX4): cancelling the selection means nothing
// happened — the previous image (with the selection that gives it its DPI)
// and the previous text stay available. Only a capture that produced a
// crop replaces them. The image rule lives in LastCapture; the text rule is
// that the "nothing" completion touches no OCR state, which the source of
// the App (not constructible in tests) shows.
public class CancelPreservesCaptureTests
{
    private static readonly Rectangle FirstSelection = new(10, 20, 30, 40);
    private static readonly Rectangle SecondSelection = new(-1920, 0, 50, 60);

    [Fact]
    public void Cancel_KeepsThePreviousImageAndSelection()
    {
        using var capture = new LastCapture();
        var image = new Bitmap(30, 40);
        Assert.True(capture.Complete(FirstSelection, image));

        // A cancelled (or empty, or failed) selection reports no crop.
        Assert.False(capture.Complete(null, null));

        Assert.Same(image, capture.Crop);
        Assert.Equal(FirstSelection, capture.Selection);
        Assert.Equal(30, image.Width); // still usable: not disposed
    }

    [Fact]
    public void Cancel_WithoutAPreviousCapture_LeavesNothing()
    {
        using var capture = new LastCapture();

        Assert.False(capture.Complete(null, null));
        Assert.Null(capture.Crop);
        Assert.Null(capture.Selection);
    }

    [Fact]
    public void ANewCrop_ReplacesAndDisposesThePreviousImage()
    {
        using var capture = new LastCapture();
        var first = new Bitmap(30, 40);
        var second = new Bitmap(50, 60);
        capture.Complete(FirstSelection, first);

        Assert.True(capture.Complete(SecondSelection, second));

        Assert.Same(second, capture.Crop);
        Assert.Equal(SecondSelection, capture.Selection);
        Assert.Throws<ArgumentException>(() => first.Width); // disposed
        Assert.Equal(50, second.Width);
    }

    [Fact]
    public void Dispose_ReleasesTheImage()
    {
        var capture = new LastCapture();
        var image = new Bitmap(30, 40);
        capture.Complete(FirstSelection, image);

        capture.Dispose();

        Assert.Null(capture.Crop);
        Assert.Null(capture.Selection);
        Assert.Throws<ArgumentException>(() => image.Width);
    }

    [Theory]
    [InlineData(DirectAction.None)]
    [InlineData(DirectAction.CopyText)]
    public void NoCrop_IsTheNothingCompletion_InBothModes(DirectAction action)
        => Assert.Equal(CaptureCompletion.Nothing, CaptureCompletionPolicy.Decide(action, hasCrop: false));

    [Fact]
    public void App_KeepsThePreviousCaptureAndText_WhenTheSessionProducedNoCrop()
    {
        var source = File.ReadAllText(Locate("App.xaml.cs"));
        var callback = Between(source, "FrozenOverlaySession.CreateAsync(result, (selection, crop) =>", "_overlaySession = session.Closed");

        // The previous capture is replaced only through LastCapture, which
        // keeps it when there is no crop; the old unconditional disposal
        // is gone.
        Assert.Contains("if (_lastCapture.Complete(selection, crop))", callback);
        Assert.DoesNotContain("_lastCrop", source);

        // The "nothing" branch neither runs nor resets the OCR (the text
        // stays) and publishes no state (nothing changed, so the views keep
        // the image, the text and their feedback).
        var nothing = Between(callback, "default:", "});");
        foreach (var forbidden in new[] { "RecognizeCropAsync", "_ocrState", "PublishOcrState", "History", "ShowConfirmation" })
        {
            Assert.DoesNotContain(forbidden, nothing);
        }
    }

    private static string Between(string text, string start, string end)
    {
        var from = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(from >= 0, $"'{start}' not found");
        var to = text.IndexOf(end, from + start.Length, StringComparison.Ordinal);
        Assert.True(to > from, $"'{end}' not found after '{start}'");
        return text[from..to];
    }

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
