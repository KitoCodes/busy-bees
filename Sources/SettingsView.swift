import SwiftUI

struct SettingsView: View {
    @Binding var detailed: Bool
    @Binding var showsWindowAtStart: Bool
    @State var opensAtLogin: Bool
    var setOpensAtLogin: @MainActor (Bool) -> String? = { _ in nil }
    var showWelcome: @MainActor () -> Void = {}
    @State private var loginProblem: String?

    var body: some View {
        Form {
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

    private func note(_ text: String) -> some View {
        Text(text).font(.caption).foregroundStyle(.secondary).frame(maxWidth: .infinity, alignment: .leading)
    }
}
