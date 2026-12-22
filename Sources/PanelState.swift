import Foundation

/// Everything the panel shows, worked out from plain values so it can be tested.
struct PanelState: Equatable {
    struct Row: Equatable, Identifiable {
        var id: Int32
        var title: String
        var folder: String
        var status: String
        var look: Look
        var helpers: [String]
        var place: String
        var openHint: String
        var peek: ChatPeek?
        /// Not while it works: the count of working agents has to stay true.
        var canClear: Bool { look != .working }
    }

    enum Look: Equatable { case waiting, working, unknown, background, idle }
    enum Mood: Equatable { case empty, resting, working, needsYou, confused }

    var active: [Row] = []
    var resting: [Row] = []
    /// Open chats left out of the list, because you closed the row or nothing happened in them for a while.
    var hiddenCount = 0
    var problem = false

    init(agents: [Agent] = [], problem: Bool = false, now: Date = .now, keepResting: KeepResting = .hour, cleared: Set<Int32> = []) {
        let settled = agents.map { $0.settled(at: now) }
        let listed = settled.filter { !cleared.contains($0.id) && !keepResting.hides($0, at: now) }
        let rows = listed.map { Row(agent: $0, now: now) }
        active = rows.filter { $0.look != .idle }
        resting = rows.filter { $0.look == .idle }
        hiddenCount = settled.count - listed.count
        self.problem = problem
    }

    var workingCount: Int { count(.working) }
    var waitingCount: Int { count(.waiting) }
    private func count(_ look: Look) -> Int { active.filter { $0.look == look }.count }

    var mood: Mood {
        if problem { return .confused }
        if waitingCount > 0 { return .needsYou }
        if workingCount > 0 { return .working }
        return active.isEmpty && resting.isEmpty && hiddenCount == 0 ? .empty : .resting
    }

    var headline: String {
        switch mood {
        case .confused: "I can't see your agents"
        case .needsYou: waitingCount == 1 ? "1 agent needs you" : "\(waitingCount) agents need you"
        case .working: workingCount == 1 ? "1 agent is working" : "\(workingCount) agents are working"
        case .resting: "Nobody is working"
        case .empty: "No agents are running"
        }
    }

    var advice: String {
        switch mood {
        case .confused: "I couldn't read Claude's list. I'll keep trying."
        case .needsYou:
            switch workingCount {
            case 0: "Click to answer."
            case 1: "Click to answer. 1 more is working."
            default: "Click to answer. \(workingCount) more are working."
            }
        case .working: "Nobody needs you right now."
        case .resting: "Your agents are open and ready for you."
        case .empty: "Start a chat in Claude and it shows up here."
        }
    }
}

/// How long a chat stays in the list after its agent finished.
enum KeepResting: Int, CaseIterable {
    case hour = 1, fourHours = 4, day = 24, always = 0

    var name: String {
        switch self {
        case .hour: "1 hour"
        case .fourHours: "4 hours"
        case .day: "1 day"
        case .always: "Never"
        }
    }

    func hides(_ agent: Agent, at now: Date) -> Bool {
        guard self != .always, agent.state == .idle, let since = agent.since else { return false }
        return now.timeIntervalSince(since) >= Double(rawValue) * 3600
    }
}

private extension Agent {
    /// Claude also says "waiting" when only a menu is open in the terminal. That can stay open for days without
    /// anyone being asked anything, so after an hour it counts as resting. A real question never does.
    func settled(at now: Date) -> Agent {
        guard state == .waiting(reason: "dialog open"), let since, now.timeIntervalSince(since) >= 3600 else { return self }
        var agent = self
        agent.state = .idle
        agent.helpers = []
        agent.peek = nil
        return agent
    }
}

private extension PanelState.Row {
    init(agent: Agent, now: Date) {
        id = agent.id
        title = agent.title
        folder = agent.folder
        helpers = agent.helpers
        peek = agent.peek
        let time = agent.since.flatMap { Elapsed.words(from: $0, to: now) }
        let isNew = agent.since != nil && time == nil // less than a minute
        switch agent.state {
        case .waiting(let reason):
            look = .waiting
            let need = switch reason {
            case "permission prompt", "sandbox request": "Needs your OK"
            case "input needed": "Has a question"
            case "dialog open": "Has a menu open"
            default: "Waiting for you"
            }
            status = time.map { "\(need), \($0)" } ?? need
        case .working: (look, status) = (.working, time.map { "Working for \($0)" } ?? (isNew ? "Just started" : "Working"))
        case .background: (look, status) = (.background, "Left a command running")
        case .unknown: (look, status) = (.unknown, "I can't tell")
        case .idle: (look, status) = (.idle, time.map { "Resting for \($0)" } ?? (isNew ? "Just finished" : "Resting"))
        }
        switch agent.home {
        case .app: (place, openHint) = ("Claude app", "Open this chat in the Claude app")
        case .terminal: (place, openHint) = ("Terminal", "Bring its terminal to the front")
        case .other: (place, openHint) = ("Other", "Bring the app that runs it to the front")
        }
    }
}

enum Elapsed {
    /// One rounded-down unit is enough at a glance. nil for less than a minute.
    static func words(from start: Date, to end: Date) -> String? {
        let minutes = Int(max(0, end.timeIntervalSince(start)) / 60)
        switch minutes {
        case 0: return nil
        case 1..<60: return "\(minutes) min"
        case 60..<(48 * 60): return minutes < 120 ? "1 hour" : "\(minutes / 60) hours"
        default: return "\(minutes / (24 * 60)) days"
        }
    }
}
