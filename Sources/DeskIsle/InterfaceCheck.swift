#if DEBUG
import AppKit
import ServiceManagement

// UI checks never register a login item in the tester's account.
final class InterfaceLoginService: LoginService {
    var status: SMAppService.Status = .enabled
    func register() throws { status = .enabled }
    func unregister() throws { status = .notRegistered }

    static func launchEvent() -> NSAppleEventDescriptor {
        let event = NSAppleEventDescriptor(eventClass: AEEventClass(kCoreEventClass), eventID: AEEventID(kAEOpenApplication),
                                           targetDescriptor: nil, returnID: AEReturnID(kAutoGenerateReturnID),
                                           transactionID: AETransactionID(kAnyTransactionID))
        event.setParam(NSAppleEventDescriptor(enumCode: OSType(keyAELaunchedAsLogInItem)), forKeyword: AEKeyword(keyAEPropData))
        return event
    }
}

// Only test our own NSWindows. No screen recording, accessibility or input access required.
@MainActor private func snapshot(_ window: NSWindow, named name: String) {
    guard let view = window.contentView else { fatalError("Missing content view") }
    view.layoutSubtreeIfNeeded()
    let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds)!
    view.cacheDisplay(in: view.bounds, to: bitmap)
    try! bitmap.representation(using: .png, properties: [:])!.write(to: URL(fileURLWithPath: name + ".png"))
}

@MainActor private func tilePixels(_ window: NSWindow) -> Data {
    let view = window.contentView!
    let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds)!
    view.cacheDisplay(in: view.bounds, to: bitmap)
    let scale = CGFloat(bitmap.pixelsWide) / view.bounds.width
    let area = CGRect(x: 24, y: 38, width: 60, height: 39).applying(.init(scaleX: scale, y: scale))
    return NSBitmapImageRep(cgImage: bitmap.cgImage!.cropping(to: area)!).representation(using: .png, properties: [:])!
}

@MainActor private func click(_ panel: NSWindow, x: CGFloat, fromTop y: CGFloat) {
    let point = NSPoint(x: x, y: panel.frame.height - y)
    for type in [NSEvent.EventType.leftMouseDown, .leftMouseUp] {
        let event = NSEvent.mouseEvent(with: type, location: point, modifierFlags: [],
                                       timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: panel.windowNumber,
                                       context: nil, eventNumber: 0, clickCount: 1, pressure: 1)!
        NSApp.postEvent(event, atStart: false)
    }
}

func checkInterface(desktop: Desktop, manager: NSWindow, loginItem: LoginItem) {
    Task { @MainActor in
        let store = desktop.store
        let id = store.selectedID!
        let panel = desktop.panels[id]!
        let probe = AppShortcut(url: URL(fileURLWithPath: "LaunchProbe.app"))!
        let marker = URL(fileURLWithPath: "launched.txt")
        var failures = [String]()
        func check(_ value: Bool, _ description: String) {
            if !value { failures.append(description) }
            print(value ? "PASS" : "FAIL", description)
        }
        try await Task.sleep(for: .milliseconds(550))
        print("Default applications:", store.selected!.apps.map(\.name))
        check(NSImage(named: "Lake") != nil, "Bundle resources")
        check(panel.isVisible && panel.level.rawValue < 0 && !panel.canBecomeKey, "Desktop panel")
        check(manager.frame.size == CGSize(width: 918, height: 644), "Manager dimensions")
        check(manager.isVisible && loginItem.enabled, "Manual reopen after login")
        click(manager, x: 166, fromTop: 612)
        try await Task.sleep(for: .milliseconds(300))
        check(!loginItem.enabled, "Disable login item via sidebar (simulated service)")
        snapshot(manager, named: "Manager")
        click(manager, x: 166, fromTop: 612)
        try await Task.sleep(for: .milliseconds(300))
        check(loginItem.enabled, "Enable login item via sidebar (simulated service)")
        snapshot(panel, named: "Medium")
        click(manager, x: 840, fromTop: 430)
        try await Task.sleep(for: .milliseconds(800))
        check(store.picker?.id == id && manager.attachedSheet != nil, "Open application picker")
        if let sheet = manager.attachedSheet { snapshot(sheet, named: "Picker") }
        store.picker = nil
        try await Task.sleep(for: .milliseconds(350))
        manager.close()
        NSApp.deactivate()
        check(panel.isVisible, "Closing manager preserves widget")
        store.update(id) { $0.apps = [probe] }
        for size in [WidgetSize.medium, .large] {
            try? FileManager.default.removeItem(at: marker)
            store.update(id) { $0.size = size }
            try await Task.sleep(for: .milliseconds(400))
            check(panel.frame.size == size.dimensions, "Resize to \(size)")
            snapshot(panel, named: "Probe-\(size)")
            click(panel, x: 55, fromTop: size == .medium ? 63 : 69)
            try await Task.sleep(for: .seconds(1.3))
            check(FileManager.default.fileExists(atPath: marker.path), "Direct \(size) launch with one click")
            check(!manager.isVisible, "Launch leaves manager closed")
            if size == .medium {
                let expected = tilePixels(panel)
                store.update(id) { $0.apps = Library.initial.widgets[0].apps + [probe] }
                try await Task.sleep(for: .milliseconds(240))
                let first = tilePixels(panel)
                snapshot(panel, named: "Page1")
                click(panel, x: 329, fromTop: 19)
                try await Task.sleep(for: .milliseconds(240))
                check(first != expected && tilePixels(panel) == expected, "Page forward to ninth application")
                snapshot(panel, named: "Page2")
                store.update(id) { $0.apps = [probe] }
            }
        }
        store.update(id) { $0.size = .small }
        try await Task.sleep(for: .milliseconds(350))
        click(panel, x: 92, fromTop: 96)
        try await Task.sleep(for: .milliseconds(450))
        check(NSApp.windows.contains { $0.isVisible && $0 != panel && $0.frame.width >= 390 }, "Expand small folder")
        store.update(id) { $0.visible = false }
        try await Task.sleep(for: .milliseconds(180))
        check(desktop.panels[id] == nil && !panel.isVisible, "Hide desktop widget")
        let clock = store.create(.clock)
        store.update(clock) { $0.size = .large; $0.showsSeconds = true }
        try await Task.sleep(for: .milliseconds(400))
        check(desktop.panels[clock]?.isVisible == true, "Create another widget type")
        snapshot(desktop.panels[clock]!, named: "Clock")
        store.update(id) { $0.visible = true }
        try await Task.sleep(for: .milliseconds(200))
        check(!desktop.panels[id]!.frame.intersects(desktop.panels[clock]!.frame), "Restored panel avoids existing clock")
        try? FileManager.default.removeItem(at: marker)
        exit(failures.isEmpty ? 0 : 1)
    }
}
#endif
