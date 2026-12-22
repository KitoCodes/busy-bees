import AppKit

/// What has to be right before the app starts, and whether to show the welcome.
enum FirstOpen {
    enum Problem: Equatable { case notInstalled, alreadyOpen, otherCopyOpen(URL) }

    /// `openCopies` are the other running copies of this app.
    static func problem(app: URL, isReadOnly: Bool, openCopies: [URL]) -> Problem? {
        if isReadOnly { return .notInstalled }
        guard let other = openCopies.first else { return nil }
        return other.standardizedFileURL.path == app.standardizedFileURL.path ? .alreadyOpen : .otherCopyOpen(other)
    }

    /// A disk image is read-only. So is the hidden place macOS runs a downloaded app from until you move it.
    @MainActor static func currentProblem() -> Problem? {
        let app = Bundle.main.bundleURL
        let isReadOnly = try? app.resourceValues(forKeys: [.volumeIsReadOnlyKey]).volumeIsReadOnly
        let copies = NSRunningApplication.runningApplications(withBundleIdentifier: Bundle.main.bundleIdentifier ?? "")
        return problem(app: app, isReadOnly: isReadOnly ?? false,
                       openCopies: copies.filter { $0 != .current }.compactMap(\.bundleURL))
    }

    /// Says what to do. The app should close after this.
    @MainActor static func explain(_ problem: Problem) {
        let name = Bundle.main.object(forInfoDictionaryKey: "CFBundleName") as? String ?? "This app"
        let alert = NSAlert()
        var folder: URL?
        switch problem {
        case .alreadyOpen: return // the open copy is enough
        case .notInstalled:
            alert.messageText = "Move \(name) to Applications first"
            alert.informativeText = "Press OK. Then drag \(name) onto the Applications folder, and open it from there."
        case .otherCopyOpen(let other):
            alert.messageText = "Another \(name) is already open"
            alert.informativeText = """
            You have two copies, and only one can be open. To use this one, quit the other one first. \
            Then move the other one to the Trash. Your settings stay.
            """
            alert.addButton(withTitle: "OK")
            alert.addButton(withTitle: "Show the Other One")
            folder = other
        }
        NSApp.activate()
        if alert.runModal() == .alertSecondButtonReturn, let folder {
            NSWorkspace.shared.activateFileViewerSelecting([folder])
        }
    }

    private static let welcomeKey = "welcomeSeen"
    static func needsWelcome(_ settings: UserDefaults = .standard) -> Bool { !settings.bool(forKey: welcomeKey) }
    static func welcomeSeen(_ settings: UserDefaults = .standard) { settings.set(true, forKey: welcomeKey) }
}
