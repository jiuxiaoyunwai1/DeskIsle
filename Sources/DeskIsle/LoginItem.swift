import AppKit
import Combine
import ServiceManagement

protocol LoginService {
    var status: SMAppService.Status { get }
    func register() throws
    func unregister() throws
}

extension SMAppService: LoginService {}

final class LoginItem: ObservableObject {
    private let service: LoginService
    @Published private(set) var status: SMAppService.Status
    var enabled: Bool { status == .enabled }
    var needsApproval: Bool { status == .requiresApproval }

    init(service: LoginService = SMAppService.mainApp) {
        self.service = service
        status = service.status
    }

    // The event is only available during launch. Even a registered app can be opened manually.
    static func isLoginLaunch(_ event: NSAppleEventDescriptor?) -> Bool {
        guard let event, event.eventID == kAEOpenApplication else { return false }
        return event.paramDescriptor(forKeyword: AEKeyword(keyAEPropData))?.enumCodeValue == keyAELaunchedAsLogInItem
            || event.paramDescriptor(forKeyword: AEKeyword(keyAELaunchedAsLogInItem))?.booleanValue == true
    }

    func refresh() {
        let current = service.status
        if current != status { status = current }
    }

    enum Problem: Equatable {
        case approval
        case failure(String)
    }

    // Confirm changes against macOS, including when the user has changed the setting externally.
    func request(_ enable: Bool) -> Problem? {
        refresh()
        if enable && needsApproval { return .approval }
        let target: SMAppService.Status = enable ? .enabled : .notRegistered
        if status == target { return nil }

        var failure: String?
        do {
            if enable { try service.register() }
            else { try service.unregister() }
        } catch { failure = error.localizedDescription }
        refresh()
        if status == target { return nil }
        if enable && needsApproval { return .approval }
        return .failure(failure ?? "macOS 未能确认登录项状态。请检查「系统设置」中的登录项。")
    }

    func setEnabled(_ enable: Bool) {
        guard let problem = request(enable) else { return }
        let alert = NSAlert()
        switch problem {
        case .approval:
            alert.messageText = "请允许桌屿在登录时启动"
            alert.informativeText = "在「系统设置」的「登录项」中允许桌屿后，开关会自动更新。"
        case .failure(let message):
            alert.messageText = enable ? "无法开启登录时启动" : "无法关闭登录时启动"
            alert.informativeText = message + "\n\n可在「系统设置」的「登录时打开」列表中手动添加或移除桌屿。"
        }
        alert.addButton(withTitle: "打开登录项设置")
        alert.addButton(withTitle: "稍后")
        NSApp.activate(ignoringOtherApps: true)
        if alert.runModal() == .alertFirstButtonReturn { openSettings() }
    }

    func openSettings() { SMAppService.openSystemSettingsLoginItems() }
}
