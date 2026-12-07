using System.Diagnostics;
using System.IO;
using System.Windows;
using CapParse.Platform;
using CapParse.UI;

namespace CapParse.Tests;

// The single instance's restore (beta.6 M-UX7): a second launch asks the
// running instance to present its main window through a named event, and
// the mutex stays the only thing that decides which process is the
// instance. Every test uses its own random names, so it never meets the
// user's CapParse (or another test); no window is shown, no hotkey is
// registered and no process is started.
public class InstanceRestoreTests
{
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(5);

    private static string UniqueInstanceName() => "CapParse.Tests.Instance." + Guid.NewGuid().ToString("N");

    // ------------------------------------------------------------------
    // The channel
    // ------------------------------------------------------------------

    [Fact]
    public void ChannelName_DerivesFromTheInstanceName()
    {
        Assert.Equal("CapParse.SingleInstance.v1.Restore", InstanceRestoreChannel.NameFor("CapParse.SingleInstance.v1"));
        Assert.NotEqual(
            InstanceRestoreChannel.NameFor("CapParse.SingleInstance.v1"),
            InstanceRestoreChannel.NameFor("CapParse.SingleInstance.v1.Isolated.A"));
    }

    [Fact]
    public void Listener_ReceivesTheSignal()
    {
        var name = InstanceRestoreChannel.NameFor(UniqueInstanceName());
        using var received = new ManualResetEventSlim();
        using var listener = InstanceRestoreChannel.Listen(name, received.Set);

        Assert.True(InstanceRestoreChannel.TrySignal(name));
        Assert.True(received.Wait(Generous), "the running instance must receive the request");
    }

