import SwiftUI

private extension NSScreen {
    var displayNumber: UInt32 { (deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value ?? 0 }
}

// Keep application clicks out of the window activation/dragging path. Only the title
// receives drag events, including on a desktop where another app currently has focus.
struct DragSurface: NSViewRepresentable {
    var locked: Bool
    let action: () -> Void

    func makeNSView(context: Context) -> Handle { Handle() }
    func updateNSView(_ view: Handle, context: Context) {
        view.action = action
        view.locked = locked
    }

    final class Handle: NSView {
        var action: (() -> Void)?
        var locked = false
        private var start = CGPoint.zero
        private var origin = CGPoint.zero
        private var dragged = false

        override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
        override var mouseDownCanMoveWindow: Bool { false }

        override func mouseDown(with event: NSEvent) {
            start = NSEvent.mouseLocation
            origin = window?.frame.origin ?? .zero
            dragged = false
        }

        override func mouseDragged(with event: NSEvent) {
            let point = NSEvent.mouseLocation
            let dx = point.x - start.x, dy = point.y - start.y
            guard dragged || abs(dx) + abs(dy) > 3 else { return }
            dragged = true
            if !locked { window?.setFrameOrigin(CGPoint(x: origin.x + dx, y: origin.y + dy)) }
        }

        override func mouseUp(with event: NSEvent) {
            if !dragged { action?() }
            else if !locked { (window as? DesktopPanel)?.finishMove() }
        }
    }
}

private final class DesktopHost<Content: View>: NSHostingView<Content> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
    override var mouseDownCanMoveWindow: Bool { false }
}

private struct DesktopContent: View {
    @ObservedObject var store: WidgetStore
    let id: UUID
    let expand: () -> Void

    var body: some View {
        if let item = store.item(id) {
            WidgetFace(store: store, item: item, desktop: true, expand: expand)
        }
    }
}

final class DesktopPanel: NSPanel {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    let widgetID: UUID
    private let store: WidgetStore
    private let popover = NSPopover()

    init(item: WidgetItem, store: WidgetStore, frame: CGRect) {
        self.store = store
        self.widgetID = item.id
        super.init(contentRect: frame, styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        title = item.title
        backgroundColor = .clear
        isOpaque = false
        isReleasedWhenClosed = false
        hasShadow = true
        hidesOnDeactivate = false
        isMovable = false
        isExcludedFromWindowsMenu = true
        animationBehavior = .none
        collectionBehavior = [.canJoinAllSpaces, .stationary, .ignoresCycle]
        level = NSWindow.Level(rawValue: Int(CGWindowLevelForKey(.desktopIconWindow)) + 1)
        let view = DesktopHost(rootView: DesktopContent(store: store, id: item.id) { [weak self] in self?.expand() })
        view.sizingOptions = []
        contentView = view
        popover.behavior = .transient
    }

    func finishMove() {
        guard let screen = screen ?? NSScreen.main else { return }
        let placement = Placement(display: screen.displayNumber, frame: frame, desktop: screen.visibleFrame)
        let final = placement.frame(in: screen.visibleFrame, size: frame.size)
        setFrame(final, display: true)
        store.update(widgetID) { $0.placement = Placement(display: screen.displayNumber, frame: final, desktop: screen.visibleFrame) }
    }

    func expand() {
        guard let view = contentView else { return }
        if popover.isShown { popover.performClose(nil); return }
        let contents = FolderContents(store: store, id: widgetID) { [weak self] in self?.popover.performClose(nil) }
        popover.contentViewController = NSHostingController(rootView: contents)
        popover.show(relativeTo: view.bounds, of: view, preferredEdge: .maxX)
    }

    override func close() {
        popover.close()
        super.close()
    }
}

final class Desktop {
    let store: WidgetStore
    private(set) var panels: [UUID: DesktopPanel] = [:]
    private var pending = false

    init(store: WidgetStore) {
        self.store = store
        store.didChange = { [weak self] in self?.scheduleSync() }
        NotificationCenter.default.addObserver(self, selector: #selector(scheduleSync), name: NSApplication.didChangeScreenParametersNotification, object: nil)
    }

    @objc private func scheduleSync() {
        guard !pending else { return }
        pending = true
        DispatchQueue.main.async { [weak self] in
            self?.pending = false
            self?.sync()
        }
    }

    func sync() {
        guard let main = NSScreen.main else { return }
        let items = store.library.widgets.filter(\.visible)
        let visible = Set(items.map(\.id))
        for id in panels.keys where !visible.contains(id) { panels.removeValue(forKey: id)?.close() }
        var occupied: [CGRect] = []
        let existing = Set(panels.keys)
        func priority(_ item: WidgetItem) -> Int {
            if item.placement == nil { return 2 }
            if panels[item.id]?.frame.size != item.size.dimensions { return 1 }
            return 0
        }
        // Give settled windows priority so expanding or restoring a folder cannot cover them.
        let ordered = items.sorted { priority($0) < priority($1) }
        for item in ordered {
            let screen = NSScreen.screens.first { $0.displayNumber == item.placement?.display } ?? main
            let size = item.size.dimensions
            let frame: CGRect
            let saved = item.placement?.frame(in: screen.visibleFrame, size: size)
            let changingSizeOrShowing = !existing.isEmpty && priority(item) == 1
            if let saved, !changingSizeOrShowing || !occupied.contains(where: { $0.intersects(saved) }) {
                frame = saved
            } else {
                frame = Placement.availableFrame(size: size, in: screen.visibleFrame, avoiding: occupied)
                store.update(item.id) { $0.placement = Placement(display: screen.displayNumber, frame: frame, desktop: screen.visibleFrame) }
            }
            occupied.append(frame)
            if let panel = panels[item.id] {
                if panel.frame != frame { panel.setFrame(frame, display: true) }
                panel.title = item.title
            } else {
                let panel = DesktopPanel(item: item, store: store, frame: frame)
                panels[item.id] = panel
                panel.orderFrontRegardless()
            }
        }
    }
}
