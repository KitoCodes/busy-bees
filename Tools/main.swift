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

/// The picture at the top of the GitHub page.
struct BannerView: View {
    var body: some View {
        ZStack(alignment: .leading) {
            LinearGradient(colors: [Color(red: 0.80, green: 0.93, blue: 1.0), Color(red: 0.53, green: 0.78, blue: 0.97)],
                           startPoint: .top, endPoint: .bottom)
            // The bee's flight path, with one loop.
            Path { path in
                path.move(to: CGPoint(x: 1290, y: 78))
                path.addCurve(to: CGPoint(x: 1130, y: 150), control1: CGPoint(x: 1230, y: 60), control2: CGPoint(x: 1170, y: 90))
                path.addCurve(to: CGPoint(x: 1190, y: 215), control1: CGPoint(x: 1095, y: 205), control2: CGPoint(x: 1150, y: 262))
                path.addCurve(to: CGPoint(x: 1072, y: 178), control1: CGPoint(x: 1222, y: 172), control2: CGPoint(x: 1140, y: 142))
            }
            .stroke(.white, style: StrokeStyle(lineWidth: 5, lineCap: .round, dash: [1, 15]))
            BeeBody(face: .happy).scaleEffect(2.5).position(x: 925, y: 165)
            VStack(alignment: .leading, spacing: 10) {
                Text("Busy Bees").font(.system(size: 92, weight: .bold, design: .rounded))
                Text("See which Claude agents are working,\nand which one needs you.")
                    .font(.system(size: 31, weight: .medium, design: .rounded)).lineSpacing(4)
            }
            .foregroundStyle(BeeView.ink)
            .padding(.leading, 72)
        }
        .frame(width: 1280, height: 340)
        .clipShape(RoundedRectangle(cornerRadius: 44, style: .continuous))
    }
}

let now = Date.now
@MainActor func bee(_ id: Int32, _ title: String, _ folder: String, _ state: Agent.State, _ minutes: Double,
                    _ home: Agent.Home = .app(chat: "x"), helpers: [String] = [], peek: ChatPeek? = nil) -> Agent {
    Agent(id: id, title: title, folder: folder, state: state, since: now.addingTimeInterval(-minutes * 60), home: home, helpers: helpers, peek: peek)
}
let waiting = bee(1, "Fix the booking page", "bakery-site", .waiting(reason: "permission prompt"), 2)
let working = bee(2, "Write the launch plan", "Website", .working, 12, helpers: ["Read the old plan", "Check the prices"])
let terminal = bee(3, "Clean up photos", "Home folder", .working, 0, .terminal)
let command = bee(4, "Test server", "volunteer-hub", .background, 90, .terminal)
let unknown = bee(5, "Untitled chat", "Unknown folder", .unknown, 0, .other)
let resting = (10..<16).map { bee($0, ["Chess trainer", "Economics notes", "Winter poster"][Int($0) % 3], "School", .idle, Double($0 - 9) * 9) }
let long = bee(6, "A very long chat title that can't possibly fit on one line of this panel", "a-folder-with-a-very-long-name", .waiting(reason: "input needed"), 5000,
               helpers: ["A helper whose job also has a name that is much too long for the panel"])
let detailedWaiting = bee(1, "Fix the booking page", "bakery-site", .waiting(reason: "permission prompt"), 2,
    peek: ChatPeek(asked: "The booking button does nothing on phones. Can you fix it?", steps: ["Reading booking.js", "Changing booking.js", "Run the booking tests"]))
let detailedWorking = bee(2, "Write the launch plan", "Website", .working, 12, helpers: ["Check the prices"],
    peek: ChatPeek(asked: "Write a one-page launch plan", steps: ["Reading old-plan.md", "Searching the web", "I have the dates. Now I'll write the first draft."]))
let states: [(String, PanelState, Bool?)] = [
    ("empty", PanelState(), nil),
    ("resting", PanelState(agents: Array(resting.prefix(3)), now: now), nil),
    ("working", PanelState(agents: [working, terminal] + resting, now: now), nil),
    ("needs-you", PanelState(agents: [waiting, working, terminal] + resting, now: now), nil),
    ("detailed", PanelState(agents: [detailedWaiting, detailedWorking] + resting, now: now), nil),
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
for dark in [false, true] {
    let settings = SettingsView(theme: .constant(.honey), appearance: .constant(.automatic), detailed: .constant(true),
                                keepResting: .constant(.hour), showsCount: .constant(true), showsWindowAtStart: .constant(true), opensAtLogin: false)
        .background(Color(nsColor: .windowBackgroundColor))
        .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
    try png(settings, scale: 2, dark: dark, to: folder.appendingPathComponent("settings-\(dark ? "dark" : "light").png"))
}
for theme in Theme.allCases {
    for dark in [false, true] {
        let view = PanelView(state: PanelState(agents: [waiting, working], now: now)).environment(\.theme, theme)
            .background(Color(nsColor: .windowBackgroundColor))
            .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
        try png(view, scale: 2, dark: dark, to: folder.appendingPathComponent("theme-\(theme.rawValue)-\(dark ? "dark" : "light").png"))
    }
}
try png(BannerView(), scale: 2, to: folder.appendingPathComponent("banner.png"))
for step in OpenStep.Step.allCases {
    for dark in [false, true] {
        try png(OpenStep(step: step, app: "Busy Bees"), scale: 2, dark: dark,
                to: folder.appendingPathComponent("open-\(step.rawValue)-\(dark ? "dark" : "light").png"))
    }
}
for scale in [1, 2] { try png(DiskImageView(), scale: CGFloat(scale), to: folder.appendingPathComponent("disk-image@\(scale)x.png")) }
try png(GlyphSheet(), scale: 6, to: folder.appendingPathComponent("menu-bar.png"))
for step in 0..<WelcomeView.steps {
    for dark in [false, true] {
        let welcome = WelcomeView(detailed: .constant(false), step: step)
            .background(Color(nsColor: .windowBackgroundColor))
            .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
        try png(welcome, scale: 2, dark: dark, to: folder.appendingPathComponent("welcome-\(step + 1)-\(dark ? "dark" : "light").png"))
    }
}
let iconset = folder.appendingPathComponent("AppIcon.iconset")
try FileManager.default.createDirectory(at: iconset, withIntermediateDirectories: true)
for points in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let name = "icon_\(points)x\(points)\(scale == 2 ? "@2x" : "").png"
        try png(AppIconView(small: points * scale <= 64), scale: CGFloat(points * scale) / 1024, to: iconset.appendingPathComponent(name))
    }
}
