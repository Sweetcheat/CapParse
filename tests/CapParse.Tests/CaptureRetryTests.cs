using CapParse.Capture;
using CapParse.UI;

namespace CapParse.Tests;

// What the "try again" of the capture failure dialog starts
// (CaptureRetryPolicy, R4 + A1): the retry keeps the action of the attempt
// that failed — a direct action is never turned into a traditional capture
// (which would present the main window) and a traditional capture is never
// turned into a direct action — and it runs only when that action is still
// what a fresh trigger would be allowed to start.
//
// What is in force while the settings window is open: the pending mode
// suspends only the traditional capture hotkey (a pending direct mode); the
// direct slots are registered and released only when settings are saved,
// so they follow the committed mode alone.
public class CaptureRetryTests
{
    public static TheoryData<DirectAction> DirectActions => new()
    {
        DirectAction.CopyImage,
        DirectAction.CopyText,
        DirectAction.SaveImage
    };

    public static TheoryData<DirectAction> AllActions => new()
    {
        DirectAction.None,
        DirectAction.CopyImage,
        DirectAction.CopyText,
        DirectAction.SaveImage
    };

    [Fact]
    public void TraditionalRetry_InTraditionalMode_StartsATraditionalCapture()
    {
        var retry = CaptureRetryPolicy.Decide(
            DirectAction.None, retryConfirmed: true, shuttingDown: false,
            committedDirectMode: false, pendingDirectMode: false);

        Assert.Equal(DirectAction.None, retry);
    }

    [Theory]
    [MemberData(nameof(DirectActions))]
    public void DirectRetry_InDirectMode_KeepsTheOriginalAction(DirectAction action)
    {
        var retry = CaptureRetryPolicy.Decide(
            action, retryConfirmed: true, shuttingDown: false,
            committedDirectMode: true, pendingDirectMode: true);

        Assert.Equal(action, retry);
    }

    [Theory]
    [MemberData(nameof(DirectActions))]
    public void DirectRetry_NeverBecomesATraditionalCaptureThatPresentsTheWindow(DirectAction action)
    {
        var retry = CaptureRetryPolicy.Decide(
            action, retryConfirmed: true, shuttingDown: false,
            committedDirectMode: true, pendingDirectMode: true);

        // The retried capture completes through the same policy as the
        // first attempt: with the action kept, a crop runs the action and
        // never shows the traditional result (main window, "Captura pronta").
        Assert.NotNull(retry);
        Assert.Equal(
            CaptureCompletion.RunDirectAction,
            CaptureCompletionPolicy.Decide(retry.Value, hasCrop: true));
    }

    [Theory]
    [MemberData(nameof(DirectActions))]
    public void DirectRetry_KeepsTheActionAcrossRepeatedFailures(DirectAction action)
    {
        // Each failed attempt is retried with what the previous decision
        // returned, as StartCapture does.
        DirectAction current = action;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var retry = CaptureRetryPolicy.Decide(
                current, retryConfirmed: true, shuttingDown: false,
                committedDirectMode: true, pendingDirectMode: false);

            Assert.Equal(action, retry);
            current = retry!.Value;
        }
    }

    // Every combination of committed and pending mode, for each family. A
    // retry runs only when a fresh trigger of the same action would:
    //   committed traditional, pending traditional: traditional only;
    //   committed traditional, pending direct: nothing (the traditional
    //     hotkey is suspended, the direct slots are not registered yet);
    //   committed direct, pending either: direct only (the direct slots
    //     stay registered until a save).
    [Theory]
    [InlineData(false, false, true, false)]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, true)]
    [InlineData(true, true, false, true)]
    public void Retry_FollowsTheModeInForceWhenConfirmed(
        bool committedDirectMode,
        bool pendingDirectMode,
        bool traditionalAllowed,
        bool directAllowed)
    {
        var traditional = CaptureRetryPolicy.Decide(
            DirectAction.None, retryConfirmed: true, shuttingDown: false,
            committedDirectMode, pendingDirectMode);
        Assert.Equal(traditionalAllowed ? DirectAction.None : (DirectAction?)null, traditional);

        foreach (var action in new[] { DirectAction.CopyImage, DirectAction.CopyText, DirectAction.SaveImage })
        {
            var direct = CaptureRetryPolicy.Decide(
                action, retryConfirmed: true, shuttingDown: false,
                committedDirectMode, pendingDirectMode);
            Assert.Equal(directAllowed ? action : (DirectAction?)null, direct);
        }
    }

    [Fact]
    public void TraditionalRetry_AfterTheDirectModeWasSavedDuringTheDialog_IsDropped()
    {
        // S3: the guard of the traditional entry point is not bypassed.
        Assert.Null(CaptureRetryPolicy.Decide(
            DirectAction.None, retryConfirmed: true, shuttingDown: false,
            committedDirectMode: true, pendingDirectMode: false));
    }

    [Theory]
    [MemberData(nameof(DirectActions))]
    public void DirectRetry_AfterTheTraditionalModeWasSavedDuringTheDialog_IsDropped(DirectAction action)
    {
        // S4: neither the original direct action (its slot is no longer
        // registered) nor a conversion into a traditional capture.
        Assert.Null(CaptureRetryPolicy.Decide(
            action, retryConfirmed: true, shuttingDown: false,
            committedDirectMode: false, pendingDirectMode: false));
    }

    [Theory]
    [MemberData(nameof(AllActions))]
    public void CancelledDialog_StartsNothing(DirectAction action)
    {
        Assert.Null(CaptureRetryPolicy.Decide(
            action, retryConfirmed: false, shuttingDown: false,
            committedDirectMode: action != DirectAction.None, pendingDirectMode: false));
    }

    [Theory]
    [MemberData(nameof(AllActions))]
    public void ShutdownDuringTheDialog_StartsNothing(DirectAction action)
    {
        Assert.Null(CaptureRetryPolicy.Decide(
            action, retryConfirmed: true, shuttingDown: true,
            committedDirectMode: action != DirectAction.None, pendingDirectMode: false));
    }
}
