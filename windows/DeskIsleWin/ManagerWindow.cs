using System.Windows.Automation;

namespace DeskIsleWin;

/// <summary>The manager window: 918×644, sidebar with widgets and detail pane per widget.</summary>
public sealed class ManagerWindow : Window
{
    private const string AppDragFormat = "DeskIsle.AppId";

    private readonly WidgetStore _store;
    private readonly AppController _app;
    private readonly Border _sidebarHost;
    private readonly Border _detailHost;

    private ScrollViewer? _scroll;
    private Guid? _selectedId;
    private Guid? _renderedId;

    public WidgetFace? PreviewFace { get; private set; }
    public Guid? SelectedId => _selectedId;
    public ScrollViewer? DetailScroll => _scroll;

    public ManagerWindow(WidgetStore store, AppController app)
    {
        _store = store;
        _app = app;

        Title = "桌屿 · 小组件管理";
        Width = 918;
        Height = 644;
        MinWidth = 840;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Theme.Brush(Theme.DetailBackground);
        FontFamily = Theme.UiFont;
        Icon = Assets.WindowIcon;
        ResizeMode = ResizeMode.CanResize;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(206) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        _sidebarHost = new Border { Background = Theme.Brush(Theme.SidebarBackground) };
        root.Children.Add(_sidebarHost);

        var separator = new Border { Background = Theme.Brush(Theme.Hairline) };
        Grid.SetColumn(separator, 1);
        root.Children.Add(separator);

        _detailHost = new Border { Background = Theme.Brush(Theme.DetailBackground) };
        Grid.SetColumn(_detailHost, 2);
        root.Children.Add(_detailHost);

        Content = root;

        Closed += (_, _) => _app.NotifyManagerClosed(this);
        Loaded += (_, _) => Refresh();
        _selectedId = _store.Library.Widgets.FirstOrDefault()?.Id;
    }

    public void Select(Guid id)
    {
        var target = _store.Find(id);
        if (target == null)
        {
            return;
        }

        _selectedId = id;
        Refresh();
    }

    public void Refresh()
    {
        var library = _store.Library;
        if (_selectedId == null || library.Widgets.All(w => w.Id != _selectedId))
        {
            _selectedId = library.Widgets.FirstOrDefault()?.Id;
        }

        _sidebarHost.Child = BuildSidebar(library);
        BuildDetail(library);
    }

    // ---- sidebar ----------------------------------------------------------

