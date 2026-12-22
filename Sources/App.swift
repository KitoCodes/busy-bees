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
final class AppDelegate: NSObject, NSApplicationDelegate {
    let hive = Hive()
    private var window: NSWindow?
    private var settingsWindow: NSWindow?

    func applicationDidFinishLaunching(_ notification: Notification) {
        if isSecondCopy { exit(0) } // one bee in the menu bar is enough
        hive.start()
        if hive.showsWindowAtStart { showWindow() }
    }

    /// The oldest copy stays. Without that rule, two copies opened at the same moment would both quit.
    private var isSecondCopy: Bool {
        func age(_ app: NSRunningApplication) -> (Date, pid_t) { (app.launchDate ?? .distantFuture, app.processIdentifier) }
        return NSRunningApplication.runningApplications(withBundleIdentifier: Bundle.main.bundleIdentifier ?? "")
            .contains { age($0) < age(.current) }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows: Bool) -> Bool {
        showWindow()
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
        let window = settingsWindow ?? PanelWindow(title: "Busy Bees Settings", content: HiveSettings(hive: hive))
        settingsWindow = window
        show(window)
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
            if hive.panel.workingCount > 0 { Text("\(hive.panel.workingCount)").monospacedDigit() }
        }
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("Busy Bees: \(hive.panel.headline). \(hive.panel.workingCount) working.")
    }
}

private struct HivePanel: View {
    @ObservedObject var hive: Hive
    var openSettings: @MainActor () -> Void

    var body: some View {
        PanelView(state: hive.panel, actions: PanelActions(open: { hive.open($0) }, openSettings: openSettings, quit: { NSApp.terminate(nil) }))
            .onAppear(perform: hive.refresh)
    }
}

private struct HiveSettings: View {
    @ObservedObject var hive: Hive

    var body: some View {
        SettingsView(detailed: $hive.detailed, showsWindowAtStart: $hive.showsWindowAtStart,
                     opensAtLogin: LoginItem.isOn, setOpensAtLogin: LoginItem.set)
    }
}
