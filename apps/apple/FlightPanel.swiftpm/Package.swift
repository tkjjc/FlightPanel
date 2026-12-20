// swift-tools-version: 5.9
import PackageDescription
import AppleProductTypes

let package = Package(
    name: "FlightPanel",
    platforms: [.iOS(.v16)],
    products: [
        .iOSApplication(
            name: "FlightPanel",
            targets: ["FlightClient"],
            bundleIdentifier: "org.flightpanel.deck",
            displayVersion: "0.1.0",
            bundleVersion: "1",
            appIcon: .placeholder(icon: .rocket),
            accentColor: .presetColor(.teal),
            supportedDeviceFamilies: [.phone, .pad],
            supportedInterfaceOrientations: [.landscapeRight, .landscapeLeft, .portrait(.when(deviceFamilies: [.pad])), .portraitUpsideDown(.when(deviceFamilies: [.pad]))],
            additionalInfoPlistContentFilePath: "Support/Info.plist"
        )
    ],
    targets: [.executableTarget(name: "FlightClient", path: "Sources", resources: [.copy("Licenses")])]
)
