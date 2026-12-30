using System.Windows.Automation;
using Microsoft.Win32;

namespace DeskIsleWin;

/// <summary>Small custom modal dialogs (rename prompt / destructive confirmation / icon picker).</summary>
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

    public static void PickWidgetIcon(Window? owner, WidgetStore store, WidgetItem item)
    {
        var window = CreateWindow(owner, 356);
        var stack = new StackPanel { Margin = new Thickness(20, 18, 20, 18) };

        // Header row
        var header = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var heading = new TextBlock
        {
            Text = "自定义图标",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            FontFamily = Theme.DisplayFont,
            Foreground = Theme.Brush(Theme.InkForeground),
            VerticalAlignment = VerticalAlignment.Center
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
        header.Children.Add(heading);

        var errorText = new TextBlock
        {
            FontSize = 11.5,
            FontFamily = Theme.UiFont,
            Foreground = Theme.Brush(0xD93025),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
            Visibility = Visibility.Collapsed
        };

        if (item.Icon != null)
        {
            var reset = Theme.TextButton("恢复默认", () =>
            {
                store.SetIcon(item.Id, null);
                window.DialogResult = true;
            }, 12, 26, "恢复默认");
            Grid.SetColumn(reset, 1);
            header.Children.Add(reset);
        }

        stack.Children.Add(header);

        // 24 preset vector icons (6x4 grid)
        var grid = new UniformGrid { Columns = 6, Margin = new Thickness(0, 0, 0, 12) };
        var defaultPreset = item.Kind.DefaultIconPreset();
        foreach (var preset in WidgetIcon.Presets)
        {
            var presetName = preset;
            var active = item.Icon == null
                ? string.Equals(presetName, defaultPreset, StringComparison.Ordinal)
                : item.Icon.Kind == WidgetIconKind.Symbol && string.Equals(item.Icon.Value, presetName, StringComparison.Ordinal);

            var cell = new Border
            {
                Height = 36,
                Margin = new Thickness(3),
                CornerRadius = new CornerRadius(8),
                Background = active ? Theme.Brush(Theme.AppBlue, 0.14) : Theme.Brush(0xF3F4F7),
                BorderBrush = active ? Theme.Brush(Theme.AppBlue) : Brushes.Transparent,
                BorderThickness = new Thickness(active ? 1.5 : 0),
                Child = Icons.Preset(presetName, Theme.Brush(active ? Theme.AppBlue : Theme.InkForeground), 16)
            };
            var btn = Ui.FlatButton(cell, () =>
            {
                var next = string.Equals(presetName, defaultPreset, StringComparison.Ordinal)
                    ? null
                    : WidgetIcon.Symbol(presetName);
                store.SetIcon(item.Id, next);
                window.DialogResult = true;
            }, "图标-" + presetName);
            btn.ToolTip = presetName;
            grid.Children.Add(btn);
        }

        stack.Children.Add(grid);

        stack.Children.Add(new Border
        {
            Height = 1,
            Background = Theme.Brush(Theme.Hairline),
            Margin = new Thickness(0, 0, 0, 12),
            SnapsToDevicePixels = true
        });

        // Emoji / character input row
        var emojiRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        emojiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        emojiRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var emojiBox = new TextBox
        {
            Text = item.Icon is { Kind: WidgetIconKind.Emoji } ? item.Icon.Value : "",
            FontSize = 13.5,
            FontFamily = new FontFamily("Segoe UI Emoji, Segoe UI Variable Text, Microsoft YaHei UI"),
            Padding = new Thickness(9, 5, 9, 5),
            Background = Theme.Brush(0xF3F4F7),
            Foreground = Theme.Brush(Theme.InkForeground),
            BorderBrush = Theme.Brush(0xD5D9E2),
            BorderThickness = new Thickness(1),
            VerticalContentAlignment = VerticalAlignment.Center,
            Height = 32,
            ToolTip = "输入 Emoji 或字符，例如 🤖、🌙、🎵"
        };
        AutomationProperties.SetName(emojiBox, "输入 Emoji 或字符");
        emojiRow.Children.Add(emojiBox);

        void ApplyEmoji()
        {
            var trimmed = emojiBox.Text.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return;
            }

            var element = StringInfo.GetNextTextElement(trimmed);
            if (string.IsNullOrEmpty(element))
            {
                return;
            }

            store.SetIcon(item.Id, WidgetIcon.Emoji(element));
            window.DialogResult = true;
        }

        var applyBtn = Theme.AccentButton("应用", ApplyEmoji, 12.5, 32, null, "应用 Emoji");
        applyBtn.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(applyBtn, 1);
        emojiRow.Children.Add(applyBtn);
        stack.Children.Add(emojiRow);

        // Local image picker button + close button
        var footerRow = new Grid();
        footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var pickImage = Ui.SecondaryButton("选择本地图片…", () =>
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择组件图标图片",
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico;*.webp|所有文件|*.*",
                Multiselect = false
            };
            if (dlg.ShowDialog(window) != true)
            {
                return;
            }

            try
            {
                store.SetCustomImageIcon(item.Id, dlg.FileName);
                window.DialogResult = true;
            }
            catch (Exception ex)
            {
                errorText.Text = ex.Message;
                errorText.Visibility = Visibility.Visible;
            }
        }, "选择本地图片", 32);
        pickImage.HorizontalAlignment = HorizontalAlignment.Stretch;
        footerRow.Children.Add(pickImage);

        var closeBtn = Ui.SecondaryButton("关闭", () => window.DialogResult = false, "关闭", 32);
        closeBtn.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(closeBtn, 1);
        footerRow.Children.Add(closeBtn);

        stack.Children.Add(footerRow);
        stack.Children.Add(errorText);

        Wrap(window, stack);

        window.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                window.DialogResult = false;
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && emojiBox.IsKeyboardFocusWithin)
            {
                ApplyEmoji();
                e.Handled = true;
            }
        };

        window.ShowDialog();
    }
}
