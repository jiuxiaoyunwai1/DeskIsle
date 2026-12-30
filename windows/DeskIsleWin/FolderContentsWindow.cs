using System.Windows.Automation;
using System.Windows.Interop;

namespace DeskIsleWin;

/// <summary>Transient popover that shows every app of a folder, used by the small widget and folder titles.</summary>
public sealed class FolderContentsWindow : Window
{
    private const double WindowMargin = 18;
    private const double InnerWidth = 400;

    private readonly WidgetStore _store;
    private readonly Guid _widgetId;
    private readonly AppController _app;
    private readonly FrameworkElement _anchor;
    private bool _closing;

    public FolderContentsWindow(WidgetStore store, Guid id, AppController app, FrameworkElement anchor, Window? owner = null)
    {
        _store = store;
        _widgetId = id;
        _app = app;
        _anchor = anchor;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.Height;
        Width = InnerWidth + 2 * WindowMargin;
        Topmost = !app.TestMode;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -30000;
        Top = -30000;
        Opacity = 0;
        Title = "文件夹内容";

        if (owner != null && owner.IsLoaded)
        {
            Owner = owner;
        }

        Loaded += (_, _) =>
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                PopupPlacement.PlaceNear(this, _anchor, marginDip: WindowMargin, topmost: !_app.TestMode);
                Opacity = 1;
                if (!_app.TestMode)
                {
                    Activate();
                }
            }), DispatcherPriority.Loaded);
        };
        Deactivated += (_, _) => CloseSafely();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                CloseSafely();
                e.Handled = true;
            }
        };
        _store.Changed += OnStoreChanged;
        Closed += (_, _) =>
        {
            _closing = true;
            _store.Changed -= OnStoreChanged;
        };

        Refresh();
    }

    /// <summary>Idempotent close that is also safe while WPF is already closing the window.</summary>
    private void CloseSafely()
    {
        if (_closing)
        {
            return;
        }

        _closing = true;
        try
        {
            Close();
        }
        catch (InvalidOperationException)
        {
            // The window was already closing (for example because its owner closed).
        }
    }

    private void OnStoreChanged()
    {
        if (_closing)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(Refresh), DispatcherPriority.DataBind);
    }

    private void Refresh()
    {
        if (_closing)
        {
            return;
        }

        var item = _store.Find(_widgetId);
        if (item == null)
        {
            CloseSafely();
            return;
        }

        var fg = Theme.InkForeground;
        var fgBrush = Theme.Brush(fg);

        var header = new Grid { Height = 28 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        var titleIconBrush = Theme.Brush(item.Palette == Palette.Ink ? Theme.AppBlue : Theme.Accent(item.Palette));
        var titleIcon = Icons.WidgetGlyph(_store, item, titleIconBrush, 16);
        titleIcon.Margin = new Thickness(0, 0, 7, 0);
        titleIcon.VerticalAlignment = VerticalAlignment.Center;
        titleRow.Children.Add(titleIcon);

        var title = new TextBlock
        {
            Text = item.Title,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.UiFont,
            Foreground = fgBrush,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        titleRow.Children.Add(title);
        header.Children.Add(titleRow);

        var addButton = Ui.FlatButton(BuildIconButtonContent(Icons.Plus(Theme.Brush(fg, 0.75), 15)), () =>
        {
            CloseSafely();
            _app.ShowManager(item.Id, true);
        }, "添加应用");
        addButton.Width = 28;
        addButton.Height = 28;
        addButton.ToolTip = "添加应用";
        var addHolder = new Border
        {
            Background = Theme.Brush(0xFFFFFF, 0.0),
            CornerRadius = new CornerRadius(14),
            Child = addButton,
            Width = 28,
            Height = 28,
            Margin = new Thickness(0, 0, 4, 0)
        };
        Grid.SetColumn(addHolder, 1);
        header.Children.Add(addHolder);

        var closeButton = Ui.FlatButton(BuildIconButtonContent(Icons.Close(Theme.Brush(fg, 0.7), 15)), CloseSafely, "收起");
        closeButton.Width = 28;
        closeButton.Height = 28;
        closeButton.ToolTip = "收起";
        var closeHolder = new Border
        {
            Background = Theme.Brush(0xFFFFFF, 0.0),
            CornerRadius = new CornerRadius(14),
            Child = closeButton,
            Width = 28,
            Height = 28
        };
        Grid.SetColumn(closeHolder, 2);
        header.Children.Add(closeHolder);

        var rows = Math.Max(1, (item.Apps.Count + 3) / 4);
        var grid = new Grid();
        for (var c = 0; c < 4; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var r = 0; r < rows; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(80) });
        }

        for (var i = 0; i < item.Apps.Count; i++)
        {
            var app = item.Apps[i];
            var tile = BuildFolderTile(app);
            Grid.SetColumn(tile, i % 4);
            Grid.SetRow(tile, i / 4);
            grid.Children.Add(tile);
        }

        var scroller = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 5 * 80,
            Content = grid,
            Focusable = false
        };

        var inner = new Grid();
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
        inner.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        inner.Children.Add(header);
        Grid.SetRow(scroller, 2);
        inner.Children.Add(scroller);
        inner.Margin = new Thickness(14);

        var panel = new Border
        {
            CornerRadius = new CornerRadius(16),
            Background = Theme.Brush(0xF7F8FB),
            BorderBrush = Theme.Brush(Colors.Black, 0.06),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(WindowMargin),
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
    }

    private FrameworkElement BuildIconButtonContent(FrameworkElement icon) =>
        new Grid { Width = 28, Height = 28, Background = Brushes.Transparent, Children = { Center(icon) } };

    private static T Center<T>(T element) where T : FrameworkElement
    {
        element.HorizontalAlignment = HorizontalAlignment.Center;
        element.VerticalAlignment = VerticalAlignment.Center;
        return element;
    }

    private Button BuildFolderTile(AppShortcut app)
    {
        double iconSide = 52;
        FrameworkElement iconVisual;
        var source = AppCatalog.IconFor(app);
        if (source != null)
        {
            var image = new Image
            {
                Source = source,
                Width = iconSide,
                Height = iconSide,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            iconVisual = image;
        }
        else
        {
            iconVisual = new Border
            {
                Width = iconSide,
                Height = iconSide,
                CornerRadius = new CornerRadius(12),
                Background = Theme.Brush(Theme.AppBlue, 0.16),
                Child = new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(app.Name) ? "?" : app.Name.Substring(0, 1).ToUpperInvariant(),
                    FontSize = 22,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.Brush(Theme.AppBlue),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
        }

        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Width = 86
        };
        stack.Children.Add(iconVisual);
        stack.Children.Add(new TextBlock
        {
            Text = app.Name,
            FontSize = 11.5,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(3, 3, 3, 0)
        });

        var hover = new Border
        {
            CornerRadius = new CornerRadius(12),
            Background = Brushes.Transparent,
            Child = stack,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        var button = Ui.FlatButton(hover, () =>
        {
            CloseSafely();
            _app.Launch(app);
        }, $"打开{app.Name}");
        button.ToolTip = $"打开{app.Name}";
        button.Height = 80;
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        hover.MouseEnter += (_, _) => hover.Background = Theme.Brush(0xFFFFFF, 0.7);
        hover.MouseLeave += (_, _) => hover.Background = Brushes.Transparent;
        return button;
    }
}

/// <summary>Positions a floating window next to a visual, clamped to the monitor work area.</summary>
public static class PopupPlacement
{
    public static void PlaceNear(Window popup, FrameworkElement anchor, double marginDip, double gapDip = 8, bool topmost = true)
    {
        try
        {
            if (anchor == null || !anchor.IsLoaded)
            {
                return;
            }

            var hwnd = new WindowInteropHelper(popup).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            popup.UpdateLayout();
            Native.GetWindowRect(hwnd, out var rect);
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            var scale = 1.0;
            var source = PresentationSource.FromVisual(anchor);
            if (source?.CompositionTarget != null)
            {
                scale = source.CompositionTarget.TransformToDevice.M11;
            }

            var topLeft = anchor.PointToScreen(new Point(0, 0));
            var bottomRight = anchor.PointToScreen(new Point(anchor.ActualWidth, anchor.ActualHeight));
            var anchorRect = new RECT
            {
                Left = (int)Math.Round(topLeft.X),
                Top = (int)Math.Round(topLeft.Y),
                Right = (int)Math.Round(bottomRight.X),
                Bottom = (int)Math.Round(bottomRight.Y)
            };
            var monitor = Native.MonitorForRect(anchorRect);
            var marginPx = (int)Math.Round(marginDip * scale);
            var gapPx = (int)Math.Round(gapDip * scale);
            var work = monitor.Work;

            var innerWidth = rect.Width - 2 * marginPx;
            var x = anchorRect.Right + gapPx - marginPx;
            if (x + rect.Width > work.Right)
            {
                x = anchorRect.Left - innerWidth - gapPx - marginPx;
            }

            var y = anchorRect.Top - (int)Math.Round(10 * scale) - marginPx;
            if (x + rect.Width > work.Right)
            {
                x = work.Right - rect.Width;
            }

            if (x < work.Left)
            {
                x = work.Left;
            }

            if (y + rect.Height > work.Bottom)
            {
                y = work.Bottom - rect.Height;
            }

            if (y < work.Top)
            {
                y = work.Top;
            }

            Native.SetWindowPos(hwnd, topmost ? Native.HWND_TOPMOST : Native.HWND_TOP, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }
        catch
        {
            // Keeping the default position is acceptable if placement fails.
        }
    }
}
