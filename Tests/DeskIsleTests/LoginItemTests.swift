import AppKit
import ServiceManagement
import XCTest
@testable import DeskIsle

final class LoginItemTests: XCTestCase {
    private final class Service: LoginService {
        var status: SMAppService.Status = .notRegistered
        var registeredStatus: SMAppService.Status = .enabled
        var error: Error?
        var calls: [Bool] = []

        func register() throws {
            calls.append(true)
            if let error { throw error }
            status = registeredStatus
        }

        func unregister() throws {
            calls.append(false)
            if let error { throw error }
            status = .notRegistered
        }
    }

    func testOptInAndExternalChanges() {
        let service = Service()
        let item = LoginItem(service: service)
        XCTAssertFalse(item.enabled)
        XCTAssertTrue(service.calls.isEmpty)
        XCTAssertNil(item.request(true))
        XCTAssertTrue(item.enabled)
        XCTAssertNil(item.request(true))
        XCTAssertNil(item.request(false))
        XCTAssertFalse(item.enabled)
        service.status = .enabled
        item.refresh()
        XCTAssertTrue(item.enabled)
        XCTAssertEqual(service.calls, [true, false])
    }

    func testApprovalPendingAndCancellation() {
        let service = Service()
        service.registeredStatus = .requiresApproval
        let item = LoginItem(service: service)
        XCTAssertEqual(item.request(true), .approval)
        XCTAssertFalse(item.enabled)
        XCTAssertTrue(item.needsApproval)
        XCTAssertEqual(item.request(true), .approval)
        XCTAssertNil(item.request(false))
        XCTAssertFalse(item.needsApproval)
        XCTAssertEqual(service.calls, [true, false])
    }

    func testFailureNeverReportsAnUnconfirmedChange() {
        let service = Service()
        let item = LoginItem(service: service)
        service.error = NSError(domain: "LoginItemTests", code: 1, userInfo: [NSLocalizedDescriptionKey: "拒绝"])
        XCTAssertEqual(item.request(true), .failure("拒绝"))
        XCTAssertFalse(item.enabled)
        service.status = .enabled
        XCTAssertEqual(item.request(false), .failure("拒绝"))
        XCTAssertTrue(item.enabled)
        service.status = .notFound
        service.error = nil
        service.registeredStatus = .notFound
        XCTAssertNotNil(item.request(true))
        XCTAssertFalse(item.enabled)
    }

    func testManualLaunchAndLoginEvent() {
        XCTAssertFalse(LoginItem.isLoginLaunch(nil))
        let event = NSAppleEventDescriptor(eventClass: AEEventClass(kCoreEventClass), eventID: AEEventID(kAEOpenApplication),
                                           targetDescriptor: nil, returnID: AEReturnID(kAutoGenerateReturnID),
                                           transactionID: AETransactionID(kAnyTransactionID))
        XCTAssertFalse(LoginItem.isLoginLaunch(event))
        event.setParam(NSAppleEventDescriptor(enumCode: OSType(keyAELaunchedAsLogInItem)), forKeyword: AEKeyword(keyAEPropData))
        XCTAssertTrue(LoginItem.isLoginLaunch(event))
    }
}
