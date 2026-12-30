using System.Windows.Automation;
using System.Windows.Interop;

namespace DeskIsleWin;

/// <summary>
/// End-to-end automated check launched with <c>--check-ui</c>. It drives a private
/// configuration, renders its own windows to PNG (no screen capture / accessibility
/// permissions needed) and exercises the same code paths as clicks and store edits.
/// The shipped app is not modified by the check; the exit code is non-zero on failure.
/// </summary>
public static class SelfCheck
{
    public static AppController? Run(Application app, LaunchOptions options)
    {
        var outDir = options.OutDir;
        Directory.CreateDirectory(outDir);
        try
        {
            File.WriteAllText(IOPath.Combine(outDir, "report.txt"), "", new UTF8Encoding(false));
        }
        catch
        {
        }

        var configPath = options.ConfigPath ?? IOPath.Combine(outDir, "widgets.selfcheck.json");
        foreach (var old in Directory.GetFiles(outDir, IOPath.GetFileNameWithoutExtension(configPath) + "*"))
        {
            if (old.EndsWith(".bak", StringComparison.OrdinalIgnoreCase) || old.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    File.Delete(old);
                }
                catch
                {
                }
            }
        }

        var probePath = Environment.GetEnvironmentVariable("DESKISLE_PROBE") ?? "";
        var markerPath = Environment.GetEnvironmentVariable("DESKISLE_PROBE_MARKER") ?? IOPath.Combine(outDir, "launched.txt");
        Environment.SetEnvironmentVariable("DESKISLE_PROBE_MARKER", markerPath);

        var store = new WidgetStore(configPath, () => BuildLibrary(probePath));
        var controller = new AppController(store, testMode: true);
        controller.Start(openManager: false);
        controller.ShowManager();
        Dialogs.SuppressActivation = true;

        var runner = new SelfCheckRunner(controller, outDir, probePath, markerPath, configPath);
        _ = runner.RunAsync();
        return controller;
    }

    private static Library BuildLibrary(string probePath)
    {
        var catalog = AppCatalog.Installed();
        var folder = new WidgetItem
        {
            Id = Guid.NewGuid(),
            Kind = WidgetKind.Folder,
            Title = "测试文件夹",
            Size = WidgetSize.Medium,
            Palette = Palette.Frost
        };

        if (!string.IsNullOrWhiteSpace(probePath))
        {
            var probe = AppCatalog.CreateShortcut(probePath);
            if (probe != null)
            {
                folder.Add(new[] { probe });
            }
        }

        var picks = AppCatalog.PickDefaults(catalog, 14);
        foreach (var app in picks)
        {
            if (folder.Apps.Count >= 12)
            {
                break;
            }

            folder.Add(new[] { app });
        }

        if (folder.Apps.Count < 12)
        {
            foreach (var app in catalog)
            {
                if (folder.Apps.Count >= 12)
                {
                    break;
                }

                folder.Add(new[] { app });
            }
        }

        var clock = new WidgetItem
        {
            Id = Guid.NewGuid(),
            Kind = WidgetKind.Clock,
            Title = "时钟",
            Size = WidgetSize.Large,
            Palette = Palette.Ink,
            ShowsSeconds = true
        };

        return new Library { Widgets = { folder, clock } };
    }
}

internal sealed class SelfCheckRunner
{
    private readonly AppController _controller;
    private readonly WidgetStore _store;
    private readonly string _outDir;
    private readonly string _probePath;
    private readonly string _markerPath;
    private readonly string _configPath;

    private readonly List<string> _report = new();
    private int _failures;
    private int _passes;
    private Guid _folderId;
    private Guid _clockId;

    public SelfCheckRunner(AppController controller, string outDir, string probePath, string markerPath, string configPath)
    {
        _controller = controller;
        _store = controller.Store;
        _outDir = outDir;
        _probePath = probePath;
        _markerPath = markerPath;
        _configPath = configPath;
    }

    private void Check(bool condition, string description)
    {
        if (condition)
        {
            _passes++;
        }
        else
        {
            _failures++;
        }

        var line = (condition ? "PASS  " : "FAIL  ") + description;
        _report.Add(line);
        Console.WriteLine(line);
        AppendReport(line);
    }

    private void Note(string text)
    {
        _report.Add("      " + text);
        AppendReport("      " + text);
    }

    private void AppendReport(string line)
    {
        try
        {
            File.AppendAllText(IOPath.Combine(_outDir, "report.txt"), line + Environment.NewLine, new UTF8Encoding(false));
        }
        catch
        {
        }
    }

