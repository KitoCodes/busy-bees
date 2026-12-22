// Draws the app icon and a picture of every panel state, light and dark. All names are made up.
import AppKit
import SwiftUI

let folder = URL(fileURLWithPath: CommandLine.arguments[1])

@MainActor func png(_ view: some View, scale: CGFloat, dark: Bool = false, to url: URL) throws {
    let host = NSHostingView(rootView: view)
    // Controls only draw their real look inside a window.
    let window = NSWindow(contentRect: .zero, styleMask: .borderless, backing: .buffered, defer: false)
    window.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
    window.backgroundColor = .clear
    window.contentView = host
    let size = host.fittingSize
    window.setContentSize(size)
    host.layoutSubtreeIfNeeded()
    RunLoop.main.run(until: .now + 0.1)
    let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: Int(size.width * scale), pixelsHigh: Int(size.height * scale),
                                  bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                                  colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    bitmap.size = size
    host.cacheDisplay(in: host.bounds, to: bitmap)
    try bitmap.representation(using: .png, properties: [:])!.write(to: url)
}

struct AppIconView: View {
    /// Antennae turn to mush at small sizes, so tiny icons leave them out.
    var small: Bool

    var body: some View {
        ZStack {
            LinearGradient(colors: [Color(red: 0.74, green: 0.90, blue: 1.0), Color(red: 0.42, green: 0.70, blue: 0.95)],
                           startPoint: .top, endPoint: .bottom)
            BeeBody(face: .happy, bold: small).scaleEffect(small ? 7.0 : 6.4).offset(x: -10, y: small ? 0 : 10)
        }
        .frame(width: 824, height: 824)
        .clipShape(RoundedRectangle(cornerRadius: 186, style: .continuous))
        .frame(width: 1024, height: 1024)
    }
}

/// The menu bar icon in every state, on light and dark menu bars.
struct GlyphSheet: View {
    var body: some View {
        VStack(spacing: 0) {
            ForEach([Color.white, Color.black], id: \.self) { bar in
                HStack(spacing: 18) {
                    ForEach(MenuBarGlyph.Look.allCases, id: \.self) { look in
                        HStack(spacing: 3) {
                            Image(nsImage: MenuBarGlyph.image(look))
                            if look == .working { Text("2") }
                        }
                    }
                }
                .foregroundStyle(bar == .white ? .black : .white)
                .padding(8)
                .background(bar)
            }
        }
    }
}

let now = Date.now
@MainActor func bee(_ id: Int32, _ title: String, _ folder: String, _ state: Agent.State, _ minutes: Double,
                    _ home: Agent.Home = .app(chat: "x"), helpers: [String] = []) -> Agent {
    Agent(id: id, title: title, folder: folder, state: state, since: now.addingTimeInterval(-minutes * 60), home: home, helpers: helpers)
}
let waiting = bee(1, "Fix the booking page", "cafe-bot", .waiting(reason: "permission prompt"), 2)
let working = bee(2, "Write the launch plan", "Website", .working, 12, helpers: ["Read the old plan", "Check the prices"])
let terminal = bee(3, "Clean up photos", "Home folder", .working, 0, .terminal)
let command = bee(4, "Test server", "volunteer-hub", .background, 90, .terminal)
let unknown = bee(5, "Untitled chat", "Unknown folder", .unknown, 0, .other)
let resting = (10..<16).map { bee($0, ["Chess trainer", "Economics notes", "Winter poster"][Int($0) % 3], "School", .idle, Double($0 - 9) * 200) }
let long = bee(6, "A very long chat title that can't possibly fit on one line of this panel", "a-folder-with-a-very-long-name", .waiting(reason: "input needed"), 5000,
               helpers: ["A helper whose job also has a name that is much too long for the panel"])
let states: [(String, PanelState, Bool?)] = [
    ("empty", PanelState(), nil),
    ("resting", PanelState(agents: Array(resting.prefix(3)), now: now), nil),
    ("working", PanelState(agents: [working, terminal] + resting, now: now), nil),
    ("needs-you", PanelState(agents: [waiting, working, terminal] + resting, now: now), nil),
    ("everything", PanelState(agents: [long, waiting, working, terminal, unknown, command] + resting, now: now), nil),
    ("resting-open", PanelState(agents: [command, unknown] + Array(resting.prefix(3)), now: now), true),
    ("problem", PanelState(problem: true), nil),
]

_ = NSApplication.shared
for (name, state, showsResting) in states {
    for dark in [false, true] {
        let view = PanelView(state: state, showsResting: showsResting)
            .background(Color(nsColor: .windowBackgroundColor))
            .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
        try png(view, scale: 2, dark: dark, to: folder.appendingPathComponent("\(name)-\(dark ? "dark" : "light").png"))
    }
}
try png(GlyphSheet(), scale: 6, to: folder.appendingPathComponent("menu-bar.png"))
let iconset = folder.appendingPathComponent("AppIcon.iconset")
try FileManager.default.createDirectory(at: iconset, withIntermediateDirectories: true)
for points in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let name = "icon_\(points)x\(points)\(scale == 2 ? "@2x" : "").png"
        try png(AppIconView(small: points * scale <= 64), scale: CGFloat(points * scale) / 1024, to: iconset.appendingPathComponent(name))
    }
}
