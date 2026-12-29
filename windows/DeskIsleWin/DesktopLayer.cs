using System.Windows.Interop;

namespace DeskIsleWin;

/// <summary>
/// Keeps one borderless, non-activating window per visible widget. Windows are physical
/// pixel positioned on the current monitor so mixed-DPI setups keep exact sizes.
/// </summary>
public sealed class DesktopManager
{
    private readonly WidgetStore _store;
    private readonly AppController _app;
    private readonly Dictionary<Guid, DesktopWindow> _windows = new();
    private bool _syncing;

    public IReadOnlyDictionary<Guid, DesktopWindow> Windows => _windows;

    public DesktopManager(WidgetStore store, AppController app)
    {
        _store = store;
        _app = app;
    }

    private int Priority(WidgetItem item)
    {
        if (item.Placement == null)
        {
            return 2;
        }

        if (!_windows.TryGetValue(item.Id, out var window) || window.AppliedSize != item.Size)
        {
            return 1;
        }

        return 0;
    }

    public void Sync()
    {
        if (_syncing)
        {
            return;
        }

        _syncing = true;
        try
        {
            var monitors = Native.GetMonitors();
            var visible = _store.Library.Widgets.Where(w => w.Visible).ToList();
            var visibleIds = new HashSet<Guid>(visible.Select(w => w.Id));

            foreach (var id in _windows.Keys.Where(id => !visibleIds.Contains(id)).ToList())
            {
                var gone = _windows[id];
                _windows.Remove(id);
                gone.Close();
            }

            var occupied = new List<Rect>();
            var ordered = visible
                .Select(w => (Widget: w, Priority: Priority(w)))
                .OrderBy(t => t.Priority)
                .ThenBy(t => _store.Library.Widgets.IndexOf(t.Widget))
                .Select(t => t.Widget)
                .ToList();

            foreach (var snapshot in ordered)
            {
                var item = _store.Find(snapshot.Id);
                if (item == null || !item.Visible)
                {
                    continue;
                }

                var monitor = monitors.FirstOrDefault(m =>
                                  item.Placement != null &&
                                  string.Equals(m.DeviceName, item.Placement.Display, StringComparison.OrdinalIgnoreCase))
                              ?? monitors.FirstOrDefault(m => m.Primary)
                              ?? monitors[0];

                var scale = monitor.Dpi / 96.0;
                var dipWidth = item.Size.Width();
                var dipHeight = item.Size.Height();
                var faceWidth = (int)Math.Round(dipWidth * scale);
                var faceHeight = (int)Math.Round(dipHeight * scale);
                var workPx = monitor.Work.ToRect();

                var existing = _windows.TryGetValue(item.Id, out var window) ? window : null;
                var otherWindowsExist = _windows.Keys.Any(k => k != item.Id);
                var changingSizeOrShowing = existing == null || existing.AppliedSize != item.Size;

                Rect facePx;
                Placement? updatedPlacement = null;

                if (item.Placement != null)
                {
                    var local = item.Placement.ClampedLocalFrame(
                        monitor.Work.Width / scale, monitor.Work.Height / scale, dipWidth, dipHeight);
                    facePx = new Rect(
                        Math.Round(monitor.Work.Left + local.X * scale),
                        Math.Round(monitor.Work.Top + local.Y * scale),
                        faceWidth, faceHeight);

                    if (changingSizeOrShowing && otherWindowsExist && occupied.Any(o => Placement.Overlaps(o, facePx)))
                    {
                        facePx = Placement.AvailableFrame(faceWidth, faceHeight, workPx, occupied,
                            gap: 16.0 * scale, cascadeStep: 22.0 * scale);
                        updatedPlacement = Placement.FromRect(monitor.DeviceName, facePx, workPx);
                    }
                    else
                    {
                        var normalized = ToClampedPlacement(monitor, facePx, dipWidth, dipHeight);
                        if (!normalized.Equals(item.Placement))
                        {
                            updatedPlacement = normalized;
                        }
                    }
                }
                else
                {
                    facePx = Placement.AvailableFrame(faceWidth, faceHeight, workPx, occupied,
                        gap: 16.0 * scale, cascadeStep: 22.0 * scale);
                    updatedPlacement = Placement.FromRect(monitor.DeviceName, facePx, workPx);
                }

                occupied.Add(facePx);

                if (updatedPlacement != null)
                {
                    _store.Update(item.Id, w => w.Placement = updatedPlacement);
                    item = _store.Find(item.Id) ?? item;
                }

                if (existing != null)
                {
                    existing.UpdateWidget(item);
                    existing.SetGeometry(monitor, RECT.FromRect(facePx));
                }
                else
                {
                    var created = new DesktopWindow(item, _store, _app);
                    _windows[item.Id] = created;
                    created.Show();
                    created.UpdateWidget(item);
                    created.SetGeometry(monitor, RECT.FromRect(facePx));
                    created.Reveal();
                }
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private static Placement ToClampedPlacement(MonitorInfo monitor, Rect facePx, double dipWidth, double dipHeight)
    {
        var scale = monitor.Dpi / 96.0;
        var placement = new Placement(
            monitor.DeviceName,
            (facePx.Left - monitor.Work.Left) / scale,
            (facePx.Top - monitor.Work.Top) / scale);
        var local = placement.ClampedLocalFrame(
            monitor.Work.Width / scale, monitor.Work.Height / scale, dipWidth, dipHeight);
        return new Placement(monitor.DeviceName, local.X, local.Y);
    }
}

public sealed class DesktopWindow : Window, IWidgetDragHost
{
    public const double ShadowMargin = 16;

    private readonly WidgetStore _store;
    private readonly AppController _app;
    private readonly Guid _widgetId;
    private readonly WidgetFace _face;
    private HwndSource? _source;
    private IntPtr _hwnd;
    private bool _pressed;
    private bool _dragged;
    private POINT _startCursor;
    private RECT _startRect;

    public Guid WidgetId => _widgetId;
    public WidgetFace Face => _face;
    public WidgetSize AppliedSize { get; private set; }
    public IntPtr Handle => _hwnd;
    public MonitorInfo? Monitor { get; private set; }
    public RECT FacePixels { get; private set; }

    public DesktopWindow(WidgetItem item, WidgetStore store, AppController app)
    {
        _store = store;
        _app = app;
        _widgetId = item.Id;
        AppliedSize = item.Size;
        Title = item.Title;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        SizeToContent = SizeToContent.Manual;
        Focusable = false;
        Left = -32000;
        Top = -32000;
        Width = item.Size.Width() + 2 * ShadowMargin;
        Height = item.Size.Height() + 2 * ShadowMargin;
        Opacity = 0;

        try
        {
            Icon = Assets.WindowIcon;
        }
        catch
        {
            // An icon is optional.
        }

        _face = new WidgetFace(store, item.Id, desktop: true, app, this)
        {
            Margin = new Thickness(ShadowMargin)
        };
        Content = _face;

        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _source = HwndSource.FromHwnd(_hwnd);
            _source?.AddHook(WndProc);
            Native.ApplyDesktopWindowStyles(_hwnd);
        };
        Closed += (_, _) =>
        {
            _source?.RemoveHook(WndProc);
            _face.Cleanup();
        };
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == (int)Native.WM_MOUSEACTIVATE)
        {
            handled = true;
            return new IntPtr(Native.MA_NOACTIVATE);
        }

        return IntPtr.Zero;
    }

    public void UpdateWidget(WidgetItem item)
    {
        AppliedSize = item.Size;
        Title = item.Title;
        Width = item.Size.Width() + 2 * ShadowMargin;
        Height = item.Size.Height() + 2 * ShadowMargin;
        _face.Margin = new Thickness(ShadowMargin);
        _face.Refresh();
    }

    public void SetGeometry(MonitorInfo monitor, RECT facePx)
    {
        Monitor = monitor;
        FacePixels = facePx;
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        var marginPx = (int)Math.Round(ShadowMargin * monitor.Dpi / 96.0);
        Native.SetWindowRect(
            _hwnd,
            facePx.Left - marginPx,
            facePx.Top - marginPx,
            facePx.Width + 2 * marginPx,
            facePx.Height + 2 * marginPx,
            Native.HWND_BOTTOM);
    }

    public void Reveal()
    {
        Opacity = 1;
        if (_hwnd != IntPtr.Zero)
        {
            Native.SendToBottom(_hwnd);
        }
    }

    // ---- title drag -------------------------------------------------------

    public void TitleMouseDown(MouseButtonEventArgs e, UIElement titleArea)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _pressed = true;
        _dragged = false;
        Native.GetCursorPos(out _startCursor);
        Native.GetWindowRect(_hwnd, out _startRect);
        titleArea.CaptureMouse();
    }

