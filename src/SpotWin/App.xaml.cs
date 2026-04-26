using Microsoft.UI.Xaml;
using SpotWin.Services;

namespace SpotWin;

public sealed partial class App : Application
{
    private GlobalHotkeyService? _hotkeyService;
    private SearchIndexService? _searchIndexService;
    private SearchWindowController? _windowController;
    private TrayIconService? _trayIconService;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            AppLog.Info("SpotWin launched.");

            _searchIndexService = new SearchIndexService();
            _windowController = new SearchWindowController(_searchIndexService);
            _windowController.Warm();

            _hotkeyService = new GlobalHotkeyService();
            _hotkeyService.HotkeyPressed += (_, _) => _windowController.Show();
            _hotkeyService.Start();

            _trayIconService = new TrayIconService(
                showRequested: () => _windowController.Show(),
                exitRequested: ExitApplication);

            Program.SingleInstance?.StartListening(() => _windowController.Show());

            _ = _searchIndexService.RefreshAsync();

            if (!IsBackgroundLaunch())
            {
                _windowController.Show();
            }
        }
        catch (Exception ex)
        {
            AppLog.Error(ex, "SpotWin failed during launch.");
            throw;
        }
    }

    private void ExitApplication()
    {
        _trayIconService?.Dispose();
        _hotkeyService?.Dispose();
        _windowController?.Dispose();
        Program.SingleInstance?.Dispose();
        Exit();
    }

    private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        AppLog.Error(e.Exception, "Unhandled XAML exception.");
        System.Diagnostics.Trace.TraceError(e.Exception.ToString());
    }

    private static bool IsBackgroundLaunch()
    {
        return Program.Args.Any(arg => arg.Equals("--background", StringComparison.OrdinalIgnoreCase));
    }
}
