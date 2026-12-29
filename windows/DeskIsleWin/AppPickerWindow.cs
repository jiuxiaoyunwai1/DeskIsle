using System.Windows.Automation;

namespace DeskIsleWin;

/// <summary>Modal app picker: search the Start Menu catalogue, multi-select, or browse files.</summary>
public sealed class AppPickerWindow : Window
{
    private const double WindowMargin = 18;
    private const double InnerWidth = 460;
    private const double InnerHeight = 535;

    private readonly WidgetStore _store;
    private readonly Guid _folderId;
    private readonly List<AppShortcut> _catalog = new();
    private readonly List<AppShortcut> _choices = new();
    private readonly TextBox _searchBox;
    private readonly TextBlock _placeholder;
    private readonly Button _clearButton;
    private readonly StackPanel _listHost;
    private readonly ScrollViewer _scroll;
    private readonly Button _addButton;
    private readonly TextBlock _addLabel;
    private bool _loading = true;
    private bool _started;
    private bool _closing;

    public bool CatalogLoading => _loading;
    public TextBox SearchBox => _searchBox;
    public Button AddButton => _addButton;
    public StackPanel ListHost => _listHost;

    public AppPickerWindow(WidgetStore store, Guid folderId, Window? owner, bool testMode = false)
    {
        _store = store;
        _folderId = folderId;

        var folder = _store.Find(folderId) ?? throw new InvalidOperationException("文件夹不存在");
        Title = "添加应用";
        ShowActivated = !testMode;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        Width = InnerWidth + 2 * WindowMargin;
        Height = InnerHeight + 2 * WindowMargin;
        ShowInTaskbar = false;
        WindowStartupLocation = owner != null && owner.IsLoaded ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen;
        FontFamily = Theme.UiFont;
        Icon = Assets.WindowIcon;
        if (owner != null && owner.IsLoaded)
        {
            Owner = owner;
        }

        // heading
        var heading = new TextBlock
        {
            Text = $"添加到“{folder.Title}”",
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 0, 16)
        };
        heading.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try
                {
                    DragMove();
                }
                catch
                {
                }
            }
        };
        AutomationProperties.SetName(heading, "添加到");

        // search field
        _searchBox = new TextBox
        {
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(0),
            CaretBrush = Theme.Brush(Theme.InkForeground)
        };
        AutomationProperties.SetName(_searchBox, "搜索本机应用");
        _placeholder = new TextBlock
        {
            Text = "搜索本机应用",
            FontSize = 13,
            Foreground = Theme.Brush(Theme.SecondaryText),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        _clearButton = new Button
        {
            Content = Icons.Close(Theme.Brush(Theme.SecondaryText), 12),
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            Width = 22,
            Height = 22,
            Visibility = Visibility.Collapsed
        };
        AutomationProperties.SetName(_clearButton, "清除搜索");

        var searchField = new Grid();
        searchField.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        searchField.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        searchField.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var searchIcon = Icons.Search(Theme.Brush(Theme.SecondaryText), 15);
        searchIcon.Margin = new Thickness(0, 0, 8, 0);
        searchField.Children.Add(searchIcon);
        var boxHolder = new Grid();
        boxHolder.Children.Add(_searchBox);
        boxHolder.Children.Add(_placeholder);
        Grid.SetColumn(boxHolder, 1);
        searchField.Children.Add(boxHolder);
        Grid.SetColumn(_clearButton, 2);
        searchField.Children.Add(_clearButton);

        var searchBar = new Border
        {
            Background = Theme.Brush(0xEEF0F4),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 7, 6, 7),
            Child = searchField,
            Height = 38
        };

        _searchBox.TextChanged += (_, _) =>
        {
            var empty = _searchBox.Text.Length == 0;
            _placeholder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            _clearButton.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            RefreshList(keepScroll: false);
        };
        _clearButton.Click += (_, _) => _searchBox.Text = "";

        // list
        _listHost = new StackPanel { Orientation = Orientation.Vertical };
        _scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = _listHost,
            Focusable = false,
            Margin = new Thickness(0, 12, 0, 12)
        };

        var divider = new Border { Height = 1, Background = Theme.Brush(Theme.Hairline), SnapsToDevicePixels = true };

        // footer
        var browse = Ui.SecondaryButton("浏览…", Browse, "浏览…", 34);
        var cancel = Ui.SecondaryButton("取消", () =>
        {
            _closing = true;
            Close();
        }, "取消", 34);
        cancel.Margin = new Thickness(10, 0, 0, 0);

        _addLabel = new TextBlock
        {
            Text = "添加",
            Foreground = Brushes.White,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.UiFont,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        _addButton = new Button
        {
            Content = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = Theme.BlueButtonBrush(),
                Padding = new Thickness(16, 0, 16, 0),
                Height = 34,
                Child = _addLabel
            },
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Height = 34,
            Padding = new Thickness(0),
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false
        };
        AutomationProperties.SetName(_addButton, "确认添加");
        _addButton.Click += (_, _) => AddChoices();
        _addButton.Margin = new Thickness(10, 0, 0, 0);

        var footer = new Grid
        {
            Margin = new Thickness(0, 16, 0, 0)
        };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(browse);
        Grid.SetColumn(cancel, 2);
        footer.Children.Add(cancel);
        Grid.SetColumn(_addButton, 3);
        footer.Children.Add(_addButton);

        var inner = new Grid { Margin = new Thickness(22) };
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.Children.Add(heading);
        Grid.SetRow(searchBar, 1);
        inner.Children.Add(searchBar);
        Grid.SetRow(_scroll, 2);
        inner.Children.Add(_scroll);
        Grid.SetRow(divider, 3);
        inner.Children.Add(divider);
        Grid.SetRow(footer, 4);
        inner.Children.Add(footer);

        var panel = new Border
        {
            Margin = new Thickness(WindowMargin),
            CornerRadius = new CornerRadius(16),
            Background = Brushes.White,
            BorderBrush = Theme.Brush(Colors.Black, 0.07),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 24,
                ShadowDepth = 8,
                Direction = 270,
                Opacity = 0.24,
                RenderingBias = RenderingBias.Quality
            },
            Child = inner
        };
        Content = panel;

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                _closing = true;
                Close();
                e.Handled = true;
            }
        };
        Loaded += async (_, _) =>
        {
            if (_started)
            {
                return;
            }

            _started = true;
            _searchBox.Focus();
            Keyboard.Focus(_searchBox);
            await LoadCatalogAsync();
        };
        Closed += (_, _) => _closing = true;

        RefreshList(keepScroll: false);
    }

    private async Task LoadCatalogAsync()
    {
        try
        {
            var apps = await Task.Run(() => AppCatalog.Installed());
            if (_closing)
            {
                return;
            }

            _catalog.AddRange(apps);
        }
        catch
        {
            // Leave the list empty; Browse still works.
        }

        _loading = false;
        RefreshList(keepScroll: false);
    }

    private void UpdateAddButton()
    {
        _addLabel.Text = _choices.Count == 0 ? "添加" : $"添加 {_choices.Count} 个应用";
        _addButton.IsEnabled = _choices.Count > 0;
        _addButton.Opacity = _choices.Count > 0 ? 1.0 : 0.45;
    }

    private void RefreshList(bool keepScroll)
    {
        var offset = keepScroll ? _scroll.VerticalOffset : 0;
        _listHost.Children.Clear();

        if (_loading)
        {
            _listHost.Children.Add(new TextBlock
            {
                Text = "正在读取本机应用…",
                FontSize = 13,
                Foreground = Theme.Brush(Theme.SecondaryText),
                Margin = new Thickness(8, 12, 8, 0)
            });
            UpdateAddButton();
            return;
        }

        var query = _searchBox.Text.Trim();
        IEnumerable<AppShortcut> matches = _catalog;
        if (query.Length > 0)
        {
            matches = _catalog.Where(a =>
                a.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                a.DisplayFileName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        var folder = _store.Find(_folderId);
        var existing = new HashSet<string>(
            folder?.Apps.Select(a => a.Id) ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);

        var count = 0;
        foreach (var app in matches)
        {
            _listHost.Children.Add(BuildRow(app, existing.Contains(app.Id)));
            count++;
        }

        if (count == 0)
        {
            _listHost.Children.Add(new TextBlock
            {
                Text = "未找到应用，可点击下方“浏览…”手动选择。",
                FontSize = 13,
                Foreground = Theme.Brush(Theme.SecondaryText),
                Margin = new Thickness(8, 12, 8, 0),
                TextWrapping = TextWrapping.Wrap
            });
        }

        UpdateAddButton();
        if (keepScroll && offset > 0)
        {
            Dispatcher.BeginInvoke(new Action(() => _scroll.ScrollToVerticalOffset(offset)), DispatcherPriority.Loaded);
        }
    }

    private Button BuildRow(AppShortcut app, bool existing)
    {
        var isChoice = _choices.Any(c => string.Equals(c.Id, app.Id, StringComparison.OrdinalIgnoreCase));
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = Ui.AppIconVisual(app, 34);
        grid.Children.Add(icon);

        var name = new TextBlock
        {
            Text = app.Name,
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(10, 0, 8, 0)
        };
        Grid.SetColumn(name, 1);
        grid.Children.Add(name);

        FrameworkElement status;
        if (existing)
        {
            status = new TextBlock
            {
                Text = "已添加",
                FontSize = 11,
                Foreground = Theme.Brush(Theme.SecondaryText),
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        else
        {
            status = isChoice
                ? Icons.CheckCircle(Theme.Brush(Theme.AppBlue), 17)
                : Icons.Circle(Theme.Brush(Theme.SecondaryText, 0.45), 17);
        }

        Grid.SetColumn(status, 2);
        grid.Children.Add(status);

        var background = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 4, 8, 4),
            Background = isChoice ? Theme.Brush(Theme.AppBlue, 0.10) : Brushes.Transparent,
            Child = grid
        };

        var button = Ui.FlatButton(background, () =>
        {
            if (existing)
            {
                return;
            }

            var added = _choices.FirstOrDefault(c => string.Equals(c.Id, app.Id, StringComparison.OrdinalIgnoreCase));
            if (added != null)
            {
                _choices.Remove(added);
            }
            else
            {
                _choices.Add(app);
            }

            RefreshList(keepScroll: true);
        }, existing ? $"已添加-{app.Name}" : $"选择-{app.Name}");
        button.IsEnabled = !existing;
        button.ToolTip = app.Path;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        return button;
    }

    private void Browse()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择应用",
            Filter = "应用快捷方式 (*.lnk;*.exe)|*.lnk;*.exe|所有文件 (*.*)|*.*",
            Multiselect = true,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var folder = _store.Find(_folderId);
        foreach (var file in dialog.FileNames)
        {
            var shortcut = AppCatalog.CreateShortcut(file);
            if (shortcut == null)
            {
                continue;
            }

            if (!_catalog.Any(a => string.Equals(a.Id, shortcut.Id, StringComparison.OrdinalIgnoreCase)))
            {
                _catalog.Insert(0, shortcut);
            }

            var exists = folder != null && folder.Apps.Any(a => string.Equals(a.Id, shortcut.Id, StringComparison.OrdinalIgnoreCase));
            if (!exists && !_choices.Any(c => string.Equals(c.Id, shortcut.Id, StringComparison.OrdinalIgnoreCase)))
            {
                _choices.Add(shortcut);
            }
        }

        _searchBox.Text = "";
        RefreshList(keepScroll: false);
    }

    private void AddChoices()
    {
        if (_choices.Count == 0)
        {
            return;
        }

        var chosen = _choices.ToList();
        _store.Update(_folderId, w => w.Add(chosen));
        _closing = true;
        Close();
    }
}