    [Fact]
    public void Signal_WithoutAListener_FailsAtOnce()
    {
        var name = InstanceRestoreChannel.NameFor(UniqueInstanceName());
        var watch = Stopwatch.StartNew();

        Assert.False(InstanceRestoreChannel.TrySignal(name));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(1), $"took {watch.Elapsed}");
    }

    [Fact]
    public void Signal_ToANameThatIsNotAnEvent_FailsWithoutThrowing()
    {
        var name = InstanceRestoreChannel.NameFor(UniqueInstanceName());
        using var squatter = new Mutex(false, name);

        Assert.False(InstanceRestoreChannel.TrySignal(name));
    }

    [Fact]
    public void RepeatedRequests_AreAllAnswered_AndNeverPileUp()
    {
        var name = InstanceRestoreChannel.NameFor(UniqueInstanceName());
        var count = 0;
        using var received = new ManualResetEventSlim();
        using var listener = InstanceRestoreChannel.Listen(name, () =>
        {
            Interlocked.Increment(ref count);
            received.Set();
        });

        for (var i = 0; i < 10; i++)
        {
            Assert.True(InstanceRestoreChannel.TrySignal(name));
        }

        Assert.True(received.Wait(Generous));
        Thread.Sleep(200);

        // Signals that arrive before one is handled merge (presenting the
        // window is idempotent): at least one, never more than were sent.
        Assert.InRange(Volatile.Read(ref count), 1, 10);

        // The listener keeps working after a burst.
        received.Reset();
        Assert.True(InstanceRestoreChannel.TrySignal(name));
        Assert.True(received.Wait(Generous));
    }

    [Fact]
    public void Dispose_StopsTheListening_AndIsIdempotent()
    {
        var name = InstanceRestoreChannel.NameFor(UniqueInstanceName());
        var count = 0;
        var listener = InstanceRestoreChannel.Listen(name, () => Interlocked.Increment(ref count));

        listener.Dispose();
        listener.Dispose();

        Assert.False(InstanceRestoreChannel.TrySignal(name), "a disposed listener must leave no channel behind");
        Thread.Sleep(200);
        Assert.Equal(0, Volatile.Read(ref count));
    }

    [Fact]
    public void Dispose_DuringABurstOfRequests_NeverThrows_AndNoCallbackRunsAfterIt()
    {
        var name = InstanceRestoreChannel.NameFor(UniqueInstanceName());
        var afterDispose = 0;
        var disposed = 0;
        var listener = InstanceRestoreChannel.Listen(name, () =>
        {
            if (Volatile.Read(ref disposed) == 1)
            {
                Interlocked.Increment(ref afterDispose);
            }
        });

        using var stop = new CancellationTokenSource();
        var signaller = Background(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                InstanceRestoreChannel.TrySignal(name);
            }
        });

        Thread.Sleep(50);
        listener.Dispose();
        Volatile.Write(ref disposed, 1);
        Thread.Sleep(100);
        stop.Cancel();
        Assert.True(signaller.Join(Generous));

        Assert.Equal(0, Volatile.Read(ref afterDispose));
        Assert.False(InstanceRestoreChannel.TrySignal(name));
    }

    // ------------------------------------------------------------------
    // The second launch's decision (pure)
    // ------------------------------------------------------------------

    [Fact]
    public void Handoff_FreeMutex_BecomesTheInstance_WithoutSignalling()
    {
        var signals = 0;
        var waits = 0;

        var outcome = InstanceHandoff.Resolve(() => true, () => ++signals > 0, _ => waits++, 5, TimeSpan.Zero);

        Assert.Equal(SecondLaunchOutcome.BecamePrimary, outcome);
        Assert.Equal(0, signals);
        Assert.Equal(0, waits);
    }

    [Fact]
    public void Handoff_RunningInstance_IsAskedToRestore()
    {
        Assert.Equal(
            SecondLaunchOutcome.RestoreRequested,
            InstanceHandoff.Resolve(() => false, () => true, _ => { }, 5, TimeSpan.Zero));
    }

    [Fact]
    public void Handoff_InstanceStillStarting_RetriesUntilItsListenerExists()
    {
        var attempts = 0;
        var waits = new List<TimeSpan>();

        var outcome = InstanceHandoff.Resolve(
            () => false, () => ++attempts == 3, waits.Add, 20, TimeSpan.FromMilliseconds(100));

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.Equal(new[] { TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100) }, waits);
    }

    [Fact]
    public void Handoff_InstanceThatJustLeft_LetsThisLaunchBecomeTheInstance()
    {
        var acquires = 0;

        var outcome = InstanceHandoff.Resolve(() => ++acquires == 4, () => false, _ => { }, 20, TimeSpan.Zero);

        Assert.Equal(SecondLaunchOutcome.BecamePrimary, outcome);
        Assert.Equal(4, acquires);
    }

    [Fact]
    public void Handoff_NoAnswer_IsBounded_NeverInfinite()
    {
        var waits = 0;

        var outcome = InstanceHandoff.Resolve(() => false, () => false, _ => waits++, 7, TimeSpan.Zero);

        Assert.Equal(SecondLaunchOutcome.NoAnswer, outcome);
        Assert.Equal(6, waits);

        // The real bound: about two seconds, never an open-ended wait.
        Assert.True(InstanceHandoff.Attempts * InstanceHandoff.Delay <= TimeSpan.FromSeconds(3));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => InstanceHandoff.Resolve(() => false, () => false, _ => { }, 0, TimeSpan.Zero));
    }

    // ------------------------------------------------------------------
    // End to end: the real mutex and the real channel, each "process" on
    // its own thread (the mutex belongs to the thread that acquired it).
    // ------------------------------------------------------------------

    [Fact]
    public void SecondLaunch_AsksTheRunningInstance_AndNeverOwnsTheMutex()
    {
        var instanceName = UniqueInstanceName();
        var channel = InstanceRestoreChannel.NameFor(instanceName);
        using var restored = new ManualResetEventSlim();
        using var primary = new Owner(instanceName, startListener: true, restored.Set);

        var (outcome, owned) = SecondLaunch(instanceName, channel, attempts: 5);

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.False(owned, "the second launch must never own the mutex");
        Assert.True(restored.Wait(Generous), "the running instance must be asked to present its window");
    }

    [Fact]
    public void SecondLaunch_WhileTheInstanceIsStillStarting_RetriesUntilItAnswers()
    {
        var instanceName = UniqueInstanceName();
        var channel = InstanceRestoreChannel.NameFor(instanceName);
        using var restored = new ManualResetEventSlim();
        using var primary = new Owner(instanceName, startListener: false, restored.Set);

        // The listener appears a little after the mutex, like a startup in
        // progress.
        var late = Background(() =>
        {
            Thread.Sleep(300);
            primary.StartListening();
        });

        var (outcome, owned) = SecondLaunch(instanceName, channel, attempts: 40, delayMs: 50);
        Assert.True(late.Join(Generous));

        Assert.Equal(SecondLaunchOutcome.RestoreRequested, outcome);
        Assert.False(owned);
        Assert.True(restored.Wait(Generous));
    }

    [Fact]
    public void SecondLaunch_WhenTheInstanceLeavesMeanwhile_BecomesTheInstance()
    {
        var instanceName = UniqueInstanceName();
        var channel = InstanceRestoreChannel.NameFor(instanceName);
        var primary = new Owner(instanceName, startListener: false, () => { });

        var leave = Background(() =>
        {
            Thread.Sleep(200);
            primary.Dispose();
        });

        var (outcome, owned) = SecondLaunch(instanceName, channel, attempts: 40, delayMs: 50);
        Assert.True(leave.Join(Generous));

        Assert.Equal(SecondLaunchOutcome.BecamePrimary, outcome);
        Assert.True(owned);
    }

    [Fact]
    public void SecondLaunch_ToAnInstanceThatNeverAnswers_EndsWithinItsBound()
    {
        var instanceName = UniqueInstanceName();
        var channel = InstanceRestoreChannel.NameFor(instanceName);
        using var primary = new Owner(instanceName, startListener: false, () => { });
        var watch = Stopwatch.StartNew();

        var (outcome, owned) = SecondLaunch(instanceName, channel, attempts: 10, delayMs: 20);

        Assert.Equal(SecondLaunchOutcome.NoAnswer, outcome);
        Assert.False(owned);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"took {watch.Elapsed}");
    }

    [Fact]
    public void SimultaneousLaunches_YieldExactlyOneInstance()
    {
        var instanceName = UniqueInstanceName();
        const int launches = 8;
        using var start = new Barrier(launches);
        using var done = new CountdownEvent(launches);
        using var release = new ManualResetEventSlim();
        var winners = 0;
        var threads = new List<Thread>();

        for (var i = 0; i < launches; i++)
        {
            var thread = new Thread(() =>
            {
                using var guard = new SingleInstanceGuard(instanceName);
                start.SignalAndWait();
                if (guard.TryAcquire())
                {
                    Interlocked.Increment(ref winners);
                }

                done.Signal();
                release.Wait();
            });
            threads.Add(thread);
            thread.Start();
        }

        Assert.True(done.Wait(Generous));
        Assert.Equal(1, Volatile.Read(ref winners));
        release.Set();
        threads.ForEach(thread => thread.Join(Generous));
    }

    // ------------------------------------------------------------------
    // Presenting the window
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(WindowState.Normal, false, false, true)]     // hidden in the tray: shown
    [InlineData(WindowState.Minimized, true, true, false)]   // minimized: back to normal
    [InlineData(WindowState.Minimized, false, true, true)]   // both
    [InlineData(WindowState.Normal, true, false, false)]     // already there: only activated
    [InlineData(WindowState.Maximized, true, false, false)]  // a maximized window keeps its state
    public void WindowRestore_PlansWhatTheWindowNeeds(WindowState state, bool visible, bool unminimize, bool show)
    {
        Assert.Equal(new WindowRestorePlan(unminimize, show), WindowRestore.Plan(state, visible));
    }

    // ------------------------------------------------------------------
    // The application's startup order (source): a launch that leaves does
    // so before anything exclusive exists.
    // ------------------------------------------------------------------

    [Fact]
    public void Startup_DecidesTheSecondLaunchBeforeCreatingAnythingExclusive()
    {
        var source = File.ReadAllText(AppSourcePath());
        var start = source.IndexOf("protected override void OnStartup", StringComparison.Ordinal);
        Assert.True(start >= 0);
        var body = source[start..source.IndexOf("private bool ResolveSecondLaunch", start, StringComparison.Ordinal)];

        var mutex = body.IndexOf("_singleInstance.TryAcquire() && !ResolveSecondLaunch()", StringComparison.Ordinal);
        var leave = body.IndexOf("Shutdown();", mutex, StringComparison.Ordinal);
        var listener = body.IndexOf("StartRestoreListener();", StringComparison.Ordinal);

        Assert.True(mutex >= 0, "the second launch is decided right at the mutex");
        Assert.True(leave > mutex && leave < listener, "a launch that leaves shuts down before listening");

        foreach (var exclusive in new[] { "new MainWindow()", "CreateTrayIcon();", "new GlobalHotkey()", "StartupSequence.Run(" })
        {
            var at = body.IndexOf(exclusive, StringComparison.Ordinal);
            Assert.True(at > listener, $"{exclusive} must come after the single-instance decision");
        }
    }

    [Fact]
    public void Shutdown_StopsListeningBeforeReleasingTheMutex()
    {
        var source = File.ReadAllText(AppSourcePath());
        var onExit = source.IndexOf("protected override void OnExit", StringComparison.Ordinal);
        var stop = source.IndexOf("StopRestoreListener();", onExit, StringComparison.Ordinal);
        var mutex = source.IndexOf("_singleInstance?.Dispose();", onExit, StringComparison.Ordinal);
        var exit = source.IndexOf("private void ExitApplication()", StringComparison.Ordinal);
        var exitStop = source.IndexOf("StopRestoreListener();", exit, StringComparison.Ordinal);
        var exitTray = source.IndexOf("DisposeTrayIcon();", exit, StringComparison.Ordinal);

        Assert.True(stop > onExit && stop < mutex);
        Assert.True(exitStop > exit && exitStop < exitTray, "the tray exit stops listening first");
    }

    // ------------------------------------------------------------------

    /// <summary>Runs <paramref name="action"/> on a dedicated background thread.</summary>
    private static Thread Background(Action action)
    {
        var thread = new Thread(() => action()) { IsBackground = true };
        thread.Start();
        return thread;
    }

    /// <summary>A second launch on its own thread: the real guard and the real channel.</summary>
    private static (SecondLaunchOutcome Outcome, bool Owned) SecondLaunch(
        string instanceName, string channel, int attempts, int delayMs = 20)
    {
        SecondLaunchOutcome outcome = default;
        var owned = false;
        var thread = new Thread(() =>
        {
            using var guard = new SingleInstanceGuard(instanceName);
            outcome = guard.TryAcquire()
                ? SecondLaunchOutcome.BecamePrimary
                : InstanceHandoff.Resolve(
                    guard.TryAcquire,
                    () => InstanceRestoreChannel.TrySignal(channel),
                    Thread.Sleep,
                    attempts,
                    TimeSpan.FromMilliseconds(delayMs));
            owned = guard.IsOwned;
        });
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "the second launch must end");
        return (outcome, owned);
    }

    /// <summary>
    /// The running instance: owns the mutex on its own thread (released on
    /// that thread on dispose) and, when asked, listens on the channel.
    /// </summary>
    private sealed class Owner : IDisposable
    {
        private readonly string _channel;
        private readonly Action _onRestore;
        private readonly ManualResetEventSlim _acquired = new();
        private readonly ManualResetEventSlim _leave = new();
        private readonly Thread _thread;
        private InstanceRestoreChannel.Listener? _listener;
        private int _disposed;

        public Owner(string instanceName, bool startListener, Action onRestore)
        {
            _channel = InstanceRestoreChannel.NameFor(instanceName);
            _onRestore = onRestore;
            _thread = new Thread(() =>
            {
                using var guard = new SingleInstanceGuard(instanceName);
                Assert.True(guard.TryAcquire());
                _acquired.Set();
                _leave.Wait();
                guard.Release();
            });
            _thread.Start();
            Assert.True(_acquired.Wait(Generous));
            if (startListener)
            {
                StartListening();
            }
        }

        public void StartListening() => _listener = InstanceRestoreChannel.Listen(_channel, _onRestore);

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1)
            {
                return;
            }

            _listener?.Dispose();
            _leave.Set();
            _thread.Join(Generous);
            _acquired.Dispose();
            _leave.Dispose();
        }
    }

    private static string AppSourcePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "CapParse", "App.xaml.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate src/CapParse/App.xaml.cs from the test output directory.");
    }
}
