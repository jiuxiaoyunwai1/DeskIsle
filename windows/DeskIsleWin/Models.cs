namespace DeskIsleWin;

public enum WidgetKind
{
    Folder = 0,
    Clock = 1
}

public enum WidgetIconKind
{
    Symbol = 0,
    Emoji = 1,
    Image = 2
}

public sealed class WidgetIcon : IEquatable<WidgetIcon>
{
    public WidgetIconKind Kind { get; set; } = WidgetIconKind.Symbol;
    public string Value { get; set; } = "";

    public WidgetIcon()
    {
    }

    public WidgetIcon(WidgetIconKind kind, string value)
    {
        Kind = kind;
        Value = value;
    }

    public static WidgetIcon Symbol(string name) => new(WidgetIconKind.Symbol, name);
    public static WidgetIcon Emoji(string text) => new(WidgetIconKind.Emoji, text);
    public static WidgetIcon Image(string filename) => new(WidgetIconKind.Image, filename);

    public static readonly string[] Presets =
    {
        "folder", "sparkles", "cpu", "terminal",
        "code", "wand", "moon", "music",
        "headphones", "brush", "book", "cap",
        "briefcase", "game", "globe", "bolt",
        "star", "heart", "flame", "clock",
        "tray", "wrench", "camera", "bookmark"
    };

    public bool Equals(WidgetIcon? other) =>
        other is not null && Kind == other.Kind && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => Equals(obj as WidgetIcon);

    public override int GetHashCode() => HashCode.Combine(Kind, Value ?? "");
}

public enum WidgetSize
{
    Small = 0,
    Medium = 1,
    Large = 2
}

public enum Palette
{
    Frost = 0,
    Ink = 1,
    Blue = 2,
    Mint = 3,
    Lilac = 4,
    Rose = 5
}

public static class ModelExtensions
{
    public static string DisplayName(this WidgetKind kind) =>
        kind == WidgetKind.Folder ? "桌面文件夹" : "时钟与日期";

    public static string DefaultIconPreset(this WidgetKind kind) =>
        kind == WidgetKind.Folder ? "folder" : "clock";

    public static string DisplayName(this WidgetSize size) => size switch
    {
        WidgetSize.Small => "小",
        WidgetSize.Medium => "中",
        _ => "大"
    };

    public static double Width(this WidgetSize size) => size == WidgetSize.Small ? 184 : 384;
    public static double Height(this WidgetSize size) => size == WidgetSize.Large ? 384 : 184;
    public static int Capacity(this WidgetSize size) => size == WidgetSize.Large ? 16 : 8;

    public static string DisplayName(this Palette palette) => palette switch
    {
        Palette.Frost => "月白",
        Palette.Ink => "石墨",
        Palette.Blue => "晴空",
        Palette.Mint => "薄荷",
        Palette.Lilac => "藤紫",
        _ => "蜜桃"
    };
}

public static class DeskJson
{
    public static readonly JsonSerializerOptions Options = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}

/// <summary>
/// Saved position of a widget: monitor device name plus offsets (in 96-dpi
/// logical units) from the top-left of that monitor's work area.
/// </summary>
public sealed class Placement : IEquatable<Placement>
{
    public string Display { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }

    public Placement()
    {
    }

    public Placement(string display, double x, double y)
    {
        Display = display;
        X = x;
        Y = y;
    }

    public static Placement FromRect(string display, Rect faceRect, Rect workRect)
    {
        return new Placement(display, faceRect.Left - workRect.Left, faceRect.Top - workRect.Top);
    }

    public static Placement FromPixels(string display, double xPx, double yPx, double dpi)
    {
        var scale = dpi / 96.0;
        return new Placement(display, xPx / scale, yPx / scale);
    }

    public Rect ClampedLocalFrame(double workWidth, double workHeight, double width, double height)
    {
        var x = Math.Min(Math.Max(0, X), Math.Max(0, workWidth - width));
        var y = Math.Min(Math.Max(0, Y), Math.Max(0, workHeight - height));
        return new Rect(x, y, width, height);
    }

    /// <summary>
    /// Finds a free spot of <paramref name="width"/> × <paramref name="height"/> inside
    /// <paramref name="work"/>, avoiding <paramref name="occupied"/>. All rectangles use
    /// the same coordinate space and unit. Spots are tried left-to-right, top-to-bottom.
    /// </summary>
    public static Rect AvailableFrame(double width, double height, Rect work,
        IReadOnlyList<Rect> occupied, int cascadeIndex = -1, double gap = 16.0, double cascadeStep = 22.0)
    {
        const double tol = 0.01;

        var xs = new SortedSet<double> { work.Left + gap };
        foreach (var rect in occupied)
        {
            xs.Add(rect.Right + gap);
        }

        var ys = new SortedSet<double> { work.Top + gap };
        foreach (var rect in occupied)
        {
            ys.Add(rect.Bottom + gap);
        }

        foreach (var y in ys)
        {
            foreach (var x in xs)
            {
                var frame = new Rect(x, y, width, height);
                var inside = frame.Left >= work.Left - tol && frame.Top >= work.Top - tol &&
                             frame.Right <= work.Right + tol && frame.Bottom <= work.Bottom + tol;
                if (inside && !occupied.Any(other => Overlaps(other, frame)))
                {
                    return frame;
                }
            }
        }

        var count = cascadeIndex < 0 ? occupied.Count : cascadeIndex;
        var cascade = (count % 8 + 1) * cascadeStep;
        return new Rect(
            work.Left + Math.Min(cascade, Math.Max(work.Width - width, 0)),
            work.Top + Math.Min(cascade, Math.Max(work.Height - height, 0)),
            width, height);
    }

