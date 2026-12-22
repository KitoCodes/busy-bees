import Foundation

/// One running Claude: a chat in the Claude app, a `claude` in a terminal, or a scripted one.
struct Agent: Equatable, Identifiable {
    enum State: Equatable {
        case waiting(reason: String?), working, unknown, background, idle
    }

    enum Home: Equatable {
        case app(chat: String), terminal, other
    }

    let id: Int32 // the process number
    var title: String
    var folder: String
    var state: State
    /// When the current state began, or when the current turn began for a working agent.
    var since: Date?
    var home: Home
    var helpers: [String] = []
    /// Only filled in detailed mode.
    var peek: ChatPeek?

    /// The Claude app's own link to this chat.
    var chatLink: URL? {
        guard case .app(let chat) = home else { return nil }
        return URL(string: "claude://claude.ai/epitaxy/\(chat)")
    }
}

extension Agent {
    /// Who needs you comes first, then who is busy. Resting ones go last, newest first.
    static func sorted(_ agents: [Agent]) -> [Agent] {
        agents.sorted { a, b in
            if a.state.rank != b.state.rank { return a.state.rank < b.state.rank }
            let (first, second) = (a.since ?? .distantPast, b.since ?? .distantPast)
            if first != second { return a.state == .idle ? first > second : first < second }
            return a.id < b.id
        }
    }
}

private extension Agent.State {
    var rank: Int {
        switch self {
        case .waiting: 0
        case .working: 1
        case .unknown: 2
        case .background: 3
        case .idle: 4
        }
    }
}

/// The parts we use of the status file Claude Code keeps for every running session.
/// Nothing else in the file is ever decoded.
struct SessionRecord: Decodable, Equatable {
    var pid: Int32
    var sessionId: String
    var cwd: String?
    var name: String?
    var nameSource: String?
    var entrypoint: String?
    var hostSessionId: String?
    var status: String?
    var waitingFor: String?
    var statusUpdatedAt: Double?
    var procStart: String?

    var state: Agent.State {
        switch status {
        case "busy": .working
        case "waiting": .waiting(reason: waitingFor)
        case "shell": .background // Claude's word for "finished talking, but a command is still running"
        case "idle": .idle
        default: .unknown
        }
    }

    /// nil for a time that can't be right, such as zero.
    var since: Date? {
        guard let statusUpdatedAt, (1e12..<1e13).contains(statusUpdatedAt) else { return nil } // the years 2001 to 2286
        return Date(timeIntervalSince1970: statusUpdatedAt / 1000)
    }

    var title: String {
        guard nameSource != "derived", let name else { return "Untitled chat" }
        let words = name.prefix(200).split(whereSeparator: \.isWhitespace).joined(separator: " ")
        return words.isEmpty ? "Untitled chat" : words
    }

    var home: Agent.Home {
        // The id ends up in a link, so only accept the exact shape the Claude app uses.
        if let chat = hostSessionId, chat.wholeMatch(of: /local_[0-9a-fA-F\-]{36}/) != nil { return .app(chat: chat) }
        return entrypoint == "cli" ? .terminal : .other
    }

    /// Process numbers get reused. A leftover file must not claim someone else's process.
    func belongs(toProcessStartedAt start: Date) -> Bool {
        guard let procStart, let recorded = Self.startFormat.date(from: procStart) else { return true }
        return abs(recorded.timeIntervalSince(start)) < 2
    }

    private static let startFormat: DateFormatter = {
        let format = DateFormatter()
        format.locale = Locale(identifier: "en_US_POSIX")
        format.timeZone = TimeZone(identifier: "UTC")
        format.dateFormat = "EEE MMM d HH:mm:ss yyyy"
        return format
    }()
}

extension SessionRecord {
    private enum Key: CodingKey {
        case pid, sessionId, cwd, name, nameSource, entrypoint, hostSessionId, status, waitingFor, statusUpdatedAt, procStart
    }

    /// Only the ids are a must. If Claude changes another part, that part goes missing, not the whole agent.
    init(from decoder: Decoder) throws {
        let file = try decoder.container(keyedBy: Key.self)
        func text(_ key: Key) -> String? { try? file.decode(String.self, forKey: key) }
        pid = try file.decode(Int32.self, forKey: .pid)
        sessionId = try file.decode(String.self, forKey: .sessionId)
        cwd = text(.cwd)
        name = text(.name)
        nameSource = text(.nameSource)
        entrypoint = text(.entrypoint)
        hostSessionId = text(.hostSessionId)
        status = text(.status)
        waitingFor = text(.waitingFor)
        statusUpdatedAt = try? file.decode(Double.self, forKey: .statusUpdatedAt)
        procStart = text(.procStart)
    }
}

enum FolderName {
    /// The project's name as you know it, not the hidden places Claude may work in.
    static func short(for path: String?, home: String = NSHomeDirectory()) -> String {
        guard let path, !path.isEmpty else { return "No folder" }
        if path.contains("/Claude/scratch-workspaces/") { return "No folder" }
        let project = path.components(separatedBy: "/.claude/worktrees/")[0]
        if project == home { return "Home folder" }
        return (project as NSString).lastPathComponent
    }
}
