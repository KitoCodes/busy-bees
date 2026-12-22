// The three pictures on the GitHub page that show how to open the app the first time.
// The words are macOS's own, so people recognise them.
import SwiftUI

struct OpenStep: View {
    enum Step: Int, CaseIterable { case stopped = 1, settings, confirm }
    var step: Step
    var app: String

    var body: some View {
        content
            .padding(18)
            .frame(width: 300, height: 290)
            .background(Color(nsColor: .windowBackgroundColor), in: RoundedRectangle(cornerRadius: 20, style: .continuous))
            .overlay { RoundedRectangle(cornerRadius: 20, style: .continuous).strokeBorder(.quaternary) }
    }

    @ViewBuilder private var content: some View {
        switch step {
        case .stopped:
            message(title: "“\(app)” Not Opened",
                    text: "Apple could not verify “\(app)” is free of malware that may harm your Mac or compromise your privacy.") {
                button("Move to Trash")
                button("Done", press: true)
            }
        case .settings:
            VStack(alignment: .leading, spacing: 14) {
                Label("Privacy & Security", systemImage: "hand.raised.fill").font(.title3.weight(.semibold))
                Text("Security").font(.headline)
                VStack(alignment: .leading, spacing: 12) {
                    Text("“\(app)” was blocked to protect your Mac.").fixedSize(horizontal: false, vertical: true)
                    button("Open Anyway", press: true)
                }
                .padding(14)
                .background(.quaternary.opacity(0.5), in: RoundedRectangle(cornerRadius: 12, style: .continuous))
                Spacer(minLength: 0)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        case .confirm:
            message(title: "Open “\(app)”?",
                    text: "Don’t open this unless you are certain it is from a trustworthy source.") {
                button("Open Anyway", press: true)
                button("Done")
            }
        }
    }

    private func message(title: String, text: String, @ViewBuilder buttons: () -> some View) -> some View {
        VStack(alignment: .leading, spacing: 10) {
            AppIconView(small: true).scaleEffect(56 / 1024).frame(width: 56, height: 56)
            Text(title).font(.headline)
            Text(text).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
            Spacer(minLength: 0)
            VStack(spacing: 8) { buttons() }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }

    /// Blue is the one to press.
    private func button(_ title: String, press: Bool = false) -> some View {
        Text(title).font(.body.weight(press ? .semibold : .regular))
            .foregroundStyle(press ? AnyShapeStyle(.white) : AnyShapeStyle(.primary))
            .frame(maxWidth: .infinity).padding(.vertical, 7)
            .background(press ? AnyShapeStyle(Color(red: 0.04, green: 0.42, blue: 0.90)) : AnyShapeStyle(.quaternary), in: Capsule())
    }
}

/// The note at the bottom of the download's window.
struct FirstOpenNote: View {
    var body: some View {
        VStack(spacing: 4) {
            Text("Your Mac will stop it the first time. That’s normal.").font(.system(size: 15, weight: .bold, design: .rounded))
            Text("Press **Done**. Then open System Settings, Privacy & Security, and press **Open Anyway**.")
                .font(.system(size: 13, weight: .medium, design: .rounded))
        }
        .frame(width: 580)
    }
}
