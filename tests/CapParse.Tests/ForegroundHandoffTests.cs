using CapParse.Platform;

namespace CapParse.Tests;

// The second launch's foreground grant (beta.7 M-REL3): before each restore
// signal, the second launch passes its foreground right on to the single
// running instance, so that instance's Activate() can bring an already
// visible window to the front. Only the pure parts are tested: the real
// AllowSetForegroundWindow is never called here, no window is activated, no
// hotkey is registered and no process is started.
public class ForegroundHandoffTests
{
    private const int OwnId = 100;
    private const int OwnSession = 1;

    // ------------------------------------------------------------------
    // Choosing the running instance
    // ------------------------------------------------------------------

    [Fact]
    public void Select_SingleOtherProcessInTheSession_IsTheInstance()
    {
        var candidates = new[] { new ProcessCandidate(OwnId, OwnSession), new ProcessCandidate(200, OwnSession) };

        Assert.Equal(200, ForegroundHandoff.SelectRunningInstance(candidates, OwnId, OwnSession));
    }

    [Fact]
    public void Select_NeverChoosesThisLaunch()
    {
        var candidates = new[] { new ProcessCandidate(OwnId, OwnSession) };

        Assert.Null(ForegroundHandoff.SelectRunningInstance(candidates, OwnId, OwnSession));
    }

    [Fact]
    public void Select_IgnoresProcessesOfAnotherSession()
    {
        var candidates = new[] { new ProcessCandidate(OwnId, OwnSession), new ProcessCandidate(200, 2) };

        Assert.Null(ForegroundHandoff.SelectRunningInstance(candidates, OwnId, OwnSession));
    }

    [Fact]
    public void Select_NoCandidate_IsNoInstance()
    {
        Assert.Null(ForegroundHandoff.SelectRunningInstance(Array.Empty<ProcessCandidate>(), OwnId, OwnSession));
    }

    [Fact]
    public void Select_TwoCandidatesInTheSession_IsAmbiguous_AndChoosesNone()
    {
        var candidates = new[]
        {
            new ProcessCandidate(OwnId, OwnSession),
            new ProcessCandidate(200, OwnSession),
            new ProcessCandidate(300, OwnSession)
        };

        Assert.Null(ForegroundHandoff.SelectRunningInstance(candidates, OwnId, OwnSession));
    }

    [Fact]
    public void Select_OtherSessionsDoNotMakeItAmbiguous()
    {
        var candidates = new[]
        {
            new ProcessCandidate(300, 2),
            new ProcessCandidate(OwnId, OwnSession),
            new ProcessCandidate(200, OwnSession),
            new ProcessCandidate(400, 3)
        };

        Assert.Equal(200, ForegroundHandoff.SelectRunningInstance(candidates, OwnId, OwnSession));
    }

    // ------------------------------------------------------------------
    // The grant
    // ------------------------------------------------------------------

    [Fact]
    public void Grant_WithoutAnInstance_AsksWindowsNothing()
    {
        var asked = 0;

        var outcome = ForegroundHandoff.Grant(() => null, _ => ++asked > 0);

        Assert.Equal(ForegroundGrantOutcome.NoUniqueInstance, outcome);
        Assert.Equal(0, asked);
    }

    [Fact]
    public void Grant_ToTheSelectedInstance_WhenWindowsAccepts()
    {
        var granted = new List<int>();

        var outcome = ForegroundHandoff.Grant(() => 200, id => { granted.Add(id); return true; });

        Assert.Equal(ForegroundGrantOutcome.Granted, outcome);
        Assert.Equal(new[] { 200 }, granted);
    }

    [Fact]
    public void Grant_RefusedByWindows_IsReported_WithoutThrowing()
    {
        Assert.Equal(ForegroundGrantOutcome.Denied, ForegroundHandoff.Grant(() => 200, _ => false));
    }

    // ------------------------------------------------------------------
    // The grant inside the second launch's decision
    // ------------------------------------------------------------------

    [Fact]
    public void Handoff_GrantsRightBeforeEachSignal()
    {
        var events = new List<string>();
        var signals = 0;

        var outcome = InstanceHandoff.Resolve(
            () => { events.Add("acquire"); return false; },
            () => { events.Add("signal"); return ++signals == 3; },
            _ => events.Add("wait"),
            20,
            TimeSpan.Zero,
            () => events.Add("grant"));

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.Equal(
            new[]
            {
                "acquire", "grant", "signal", "wait",
                "acquire", "grant", "signal", "wait",
                "acquire", "grant", "signal"
            },
            events);
    }

    [Fact]
    public void Handoff_BecomingTheInstance_NeverGrants()
    {
        var grants = 0;

        var outcome = InstanceHandoff.Resolve(() => true, () => true, _ => { }, 5, TimeSpan.Zero, () => grants++);

        Assert.Equal(SecondLaunchOutcome.BecamePrimary, outcome);
        Assert.Equal(0, grants);
    }

    [Fact]
    public void Handoff_InstanceThatJustLeft_GrantsOnlyBeforeTheSignalsItSent()
    {
        var acquires = 0;
        var grants = 0;
        var signals = 0;

        var outcome = InstanceHandoff.Resolve(
            () => ++acquires == 3, () => { signals++; return false; }, _ => { }, 20, TimeSpan.Zero, () => grants++);

        Assert.Equal(SecondLaunchOutcome.BecamePrimary, outcome);
        Assert.Equal(2, signals);
        Assert.Equal(2, grants);
    }

