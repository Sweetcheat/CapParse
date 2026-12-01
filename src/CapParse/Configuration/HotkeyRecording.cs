namespace CapParse.Configuration;

/// <summary>
/// Keeps the application's own global hotkeys out of the way while the user
/// records a combination: a registered combination is consumed by Windows
/// and never reaches the window, so the user could not record one that is
/// in use, and pressing it would run its action instead.
///
/// Ending the recording does not bring the hotkeys back while one of their
/// keys is still held: the keyboard's auto-repeat would fire the
/// combination that was just recorded.
///
/// Windows is reached only through the injected functions, so the sequence
/// is testable. Call on the UI thread.
/// </summary>
internal sealed class HotkeyRecording
{
    private readonly Action _suspend;
    private readonly Action _resume;
    private readonly Func<bool> _anyKeyHeld;
    private readonly Action<Action> _later;

    private bool _suspended;

    // Identifies the current wait: a newer recording makes it obsolete.
    private int _wait;

    public HotkeyRecording(Action suspend, Action resume, Func<bool> anyKeyHeld, Action<Action> later)
    {
        _suspend = suspend;
        _resume = resume;
        _anyKeyHeld = anyKeyHeld;
        _later = later;
    }

    public void Begin()
    {
        _wait++;
        if (!_suspended)
        {
            _suspended = true;
            _suspend();
        }
    }

    /// <summary>Brings the hotkeys back as soon as their keys are released.</summary>
    public void End()
    {
        _wait++;
        ResumeWhenReleased(_wait);
    }

    /// <summary>Brings the hotkeys back now: something is about to change them.</summary>
    public void EndNow()
    {
        _wait++;
        if (_suspended)
        {
            _suspended = false;
            _resume();
        }
    }

    private void ResumeWhenReleased(int wait)
    {
        if (!_suspended || wait != _wait)
        {
            return;
        }

        if (_anyKeyHeld())
        {
            _later(() => ResumeWhenReleased(wait));
            return;
        }

        EndNow();
    }
}
