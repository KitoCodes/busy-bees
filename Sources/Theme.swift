import SwiftUI

/// The colour of the bee and of working agents. Red stays free for agents that need you.
enum Theme: String, CaseIterable {
    case honey, mint, sky, lavender, rose

    var name: String { rawValue.capitalized }

    /// Top and bottom of the bee. All light enough for its dark stripes to show.
    var colors: [Color] {
        switch self {
        case .honey: BeeView.honey
        case .mint: [Color(red: 0.62, green: 0.91, blue: 0.70), Color(red: 0.30, green: 0.75, blue: 0.55)]
        case .sky: [Color(red: 0.60, green: 0.85, blue: 1.0), Color(red: 0.31, green: 0.65, blue: 0.95)]
        case .lavender: [Color(red: 0.84, green: 0.76, blue: 1.0), Color(red: 0.66, green: 0.54, blue: 0.94)]
        case .rose: [Color(red: 1.0, green: 0.78, blue: 0.85), Color(red: 0.95, green: 0.55, blue: 0.70)]
        }
    }
}

extension EnvironmentValues {
    private struct ThemeKey: EnvironmentKey { static let defaultValue = Theme.honey }
    var theme: Theme {
        get { self[ThemeKey.self] }
        set { self[ThemeKey.self] = newValue }
    }
}

enum Appearance: String, CaseIterable {
    case automatic, light, dark

    var name: String { self == .automatic ? "Same as Mac" : rawValue.capitalized }

    /// nil follows the Mac.
    var native: NSAppearance? {
        switch self {
        case .automatic: nil
        case .light: NSAppearance(named: .aqua)
        case .dark: NSAppearance(named: .darkAqua)
        }
    }
}

/// Makes the surrounding window light or dark. Not `NSApp.appearance`: that could also reach the bee in the
/// menu bar, which has to match the menu bar and not the window.
struct WindowAppearance: NSViewRepresentable {
    var appearance: Appearance

    func makeNSView(context: Context) -> Probe { Probe() }
    func updateNSView(_ view: Probe, context: Context) { view.wanted = appearance }

    final class Probe: NSView {
        var wanted = Appearance.automatic { didSet { apply() } }
        override func viewDidMoveToWindow() {
            super.viewDidMoveToWindow()
            apply()
        }
        private func apply() { window?.appearance = wanted.native }
    }
}
