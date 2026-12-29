using System.Windows.Automation;

namespace DeskIsleWin;

public static class VisualTreeUtil
{
    public static List<T> FindAll<T>(DependencyObject root) where T : DependencyObject
    {
        var result = new List<T>();
        if (root == null)
        {
            return result;
        }

        Collect(root, result);
        return result;
    }

    private static void Collect<T>(DependencyObject node, List<T> result) where T : DependencyObject
    {
        if (node is T match)
        {
            result.Add(match);
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child != null)
            {
                Collect(child, result);
            }
        }
    }

    public static T? FindByAutomationName<T>(DependencyObject root, string name) where T : FrameworkElement =>
        FindAll<T>(root).FirstOrDefault(e =>
            string.Equals(AutomationProperties.GetName(e), name, StringComparison.Ordinal));

    public static IEnumerable<string> AllText(DependencyObject root) =>
        FindAll<TextBlock>(root).Select(t => t.Text);

    /// <summary>DIP-to-device scale of the visual the element is currently displayed on.</summary>
    public static double DpiScale(Visual visual)
    {
        try
        {
            var dpi = VisualTreeHelper.GetDpi(visual);
            return dpi.DpiScaleX;
        }
        catch
        {
            return 1.0;
        }
    }
}

/// <summary>Windows 11 style switch (the original uses SwiftUI's compact switch).</summary>
public sealed class ToggleSwitch : ToggleButton
{
    private readonly Border _track;
    private readonly Ellipse _thumb;

    public ToggleSwitch()
    {
        Template = Theme.FlatToggleButtonTemplate;
        Background = Brushes.Transparent;
        FocusVisualStyle = null;
        IsTabStop = false;
        Cursor = Cursors.Hand;
        Width = 38;
        Height = 22;
        IsThreeState = false;

        _track = new Border
        {
            Width = 38,
            Height = 22,
            CornerRadius = new CornerRadius(11),
            Background = Theme.Brush(0xD9DDE5)
        };
        _thumb = new Ellipse
        {
            Width = 18,
            Height = 18,
            Fill = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(2, 0, 0, 0)
        };
        _track.Child = _thumb;
        Content = _track;

        Checked += (_, _) => UpdateVisual();
        Unchecked += (_, _) => UpdateVisual();
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        var on = IsChecked == true;
        _track.Background = on ? Theme.Brush(Theme.AppBlue) : Theme.Brush(0xD9DDE5);
        _thumb.Margin = new Thickness(on ? 18 : 2, 0, 0, 0);
    }
}

public static class Ui
{
    public static MenuItem MenuItem(string header, Action click, bool checkable = false, bool isChecked = false)
    {
        var item = new MenuItem { Header = header, IsCheckable = checkable, IsChecked = isChecked };
        item.Click += (_, _) => click();
        return item;
    }

    public static void OpenContextMenu(ContextMenu menu, UIElement target, PlacementMode placement = PlacementMode.Bottom)
    {
        menu.PlacementTarget = target;
        menu.Placement = placement;
        menu.IsOpen = true;
    }

    /// <summary>Soft grey secondary button ("取消", "浏览…").</summary>
    public static Button SecondaryButton(string text, Action click, string? automationName = null, double height = 30)
    {
        var button = new Button
        {
            Content = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = Theme.Brush(0xEEF0F3),
                Padding = new Thickness(14, 0, 14, 0),
                Height = height,
                Child = new TextBlock
                {
                    Text = text,
                    FontSize = 13,
                    FontFamily = Theme.UiFont,
                    Foreground = Theme.Brush(Theme.InkForeground),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            },
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            Height = height,
            Cursor = Cursors.Hand,
            FocusVisualStyle = null,
            IsTabStop = false
        };
        button.Click += (_, _) => click();
        if (!string.IsNullOrEmpty(automationName))
        {
            AutomationProperties.SetName(button, automationName);
        }

        return button;
    }

    /// <summary>App icon image with a coloured-initial fallback.</summary>
    public static FrameworkElement AppIconVisual(AppShortcut app, double side)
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
                Text = string.IsNullOrWhiteSpace(app.Name) ? "?" : app.Name.Substring(0, 1).ToUpperInvariant(),
                FontSize = side * 0.42,
                FontWeight = FontWeights.SemiBold,
                FontFamily = Theme.UiFont,
                Foreground = Theme.Brush(Theme.AppBlue),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    /// <summary>Flat hover-able button used for list rows and icon buttons.</summary>
    public static Button FlatButton(object content, Action click, string? automationName = null, bool handCursor = true)
    {
        var button = new Button
        {
            Content = content,
            Template = Theme.FlatButtonTemplate,
            Background = Brushes.Transparent,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            Cursor = handCursor ? Cursors.Hand : Cursors.Arrow,
            FocusVisualStyle = null,
            IsTabStop = false
        };
        button.Click += (_, _) => click();
        if (!string.IsNullOrEmpty(automationName))
        {
            AutomationProperties.SetName(button, automationName);
        }

        return button;
    }
}
