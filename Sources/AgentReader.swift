import Foundation

/// Reads who is running from the small files Claude Code keeps in `~/.claude`. Never writes there.
struct AgentReader {
    var claudeFolder = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent(".claude")
    private var turns: [Int32: Date] = [:] // when each running turn began
    private var helperFolders: [String: URL] = [:]

    init(claudeFolder: URL? = nil) {
        if let claudeFolder { self.claudeFolder = claudeFolder }
    }

    /// Throws only when the folder exists but can't be read. No folder means nobody has run yet.
    mutating func read(processes: ProcessTable) throws -> [Agent] {
        let sessions = claudeFolder.appendingPathComponent("sessions")
        let files: [URL]
        do {
            files = try FileManager.default.contentsOfDirectory(at: sessions, includingPropertiesForKeys: nil)
        } catch CocoaError.fileReadNoSuchFile, CocoaError.fileNoSuchFile {
            return []
        }

        let withCommand = processes.agentsWithRunningCommand()
        var agents: [Agent] = []
        for file in files where file.pathExtension == "json" {
            // The file is named after the process, so dead agents can be skipped without opening it.
            guard let pid = Int32(file.deletingPathExtension().lastPathComponent),
                  let process = processes.entries[pid] else { continue }
            guard let record = Self.record(at: file), record.pid == pid else {
                if FileManager.default.fileExists(atPath: file.path) {
                    agents.append(Agent(id: pid, title: "Untitled chat", folder: "Unknown folder", state: .unknown, home: .other))
                }
                continue
            }
            guard record.belongs(toProcessStartedAt: process.start) else { continue }
            agents.append(agent(from: record, hasCommand: withCommand.contains(pid)))
        }
        let alive = Set(agents.map(\.id))
        turns = turns.filter { alive.contains($0.key) }
        return Agent.sorted(agents)
    }

    private mutating func agent(from record: SessionRecord, hasCommand: Bool) -> Agent {
        var agent = Agent(id: record.pid, title: record.title, folder: FolderName.short(for: record.cwd),
                          state: record.state, since: record.since, home: record.home)
        // Chats in the Claude app say "idle" even while a command they started still runs.
        if agent.state == .idle, hasCommand { agent.state = .background }

        let turnStart = turnStart(for: agent)
        if agent.state == .working { agent.since = turnStart ?? agent.since }
        if let turnStart { agent.helpers = helpers(of: record.sessionId, since: turnStart) }
        return agent
    }

    /// When the current turn began. Answering a permission question restarts Claude's own
    /// clock, so remember the start for as long as the agent keeps going.
    private mutating func turnStart(for agent: Agent) -> Date? {
        let isRunning = switch agent.state { case .working, .waiting: true; default: false }
        guard isRunning, let since = agent.since else {
            turns[agent.id] = nil
            return nil
        }
        if let turn = turns[agent.id] { return turn }
        turns[agent.id] = since
        return since
    }

    /// Subagents started in this turn that haven't finished. Claude marks finished ones, but not
    /// ones that were stopped, so anything from an earlier turn is left out.
    private mutating func helpers(of session: String, since turnStart: Date) -> [String] {
        guard let folder = helperFolder(for: session),
              let files = try? FileManager.default.contentsOfDirectory(at: folder, includingPropertiesForKeys: [.creationDateKey])
        else { return [] }
        return files
            .filter { $0.lastPathComponent.hasSuffix(".meta.json") }
            .compactMap { file -> (Date, String)? in
                guard let created = try? file.resourceValues(forKeys: [.creationDateKey]).creationDate,
                      created >= turnStart.addingTimeInterval(-1),
                      let data = try? Data(contentsOf: file),
                      let helper = try? JSONDecoder().decode(HelperRecord.self, from: data), helper.finished != true
                else { return nil }
                return (created, helper.description ?? helper.agentType ?? "Helper")
            }
            .sorted { $0.0 < $1.0 }
            .map(\.1)
    }

    private struct HelperRecord: Decodable { var description: String?; var agentType: String?; var finished: Bool? }

    /// Claude files each chat under a name made from its folder. Long names get shortened in
    /// ways we can't predict, so look for the chat's id instead.
    private mutating func helperFolder(for session: String) -> URL? {
        if let known = helperFolders[session] { return known }
        guard UUID(uuidString: session) != nil else { return nil } // it becomes part of a path
        let projects = claudeFolder.appendingPathComponent("projects")
        let names = (try? FileManager.default.contentsOfDirectory(atPath: projects.path)) ?? []
        for name in names {
            let folder = projects.appendingPathComponent("\(name)/\(session)/subagents")
            if FileManager.default.fileExists(atPath: folder.path) {
                helperFolders[session] = folder
                return folder
            }
        }
        return nil
    }

    /// Tries twice, because Claude may be in the middle of writing the file.
    private static func record(at file: URL) -> SessionRecord? {
        for attempt in 0..<2 {
            if attempt > 0 { usleep(20_000) }
            if let data = try? Data(contentsOf: file), let record = try? JSONDecoder().decode(SessionRecord.self, from: data) {
                return record
            }
        }
        return nil
    }
}
