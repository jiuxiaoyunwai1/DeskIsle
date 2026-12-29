using System.Windows.Automation;

namespace DeskIsleWin;

public interface IWidgetDragHost
{
    void TitleMouseDown(MouseButtonEventArgs e, UIElement titleArea);
    void TitleMouseMove(MouseEventArgs e, UIElement titleArea);
    void TitleMouseUp(MouseButtonEventArgs e, UIElement titleArea);
}

/// <summary>
/// The visible face of a widget: header + folder grid / clock. Used both on the
/// desktop and in the manager preview. Use <see cref="Refresh"/> after store changes.
/// </summary>
public sealed class WidgetFace : UserControl
{
    private readonly WidgetStore _store;
    private readonly Guid _id;
    private readonly bool _desktop;
    private readonly AppController _app;
    private readonly IWidgetDragHost? _dragHost;

    private Border _shell = null!;
    private int _page;
    private WidgetSize? _lastSize;
    private ClockFaceView? _clock;
    private bool _targeted;
    private Brush _normalBorderBrush = Brushes.White;

    public FrameworkElement TitleArea { get; private set; } = null!;
    public Guid WidgetId => _id;
    public Border Shell => _shell;
    public string WidgetTitle { get; private set; } = "";
    public int PageIndex => _page;
    public List<AppShortcut> VisibleApps { get; private set; } = new();

    public WidgetFace(WidgetStore store, Guid id, bool desktop, AppController app, IWidgetDragHost? dragHost = null)
    {
        _store = store;
        _id = id;
        _desktop = desktop;
        _app = app;
        _dragHost = dragHost;

        Focusable = false;
        SnapsToDevicePixels = true;
        AllowDrop = true;
        DragEnter += OnDragEnter;
        DragOver += OnDragOver;
        DragLeave += OnDragLeave;
        Drop += OnDrop;
        Refresh();
    }

    /// <summary>Stops timers when the face is permanently discarded.</summary>
    public void Cleanup()
    {
        _clock?.StopTimer();
        _clock = null;
    }

    public void Refresh()
    {
        var item = _store.Find(_id);
        if (item == null)
        {
            return;
        }

        if (_lastSize.HasValue && _lastSize.Value != item.Size)
        {
            _page = 0;
        }

        _page = Math.Min(Math.Max(_page, 0), item.PageCount - 1);
        _lastSize = item.Size;
        WidgetTitle = item.Title;
        VisibleApps = new List<AppShortcut>();
        _clock?.StopTimer();
        _clock = null;

        var fg = Theme.Foreground(item.Palette);
        var fgBrush = Theme.Brush(fg);
        var accent = Theme.Accent(item.Palette);
        var accentBrush = Theme.Brush(accent);

        Width = item.Size.Width();
        Height = item.Size.Height();

        _normalBorderBrush = Theme.Brush(Colors.White, item.Palette == Palette.Ink ? 0.2 : 0.58);
        _shell = new Border
        {
            CornerRadius = new CornerRadius(24),
            BorderThickness = new Thickness(_targeted ? 3 : 1),
            BorderBrush = _targeted ? Theme.Brush(Theme.AppBlue) : _normalBorderBrush,
            Background = Theme.FaceBrush(item.Palette, _desktop ? 0.80 : 0.88),
            Effect = _desktop
                ? new DropShadowEffect { Color = Theme.Hex(0x0B2458), BlurRadius = 24, ShadowDepth = 7, Direction = 270, Opacity = 0.34, RenderingBias = RenderingBias.Quality }
                : new DropShadowEffect { Color = Colors.Black, BlurRadius = 13, ShadowDepth = 7, Direction = 270, Opacity = 0.18, RenderingBias = RenderingBias.Quality },
            ContextMenu = BuildActionsMenu(item)
        };

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        root.Children.Add(BuildHeader(item, fg, accent, fgBrush, accentBrush));
        var content = BuildContent(item, fg, fgBrush, accentBrush);
        Grid.SetRow(content, 1);
        root.Children.Add(content);

        _shell.Child = root;
        Content = _shell;
    }

    // ---- header -----------------------------------------------------------

