import AppKit
import XCTest
@testable import DeskIsle

final class WidgetTests: XCTestCase {
    func testDefaultFolderAndLaunchURLs() throws {
        let item = try XCTUnwrap(Library.initial.widgets.first)
        XCTAssertEqual(item.kind, .folder)
        XCTAssertEqual(item.size, .medium)
        XCTAssertEqual(item.apps.count, 8)
        for app in item.apps {
            XCTAssertNotNil(app.resolved)
            XCTAssertFalse(app.name.isEmpty)
        }
        XCTAssertNil(AppShortcut(url: URL(fileURLWithPath: "/Applications")))
        XCTAssertNil(AppShortcut(url: URL(fileURLWithPath: "/not-real.app")))
        XCTAssertNil(AppShortcut(url: URL(string: "https://example.com/app.app")!))
    }

    func testCatalogAndPages() throws {
        let apps = AppShortcut.installed()
        XCTAssertTrue(apps.contains { $0.bundleID == "com.apple.Notes" })
        XCTAssertTrue(apps.contains { $0.bundleID == "com.apple.finder" })
        XCTAssertGreaterThanOrEqual(apps.count, 17)
        var item = WidgetItem(kind: .folder, title: "测试")
        XCTAssertTrue(item.page(3).isEmpty)
        item.add(Array(apps.prefix(17)) + Array(apps.prefix(10)))
        XCTAssertEqual(item.apps.count, 17)
        XCTAssertEqual(item.pageCount, 3)
        XCTAssertEqual(item.page(-1).count, 8)
        XCTAssertEqual(item.page(99).count, 1)
        XCTAssertEqual(item.page(1).first, apps[8])
        item.size = .large
        XCTAssertEqual(item.pageCount, 2)
        XCTAssertEqual(item.page(0).count, 16)
        XCTAssertEqual(item.page(1).first, apps[16])
        item.move(apps[0].id, to: apps[16].id)
        XCTAssertEqual(item.page(1).first, apps[0])
        item.move(apps[0].id, to: apps[1].id)
        XCTAssertEqual(item.apps, Array(apps.prefix(17)))
    }

    func testDesktopLayout() {
        let desktop = CGRect(x: -1440, y: 76, width: 1440, height: 800)
        var frames = [CGRect]()
        for size in [WidgetSize.medium, .small, .large, .medium, .small] {
            let frame = Placement.availableFrame(size: size.dimensions, in: desktop, avoiding: frames)
            XCTAssertTrue(desktop.contains(frame))
            XCTAssertFalse(frames.contains { $0.intersects(frame) })
            frames.append(frame)
            let position = Placement(display: 2, frame: frame, desktop: desktop)
            XCTAssertEqual(position.frame(in: desktop, size: frame.size), frame)
            let other = CGRect(x: 0, y: 0, width: 800, height: 540)
            XCTAssertTrue(other.contains(position.frame(in: other, size: WidgetSize.large.dimensions)))
        }
    }

    func testSaveAndReload() throws {
        let dir = FileManager.default.temporaryDirectory.appending(path: UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: dir) }
        let url = dir.appending(path: "widgets.json")
        let store = WidgetStore(file: url)
        let original = try XCTUnwrap(store.selectedID)
        store.toggleLock()
        store.update(original) { $0.visible = false; $0.palette = .mint }
        let clock = store.create(.clock)
        let folder = store.create(.folder)
        store.update(folder) { $0.add(Library.initial.widgets[0].apps); $0.size = .large }
        store.update(clock) { $0.showsSeconds = true }
        store.save()
        XCTAssertNil(store.saveError)
        let restored = WidgetStore(file: url)
        XCTAssertEqual(restored.library, store.library)
        for item in restored.library.widgets { restored.remove(item.id) }
        restored.save()
        XCTAssertTrue(WidgetStore(file: url).library.widgets.isEmpty)
    }

    func testCustomWidgetIconsAndLegacyCompatibility() throws {
        let dir = FileManager.default.temporaryDirectory.appending(path: UUID().uuidString)
        defer { try? FileManager.default.removeItem(at: dir) }
        let url = dir.appending(path: "widgets.json")

        // Verify legacy JSON without an "icon" key decodes cleanly.
        let legacyJSON = """
        {"locked":false,"widgets":[{"apps":[],"id":"\(UUID().uuidString)","kind":"folder","palette":"frost","showsLabels":true,"showsSeconds":false,"size":"medium","title":"旧版文件夹","visible":true}]}
        """
        try FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
        try Data(legacyJSON.utf8).write(to: url)
        let store = WidgetStore(file: url)
        let id = try XCTUnwrap(store.selectedID)
        XCTAssertNil(store.item(id)?.icon)

        // Symbol and emoji icons persist cleanly.
        store.setIcon(.symbol("cpu"), for: id)
        store.save()
        XCTAssertEqual(WidgetStore(file: url).item(id)?.icon, .symbol("cpu"))

        store.setIcon(.emoji("🤖"), for: id)
        store.save()
        XCTAssertEqual(WidgetStore(file: url).item(id)?.icon, .emoji("🤖"))

        // Custom local image is imported into icons/ and cleaned up when reset.
        let sampleURL = dir.appending(path: "sample.png")
        let colorSpace = CGColorSpace(name: CGColorSpace.sRGB)!
        let ctx = try XCTUnwrap(CGContext(data: nil, width: 64, height: 64, bitsPerComponent: 8, bytesPerRow: 0,
                                          space: colorSpace, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        ctx.setFillColor(CGColor(colorSpace: colorSpace, components: [0.5, 0.3, 0.8, 1])!)
        ctx.fill(CGRect(x: 0, y: 0, width: 64, height: 64))
        let png = try XCTUnwrap(NSBitmapImageRep(cgImage: try XCTUnwrap(ctx.makeImage())).representation(using: .png, properties: [:]))
        try png.write(to: sampleURL)

        try store.setCustomImageIcon(for: id, from: sampleURL)
        store.save()
        guard case .image(let savedName) = store.item(id)?.icon else {
            return XCTFail("Expected custom image icon")
        }
        let iconFile = store.iconsDirectory.appending(path: savedName)
        XCTAssertTrue(FileManager.default.fileExists(atPath: iconFile.path))
        let reloaded = WidgetStore(file: url)
        XCTAssertEqual(reloaded.item(id)?.icon, .image(savedName))
        XCTAssertNotNil(reloaded.iconImage(named: savedName))

        reloaded.setIcon(nil, for: id)
        reloaded.save()
        XCTAssertNil(WidgetStore(file: url).item(id)?.icon)
        XCTAssertFalse(FileManager.default.fileExists(atPath: iconFile.path))
    }
}
