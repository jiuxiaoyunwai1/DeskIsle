namespace DeskIsleWin;

/// <summary>Small vector icons drawn as WPF geometries so no icon font is required.</summary>
public static class Icons
{
    private static readonly FontFamily EmojiFont = new("Segoe UI Emoji, Segoe UI Variable Text, Microsoft YaHei UI");

    private static Geometry Geo(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    private const string FolderData =
        "M3,6.6 C3,5.5 3.9,4.6 5,4.6 L8.6,4.6 C9.3,4.6 9.9,4.9 10.3,5.4 L11.4,6.9 L19,6.9 C20.1,6.9 21,7.8 21,8.9 L21,17.4 C21,18.5 20.1,19.4 19,19.4 L5,19.4 C3.9,19.4 3,18.5 3,17.4 Z";

    private const string CircleData = "M12,3.4 A8.6,8.6 0 1 0 12,20.6 A8.6,8.6 0 1 0 12,3.4 Z";
    private const string ClockHandsData = "M12,7.4 L12,12.2 L15.4,13.8";
    private const string CheckData = "M5,12.6 L9.8,17.4 L19,7.4";
    private const string PlusData = "M12,5 L12,19 M5,12 L19,12";
    private const string ChevronLeftData = "M14.6,5.4 L8.2,12 L14.6,18.6";
    private const string ChevronRightData = "M9.4,5.4 L15.8,12 L9.4,18.6";
    private const string CloseData = "M6.2,6.2 L17.8,17.8 M17.8,6.2 L6.2,17.8";
    private const string PencilData =
        "M4.2,19.8 L8.2,19 L19.4,7.8 C20,7.2 20,6.2 19.4,5.6 L18.4,4.6 C17.8,4 16.8,4 16.2,4.6 L5,15.8 Z M14.6,6.2 L17.8,9.4";
    private const string EyeOffData =
        "M2.4,12 C5.2,6.8 18.8,6.8 21.6,12 C18.8,17.2 5.2,17.2 2.4,12 Z M9.4,12 A2.6,2.6 0 1 0 14.6,12 A2.6,2.6 0 1 0 9.4,12 Z M4.2,4.2 L19.8,19.8";
    private const string SearchCircleData = "M10.6,3.8 A6.4,6.4 0 1 0 10.6,16.6 A6.4,6.4 0 1 0 10.6,3.8 Z";
    private const string LockBodyData =
        "M5.2,10.4 H18.8 C19.6,10.4 20.2,11 20.2,11.8 V19.2 C20.2,20 19.6,20.6 18.8,20.6 H5.2 C4.4,20.6 3.8,20 3.8,19.2 V11.8 C3.8,11 4.4,10.4 5.2,10.4 Z";
    private const string LockShackleData = "M7.6,10.4 V7.8 C7.6,5.3 9.6,3.3 12,3.3 C14.4,3.3 16.4,5.3 16.4,7.8 V10.4";
    private const string UnlockShackleData = "M7.6,10.4 V7.8 C7.6,5.3 9.6,3.3 12,3.3 C14.4,3.3 16.4,5.3 16.4,7.8";
    private const string PowerStemData = "M12,3.4 V11.2";
    private const string PowerArcData = "M7.2,6.4 A7.6,7.6 0 1 0 16.8,6.4";

    // Custom widget icon preset geometries (24x24 viewBox)
    private const string SparklesData =
        "M10.8,3 L12.8,9.2 L19,11.2 L12.8,13.2 L10.8,19.4 L8.8,13.2 L2.6,11.2 L8.8,9.2 Z M18.2,3.4 L19,5.6 L21.2,6.4 L19,7.2 L18.2,9.4 L17.4,7.2 L15.2,6.4 L17.4,5.6 Z";
    private const string CpuData =
        "M7,7 H17 V17 H7 Z M10,10 H14 V14 H10 Z M9.5,3.4 V7 M14.5,3.4 V7 M9.5,17 V20.6 M14.5,17 V20.6 M3.4,9.5 H7 M3.4,14.5 H7 M17,9.5 H20.6 M17,14.5 H20.6";
    private const string TerminalData =
        "M3.6,5.4 H20.4 V18.6 H3.6 Z M7.2,9.2 L10.4,12 L7.2,14.8 M12.2,14.8 H16.6";
    private const string CodeData =
        "M8.4,7.2 L3.6,12 L8.4,16.8 M15.6,7.2 L20.4,12 L15.6,16.8 M13.6,5.6 L10.4,18.4";
    private const string WandData =
        "M4.2,19.8 L15.4,8.6 M14.6,4.2 L15.4,6.4 L17.6,7.2 L15.4,8 L14.6,10.2 L13.8,8 L11.6,7.2 L13.8,6.4 Z M19,12.2 L19.6,13.8 L21.2,14.4 L19.6,15 L19,16.6 L18.4,15 L16.8,14.4 L18.4,13.8 Z";
    private const string MoonData =
        "M19.4,14.6 A7.8,7.8 0 1 1 9.4,4.6 A6.2,6.2 0 0 0 19.4,14.6 Z";
    private const string MusicData =
        "M9.4,16.4 V6.4 L18.8,4.6 V14.6 M6.8,17.4 A2.2,1.8 0 1 0 11.2,17.4 A2.2,1.8 0 1 0 6.8,17.4 Z M16.2,15.6 A2.2,1.8 0 1 0 20.6,15.6 A2.2,1.8 0 1 0 16.2,15.6 Z";
    private const string HeadphonesData =
        "M4.4,13.6 V12 A7.6,7.6 0 0 1 19.6,12 V13.6 M4.4,13.4 H6.8 V18.8 H4.4 Z M17.2,13.4 H19.6 V18.8 H17.2 Z";
    private const string BrushData =
        "M18.6,4.2 L19.8,5.4 L11.2,14 L9.2,12 Z M9.2,12 C7.2,12.4 5.6,14 5.4,16.2 C5.2,17.8 4.2,19 3.6,19.4 C6.4,20 9.6,19.4 10.8,17.2 C11.4,16 11.4,14.8 11.2,14";
    private const string BookData =
        "M12,6.2 C10,4.8 6.8,4.4 3.8,5.2 V18.2 C6.8,17.4 10,17.8 12,19.2 C14,17.8 17.2,17.4 20.2,18.2 V5.2 C17.2,4.4 14,4.8 12,6.2 Z M12,6.2 V19.2";
    private const string CapData =
        "M2.8,9.8 L12,5.4 L21.2,9.8 L12,14.2 Z M6.2,11.6 V16.4 C8.2,18 15.8,18 17.8,16.4 V11.6 M20.6,10.2 V15.4";
    private const string BriefcaseData =
        "M3.8,8.2 H20.2 V18.8 H3.8 Z M8.8,8.2 V5.8 H15.2 V8.2 M3.8,12.8 H20.2";
    private const string GameData =
        "M5.4,8.6 H18.6 C20.2,8.6 21.2,10.2 20.8,12.2 L19.8,16.8 C19.4,18.2 17.8,18.8 16.6,17.8 L14.4,15.8 H9.6 L7.4,17.8 C6.2,18.8 4.6,18.2 4.2,16.8 L3.2,12.2 C2.8,10.2 3.8,8.6 5.4,8.6 Z M7.8,11.2 V14.2 M6.3,12.7 H9.3 M15.4,11.8 H15.5 M17.2,13.4 H17.3";
    private const string GlobeData =
        "M12,3.6 A8.4,8.4 0 1 0 12,20.4 A8.4,8.4 0 1 0 12,3.6 Z M3.8,12 H20.2 M12,3.6 C9.2,6.8 9.2,17.2 12,20.4 C14.8,17.2 14.8,6.8 12,3.6";
    private const string BoltData =
        "M13.2,2.8 L5.2,13.2 H11.4 L10.6,21.2 L18.8,10.8 H12.6 Z";
    private const string StarData =
        "M12,3.2 L14.7,8.7 L20.8,9.6 L16.4,13.9 L17.4,20 L12,17.1 L6.6,20 L7.6,13.9 L3.2,9.6 L9.3,8.7 Z";
    private const string HeartData =
        "M12,20 C12,20 3.8,14.8 3.8,8.8 C3.8,5.9 6,4 8.6,4 C10.2,4 11.4,4.9 12,6.1 C12.6,4.9 13.8,4 15.4,4 C18,4 20.2,5.9 20.2,8.8 C20.2,14.8 12,20 12,20 Z";
    private const string FlameData =
        "M12,2.8 C14.8,6.4 18.4,9.6 18.4,14 C18.4,17.6 15.6,20.4 12,20.4 C8.4,20.4 5.6,17.6 5.6,14 C5.6,11.2 7.2,8.8 8.8,7.4 C8.8,9.4 9.8,10.6 10.6,10.6 C10.4,7.6 11.2,5 12,2.8 Z";
    private const string TrayData =
        "M4.2,6.2 H19.8 L20.6,14.4 V18.6 H3.4 V14.4 Z M3.4,14.4 H8.6 L10,16.4 H14 L15.4,14.4 H20.6";
    private const string WrenchData =
        "M14.8,4.6 A4.6,4.6 0 0 0 11.4,11.2 L4.8,17.8 A1.6,1.6 0 0 0 7,20 L13.6,13.4 A4.6,4.6 0 0 0 20.2,10 L17.4,10.8 L15.2,8.6 L16,5.8 Z";
    private const string CameraData =
        "M3.6,7.6 H7.4 L9,5.4 H15 L16.6,7.6 H20.4 V18.6 H3.6 Z M12,10.2 A3.2,3.2 0 1 0 12,16.6 A3.2,3.2 0 1 0 12,10.2 Z";
    private const string BookmarkData =
        "M6.2,3.8 H17.8 V20.2 L12,16 L6.2,20.2 Z";

    public static Path Fill(string data, Brush brush, double size, double opacity = 1.0) => new()
    {
        Data = Geo(data),
        Fill = brush,
        Width = size,
        Height = size,
        Stretch = Stretch.Uniform,
        Opacity = opacity,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static Path Stroke(string data, Brush brush, double size, double thickness = 0, double opacity = 1.0)
    {
        if (thickness <= 0)
        {
            thickness = size * 0.09;
        }

        return new Path
        {
            Data = Geo(data),
            Stroke = brush,
            StrokeThickness = thickness,
            Width = size,
            Height = size,
            Stretch = Stretch.Uniform,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Fill = null,
            Opacity = opacity,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static Grid Layer(double size, params UIElement[] children)
    {
        var grid = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in children)
        {
            grid.Children.Add(child);
        }

        return grid;
    }

    public static FrameworkElement Folder(Brush brush, double size) => Fill(FolderData, brush, size);

    public static FrameworkElement Clock(Brush brush, double size) =>
        Layer(size,
            Stroke(CircleData, brush, size, Math.Max(1, size * 0.075)),
            Stroke(ClockHandsData, brush, size, Math.Max(1, size * 0.08)));

    public static FrameworkElement Power(Brush brush, double size) =>
        Layer(size,
            Stroke(PowerStemData, brush, size, Math.Max(1.2, size * 0.09)),
            Stroke(PowerArcData, brush, size, Math.Max(1.2, size * 0.09)));

    public static FrameworkElement Preset(string name, Brush brush, double size)
    {
        var strokeWidth = Math.Max(1.15, size * 0.085);
        return name switch
        {
            "folder" => Folder(brush, size),
            "clock" => Clock(brush, size),
            "sparkles" => Fill(SparklesData, brush, size),
            "cpu" => Stroke(CpuData, brush, size, strokeWidth),
            "terminal" => Stroke(TerminalData, brush, size, strokeWidth),
            "code" => Stroke(CodeData, brush, size, strokeWidth),
            "wand" => Stroke(WandData, brush, size, strokeWidth),
            "moon" => Fill(MoonData, brush, size),
            "music" => Stroke(MusicData, brush, size, strokeWidth),
            "headphones" => Stroke(HeadphonesData, brush, size, strokeWidth),
            "brush" => Stroke(BrushData, brush, size, strokeWidth),
            "book" => Stroke(BookData, brush, size, strokeWidth),
            "cap" => Stroke(CapData, brush, size, strokeWidth),
            "briefcase" => Stroke(BriefcaseData, brush, size, strokeWidth),
            "game" => Stroke(GameData, brush, size, strokeWidth),
            "globe" => Stroke(GlobeData, brush, size, strokeWidth),
            "bolt" => Fill(BoltData, brush, size),
            "star" => Fill(StarData, brush, size),
            "heart" => Fill(HeartData, brush, size),
            "flame" => Fill(FlameData, brush, size),
            "tray" => Stroke(TrayData, brush, size, strokeWidth),
            "wrench" => Stroke(WrenchData, brush, size, strokeWidth),
            "camera" => Stroke(CameraData, brush, size, strokeWidth),
            "bookmark" => Fill(BookmarkData, brush, size),
            _ => Folder(brush, size)
        };
    }

    /// <summary>Renders a widget's custom icon (preset symbol, emoji, or image) with default fallback.</summary>
    public static FrameworkElement WidgetGlyph(WidgetStore store, WidgetItem item, Brush brush, double size)
    {
        var icon = item.Icon;
        if (icon != null && !string.IsNullOrWhiteSpace(icon.Value))
        {
            switch (icon.Kind)
            {
                case WidgetIconKind.Symbol:
                    return Preset(icon.Value, brush, size);

                case WidgetIconKind.Emoji:
                    return new TextBlock
                    {
                        Text = icon.Value,
                        FontFamily = EmojiFont,
                        FontSize = size * 0.92,
                        Foreground = brush,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextAlignment = TextAlignment.Center,
                        LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                        LineHeight = size + 2
                    };

                case WidgetIconKind.Image:
                    var bitmap = store.LoadIconImage(icon.Value);
                    if (bitmap != null)
                    {
                        var side = size + 2;
                        var img = new Image
                        {
                            Source = bitmap,
                            Width = side,
                            Height = side,
                            Stretch = Stretch.UniformToFill
                        };
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                        var radius = side * 0.24;
                        return new Border
                        {
                            Width = side,
                            Height = side,
                            CornerRadius = new CornerRadius(radius),
                            ClipToBounds = true,
                            Clip = new RectangleGeometry(new Rect(0, 0, side, side), radius, radius),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            Child = img
                        };
                    }

                    break;
            }
        }

        return item.Kind == WidgetKind.Folder ? Folder(brush, size) : Clock(brush, size);
    }

    public static FrameworkElement ChevronLeft(Brush brush, double size) => Stroke(ChevronLeftData, brush, size);
    public static FrameworkElement ChevronRight(Brush brush, double size) => Stroke(ChevronRightData, brush, size);
    public static FrameworkElement Plus(Brush brush, double size) => Stroke(PlusData, brush, size);
    public static FrameworkElement Check(Brush brush, double size) => Stroke(CheckData, brush, size);
    public static FrameworkElement Close(Brush brush, double size) => Stroke(CloseData, brush, size);
    public static FrameworkElement Pencil(Brush brush, double size) => Stroke(PencilData, brush, size);
    public static FrameworkElement EyeOff(Brush brush, double size) => Stroke(EyeOffData, brush, size * 0.95);
    public static FrameworkElement CheckCircle(Brush brush, double size) =>
        Layer(size, Stroke(CircleData, brush, size, Math.Max(1, size * 0.075)), Stroke(CheckData, brush, size, Math.Max(1, size * 0.09)));
    public static FrameworkElement Circle(Brush brush, double size) => Stroke(CircleData, brush, size, Math.Max(1, size * 0.075));
    public static FrameworkElement Search(Brush brush, double size) =>
        Layer(size, Stroke(SearchCircleData, brush, size, Math.Max(1, size * 0.095)), Stroke("M15.2,15.2 L20.4,20.4", brush, size, Math.Max(1, size * 0.095)));

    public static FrameworkElement Lock(Brush brush, double size, bool locked = true) =>
        Layer(size,
            Fill(LockBodyData, brush, size),
            Stroke(locked ? LockShackleData : UnlockShackleData, brush, size, Math.Max(1, size * 0.085)));

    public static FrameworkElement More(Brush brush, double size)
    {
        var canvas = new Canvas { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var diameter = size * 0.2;
        var gap = size * 0.13;
        var total = diameter * 3 + gap * 2;
        var start = (size - total) / 2;
        for (var i = 0; i < 3; i++)
        {
            var dot = new Ellipse { Width = diameter, Height = diameter, Fill = brush };
            Canvas.SetLeft(dot, start + i * (diameter + gap));
            Canvas.SetTop(dot, (size - diameter) / 2);
            canvas.Children.Add(dot);
        }

        return canvas;
    }

    public static FrameworkElement Tiles(Brush brush, double size)
    {
        var grid = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition());
        for (var i = 0; i < 4; i++)
        {
            var cell = new Border
            {
                Background = brush,
                CornerRadius = new CornerRadius(size * 0.09),
                Margin = new Thickness(size * 0.055)
            };
            Grid.SetColumn(cell, i % 2);
            Grid.SetRow(cell, i / 2);
            grid.Children.Add(cell);
        }

        return grid;
    }
}
