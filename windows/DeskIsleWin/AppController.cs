namespace DeskIsleWin;

/// <summary>Owns the store, desktop windows, manager, tray icon and modal dialogs.</summary>
public sealed class AppController : IDisposable
{
    private ManagerWindow? _manager;
    private TrayService? _tray;
    private FolderContentsWindow? _contents;
    private FrameworkElement? _contentsAnchor;
    private Guid _contentsWidgetId;
    private AppPickerWindow? _picker;
    private bool _exiting;
    private bool _disposed;

    public WidgetStore Store { get; }
    public LoginItem LoginItem { get; }
    public DesktopManager Desktop { get; }
    public bool TestMode { get; }

    public ManagerWindow? ManagerWindow => _manager;
    public AppPickerWindow? CurrentPicker => _picker;
    public TrayService? Tray => _tray;
    public FolderContentsWindow? ContentsWindow => _contents;

    public AppController(WidgetStore store, bool testMode = false, LoginItem? loginItem = null)
    {
        Store = store;
        TestMode = testMode;
        LoginItem = loginItem ?? (testMode ? new LoginItem(new MemoryLoginStartupStore()) : new LoginItem());
        Desktop = new DesktopManager(store, this);
        Store.Changed += OnStoreChanged;
        LoginItem.Changed += OnLoginItemChanged;
        _tray = new TrayService(this);
    }

    public void Start(bool openManager = true)
    {
        LoginItem.Refresh();
        _tray?.Refresh();
        Desktop.Sync();
        if (openManager)
        {
            ShowManager();
        }
    }

    private void OnStoreChanged()
    {
        try
        {
            Desktop.Sync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Desktop sync failed: " + ex);
        }

        if (_manager != null)
        {
            var manager = _manager;
            manager.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (ReferenceEquals(_manager, manager))
                {
                    manager.Refresh();
                }
            }), DispatcherPriority.DataBind);
        }

        _tray?.Refresh();
    }

    private void OnLoginItemChanged()
    {
        if (_manager != null)
        {
            var manager = _manager;
            manager.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (ReferenceEquals(_manager, manager))
                {
                    manager.Refresh();
                }
            }), DispatcherPriority.DataBind);
        }

        _tray?.Refresh();
    }

    public void ShowManager(Guid? selectId = null, bool openPicker = false)
    {
        if (_exiting)
        {
            return;
        }

        LoginItem.Refresh();

        if (_manager == null)
        {
            _manager = new ManagerWindow(Store, this);
            _manager.ShowActivated = !TestMode;
            _manager.Show();
        }

        if (selectId != null)
        {
            _manager.Select(selectId.Value);
        }

        if (_manager.WindowState == WindowState.Minimized)
        {
            _manager.WindowState = WindowState.Normal;
        }

        _manager.Show();
        if (!TestMode)
        {
            _manager.Activate();
        }

        if (openPicker && selectId != null)
        {
            var id = selectId.Value;
            _manager.Dispatcher.BeginInvoke(new Action(() => ShowPicker(id)), DispatcherPriority.ApplicationIdle);
        }
    }

    public void NotifyManagerClosed(ManagerWindow manager)
    {
        if (ReferenceEquals(_manager, manager))
        {
            _manager = null;
        }
    }

    public void ShowPicker(Guid folderId)
    {
        if (_exiting || _picker != null)
        {
            return;
        }

        var folder = Store.Find(folderId);
        if (folder == null || folder.Kind != WidgetKind.Folder)
        {
            return;
        }

        if (_manager == null)
        {
            ShowManager(folderId);
        }

        var picker = new AppPickerWindow(Store, folderId, _manager, TestMode);
        _picker = picker;
        try
        {
            picker.ShowDialog();
        }
        finally
        {
            if (ReferenceEquals(_picker, picker))
            {
                _picker = null;
            }
        }
    }

    public void OpenFolderContents(WidgetFace face, bool desktop)
    {
        if (_exiting)
        {
            return;
        }

        if (_contents != null)
        {
            var same = _contentsWidgetId == face.WidgetId && ReferenceEquals(_contentsAnchor, face) &&
                       _contents.IsVisible;
            var old = _contents;
            _contents = null;
            _contentsAnchor = null;
            old.Close();
            if (same)
            {
                return;
            }
        }

        var owner = desktop ? null : _manager;
        var window = new FolderContentsWindow(Store, face.WidgetId, this, face, owner);
        _contents = window;
        _contentsAnchor = face;
        _contentsWidgetId = face.WidgetId;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_contents, window))
            {
                _contents = null;
                _contentsAnchor = null;
            }
        };
        window.Show();
    }

    public void Launch(AppShortcut app)
    {
        var resolved = app.Resolved;
        var error = AppCatalog.Launch(app);
        if (error == null)
        {
            return;
        }

        var title = resolved == null ? $"找不到“{app.Name}”" : $"无法打开“{app.Name}”";
        ShowMessage(title, resolved == null ? "应用可能已被移除。请在文件夹中重新添加。" : error);
    }

    public void PickWidgetIcon(Guid id)
    {
        var item = Store.Find(id);
        if (item == null)
        {
            return;
        }

        if (_manager == null)
        {
            ShowManager(id);
        }
        else
        {
            _manager.Select(id);
        }

        Dialogs.PickWidgetIcon(_manager, Store, item);
    }

    public void RenameWidget(Guid id)
    {
        var item = Store.Find(id);
        if (item == null)
        {
            return;
        }

        var name = Dialogs.Prompt(_manager, "重命名组件", item.Title, "保存", 40);
        if (!string.IsNullOrWhiteSpace(name))
        {
            var title = name.Trim();
            if (title.Length > 40)
            {
                title = title[..40];
            }

            Store.Update(id, w => w.Title = title);
        }
    }

    public void DeleteWidget(Guid id)
    {
        var item = Store.Find(id);
        if (item == null)
        {
            return;
        }

        if (Dialogs.Confirm(_manager, $"删除“{item.Title}”？", "只会删除这个小组件，Windows 上的应用会保留。", "删除"))
        {
            Store.Remove(id);
        }
    }

    public Guid CreateWidget(WidgetKind kind)
    {
        var id = Store.Create(kind);
        ShowManager(id, false);
        return id;
    }

    public void ShowMessage(string title, string body)
    {
        try
        {
            var owner = _manager is { IsVisible: true } ? _manager : null;
            if (owner != null)
            {
                MessageBox.Show(owner, body, title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(body, title, MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch
        {
            // Nothing sensible to do when even the message box fails.
        }
    }

    public void ExitApp(int exitCode = 0)
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        try
        {
            _contents?.Close();
            _picker?.Close();
            _manager?.Close();
            foreach (var window in Desktop.Windows.Values.ToList())
            {
                window.Close();
            }

            Store.Save();
        }
        catch
        {
        }

        _tray?.Dispose();
        _tray = null;
        Application.Current?.Shutdown(exitCode);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Store.Changed -= OnStoreChanged;
        LoginItem.Changed -= OnLoginItemChanged;
        try
        {
            foreach (var window in Desktop.Windows.Values.ToList())
            {
                window.Close();
            }
        }
        catch
        {
        }

        _tray?.Dispose();
        _tray = null;
        Store.Dispose();
    }
}
