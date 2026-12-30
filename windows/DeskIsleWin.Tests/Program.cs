using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows;
using DeskIsleWin;

namespace DeskIsleWin.Tests;

public static class Program
{
    private static int _failures;
    private static int _checks;

    private static void Check(bool condition, string name)
    {
        _checks++;
        if (!condition)
        {
            _failures++;
        }

        Console.WriteLine((condition ? "PASS  " : "FAIL  ") + name);
    }

    [STAThread]
    public static int Main()
    {
        Run("sizes and pages", TestPages);
        Run("move semantics", TestMove);
        Run("add dedupe", TestAdd);
        Run("placement clamping", TestPlacementClamp);
        Run("available frame layout", TestAvailableFrame);
        Run("json round trip", TestJson);
        Run("store save and reload", TestStore);
        Run("store corrupt configuration backup", TestCorrupt);
        Run("default library from Start Menu", TestDefaultLibrary);
        Run("palette definitions", TestPalettes);
        Run("custom widget icons and legacy json", TestCustomIcons);
        Run("launch-at-login startup store", TestLoginItem);

        Console.WriteLine();
        Console.WriteLine(_failures == 0
            ? $"ALL PASS ({_checks} checks)"
            : $"{_failures} FAILURE(S) of {_checks} checks");
        return _failures == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        Console.WriteLine($"--- {name} ---");
        try
        {
            test();
        }
        catch (Exception ex)
        {
            _checks++;
            _failures++;
            Console.WriteLine("FAIL  exception: " + ex);
        }
    }

    private static AppShortcut App(int i) => new("app" + i, "/fake/" + i + ".lnk", "", "App " + i);

    private static void TestPages()
    {
        Check(WidgetSize.Small.Width() == 184 && WidgetSize.Small.Height() == 184, "small is 184x184");
        Check(WidgetSize.Medium.Width() == 384 && WidgetSize.Medium.Height() == 184, "medium is 384x184");
        Check(WidgetSize.Large.Width() == 384 && WidgetSize.Large.Height() == 384, "large is 384x384");
        Check(WidgetSize.Small.Capacity() == 8 && WidgetSize.Medium.Capacity() == 8 && WidgetSize.Large.Capacity() == 16, "capacities 8/8/16");

        var item = new WidgetItem { Kind = WidgetKind.Folder, Title = "测试" };
        var apps = Enumerable.Range(0, 17).Select(App).ToList();
        Check(item.Page(3).Count == 0, "empty widget has empty pages");
        item.Add(apps);
        item.Add(apps.Take(10));
        Check(item.Apps.Count == 17, "duplicate apps are not added twice");
        Check(item.PageCount == 3, "17 apps on medium gives 3 pages");
        Check(item.Page(-1).Count == 8, "negative page clamps to first page");
        Check(item.Page(99).Count == 1, "page past the end clamps to last page");
        Check(item.Page(1).First().Id == apps[8].Id, "second medium page starts at app 8");
        Check(item.Page(2).Single().Id == apps[16].Id, "third medium page holds the 17th app");

        item.Size = WidgetSize.Large;
        Check(item.PageCount == 2, "17 apps on large gives 2 pages");
        Check(item.Page(0).Count == 16, "large first page holds 16");
        Check(item.Page(1).First().Id == apps[16].Id, "large second page starts at app 16");
    }

    private static void TestMove()
    {
        var item = new WidgetItem { Kind = WidgetKind.Folder, Title = "测试", Size = WidgetSize.Large };
        var apps = Enumerable.Range(0, 17).Select(App).ToList();
        item.Add(apps);
        Check(item.Page(1).First().Id == apps[16].Id, "large second page starts at app 16 before moving");
        Check(item.Move(apps[0].Id, apps[16].Id), "move first onto 17th");
        Check(item.Page(1).First().Id == apps[0].Id, "moved app lands at the destination index");
        Check(item.Move(apps[0].Id, apps[1].Id), "move the first app back before app 1");
        Check(item.Apps.Select(a => a.Id).SequenceEqual(apps.Select(a => a.Id)), "original order restored");
        Check(!item.Move(apps[0].Id, apps[0].Id), "moving onto itself is a no-op");
        Check(!item.Move("missing", apps[0].Id), "moving an unknown app is a no-op");
    }