    private FrameworkElement BuildSidebar(Library library)
    {
        var panel = new Grid { Margin = new Thickness(15, 0, 15, 0) };
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // brand
        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(2, 22, 0, 20)
        };
        var logo = new Image
        {
            Source = Assets.AppIcon,
            Width = 44,
            Height = 44,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center
        };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
        header.Children.Add(logo);
        header.Children.Add(new TextBlock
        {
            Text = "桌屿",
            FontSize = 21,
            FontWeight = FontWeights.Bold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 2)
        });
        panel.Children.Add(header);

        // add-widget button
        var addLabel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        addLabel.Children.Add(Icons.Plus(Brushes.White, 14));
        var addText = new TextBlock
        {
            Text = "添加小组件",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.UiFont,
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        addLabel.Children.Add(addText);

        var addButton = new Button
        {
            Content = new Border
            {
                Height = 35,
                CornerRadius = new CornerRadius(9),
                Background = Theme.BlueButtonBrush(),
                Child = addLabel
            },
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Height = 35,
            Padding = new Thickness(0),
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            ToolTip = "添加小组件"
        };
        AutomationProperties.SetName(addButton, "添加小组件");
        addButton.Click += (_, _) =>
        {
            var menu = new ContextMenu();
            var folderOption = Ui.MenuItem("桌面文件夹", () => _app.CreateWidget(WidgetKind.Folder));
            folderOption.Icon = Icons.Folder(Theme.Brush(Theme.InkForeground), 14);
            var clockOption = Ui.MenuItem("时钟与日期", () => _app.CreateWidget(WidgetKind.Clock));
            clockOption.Icon = Icons.Clock(Theme.Brush(Theme.InkForeground), 14);
            menu.Items.Add(folderOption);
            menu.Items.Add(clockOption);
            Ui.OpenContextMenu(menu, addButton);
        };
        Grid.SetRow(addButton, 1);
        panel.Children.Add(addButton);

        // label
        var listLabel = new TextBlock
        {
            Text = "我的组件",
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.SecondaryText),
            Margin = new Thickness(9, 28, 0, 9)
        };
        Grid.SetRow(listLabel, 2);
        panel.Children.Add(listLabel);

        // widget list
        var listStack = new StackPanel { Orientation = Orientation.Vertical };
        foreach (var item in library.Widgets)
        {
            listStack.Children.Add(BuildSidebarRow(item));
        }

        var listScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = listStack,
            Focusable = false
        };
        Grid.SetRow(listScroll, 3);
        panel.Children.Add(listScroll);

        // footer: lock
        var footer = new StackPanel { Margin = new Thickness(0, 0, 0, 23) };
        footer.Children.Add(new Border
        {
            Height = 1,
            Background = Theme.Brush(Theme.Hairline),
            Margin = new Thickness(0, 0, 0, 17),
            SnapsToDevicePixels = true
        });

        var lockRow = new Grid { Margin = new Thickness(7, 0, 7, 0), ToolTip = "锁定后，所有桌面组件都无法被拖动" };
        lockRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(19) });
        lockRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        lockRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        lockRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var lockIcon = Icons.Lock(Theme.Brush(Theme.InkForeground, 0.85), 15, library.Locked);
        lockRow.Children.Add(lockIcon);
        var lockText = new TextBlock
        {
            Text = "锁定位置",
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        Grid.SetColumn(lockText, 1);
        lockRow.Children.Add(lockText);

        var lockToggle = new ToggleSwitch
        {
            IsChecked = library.Locked,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(lockToggle, "锁定所有组件位置");
        lockToggle.Click += (_, _) => _store.ToggleLock();
        Grid.SetColumn(lockToggle, 3);
        lockRow.Children.Add(lockToggle);

        footer.Children.Add(lockRow);

        var loginRow = new Grid { Margin = new Thickness(7, 14, 7, 0), ToolTip = "登录 Windows 后自动显示桌面组件，管理窗口保持关闭" };
        loginRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(19) });
        loginRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        loginRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        loginRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var loginIcon = Icons.Power(Theme.Brush(Theme.InkForeground, 0.85), 15);
        loginRow.Children.Add(loginIcon);
        var loginText = new TextBlock
        {
            Text = "登录时启动",
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(6, 0, 0, 0)
        };
        Grid.SetColumn(loginText, 1);
        loginRow.Children.Add(loginText);

        var loginToggle = new ToggleSwitch
        {
            IsChecked = _app.LoginItem.Enabled,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(loginToggle, "登录时启动桌屿");
        loginToggle.Click += (_, _) => _app.LoginItem.SetEnabled(loginToggle.IsChecked == true);
        Grid.SetColumn(loginToggle, 3);
        loginRow.Children.Add(loginToggle);

        footer.Children.Add(loginRow);

        if (!string.IsNullOrEmpty(_app.LoginItem.LastError))
        {
            footer.Children.Add(new TextBlock
            {
                Text = _app.LoginItem.LastError,
                FontSize = 11,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(0xD93025),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(7, 6, 7, 0)
            });
        }

        Grid.SetRow(footer, 4);
        panel.Children.Add(footer);

        return panel;
    }

    private FrameworkElement BuildSidebarRow(WidgetItem item)
    {
        var selected = _selectedId == item.Id;
        var iconBrush = Theme.Brush(selected ? Theme.AppBlue : Theme.SecondaryText, 1.0);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = Icons.WidgetGlyph(_store, item, iconBrush, 15);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        icon.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(icon);

        var title = new TextBlock
        {
            Text = item.Title,
            FontSize = 13,
            FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(9, 0, 0, 0)
        };
        Grid.SetColumn(title, 1);
        grid.Children.Add(title);

        if (!item.Visible)
        {
            var eye = Icons.EyeOff(Theme.Brush(Theme.SecondaryText), 12);
            Grid.SetColumn(eye, 2);
            grid.Children.Add(eye);
        }

        var background = new Border
        {
            Height = 36,
            CornerRadius = new CornerRadius(8),
            Background = selected ? Theme.Brush(Theme.AppBlue, 0.13) : Brushes.Transparent,
            Padding = new Thickness(10, 0, 8, 0),
            Child = grid
        };

        var button = Ui.FlatButton(background, () => Select(item.Id));
        button.Margin = new Thickness(0, 0, 0, 5);
        button.ToolTip = item.Title;
        button.ContextMenu = BuildItemMenu(item);
        AutomationProperties.SetName(button, "组件-" + item.Title);
        return button;
    }

    private ContextMenu BuildItemMenu(WidgetItem item)
    {
        var menu = new ContextMenu();
        menu.Items.Add(Ui.MenuItem("自定义图标…", () => _app.PickWidgetIcon(item.Id)));
        menu.Items.Add(Ui.MenuItem("重命名…", () => _app.RenameWidget(item.Id)));
        menu.Items.Add(Ui.MenuItem("重置桌面位置", () => _store.Update(item.Id, w =>
        {
            w.Placement = null;
            w.Visible = true;
        })));
        menu.Items.Add(new Separator());
        menu.Items.Add(Ui.MenuItem("删除组件…", () => _app.DeleteWidget(item.Id)));
        return menu;
    }

    // ---- detail pane ------------------------------------------------------

    private void BuildDetail(Library library)
    {
        var offset = _scroll?.VerticalOffset ?? 0;
        var item = _selectedId == null ? null : library.Widgets.FirstOrDefault(w => w.Id == _selectedId);
        if (item == null)
        {
            _detailHost.Child = BuildEmptyState();
            PreviewFace = null;
            _scroll = null;
            _renderedId = null;
            return;
        }

        var preserveOffset = _renderedId == item.Id && offset > 0.5;
        _renderedId = item.Id;

        var detail = new Grid();
        detail.RowDefinitions.Add(new RowDefinition { Height = new GridLength(79) });
        detail.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        detail.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        detail.Children.Add(BuildHeading(item));

        var stack = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Margin = new Thickness(28, 0, 28, 24)
        };
        stack.Children.Add(BuildScene(item));
        stack.Children.Add(BuildAppearance(item));
        stack.Children.Add(new Border
        {
            Height = 1,
            Background = Theme.Brush(Theme.Hairline),
            SnapsToDevicePixels = true
        });
        if (item.Kind == WidgetKind.Folder)
        {
            stack.Children.Add(BuildFolderEditor(item));
        }
        else
        {
            stack.Children.Add(BuildClockSettings(item));
        }

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = stack,
            Focusable = false
        };
        _scroll = scroll;
        Grid.SetRow(scroll, 1);
        detail.Children.Add(scroll);

        if (!string.IsNullOrEmpty(_store.SaveError))
        {
            var error = new TextBlock
            {
                Text = _store.SaveError,
                FontSize = 11,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(0xD93025),
                Margin = new Thickness(28, 0, 28, 8),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetRow(error, 2);
            detail.Children.Add(error);
        }

        _detailHost.Child = detail;

        if (preserveOffset)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _scroll?.ScrollToVerticalOffset(offset);
            }), DispatcherPriority.Loaded);
        }
    }

    private FrameworkElement BuildEmptyState()
    {
        var stack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var icon = Icons.Tiles(Theme.Brush(Theme.SecondaryText, 0.55), 52);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(icon);
        stack.Children.Add(new TextBlock
        {
            Text = "还没有桌面组件",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 16, 0, 0)
        });
        var create = Theme.AccentButton("创建桌面文件夹", () => _app.CreateWidget(WidgetKind.Folder), 14, 38, null, "创建桌面文件夹");
        create.HorizontalAlignment = HorizontalAlignment.Center;
        create.Margin = new Thickness(0, 16, 0, 0);
        stack.Children.Add(create);
        return stack;
    }

    private FrameworkElement BuildHeading(WidgetItem item)
    {
        var heading = new Grid
        {
            Height = 79,
            Margin = new Thickness(28, 0, 28, 0)
        };
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleStack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        titleStack.Children.Add(new TextBlock
        {
            Text = item.Title,
            FontSize = 23,
            FontWeight = FontWeights.Bold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 360,
            VerticalAlignment = VerticalAlignment.Center
        });
        var pencil = Icons.Pencil(Theme.Brush(Theme.SecondaryText), 15);
        pencil.Margin = new Thickness(9, 2, 0, 0);
        titleStack.Children.Add(pencil);

        var renameButton = Ui.FlatButton(titleStack, () => _app.RenameWidget(item.Id), "重命名组件");
        renameButton.ToolTip = "重命名组件";
        renameButton.VerticalAlignment = VerticalAlignment.Center;

        var iconTint = Theme.Brush(item.Palette == Palette.Ink ? Theme.AppBlue : Theme.Accent(item.Palette));
        var iconBadge = new Border
        {
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(9),
            Background = Theme.Brush(0xEEF0F4),
            BorderBrush = Theme.Brush(Colors.Black, 0.10),
            BorderThickness = new Thickness(1),
            Child = Icons.WidgetGlyph(_store, item, iconTint, 17)
        };
        var iconButton = Ui.FlatButton(iconBadge, () => _app.PickWidgetIcon(item.Id), "自定义图标");
        iconButton.ToolTip = "自定义图标";
        iconButton.VerticalAlignment = VerticalAlignment.Center;
        iconButton.Margin = new Thickness(0, 0, 10, 0);

        var headingLeft = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        headingLeft.Children.Add(iconButton);
        headingLeft.Children.Add(renameButton);
        heading.Children.Add(headingLeft);

        // visible switch
        var visibilityPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0)
        };
        var visibleToggle = new ToggleSwitch
        {
            IsChecked = item.Visible,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(visibleToggle, "显示在桌面");
        visibleToggle.Click += (_, _) => _store.Update(item.Id, w => w.Visible = visibleToggle.IsChecked == true);
        visibilityPanel.Children.Add(visibleToggle);
        visibilityPanel.Children.Add(new TextBlock
        {
            Text = "显示在桌面",
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        });
        Grid.SetColumn(visibilityPanel, 2);
        heading.Children.Add(visibilityPanel);

        var moreButton = new Button
        {
            Content = Icons.More(Theme.Brush(Theme.InkForeground, 0.75), 19),
            Width = 30,
            Height = 30,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "更多操作"
        };
        AutomationProperties.SetName(moreButton, "更多操作");
        moreButton.Click += (_, _) => Ui.OpenContextMenu(BuildItemMenu(item), moreButton);
        Grid.SetColumn(moreButton, 3);
        heading.Children.Add(moreButton);

        return heading;
    }

    private FrameworkElement BuildScene(WidgetItem item)
    {
        var face = new WidgetFace(_store, item.Id, desktop: false, _app, null)
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        PreviewFace = face;

        var brush = new ImageBrush(Assets.Lake)
        {
            Stretch = Stretch.UniformToFill,
            AlignmentX = AlignmentX.Center,
            AlignmentY = AlignmentY.Center
        };
        brush.Freeze();

        return new Border
        {
            Height = item.Size.Height() + 66,
            CornerRadius = new CornerRadius(17),
            Background = brush,
            Child = face,
            SnapsToDevicePixels = true
        };
    }

    private FrameworkElement BuildAppearance(WidgetItem item)
    {
        var row = new Grid { Height = 72 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var sizeLabel = new TextBlock
        {
            Text = "尺寸",
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center
        };
        row.Children.Add(sizeLabel);

        var segmented = BuildSegmented(item);
        segmented.Margin = new Thickness(12, 0, 0, 0);
        Grid.SetColumn(segmented, 1);
        row.Children.Add(segmented);

        var paletteLabel = new TextBlock
        {
            Text = "配色",
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(paletteLabel, 3);
        row.Children.Add(paletteLabel);

        var swatches = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(9, 0, 0, 0)
        };
        foreach (var palette in Enum.GetValues<Palette>())
        {
            swatches.Children.Add(BuildSwatch(item, palette));
        }

        Grid.SetColumn(swatches, 4);
        row.Children.Add(swatches);
        return row;
    }

    private FrameworkElement BuildSegmented(WidgetItem item)
    {
        var track = new Grid();
        var border = new Border
        {
            Width = 159,
            Height = 28,
            CornerRadius = new CornerRadius(8),
            Background = Theme.Brush(0xECEEF2),
            Padding = new Thickness(2),
            Child = track
        };
        for (var c = 0; c < 3; c++)
        {
            track.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        foreach (var size in Enum.GetValues<WidgetSize>())
        {
            var selected = item.Size == size;
            var option = size;
            var label = new TextBlock
            {
                Text = size.DisplayName(),
                FontSize = 12.5,
                FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                FontFamily = Theme.UiFont,
                Foreground = selected ? Theme.Brush(Theme.AppBlue) : Theme.Brush(Theme.InkForeground),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var cell = new Border
            {
                CornerRadius = new CornerRadius(6),
                Background = selected ? Brushes.White : Brushes.Transparent,
                Child = label,
                Height = 24
            };
            var button = Ui.FlatButton(cell, () => _store.Update(item.Id, w => w.Size = option), "尺寸-" + size.DisplayName());
            button.Height = 24;
            Grid.SetColumn(button, (int)size);
            track.Children.Add(button);
        }

        return border;
    }

    private FrameworkElement BuildSwatch(WidgetItem item, Palette palette)
    {
        var selected = item.Palette == palette;
        var outer = new Grid { Width = 28, Height = 28 };
        outer.Children.Add(new Ellipse
        {
            Width = 28,
            Height = 28,
            Stroke = selected ? Theme.Brush(Theme.AppBlue) : Brushes.Transparent,
            StrokeThickness = 2
        });
        var (top, bottom) = Theme.FaceHex(palette);
        var fill = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            {
                new GradientStop(Theme.Hex(top), 0),
                new GradientStop(Theme.Hex(bottom), 1)
            }
        };
        fill.Freeze();
        outer.Children.Add(new Ellipse
        {
            Width = 22,
            Height = 22,
            Fill = fill,
            Stroke = Theme.Brush(Colors.Black, 0.09),
            StrokeThickness = 1,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        });

        var button = Ui.FlatButton(outer, () => _store.Update(item.Id, w => w.Palette = palette), "配色-" + palette.DisplayName());
        button.ToolTip = palette.DisplayName();
        button.Margin = new Thickness(3, 0, 3, 0);
        return button;
    }

    // ---- folder editor ----------------------------------------------------

    private FrameworkElement BuildFolderEditor(WidgetItem item)
    {
        var header = new Grid();
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var title = new TextBlock
        {
            Text = "文件夹应用",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center
        };
        header.Children.Add(title);

        var count = new Border
        {
            Background = Theme.Brush(Theme.ChipBackground),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(7, 2, 7, 2),
            Margin = new Thickness(9, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = item.Apps.Count.ToString(CultureInfo.InvariantCulture),
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(Theme.SecondaryText)
            }
        };
        AutomationProperties.SetName(count, "应用数量");
        Grid.SetColumn(count, 1);
        header.Children.Add(count);

        if (item.Size != WidgetSize.Small)
        {
            var labelsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 9, 0)
            };
            var labelsToggle = new ToggleSwitch
            {
                IsChecked = item.ShowsLabels,
                VerticalAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetName(labelsToggle, "显示名称");
            labelsToggle.Click += (_, _) => _store.Update(item.Id, w => w.ShowsLabels = labelsToggle.IsChecked == true);
            labelsPanel.Children.Add(labelsToggle);
            labelsPanel.Children.Add(new TextBlock
            {
                Text = "显示名称",
                FontSize = 13,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(Theme.InkForeground),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            });
            Grid.SetColumn(labelsPanel, 3);
            header.Children.Add(labelsPanel);
        }

        var addButton = Theme.AccentButton("添加应用", () => _app.ShowPicker(item.Id), 13, 28,
            Icons.Plus(Brushes.White, 13), "添加应用");
        addButton.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(addButton, 4);
        header.Children.Add(addButton);

        var content = new StackPanel { Orientation = Orientation.Vertical };
        content.Children.Add(header);

        var editorHost = new Border
        {
            BorderThickness = new Thickness(2),
            BorderBrush = Brushes.Transparent,
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(2, 18, 2, 8),
            Child = content,
            AllowDrop = true
        };
        editorHost.DragEnter += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                editorHost.BorderBrush = Theme.Brush(Theme.AppBlue);
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }

            e.Handled = true;
        };
        editorHost.DragOver += (_, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        editorHost.DragLeave += (_, _) => editorHost.BorderBrush = Brushes.Transparent;
        editorHost.Drop += (_, e) =>
        {
            editorHost.BorderBrush = Brushes.Transparent;
            e.Handled = true;
            var incoming = ExtractDroppedApps(e.Data);
            if (incoming.Count > 0)
            {
                _store.Update(item.Id, w => w.Add(incoming));
            }
            else
            {
                _app.ShowMessage("没有可添加的应用", "请从资源管理器的“开始菜单”或文件夹中拖入 .lnk 或 .exe 文件。");
            }
        };

        if (item.Apps.Count == 0)
        {
            content.Children.Add(BuildEmptyAppsBox(item));
        }
        else
        {
            content.Children.Add(BuildAppsGrid(item));
            content.Children.Add(new TextBlock
            {
                Text = "拖动上方应用可调整顺序，也可从资源管理器拖入应用。",
                FontSize = 12,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(Theme.SecondaryText),
                Margin = new Thickness(0, 2, 0, 0)
            });
        }

        return editorHost;
    }

    private FrameworkElement BuildEmptyAppsBox(WidgetItem item)
    {
        var grid = new Grid
        {
            Height = 100,
            Margin = new Thickness(0, 13, 0, 0)
        };
        var outline = new System.Windows.Shapes.Rectangle
        {
            RadiusX = 12,
            RadiusY = 12,
            Stroke = Theme.Brush(Theme.SecondaryText, 0.4),
            StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 5, 3 },
            Fill = Brushes.Transparent,
            IsHitTestVisible = false
        };
        var text = new TextBlock
        {
            Text = "点击选择应用，或从资源管理器拖入 .lnk / .exe 文件",
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.SecondaryText),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(12, 0, 12, 0),
            IsHitTestVisible = false
        };
        grid.Children.Add(outline);
        grid.Children.Add(text);
        return Ui.FlatButton(grid, () => _app.ShowPicker(item.Id), "点击选择应用");
    }

    private FrameworkElement BuildAppsGrid(WidgetItem item)
    {
        var rows = (item.Apps.Count + 3) / 4;
        var grid = new Grid { Margin = new Thickness(0, 13, 0, 0) };
        for (var c = 0; c < 4; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var r = 0; r < rows; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        for (var i = 0; i < item.Apps.Count; i++)
        {
            var cell = BuildEditorCell(item, item.Apps[i]);
            cell.Margin = new Thickness(0, 0, i % 4 == 3 ? 0 : 10, 9);
            Grid.SetColumn(cell, i % 4);
            Grid.SetRow(cell, i / 4);
            grid.Children.Add(cell);
        }

        return grid;
    }

    private FrameworkElement BuildEditorCell(WidgetItem item, AppShortcut app)
    {
        var content = new Grid();
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        content.Children.Add(Ui.AppIconVisual(app, 32));

        var name = new TextBlock
        {
            Text = app.Name,
            FontSize = 12.5,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(6, 0, 4, 0)
        };
        Grid.SetColumn(name, 1);
        content.Children.Add(name);

        var remove = new Button
        {
            Content = Icons.Close(Theme.Brush(Theme.SecondaryText), 11),
            Width = 20,
            Height = 20,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            Opacity = 0.42,
            ToolTip = $"移除{app.Name}",
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(remove, $"移除{app.Name}");
        remove.Click += (_, _) => _store.Update(item.Id, w =>
            w.Apps.RemoveAll(a => string.Equals(a.Id, app.Id, StringComparison.OrdinalIgnoreCase)));
        Grid.SetColumn(remove, 2);
        content.Children.Add(remove);

        var cell = new Border
        {
            Height = 47,
            CornerRadius = new CornerRadius(10),
            Background = Theme.Brush(Theme.InkForeground, 0.06),
            BorderBrush = Brushes.Transparent,
            BorderThickness = new Thickness(2),
            Padding = new Thickness(5, 0, 7, 0),
            Child = content,
            AllowDrop = true,
            Cursor = Cursors.Hand,
            Tag = app.Id
        };

        Point? dragStart = null;
        cell.MouseLeftButtonDown += (_, e) => dragStart = e.GetPosition(cell);
        cell.MouseMove += (_, e) =>
        {
            if (dragStart == null || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var current = e.GetPosition(cell);
            if (Math.Abs(current.X - dragStart.Value.X) + Math.Abs(current.Y - dragStart.Value.Y) < 6)
            {
                return;
            }

            dragStart = null;
            var data = new DataObject(AppDragFormat, app.Id);
            DragDrop.DoDragDrop(cell, data, DragDropEffects.Move);
        };
        cell.MouseLeftButtonUp += (_, _) => dragStart = null;
        cell.MouseEnter += (_, _) =>
        {
            cell.Background = Theme.Brush(Theme.InkForeground, 0.10);
            remove.Opacity = 1.0;
        };
        cell.MouseLeave += (_, _) =>
        {
            cell.Background = Theme.Brush(Theme.InkForeground, 0.06);
            remove.Opacity = 0.42;
            cell.BorderBrush = Brushes.Transparent;
        };
        cell.DragEnter += (_, e) =>
        {
            if (e.Data.GetDataPresent(AppDragFormat))
            {
                cell.BorderBrush = Theme.Brush(Theme.AppBlue);
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        };
        cell.DragOver += (_, e) =>
        {
            if (e.Data.GetDataPresent(AppDragFormat))
            {
                cell.BorderBrush = Theme.Brush(Theme.AppBlue);
                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        };
        cell.DragLeave += (_, _) => cell.BorderBrush = Brushes.Transparent;
        cell.Drop += (_, e) =>
        {
            cell.BorderBrush = Brushes.Transparent;
            if (e.Data.GetData(AppDragFormat) is string sourceId && !string.Equals(sourceId, app.Id, StringComparison.OrdinalIgnoreCase))
            {
                e.Effects = DragDropEffects.Move;
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    _store.Update(item.Id, w => w.Move(sourceId, app.Id));
                }), DispatcherPriority.Background);
            }

            e.Handled = true;
        };

        return cell;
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

    // ---- clock settings ---------------------------------------------------

    private FrameworkElement BuildClockSettings(WidgetItem item)
    {
        var grid = new Grid { Margin = new Thickness(0, 22, 0, 22) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var stack = new StackPanel { Orientation = Orientation.Vertical };
        stack.Children.Add(new TextBlock
        {
            Text = "本地时间",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground)
        });
        stack.Children.Add(new TextBlock
        {
            Text = "跟随 Windows 的时间和时区，大号组件包含当月日历。",
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.SecondaryText),
            Margin = new Thickness(0, 7, 0, 0)
        });
        grid.Children.Add(stack);

        var secondsPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        var secondsToggle = new ToggleSwitch
        {
            IsChecked = item.ShowsSeconds,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(secondsToggle, "显示秒数");
        secondsToggle.Click += (_, _) => _store.Update(item.Id, w => w.ShowsSeconds = secondsToggle.IsChecked == true);
        secondsPanel.Children.Add(secondsToggle);
        secondsPanel.Children.Add(new TextBlock
        {
            Text = "显示秒数",
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        });
        Grid.SetColumn(secondsPanel, 1);
        grid.Children.Add(secondsPanel);

        return grid;
    }
}