    private Task Delay(int milliseconds)
    {
        var completion = new TaskCompletionSource<bool>();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            completion.TrySetResult(true);
        };
        timer.Start();
        return completion.Task;
    }

    private static Button? FindButton(DependencyObject root, string automationName)
    {
        if (root is FrameworkElement element)
        {
            element.UpdateLayout();
        }

        return VisualTreeUtil.FindByAutomationName<Button>(root, automationName);
    }

    private static void Click(Button? button) =>
        button?.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    private static string SnapshotText(DependencyObject root) =>
        string.Join(" | ", VisualTreeUtil.AllText(root));

    public async Task RunAsync()
    {
        try
        {
            await Delay(700);

            var library = _store.Library;
            var folder = library.Widgets.FirstOrDefault(w => w.Kind == WidgetKind.Folder);
            var clock = library.Widgets.FirstOrDefault(w => w.Kind == WidgetKind.Clock);
            if (folder == null || clock == null)
            {
                Check(false, "test library has a folder and a clock");
                Finish();
                return;
            }

            _folderId = folder.Id;
            _clockId = clock.Id;
            var monitor = Native.PrimaryMonitor();
            var scale = monitor.Dpi / 96.0;
            Note($"monitor={monitor.DeviceName} work=({monitor.Work.Left},{monitor.Work.Top},{monitor.Work.Width},{monitor.Work.Height}) dpi={monitor.Dpi} scale={scale:0.##}");
            Note($"config={_configPath}");
            Note($"probe={_probePath}");

            await CheckDesktopBasics(folder, clock, scale);
            await CheckPagingAndLaunch(folder, clock);
            await CheckResizeAndPalette(folder, clock);
            await CheckSmallFolder(folder);
            await CheckClock(folder, clock);
            await CheckManagerControls(folder, clock);
            await CheckCustomIconAndLoginItem(folder);
            await CheckDialogs(folder, clock);
            await CheckPicker(folder, clock);
            await CheckVisibilityAndLayout(folder, clock);
            await CheckDelete(clock);
            await CheckPersistence(folder);
            await CheckSnapshots();
        }
        catch (Exception ex)
        {
            Check(false, "unexpected exception: " + ex);
        }

        Finish();
    }

    private void Finish()
    {
        _report.Add(string.Empty);
        _report.Add(_failures == 0
            ? $"RESULT: ALL PASS ({_passes} checks)"
            : $"RESULT: {_failures} FAILED ({_passes} passed)");
        try
        {
            File.WriteAllLines(IOPath.Combine(_outDir, "report.txt"), _report, new UTF8Encoding(false));
        }
        catch
        {
        }

        Dialogs.SuppressActivation = false;
        _controller.ExitApp(_failures == 0 ? 0 : 1);
    }

    // ---- desktop windows --------------------------------------------------

    private async Task CheckDesktopBasics(WidgetItem folder, WidgetItem clock, double scale)
    {
        var manager = _controller.ManagerWindow;
        Check(manager != null, "manager window exists");
        if (manager == null)
        {
            return;
        }

        manager.UpdateLayout();
        Check(Math.Abs(manager.ActualWidth - 918) < 2 && Math.Abs(manager.ActualHeight - 644) < 2,
            $"manager is 918x644 (actual {manager.ActualWidth:0}x{manager.ActualHeight:0})");
        Check(manager.IsVisible, "manager is visible");
        var managerTexts = SnapshotText(manager);
        Check(managerTexts.Contains("桌屿") && managerTexts.Contains("添加小组件") && managerTexts.Contains("我的组件"), "manager sidebar shows brand and sections");
        Check(managerTexts.Contains("测试文件夹"), "manager shows the folder widget");
        Check(managerTexts.Contains("尺寸") && managerTexts.Contains("配色") && managerTexts.Contains("文件夹应用"), "manager detail shows appearance and folder editor");
        Check(managerTexts.Contains("预览") == false, "no placeholder debug text in manager");

        var folderWindowExists = _controller.Desktop.Windows.TryGetValue(folder.Id, out var folderWindow);
        var clockWindowExists = _controller.Desktop.Windows.TryGetValue(clock.Id, out var clockWindow);
        Check(folderWindowExists, "folder desktop window created");
        Check(clockWindowExists, "clock desktop window created");
        if (!folderWindowExists || !clockWindowExists)
        {
            return;
        }

        folderWindow!.UpdateLayout();
        clockWindow!.UpdateLayout();
        var monitor = folderWindow.Monitor ?? Native.PrimaryMonitor();
        scale = monitor.Dpi / 96.0;

        Check(folderWindow.IsVisible && clockWindow.IsVisible, "both desktop windows are visible");
        Check(Math.Abs(folderWindow.Face.ActualWidth - 384) < 1 && Math.Abs(folderWindow.Face.ActualHeight - 184) < 1,
            $"medium folder face is 384x184 (actual {folderWindow.Face.ActualWidth:0}x{folderWindow.Face.ActualHeight:0})");
        Check(Math.Abs(clockWindow.Face.ActualWidth - 384) < 1 && Math.Abs(clockWindow.Face.ActualHeight - 384) < 1,
            $"large clock face is 384x384 (actual {clockWindow.Face.ActualWidth:0}x{clockWindow.Face.ActualHeight:0})");

        var exStyle = Native.GetWindowLongPtr(folderWindow.Handle, Native.GWL_EXSTYLE);
        Check((exStyle & Native.WS_EX_TOOLWINDOW) != 0, "desktop window is a tool window (not in taskbar)");
        Check((exStyle & Native.WS_EX_NOACTIVATE) != 0, "desktop window does not activate on click");
        Check((exStyle & Native.WS_EX_APPWINDOW) == 0, "desktop window is excluded from the taskbar");

        var managerHwnd = new WindowInteropHelper(manager).Handle;
        var order = Native.TopLevelWindows();
        var managerIndex = order.IndexOf(managerHwnd);
        var folderIndex = order.IndexOf(folderWindow.Handle);
        var clockIndex = order.IndexOf(clockWindow.Handle);
        Check(folderIndex > managerIndex && clockIndex > managerIndex, $"widgets sit below the manager in z-order (manager={managerIndex}, folder={folderIndex}, clock={clockIndex})");
        Check(Native.ForegroundWindow != folderWindow.Handle, "widget window is not the foreground window");

        var folderRect = GetRect(folderWindow.Handle);
        var expectedMargin = (int)Math.Round(DesktopWindow.ShadowMargin * scale);
        Check(Math.Abs(folderRect.Width - (384 * scale + 2 * expectedMargin)) <= 2 &&
              Math.Abs(folderRect.Height - (184 * scale + 2 * expectedMargin)) <= 2,
            $"folder window rect matches face + shadow margin ({folderRect.Width}x{folderRect.Height})");
        Check(Math.Abs(folderWindow.FacePixels.Width - 384 * scale) <= 2 && Math.Abs(folderWindow.FacePixels.Height - 184 * scale) <= 2,
            $"folder face pixels match DPI scale ({folderWindow.FacePixels.Width}x{folderWindow.FacePixels.Height})");
        Note($"folder window rect=({folderRect.Left},{folderRect.Top})-({folderRect.Right},{folderRect.Bottom}) face=({folderWindow.FacePixels.Left},{folderWindow.FacePixels.Top})");
        Check(folderWindow.FacePixels.Left >= monitor.Work.Left && folderWindow.FacePixels.Top >= monitor.Work.Top &&
              folderWindow.FacePixels.Right <= monitor.Work.Right && folderWindow.FacePixels.Bottom <= monitor.Work.Bottom,
            "folder widget is inside the monitor work area");
        Check(Math.Abs(folderWindow.FacePixels.Left - (monitor.Work.Left + (int)Math.Round(16 * scale))) <= 2 &&
              Math.Abs(folderWindow.FacePixels.Top - (monitor.Work.Top + (int)Math.Round(16 * scale))) <= 2,
            $"first widget starts 16 units from the work-area top-left (face at {folderWindow.FacePixels.Left},{folderWindow.FacePixels.Top})");
        Check(!Placement.Overlaps(folderWindow.FacePixels.ToRect(), clockWindow.FacePixels.ToRect()), "folder and clock do not overlap");

        Check(folderWindow.Face.Shell.Background is LinearGradientBrush, "folder face uses gradient background");
        if (folderWindow.Face.Shell.Background is LinearGradientBrush fbrush)
        {
            var top = fbrush.GradientStops[0].Color;
            var bottom = fbrush.GradientStops[1].Color;
            Check(top.R == 0xFF && top.G == 0xFF && top.B == 0xFF && Math.Abs(top.A - 204) <= 2, "frost top colour with desktop opacity");
            Check(bottom.R == 0xE4 && bottom.G == 0xED && bottom.B == 0xF8, "frost bottom colour");
        }

        var folderTexts = SnapshotText(folderWindow.Face);
        Check(folderTexts.Contains("测试文件夹"), "folder header shows its title");
        Check(folderWindow.Face.VisibleApps.Count == 8, $"medium folder shows 8 apps on the first page (actual {folderWindow.Face.VisibleApps.Count})");
        Check(folderTexts.Contains("1 / 2"), "medium folder with 12 apps shows page 1 / 2");
        Check(FindButton(folderWindow.Face, "下一页") != null && FindButton(folderWindow.Face, "上一页") != null, "page buttons are present");
        Check(FindButton(folderWindow.Face, "组件选项") != null, "widget options button is present");

        var clockTexts = SnapshotText(clockWindow.Face);
        Check(clockWindow.Face.Shell.Background is LinearGradientBrush cbrush &&
              Math.Abs(cbrush.GradientStops[0].Color.A - 204) <= 2,
            "clock uses translucent desktop gradient");
        Check(clockTexts.Contains("今天") == false, "today marker is not text; calendar uses a circle marker");
        Check(clockWindow.Face.VisibleApps.Count == 0, "clock exposes no folder apps");

        var folderSnapshot = Snapshot(folderWindow.Face, "widget-folder-medium.png");
        Check(folderSnapshot != null, "folder snapshot rendered");
        var clockSnapshot = Snapshot(clockWindow.Face, "widget-clock-large.png");
        Check(clockSnapshot != null, "clock snapshot rendered");
        var managerSnapshot = Snapshot((FrameworkElement)manager.Content, "manager-folder.png");
        Check(managerSnapshot != null, "manager snapshot rendered");

        await Task.CompletedTask;
    }

    private static RECT GetRect(IntPtr hwnd)
    {
        Native.GetWindowRect(hwnd, out var rect);
        return rect;
    }

    private static bool IsInside(DependencyObject? hit, DependencyObject ancestor)
    {
        var current = hit;
        while (current != null)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    // ---- paging and launching --------------------------------------------

    private async Task CheckPagingAndLaunch(WidgetItem folder, WidgetItem clock)
    {
        _controller.Desktop.Windows.TryGetValue(folder.Id, out var window);
        if (window == null)
        {
            Check(false, "folder window available for paging");
            return;
        }

        window.Face.UpdateLayout();
        var firstPageFirst = window.Face.VisibleApps.FirstOrDefault();
        Check(firstPageFirst != null && firstPageFirst.Id == folder.Apps[0].Id, "first page starts with the first app");

        Click(FindButton(window.Face, "下一页"));
        await Delay(220);
        window.Face.UpdateLayout();
        Check(window.Face.VisibleApps.Count == 4, $"second medium page shows the remaining 4 apps (actual {window.Face.VisibleApps.Count})");
        Check(window.Face.VisibleApps.FirstOrDefault()?.Id == folder.Apps[8].Id, "second page starts with app 9");
        Check(SnapshotText(window.Face).Contains("2 / 2"), "page label updates to 2 / 2");
        Snapshot(window.Face, "widget-folder-page2.png");

        Click(FindButton(window.Face, "下一页"));
        await Delay(200);
        window.Face.UpdateLayout();
        Check(window.Face.VisibleApps.FirstOrDefault()?.Id == folder.Apps[0].Id, "next page wraps back to the first page");

        var probeAvailable = !string.IsNullOrWhiteSpace(_probePath) && File.Exists(_probePath);
        Check(probeAvailable, "launch probe executable is present");
        if (probeAvailable)
        {
            var probe = AppCatalog.CreateShortcut(_probePath);
            Check(probe != null, "launch probe is recognised as a shortcut");
            if (probe != null)
            {
                try
                {
                    if (File.Exists(_markerPath))
                    {
                        File.Delete(_markerPath);
                    }
                }
                catch
                {
                }

                window.Face.UpdateLayout();
                var tile = FindButton(window.Face, "打开" + probe.Name);
                Check(tile != null, "probe tile is on the first page");
                Click(tile);
                await Delay(900);
                Check(File.Exists(_markerPath), "clicking an app tile launches it (probe marker written)");

                // Confirm the tile's centre is genuinely hit-testable inside the
                // face, so a real mouse click is delivered to this button.
                window.Face.UpdateLayout();
                var tileAgain = FindButton(window.Face, "打开" + probe.Name);
                if (tileAgain != null)
                {
                    var center = tileAgain.TranslatePoint(new Point(tileAgain.ActualWidth / 2, tileAgain.ActualHeight / 2), window.Face);
                    var hit = VisualTreeHelper.HitTest(window.Face, center)?.VisualHit;
                    Check(IsInside(hit, tileAgain), $"hit test at the tile centre reaches the app tile (hit={(hit?.GetType().Name ?? "null")})");
                    Check(tileAgain.ActualWidth > 10 && tileAgain.ActualHeight > 10 && tileAgain.IsVisible, "app tile has a real clickable area");
                }

                // Folder contents popover tiles also launch the app.
                await Delay(100);
                if (File.Exists(_markerPath))
                {
                    File.Delete(_markerPath);
                }
            }
        }

        window.Face.UpdateLayout();
        Check(FindButton(window.Face, "打开" + folder.Apps[1].Name) != null, "catalog app tiles are rendered with names");
        Check(managerTitle().Contains(folder.Title), "manager still lists the folder");

        await Task.CompletedTask;
    }

    private string managerTitle() => SnapshotText(_controller.ManagerWindow!);

    // ---- size and palette via the store (driven by manager clicks below too) ----

    private async Task CheckResizeAndPalette(WidgetItem folder, WidgetItem clock)
    {
        _controller.Desktop.Windows.TryGetValue(folder.Id, out var window);
        if (window == null)
        {
            Check(false, "folder window available for resize");
            return;
        }

        _store.Update(folder.Id, w => w.Size = WidgetSize.Large);
        await Delay(380);
        window = _controller.Desktop.Windows[folder.Id];
        window.UpdateLayout();
        Check(window.AppliedSize == WidgetSize.Large, "folder records large size");
        Check(Math.Abs(window.Face.ActualWidth - 384) < 1 && Math.Abs(window.Face.ActualHeight - 384) < 1,
            $"large folder face measures 384x384 (actual {window.Face.ActualWidth:0}x{window.Face.ActualHeight:0})");
        var scale = window.Monitor?.Dpi / 96.0 ?? 1.0;
        var expectedMargin = (int)Math.Round(DesktopWindow.ShadowMargin * scale);
        var rect = GetRect(window.Handle);
        Check(Math.Abs(rect.Width - (384 * scale + 2 * expectedMargin)) <= 2 &&
              Math.Abs(rect.Height - (384 * scale + 2 * expectedMargin)) <= 2,
            $"large window rect updated ({rect.Width}x{rect.Height})");
        Check(window.Face.VisibleApps.Count == 12, "large page holds all 12 apps");
        Check(FindButton(window.Face, "下一页") == null, "no page controls when all apps fit on one page");
        Check(SnapshotText(window.Face).Contains("1 / 1") == false, "page counter hidden on single-page folder");
        _controller.Desktop.Windows.TryGetValue(clock.Id, out var clockWindow);
        Check(clockWindow == null || !Placement.Overlaps(window.FacePixels.ToRect(), clockWindow.FacePixels.ToRect()),
            "resized folder does not overlap the clock");
        Snapshot(window.Face, "widget-folder-large.png");

        _store.Update(folder.Id, w => w.Palette = Palette.Mint);
        await Delay(220);
        window = _controller.Desktop.Windows[folder.Id];
        window.UpdateLayout();
        if (window.Face.Shell.Background is LinearGradientBrush mint)
        {
            var top = mint.GradientStops[0].Color;
            var bottom = mint.GradientStops[1].Color;
            Check(top.R == 0xDF && top.G == 0xFD && top.B == 0xEE && bottom.R == 0x96 && bottom.G == 0xE1 && bottom.B == 0xD0,
                "mint palette applies DeskIsle gradient colours");
        }
        else
        {
            Check(false, "mint palette produces a gradient background");
        }

        Snapshot(window.Face, "widget-folder-mint.png");

        _store.Update(folder.Id, w =>
        {
            w.Size = WidgetSize.Medium;
            w.Palette = Palette.Frost;
        });
        await Delay(380);
        window = _controller.Desktop.Windows[folder.Id];
        window.UpdateLayout();
        Check(Math.Abs(window.Face.ActualHeight - 184) < 1, "shrinking back to medium restores 184 height");
        Check(window.Face.VisibleApps.Count == 8 && FindButton(window.Face, "下一页") != null, "medium pagination returns after shrinking");
    }

    // ---- small folder / popover ------------------------------------------

    private async Task CheckSmallFolder(WidgetItem folder)
    {
        _store.Update(folder.Id, w => w.Size = WidgetSize.Small);
        await Delay(360);
        var window = _controller.Desktop.Windows[folder.Id];
        window.UpdateLayout();
        Check(window.AppliedSize == WidgetSize.Small, "folder records small size");
        Check(Math.Abs(window.Face.ActualWidth - 184) < 1 && Math.Abs(window.Face.ActualHeight - 184) < 1,
            $"small folder face measures 184x184 (actual {window.Face.ActualWidth:0}x{window.Face.ActualHeight:0})");

        var expand = FindButton(window.Face, "展开" + folder.Title);
        Check(expand != null, "small folder has an expand button");
        var texts = SnapshotText(window.Face);
        Check(texts.Contains("+4"), "small folder over 9 apps shows a +N overflow badge (12 apps -> +4)");
        Snapshot(window.Face, "widget-folder-small.png");

        Click(expand);
        await Delay(400);
        var contents = _controller.ContentsWindow;
        Check(contents != null && contents.IsVisible, "clicking the small folder opens the contents popover");
        if (contents != null)
        {
            contents.UpdateLayout();
            var contentRoot = (FrameworkElement)contents.Content;
            Check(Math.Abs(contentRoot.ActualWidth - 400) < 2, $"contents popover inner width is 400 (actual {contentRoot.ActualWidth:0})");
            var buttons = VisualTreeUtil.FindAll<Button>(contents)
                .Where(b => (AutomationProperties.GetName(b) ?? "").StartsWith("打开", StringComparison.Ordinal))
                .ToList();
            Check(buttons.Count == folder.Apps.Count, $"contents popover lists all {folder.Apps.Count} apps (actual {buttons.Count})");
            Check(VisualTreeUtil.FindByAutomationName<Button>(contents, "添加应用") != null, "contents popover has an add button");
            Check(VisualTreeUtil.FindByAutomationName<Button>(contents, "收起") != null, "contents popover has a close button");
            Snapshot(contentRoot, "folder-contents.png");

            var probeShortcut = (!string.IsNullOrWhiteSpace(_probePath) && File.Exists(_probePath)) ? AppCatalog.CreateShortcut(_probePath) : null;
            if (probeShortcut != null)
            {
                try
                {
                    if (File.Exists(_markerPath))
                    {
                        File.Delete(_markerPath);
                    }
                }
                catch
                {
                }

                contents.UpdateLayout();
                var popupTile = buttons.FirstOrDefault(b => AutomationProperties.GetName(b) == "打开" + probeShortcut.Name);
                Check(popupTile != null, "contents popover contains the probe tile");
                Click(popupTile);
                await Delay(950);
                Check(File.Exists(_markerPath), "clicking an app inside the contents popover launches it");
                Check(_controller.ContentsWindow == null, "launching from the contents popover closes the popover");
            }
            else
            {
                Click(VisualTreeUtil.FindByAutomationName<Button>(contents, "收起"));
                await Delay(220);
                Check(_controller.ContentsWindow == null, "clicking 收起 closes the contents popover");
            }
        }

        _store.Update(folder.Id, w => w.Size = WidgetSize.Medium);
        await Delay(300);
    }

    // ---- clock ------------------------------------------------------------

    private async Task CheckClock(WidgetItem folder, WidgetItem clock)
    {
        _controller.Desktop.Windows.TryGetValue(clock.Id, out var window);
        if (window == null)
        {
            Check(false, "clock desktop window available");
            return;
        }

        window.UpdateLayout();
        var texts = VisualTreeUtil.AllText(window.Face).ToList();
        var timeWithSeconds = texts.Where(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2}:\d{2}:\d{2}$")).ToList();
        Check(timeWithSeconds.Count == 1, "large clock displays HH:mm:ss when seconds are enabled");
        if (timeWithSeconds.Count == 1 && TimeSpan.TryParseExact(timeWithSeconds[0], @"hh\:mm\:ss", CultureInfo.InvariantCulture, out var shown))
        {
            var now = DateTime.Now;
            var diff = Math.Abs((now.TimeOfDay - shown).TotalSeconds);
            diff = Math.Min(diff, 86400 - diff);
            Check(diff < 5, $"clock time follows local time (diff {diff:0.0}s)");
        }

        var nowText = $"{DateTime.Now.Month}月{DateTime.Now.Day}日";
        Check(texts.Any(t => t.StartsWith(nowText, StringComparison.Ordinal)), "clock shows today's month and day");
        Check(texts.Any(t => t.Contains("星期", StringComparison.Ordinal)), "clock shows the weekday");
        Check(new[] { "一", "二", "三", "四", "五", "六", "日" }.All(day => texts.Contains(day)), "large clock shows Monday-first weekday headers");
        var todayBorder = VisualTreeUtil.FindAll<Border>(window.Face).FirstOrDefault(b => AutomationProperties.GetName(b) == "今天");
        Check(todayBorder != null, "large clock highlights today");
        Check(todayBorder?.Child is TextBlock todaysDay && todaysDay.Text == DateTime.Now.Day.ToString(CultureInfo.InvariantCulture),
            "today's date number is correct");
        var canvases = VisualTreeUtil.FindAll<Canvas>(window.Face);
        Check(canvases.Any(c => Math.Abs(c.Width - 110) < 0.1 && Math.Abs(c.Height - 110) < 0.1), "large clock contains the 110x110 analogue dial");
        var dial = canvases.FirstOrDefault(c => Math.Abs(c.Width - 110) < 0.1);
        Check(dial != null && VisualTreeUtil.FindAll<Path>(dial).Count >= 12, "dial draws twelve tick marks plus hands");
        Check(dial != null && VisualTreeUtil.FindAll<Path>(dial).Count(p => p.RenderTransform is RotateTransform) >= 3,
            "dial hands have rotation transforms");

        var before = timeWithSeconds.FirstOrDefault();
        await Delay(1350);
        window.UpdateLayout();
        var after = VisualTreeUtil.AllText(window.Face).FirstOrDefault(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2}:\d{2}:\d{2}$"));
        Check(before != null && after != null && before != after, "seconds tick while the widget is visible");

        _store.Update(clock.Id, w => w.ShowsSeconds = false);
        await Delay(300);
        window.UpdateLayout();
        var withoutSeconds = VisualTreeUtil.AllText(window.Face).ToList();
        Check(withoutSeconds.Any(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2}:\d{2}$")), "turning seconds off shows HH:mm");
        Check(!withoutSeconds.Any(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2}:\d{2}:\d{2}$")), "seconds text is removed when disabled");
        Check(VisualTreeUtil.FindAll<Border>(window.Face).Any(b => AutomationProperties.GetName(b) == "今天"), "calendar remains when seconds are off");

        _store.Update(clock.Id, w => w.Size = WidgetSize.Medium);
        await Delay(300);
        window.UpdateLayout();
        Check(Math.Abs(window.Face.ActualHeight - 184) < 1, "clock medium face is 184 tall");
        Check(VisualTreeUtil.FindAll<Canvas>(window.Face).Any(c => Math.Abs(c.Width - 110) < 0.1), "medium clock keeps the analogue dial");
        Check(VisualTreeUtil.FindAll<Border>(window.Face).All(b => AutomationProperties.GetName(b) != "今天"), "medium clock does not show the calendar");

        _store.Update(clock.Id, w => w.Size = WidgetSize.Small);
        await Delay(300);
        window.UpdateLayout();
        Check(Math.Abs(window.Face.ActualWidth - 184) < 1 && Math.Abs(window.Face.ActualHeight - 184) < 1, "small clock face is 184x184");
        Check(VisualTreeUtil.FindAll<Canvas>(window.Face).All(c => Math.Abs(c.Width - 110) > 0.1), "small clock omits the analogue dial");
        Check(VisualTreeUtil.AllText(window.Face).Any(t => System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{2}:\d{2}$")),
            "small clock shows digital time and date");
        Snapshot(window.Face, "widget-clock-small.png");

        _store.Update(clock.Id, w =>
        {
            w.Size = WidgetSize.Large;
            w.ShowsSeconds = true;
            w.Palette = Palette.Blue;
        });
        await Delay(320);
        window = _controller.Desktop.Windows[clock.Id];
        window.UpdateLayout();
        if (window.Face.Shell.Background is LinearGradientBrush blue)
        {
            var top = blue.GradientStops[0].Color;
            Check(top.R == 0xDA && top.G == 0xF5 && top.B == 0xFF, "clock blue palette matches DeskIsle");
        }
        else
        {
            Check(false, "clock blue palette gradient present");
        }

        _store.Update(clock.Id, w => w.Palette = Palette.Ink);
        await Delay(240);

        await Task.CompletedTask;
    }

    // ---- manager interactions --------------------------------------------

    private async Task CheckManagerControls(WidgetItem folder, WidgetItem clock)
    {
        var manager = _controller.ManagerWindow;
        if (manager == null)
        {
            Check(false, "manager window for controls");
            return;
        }

        manager.UpdateLayout();

        // palette swatch through the manager UI
        var mint = FindButton(manager, "配色-薄荷");
        Check(mint != null, "manager shows the six palette swatches");
        Click(mint);
        await Delay(280);
        manager.UpdateLayout();
        Check(_store.Find(folder.Id)!.Palette == Palette.Mint, "clicking the mint swatch updates the widget");
        _controller.Desktop.Windows.TryGetValue(folder.Id, out var folderWindow);
        Check(folderWindow != null && folderWindow.Face.Shell.Background is LinearGradientBrush live &&
              live.GradientStops[0].Color.R == 0xDF, "desktop widget follows palette changes live");
        Snapshot((FrameworkElement)manager.Content, "manager-mint.png");
        Click(FindButton(manager, "配色-月白"));
        await Delay(240);
        Check(_store.Find(folder.Id)!.Palette == Palette.Frost, "switching back to frost updates the widget");

        // size segmented control
        manager.UpdateLayout();
        Click(FindButton(manager, "尺寸-大"));
        await Delay(320);
        manager.UpdateLayout();
        Check(_store.Find(folder.Id)!.Size == WidgetSize.Large, "clicking 尺寸-大 in manager updates the widget");
        folderWindow = _controller.Desktop.Windows.GetValueOrDefault(folder.Id);
        Check(folderWindow != null && Math.Abs(folderWindow.Face.ActualHeight - 384) < 1, "desktop folder enlarged from manager");
        Click(FindButton(manager, "尺寸-中"));
        await Delay(320);
        manager.UpdateLayout();
        Check(_store.Find(folder.Id)!.Size == WidgetSize.Medium, "clicking 尺寸-中 shrinks the widget");

        // labels toggle
        var labelsToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "显示名称");
        Check(labelsToggle != null, "manager shows the label toggle for medium folders");
        if (labelsToggle != null)
        {
            labelsToggle.IsChecked = false;
            labelsToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            await Delay(260);
            manager.UpdateLayout();
            Check(_store.Find(folder.Id)!.ShowsLabels == false, "turning off 显示名称 updates the store");
            folderWindow = _controller.Desktop.Windows.GetValueOrDefault(folder.Id);
            Check(folderWindow != null && !VisualTreeUtil.AllText(folderWindow.Face).Contains(folder.Apps[0].Name),
                "app names disappear from the desktop folder");
        }

        manager.UpdateLayout();
        labelsToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "显示名称");
        if (labelsToggle != null)
        {
            labelsToggle.IsChecked = true;
            labelsToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            await Delay(260);
            manager.UpdateLayout();
        }

        Check(_store.Find(folder.Id)!.ShowsLabels == true, "turning 显示名称 back on restores labels");

        // visibility switch in heading
        var visibleToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "显示在桌面");
        Check(visibleToggle != null, "manager shows 显示在桌面 switch");
        if (visibleToggle != null)
        {
            visibleToggle.IsChecked = false;
            visibleToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            await Delay(300);
            Check(!_store.Find(folder.Id)!.Visible, "hiding via 显示在桌面 updates the widget");
            Check(!_controller.Desktop.Windows.ContainsKey(folder.Id), "hidden widget window is removed from the desktop");
            manager.UpdateLayout();
            visibleToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "显示在桌面");
            if (visibleToggle != null)
            {
                visibleToggle.IsChecked = true;
                visibleToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                await Delay(420);
            }

            Check(_store.Find(folder.Id)!.Visible, "showing again re-enables the widget");
            Check(_controller.Desktop.Windows.ContainsKey(folder.Id), "restored widget window is recreated");
        }

        // app order change via the store (same move the editor drag performs)
        var originalOrder = _store.Find(folder.Id)!.Apps.Select(a => a.Id).ToList();
        var sourceId = originalOrder[1];
        var destId = originalOrder[0];
        _store.Update(folder.Id, w => w.Move(sourceId, destId));
        await Delay(260);
        var reordered = _store.Find(folder.Id)!;
        Check(reordered.Apps[0].Id == sourceId, "reordering apps moves the dragged app to the destination");
        _store.Update(folder.Id, w => w.Move(sourceId, destId));
        await Delay(240);

        // Editor cells exist for each app and offer remove buttons.
        manager.UpdateLayout();
        var removeButtons = VisualTreeUtil.FindAll<Button>(manager)
            .Where(b => (AutomationProperties.GetName(b) ?? "").StartsWith("移除", StringComparison.Ordinal))
            .ToList();
        Check(removeButtons.Count == _store.Find(folder.Id)!.Apps.Count, "folder editor lists a removable cell per app");
    }

    // ---- modal dialogs ----------------------------------------------------

    private DispatcherTimer PollDialog(Action<Window> onDialog)
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) };
        var ticks = 0;
        timer.Tick += (_, _) =>
        {
            ticks++;
            var dialog = Application.Current.Windows.OfType<Window>().FirstOrDefault(w =>
                w.IsVisible && w.GetType() == typeof(Window) &&
                w is not ManagerWindow && w is not DesktopWindow && w is not FolderContentsWindow && w is not AppPickerWindow);
            if (dialog != null)
            {
                timer.Stop();
                try
                {
                    onDialog(dialog);
                }
                catch (Exception ex)
                {
                    Note("dialog automation failed: " + ex.Message);
                }

                return;
            }

            if (ticks > 150)
            {
                timer.Stop();
                Check(false, "dialog did not appear in time");
            }
        };
        timer.Start();
        return timer;
    }

    private async Task CheckCustomIconAndLoginItem(WidgetItem folder)
    {
        var manager = _controller.ManagerWindow;
        if (manager == null)
        {
            Check(false, "manager window for custom icon and login item");
            return;
        }

        manager.UpdateLayout();
        var iconBtn = FindButton(manager, "自定义图标");
        Check(iconBtn != null, "manager heading shows custom icon button");

        _store.SetIcon(folder.Id, WidgetIcon.Symbol("sparkles"));
        await Delay(200);
        Check(_store.Find(folder.Id)?.Icon?.Equals(WidgetIcon.Symbol("sparkles")) == true, "custom symbol icon updates widget");

        _store.SetIcon(folder.Id, WidgetIcon.Emoji("🌙"));
        await Delay(200);
        Check(_store.Find(folder.Id)?.Icon?.Equals(WidgetIcon.Emoji("🌙")) == true, "custom emoji icon updates widget");

        _store.SetIcon(folder.Id, null);
        await Delay(200);
        Check(_store.Find(folder.Id)?.Icon == null, "resetting custom icon restores default");

        manager.UpdateLayout();
        var loginToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "登录时启动桌屿");
        Check(loginToggle != null, "manager sidebar shows launch-at-login toggle");
        if (loginToggle != null)
        {
            Check(!_controller.LoginItem.Enabled, "launch-at-login starts disabled by default");
            loginToggle.IsChecked = true;
            loginToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            await Delay(200);
            Check(_controller.LoginItem.Enabled, "enabling launch-at-login updates simulated startup store");

            manager.UpdateLayout();
            loginToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "登录时启动桌屿");
            if (loginToggle != null)
            {
                loginToggle.IsChecked = false;
                loginToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                await Delay(200);
            }

            Check(!_controller.LoginItem.Enabled, "disabling launch-at-login clears simulated startup store");
        }
    }

    private async Task CheckDialogs(WidgetItem folder, WidgetItem clock)
    {
        var manager = _controller.ManagerWindow!;
        manager.UpdateLayout();

        // rename through the heading pencil / dialog
        PollDialog(dialog =>
        {
            var box = VisualTreeUtil.FindByAutomationName<TextBox>(dialog, "名称");
            Check(box != null, "rename dialog contains a name box");
            if (box != null)
            {
                box.Text = "常用应用";
            }

            Click(VisualTreeUtil.FindByAutomationName<Button>(dialog, "保存"));
        });
        _controller.RenameWidget(folder.Id);
        await Delay(260);
        Check(_store.Find(folder.Id)!.Title == "常用应用", "rename dialog updates the folder title");
        _controller.Desktop.Windows.TryGetValue(folder.Id, out var folderWindow);
        Check(folderWindow != null && SnapshotText(folderWindow.Face).Contains("常用应用"), "renamed title appears on the desktop widget");
        manager.UpdateLayout();
        Check(SnapshotText(manager).Contains("常用应用"), "renamed title appears in the manager");

        _store.Update(folder.Id, w => w.Title = "测试文件夹");
        await Delay(200);

        // clock rename via the same dialog
        PollDialog(dialog =>
        {
            var box = VisualTreeUtil.FindByAutomationName<TextBox>(dialog, "名称");
            if (box != null)
            {
                box.Text = "桌面时钟";
            }

            Click(VisualTreeUtil.FindByAutomationName<Button>(dialog, "保存"));
        });
        _controller.RenameWidget(clock.Id);
        await Delay(240);
        Check(_store.Find(clock.Id)!.Title == "桌面时钟", "clock can be renamed");
        _store.Update(clock.Id, w => w.Title = "时钟");
        await Delay(180);

        await Task.CompletedTask;
    }

    private async Task CheckDelete(WidgetItem clock)
    {
        var manager = _controller.ManagerWindow!;
        PollDialog(dialog =>
        {
            var texts = SnapshotText(dialog);
            Check(texts.Contains("只会删除这个小组件") && texts.Contains("Windows 上的应用会保留"), "delete dialog explains that apps stay installed");
            Click(VisualTreeUtil.FindByAutomationName<Button>(dialog, "删除"));
        });
        _controller.DeleteWidget(clock.Id);
        await Delay(320);
        Check(_store.Find(clock.Id) == null, "confirming delete removes the widget from the store");
        Check(!_controller.Desktop.Windows.ContainsKey(clock.Id), "deleting removes the desktop clock window");
        manager.UpdateLayout();
        Check(!SnapshotText(manager).Contains("时钟"), "deleted clock disappears from the manager");
        Check(SnapshotText(manager).Contains("测试文件夹"), "folder remains after deleting the clock");
    }

    // ---- application picker ------------------------------------------------

    private async Task CheckPicker(WidgetItem folder, WidgetItem clock)
    {
        var catalog = AppCatalog.Installed();
        var existing = new HashSet<string>(_store.Find(folder.Id)!.Apps.Select(a => a.Id), StringComparer.OrdinalIgnoreCase);
        var candidate = catalog.FirstOrDefault(a => !existing.Contains(a.Id) && !string.IsNullOrWhiteSpace(a.Name));
        Check(candidate != null, "there is a catalog app not yet in the folder");
        if (candidate == null)
        {
            return;
        }

        var manager = _controller.ManagerWindow!;
        manager.UpdateLayout();
        var addApps = FindButton(manager, "添加应用");
        Check(addApps != null, "manager folder editor has an 添加应用 button");
        if (addApps == null)
        {
            return;
        }

        var error = "";
        var rowFound = false;
        var step = 0;
        var ticks = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            var picker = _controller.CurrentPicker;
            if (ticks > 200)
            {
                error = "picker automation timed out";
                timer.Stop();
                picker?.Close();
                return;
            }

            if (picker == null || picker.CatalogLoading)
            {
                return;
            }

            if (step == 0)
            {
                timer.Stop();
                if (picker.ListHost.Children.Count < 5)
                {
                    var anyCatalogButtons = VisualTreeUtil.FindAll<Button>(picker.ListHost).Count;
                    if (anyCatalogButtons < 5)
                    {
                        error = $"catalog list looks too small ({anyCatalogButtons} rows)";
                    }
                }

                picker.SearchBox.Text = candidate.Name;
                step = 1;
                timer.Start();
                return;
            }

            if (step == 1)
            {
                picker.UpdateLayout();
                var row = VisualTreeUtil.FindByAutomationName<Button>(picker.ListHost, "选择-" + candidate.Name);
                if (row != null)
                {
                    rowFound = true;
                    row.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    step = 2;
                }

                return;
            }

            if (step == 2)
            {
                picker.UpdateLayout();
                if (picker.AddButton.IsEnabled)
                {
                    Note("picker button label: " + SnapshotText(picker.AddButton));
                    picker.AddButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                    step = 3;
                    timer.Stop();
                }
            }
        };

        timer.Start();
        Click(addApps);
        timer.Stop();

        await Delay(320);
        Check(error == "", $"picker automation completed without errors ({error})");
        Check(rowFound, "searching the picker finds the catalog app");
        var updated = _store.Find(folder.Id)!;
        Check(updated.Apps.Any(a => string.Equals(a.Id, candidate.Id, StringComparison.OrdinalIgnoreCase)),
            "confirming the picker adds the selected app to the folder");
        _controller.Desktop.Windows.TryGetValue(folder.Id, out var folderWindow);
        if (folderWindow != null)
        {
            Check(folderWindow.Face.VisibleApps.Count == 8, "desktop folder still shows the first page after adding an app");
        }
    }

    // ---- visibility / restored placement ----------------------------------

    private async Task CheckVisibilityAndLayout(WidgetItem folder, WidgetItem clock)
    {
        var clockNow = _store.Find(clock.Id);
        if (clockNow == null)
        {
            Check(false, "clock still exists for layout check");
            return;
        }

        _controller.Desktop.Windows.TryGetValue(clock.Id, out var clockWindow);
        var clockPlacement = clockNow.Placement;
        if (clockWindow == null || clockPlacement == null)
        {
            Check(false, "clock window and placement available for layout check");
            return;
        }

        // Force the folder to overlap the clock and hide it, then restore: it must be relocated.
        _store.Update(folder.Id, w =>
        {
            w.Size = WidgetSize.Large;
            w.Placement = new Placement(clockPlacement.Display, clockPlacement.X, clockPlacement.Y);
            w.Visible = false;
        });
        await Delay(300);
        Check(!_controller.Desktop.Windows.ContainsKey(folder.Id), "hidden folder window closed before restore");
        _store.Update(folder.Id, w => w.Visible = true);
        await Delay(420);
        Check(_controller.Desktop.Windows.TryGetValue(folder.Id, out var restored), "restored folder window exists");
        if (restored != null)
        {
            Check(!Placement.Overlaps(restored.FacePixels.ToRect(), clockWindow.FacePixels.ToRect()),
                "restored folder is repositioned to avoid the clock");
            Check(restored.FacePixels.Left >= clockWindow.Monitor!.Work.Left && restored.FacePixels.Right <= clockWindow.Monitor.Work.Right &&
                  restored.FacePixels.Top >= clockWindow.Monitor.Work.Top && restored.FacePixels.Bottom <= clockWindow.Monitor.Work.Bottom,
                "restored folder stays inside the monitor work area");
        }

        _store.Update(folder.Id, w =>
        {
            w.Size = WidgetSize.Medium;
            w.Palette = Palette.Frost;
            w.Title = "测试文件夹";
            w.ShowsLabels = true;
            w.ShowsSeconds = false;
        });
        await Delay(260);

        _store.ToggleLock();
        await Delay(180);
        Check(_store.Library.Locked, "lock toggles to locked");
        var manager = _controller.ManagerWindow!;
        manager.UpdateLayout();
        var lockToggle = VisualTreeUtil.FindAll<ToggleSwitch>(manager).FirstOrDefault(t => AutomationProperties.GetName(t) == "锁定所有组件位置");
        Check(lockToggle != null && lockToggle.IsChecked == true, "manager lock switch reflects the locked state");
        _controller.Desktop.Windows.TryGetValue(folder.Id, out var lw);
        Check(lw != null && SnapshotText(lw.Face).Length > 0, "locked widget still rendered");
        if (lw != null)
        {
            // Clicking the title while locked must not open a popover or move the window.
            lw.Face.UpdateLayout();
            var before = GetRect(lw.Handle);
            var title = lw.Face.TitleArea;
            var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
            title.RaiseEvent(args);
            await Delay(120);
            var after = GetRect(lw.Handle);
            Check(before.Left == after.Left && before.Top == after.Top, "locked widget does not move");
        }

        _store.ToggleLock();
        await Delay(180);
        Check(!_store.Library.Locked, "lock toggles back to unlocked");
    }

    // ---- persistence ------------------------------------------------------

    private async Task CheckPersistence(WidgetItem folder)
    {
        _store.Save();
        Check(_store.SaveError == null, "saving reports no error");
        Check(File.Exists(_configPath), "widgets.json exists on disk");
        string json = "";
        try
        {
            json = File.ReadAllText(_configPath, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            Note("reading config failed: " + ex.Message);
        }

        Check(json.Contains("\"title\": \"测试文件夹\"") && json.Contains("\"kind\": \"folder\""), "configuration JSON stores titles and kinds");
        Check(json.Contains("\"placement\"") && json.Contains("\"display\""), "configuration JSON stores monitor placement");
        Check(json.Contains("\"apps\"") && json.Contains("\"path\""), "configuration JSON stores app shortcuts");

        var reloaded = new WidgetStore(_configPath, () => new Library());
        var restoredFolder = reloaded.Find(folder.Id);
        Check(restoredFolder != null, "widget survives a cold reload from disk");
        if (restoredFolder != null)
        {
            Check(restoredFolder.Kind == WidgetKind.Folder && restoredFolder.Size == WidgetSize.Medium &&
                  restoredFolder.Palette == Palette.Frost && restoredFolder.Title == "测试文件夹",
                "reloaded folder keeps its size, palette and title");
            Check(restoredFolder.Apps.Count == _store.Find(folder.Id)!.Apps.Count && restoredFolder.Apps.Count >= 12,
                $"reloaded folder keeps its apps ({restoredFolder.Apps.Count})");
            Check(restoredFolder.Placement != null && restoredFolder.Placement.Display == _store.Find(folder.Id)!.Placement!.Display,
                "reloaded folder keeps its monitor");
        }

        reloaded.Dispose();
        await Delay(50);
    }

    // ---- snapshots --------------------------------------------------------

    private async Task CheckSnapshots()
    {
        var manager = _controller.ManagerWindow!;
        manager.UpdateLayout();
        var root = (FrameworkElement)manager.Content;
        Snapshot(root, "manager-final.png");
        var files = new[]
        {
            "widget-folder-medium.png", "widget-folder-large.png", "widget-folder-mint.png", "widget-folder-small.png",
            "widget-folder-page2.png", "widget-clock-large.png", "manager-folder.png", "manager-mint.png", "manager-final.png", "folder-contents.png"
        };
        var missing = files.Where(f => !File.Exists(IOPath.Combine(_outDir, f))).ToList();
        Check(missing.Count == 0, "all expected snapshots were written" + (missing.Count > 0 ? " (missing " + string.Join(",", missing) + ")" : ""));
        Note("snapshots captured via RenderTargetBitmap- the self-rendered PNGs can be opened in any image viewer.");
        await Task.CompletedTask;
    }

    private string? Snapshot(FrameworkElement element, string fileName, double scale = 2.0)
    {
        try
        {
            element.UpdateLayout();
            var width = (int)Math.Ceiling(element.ActualWidth * scale);
            var height = (int)Math.Ceiling(element.ActualHeight * scale);
            if (width <= 0 || height <= 0)
            {
                Note($"snapshot {fileName} skipped (zero size)");
                return null;
            }

            var bitmap = new RenderTargetBitmap(width, height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(element);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            var path = IOPath.Combine(_outDir, fileName);
            using (var stream = File.Create(path))
            {
                encoder.Save(stream);
            }

            var ratio = OpaqueRatio(bitmap);
            var length = new FileInfo(path).Length;
            Note($"snapshot {fileName}: {width}x{height}, {length} bytes, opaque={ratio:0.00}");
            if (ratio < 0.5 && fileName != "widget-folder-small.png")
            {
                Check(false, $"snapshot {fileName} is mostly transparent (opaque {ratio:0.00})");
            }

            return path;
        }
        catch (Exception ex)
        {
            Check(false, $"snapshot {fileName} failed: {ex.Message}");
            return null;
        }
    }

    private static double OpaqueRatio(BitmapSource source)
    {
        var width = source.PixelWidth;
        var height = source.PixelHeight;
        var stride = width * 4;
        var pixels = new byte[stride * height];
        source.CopyPixels(pixels, stride, 0);
        long opaque = 0;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] > 32)
            {
                opaque++;
            }
        }

        return opaque / (double)(width * height);
    }
}
