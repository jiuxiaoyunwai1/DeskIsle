namespace DeskIsleWin;

/// <summary>
/// Local JSON-backed library of widgets. Every mutation is debounced by 200 ms and
/// raises <see cref="Changed"/> so the desktop layer and manager window can refresh.
/// </summary>
public sealed class WidgetStore : IDisposable
{
    public Library Library { get; private set; }
    public string FilePath { get; }
    public string IconsDirectory { get; }
    public string? SaveError { get; private set; }

    public event Action? Changed;

    private readonly DispatcherTimer _saveTimer;
    private readonly Dictionary<string, BitmapSource> _iconCache = new(StringComparer.OrdinalIgnoreCase);
    private bool _dirty;
    private bool _frozen;
    private bool _disposed;

    public WidgetStore(string filePath, Func<Library> defaultFactory)
    {
        FilePath = filePath;
        IconsDirectory = IOPath.Combine(IOPath.GetDirectoryName(filePath) ?? Environment.CurrentDirectory, "icons");
        var problem = default(string);
        Library data;

        if (File.Exists(filePath))
        {
            try
            {
                var json = File.ReadAllText(filePath, Encoding.UTF8);
                data = JsonSerializer.Deserialize<Library>(json, DeskJson.Options) ?? new Library();
                Normalize(data);
            }
            catch (Exception)
            {
                data = defaultFactory();
                Normalize(data);
                var dir = IOPath.GetDirectoryName(filePath) ?? ".";
                var name = IOPath.GetFileNameWithoutExtension(filePath);
                var backup = IOPath.Combine(dir, $"{name}.{Guid.NewGuid():N}.bak");
                try
                {
                    Directory.CreateDirectory(dir);
                    if (File.Exists(filePath))
                    {
                        File.Move(filePath, backup, overwrite: false);
                    }

                    problem = $"原有配置无法读取，已备份至 {backup}";
                }
                catch (Exception ex)
                {
                    _frozen = true;
                    problem = $"无法备份原有配置，已暂停写入：{ex.Message}";
                }
            }
        }
        else
        {
            data = defaultFactory();
            Normalize(data);
        }

        Library = data;
        SaveError = problem;

        _saveTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            Save();
        };
    }

    private static void Normalize(Library data)
    {
        data.Widgets ??= new List<WidgetItem>();
        data.Widgets.RemoveAll(w => w == null);
        var seen = new HashSet<Guid>();
        foreach (var item in data.Widgets)
        {
            if (item.Id == Guid.Empty || !seen.Add(item.Id))
            {
                item.Id = Guid.NewGuid();
                seen.Add(item.Id);
            }

            item.Title ??= "";
            if (item.Icon != null && string.IsNullOrWhiteSpace(item.Icon.Value))
            {
                item.Icon = null;
            }

            item.Apps ??= new List<AppShortcut>();
            foreach (var app in item.Apps)
            {
                app.Id ??= "";
                app.Path ??= "";
                app.Target ??= "";
                app.Name ??= "";
            }
        }
    }

    public WidgetItem? Find(Guid id) => Library.Widgets.FirstOrDefault(w => w.Id == id);

    public BitmapSource? LoadIconImage(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        lock (_iconCache)
        {
            if (_iconCache.TryGetValue(name, out var cached))
            {
                return cached;
            }
        }

        var path = IOPath.IsPathRooted(name) ? name : IOPath.Combine(IconsDirectory, name);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            lock (_iconCache)
            {
                _iconCache[name] = bitmap;
            }

            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    public void SetIcon(Guid id, WidgetIcon? icon)
    {
        var previousImage = GetManagedImageName(id);
        Update(id, w => w.Icon = icon);
        CleanupUnusedImage(previousImage);
    }

    public void SetCustomImageIcon(Guid id, string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
        {
            throw new FileNotFoundException("找不到所选图片文件。", sourcePath);
        }

        BitmapImage source;
        try
        {
            source = new BitmapImage();
            source.BeginInit();
            source.CacheOption = BitmapCacheOption.OnLoad;
            source.UriSource = new Uri(IOPath.GetFullPath(sourcePath), UriKind.Absolute);
            source.EndInit();
            source.Freeze();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("无法读取所选图片，请选择有效的 PNG、JPG 或其他常见图片文件。", ex);
        }

        const int side = 128;
        var srcW = Math.Max(1.0, source.PixelWidth);
        var srcH = Math.Max(1.0, source.PixelHeight);
        var scale = Math.Max(side / srcW, side / srcH);
        var drawW = srcW * scale;
        var drawH = srcH * scale;
        var drawRect = new Rect((side - drawW) / 2.0, (side - drawH) / 2.0, drawW, drawH);

        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen())
        {
            dc.DrawImage(source, drawRect);
        }

        var rtb = new RenderTargetBitmap(side, side, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);
        rtb.Freeze();

        Directory.CreateDirectory(IconsDirectory);
        var filename = $"{Guid.NewGuid():N}.png";
        var destination = IOPath.Combine(IconsDirectory, filename);
        var temp = destination + ".tmp";

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            encoder.Save(fs);
        }

        File.Move(temp, destination, overwrite: true);

        lock (_iconCache)
        {
            _iconCache[filename] = rtb;
        }

        SetIcon(id, WidgetIcon.Image(filename));
    }

    private string? GetManagedImageName(Guid id)
    {
        var icon = Find(id)?.Icon;
        if (icon is { Kind: WidgetIconKind.Image } && !string.IsNullOrWhiteSpace(icon.Value) && !IOPath.IsPathRooted(icon.Value))
        {
            return icon.Value;
        }

        return null;
    }

    private void CleanupUnusedImage(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        var stillUsed = Library.Widgets.Any(w =>
            w.Icon is { Kind: WidgetIconKind.Image } &&
            string.Equals(w.Icon.Value, name, StringComparison.OrdinalIgnoreCase));
        if (stillUsed)
        {
            return;
        }

        lock (_iconCache)
        {
            _iconCache.Remove(name);
        }

        try
        {
            var path = IOPath.Combine(IconsDirectory, name);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort cleanup of replaced custom icon file.
        }
    }

    private void Mutated()
    {
        if (_disposed)
        {
            return;
        }

        _dirty = true;
        _saveTimer.Stop();
        _saveTimer.Start();
        Changed?.Invoke();
    }

    public void Save()
    {
        lock (this)
        {
            if (!_dirty || _frozen)
            {
                return;
            }

            try
            {
                var dir = IOPath.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var json = JsonSerializer.Serialize(Library, DeskJson.Options);
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                File.Move(temp, FilePath, overwrite: true);
                _dirty = false;
                if (SaveError != null && SaveError.StartsWith("保存失败", StringComparison.Ordinal))
                {
                    SaveError = null;
                }
            }
            catch (Exception ex)
            {
                SaveError = "保存失败：" + ex.Message;
            }
        }
    }

    public WidgetItem Update(Guid id, Action<WidgetItem> edit)
    {
        var item = Find(id);
        if (item == null)
        {
            return null!;
        }

        edit(item);
        Mutated();
        return item;
    }

    public Guid Create(WidgetKind kind)
    {
        var baseName = kind == WidgetKind.Folder ? "新建文件夹" : "时钟与日期";
        var name = baseName;
        var number = 2;
        while (Library.Widgets.Any(w => string.Equals(w.Title, name, StringComparison.Ordinal)))
        {
            name = $"{baseName} {number}";
            number++;
        }

        var item = new WidgetItem
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Title = name,
            Size = WidgetSize.Medium,
            Palette = kind == WidgetKind.Clock ? Palette.Ink : Palette.Frost
        };
        Library.Widgets.Add(item);
        Mutated();
        return item.Id;
    }

    public void Remove(Guid id)
    {
        var removedImage = GetManagedImageName(id);
        if (Library.Widgets.RemoveAll(w => w.Id == id) > 0)
        {
            Mutated();
            CleanupUnusedImage(removedImage);
        }
    }

    public void ToggleLock()
    {
        Library.Locked = !Library.Locked;
        Mutated();
    }

    public void SetPlacement(Guid id, Placement? placement)
    {
        var item = Find(id);
        if (item == null || Equals(item.Placement, placement))
        {
            return;
        }

        item.Placement = placement;
        Mutated();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _saveTimer.Stop();
        _disposed = true;
        Save();
    }
}
