using CapParse.Capture;
using CapParse.UI;

namespace CapParse.Tests;

// What follows a finished capture session (CaptureCompletionPolicy): only
// a traditional capture with a crop presents the main window; a session
// without a crop (cancelled, zero-area or uncroppable selection) does
// nothing; a direct capture runs its action and never presents the window.
public class CaptureCompletionTests
{
    [Fact]
    public void ConfirmedTraditionalCapture_PresentsTheResult()
    {
        Assert.Equal(
            CaptureCompletion.ShowTraditionalResult,
            CaptureCompletionPolicy.Decide(DirectAction.None, hasCrop: true));
    }

    [Fact]
    public void CancelledOrInvalidTraditionalSelection_PresentsNothing()
    {
        // A cancel, a zero-area drag and a crop that could not be taken all
        // end the session without a crop.
        Assert.Equal(
            CaptureCompletion.Nothing,
            CaptureCompletionPolicy.Decide(DirectAction.None, hasCrop: false));
    }

    [Theory]
    [InlineData(DirectAction.CopyImage)]
    [InlineData(DirectAction.CopyText)]
    [InlineData(DirectAction.SaveImage)]
    public void DirectCapture_RunsItsActionAndNeverPresentsTheWindow(DirectAction action)
    {
        var completion = CaptureCompletionPolicy.Decide(action, hasCrop: true);

        Assert.Equal(CaptureCompletion.RunDirectAction, completion);
        Assert.NotEqual(CaptureCompletion.ShowTraditionalResult, completion);
    }

    [Theory]
    [InlineData(DirectAction.CopyImage)]
    [InlineData(DirectAction.CopyText)]
    [InlineData(DirectAction.SaveImage)]
    public void CancelledDirectSelection_DoesNothing(DirectAction action)
    {
        Assert.Equal(
            CaptureCompletion.Nothing,
            CaptureCompletionPolicy.Decide(action, hasCrop: false));
    }
}
