namespace DeskIsleWin;

/// <summary>Small vector icons drawn as WPF geometries so no icon font is required.</summary>
public static class Icons
{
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
