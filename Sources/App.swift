import SwiftUI

@main
struct BusyBeesApp: App {
    @NSApplicationDelegateAdaptor private var delegate: AppDelegate

    var body: some Scene {
        MenuBarExtra {
            HivePanel(hive: delegate.hive, openSettings: delegate.showSettings)
        } label: {
            MenuBarLabel(hive: delegate.hive)
        }
        .menuBarExtraStyle(.window)
        .commands {
            CommandGroup(replacing: .appSettings) {
                Button("Settings…") { delegate.showSettings() }.keyboardShortcut(",")
            }
        }
    }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate {
    let hive = Hive()
    private var window: NSWindow?
    private var settingsWindow: NSWindow?
    private var welcomeWindow: NSWindow?

    func applicationDidFinishLaunching(_ notification: Notification) {
        if let problem = FirstOpen.currentProblem() {
            FirstOpen.explain(problem)
            exit(0) // one bee in the menu bar is enough
        }
        hive.start()
        if FirstOpen.needsWelcome() { showWelcome() } else if hive.showsWindowAtStart { showWindow() }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows: Bool) -> Bool {
        if let welcomeWindow { show(welcomeWindow) } else { showWindow() }
        return false
    }

    /// Closing the window leaves the bee in the menu bar.
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { false }

    /// The same panel in a normal window, because the notch can hide menu bar icons.
    private func showWindow() {
        hive.refresh()
        let window = window ?? PanelWindow(title: "Busy Bees", content: HivePanel(hive: hive, openSettings: showSettings))
        self.window = window
        show(window)
    }

    func showSettings() {
        let window = settingsWindow ?? PanelWindow(title: "Busy Bees Settings", content: HiveSettings(hive: hive, showWelcome: showWelcome))
        settingsWindow = window
        show(window)
    }

    private func showWelcome() {
        let window = welcomeWindow ?? PanelWindow(title: "Welcome", content: HiveWelcome(hive: hive) { [weak self] in
            self?.welcomeWindow?.close()
        })
        window.delegate = self
        welcomeWindow = window
        show(window)
    }

    /// Finishing, skipping and closing the welcome all end here.
    func windowWillClose(_ notification: Notification) {
        FirstOpen.welcomeSeen()
        // The window is still closing, so let that finish first.
        DispatchQueue.main.async {
            self.welcomeWindow = nil
            self.showWindow()
        }
    }

    private func show(_ window: NSWindow) {
        NSApp.activate()
        window.makeKeyAndOrderFront(nil)
    }
}

/// The bee, and next to it how many agents are working.
private struct MenuBarLabel: View {
    @ObservedObject var hive: Hive

    var body: some View {
        HStack(spacing: 3) {
            Image(nsImage: MenuBarGlyph.image(MenuBarGlyph.look(for: hive.panel.mood)))
            if hive.showsCount, hive.panel.workingCount > 0 { Text("\(hive.panel.workingCount)").monospacedDigit() }
        }
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("Busy Bees: \(hive.panel.headline). \(hive.panel.workingCount) working.")
    }
}

private struct HivePanel: View {
    @ObservedObject var hive: Hive
    var openSettings: @MainActor () -> Void

    var body: some View {
        PanelView(state: hive.panel, actions: PanelActions(open: { hive.open($0) }, clear: { hive.clear($0) }, openSettings: openSettings, quit: { NSApp.terminate(nil) }))
            .onAppear(perform: hive.refresh)
            .modifier(HiveLook(hive: hive))
    }
}

private struct HiveWelcome: View {
    @ObservedObject var hive: Hive
    var finish: @MainActor () -> Void

    var body: some View { WelcomeView(detailed: $hive.detailed, finish: finish).modifier(HiveLook(hive: hive)) }
}

private struct HiveSettings: View {
    @ObservedObject var hive: Hive
    var showWelcome: @MainActor () -> Void

    var body: some View {
        SettingsView(theme: $hive.theme, appearance: $hive.appearance, detailed: $hive.detailed, keepResting: $hive.keepResting,
                     showsCount: $hive.showsCount, showsWindowAtStart: $hive.showsWindowAtStart,
                     opensAtLogin: LoginItem.isOn, setOpensAtLogin: LoginItem.set, showWelcome: showWelcome)
            .modifier(HiveLook(hive: hive))
    }
}

/// Your theme, for everything inside a window.
private struct HiveLook: ViewModifier {
    @ObservedObject var hive: Hive

    func body(content: Content) -> some View {
        content.environment(\.theme, hive.theme).background(WindowAppearance(appearance: hive.appearance))
    }
}
