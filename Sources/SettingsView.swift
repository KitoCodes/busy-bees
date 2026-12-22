import SwiftUI

struct SettingsView: View {
    @Binding var theme: Theme
    @Binding var appearance: Appearance
    @Binding var detailed: Bool
    @Binding var keepResting: KeepResting
    @Binding var showsCount: Bool
    @Binding var showsWindowAtStart: Bool
    @State var opensAtLogin: Bool
    var setOpensAtLogin: @MainActor (Bool) -> String? = { _ in nil }
    var showWelcome: @MainActor () -> Void = {}
    @State private var loginProblem: String?

    var body: some View {
        Form {
            Section {
                LabeledContent("Theme") {
                    HStack(spacing: 8) { ForEach(Theme.allCases, id: \.self, content: swatch) }
                }
                Picker("Appearance", selection: $appearance) {
                    ForEach(Appearance.allCases, id: \.self) { Text($0.name).tag($0) }
                }
            }
            Section {
                Picker(selection: $keepResting) {
                    ForEach(KeepResting.allCases, id: \.self) { Text($0.name).tag($0) }
                } label: {
                    Text("Hide resting chats after")
                    Text("They stay open in Claude, and come back here when they work again.")
                }
                Toggle(isOn: $showsCount) {
                    Text("Show the number in the menu bar")
                    Text("How many agents are working, next to the bee.")
                }
            }
            Section {
                Toggle(isOn: $detailed) {
                    Text("Detailed mode")
                    Text("Shows what you asked and the last steps of every agent that is working or needs you.")
                }
            } footer: {
                note("To do this, Busy Bees reads the end of those chats. Nothing is saved, and nothing leaves your Mac.")
            }
            Section {
                Toggle(isOn: Binding(get: { opensAtLogin }, set: { on in
                    loginProblem = setOpensAtLogin(on)
                    opensAtLogin = loginProblem == nil && on
                })) {
                    Text("Open when I log in")
                    if let loginProblem { Text(loginProblem).foregroundStyle(.orange) }
                }
                Toggle(isOn: $showsWindowAtStart) {
                    Text("Show the window when it opens")
                    Text("When this is off, click the bee in the menu bar to see your agents.")
                }
            }
            Section {
                LabeledContent {
                    Button("Show", action: showWelcome)
                } label: {
                    Text("Welcome")
                    Text("The short tour from the first time you opened Busy Bees.")
                }
            }
        }
        .formStyle(.grouped)
        .toggleStyle(.switch)
        .frame(width: 420)
        .fixedSize(horizontal: false, vertical: true)
    }

    private func swatch(_ choice: Theme) -> some View {
        Button { theme = choice } label: {
            Circle()
                .fill(LinearGradient(colors: choice.colors, startPoint: .top, endPoint: .bottom))
                .frame(width: 20, height: 20)
                .padding(3)
                .overlay(Circle().strokeBorder(.primary, lineWidth: theme == choice ? 2 : 0))
                .contentShape(Circle())
        }
        .buttonStyle(.plain)
        .help(choice.name)
        .accessibilityLabel(choice.name)
        .accessibilityAddTraits(theme == choice ? .isSelected : [])
    }

    private func note(_ text: String) -> some View {
        Text(text).font(.caption).foregroundStyle(.secondary).frame(maxWidth: .infinity, alignment: .leading)
    }
}
