import SwiftUI

@main
struct BusyBeesApp: App {
    @NSApplicationDelegateAdaptor private var delegate: AppDelegate

    var body: some Scene {
        MenuBarExtra {
            HivePanel(hive: delegate.hive)
        } label: {
            MenuBarLabel(hive: delegate.hive)
        }
        .menuBarExtraStyle(.window)
    }
}

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    let hive = Hive()
    private var window: NSWindow?

    func applicationDidFinishLaunching(_ notification: Notification) {
        let copies = NSRunningApplication.runningApplications(withBundleIdentifier: Bundle.main.bundleIdentifier ?? "")
        if copies.count > 1 { exit(0) } // one bee in the menu bar is enough
        hive.start()
        showWindow()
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
        let window = window ?? makeWindow()
        self.window = window
        NSApp.activate()
        window.makeKeyAndOrderFront(nil)
    }

    private func makeWindow() -> NSWindow {
        let panel = NSHostingController(rootView: HivePanel(hive: hive))
        let window = NSWindow(contentViewController: panel)
        window.title = "Busy Bees"
        window.styleMask = [.titled, .closable, .miniaturizable]
        window.isReleasedWhenClosed = false
        window.setContentSize(panel.view.fittingSize) // it needs its real size to be centred
        window.center()
        return window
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

    var body: some View {
        PanelView(state: hive.panel, actions: PanelActions(open: { hive.open($0) }, quit: { NSApp.terminate(nil) }))
            .onAppear(perform: hive.refresh)
    }
}
