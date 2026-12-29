import AppKit
import UniformTypeIdentifiers

struct AppShortcut: Identifiable, Equatable, Codable {
    let path: String
    let bundleID: String?
    let name: String

    var id: String { bundleID ?? path }

    init?(url: URL) {
        guard url.isFileURL, url.pathExtension.lowercased() == "app",
              let bundle = Bundle(url: url), bundle.executableURL != nil,
              let type = bundle.infoDictionary?["CFBundlePackageType"] as? String,
              type == "APPL" || (type == "FNDR" && bundle.bundleIdentifier == "com.apple.finder"),
              bundle.bundleIdentifier != "local.deskisle.widgets" else { return nil }
        path = url.standardizedFileURL.path
        bundleID = bundle.bundleIdentifier
        let title = FileManager.default.displayName(atPath: path)
        name = title.lowercased().hasSuffix(".app") ? String(title.dropLast(4)) : title
    }

    var resolved: URL? {
        let url = URL(fileURLWithPath: path)
        if FileManager.default.fileExists(atPath: path), AppShortcut(url: url)?.id == id { return url }
        guard let bundleID else { return nil }
        return NSWorkspace.shared.urlForApplication(withBundleIdentifier: bundleID)
    }

    private static let icons = NSCache<NSString, NSImage>()

    var icon: NSImage {
        if let image = Self.icons.object(forKey: path as NSString) { return image }
        let image = NSWorkspace.shared.icon(forFile: resolved?.path ?? path)
        image.size = NSSize(width: 96, height: 96)
        Self.icons.setObject(image, forKey: path as NSString)
        return image
    }

    func launch() {
        guard let url = resolved else {
            showMessage("找不到“\(name)”", "应用可能已被移除。请在文件夹中重新添加。")
            return
        }
        let configuration = NSWorkspace.OpenConfiguration()
        configuration.activates = true
        NSWorkspace.shared.openApplication(at: url, configuration: configuration) { _, error in
            if let error {
                DispatchQueue.main.async { showMessage("无法打开“\(name)”", error.localizedDescription) }
            }
        }
    }

    static func installed() -> [AppShortcut] {
        let files = FileManager.default
        var seen = Set<String>()
        var result = [AppShortcut]()
        func collect(_ url: URL, depth: Int) {
            if url.pathExtension.lowercased() == "app" {
                if let app = AppShortcut(url: url), seen.insert(app.id).inserted { result.append(app) }
                return
            }
            guard depth > 0, let values = try? url.resourceValues(forKeys: [.isDirectoryKey, .isPackageKey, .isSymbolicLinkKey]),
                  values.isDirectory == true, values.isPackage != true, values.isSymbolicLink != true else { return }
            let children = try? files.contentsOfDirectory(at: url, includingPropertiesForKeys: [.isDirectoryKey, .isPackageKey, .isSymbolicLinkKey], options: .skipsHiddenFiles)
            for child in children ?? [] { collect(child, depth: depth - 1) }
        }
        for path in ["/System/Applications", "/Applications", files.homeDirectoryForCurrentUser.appendingPathComponent("Applications").path,
                     "/System/Library/CoreServices/Finder.app"] {
            collect(URL(fileURLWithPath: path), depth: 2)
        }
        return result.sorted { $0.name.localizedStandardCompare($1.name) == .orderedAscending }
    }
}

func showMessage(_ title: String, _ message: String) {
    NSApp.activate(ignoringOtherApps: true)
    let alert = NSAlert()
    alert.messageText = title
    alert.informativeText = message
    alert.addButton(withTitle: "好")
    alert.runModal()
}

// Finder supplies file URLs asynchronously; keep the order of a multiple selection.
func acceptApplications(_ providers: [NSItemProvider], add: @escaping ([AppShortcut]) -> Void) -> Bool {
    let type = UTType.fileURL.identifier
    let files = providers.filter { $0.hasItemConformingToTypeIdentifier(type) }
    guard !files.isEmpty else { return false }
    var shortcuts = [Int: AppShortcut]()
    let group = DispatchGroup()
    for (index, file) in files.enumerated() {
        group.enter()
        file.loadDataRepresentation(forTypeIdentifier: type) { data, _ in
            DispatchQueue.main.async {
                defer { group.leave() }
                if let data, let url = URL(dataRepresentation: data, relativeTo: nil) {
                    shortcuts[index] = AppShortcut(url: url)
                }
            }
        }
    }
    group.notify(queue: .main) {
        if shortcuts.isEmpty { showMessage("没有可添加的应用", "请从访达的“应用程序”中拖入 .app 文件。") }
        else { add(shortcuts.keys.sorted().compactMap { shortcuts[$0] }) }
    }
    return true
}
