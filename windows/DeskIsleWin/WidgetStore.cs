namespace DeskIsleWin;

/// <summary>
/// Local JSON-backed library of widgets. Every mutation is debounced by 200 ms and
/// raises <see cref="Changed"/> so the desktop layer and manager window can refresh.
/// </summary>
public sealed class WidgetStore : IDisposable
{
    public Library Library { get; private set; }
    public string FilePath { get; }
    public string? SaveError { get; private set; }

    public event Action? Changed;

    private readonly DispatcherTimer _saveTimer;
    private bool _dirty;
    private bool _frozen;
    private bool _disposed;

    public WidgetStore(string filePath, Func<Library> defaultFactory)
    {
        FilePath = filePath;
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
        if (Library.Widgets.RemoveAll(w => w.Id == id) > 0)
        {
            Mutated();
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