    private FrameworkElement BuildHeader(WidgetItem item, Color fg, Color accent, Brush fgBrush, Brush accentBrush)
    {
        var header = new Grid
        {
            Height = 23,
            Margin = new Thickness(15, 8, 15, 0)
        };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleArea = new Grid
        {
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        titleArea.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        titleArea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var kindIcon = item.Kind == WidgetKind.Folder ? Icons.Folder(accentBrush, 15) : Icons.Clock(accentBrush, 15);
        kindIcon.Margin = new Thickness(0, 0, 6, 0);
        kindIcon.VerticalAlignment = VerticalAlignment.Center;
        titleArea.Children.Add(kindIcon);

        var title = new TextBlock
        {
            Text = item.Title,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.UiFont,
            Foreground = fgBrush,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap
        };
        Grid.SetColumn(title, 1);
        titleArea.Children.Add(title);

        var locked = _store.Library.Locked;
        titleArea.ToolTip = _desktop && !locked ? "拖动标题移动组件" : item.Title;
        var isFolder = item.Kind == WidgetKind.Folder;
        titleArea.Cursor = _dragHost != null && !locked ? Cursors.SizeAll : isFolder ? Cursors.Hand : Cursors.Arrow;

        if (_dragHost != null)
        {
            titleArea.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    _dragHost.TitleMouseDown(e, titleArea);
                    e.Handled = true;
                }
            };
            titleArea.MouseMove += (_, e) => _dragHost.TitleMouseMove(e, titleArea);
            titleArea.MouseLeftButtonUp += (_, e) =>
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    _dragHost.TitleMouseUp(e, titleArea);
                    e.Handled = true;
                }
            };
        }
        else if (isFolder)
        {
            titleArea.MouseLeftButtonUp += (_, e) =>
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    OpenFolder();
                }
            };
        }

        AutomationProperties.SetName(titleArea, item.Title);
        header.Children.Add(titleArea);
        TitleArea = titleArea;

        var trailing = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        if (isFolder && item.Size != WidgetSize.Small && item.PageCount > 1)
        {
            trailing.Children.Add(PageButton(fg, fgBrush, false, item));
            var pageLabel = new TextBlock
            {
                Text = $"{_page + 1} / {item.PageCount}",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Theme.UiFont,
                Foreground = fgBrush,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0)
            };
            Typography.SetNumeralAlignment(pageLabel, FontNumeralAlignment.Tabular);
            AutomationProperties.SetName(pageLabel, "页码");
            trailing.Children.Add(pageLabel);
            trailing.Children.Add(PageButton(fg, fgBrush, true, item));
        }

        var more = new Button
        {
            Content = Icons.More(Theme.Brush(fg, 0.75), 15),
            Width = 21,
            Height = 21,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            ToolTip = "组件选项",
            Margin = new Thickness(6, 0, 0, 0)
        };
        AutomationProperties.SetName(more, "组件选项");
        more.Click += (_, _) => OpenActionsMenu(more, item);
        trailing.Children.Add(more);

        Grid.SetColumn(trailing, 2);
        header.Children.Add(trailing);
        return header;
    }

    private Button PageButton(Color fg, Brush fgBrush, bool forward, WidgetItem item)
    {
        var content = new Grid { Width = 21, Height = 21 };
        content.Children.Add(new Ellipse { Width = 21, Height = 21, Fill = Theme.Brush(fg, 0.08) });
        content.Children.Add(forward ? Icons.ChevronRight(fgBrush, 11) : Icons.ChevronLeft(fgBrush, 11));

        var button = new Button
        {
            Content = content,
            Width = 21,
            Height = 21,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            ToolTip = forward ? "下一页" : "上一页"
        };
        AutomationProperties.SetName(button, forward ? "下一页" : "上一页");
        button.Click += (_, _) =>
        {
            var latest = _store.Find(_id);
            if (latest == null || latest.PageCount <= 1)
            {
                return;
            }

            _page = (_page + (forward ? 1 : -1) + latest.PageCount) % latest.PageCount;
            Refresh();
        };
        return button;
    }

    private void OpenActionsMenu(UIElement target, WidgetItem item)
    {
        var menu = BuildActionsMenu(item);
        menu.PlacementTarget = target;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    private ContextMenu BuildActionsMenu(WidgetItem item)
    {
        var menu = new ContextMenu();
        if (item.Kind == WidgetKind.Folder)
        {
            AddMenuItem(menu, "添加应用…", () => _app.ShowManager(item.Id, true));
            if (item.Apps.Count > 0)
            {
                AddMenuItem(menu, "展开文件夹", OpenFolder);
            }
        }

        if (_desktop)
        {
            AddMenuItem(menu, "编辑组件…", () => _app.ShowManager(item.Id, false));
        }

        var sizeItem = new MenuItem { Header = "尺寸" };
        foreach (var size in Enum.GetValues<WidgetSize>())
        {
            var sizeOption = size;
            var option = new MenuItem
            {
                Header = size.DisplayName(),
                IsCheckable = true,
                IsChecked = item.Size == size,
                StaysOpenOnClick = false
            };
            option.Click += (_, _) => _store.Update(_id, w => w.Size = sizeOption);
            sizeItem.Items.Add(option);
        }

        menu.Items.Add(sizeItem);
        menu.Items.Add(new Separator());
        var locked = _store.Library.Locked;
        AddMenuItem(menu, locked ? "解锁所有组件位置" : "锁定所有组件位置", () => _store.ToggleLock());
        AddMenuItem(menu, item.Visible ? "从桌面隐藏" : "显示在桌面", () => _store.Update(_id, w => w.Visible = !w.Visible));
        return menu;
    }

    private static MenuItem AddMenuItem(ItemsControl menu, string header, Action click)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => click();
        menu.Items.Add(item);
        return item;
    }

    // ---- content ----------------------------------------------------------

    private FrameworkElement BuildContent(WidgetItem item, Color fg, Brush fgBrush, Brush accentBrush)
    {
        if (item.Kind == WidgetKind.Clock)
        {
            _clock = new ClockFaceView(item)
            {
                Margin = new Thickness(item.Size == WidgetSize.Small ? 9 : 23, 0, item.Size == WidgetSize.Small ? 9 : 23, 13)
            };
            return _clock;
        }

        if (item.Apps.Count == 0)
        {
            return BuildEmptyFolder(accentBrush, Theme.Brush(Theme.Accent(item.Palette)));
        }

        if (item.Size == WidgetSize.Small)
        {
            return BuildSmallFolder(item, fg, fgBrush);
        }

        return BuildAppGrid(item, fg, fgBrush);
    }

    private FrameworkElement BuildEmptyFolder(Brush accentBrush, Brush accentTextBrush)
    {
        var stack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 16)
        };
        var circle = new Grid { Width = 34, Height = 34, HorizontalAlignment = HorizontalAlignment.Center };
        circle.Children.Add(new Ellipse { Width = 32, Height = 32, Fill = accentBrush });
        circle.Children.Add(Icons.Plus(Theme.Brush(Colors.White), 17));
        stack.Children.Add(circle);
        stack.Children.Add(new TextBlock
        {
            Text = "添加应用",
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.UiFont,
            Foreground = accentTextBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 5, 0, 0)
        });

        var button = new Button
        {
            Content = stack,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            ToolTip = "添加应用"
        };
        AutomationProperties.SetName(button, "添加应用");
        button.Click += (_, _) => _app.ShowManager(_id, true);
        return button;
    }

    private FrameworkElement BuildSmallFolder(WidgetItem item, Color fg, Brush fgBrush)
    {
        var cells = item.Apps.Take(9).ToList();
        var grid = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 9)
        };
        for (var c = 0; c < 3; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
        }

        for (var r = 0; r < 3; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) });
        }

        for (var i = 0; i < cells.Count; i++)
        {
            FrameworkElement element;
            if (i == cells.Count - 1 && item.Apps.Count > 9)
            {
                var more = new Border
                {
                    Width = 36,
                    Height = 36,
                    CornerRadius = new CornerRadius(10),
                    Background = Theme.Brush(Colors.White, 0.36),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = "+" + (item.Apps.Count - 8),
                        FontSize = 13,
                        FontWeight = FontWeights.SemiBold,
                        FontFamily = Theme.UiFont,
                        Foreground = fgBrush,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                element = more;
            }
            else
            {
                element = BuildAppIcon(cells[i], 43);
            }

            Grid.SetColumn(element, i % 3);
            Grid.SetRow(element, i / 3);
            grid.Children.Add(element);
        }

        var button = new Button
        {
            Content = grid,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            ToolTip = $"展开{item.Title}"
        };
        AutomationProperties.SetName(button, $"展开{item.Title}");
        button.Click += (_, _) => OpenFolder();
        return button;
    }

    private FrameworkElement BuildAppGrid(WidgetItem item, Color fg, Brush fgBrush)
    {
        var pageApps = item.Page(_page);
        VisibleApps = pageApps;
        var rows = item.Size.Capacity() / 4;
        var grid = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(10, 0, 10, 9)
        };
        for (var c = 0; c < 4; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var r = 0; r < rows; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        }

        var tileWidth = (item.Size.Width() - 20.0) / 4.0;
        var iconSide = (item.Size == WidgetSize.Large ? 56.0 : 48.0) + (item.ShowsLabels ? 0 : 6);
        for (var i = 0; i < pageApps.Count; i++)
        {
            var app = pageApps[i];
            var tile = BuildAppTile(app, item, iconSide, fgBrush, tileWidth);
            Grid.SetColumn(tile, i % 4);
            Grid.SetRow(tile, i / 4);
            grid.Children.Add(tile);
        }

        return grid;
    }

    private FrameworkElement BuildAppTile(AppShortcut app, WidgetItem item, double iconSide, Brush fgBrush, double tileWidth)
    {
        var icon = BuildAppIcon(app, iconSide);
        icon.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = new ScaleTransform(1, 1);
        icon.RenderTransform = scale;

        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        stack.Children.Add(icon);
        if (item.ShowsLabels)
        {
            stack.Width = Math.Max(20, tileWidth - 4);
            stack.Children.Add(new TextBlock
            {
                Text = app.Name,
                FontSize = 11.5,
                FontWeight = FontWeights.Medium,
                FontFamily = Theme.UiFont,
                Foreground = fgBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap,
                Margin = new Thickness(2, 0, 2, 0)
            });
        }

        var hover = new Border
        {
            CornerRadius = new CornerRadius(12),
            Background = Brushes.Transparent,
            Child = stack,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        var button = new Button
        {
            Content = hover,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            ToolTip = $"打开{app.Name}",
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            ContextMenu = BuildTileMenu(app)
        };
        AutomationProperties.SetName(button, $"打开{app.Name}");
        button.Click += (_, _) => _app.Launch(app);

        hover.MouseEnter += (_, _) =>
        {
            hover.Background = Theme.Brush(Colors.White, 0.24);
            AnimateScale(scale, 1.07);
        };
        hover.MouseLeave += (_, _) =>
        {
            hover.Background = Brushes.Transparent;
            AnimateScale(scale, 1.0);
        };
        return button;
    }

    private ContextMenu BuildTileMenu(AppShortcut app)
    {
        var menu = new ContextMenu();
        AddMenuItem(menu, $"打开{app.Name}", () => _app.Launch(app));
        AddMenuItem(menu, "在资源管理器中显示", () => AppCatalog.ShowInExplorer(app));
        menu.Items.Add(new Separator());
        AddMenuItem(menu, "从文件夹移除", () => _store.Update(_id, w => w.Apps.RemoveAll(a => string.Equals(a.Id, app.Id, StringComparison.OrdinalIgnoreCase))));
        return menu;
    }

    private FrameworkElement BuildAppIcon(AppShortcut app, double side)
    {
        var source = AppCatalog.IconFor(app);
        if (source != null)
        {
            var image = new Image
            {
                Source = source,
                Width = side,
                Height = side,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            return image;
        }

        var initial = string.IsNullOrWhiteSpace(app.Name) ? "?" : app.Name.Substring(0, 1).ToUpperInvariant();
        return new Border
        {
            Width = side,
            Height = side,
            CornerRadius = new CornerRadius(side * 0.22),
            Background = Theme.Brush(Theme.AppBlue, 0.16),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = initial,
                FontSize = side * 0.42,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(Theme.AppBlue),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    private static void AnimateScale(ScaleTransform scale, double target)
    {
        var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(130))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private void OpenFolder()
    {
        var item = _store.Find(_id);
        if (item == null || item.Kind != WidgetKind.Folder)
        {
            return;
        }

        if (item.Apps.Count == 0)
        {
            _app.ShowManager(item.Id, true);
            return;
        }

        _app.OpenFolderContents(this, _desktop);
    }

    // ---- drag and drop of shortcut files onto the folder ------------------

    private void OnDragEnter(object sender, DragEventArgs e)
    {
        var item = _store.Find(_id);
        if (item != null && item.Kind == WidgetKind.Folder && e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            _targeted = true;
            UpdateTargetedVisual();
            e.Effects = DragDropEffects.Copy;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }

        e.Handled = true;
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        var item = _store.Find(_id);
        e.Effects = item != null && item.Kind == WidgetKind.Folder && e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDragLeave(object sender, DragEventArgs e)
    {
        if (_targeted)
        {
            _targeted = false;
            UpdateTargetedVisual();
        }
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        _targeted = false;
        UpdateTargetedVisual();
        e.Handled = true;

        var item = _store.Find(_id);
        if (item == null || item.Kind != WidgetKind.Folder)
        {
            return;
        }

        var incoming = ExtractDroppedApps(e.Data);
        if (incoming.Count > 0)
        {
            _store.Update(_id, w => w.Add(incoming));
        }
        else
        {
            _app.ShowMessage("没有可添加的应用", "请从资源管理器的“开始菜单”或文件夹中拖入 .lnk 或 .exe 文件。");
        }
    }

    private static List<AppShortcut> ExtractDroppedApps(IDataObject data)
    {
        var result = new List<AppShortcut>();
        try
        {
            if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] files)
            {
                foreach (var file in files)
                {
                    var shortcut = AppCatalog.CreateShortcut(file);
                    if (shortcut != null)
                    {
                        result.Add(shortcut);
                    }
                }
            }
        }
        catch
        {
            // Ignore malformed drag payloads.
        }

        return result;
    }

    private void UpdateTargetedVisual()
    {
        if (_shell == null)
        {
            return;
        }

        _shell.BorderThickness = new Thickness(_targeted ? 3 : 1);
        _shell.BorderBrush = _targeted ? Theme.Brush(Theme.AppBlue) : _normalBorderBrush;
    }
}