    public static bool Overlaps(Rect a, Rect b)
    {
        const double tol = 0.01;
        return a.Left < b.Right - tol && b.Left < a.Right - tol &&
               a.Top < b.Bottom - tol && b.Top < a.Bottom - tol;
    }

    public bool Equals(Placement? other) =>
        other is not null && string.Equals(Display, other.Display, StringComparison.OrdinalIgnoreCase) &&
        Math.Abs(X - other.X) < 0.01 && Math.Abs(Y - other.Y) < 0.01;

    public override bool Equals(object? obj) => Equals(obj as Placement);
    public override int GetHashCode() => HashCode.Combine(Display.ToLowerInvariant(), Math.Round(X, 2), Math.Round(Y, 2));
}

public sealed class AppShortcut : IEquatable<AppShortcut>
{
    public string Id { get; set; } = "";
    public string Path { get; set; } = "";
    public string Target { get; set; } = "";
    public string Name { get; set; } = "";

    public AppShortcut()
    {
    }

    public AppShortcut(string id, string path, string target, string name)
    {
        Id = id;
        Path = path;
        Target = target;
        Name = name;
    }

    /// <summary>The file that can actually be started right now, or null when it is gone.</summary>
    [JsonIgnore]
    public string? Resolved
    {
        get
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(Path) && File.Exists(Path))
                {
                    return Path;
                }

                if (!string.IsNullOrWhiteSpace(Target) && File.Exists(Target))
                {
                    return Target;
                }
            }
            catch
            {
                // Invalid characters in a stale path are treated as missing.
            }

            return null;
        }
    }

    [JsonIgnore]
    public string DisplayFileName =>
        string.IsNullOrEmpty(Path) ? Name : IOPath.GetFileName(Path);

    public bool Equals(AppShortcut? other) =>
        other is not null && string.Equals(Id, other.Id, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => Equals(obj as AppShortcut);

    public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Id ?? "");
}

public sealed class WidgetItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public WidgetKind Kind { get; set; } = WidgetKind.Folder;
    public string Title { get; set; } = "";
    public WidgetIcon? Icon { get; set; }
    public WidgetSize Size { get; set; } = WidgetSize.Medium;
    public Palette Palette { get; set; } = Palette.Frost;
    public bool ShowsLabels { get; set; } = true;
    public bool ShowsSeconds { get; set; }
    public bool Visible { get; set; } = true;
    public List<AppShortcut> Apps { get; set; } = new();
    public Placement? Placement { get; set; }

    [JsonIgnore]
    public int PageCount => Math.Max(1, (Apps.Count + Size.Capacity() - 1) / Size.Capacity());

    [JsonIgnore]
    public int Capacity => Size.Capacity();

    public List<AppShortcut> Page(int index)
    {
        var capacity = Size.Capacity();
        var page = Math.Min(Math.Max(index, 0), PageCount - 1);
        var start = page * capacity;
        return Apps.Skip(start).Take(Math.Min(Apps.Count - start, capacity)).ToList();
    }

    public void Add(IEnumerable<AppShortcut> incoming)
    {
        if (Kind != WidgetKind.Folder)
        {
            return;
        }

        var seen = new HashSet<string>(Apps.Select(a => a.Id), StringComparer.OrdinalIgnoreCase);
        foreach (var app in incoming)
        {
            if (!string.IsNullOrEmpty(app.Id) && seen.Add(app.Id))
            {
                Apps.Add(app);
            }
        }
    }

    /// <summary>Moves the source app to the destination's position (Swift original semantics).</summary>
    public bool Move(string sourceId, string destinationId)
    {
        var from = Apps.FindIndex(a => string.Equals(a.Id, sourceId, StringComparison.OrdinalIgnoreCase));
        var to = Apps.FindIndex(a => string.Equals(a.Id, destinationId, StringComparison.OrdinalIgnoreCase));
        if (from < 0 || to < 0 || from == to)
        {
            return false;
        }

        var moved = Apps[from];
        Apps.RemoveAt(from);
        to = Math.Min(to, Apps.Count);
        Apps.Insert(to, moved);
        return true;
    }

    public WidgetItem CloneForTest()
    {
        var json = JsonSerializer.Serialize(this, DeskJson.Options);
        return JsonSerializer.Deserialize<WidgetItem>(json, DeskJson.Options)!;
    }
}

public sealed class Library
{
    public List<WidgetItem> Widgets { get; set; } = new();
    public bool Locked { get; set; }
}
