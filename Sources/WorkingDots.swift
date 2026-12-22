import SwiftUI

/// Three dots that light up one by one while an agent works.
///
/// Not `.symbolEffect(.variableColor)`: when its window is closed, that keeps a whole
/// processor core busy. These stop when out of sight.
struct WorkingDots: View {
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var isVisible = false

    var body: some View {
        Group {
            if isVisible, !reduceMotion {
                TimelineView(.periodic(from: .now, by: 0.4)) { context in
                    dots(lit: Int(context.date.timeIntervalSinceReferenceDate / 0.4) % 3)
                }
            } else {
                dots(lit: nil)
            }
        }
        .background(WindowVisibility(isVisible: $isVisible))
    }

    private func dots(lit: Int?) -> some View {
        HStack(spacing: 3) {
            ForEach(0..<3, id: \.self) { index in
                Circle()
                    .frame(width: 4.5, height: 4.5)
                    .opacity(lit == nil || lit == index ? 1 : 0.4)
            }
        }
    }
}

/// Reports whether any part of the surrounding window is on screen.
private struct WindowVisibility: NSViewRepresentable {
    @Binding var isVisible: Bool

    func makeNSView(context: Context) -> Probe { Probe { isVisible = $0 } }
    func updateNSView(_ view: Probe, context: Context) {}

    final class Probe: NSView {
        private let report: (Bool) -> Void

        init(report: @escaping (Bool) -> Void) {
            self.report = report
            super.init(frame: .zero)
        }

        @available(*, unavailable) required init?(coder: NSCoder) { fatalError("Not used from a nib") }

        override func viewDidMoveToWindow() {
            super.viewDidMoveToWindow()
            NotificationCenter.default.removeObserver(self)
            if let window {
                NotificationCenter.default.addObserver(self, selector: #selector(update),
                                                       name: NSWindow.didChangeOcclusionStateNotification, object: window)
            }
            // Changing SwiftUI state while it is still building the view isn't allowed.
            DispatchQueue.main.async { [weak self] in self?.update() }
        }

        @objc private func update() {
            report(window?.occlusionState.contains(.visible) ?? false)
        }
    }
}