    private static void TestAdd()
    {
        var folder = new WidgetItem { Kind = WidgetKind.Folder };
        var incoming = new List<AppShortcut> { App(1), App(1), App(2) };
        folder.Add(incoming);
        Check(folder.Apps.Count == 2, "incoming duplicates are collapsed");
        folder.Add(new[] { App(2), App(3) });
        Check(folder.Apps.Select(a => a.Id).SequenceEqual(new[] { "app1", "app2", "app3" }), "order preserved while deduping");

        var clock = new WidgetItem { Kind = WidgetKind.Clock };
        clock.Add(new[] { App(1) });
        Check(clock.Apps.Count == 0, "clocks never accept apps");
    }

    private static void TestPlacementClamp()
    {
        var placement = new Placement("DISPLAY1", -50, 9999);
        var frame = placement.ClampedLocalFrame(1440, 800, 384, 184);
        Check(Math.Abs(frame.X) < 0.001 && Math.Abs(frame.Y - (800 - 184)) < 0.001, "out-of-range placement is clamped");
        Check(frame.Width == 384 && frame.Height == 184, "frame keeps requested size");

        var centered = new Placement("DISPLAY1", 100, 120).ClampedLocalFrame(1440, 800, 384, 184);
        Check(centered.X == 100 && centered.Y == 120, "valid placement is untouched");
        var tiny = new Placement("DISPLAY1", 50, 50).ClampedLocalFrame(300, 150, 384, 184);
        Check(tiny.X == 0 && tiny.Y == 0, "oversized widget clamps to zero");
    }

    private static void TestAvailableFrame()
    {
        var sizes = new[] { WidgetSize.Medium, WidgetSize.Small, WidgetSize.Large, WidgetSize.Medium, WidgetSize.Small };
        var work = new Rect(0, 0, 1440, 800);
        var frames = new List<Rect>();
        foreach (var size in sizes)
        {
            var frame = Placement.AvailableFrame(size.Width(), size.Height(), work, frames);
            Check(frame.Left >= work.Left && frame.Top >= work.Top && frame.Right <= work.Right && frame.Bottom <= work.Bottom,
                $"{size} frame inside desktop");
            Check(!frames.Any(other => Placement.Overlaps(other, frame)), $"{size} frame avoids occupied rectangles");
            frames.Add(frame);
        }

        Check(Math.Abs(frames[0].Left - 16) < 0.01 && Math.Abs(frames[0].Top - 16) < 0.01, "first widget is placed 16 from top-left");
        Check(Math.Abs(frames[1].Left - (frames[0].Right + 16)) < 0.01 && Math.Abs(frames[1].Top - 16) < 0.01, "second widget goes to the right");

        // Off-origin monitor: guarantees absolute coordinates are respected.
        var shifted = new Rect(-1440, 76, 1440, 800);
        var shiftedFrames = new List<Rect>();
        foreach (var size in sizes)
        {
            var frame = Placement.AvailableFrame(size.Width(), size.Height(), shifted, shiftedFrames);
            Check(shifted.Contains(frame), $"{size} frame inside shifted monitor");
            Check(!shiftedFrames.Any(other => Placement.Overlaps(other, frame)), $"{size} frame avoids occupied on shifted monitor");
            shiftedFrames.Add(frame);
        }

        // Saving the placement for the available frame round-trips through clamping.
        var placement = Placement.FromRect("DISPLAY2", frames[0], work);
        var back = placement.ClampedLocalFrame(work.Width, work.Height, frames[0].Width, frames[0].Height);
        Check(Math.Abs(back.Left - frames[0].Left) < 0.001 && Math.Abs(back.Top - frames[0].Top) < 0.001, "placement round-trips");
    }

    private static void TestJson()
    {
        var folder = new WidgetItem
        {
            Kind = WidgetKind.Folder,
            Title = "常用应用",
            Size = WidgetSize.Large,
            Palette = Palette.Mint,
            ShowsLabels = false,
            Placement = new Placement(@"\\.\DISPLAY1", 12.5, 40)
        };
        folder.Add(new[] { App(1), App(2) });
        var library = new Library { Widgets = { folder }, Locked = true };
        var json = JsonSerializer.Serialize(library, DeskJson.Options);
        Check(json.Contains("\"kind\": \"folder\""), "kind serialized as camel-case string");
        Check(json.Contains("\"palette\": \"mint\""), "palette serialized as camel-case string");
        Check(json.Contains("\"showsLabels\": false"), "showsLabels uses camelCase");
        Check(json.Contains("\"locked\": true"), "lock flag serialized");
        Check(json.Contains("常用应用"), "Chinese text is not escaped");

        var restored = JsonSerializer.Deserialize<Library>(json, DeskJson.Options)!;
        Check(restored.Widgets.Count == 1, "widget count survives round trip");
        var r = restored.Widgets[0];
        Check(r.Kind == WidgetKind.Folder && r.Size == WidgetSize.Large && r.Palette == Palette.Mint, "widget fields round-trip");
        Check(r.Apps.Count == 2 && r.Apps[1].Name == "App 2", "apps round-trip");
        Check(r.Placement != null && r.Placement.Display == @"\\.\DISPLAY1" && Math.Abs(r.Placement.X - 12.5) < 0.001, "placement round-trips");
        Check(restored.Locked, "lock flag round-trips");

        var missing = new WidgetStore(Path.Combine(Path.GetTempPath(), "deskisle-missing-" + Guid.NewGuid().ToString("N"), "widgets.json"),
            () => new Library { Widgets = { new WidgetItem { Kind = WidgetKind.Folder, Title = "默认" } } });
        Check(missing.Library.Widgets.Count == 1, "missing file uses the default factory");
        missing.Dispose();
    }

