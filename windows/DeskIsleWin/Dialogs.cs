using System.Windows.Automation;

namespace DeskIsleWin;

/// <summary>Small custom modal dialogs (rename prompt / destructive confirmation).</summary>
public static class Dialogs
{
    private const double DialogMargin = 18;

    /// <summary>Set while automated checks run so modal dialogs do not steal foreground focus.</summary>
    public static bool SuppressActivation { get; set; }

    private static Window CreateWindow(Window? owner, double innerWidth)
    {
        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.Height,
            Width = innerWidth + 2 * DialogMargin,
            ShowActivated = !SuppressActivation,
            ShowInTaskbar = false,
            WindowStartupLocation = owner != null && owner.IsLoaded ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            FontFamily = Theme.UiFont,
            Icon = Assets.WindowIcon
        };
        if (owner != null && owner.IsLoaded)
        {
            window.Owner = owner;
        }

        return window;
    }

    private static FrameworkElement Wrap(Window window, UIElement inner)
    {
        var panel = new Border
        {
            Margin = new Thickness(DialogMargin),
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
        window.Content = panel;
        return panel;
    }

    public static string? Prompt(Window? owner, string title, string initial, string okLabel = "保存", int maxLength = 40)
    {
        var window = CreateWindow(owner, 400);
        string? result = null;

        var heading = new TextBlock
        {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground)
        };
        heading.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try
                {
                    window.DragMove();
                }
                catch
                {
                    // DragMove can throw when the button is already released.
                }
            }
        };

        var textBox = new TextBox
        {
            Text = initial,
            FontSize = 14,
            FontFamily = Theme.UiFont,
            Padding = new Thickness(9, 6, 9, 6),
            Background = Theme.Brush(0xF3F4F7),
            Foreground = Theme.Brush(Theme.InkForeground),
            BorderBrush = Theme.Brush(0xD5D9E2),
            BorderThickness = new Thickness(1),
            MaxLength = maxLength,
            VerticalContentAlignment = VerticalAlignment.Center,
            CaretBrush = Theme.Brush(Theme.InkForeground),
            Margin = new Thickness(0, 14, 0, 0),
            Height = 36
        };
        AutomationProperties.SetName(textBox, "名称");

        void Accept()
        {
            result = textBox.Text.Trim();
            window.DialogResult = true;
        }

        var cancel = Ui.SecondaryButton("取消", () => window.DialogResult = false, "取消", 32);
        var save = Theme.AccentButton(okLabel, Accept, 13, 32, null, okLabel);
        save.Margin = new Thickness(10, 0, 0, 0);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 18, 0, 0)
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);

        var stack = new StackPanel { Margin = new Thickness(24, 22, 24, 22) };
        stack.Children.Add(heading);
        stack.Children.Add(textBox);
        stack.Children.Add(buttons);

        Wrap(window, stack);

        window.Loaded += (_, _) =>
        {
            textBox.Focus();
            Keyboard.Focus(textBox);
            textBox.SelectAll();
        };
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                window.DialogResult = false;
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                Accept();
                e.Handled = true;
            }
        };

        window.ShowDialog();
        return result;
    }

    public static bool Confirm(Window? owner, string title, string message, string confirmLabel = "删除")
    {
        var window = CreateWindow(owner, 400);
        var result = false;

        var heading = new TextBlock
        {
            Text = title,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        heading.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                try
                {
                    window.DragMove();
                }
                catch
                {
                }
            }
        };

        var body = new TextBlock
        {
            Text = message,
            FontSize = 13,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(Theme.SecondaryText),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 0),
            LineHeight = 20
        };

        var cancel = Ui.SecondaryButton("取消", () => window.DialogResult = false, "取消", 32);
        var confirm = Theme.AccentButton(confirmLabel, () =>
        {
            result = true;
            window.DialogResult = true;
        }, 13, 32, null, confirmLabel, Theme.Brush(0xE5484D));
        confirm.Margin = new Thickness(10, 0, 0, 0);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 18, 0, 0)
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);

        var stack = new StackPanel { Margin = new Thickness(24, 22, 24, 22) };
        stack.Children.Add(heading);
        stack.Children.Add(body);
        stack.Children.Add(buttons);

        Wrap(window, stack);
        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                window.DialogResult = false;
                e.Handled = true;
            }
        };
        window.Loaded += (_, _) => cancel.Focus();

        window.ShowDialog();
        return result;
    }
}
