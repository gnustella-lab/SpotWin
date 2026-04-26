using System.Drawing;
using System.Windows.Forms;

namespace SpotWin.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;

    public TrayIconService(Action showRequested, Action exitRequested)
    {
        _menu = new ContextMenuStrip();
        _menu.Items.Add("Open SpotWin", null, (_, _) => showRequested());
        _menu.Items.Add("Exit", null, (_, _) => exitRequested());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "SpotWin",
            Visible = true,
            ContextMenuStrip = _menu
        };

        _notifyIcon.DoubleClick += (_, _) => showRequested();
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
    }
}

