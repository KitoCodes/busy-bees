import Foundation

/// Reads who is running from the small files Claude Code keeps in `~/.claude`. Never writes there.
struct AgentReader {
    var claudeFolder = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent(".claude")
    /// Also look inside the chats of busy agents.
    var detailed = false
    private var peeks = ChatPeekReader()
    private var turns: [Int32: Date] = [:] // when each running turn began
    private var chatFolders: [String: URL] = [:]
    private var records: [Int32: (changed: Date, record: SessionRecord)] = [:]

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

        var found: [SessionRecord] = []
        var unreadable: [Int32: URL] = [:]
        for file in files where file.pathExtension == "json" {
            // The file is named after the process, so dead agents can be skipped without opening it.
            let name = file.deletingPathExtension().lastPathComponent
            guard let pid = Int32(name), name == String(pid), processes.entries[pid] != nil else { continue }
            if let record = record(at: file, for: pid) { found.append(record) } else { unreadable[pid] = file }
        }
        // Claude may be in the middle of writing. One short wait for all of them, so many bad files can't freeze the app.
        if !unreadable.isEmpty { usleep(20_000) }
        for (pid, file) in unreadable {
            guard let record = record(at: file, for: pid) else { continue }
            found.append(record)
            unreadable[pid] = nil
        }
        found.removeAll { !$0.belongs(toProcessStartedAt: processes.entries[$0.pid]!.start) }

        var agents = unreadable.filter { FileManager.default.fileExists(atPath: $0.value.path) }.map {
            Agent(id: $0.key, title: "Untitled chat", folder: "Unknown folder", state: .unknown, home: .other)
        }
        // Only a resting agent's leftover command says anything new, so only look at those.
        let withCommand = processes.agentsWithRunningCommand(among: Set(found.filter { $0.state == .idle }.map(\.pid)))
        for record in found { agents.append(agent(from: record, hasCommand: withCommand.contains(record.pid))) }

        let alive = Set(agents.map(\.id))
        turns = turns.filter { alive.contains($0.key) }
        records = records.filter { alive.contains($0.key) }
        peeks.forget(except: detailed ? Set(chatFolders.values.map(Self.chatFile)) : [])
        return Agent.sorted(agents)
    }

    private mutating func agent(from record: SessionRecord, hasCommand: Bool) -> Agent {
        var agent = Agent(id: record.pid, title: record.title, folder: FolderName.short(for: record.cwd),
                          state: record.state, since: record.since, home: record.home)
        // Chats in the Claude app say "idle" even while a command they started still runs.
        if agent.state == .idle, hasCommand { agent.state = .background }

        let turnStart = turnStart(for: agent)
        if agent.state == .working { agent.since = turnStart ?? agent.since }
        if let turnStart {
            agent.helpers = helpers(of: record.sessionId, since: turnStart)
            if detailed, let folder = chatFolder(for: record.sessionId) { agent.peek = peeks.read(Self.chatFile(folder)) }
        }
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
        guard let folder = chatFolder(for: session)?.appendingPathComponent("subagents"),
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

    private static func chatFile(_ folder: URL) -> URL { folder.appendingPathExtension("jsonl") }

    /// Claude files each chat under a name made from its project. Long names get shortened in
    /// ways we can't predict, so look for the chat's id instead.
    private mutating func chatFolder(for session: String) -> URL? {
        if let known = chatFolders[session] { return known }
        guard UUID(uuidString: session) != nil else { return nil } // it becomes part of a path
        let projects = claudeFolder.appendingPathComponent("projects").path
        for name in (try? FileManager.default.contentsOfDirectory(atPath: projects)) ?? [] {
            let chat = "\(projects)/\(name)/\(session)"
            // The chat's own file appears first. Its folder only comes with the first helper.
            if FileManager.default.fileExists(atPath: chat + ".jsonl") || FileManager.default.fileExists(atPath: chat) {
                chatFolders[session] = URL(fileURLWithPath: chat)
                return chatFolders[session]
            }
        }
        return nil
    }

    /// Most files don't change between two looks, so only read the ones that did.
    private mutating func record(at file: URL, for pid: Int32) -> SessionRecord? {
        // Asked fresh every time: URL remembers old answers.
        let changed = (try? FileManager.default.attributesOfItem(atPath: file.path))?[.modificationDate] as? Date
        if let changed, let known = records[pid], known.changed == changed { return known.record }
        records[pid] = nil
        guard let data = try? Data(contentsOf: file), let record = try? JSONDecoder().decode(SessionRecord.self, from: data),
              record.pid == pid else { return nil }
        if let changed { records[pid] = (changed, record) }
        return record
    }
}
