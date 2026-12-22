import AppKit

/// Looks at the running agents every few seconds and shares what the panel should show.
@MainActor
final class Hive: ObservableObject {
    @Published private(set) var panel = PanelState()
    @Published var detailed = UserDefaults.standard.bool(forKey: "detailed") {
        didSet {
            UserDefaults.standard.set(detailed, forKey: "detailed")
            refresh()
        }
    }
    @Published var keepResting = (UserDefaults.standard.object(forKey: "keepResting") as? Int).flatMap(KeepResting.init) ?? .hour {
        didSet {
            UserDefaults.standard.set(keepResting.rawValue, forKey: "keepResting")
            refresh()
        }
    }
    @Published var theme = UserDefaults.standard.string(forKey: "theme").flatMap(Theme.init) ?? .honey {
        didSet { UserDefaults.standard.set(theme.rawValue, forKey: "theme") }
    }
    @Published var appearance = UserDefaults.standard.string(forKey: "appearance").flatMap(Appearance.init) ?? .automatic {
        didSet { UserDefaults.standard.set(appearance.rawValue, forKey: "appearance") }
    }
    @Published var showsCount = UserDefaults.standard.object(forKey: "showsCount") as? Bool ?? true {
        didSet { UserDefaults.standard.set(showsCount, forKey: "showsCount") }
    }
    @Published var showsWindowAtStart = UserDefaults.standard.object(forKey: "showsWindowAtStart") as? Bool ?? true {
        didSet { UserDefaults.standard.set(showsWindowAtStart, forKey: "showsWindowAtStart") }
    }
    private(set) var agents: [Agent] = []
    private var reader = AgentReader()
    private var cleared = ClearedRows()
    private var timer: Timer?

    func start() {
        refresh()
        let timer = Timer(timeInterval: 3, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.refresh() }
        }
        timer.tolerance = 1 // lets macOS group this with other work, which saves battery
        RunLoop.main.add(timer, forMode: .common)
        self.timer = timer
    }

    func refresh() {
        reader.detailed = detailed
        let next: PanelState
        do {
            agents = try reader.read(processes: ProcessTable.current())
            next = PanelState(agents: agents, keepResting: keepResting, cleared: cleared.update(for: agents))
        } catch {
            agents = []
            next = PanelState(problem: true)
        }
        if next != panel { panel = next } // no change, no redraw
    }

    func clear(_ id: Int32) {
        guard let agent = agents.first(where: { $0.id == id }) else { return }
        cleared.clear(agent)
        refresh()
    }

    func open(_ id: Int32) {
        guard let agent = agents.first(where: { $0.id == id }) else { return }
        if let link = agent.chatLink {
            NSWorkspace.shared.open(link)
            return
        }
        // A terminal has no link to one chat, so bring forward the app the agent runs inside.
        let app = ((try? ProcessTable.current())?.ancestors(of: id) ?? []).lazy
            .compactMap { NSRunningApplication(processIdentifier: $0) }
            .first { $0.activationPolicy == .regular }
        guard let place = app?.bundleURL else {
            NSSound.beep()
            return
        }
        // Not `app.activate()`: macOS ignores that when Busy Bees isn't the front app itself.
        let options = NSWorkspace.OpenConfiguration()
        options.activates = true
        NSWorkspace.shared.openApplication(at: place, configuration: options)
    }
}
