import SwiftUI

struct PickerTarget: Identifiable { let id: UUID }

final class WidgetStore: ObservableObject {
    @Published private(set) var library: Library
    @Published var selectedID: UUID?
    @Published var picker: PickerTarget?
    @Published private(set) var saveError: String?
    var didChange: (() -> Void)?
    var manage: ((UUID, Bool) -> Void)?

    private let file: URL
    private var pendingSave: DispatchWorkItem?
    private var dirty = false
    private var preserveOriginal = false

    static var defaultFile: URL {
        URL.applicationSupportDirectory.appending(path: "DeskIsle/widgets.json")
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
        var next = library
        next.widgets.removeAll { $0.id == id }
        if selectedID == id { selectedID = next.widgets.first?.id }
        commit(next)
    }
}
