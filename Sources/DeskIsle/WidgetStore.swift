import AppKit
import SwiftUI

struct PickerTarget: Identifiable { let id: UUID }

enum CustomIconError: LocalizedError {
    case unreadableImage
    case encodingFailed

    var errorDescription: String? {
        switch self {
        case .unreadableImage: return "无法读取所选图片，请选择有效的 PNG、JPG 或其他常见图片文件。"
        case .encodingFailed: return "图标转换失败，请重试。"
        }
    }
}

final class WidgetStore: ObservableObject {
    @Published private(set) var library: Library
    @Published var selectedID: UUID?
    @Published var picker: PickerTarget?
    @Published private(set) var saveError: String?
    var didChange: (() -> Void)?
    var manage: ((UUID, Bool) -> Void)?

    private let file: URL
    private let iconCache = NSCache<NSString, NSImage>()
    private var pendingSave: DispatchWorkItem?
    private var dirty = false
    private var preserveOriginal = false

    static var defaultFile: URL {
        URL.applicationSupportDirectory.appending(path: "DeskIsle/widgets.json")
    }

    var iconsDirectory: URL {
        file.deletingLastPathComponent().appending(path: "icons", directoryHint: .isDirectory)
    }

    init(file: URL = WidgetStore.defaultFile) {
        self.file = file
        var problem: String?
        let data: Library
        if FileManager.default.fileExists(atPath: file.path) {
            do {
                data = try JSONDecoder().decode(Library.self, from: Data(contentsOf: file))
            } catch {
                let backup = file.deletingPathExtension().appendingPathExtension("\(UUID().uuidString).bak")
                do {
                    try FileManager.default.moveItem(at: file, to: backup)
                    problem = "原有配置无法读取，已备份至 \(backup.path)"
                } catch {
                    preserveOriginal = true
                    problem = "无法备份原有配置，已暂停写入：\(error.localizedDescription)"
                }
                data = .initial
            }
        } else { data = .initial }
        library = data
        selectedID = data.widgets.first?.id
        saveError = problem
    }

    func item(_ id: UUID) -> WidgetItem? { library.widgets.first { $0.id == id } }

    var selected: WidgetItem? { selectedID.flatMap(item) }

    func iconImage(named name: String) -> NSImage? {
        if let cached = iconCache.object(forKey: name as NSString) { return cached }
        let url = name.hasPrefix("/") ? URL(fileURLWithPath: name) : iconsDirectory.appending(path: name)
        guard let image = NSImage(contentsOf: url) else { return nil }
        iconCache.setObject(image, forKey: name as NSString)
        return image
    }

    func setIcon(_ icon: WidgetIcon?, for id: UUID) {
        let previousImage = customImageName(for: id)
        update(id) { $0.icon = icon }
        cleanupUnusedImage(previousImage)
    }

    func setCustomImageIcon(for id: UUID, from sourceURL: URL) throws {
        guard let image = NSImage(contentsOf: sourceURL),
              let cgImage = image.cgImage(forProposedRect: nil, context: nil, hints: nil) else {
            throw CustomIconError.unreadableImage
        }
        let side = 128
        let colorSpace = CGColorSpace(name: CGColorSpace.sRGB)!
        guard let context = CGContext(data: nil, width: side, height: side, bitsPerComponent: 8, bytesPerRow: 0,
                                      space: colorSpace, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) else {
            throw CustomIconError.encodingFailed
        }
        context.interpolationQuality = .high
        let srcW = CGFloat(cgImage.width)
        let srcH = CGFloat(cgImage.height)
        let scale = max(CGFloat(side) / max(srcW, 1), CGFloat(side) / max(srcH, 1))
        let drawW = srcW * scale
        let drawH = srcH * scale
        let drawRect = CGRect(x: (CGFloat(side) - drawW) / 2, y: (CGFloat(side) - drawH) / 2, width: drawW, height: drawH)
        context.draw(cgImage, in: drawRect)
        guard let output = context.makeImage(),
              let pngData = NSBitmapImageRep(cgImage: output).representation(using: .png, properties: [:]) else {
            throw CustomIconError.encodingFailed
        }
        try FileManager.default.createDirectory(at: iconsDirectory, withIntermediateDirectories: true)
        let filename = "\(UUID().uuidString).png"
        let destination = iconsDirectory.appending(path: filename)
        try pngData.write(to: destination, options: .atomic)
        if let rendered = NSImage(data: pngData) {
            iconCache.setObject(rendered, forKey: filename as NSString)
        }
        setIcon(.image(filename), for: id)
    }

    private func customImageName(for id: UUID) -> String? {
        guard case .image(let name) = item(id)?.icon, !name.hasPrefix("/") else { return nil }
        return name
    }

    private func cleanupUnusedImage(_ name: String?) {
        guard let name else { return }
        let stillUsed = library.widgets.contains { widget in
            if case .image(let other) = widget.icon { return other == name }
            return false
        }
        guard !stillUsed else { return }
        iconCache.removeObject(forKey: name as NSString)
        try? FileManager.default.removeItem(at: iconsDirectory.appending(path: name))
    }

    private func commit(_ next: Library) {
        guard next != library else { return }
        library = next
        dirty = true
        pendingSave?.cancel()
        let task = DispatchWorkItem { [weak self] in self?.save() }
        pendingSave = task
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.2, execute: task)
        didChange?()
    }

    func save() {
        guard dirty, !preserveOriginal else { return }
        do {
            try FileManager.default.createDirectory(at: file.deletingLastPathComponent(), withIntermediateDirectories: true)
            try JSONEncoder().encode(library).write(to: file, options: .atomic)
            dirty = false
            if saveError?.hasPrefix("保存失败") == true { saveError = nil }
        } catch { saveError = "保存失败：\(error.localizedDescription)" }
    }

    @discardableResult func create(_ kind: WidgetKind) -> UUID {
        var next = library
        let base = kind == .folder ? "新建文件夹" : kind.name
        var name = base
        var number = 2
        while next.widgets.contains(where: { $0.title == name }) {
            name = "\(base) \(number)"
            number += 1
        }
        var item = WidgetItem(kind: kind, title: name)
        if kind == .clock { item.palette = .ink }
        next.widgets.append(item)
        commit(next)
        selectedID = item.id
        return item.id
    }

    func update(_ id: UUID, _ edit: (inout WidgetItem) -> Void) {
        var next = library
        guard let index = next.widgets.firstIndex(where: { $0.id == id }) else { return }
        edit(&next.widgets[index])
        commit(next)
    }

    func binding<T>(_ item: WidgetItem, _ key: WritableKeyPath<WidgetItem, T>) -> Binding<T> {
        Binding(get: { (self.item(item.id) ?? item)[keyPath: key] }, set: { value in
            self.update(item.id) { $0[keyPath: key] = value }
        })
    }

    func toggleLock() {
        var next = library
        next.locked.toggle()
        commit(next)
    }

    func remove(_ id: UUID) {
        let removedImage = customImageName(for: id)
        var next = library
        next.widgets.removeAll { $0.id == id }
        if selectedID == id { selectedID = next.widgets.first?.id }
        commit(next)
        cleanupUnusedImage(removedImage)
    }
}
