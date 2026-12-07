using System.IO;

namespace CapParse.Platform;

/// <summary>
/// The channel through which a second launch asks the running instance to
/// present its main window: a named, auto-reset Windows event next to the
/// single-instance mutex. The running instance listens on it; a second
/// launch signals it and leaves.
///
/// The protocol is the signal itself — an event carries no data, so nothing
/// but "present your window" can ever be asked. The name has no "Global\"
/// prefix, like the mutex's, so the event lives in the session's namespace:
/// it reaches the instance of this session only, never another user's. The
/// mutex stays the only thing that decides which process is the instance.
/// </summary>
public static class InstanceRestoreChannel
{
    /// <summary>The channel's name for a single-instance mutex name.</summary>
    public static string NameFor(string instanceName)
    {
        ArgumentException.ThrowIfNullOrEmpty(instanceName);
        return instanceName + ".Restore";
    }

    /// <summary>
    /// Signals the running instance's listener. True when the listener
    /// exists and was signaled; false when there is none (the instance is
    /// still starting, already gone, or the name belongs to something else).
    /// Never blocks.
    /// </summary>
    public static bool TrySignal(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        try
        {
            if (!EventWaitHandle.TryOpenExisting(name, out var handle))
            {
                return false;
            }

            using (handle)
            {
                return handle.Set();
            }
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            // An object of another kind owns the name.
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>
    /// Starts listening: <paramref name="onRestoreRequested"/> runs on a
    /// thread-pool thread for every signal (signals that arrive before one is
    /// handled merge into one — presenting the window is idempotent).
    /// </summary>
    public static Listener Listen(string name, Action onRestoreRequested)
        => new(name, onRestoreRequested);

    /// <summary>
    /// The running instance's side of the channel. Disposing it stops the
    /// listening: no callback starts afterwards, a callback in progress is
    /// waited for (bounded), and later signals find no listener.
    /// </summary>
    public sealed class Listener : IDisposable
    {
        // A callback only hands the request to the UI thread, so it ends
        // quickly; the bound keeps a shutdown from ever hanging on it.
        private static readonly TimeSpan CallbackDrainTimeout = TimeSpan.FromSeconds(1);

        private readonly object _gate = new();
        private readonly Action _onRestoreRequested;
        private readonly EventWaitHandle _event;
        private readonly RegisteredWaitHandle _registration;
        private bool _disposed;

        internal Listener(string name, Action onRestoreRequested)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            _onRestoreRequested = onRestoreRequested ?? throw new ArgumentNullException(nameof(onRestoreRequested));

            _event = new EventWaitHandle(false, EventResetMode.AutoReset, name);
            try
            {
                _registration = ThreadPool.RegisterWaitForSingleObject(
                    _event, OnSignaled, null, Timeout.Infinite, executeOnlyOnce: false);
            }
            catch
            {
                _event.Dispose();
                throw;
            }
        }

        private void OnSignaled(object? state, bool timedOut)
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }
            }

            _onRestoreRequested();
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
            }

            using (var drained = new ManualResetEvent(false))
            {
                if (_registration.Unregister(drained))
                {
                    drained.WaitOne(CallbackDrainTimeout);
                }
            }

            _event.Dispose();
        }
    }
}
