using System.Drawing;
using WinForms = System.Windows.Forms;

namespace DeskIsleWin;

/// <summary>System tray icon and menu (the Windows equivalent of the macOS menu bar item).</summary>
public sealed class TrayService : IDisposable
{
    private readonly AppController _app;
    private readonly WinForms.NotifyIcon _notify;
    private readonly WinForms.ContextMenuStrip _menu;
    private readonly WinForms.ToolStripMenuItem _lockItem;
    private readonly WinForms.ToolStripMenuItem _loginItem;
    private readonly Icon _icon;
    private readonly Stream? _iconStream;
    private bool _disposed;

    public TrayService(AppController app)
    {
        _app = app;

        try
        {
            _iconStream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute))?.Stream;
            _icon = _iconStream != null
                ? new Icon(_iconStream, WinForms.SystemInformation.SmallIconSize)
                : SystemIcons.Application;
        }
        catch
        {
            _icon = SystemIcons.Application;
        }

        _menu = new WinForms.ContextMenuStrip();

        var manage = new WinForms.ToolStripMenuItem("管理小组件…");
        manage.Click += (_, _) => _app.ShowManager();
        _menu.Items.Add(manage);
        _menu.Items.Add(new WinForms.ToolStripSeparator());

        var newFolder = new WinForms.ToolStripMenuItem("新建桌面文件夹");
        newFolder.Click += (_, _) => _app.CreateWidget(WidgetKind.Folder);
        _menu.Items.Add(newFolder);

        var newClock = new WinForms.ToolStripMenuItem("新建时钟与日期");
        newClock.Click += (_, _) => _app.CreateWidget(WidgetKind.Clock);
        _menu.Items.Add(newClock);

        _lockItem = new WinForms.ToolStripMenuItem("锁定组件位置");
        _lockItem.Click += (_, _) => _app.Store.ToggleLock();
        _menu.Items.Add(_lockItem);

        _loginItem = new WinForms.ToolStripMenuItem("登录时启动");
        _loginItem.Click += (_, _) => _app.LoginItem.SetEnabled(!_app.LoginItem.Enabled);
        _menu.Items.Add(_loginItem);
        _menu.Items.Add(new WinForms.ToolStripSeparator());

        var exit = new WinForms.ToolStripMenuItem("退出桌屿");
        exit.Click += (_, _) => _app.ExitApp();
        _menu.Items.Add(exit);

        _notify = new WinForms.NotifyIcon
        {
            Icon = _icon,
            Text = "桌屿",
            Visible = true,
            ContextMenuStrip = _menu
        };
        _notify.DoubleClick += (_, _) => _app.ShowManager();
        Refresh();
    }

    public void Refresh()
    {
        if (_disposed)
        {
            return;
        }

        _lockItem.Text = _app.Store.Library.Locked ? "解锁组件位置" : "锁定组件位置";
        _loginItem.Checked = _app.LoginItem.Enabled;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _notify.Visible = false;
            _notify.Dispose();
            _menu.Dispose();
            if (!ReferenceEquals(_icon, SystemIcons.Application))
            {
                _icon.Dispose();
            }

            _iconStream?.Dispose();
        }
        catch
        {
            // Shutting down anyway.
        }
    }
}
