namespace CapParse.Platform;

/// <summary>What a launch that did not get the single-instance mutex at once ended up doing.</summary>
public enum SecondLaunchOutcome
{
    /// <summary>The mutex was free after all (the other instance had just left): start normally.</summary>
    BecamePrimary,

    /// <summary>The running instance was asked to present its window: leave quietly.</summary>
    RestoreRequested,

    /// <summary>The running instance never answered within the bound: tell the user, then leave.</summary>
    NoAnswer
}

/// <summary>
/// The second launch's decision, pure so it is testable without processes:
/// each attempt first tries the mutex (the running instance may be exiting,
/// and then this launch becomes the instance) and then the restore channel
/// (the running instance may still be starting, its listener not yet
/// created); between attempts it waits. The number of attempts bounds the
/// whole decision — a second launch can never hang.
/// </summary>
public static class InstanceHandoff
{
    /// <summary>Attempts of the real launch.</summary>
    public const int Attempts = 20;

    /// <summary>The pause between attempts of the real launch (20 × 100 ms ≈ 2 s at most).</summary>
    public static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(100);

    public static SecondLaunchOutcome Resolve(
        Func<bool> tryAcquire,
        Func<bool> trySignal,
        Action<TimeSpan> wait,
        int attempts,
        TimeSpan delay,
        Action? beforeSignal = null)
    {
        ArgumentNullException.ThrowIfNull(tryAcquire);
        ArgumentNullException.ThrowIfNull(trySignal);
        ArgumentNullException.ThrowIfNull(wait);
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            if (tryAcquire())
            {
                return SecondLaunchOutcome.BecamePrimary;
            }

            // Right before each signal, never on the way to becoming the
            // instance: the running instance acts on the signal at once (the
            // foreground grant must already be in place). Its result never
            // changes the decision.
            beforeSignal?.Invoke();

            if (trySignal())
            {
                return SecondLaunchOutcome.RestoreRequested;
            }

            if (attempt < attempts - 1)
            {
                wait(delay);
            }
        }

        return SecondLaunchOutcome.NoAnswer;
    }
}