    public void TitleMouseMove(MouseEventArgs e, UIElement titleArea)
    {
        if (!_pressed)
        {
            return;
        }

        Native.GetCursorPos(out var current);
        var dx = current.X - _startCursor.X;
        var dy = current.Y - _startCursor.Y;
        if (!_dragged && Math.Abs(dx) + Math.Abs(dy) > 3)
        {
            _dragged = true;
        }

        if (_dragged && !_store.Library.Locked)
        {
            Native.SetWindowPos(
                _hwnd, IntPtr.Zero,
                _startRect.Left + dx, _startRect.Top + dy, 0, 0,
                Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }
    }

    public void TitleMouseUp(MouseButtonEventArgs e, UIElement titleArea)
    {
        if (!_pressed)
        {
            return;
        }

        _pressed = false;
        titleArea.ReleaseMouseCapture();
        var dragged = _dragged;
        _dragged = false;

        if (!dragged)
        {
            var clicked = _store.Find(_widgetId);
            if (clicked != null && clicked.Kind == WidgetKind.Folder)
            {
                _app.OpenFolderContents(_face, true);
            }

            return;
        }

        if (_store.Library.Locked)
        {
            return;
        }

        if (Native.GetWindowRect(_hwnd, out var rect))
        {
            var monitor = Native.MonitorForRect(rect);
            var scale = monitor.Dpi / 96.0;
            var marginPx = (int)Math.Round(ShadowMargin * scale);
            var faceRect = new RECT
            {
                Left = rect.Left + marginPx,
                Top = rect.Top + marginPx,
                Right = rect.Right - marginPx,
                Bottom = rect.Bottom - marginPx
            };

            var item = _store.Find(_widgetId);
            if (item == null)
            {
                return;
            }

            var dipWidth = item.Size.Width();
            var dipHeight = item.Size.Height();
            var placement = new Placement(
                monitor.DeviceName,
                (faceRect.Left - monitor.Work.Left) / scale,
                (faceRect.Top - monitor.Work.Top) / scale);
            var local = placement.ClampedLocalFrame(
                monitor.Work.Width / scale, monitor.Work.Height / scale, dipWidth, dipHeight);
            var clamped = new Placement(monitor.DeviceName, local.X, local.Y);

            _store.SetPlacement(_widgetId, clamped);

            // Snap to the clamped position even when the stored placement did not change.
            var finalFace = new RECT
            {
                Left = (int)Math.Round(monitor.Work.Left + clamped.X * scale),
                Top = (int)Math.Round(monitor.Work.Top + clamped.Y * scale),
                Right = 0,
                Bottom = 0
            };
            finalFace.Right = finalFace.Left + (int)Math.Round(dipWidth * scale);
            finalFace.Bottom = finalFace.Top + (int)Math.Round(dipHeight * scale);
            SetGeometry(monitor, finalFace);
        }
    }
}
