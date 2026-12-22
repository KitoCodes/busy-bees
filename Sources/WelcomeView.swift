import SwiftUI

/// Shown once, the first time Busy Bees opens. Settings can open it again.
struct WelcomeView: View {
    @Binding var detailed: Bool
    var finish: @MainActor () -> Void = {}
    @State var step = 0
    static let steps = 4

    var body: some View {
        WelcomeFrame(step: $step, count: Self.steps, lastButton: "Show My Agents", finish: finish) {
            VStack(spacing: 20) {
                switch step {
                case 0: hello
                case 1: signs
                case 2: menuBar
                default: detail
                }
            }
        }
    }

    @ViewBuilder private var hello: some View {
        BeeBody(face: .happy).scaleEffect(1.5).frame(width: 156, height: 120).padding(.top, 40).accessibilityHidden(true)
        WelcomeTitle(title: "Welcome to Busy Bees", text: "This little bee watches your Claude agents.")
        Text("It shows who is working, and tells you when one needs you.\nThere is nothing to set up.")
            .multilineTextAlignment(.center)
            .foregroundStyle(.secondary)
    }

    @ViewBuilder private var signs: some View {
        WelcomeTitle(title: "Look at the bee", text: "Its face tells you how things are going.")
        VStack(spacing: 14) {
            sign(.empty, "Napping", "Nobody is working.")
            sign(.working, "Happy", "Your agents are working. You can do something else.")
            sign(.needsYou, "Worried", "An agent asked you something. Click it to answer.")
            sign(.confused, "Question mark", "The bee can't see your agents right now. It keeps trying.")
        }
        .welcomeCard()
    }

    private func sign(_ mood: PanelState.Mood, _ title: String, _ text: String) -> some View {
        WelcomeRow(title: title, text: text) {
            BeeView(mood: mood).scaleEffect(0.5).frame(width: 52, height: 44)
        }
    }

    @ViewBuilder private var menuBar: some View {
        WelcomeTitle(title: "Find it at the top", text: "The bee lives in the menu bar, near the clock.")
        MenuBarPicture()
        VStack(spacing: 14) {
            WelcomeRow(title: "The number", text: "How many agents are working.") { glyph(.working, "2") }
            WelcomeRow(title: "The exclamation mark", text: "An agent needs you.") { glyph(.needsYou) }
            WelcomeRow(title: "Can't find the bee?", text: "A full menu bar can hide it. Click Busy Bees in the Dock instead.") {
                Image(systemName: "dock.rectangle").font(.title2)
            }
        }
        .welcomeCard()
    }

    private func glyph(_ look: MenuBarGlyph.Look, _ number: String = "") -> some View {
        HStack(spacing: 3) {
            Image(nsImage: MenuBarGlyph.image(look))
            if !number.isEmpty { Text(number) }
        }
    }

    @ViewBuilder private var detail: some View {
        Image(systemName: "text.magnifyingglass")
            .font(.system(size: 44))
            .foregroundStyle(BeeView.honey[1])
            .padding(.top, 12)
            .accessibilityHidden(true)
        WelcomeTitle(title: "Want to see more?", text: "Detailed mode shows what you asked, and the last three steps of each busy agent.")
        Toggle(isOn: $detailed) {
            Text("Detailed mode").font(.body.weight(.semibold)).frame(maxWidth: .infinity, alignment: .leading)
        }
        .toggleStyle(.switch)
        .controlSize(.large)
        .welcomeCard()
        Text("To do this, Busy Bees reads the end of those chats. Nothing is saved, and nothing leaves your Mac. You can change your mind in Settings.")
            .font(.callout)
            .foregroundStyle(.secondary)
            .multilineTextAlignment(.center)
            .fixedSize(horizontal: false, vertical: true)
    }
}

/// The right end of a menu bar, with the bee marked.
private struct MenuBarPicture: View {
    var body: some View {
        HStack(spacing: 14) {
            HStack(spacing: 3) {
                Image(nsImage: MenuBarGlyph.image(.working))
                Text("2")
            }
            .padding(.horizontal, 8)
            .padding(.vertical, 3)
            .background(BeeView.honey[0].opacity(0.45), in: RoundedRectangle(cornerRadius: 7, style: .continuous))
            .overlay(RoundedRectangle(cornerRadius: 7, style: .continuous).strokeBorder(BeeView.honey[1], lineWidth: 2))
            Image(systemName: "wifi")
            Image(systemName: "battery.75percent")
            Text("9:41")
        }
        .padding(.horizontal, 12)
        .padding(.vertical, 6)
        .frame(maxWidth: .infinity, alignment: .trailing)
        .background(.quaternary.opacity(0.7), in: RoundedRectangle(cornerRadius: 8, style: .continuous))
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("The right end of the menu bar. The bee is left of the clock.")
    }
}
