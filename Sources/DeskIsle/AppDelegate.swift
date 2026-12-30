import SwiftUI

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let store: WidgetStore
    private let loginItem: LoginItem
    private lazy var desktop = Desktop(store: store)
    private var statusItem: NSStatusItem?
    private var manager: NSWindow?

    override init() {
        #if DEBUG
        if CommandLine.arguments.contains("--check-ui") {
            store = WidgetStore(file: URL(fileURLWithPath: "check-widgets.json"))
            loginItem = LoginItem(service: InterfaceLoginService())
            super.init()
            return
        }
        #endif
        store = WidgetStore()
        loginItem = LoginItem()
        super.init()
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        var event = NSAppleEventManager.shared().currentAppleEvent
        #if DEBUG
        if CommandLine.arguments.contains("--check-ui") { event = InterfaceLoginService.launchEvent() }
        #endif
        let atLogin = LoginItem.isLoginLaunch(event)
        setupMenus()
        store.manage = { [weak self] id, add in
            self?.store.selectedID = id
            self?.openManager()
            if add { self?.store.picker = PickerTarget(id: id) }
        }
        desktop.sync()
        if !atLogin { openManager() }
        #if DEBUG
        if CommandLine.arguments.contains("--check-ui") {
            precondition(manager == nil && !desktop.panels.isEmpty && statusItem != nil)
            print("PASS Login restores widgets without the manager (simulated login event)")
            _ = applicationShouldHandleReopen(NSApp, hasVisibleWindows: true)
            checkInterface(desktop: desktop, manager: manager!, loginItem: loginItem)
        }
        #endif
    }

    func applicationDidBecomeActive(_ notification: Notification) { loginItem.refresh() }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        openManager()
        return true
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { false }
    func applicationWillTerminate(_ notification: Notification) { store.save() }

    @objc private func openManager() {
        loginItem.refresh()
        if manager == nil {
            let window = NSWindow(contentRect: CGRect(x: 0, y: 0, width: 918, height: 644),
                                  styleMask: [.titled, .closable, .miniaturizable, .resizable, .fullSizeContentView],
                                  backing: .buffered, defer: false)
            window.title = "桌屿 · 小组件管理"
            window.titlebarAppearsTransparent = true
            window.titleVisibility = .hidden
            window.toolbarStyle = .unifiedCompact
            window.isReleasedWhenClosed = false
            window.minSize = CGSize(width: 840, height: 560)
            let host = NSHostingView(rootView: ManagerView(store: store, loginItem: loginItem))
            host.sizingOptions = []
            window.contentView = host
            window.center()
            manager = window
        }
        NSApp.activate(ignoringOtherApps: true)
        if manager?.isMiniaturized == true { manager?.deminiaturize(nil) }
        manager?.makeKeyAndOrderFront(nil)
    }

    @objc private func newFolder() { store.create(.folder); openManager() }
    @objc private func newClock() { store.create(.clock); openManager() }
    @objc private func lock() { store.toggleLock() }
    @objc private func toggleLogin() { loginItem.setEnabled(!loginItem.enabled) }
    @objc private func removePendingLogin() { loginItem.setEnabled(false) }

    private func setupMenus() {
        let main = NSMenu()
        let app = NSMenu()
        main.addItem(withTitle: "桌屿", action: nil, keyEquivalent: "").submenu = app
        app.addItem(withTitle: "关闭窗口", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")
        app.addItem(withTitle: "退出桌屿", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        let edit = NSMenu(title: "编辑")
        main.addItem(withTitle: "编辑", action: nil, keyEquivalent: "").submenu = edit
        edit.addItem(withTitle: "撤销", action: Selector(("undo:")), keyEquivalent: "z")
        edit.addItem(withTitle: "剪切", action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        edit.addItem(withTitle: "拷贝", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        edit.addItem(withTitle: "粘贴", action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        edit.addItem(withTitle: "全选", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        NSApp.mainMenu = main

        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.squareLength)
        let icon = NSImage(systemSymbolName: "square.grid.2x2.fill", accessibilityDescription: "桌屿")
        icon?.isTemplate = true
        item.button?.image = icon
        item.button?.toolTip = "桌屿"
        let menu = NSMenu()
        menu.delegate = self
        menuNeedsUpdate(menu)
        item.menu = menu
        statusItem = item
    }

    func menuNeedsUpdate(_ menu: NSMenu) {
        loginItem.refresh()
        menu.removeAllItems()
        func add(_ label: String, _ symbol: String, _ action: Selector) {
            let entry = menu.addItem(withTitle: label, action: action, keyEquivalent: "")
            entry.target = self
            entry.image = NSImage(systemSymbolName: symbol, accessibilityDescription: nil)
        }
        add("管理小组件…", "slider.horizontal.3", #selector(openManager))
        menu.addItem(.separator())
        add("新建桌面文件夹", "folder.badge.plus", #selector(newFolder))
        add("新建时钟与日期", "clock", #selector(newClock))
        add(store.library.locked ? "解锁组件位置" : "锁定组件位置", store.library.locked ? "lock.open" : "lock", #selector(lock))
        add(loginItem.needsApproval ? "登录时启动（待允许）…" : "登录时启动", "power", #selector(toggleLogin))
        menu.items.last?.state = loginItem.enabled ? .on : .off
        if loginItem.needsApproval {
            add("移除待允许的登录项", "minus.circle", #selector(removePendingLogin))
        }
        menu.addItem(.separator())
        menu.addItem(withTitle: "退出桌屿", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q").target = NSApp
    }
}
