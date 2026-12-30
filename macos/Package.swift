// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "HQnime",
    platforms: [.macOS(.v14)],
    targets: [
        .executableTarget(
            name: "HQnime",
            path: "Sources/HQnime"
        ),
    ]
)
