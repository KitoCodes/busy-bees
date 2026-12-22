import SwiftUI

struct PanelActions {
    var open: @MainActor (Int32) -> Void = { _ in }
    var clear: @MainActor (Int32) -> Void = { _ in }
    var openSettings: @MainActor () -> Void = {}
    var quit: @MainActor () -> Void = {}
}

struct PanelView: View {
    var state: PanelState
    var actions = PanelActions()
    /// nil until you choose. Then resting agents show only when nobody else is listed.
    @State var showsResting: Bool?
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    private var restingIsOpen: Bool { showsResting ?? state.active.isEmpty }

    var body: some View {
        VStack(spacing: 14) {
            BeeView(mood: state.mood).padding(.top, 10)

            VStack(spacing: 4) {
                Text(state.headline).font(.title2.weight(.semibold))
                Text(state.advice)
                    .foregroundStyle(.secondary)
                    .multilineTextAlignment(.center)
                    .fixedSize(horizontal: false, vertical: true)
            }
            .contentTransition(.opacity)
            .animation(.easeOut(duration: 0.15), value: [state.headline, state.advice])
            .accessibilityElement(children: .combine)

            // A short list takes only the room it needs. A long one scrolls.
            if lineCount > 14 {
                ScrollView { list.padding(.bottom, 14) }
                    .frame(height: 400)
                    // A soft edge shows there is more below.
                    .mask(VStack(spacing: 0) {
                        Color.black
                        LinearGradient(colors: [.black, .clear], startPoint: .top, endPoint: .bottom).frame(height: 18)
                    })
            } else {
                list
            }

            HStack {
                Text(state.active.isEmpty && state.resting.isEmpty ? "" : "Click an agent to open it.")
                    .font(.caption)
                    .foregroundStyle(.secondary)
                Spacer()
                Button(action: actions.openSettings) { Image(systemName: "gearshape") }
                    .help("Settings")
                    .accessibilityLabel("Settings")
                Button("Quit", action: actions.quit)
            }
        }
        .padding(16)
        .frame(width: 360)
    }

    private var lineCount: Int {
        let resting = restingIsOpen ? state.resting.count * 2 : 0
        return state.active.reduce(0) { $0 + 2 + $1.helpers.count + ($1.peek.map { $0.steps.count + ($0.asked == nil ? 0 : 1) } ?? 0) } + resting
    }

    @ViewBuilder private var list: some View {
        VStack(spacing: 6) {
            ForEach(state.active) { row in
                AgentRow(row: row, open: { actions.open(row.id) }, clear: { actions.clear(row.id) })
            }
            if !state.resting.isEmpty {
                restingHeader
                if restingIsOpen {
                    ForEach(state.resting) { row in
                        AgentRow(row: row, open: { actions.open(row.id) }, clear: { actions.clear(row.id) })
                    }
                }
            }
        }
    }

    private var restingHeader: some View {
        Button {
            withAnimation(reduceMotion ? nil : .easeOut(duration: 0.18)) { showsResting = !restingIsOpen }
        } label: {
            HStack(spacing: 6) {
                Image(systemName: "chevron.right")
                    .font(.caption.weight(.bold))
                    .rotationEffect(.degrees(restingIsOpen ? 90 : 0))
                Text("\(state.resting.count) resting")
                Spacer()
            }
            .foregroundStyle(.secondary)
            .padding(.horizontal, 10)
            .padding(.vertical, 6)
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .accessibilityLabel("\(state.resting.count) resting agents")
        .accessibilityValue(restingIsOpen ? "Shown" : "Hidden")
    }
}

private struct AgentRow: View {
    var row: PanelState.Row
    var open: () -> Void
    var clear: () -> Void
    @State private var isHovered = false
    @Environment(\.theme) private var theme