    private static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "deskisle-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static void TestStore()
    {
        var dir = TempDir();
        try
        {
            var file = Path.Combine(dir, "widgets.json");
            var store = new WidgetStore(file, () => new Library
            {
                Widgets =
                {
                    new WidgetItem { Kind = WidgetKind.Folder, Title = "默认文件夹", Apps = { App(1), App(2) } }
                }
            });

            var folderId = store.Library.Widgets[0].Id;
            store.ToggleLock();
            store.Update(folderId, w =>
            {
                w.Visible = false;
                w.Palette = Palette.Mint;
                w.Size = WidgetSize.Large;
                w.Title = "工作";
                w.Move("app2", "app1");
            });
            var clockId = store.Create(WidgetKind.Clock);
            Check(store.Find(clockId)!.Palette == Palette.Ink, "new clocks default to ink palette");
            Check(store.Find(clockId)!.Title == "时钟与日期", "new clock gets default title");
            var secondFolder = store.Create(WidgetKind.Folder);
            Check(store.Find(secondFolder)!.Title == "新建文件夹", "new folder gets default title");
            var thirdFolder = store.Create(WidgetKind.Folder);
            Check(store.Find(thirdFolder)!.Title == "新建文件夹 2", "duplicate folder names are numbered");
            store.Update(clockId, w => w.ShowsSeconds = true);
            store.Update(secondFolder, w =>
            {
                w.Add(new[] { App(1), App(3) });
                w.Size = WidgetSize.Large;
            });
            store.SetPlacement(folderId, new Placement(@"\\.\DISPLAY1", 20, 30));
            store.Save();
            Check(store.SaveError == null, "save reports no error");
            Check(File.Exists(file), "widgets.json written");

            var restored = new WidgetStore(file, () => new Library());
            Check(restored.Library.Locked, "lock survived reload");
            var r = restored.Find(folderId)!;
            Check(r.Palette == Palette.Mint && r.Size == WidgetSize.Large && r.Title == "工作" && !r.Visible, "folder edits survived reload");
            Check(r.Apps.Select(a => a.Id).SequenceEqual(new[] { "app2", "app1" }), "app order survived reload");
            Check(r.Placement != null && Math.Abs(r.Placement.X - 20) < 0.001, "placement survived reload");
            Check(restored.Find(clockId)!.ShowsSeconds, "clock setting survived reload");
            Check(restored.Library.Widgets.Count == 4, "all widgets survived reload");
            restored.Dispose();

            var empty = new WidgetStore(file, () => new Library());
            foreach (var item in empty.Library.Widgets.ToList())
            {
                empty.Remove(item.Id);
            }

            empty.Save();
            var reloaded = new WidgetStore(file, () => new Library());
            Check(reloaded.Library.Widgets.Count == 0, "removing every widget persists an empty library");
            reloaded.Dispose();
            store.Dispose();
            restored.Dispose();
            empty.Dispose();
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    private static void TestCorrupt()
    {
        var dir = TempDir();
        try
        {
            var file = Path.Combine(dir, "widgets.json");
            File.WriteAllText(file, "{ this is not valid json", Encoding.UTF8);
            var store = new WidgetStore(file, () => new Library
            {
                Widgets = { new WidgetItem { Kind = WidgetKind.Folder, Title = "恢复默认" } }
            });
            Check(store.SaveError != null && store.SaveError.Contains("已备份"), "corrupt configuration reports a backup");
            Check(store.Library.Widgets.Count == 1 && store.Library.Widgets[0].Title == "恢复默认", "corrupt configuration falls back to defaults");
            Check(!File.Exists(file), "corrupt file was moved away");
            Check(Directory.GetFiles(dir, "widgets.*.bak").Length == 1, "backup file exists");
            store.Update(store.Library.Widgets[0].Id, w => w.Title = "新标题");
            store.Save();
            Check(File.Exists(file), "saving works again after a backup");
            store.Dispose();
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    private static void TestDefaultLibrary()
    {
        var catalog = AppCatalog.Installed();
        Console.WriteLine($"      discovered {catalog.Count} Start Menu applications");
        Check(catalog.Count >= 8, "Start Menu catalogue has at least 8 apps");
        Check(catalog.All(a => !string.IsNullOrWhiteSpace(a.Name) && !string.IsNullOrWhiteSpace(a.Id)), "catalog entries are named");
        Check(catalog.Select(a => a.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == catalog.Count, "catalog ids are unique");

        var defaults = AppCatalog.PickDefaults(catalog, 8);
        Check(defaults.Count == Math.Min(8, catalog.Count), "PickDefaults returns up to 8 apps");
        Check(defaults.Select(a => a.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == defaults.Count, "default picks are unique");
        Check(defaults.Any(a => a.Name.Contains("Edge", StringComparison.OrdinalIgnoreCase) ||
                                a.Name.Contains("Chrome", StringComparison.OrdinalIgnoreCase) ||
                                a.Name.Contains("资源管理器", StringComparison.OrdinalIgnoreCase) ||
                                a.Name.Contains("Explorer", StringComparison.OrdinalIgnoreCase)),
            "default picks prefer common Windows apps");

        var library = DefaultLibrary.Create();
        Check(library.Widgets.Count == 1, "initial library has one folder");
        var folder = library.Widgets[0];
        Check(folder.Kind == WidgetKind.Folder && folder.Title == "常用应用" && folder.Size == WidgetSize.Medium, "initial folder matches DeskIsle");
        Check(folder.Apps.Count == Math.Min(8, catalog.Count), "initial folder contains up to eight apps");
        Check(folder.Placement == null, "initial folder has no saved placement yet");

        var first = catalog.First();
        Check(AppCatalog.CreateShortcut(first.Path) != null, "catalog shortcut can be re-created from its path");
        Check(AppCatalog.CreateShortcut(Path.Combine(dirOf(first.Path), "does-not-exist.lnk")) == null, "missing files are rejected");
        Check(AppCatalog.CreateShortcut(first.Path.Replace(".lnk", ".txt")) == null, "unsupported extensions are rejected");
        var icon = AppCatalog.IconFor(first);
        Check(icon != null && icon.Width > 0, "icon extraction returns an image for the first catalog app");
    }

    private static string dirOf(string path) => Path.GetDirectoryName(path) ?? ".";

    private static void TestPalettes()
    {
        Check(Enum.GetValues<Palette>().Length == 6, "six palettes exist");
        Check(Palette.Frost.DisplayName() == "月白" && Palette.Ink.DisplayName() == "石墨" && Palette.Blue.DisplayName() == "晴空" &&
              Palette.Mint.DisplayName() == "薄荷" && Palette.Lilac.DisplayName() == "藤紫" && Palette.Rose.DisplayName() == "蜜桃",
            "palette names match DeskIsle");
        Check(Theme.FaceHex(Palette.Frost) == (0xFFFFFFu, 0xE4EDF8u), "frost gradient colours match DeskIsle");
        Check(Theme.FaceHex(Palette.Ink) == (0x394358u, 0x151924u), "ink gradient colours match DeskIsle");
        Check(Theme.FaceHex(Palette.Blue) == (0xDAF5FFu, 0x90C4FFu), "blue gradient colours match DeskIsle");
        Check(Theme.FaceHex(Palette.Mint) == (0xDFFDEEu, 0x96E1D0u), "mint gradient colours match DeskIsle");
        Check(Theme.FaceHex(Palette.Lilac) == (0xF4EAFFu, 0xC9B2FFu), "lilac gradient colours match DeskIsle");
        Check(Theme.FaceHex(Palette.Rose) == (0xFFEEE0u, 0xFFB4C0u), "rose gradient colours match DeskIsle");
        Check(Theme.Foreground(Palette.Ink) == System.Windows.Media.Colors.White, "ink uses white foreground");
        Check(Theme.Foreground(Palette.Frost) == Theme.Hex(0x15203A), "light palettes use dark foreground");

        foreach (var palette in Enum.GetValues<Palette>())
        {
            var brush = Theme.FaceBrush(palette, 0.8);
            Check(Math.Abs(brush.GradientStops[0].Color.A - 204) <= 1 && brush.GradientStops.Count == 2, $"{palette} desktop brush is translucent");
            Check(Theme.Accent(palette) != Theme.Foreground(palette), $"{palette} accent differs from foreground");
        }
    }

    private static void TestCustomIcons()
    {
        var dir = TempDir();
        try
        {
            var file = Path.Combine(dir, "widgets.json");
            var legacyId = Guid.NewGuid();
            var legacyJson = "{\"locked\":false,\"widgets\":[{\"id\":\"" + legacyId + "\",\"kind\":\"folder\",\"title\":\"旧版文件夹\",\"size\":\"medium\",\"palette\":\"frost\",\"showsLabels\":true,\"showsSeconds\":false,\"visible\":true,\"apps\":[]}]}";
            File.WriteAllText(file, legacyJson, new UTF8Encoding(false));

            var store = new WidgetStore(file, () => new Library());
            Check(store.Find(legacyId) != null && store.Find(legacyId)!.Icon == null, "legacy json without icon decodes with null icon");

            store.SetIcon(legacyId, WidgetIcon.Symbol("cpu"));
            store.Save();
            var reloaded = new WidgetStore(file, () => new Library());
            Check(Equals(reloaded.Find(legacyId)?.Icon, WidgetIcon.Symbol("cpu")), "symbol icon persists across reload");
            reloaded.Dispose();

            store.SetIcon(legacyId, WidgetIcon.Emoji("🤖"));
            store.Save();
            reloaded = new WidgetStore(file, () => new Library());
            Check(Equals(reloaded.Find(legacyId)?.Icon, WidgetIcon.Emoji("🤖")), "emoji icon persists across reload");
            reloaded.Dispose();

            var samplePath = Path.Combine(dir, "sample.png");
            var visual = new System.Windows.Media.DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Theme.Brush(0x5E3D8E), null, new Rect(0, 0, 64, 64));
            }

            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(64, 64, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            rtb.Render(visual);
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
            using (var fs = File.Create(samplePath))
            {
                encoder.Save(fs);
            }

            store.SetCustomImageIcon(legacyId, samplePath);
            store.Save();
            var savedIcon = store.Find(legacyId)?.Icon;
            Check(savedIcon != null && savedIcon.Kind == WidgetIconKind.Image && !string.IsNullOrEmpty(savedIcon.Value), "local image icon is saved");
            var savedFile = Path.Combine(store.IconsDirectory, savedIcon!.Value);
            Check(File.Exists(savedFile), "imported icon PNG exists under icons directory");

            reloaded = new WidgetStore(file, () => new Library());
            var loadedBitmap = reloaded.LoadIconImage(savedIcon.Value);
            Check(loadedBitmap != null && loadedBitmap.PixelWidth == 128 && loadedBitmap.PixelHeight == 128, "reloaded custom icon image is 128x128");
            reloaded.SetIcon(legacyId, null);
            reloaded.Save();
            Check(!File.Exists(savedFile), "resetting custom icon cleans up old image file");
            reloaded.Dispose();
            store.Dispose();
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    private static void TestLoginItem()
    {
        var memory = new MemoryLoginStartupStore();
        var exePath = @"C:\Tools\DeskIsle\DeskIsle.exe";
        var login = new LoginItem(memory, exePath);
        Check(!login.Enabled, "login item defaults to disabled");

        Check(login.SetEnabled(true), "enabling login item succeeds");
        Check(login.Enabled, "login item reports enabled");
        Check(memory.StoredCommand == "\"" + exePath + "\" --login", "startup command quotes exe path and passes --login");

        Check(login.SetEnabled(false), "disabling login item succeeds");
        Check(!login.Enabled && memory.StoredCommand == null, "disabling clears startup command");

        memory.StoredCommand = LoginItem.BuildCommand(exePath);
        login.Refresh();
        Check(login.Enabled, "external startup registration syncs on Refresh");

        memory.NextError = new UnauthorizedAccessException("access denied");
        Check(!login.SetEnabled(false), "failed registry write returns false");
        Check(login.Enabled && !string.IsNullOrEmpty(login.LastError), "failure preserves true state and records LastError");

        var parsed = LaunchOptions.Parse(new[] { "--login" });
        Check(parsed.LoginLaunch, "--login flag sets LaunchOptions.LoginLaunch");
    }
}
