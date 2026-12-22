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
    }

    enum Look: Equatable { case waiting, working, unknown, background, idle }
    enum Mood: Equatable { case empty, resting, working, needsYou, confused }

    var active: [Row] = []
    var resting: [Row] = []
    var problem = false

    init(agents: [Agent] = [], problem: Bool = false, now: Date = .now) {
        let rows = agents.map { Row(agent: $0, now: now) }
        active = rows.filter { $0.look != .idle }
        resting = rows.filter { $0.look == .idle }
        self.problem = problem
    }

    var workingCount: Int { count(.working) }
    var waitingCount: Int { count(.waiting) }
    private func count(_ look: Look) -> Int { active.filter { $0.look == look }.count }

    var mood: Mood {
        if problem { return .confused }
        if waitingCount > 0 { return .needsYou }
        if workingCount > 0 { return .working }
        return active.isEmpty && resting.isEmpty ? .empty : .resting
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
            case "input needed", "dialog open": "Has a question"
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
