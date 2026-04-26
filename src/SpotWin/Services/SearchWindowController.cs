using Microsoft.UI.Dispatching;
using SpotWin.Views;

namespace SpotWin.Services;

public sealed class SearchWindowController : IDisposable
{
    private readonly SearchIndexService _searchIndexService;
    private readonly DispatcherQueue _dispatcherQueue;
    private SearchWindow? _window;
    private bool _disposed;

    public SearchWindowController(SearchIndexService searchIndexService)
    {
        _searchIndexService = searchIndexService;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
    }

    public void Warm()
    {
        RunOnUiThread(() => _ = EnsureWindow());
    }

    public void Show()
    {
        RunOnUiThread(() =>
        {
            AppLog.Info("Showing launcher window.");
            EnsureWindow().ShowLauncher();
        });
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        RunOnUiThread(() => _window?.Close(), allowDisposed: true);
        _disposed = true;
    }

    private SearchWindow EnsureWindow()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _window ??= new SearchWindow(_searchIndexService);
    }

    private void RunOnUiThread(Action action, bool allowDisposed = false)
    {
        if (_dispatcherQueue.HasThreadAccess)
        {
            action();
            return;
        }

        _dispatcherQueue.TryEnqueue(() =>
        {
            if (!_disposed || allowDisposed)
            {
                action();
            }
        });
    }
}
