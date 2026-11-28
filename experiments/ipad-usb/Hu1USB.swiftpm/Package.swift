// swift-tools-version: 5.9
import PackageDescription
import AppleProductTypes

let package = Package(
    name: "Hu1USB",
    platforms: [.iOS("16.0")],
    products: [
        .iOSApplication(name: "Hu1 USB Lab", targets: ["AppModule"],
                        bundleIdentifier: "io.github.ya0hu1.display.ipadlab",
                        displayVersion: "0.1", bundleVersion: "1",
                        appIcon: .asset("AppIcon"), accentColor: .presetColor(.blue),
                        supportedDeviceFamilies: [.pad],
                        supportedInterfaceOrientations: [.portrait, .landscapeLeft, .landscapeRight,
                                                         .portraitUpsideDown(.when(deviceFamilies: [.pad]))])
    ],
    targets: [.executableTarget(name: "AppModule", path: "App", resources: [.process("Assets.xcassets")])]
)
