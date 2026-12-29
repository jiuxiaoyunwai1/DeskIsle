using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace DeskIsleWin;

/// <summary>Discovers Start Menu shortcuts, resolves icons, and launches applications.</summary>
public static class AppCatalog
{
    private static readonly ConcurrentDictionary<string, ImageSource?> IconCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly (string Name, string Exe)[] FallbackApps =
    {
        ("文件资源管理器", IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")),
        ("记事本", IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "notepad.exe")),
        ("计算器", IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "calc.exe")),
        ("画图", IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "mspaint.exe")),
        ("命令提示符", IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "cmd.exe"))
    };

    private static readonly string[] PreferredNames =
    {
        "Microsoft Edge", "Google Chrome", "文件资源管理器", "File Explorer", "记事本", "Notepad", "计算器",
        "Calculator", "画图", "Paint", "设置", "Settings", "终端", "Terminal", "Windows Terminal", "照片",
        "Photos", "Outlook", "邮件", "Mail", "时钟", "Clock", "Microsoft Store"
    };

    public static IEnumerable<string> StartMenuDirectories()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu) + @"\Programs";
        yield return Environment.GetFolderPath(Environment.SpecialFolder.StartMenu) + @"\Programs";
    }

    private static bool IsNoiseName(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.Contains("uninstall") || name.Contains("卸载") || lower.Contains("readme") ||
               lower.Contains("release notes") || lower.Contains("website") || lower.Contains("documentation") ||
               name.Contains("帮助") || lower.Contains(" help") || lower == "help";
    }

    public static List<AppShortcut> Installed()
    {
        var result = new List<AppShortcut>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var dir in StartMenuDirectories())
        {
            if (!Directory.Exists(dir))
            {
                continue;
            }

            try
            {
                foreach (var file in Directory.EnumerateFiles(dir, "*.lnk", SearchOption.AllDirectories))
                {
                    var shortcut = CreateShortcut(file);
                    if (shortcut == null || IsNoiseName(shortcut.Name))
                    {
                        continue;
                    }

                    if (seen.Add(shortcut.Id))
                    {
                        result.Add(shortcut);
                    }
                }
            }
            catch
            {
                // An unreadable Start Menu folder must not prevent the catalogue from loading.
            }
        }

        foreach (var (name, exe) in FallbackApps)
        {
            if (!File.Exists(exe))
            {
                continue;
            }

            var existing = result.FirstOrDefault(a =>
                string.Equals(a.Target, exe, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
            {
                continue;
            }

            var shortcut = CreateShortcut(exe, name);
            if (shortcut != null && seen.Add(shortcut.Id))
            {
                result.Add(shortcut);
            }
        }

        var culture = CultureInfo.GetCultureInfo("zh-CN");
        return result.OrderBy(a => a.Name, StringComparer.Create(culture, true)).ToList();
    }

    /// <summary>Builds a shortcut from a path the user dropped or picked (.lnk/.exe/.url/.cmd/.bat).</summary>
    public static AppShortcut? CreateShortcut(string rawPath, string? displayName = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return null;
            }

            var path = IOPath.GetFullPath(rawPath.Trim().Trim('"'));
            if (!File.Exists(path))
            {
                return null;
            }

            var ext = IOPath.GetExtension(path).ToLowerInvariant();
            if (ext != ".lnk" && ext != ".exe" && ext != ".url" && ext != ".cmd" && ext != ".bat")
            {
                return null;
            }

            var target = ext == ".lnk" ? ResolveTarget(path) : ext == ".exe" ? path : "";
            var name = string.IsNullOrWhiteSpace(displayName) ? IOPath.GetFileNameWithoutExtension(path) : displayName!;
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var id = !string.IsNullOrEmpty(target) ? "exe:" + target.ToLowerInvariant() : "file:" + path.ToLowerInvariant();
            return new AppShortcut(id, path, target, name);
        }
        catch
        {
            return null;
        }
    }

    private static string ResolveTarget(string lnkPath)
    {
        try
        {
            var type = Type.GetTypeFromProgID("WScript.Shell");
            if (type == null)
            {
                return "";
            }

            dynamic shell = Activator.CreateInstance(type)!;
            try
            {
                dynamic link = shell.CreateShortcut(lnkPath);
                string target = (string)link.TargetPath;
                return string.IsNullOrEmpty(target) ? "" : target;
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }
        catch
        {
            return "";
        }
    }

    public static ImageSource? IconFor(AppShortcut app)
    {
        try
        {
            var path = File.Exists(app.Path) ? app.Path : app.Target;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                path = app.Path;
            }

            return IconForPath(path);
        }
        catch
        {
            return null;
        }
    }

    public static ImageSource? IconForPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        return IconCache.GetOrAdd(path, ExtractIcon);
    }

    /// <summary>Launches an application; returns null on success or a human-readable error.</summary>
    public static string? Launch(AppShortcut app)
    {
        var target = app.Resolved;
        if (target == null)
        {
            return "应用可能已被移除。请在文件夹中重新添加。";
        }

        try
        {
            var info = new ProcessStartInfo
            {
                FileName = target,
                UseShellExecute = true
            };
            if (!target.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
            {
                var dir = IOPath.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir))
                {
                    info.WorkingDirectory = dir;
                }
            }

            Process.Start(info);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    public static void ShowInExplorer(AppShortcut app)
    {
        try
        {
            var target = File.Exists(app.Path) ? app.Path : app.Resolved;
            if (string.IsNullOrEmpty(target) || !File.Exists(target))
            {
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{target}\"",
                UseShellExecute = true
            });
        }
        catch
        {
            // Nothing sensible to do if Explorer cannot be started.
        }
    }

    public static List<AppShortcut> PickDefaults(IReadOnlyList<AppShortcut> catalog, int count)
    {
        var chosen = new List<AppShortcut>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var preferred in PreferredNames)
        {
            var match = catalog.FirstOrDefault(a =>
                !used.Contains(a.Id) && string.Equals(a.Name, preferred, StringComparison.OrdinalIgnoreCase));
            match ??= catalog.FirstOrDefault(a =>
                !used.Contains(a.Id) && a.Name.IndexOf(preferred, StringComparison.OrdinalIgnoreCase) >= 0);
            if (match != null)
            {
                chosen.Add(match);
                used.Add(match.Id);
                if (chosen.Count >= count)
                {
                    break;
                }
            }
        }

        foreach (var app in catalog)
        {
            if (chosen.Count >= count)
            {
                break;
            }

            if (used.Add(app.Id))
            {
                chosen.Add(app);
            }
        }

        return chosen.Take(count).ToList();
    }

    // ---- icon extraction -------------------------------------------------

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [ComImport]
    [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IImageList
    {
        [PreserveSig] int Add(IntPtr hbmImage, IntPtr hbmMask, out int pi);
        [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, out int pi);
        [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
        [PreserveSig] int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
        [PreserveSig] int AddMasked(IntPtr hbmImage, int crMask, out int pi);
        [PreserveSig] int Draw(IntPtr pimldp);
        [PreserveSig] int Remove(int i);
        [PreserveSig] int GetIcon(int i, int flags, out IntPtr picon);
    }

    private const uint SHGFI_ICON = 0x100;
    private const uint SHGFI_LARGEICON = 0x0;
    private const uint SHGFI_SYSICONINDEX = 0x4000;
    private const int SHIL_EXTRALARGE = 0x2;
    private const int SHIL_JUMBO = 0x4;
    private const int ILD_TRANSPARENT = 0x1;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("shell32.dll")]
    private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private static ImageSource? ExtractIcon(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var info = new SHFILEINFO();
            var result = SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), SHGFI_SYSICONINDEX);
            IntPtr hicon = IntPtr.Zero;
            if (result != IntPtr.Zero)
            {
                hicon = IconFromImageList(info.iIcon, SHIL_JUMBO);
                if (hicon == IntPtr.Zero)
                {
                    hicon = IconFromImageList(info.iIcon, SHIL_EXTRALARGE);
                }
            }

            if (hicon == IntPtr.Zero)
            {
                var info2 = new SHFILEINFO();
                result = SHGetFileInfo(path, 0, ref info2, (uint)Marshal.SizeOf<SHFILEINFO>(), SHGFI_ICON | SHGFI_LARGEICON);
                if (result != IntPtr.Zero)
                {
                    hicon = info2.hIcon;
                }
            }

            if (hicon != IntPtr.Zero)
            {
                var source = Imaging.CreateBitmapSourceFromHIcon(hicon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                DestroyIcon(hicon);
                return source;
            }

            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (icon != null)
            {
                var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                return source;
            }
        }
        catch
        {
            // Fall through to a placeholder drawn by the UI.
        }

        return null;
    }

    private static IntPtr IconFromImageList(int index, int listKind)
    {
        try
        {
            var iid = typeof(IImageList).GUID;
            var hr = SHGetImageList(listKind, ref iid, out IImageList? imageList);
            if (hr != 0 || imageList == null)
            {
                return IntPtr.Zero;
            }

            try
            {
                imageList.GetIcon(index, ILD_TRANSPARENT, out var hicon);
                return hicon;
            }
            finally
            {
                Marshal.FinalReleaseComObject(imageList);
            }
        }
        catch
        {
            return IntPtr.Zero;
        }
    }
}

public static class DefaultLibrary
{
    public static Library Create()
    {
        var catalog = AppCatalog.Installed();
        var folder = new WidgetItem
        {
            Id = Guid.NewGuid(),
            Kind = WidgetKind.Folder,
            Title = "常用应用",
            Size = WidgetSize.Medium,
            Palette = Palette.Frost
        };
        folder.Add(AppCatalog.PickDefaults(catalog, 8));
        return new Library { Widgets = { folder } };
    }
}
