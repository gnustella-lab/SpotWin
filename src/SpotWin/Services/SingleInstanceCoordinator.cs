namespace SpotWin.Services;

public sealed class SingleInstanceCoordinator : IDisposable
{
    private const string MutexName = "Local\\SpotWin.Singleton";
    private const string ShowEventName = "Local\\SpotWin.ShowLauncher";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private Thread? _listenerThread;
    private bool _disposed;

    private SingleInstanceCoordinator(Mutex mutex, EventWaitHandle showEvent)
    {
        _mutex = mutex;
        _showEvent = showEvent;
    }

    public static bool TryAcquire(out SingleInstanceCoordinator? coordinator)
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            SignalExistingInstance();
            mutex.Dispose();
            coordinator = null;
            return false;
        }

        var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        coordinator = new SingleInstanceCoordinator(mutex, showEvent);
        return true;
    }

    public void StartListening(Action showRequested)
    {
        if (_listenerThread is not null)
        {
            return;
        }

        _listenerThread = new Thread(() =>
        {
            while (!_disposed)
            {
                _showEvent.WaitOne();

                if (!_disposed)
                {
                    showRequested();
                }
            }
        })
        {
            IsBackground = true,
            Name = "SpotWin single-instance listener"
        };

        _listenerThread.Start();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _showEvent.Set();
        _showEvent.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    private static void SignalExistingInstance()
    {
        try
        {
            using var showEvent = EventWaitHandle.OpenExisting(ShowEventName);
            showEvent.Set();
        }
        catch
        {
            AppLog.Info("Existing SpotWin instance was detected, but the show event was not available.");
        }
    }
}

