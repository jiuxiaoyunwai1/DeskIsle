// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "DeskIsle",
    defaultLocalization: "zh-Hans",
    platforms: [.macOS(.v14)],
    targets: [
        .executableTarget(name: "DeskIsle"),
        .testTarget(name: "DeskIsleTests", dependencies: ["DeskIsle"])
    ]
)