    [Theory]
    [InlineData(false, true, SecondLaunchOutcome.RestoreRequested)]
    [InlineData(false, false, SecondLaunchOutcome.NoAnswer)]
    [InlineData(true, true, SecondLaunchOutcome.BecamePrimary)]
    public void Handoff_OutcomeIsTheSame_WithOrWithoutTheGrant(bool acquired, bool signalled, SecondLaunchOutcome expected)
    {
        var without = InstanceHandoff.Resolve(() => acquired, () => signalled, _ => { }, 3, TimeSpan.Zero);
        var withGrant = InstanceHandoff.Resolve(
            () => acquired, () => signalled, _ => { }, 3, TimeSpan.Zero, () => { });

        Assert.Equal(expected, without);
        Assert.Equal(expected, withGrant);
    }

    [Fact]
    public void Handoff_RefusedGrant_StillSignalsTheInstance()
    {
        // The grant's real failure modes (no unique instance, refused by
        // Windows) end as an outcome, never as an exception: the restore is
        // still asked for, exactly as before the grant existed.
        var outcomes = new List<ForegroundGrantOutcome>();
        var signals = 0;

        var outcome = InstanceHandoff.Resolve(
            () => false,
            () => ++signals > 0,
            _ => { },
            5,
            TimeSpan.Zero,
            () => outcomes.Add(ForegroundHandoff.Grant(() => 200, _ => false)));

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.Equal(1, signals);
        Assert.Equal(new[] { ForegroundGrantOutcome.Denied }, outcomes);
    }

    [Fact]
    public void Handoff_NoUniqueInstance_StillSignalsTheInstance()
    {
        var outcomes = new List<ForegroundGrantOutcome>();

        var outcome = InstanceHandoff.Resolve(
            () => false,
            () => true,
            _ => { },
            5,
            TimeSpan.Zero,
            () => outcomes.Add(ForegroundHandoff.Grant(() => null, _ => true)));

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.Equal(new[] { ForegroundGrantOutcome.NoUniqueInstance }, outcomes);
    }

    // ------------------------------------------------------------------
    // Unexpected failures of the grant
    // ------------------------------------------------------------------

    [Fact]
    public void GrantSafely_NormalOutcomes_AreKept_AndNothingIsReported()
    {
        var reported = new List<Exception>();

        foreach (var expected in new[]
                 {
                     ForegroundGrantOutcome.Granted,
                     ForegroundGrantOutcome.Denied,
                     ForegroundGrantOutcome.NoUniqueInstance
                 })
        {
            Assert.Equal(expected, ForegroundHandoff.GrantSafely(() => expected, reported.Add));
        }

        Assert.Empty(reported);
    }

    [Fact]
    public void GrantSafely_UnexpectedFailure_IsReported_AndIsNoneOfTheOutcomes()
    {
        var failure = new FormatException("unexpected");
        var reported = new List<Exception>();

        var outcome = ForegroundHandoff.GrantSafely(() => throw failure, reported.Add);

        Assert.Null(outcome);
        Assert.Same(failure, Assert.Single(reported));
    }

    [Fact]
    public void Handoff_UnexpectedGrantFailure_StillSignals_InOrder()
    {
        var events = new List<string>();
        var signals = 0;

        var outcome = InstanceHandoff.Resolve(
            () => { events.Add("acquire"); return false; },
            () => { events.Add("signal"); return ++signals == 2; },
            _ => events.Add("wait"),
            20,
            TimeSpan.Zero,
            () => ForegroundHandoff.GrantSafely(
                () =>
                {
                    events.Add("grant");
                    throw new InvalidCastException();
                },
                exception => events.Add("reported " + exception.GetType().Name)));

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.Equal(
            new[]
            {
                "acquire", "grant", "reported InvalidCastException", "signal", "wait",
                "acquire", "grant", "reported InvalidCastException", "signal"
            },
            events);
    }

    [Fact]
    public void Handoff_UnexpectedGrantFailure_BecomingTheInstance_NeverAttemptsTheGrant()
    {
        var attempts = 0;

        var outcome = InstanceHandoff.Resolve(
            () => true,
            () => true,
            _ => { },
            5,
            TimeSpan.Zero,
            () => ForegroundHandoff.GrantSafely(
                () =>
                {
                    attempts++;
                    throw new InvalidCastException();
                },
                _ => { }));

        Assert.Equal(SecondLaunchOutcome.BecamePrimary, outcome);
        Assert.Equal(0, attempts);
    }

    [Theory]
    [InlineData(false, true, SecondLaunchOutcome.RestoreRequested)]
    [InlineData(false, false, SecondLaunchOutcome.NoAnswer)]
    [InlineData(true, true, SecondLaunchOutcome.BecamePrimary)]
    public void Handoff_OutcomeIsTheSame_WhenTheGrantFailsUnexpectedly(
        bool acquired, bool signalled, SecondLaunchOutcome expected)
    {
        var outcome = InstanceHandoff.Resolve(
            () => acquired,
            () => signalled,
            _ => { },
            3,
            TimeSpan.Zero,
            () => ForegroundHandoff.GrantSafely(() => throw new InvalidCastException(), _ => { }));

        Assert.Equal(expected, outcome);
    }

    [Fact]
    public void Handoff_NoAnswer_GrantsOncePerAttempt_AndStaysBounded()
    {
        var grants = 0;

        var outcome = InstanceHandoff.Resolve(() => false, () => false, _ => { }, 7, TimeSpan.Zero, () => grants++);

        Assert.Equal(SecondLaunchOutcome.NoAnswer, outcome);
        Assert.Equal(7, grants);
    }
}