    var body: some View {
        Button(action: open) {
            HStack(alignment: .top, spacing: 10) {
                marker.frame(width: 28, height: 28).padding(.top, 2)
                VStack(alignment: .leading, spacing: 2) {
                    Text(row.title)
                        .font(.body.weight(.medium))
                        .lineLimit(1)
                        .padding(.trailing, row.canClear ? 20 : 0) // room for the close button
                    HStack(alignment: .firstTextBaseline, spacing: 8) {
                        Text(row.status)
                            .font(.callout)
                            .foregroundStyle(row.look == .waiting ? AnyShapeStyle(Self.alert) : AnyShapeStyle(.secondary))
                            .layoutPriority(1)
                        Spacer(minLength: 0)
                        HStack(spacing: 3) {
                            Text(row.folder).truncationMode(.middle)
                            Text("· \(row.place)").layoutPriority(1)
                        }
                        .font(.caption)
                        .foregroundStyle(.secondary)
                    }
                    .lineLimit(1)
                    ForEach(Array(row.helpers.enumerated()), id: \.offset) { _, helper in
                        Label(helper, systemImage: "arrow.turn.down.right")
                            .font(.callout)
                            .foregroundStyle(.secondary)
                            .lineLimit(1)
                    }
                    if let peek = row.peek, peek != ChatPeek() { details(peek) }
                }
            }
            .padding(.horizontal, 10)
            .padding(.vertical, 8)
            .background(.quaternary.opacity(isHovered ? 1 : (row.look == .idle ? 0 : 0.55)),
                        in: RoundedRectangle(cornerRadius: 11, style: .continuous))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .help("\(row.title)\n\(row.openHint)")
        .accessibilityElement(children: .ignore)
        .accessibilityAddTraits(.isButton)
        .accessibilityLabel(([row.title, row.status, "Folder: \(row.folder)", row.place] + row.helpers.map { "Helper: \($0)" } + (row.peek?.asked.map { ["You asked: \($0)"] } ?? []) + (row.peek?.steps ?? [])).joined(separator: ". "))
        .accessibilityHint(row.openHint)
        .accessibilityAction(.default, open)
        .accessibilityActions { if row.canClear { Button("Clear", action: clear) } }
        .overlay(alignment: .topTrailing) { if row.canClear, isHovered || row.look == .waiting { clearButton } }
        .onHover { isHovered = $0 }
    }

    private var clearButton: some View {
        Button(action: clear) {
            Image(systemName: "xmark")
                .font(.system(size: 10, weight: .bold))
                .foregroundStyle(.secondary)
                .frame(width: 24, height: 24)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .padding(5)
        .help("Clear this row. It comes back when something new happens in the chat.")
        .accessibilityHidden(true) // the row itself offers "Clear"
    }

    /// What you asked, then the newest steps with the current one last and darkest.
    private func details(_ peek: ChatPeek) -> some View {
        VStack(alignment: .leading, spacing: 3) {
            if let asked = peek.asked {
                Text("“\(asked)”").italic().foregroundStyle(.secondary).lineLimit(2)
            }
            ForEach(Array(peek.steps.enumerated()), id: \.offset) { index, step in
                let isNewest = index == peek.steps.count - 1
                HStack(alignment: .firstTextBaseline, spacing: 6) {
                    Image(systemName: isNewest ? "arrow.right" : "checkmark").font(.caption2.weight(.bold)).frame(width: 12)
                    Text(step).lineLimit(isNewest ? 2 : 1)
                }
                .foregroundStyle(isNewest ? .primary : .secondary)
            }
        }
        .font(.caption)
        .padding(.top, 4)
    }

    /// Dark enough to read on a light panel, light enough on a dark one.
    private static let alert = Color(nsColor: NSColor(name: nil) { appearance in
        appearance.bestMatch(from: [.aqua, .darkAqua]) == .darkAqua
            ? NSColor(red: 1, green: 0.55, blue: 0.47, alpha: 1)
            : NSColor(red: 0.74, green: 0.18, blue: 0.13, alpha: 1)
    })

    // The shape tells the state as well as the colour.
    @ViewBuilder private var marker: some View {
        switch row.look {
        case .waiting: circle(Color(red: 0.86, green: 0.26, blue: 0.20), .white) { symbol("exclamationmark") }
        case .working: circle(theme.colors[0], BeeView.ink) { WorkingDots() }
        case .unknown: circle(Color.gray.opacity(0.3), .primary) { symbol("questionmark") }
        case .background: circle(Color.gray.opacity(0.3), .primary) { symbol("terminal") }
        case .idle: circle(Color.gray.opacity(0.18), .secondary) { symbol("moon.zzz") }
        }
    }

    private func symbol(_ name: String) -> some View { Image(systemName: name).font(.system(size: 12, weight: .bold)) }

    private func circle(_ fill: Color, _ ink: some ShapeStyle, @ViewBuilder content: () -> some View) -> some View {
        content().foregroundStyle(ink).frame(width: 28, height: 28).background(fill, in: Circle())
    }
}
