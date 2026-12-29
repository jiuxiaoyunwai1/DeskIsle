namespace DeskIsleWin;

/// <summary>Digital clock, optional analogue dial and (for large size) a monthly calendar.</summary>
public sealed class ClockFaceView : UserControl
{
    private readonly WidgetItem _item;
    private readonly DispatcherTimer _timer;
    private bool _loaded;

    public ClockFaceView(WidgetItem item)
    {
        _item = item;
        Focusable = false;
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;

        _timer = new DispatcherTimer(DispatcherPriority.Render);
        _timer.Tick += (_, _) =>
        {
            Render();
            Schedule();
        };

        Loaded += (_, _) =>
        {
            _loaded = true;
            Render();
            Schedule();
        };
        Unloaded += (_, _) =>
        {
            _loaded = false;
            _timer.Stop();
        };

        Render();
    }

    public void StopTimer()
    {
        _loaded = false;
        _timer.Stop();
    }

    private void Schedule()
    {
        if (!_loaded)
        {
            return;
        }

        var now = DateTime.Now;
        double milliseconds;
        if (_item.ShowsSeconds)
        {
            milliseconds = 1000 - now.Millisecond;
        }
        else
        {
            milliseconds = (60 - now.Second) * 1000 - now.Millisecond;
        }

        _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(40, milliseconds + 12));
        _timer.Stop();
        _timer.Start();
    }

    public void Render()
    {
        var item = _item;
        var now = DateTime.Now;
        var small = item.Size == WidgetSize.Small;
        var large = item.Size == WidgetSize.Large;
        var fg = Theme.Foreground(item.Palette);
        var fgBrush = Theme.Brush(fg);
        var subBrush = Theme.Brush(fg, 0.72);
        var accent = Theme.Accent(item.Palette);
        var accentBrush = Theme.Brush(accent);

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(137) });
        if (large)
        {
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        }

        var timeText = now.ToString(item.ShowsSeconds ? "HH:mm:ss" : "HH:mm", CultureInfo.InvariantCulture);
        var dateText = $"{now.Month}月{now.Day}日 {WeekdayName(now.DayOfWeek)}";

        var timeView = BuildTime(timeText, small ? 43 : 49, small, fgBrush, small ? 166 : 206);
        var dateView = new TextBlock
        {
            Text = dateText,
            FontSize = 14,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.UiFont,
            Foreground = subBrush,
            HorizontalAlignment = small ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            Margin = new Thickness(0, 6, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        if (small)
        {
            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            stack.Children.Add(timeView);
            stack.Children.Add(dateView);
            root.Children.Add(stack);
        }
        else
        {
            var top = new Grid();
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var dial = BuildDial(now, item, fgBrush, accentBrush);
            dial.VerticalAlignment = VerticalAlignment.Center;
            top.Children.Add(dial);

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(22, 0, 0, 0)
            };
            stack.Children.Add(timeView);
            stack.Children.Add(dateView);
            Grid.SetColumn(stack, 1);
            top.Children.Add(stack);
            root.Children.Add(top);
        }

        if (large)
        {
            var divider = new Border
            {
                Height = 1,
                Background = Theme.Brush(fg, 0.5),
                Margin = new Thickness(0),
                SnapsToDevicePixels = true
            };
            Grid.SetRow(divider, 1);
            root.Children.Add(divider);

            var calendar = BuildMonth(now, item, fg, fgBrush, accentBrush);
            calendar.Margin = new Thickness(0, 9, 0, 0);
            Grid.SetRow(calendar, 2);
            root.Children.Add(calendar);
        }

        Content = root;
    }

    private static FrameworkElement BuildTime(string text, double fontSize, bool small, Brush brush, double width)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = FontWeights.Medium,
            FontFamily = Theme.TimeFont,
            Foreground = brush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Typography.SetNumeralAlignment(label, FontNumeralAlignment.Tabular);

        return new Viewbox
        {
            Child = label,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            Width = width,
            Height = 62,
            HorizontalAlignment = small ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static string WeekdayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "星期一",
        DayOfWeek.Tuesday => "星期二",
        DayOfWeek.Wednesday => "星期三",
        DayOfWeek.Thursday => "星期四",
        DayOfWeek.Friday => "星期五",
        DayOfWeek.Saturday => "星期六",
        _ => "星期日"
    };

    private static FrameworkElement BuildDial(DateTime now, WidgetItem item, Brush fgBrush, Brush accentBrush)
    {
        const double side = 110;
        const double center = 55;
        var canvas = new Canvas { Width = side, Height = side, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };

        var face = new Ellipse
        {
            Width = side,
            Height = side,
            Fill = Theme.Brush(Colors.White, item.Palette == Palette.Ink ? 0.10 : 0.56)
        };
        canvas.Children.Add(face);

        for (var i = 0; i < 12; i++)
        {
            var angle = i * 30 * Math.PI / 180.0;
            var sin = Math.Sin(angle);
            var cos = Math.Cos(angle);
            var inner = i % 3 == 0 ? 41.5 : 43.5;
            var outer = 50.5;
            var tick = DialPath(
                FormattableString.Invariant($"M{center + inner * sin:0.###},{center - inner * cos:0.###} L{center + outer * sin:0.###},{center - outer * cos:0.###}"),
                fgBrush, 2.0, 0);
            tick.Opacity = 0.65;
            canvas.Children.Add(tick);
        }

        var hourAngle = ((now.Hour % 12) * 30 + now.Minute * 0.5);
        var minuteAngle = now.Minute * 6.0;
        var secondAngle = now.Second * 6.0;

        canvas.Children.Add(DialPath("M55,55 L55,28", fgBrush, 5.0, hourAngle));
        canvas.Children.Add(DialPath("M55,55 L55,13.5", fgBrush, 3.0, minuteAngle));
        if (item.ShowsSeconds)
        {
            canvas.Children.Add(DialPath("M55,65 L55,11", accentBrush, 1.5, secondAngle));
        }

        var dot = new Ellipse { Width = 8, Height = 8, Fill = accentBrush };
        Canvas.SetLeft(dot, center - 4);
        Canvas.SetTop(dot, center - 4);
        canvas.Children.Add(dot);

        return canvas;
    }

    private static Path DialPath(string data, Brush stroke, double thickness, double angle)
    {
        var path = new Path
        {
            Data = Geometry.Parse(data),
            Stroke = stroke,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Width = 110,
            Height = 110,
            Stretch = Stretch.None,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        if (Math.Abs(angle) > 0.0001)
        {
            path.RenderTransform = new RotateTransform(angle, 55, 55);
        }

        return path;
    }

    private static FrameworkElement BuildMonth(DateTime now, WidgetItem item, Color fg, Brush fgBrush, Brush accentBrush)
    {
        var first = new DateTime(now.Year, now.Month, 1);
        var offset = ((int)first.DayOfWeek + 6) % 7; // Monday-first, like the original
        var days = DateTime.DaysInMonth(now.Year, now.Month);
        var rows = (int)Math.Ceiling((offset + days) / 7.0);

        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top };
        for (var c = 0; c < 7; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(19) });
        for (var r = 0; r < rows; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(27) });
        }

        var weekdays = new[] { "一", "二", "三", "四", "五", "六", "日" };
        for (var c = 0; c < weekdays.Length; c++)
        {
            var label = new TextBlock
            {
                Text = weekdays[c],
                FontSize = 11,
                FontFamily = Theme.UiFont,
                Foreground = fgBrush,
                Opacity = 0.6,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(label, c);
            Grid.SetRow(label, 0);
            grid.Children.Add(label);
        }

        var today = now.Day;
        var todayText = item.Palette == Palette.Ink ? Colors.Black : Colors.White;
        for (var cell = 0; cell < rows * 7; cell++)
        {
            var day = cell + 1 - offset;
            if (day < 1 || day > days)
            {
                continue;
            }

            var isToday = day == today;
            var text = new TextBlock
            {
                Text = day.ToString(CultureInfo.InvariantCulture),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Theme.UiFont,
                Foreground = isToday ? Theme.Brush(todayText) : fgBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var marker = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = isToday ? accentBrush : Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = text
            };
            if (isToday)
            {
                System.Windows.Automation.AutomationProperties.SetName(marker, "今天");
            }

            Grid.SetColumn(marker, cell % 7);
            Grid.SetRow(marker, 1 + cell / 7);
            grid.Children.Add(marker);
        }

        return grid;
    }
}
