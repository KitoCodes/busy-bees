import SwiftUI

/// The bee: napping when nobody works, buzzing when someone does, worried when you are needed.
struct BeeView: View {
    var mood: PanelState.Mood
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var hops = 0

    nonisolated static let honey = [Color(red: 1.0, green: 0.82, blue: 0.30), Color(red: 0.96, green: 0.62, blue: 0.13)]
    static let ink = Color(red: 0.23, green: 0.16, blue: 0.12)

    var body: some View {
        BeeBody(face: face)
            .frame(width: 104, height: 80)
            .overlay(alignment: .topTrailing) { badge.offset(x: 8, y: -2) }
            // One small hop when something changes. Nothing keeps moving after that.
            .keyframeAnimator(initialValue: 0.0, trigger: hops) { bee, height in
                bee.offset(y: height)
            } keyframes: { _ in
                CubicKeyframe(-7, duration: 0.14)
                SpringKeyframe(0, duration: 0.45, spring: Spring(response: 0.32, dampingRatio: 0.6))
            }
            .onChange(of: mood) { _, new in
                if new == .working || new == .needsYou, !reduceMotion { hops += 1 }
            }
            .accessibilityHidden(true) // the headline says the same thing in words
    }

    private var face: BeeBody.Face {
        switch mood {
        case .empty, .resting: .asleep
        case .working: .happy
        case .needsYou, .confused: .worried
        }
    }

    @ViewBuilder private var badge: some View {
        switch mood {
        case .empty, .resting: badge("zzz", Color(red: 0.42, green: 0.45, blue: 0.68))
        case .working: EmptyView()
        case .needsYou: badge("exclamationmark", Color(red: 0.86, green: 0.26, blue: 0.20))
        case .confused: badge("questionmark", Color(red: 0.42, green: 0.45, blue: 0.68))
        }
    }

    private func badge(_ symbol: String, _ color: Color) -> some View {
        Image(systemName: symbol)
            .font(.system(size: 12, weight: .bold))
            .foregroundStyle(.white)
            .frame(width: 26, height: 26)
            .background(color, in: Circle())
            .overlay(Circle().strokeBorder(.white, lineWidth: 2))
    }
}

/// The drawing itself, 104 by 80 points. The app icon uses it too.
struct BeeBody: View {
    enum Face { case asleep, happy, worried }
    var face: Face
    var bold = false // bigger features for tiny icons
    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.theme) private var theme

    /// Antennae and sting sit on the panel itself, so they need a lighter colour in dark mode.
    private var outline: Color { colorScheme == .dark ? Color(red: 0.80, green: 0.62, blue: 0.42) : BeeView.ink }

    var body: some View {
        ZStack {
            wing.rotationEffect(.degrees(face == .asleep ? -38 : -16), anchor: .bottom).offset(x: 2, y: -25)
            wing.rotationEffect(.degrees(face == .asleep ? 2 : 24), anchor: .bottom).offset(x: 14, y: -25)
            Triangle().fill(outline).frame(width: 13, height: 13).offset(x: 46, y: 11) // sting
            Capsule(style: .circular)
                .fill(LinearGradient(colors: theme.colors, startPoint: .top, endPoint: .bottom))
                .overlay(alignment: .leading) {
                    HStack(spacing: bold ? 9 : 8) { stripe; stripe }.padding(.leading, 45)
                }
                .clipShape(Capsule(style: .circular))
                .frame(width: 86, height: 54)
                .offset(y: 11)
            if !bold { antennae.offset(x: -27, y: -21) }
            features.offset(x: -20, y: 9)
        }
        .frame(width: 104, height: 80)
    }

    private var stripe: some View { Rectangle().fill(BeeView.ink).frame(width: bold ? 11 : 10) }

    private var wing: some View {
        Ellipse()
            .fill(Color(red: 0.80, green: 0.91, blue: 1.0).opacity(0.9))
            .overlay(Ellipse().strokeBorder(Color(red: 0.45, green: 0.63, blue: 0.82), lineWidth: 1.5))
            .frame(width: 22, height: 32)
    }

    private var antennae: some View {
        ZStack {
            ForEach([-1.0, 1.0], id: \.self) { side in
                Path { path in
                    path.move(to: CGPoint(x: 14 + side * 4, y: 15))
                    path.addQuadCurve(to: CGPoint(x: 14 + side * 9, y: 3), control: CGPoint(x: 14 + side * 4, y: 6))
                }
                .stroke(outline, style: StrokeStyle(lineWidth: 2.4, lineCap: .round))
                Circle().fill(outline).frame(width: 5, height: 5).position(x: 14 + side * 9, y: 3)
            }
        }
        .frame(width: 28, height: 15)
    }

    private var features: some View {
        VStack(spacing: 4) {
            HStack(spacing: bold ? 9 : 12) { eye; eye }
            Group {
                switch face {
                case .asleep: Capsule().frame(width: 6, height: 2.4)
                case .happy: Arc().stroke(style: line).frame(width: 13, height: 4)
                case .worried: Circle().frame(width: 6, height: 6)
                }
            }
            .frame(height: 6)
        }
        .foregroundStyle(BeeView.ink)
    }

    @ViewBuilder private var eye: some View {
        if face == .asleep {
            Arc().stroke(style: line).frame(width: 8, height: 3).frame(height: 10)
        } else {
            Capsule().frame(width: bold ? 8 : 6, height: bold ? 13 : 10)
        }
    }

    private var line: StrokeStyle { StrokeStyle(lineWidth: 2.4, lineCap: .round) }
}

private struct Arc: Shape {
    func path(in rect: CGRect) -> Path {
        Path { path in
            path.move(to: CGPoint(x: rect.minX, y: rect.minY))
            path.addQuadCurve(to: CGPoint(x: rect.maxX, y: rect.minY), control: CGPoint(x: rect.midX, y: rect.maxY + rect.height))
        }
    }
}

private struct Triangle: Shape {
    func path(in rect: CGRect) -> Path {
        Path { path in
            path.move(to: CGPoint(x: rect.minX, y: rect.minY))
            path.addLine(to: CGPoint(x: rect.maxX, y: rect.midY))
            path.addLine(to: CGPoint(x: rect.minX, y: rect.maxY))
            path.closeSubpath()
        }
    }
}
