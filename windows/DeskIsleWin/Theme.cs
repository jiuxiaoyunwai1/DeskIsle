namespace DeskIsleWin;

/// <summary>Colours, fonts and control templates lifted from the SwiftUI original.</summary>
public static class Theme
{
    public static readonly Color AppBlue = Hex(0x416DF6);
    public static readonly Color InkForeground = Hex(0x15203A);
    public static readonly Color SecondaryText = Hex(0x6B7280);
    public static readonly Color PanelBackground = Hex(0xFFFFFF);
    public static readonly Color SidebarBackground = Hex(0xF6F7FA);
    public static readonly Color DetailBackground = Hex(0xFCFCFD);
    public static readonly Color Hairline = Hex(0xE5E7EB);
    public static readonly Color ChipBackground = Hex(0xEEF0F4);

    public static readonly FontFamily UiFont = new("Segoe UI Variable Text, Microsoft YaHei UI, Segoe UI");
    public static readonly FontFamily DisplayFont = new("Segoe UI Variable Display, Microsoft YaHei UI, Segoe UI");
    public static readonly FontFamily TimeFont = new("Segoe UI Variable Display, Microsoft YaHei UI, Segoe UI");

    public static readonly ControlTemplate FlatButtonTemplate = (ControlTemplate)XamlReader.Parse(
        """
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         TargetType="{x:Type Button}">
          <ContentPresenter HorizontalAlignment="Stretch" VerticalAlignment="Stretch"/>
        </ControlTemplate>
        """);

    public static readonly ControlTemplate FlatToggleButtonTemplate = (ControlTemplate)XamlReader.Parse(
        """
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         TargetType="{x:Type ToggleButton}">
          <ContentPresenter HorizontalAlignment="Stretch" VerticalAlignment="Stretch"/>
        </ControlTemplate>
        """);

    public static Color Hex(uint value) =>
        Color.FromRgb((byte)((value >> 16) & 255), (byte)((value >> 8) & 255), (byte)(value & 255));

    public static Color WithAlpha(Color color, double alpha) =>
        Color.FromArgb((byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255), color.R, color.G, color.B);

    public static SolidColorBrush Brush(Color color, double opacity = 1.0)
    {
        var brush = new SolidColorBrush(WithAlpha(color, opacity));
        brush.Freeze();
        return brush;
    }

    public static SolidColorBrush Brush(uint hex, double opacity = 1.0) => Brush(Hex(hex), opacity);

    public static (uint Top, uint Bottom) FaceHex(Palette palette) => palette switch
    {
        Palette.Frost => (0xFFFFFF, 0xE4EDF8),
        Palette.Ink => (0x394358, 0x151924),
        Palette.Blue => (0xDAF5FF, 0x90C4FF),
        Palette.Mint => (0xDFFDEE, 0x96E1D0),
        Palette.Lilac => (0xF4EAFF, 0xC9B2FF),
        _ => (0xFFEEE0, 0xFFB4C0)
    };

    public static uint ForegroundHex(Palette palette) => palette == Palette.Ink ? 0xFFFFFFu : 0x15203Au;

    public static uint AccentHex(Palette palette) => palette switch
    {
        Palette.Frost => 0x416DF6,
        Palette.Ink => 0xACC5FF,
        Palette.Blue => 0x1953A9,
        Palette.Mint => 0x147769,
        Palette.Lilac => 0x7041BF,
        _ => 0xAA385A
    };

    public static Color Foreground(Palette palette) => Hex(ForegroundHex(palette));
    public static Color Accent(Palette palette) => Hex(AccentHex(palette));

    public static LinearGradientBrush FaceBrush(Palette palette, double opacity)
    {
        var (top, bottom) = FaceHex(palette);
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops =
            {
                new GradientStop(WithAlpha(Hex(top), opacity), 0),
                new GradientStop(WithAlpha(Hex(bottom), opacity), 1)
            }
        };
        brush.Freeze();
        return brush;
    }

    public static LinearGradientBrush BlueButtonBrush()
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            GradientStops =
            {
                new GradientStop(Hex(0x416DF6), 0),
                new GradientStop(Hex(0x5A78F8), 1)
            }
        };
        brush.Freeze();
        return brush;
    }

    /// <summary>Blue pill / rounded button used in the manager and dialogs.</summary>
    public static Button AccentButton(string text, Action click, double fontSize = 13, double height = 32,
        UIElement? icon = null, string? automationName = null, Brush? background = null)
    {
        var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        if (icon != null)
        {
            if (icon is FrameworkElement fe)
            {
                fe.Margin = new Thickness(0, 0, 6, 0);
                fe.VerticalAlignment = VerticalAlignment.Center;
            }

            stack.Children.Add(icon);
        }

        stack.Children.Add(new TextBlock
        {
            Text = text,
            Foreground = Brushes.White,
            FontSize = fontSize,
            FontWeight = FontWeights.SemiBold,
            FontFamily = UiFont,
            VerticalAlignment = VerticalAlignment.Center
        });

        // Flat template ignores Background, so paint the pill through the content itself.
        var pill = new Border
        {
            CornerRadius = new CornerRadius(8),
            Background = background ?? BlueButtonBrush(),
            Padding = new Thickness(14, 0, 14, 0),
            Height = height,
            Child = stack
        };
        var button = new Button
        {
            Content = pill,
            Height = height,
            Padding = new Thickness(0),
            Template = FlatButtonTemplate,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false,
            Tag = "accent"
        };
        button.Click += (_, _) => click();
        if (!string.IsNullOrEmpty(automationName))
        {
            System.Windows.Automation.AutomationProperties.SetName(button, automationName);
        }

        return button;
    }

    public static Button TextButton(string text, Action click, double fontSize = 13, double height = 30,
        string? automationName = null, bool bold = false)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontFamily = UiFont,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = Brush(InkForeground),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        var button = new Button
        {
            Content = label,
            Template = FlatButtonTemplate,
            Height = height,
            Padding = new Thickness(10, 0, 10, 0),
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false
        };
        button.Click += (_, _) => click();
        if (!string.IsNullOrEmpty(automationName))
        {
            System.Windows.Automation.AutomationProperties.SetName(button, automationName);
        }

        return button;
    }
}

/// <summary>Loads images embedded as WPF resources.</summary>
public static class Assets
{
    private static BitmapImage? _windowIcon;
    private static BitmapImage? _lake;
    private static BitmapImage? _appIcon;

    public static BitmapImage Load(string name)
    {
        var uri = new Uri($"pack://application:,,,/Assets/{name}", UriKind.Absolute);
        var stream = Application.GetResourceStream(uri)?.Stream
                     ?? throw new FileNotFoundException("Missing embedded asset: " + name);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static BitmapImage AppIcon => _appIcon ??= Load("app.png");
    public static BitmapImage WindowIcon => _windowIcon ??= Load("app.ico");
    public static BitmapImage Lake => _lake ??= Load("lake.jpg");
}
