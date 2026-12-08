using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CapParse.Platform;

/// <summary>A process seen by the second launch: its id and its Windows session.</summary>
public readonly record struct ProcessCandidate(int Id, int SessionId);

/// <summary>What the second launch's foreground grant ended up doing.</summary>
public enum ForegroundGrantOutcome
{
    /// <summary>The running instance may now bring its window to the foreground.</summary>
    Granted,

    /// <summary>Windows refused the grant (this launch has no foreground right to pass on).</summary>
    Denied,

    /// <summary>No single running instance could be identified: nothing was granted.</summary>
    NoUniqueInstance
}

/// <summary>
/// Lets the running instance take the foreground when a second launch asks
/// it to present its window. Windows only lets a process set the foreground
/// window under restrictive rules (SetForegroundWindow): a second launch
/// started by the user usually meets them, the running instance — a
/// background process — does not, so its <c>Window.Activate()</c> of an
/// already visible window only flashes the taskbar button. The documented
/// way to pass the right on is <c>AllowSetForegroundWindow</c>, called by the
/// second launch for the running instance's process before it signals.
///
/// The restore channel carries no data and Windows does not expose a
/// mutex's owner, so the running instance is found by enumerating the
/// processes with this executable's name in this session. The grant is
/// given only when exactly one such process exists: a grant to a second id
/// would revoke the first one, and isolated Debug copies (another mutex
/// name) can legitimately run side by side. Whenever the grant is not
/// possible the restore proceeds exactly as before.
/// </summary>
public static class ForegroundHandoff
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AllowSetForegroundWindow(uint dwProcessId);

    /// <summary>
    /// The running instance among the candidates: the single process that
    /// is not this one and runs in this session. Null when there is none or
    /// more than one.
    /// </summary>
    public static int? SelectRunningInstance(IEnumerable<ProcessCandidate> candidates, int ownId, int ownSessionId)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        int? found = null;
        foreach (var candidate in candidates)
        {
            if (candidate.Id == ownId || candidate.SessionId != ownSessionId)
            {
                continue;
            }

            if (found is not null)
            {
                return null;
            }

            found = candidate.Id;
        }

        return found;
    }

    /// <summary>
    /// The grant's decision: nothing is asked of Windows without a single
    /// running instance.
    /// </summary>
    public static ForegroundGrantOutcome Grant(Func<int?> findInstance, Func<int, bool> allow)
    {
        ArgumentNullException.ThrowIfNull(findInstance);
        ArgumentNullException.ThrowIfNull(allow);

        if (findInstance() is not { } processId)
        {
            return ForegroundGrantOutcome.NoUniqueInstance;
        }

        return allow(processId) ? ForegroundGrantOutcome.Granted : ForegroundGrantOutcome.Denied;
    }

    /// <summary>
    /// Runs a grant attempt that must never stop the restore signal that
    /// follows it. The expected failures are already outcomes of the grant;
    /// anything else is handed to <paramref name="reportUnexpected"/> and
    /// yields null — never one of the three outcomes, so an unexpected
    /// failure is not mistaken for a refusal or a missing instance.
    /// </summary>
    public static ForegroundGrantOutcome? GrantSafely(
        Func<ForegroundGrantOutcome> grant, Action<Exception> reportUnexpected)
    {
        ArgumentNullException.ThrowIfNull(grant);
        ArgumentNullException.ThrowIfNull(reportUnexpected);

        try
        {
            return grant();
        }
        catch (Exception exception)
        {
            // The grant is only a courtesy to the restore: whatever went
            // wrong, the second launch still signals (the window then
            // behaves as before the grant existed). The failure is not
            // hidden: the caller records it.
            reportUnexpected(exception);
            return null;
        }
    }

    /// <summary>
    /// Grants the foreground right to the running instance, when it can be
    /// identified. Never asks Windows to grant it to every process, and
    /// never throws: an unexpected failure goes to
    /// <paramref name="reportUnexpected"/> and yields null.
    /// </summary>
    public static ForegroundGrantOutcome? GrantToRunningInstance(Action<Exception> reportUnexpected)
        => GrantSafely(
            () => Grant(FindRunningInstance, processId => AllowSetForegroundWindow((uint)processId)),
            reportUnexpected);

    private static int? FindRunningInstance()
    {
        int ownId;
        int ownSessionId;
        string ownName;
        using (var own = Process.GetCurrentProcess())
        {
            ownId = own.Id;
            ownSessionId = own.SessionId;
            ownName = own.ProcessName;
        }

        Process[] processes;
        try
        {
            processes = Process.GetProcessesByName(ownName);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            // The process list could not be read: no grant, the restore
            // proceeds as before.
            return null;
        }

        try
        {
            var candidates = new List<ProcessCandidate>(processes.Length);
            foreach (var process in processes)
            {
                try
                {
                    candidates.Add(new ProcessCandidate(process.Id, process.SessionId));
                }
                catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
                {
                    // A candidate whose session cannot be read (it may have
                    // just exited) leaves the choice uncertain: grant nothing
                    // rather than to the wrong process.
                    return null;
                }
            }

            return SelectRunningInstance(candidates, ownId, ownSessionId);
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }
    }
}
