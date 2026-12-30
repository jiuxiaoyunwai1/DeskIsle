import Foundation

enum WidgetKind: String, Codable, CaseIterable {
    case folder, clock

    var name: String { self == .folder ? "桌面文件夹" : "时钟与日期" }
    var symbol: String { self == .folder ? "folder.fill" : "clock.fill" }
}

enum WidgetIcon: Equatable, Codable {
    case symbol(String)
    case emoji(String)
    case image(String)

    static let presets: [String] = [
        "folder.fill", "sparkles", "cpu", "terminal.fill",
        "brain", "wand.and.stars", "moon.stars.fill", "music.note",
        "headphones", "paintbrush.fill", "book.fill", "graduationcap.fill",
        "briefcase.fill", "gamecontroller.fill", "globe", "bolt.fill",
        "star.fill", "heart.fill", "flame.fill", "clock.fill",
        "tray.full.fill", "wrench.and.screwdriver.fill", "camera.fill", "bookmark.fill"
    ]
}

enum WidgetSize: String, Codable, CaseIterable {
    case small, medium, large

    var name: String {
        switch self {
        case .small: return "小"
        case .medium: return "中"
        case .large: return "大"
        }
    }

    var dimensions: CGSize {
        CGSize(width: self == .small ? 184 : 384, height: self == .large ? 384 : 184)
    }

    var capacity: Int { self == .large ? 16 : 8 }
}

enum Palette: String, CaseIterable, Codable {
    case frost, ink, blue, mint, lilac, rose

    var name: String {
        switch self {
        case .frost: return "月白"
        case .ink: return "石墨"
        case .blue: return "晴空"
        case .mint: return "薄荷"
        case .lilac: return "藤紫"
        case .rose: return "蜜桃"
        }
    }
}

struct Placement: Equatable, Codable {
    var display: UInt32
    // Distance from the top left of the usable desktop, in points.
    var x: CGFloat
    var y: CGFloat

    init(display: UInt32, frame: CGRect, desktop: CGRect) {
        self.display = display
        x = frame.minX - desktop.minX
        y = desktop.maxY - frame.maxY
    }

    func frame(in desktop: CGRect, size: CGSize) -> CGRect {
        let left = min(max(0, x), max(0, desktop.width - size.width))
        let top = min(max(0, y), max(0, desktop.height - size.height))
        return CGRect(x: desktop.minX + left, y: desktop.maxY - top - size.height,
                      width: size.width, height: size.height)
    }

    static func availableFrame(size: CGSize, in desktop: CGRect, avoiding occupied: [CGRect]) -> CGRect {
        let gap: CGFloat = 16
        let xs = Set([desktop.minX + gap] + occupied.map { $0.maxX + gap }).sorted()
        let ys = Set([desktop.maxY - gap] + occupied.map { $0.minY - gap }).sorted(by: >)
        for y in ys {
            for x in xs {
                let frame = CGRect(x: x, y: y - size.height, width: size.width, height: size.height)
                if desktop.contains(frame), !occupied.contains(where: { $0.intersects(frame) }) {
                    return frame
                }
            }
        }
        let cascade = CGFloat(occupied.count % 8 + 1) * 22
        return CGRect(x: desktop.minX + min(cascade, max(desktop.width - size.width, 0)),
                      y: desktop.maxY - size.height - min(cascade, max(desktop.height - size.height, 0)),
                      width: size.width, height: size.height)
    }
}

struct WidgetItem: Identifiable, Equatable, Codable {
    var id = UUID()
    var kind: WidgetKind
    var title: String
    var icon: WidgetIcon?
    var size: WidgetSize = .medium
    var palette: Palette = .frost
    var showsLabels = true
    var showsSeconds = false
    var visible = true
    var apps: [AppShortcut] = []
    var placement: Placement?

    var pageCount: Int { max(1, (apps.count + size.capacity - 1) / size.capacity) }

    func page(_ index: Int) -> ArraySlice<AppShortcut> {
        let start = min(max(index, 0), pageCount - 1) * size.capacity
        return apps[start ..< min(apps.count, start + size.capacity)]
    }

    mutating func add(_ incoming: [AppShortcut]) {
        guard kind == .folder else { return }
        var seen = Set(apps.map(\.id))
        apps.append(contentsOf: incoming.filter { seen.insert($0.id).inserted })
    }

    mutating func move(_ source: String, to destination: String) {
        guard let from = apps.firstIndex(where: { $0.id == source }),
              let to = apps.firstIndex(where: { $0.id == destination }), from != to else { return }
        apps.insert(apps.remove(at: from), at: to)
    }
}

struct Library: Equatable, Codable {
    var widgets: [WidgetItem]
    var locked = false

    static var initial: Library {
        let paths = ["/Applications/Safari", "/System/Applications/Mail", "/System/Applications/Calendar",
                     "/System/Applications/Notes", "/System/Applications/Photos", "/System/Applications/Music",
                     "/System/Applications/Maps", "/System/Applications/Calculator"]
        var folder = WidgetItem(kind: .folder, title: "常用应用")
        folder.add(paths.compactMap { AppShortcut(url: URL(fileURLWithPath: $0 + ".app")) })
        return Library(widgets: [folder])
    }
}
