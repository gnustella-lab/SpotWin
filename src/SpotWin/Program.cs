using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using SpotWin.Services;
using WinRT;

namespace SpotWin;

public static class Program
{
    public static string[] Args { get; private set; } = Array.Empty<string>();

    public static SingleInstanceCoordinator? SingleInstance { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        Args = args;

        if (!SingleInstanceCoordinator.TryAcquire(out var singleInstance))
        {
            return;
        }

        SingleInstance = singleInstance;

        ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            new App();
        });
    }
}
