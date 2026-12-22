import Foundation

var failures = 0
@MainActor func check(_ name: String, _ passed: Bool) {
    print(passed ? "ok    \(name)" : "FAIL  \(name)")
    if !passed { failures += 1 }
}

// A pretend ~/.claude
let files = FileManager.default
let root = files.temporaryDirectory.appendingPathComponent("busy-bees-\(getpid())")
let sessions = root.appendingPathComponent("sessions")
let now = Date(timeIntervalSince1970: 1_797_929_000)
let chat = "local_00000000-0000-4000-8000-000000000001"

@MainActor func write(_ pid: Int32, _ fields: [String: Any]) throws {
    var all: [String: Any] = ["pid": Int(pid), "sessionId": UUID().uuidString, "cwd": "/Users/k/Projects/website", "name": "Chat \(pid)"]
    all.merge(fields) { $1 }
    try JSONSerialization.data(withJSONObject: all).write(to: sessions.appendingPathComponent("\(pid).json"))
}
func ms(_ secondsAgo: Double) -> Double { (now.timeIntervalSince1970 - secondsAgo) * 1000 }
func processes(_ pids: [Int32], shells: [Int32: Int32] = [:]) -> ProcessTable {
    var entries = Dictionary(uniqueKeysWithValues: pids.map { ($0, ProcessTable.Entry(parent: 1, start: now, name: "claude")) })
    for (shell, parent) in shells { entries[shell] = .init(parent: parent, start: now, name: "zsh") }
    return ProcessTable(entries: entries) { shell in
        Data((shell % 2 == 0 ? "zsh\0-c\0source /x/shell-snapshots/s.sh" : "zsh\0hook.sh").utf8)
    }
}

// Missing files
var reader = AgentReader(claudeFolder: root)
check("no Claude folder means nobody is running", try reader.read(processes: processes([1])).isEmpty)
try files.createDirectory(at: sessions, withIntermediateDirectories: true)
check("empty folder means nobody is running", try reader.read(processes: processes([1])).isEmpty)

// States and order
try write(10, ["status": "idle", "statusUpdatedAt": ms(9000)])
try write(11, ["status": "busy", "statusUpdatedAt": ms(60), "entrypoint": "cli"])
try write(12, ["status": "waiting", "waitingFor": "permission prompt", "statusUpdatedAt": ms(30), "hostSessionId": chat])
try write(13, ["status": "idle", "statusUpdatedAt": ms(100)])
try write(14, ["status": "busy", "statusUpdatedAt": ms(600)])
try write(15, ["status": "shell", "statusUpdatedAt": ms(5)])
try write(16, ["status": "something new"])
try write(17, ["status": "idle", "statusUpdatedAt": ms(1)])
try write(18, ["status": "busy"])
try write(19, ["status": "idle", "statusUpdatedAt": ms(50)])
let everyone = processes([10, 11, 12, 13, 14, 15, 16, 17, 19], shells: [100: 17, 101: 19])
var agents = try reader.read(processes: everyone)
check("waiting, working, unknown, command, resting", agents.map(\.id) == [12, 14, 11, 16, 15, 17, 19, 13, 10])
check("a dead agent is not listed", !agents.contains { $0.id == 18 })
@MainActor func agent(_ id: Int32) -> Agent { agents.first { $0.id == id }! }
check("a new status word is unknown, not a guess", agent(16).state == .unknown)
check("idle with a running command", agent(17).state == .background)
check("a hook's shell is not a running command", agent(19).state == .idle)
check("chat link", agent(12).chatLink?.absoluteString == "claude://claude.ai/epitaxy/\(chat)")
check("terminal has no link", agent(11).home == .terminal && agent(11).chatLink == nil)

check("same answer when nothing changed", try reader.read(processes: everyone) == agents)
try write(13, ["status": "busy", "statusUpdatedAt": ms(0)])
check("notices a changed file", try reader.read(processes: everyone).first { $0.id == 13 }?.state == .working)

// Broken files
try Data("{\"pid\": 20, \"sess".utf8).write(to: sessions.appendingPathComponent("20.json"))
try Data().write(to: sessions.appendingPathComponent("21.json"))
try Data("[1,2]".utf8).write(to: sessions.appendingPathComponent("22.json"))
try Data("hello".utf8).write(to: sessions.appendingPathComponent("notes.json"))
try Data("secret".utf8).write(to: sessions.appendingPathComponent("20.abc.key"))
try write(23, ["pid": 99, "status": "busy"])
agents = try reader.read(processes: processes([11, 20, 21, 22, 23]))
check("broken files don't hide good ones", agent(11).state == .working && agents.count == 5)
check("broken files show as unknown", [20, 21, 22, 23].allSatisfy { agent($0).state == .unknown })
agents = try reader.read(processes: processes([11]))
check("broken files of dead agents are ignored", agents.map(\.id) == [11])

// A crowd of broken files, odd names and odd values
for pid in Int32(200)..<300 { try Data("{oops".utf8).write(to: sessions.appendingPathComponent("\(pid).json")) }
let began = Date()
check("many broken files don't freeze the app", try reader.read(processes: processes(Array(200..<300))).count == 100 && Date().timeIntervalSince(began) < 1)
try write(24, ["status": "busy"])
for copy in ["+24", "024"] { try files.copyItem(at: sessions.appendingPathComponent("24.json"), to: sessions.appendingPathComponent("\(copy).json")) }
check("one row for each agent", try reader.read(processes: processes([24])).count == 1)
for time in ["-1e300", "1e300", "0", "\"soon\""] {
    try Data(#"{"pid":25,"sessionId":"a","status":"busy","statusUpdatedAt":\#(time)}"#.utf8).write(to: sessions.appendingPathComponent("25.json"))
    check("a time of \(time) is left out", PanelState(agents: try reader.read(processes: processes([25]))).active.first?.status == "Working")
}
try write(26, ["status": "busy", "name": 5, "cwd": [1], "waitingFor": [:] as [String: Any]])
check("one changed part doesn't hide the rest", try reader.read(processes: processes([26])).first?.state == .working)
try write(27, ["status": "busy", "name": " two\nlines  " + String(repeating: "a", count: 5000)])
let tidy = try reader.read(processes: processes([27])).first?.title ?? ""
check("titles are one short line", tidy.hasPrefix("two lines a") && tidy.count <= 200)

// Reused process numbers
try write(30, ["status": "busy", "procStart": "Tue Dec 22 07:04:25 2026"])
let real = Date(timeIntervalSince1970: 1_797_923_065)
check("same process", try reader.read(processes: ProcessTable(entries: [30: .init(parent: 1, start: real, name: "claude")])).count == 1)
check("someone else's process", try reader.read(processes: processes([30])).isEmpty)

// Links are only built from ids that look right
try write(31, ["status": "idle", "hostSessionId": "local_../../evil?x=1"])
check("odd chat id makes no link", try reader.read(processes: processes([31])).first?.chatLink == nil)

// How long, and helpers
let session = UUID().uuidString
let helperFolder = root.appendingPathComponent("projects/some-project/\(session)/subagents")
@MainActor func helper(_ name: String, _ json: String, age: Double) throws {
    let file = helperFolder.appendingPathComponent("agent-\(name).meta.json")
    try Data(json.utf8).write(to: file)
    try files.setAttributes([.creationDate: now.addingTimeInterval(-age)], ofItemAtPath: file.path)
}
try write(40, ["sessionId": session, "status": "busy", "statusUpdatedAt": ms(300)])
check("no helper folder", try reader.read(processes: processes([40])).first?.helpers == [])
try files.createDirectory(at: helperFolder, withIntermediateDirectories: true)
try helper("a", #"{"description":"Read the code"}"#, age: 200)
try helper("b", #"{"description":"Done already","finished":true}"#, age: 250)
try helper("c", #"{"description":"Stopped yesterday"}"#, age: 80_000)
try helper("d", #"{"agentType":"Explore"}"#, age: 100)
try helper("e", "{broken", age: 90)
check("only this turn's running helpers", try reader.read(processes: processes([40])).first?.helpers == ["Read the code", "Explore"])
try write(40, ["sessionId": session, "status": "waiting", "statusUpdatedAt": ms(50)])
check("waiting time starts at the question", try reader.read(processes: processes([40])).first?.since == now.addingTimeInterval(-50))
try write(40, ["sessionId": session, "status": "busy", "statusUpdatedAt": ms(20)])
let resumed = try reader.read(processes: processes([40])).first
check("answering a question keeps the working time", resumed?.since == now.addingTimeInterval(-300) && resumed?.helpers.count == 2)
try write(40, ["sessionId": session, "status": "idle", "statusUpdatedAt": ms(10)])
check("resting agents show no helpers", try reader.read(processes: processes([40])).first?.helpers == [])
try write(40, ["sessionId": session, "status": "busy", "statusUpdatedAt": ms(5)])
let fresh = try reader.read(processes: processes([40])).first
check("a new turn starts from zero", fresh?.since == now.addingTimeInterval(-5) && fresh?.helpers == [])

// Detailed mode
func line(_ type: String, _ content: Any, _ extra: [String: Any] = [:]) -> Data {
    let entry: [String: Any] = ["type": type, "message": ["content": content]]
    return try! JSONSerialization.data(withJSONObject: entry.merging(extra) { $1 })
}
func tool(_ name: String, _ input: [String: Any]) -> [[String: Any]] { [["type": "tool_use", "name": name, "input": input]] }
let talk = [
    line("user", "Old question"), line("assistant", [["type": "text", "text": "Old answer"]]),
    line("user", "<system-reminder>\nnote\n</system-reminder>\n\nFix the **menu**\nplease"),
    line("user", "Hidden note", ["isMeta": true]), line("user", [["type": "tool_result", "content": "out"]]),
    line("assistant", [["type": "thinking", "thinking": "hm"]]), line("assistant", [["type": "text", "text": "\n## I'll look `first`\nMore"]]),
    line("assistant", tool("Read", ["file_path": "/a/b/Menu.swift"])), line("assistant", tool("Grep", [:]), ["isSidechain": true]),
    line("assistant", tool("Bash", ["command": "curl -H token:abc"])), Data("{\"type\": \"assis".utf8),
]
check("your words and the steps since", ChatPeek(lines: talk) == ChatPeek(asked: "Fix the menu", steps: ["I'll look first", "Reading Menu.swift", "Running a command"]))
check("only the newest steps", ChatPeek(lines: talk + [line("assistant", tool("mcp__x__send_mail", [:]))]).steps == ["Reading Menu.swift", "Running a command", "Using send mail"])
check("shows the question it asks", ChatPeek(lines: [line("assistant", tool("AskUserQuestion", ["questions": [["question": "Which one?"]]]))]).steps == ["Asks: Which one?"])
check("long text is cut", ChatPeek(lines: [line("user", String(repeating: "a", count: 500))]).asked?.count == 160)
check("messages from apps are not yours", ChatPeek(lines: [line("user", "<task-notification>x</task-notification>")]).asked == nil)
let chatFile = root.appendingPathComponent("projects/some-project/\(session).jsonl")
try Data(talk.joined(separator: Data("\n".utf8))).write(to: chatFile)
check("off unless you turn it on", try reader.read(processes: processes([40])).first?.peek == nil)
reader.detailed = true
check("detailed mode looks inside a busy chat", try reader.read(processes: processes([40])).first?.peek?.asked == "Fix the menu")
var peeks = ChatPeekReader()
(peeks.tailSize, peeks.furthest) = (200, 200)
check("reads only the end of a big chat", peeks.read(chatFile)?.asked == nil && peeks.read(chatFile)?.steps == ["Running a command"])
peeks = ChatPeekReader()
peeks.tailSize = 200
check("looks further back for your question", peeks.read(chatFile)?.asked == "Fix the menu")

// A chat that grows while it is watched
let growing = root.appendingPathComponent("growing.jsonl")
@MainActor func add(_ data: Data) throws {
    let handle = try FileHandle(forWritingTo: growing)
    defer { try? handle.close() }
    try handle.seekToEnd()
    try handle.write(contentsOf: data)
}
func said(_ text: String) -> Data { line("assistant", [["type": "text", "text": text]]) + Data("\n".utf8) }
try (line("user", "Build it") + Data("\n".utf8) + said("One")).write(to: growing)
peeks = ChatPeekReader()
check("before it grows", peeks.read(growing) == ChatPeek(asked: "Build it", steps: ["One"]))
let two = said("Two")
try add(two.prefix(20))
check("half a line waits", peeks.read(growing)?.steps == ["One"])
try add(two.dropFirst(20))
check("then counts once", peeks.read(growing)?.steps == ["One", "Two"] && peeks.read(growing)?.steps == ["One", "Two"])
try add(line("user", [["type": "tool_result", "content": String(repeating: "x", count: 700_000)]]) + Data("\n".utf8))
check("a huge picture doesn't wipe the row", peeks.read(growing) == ChatPeek(asked: "Build it", steps: ["One", "Two"]))
for number in 0..<3000 { try add(said("Part \(number) " + String(repeating: "y", count: 200))) }
check("a long turn keeps your question", peeks.read(growing)?.asked == "Build it" && peeks.read(growing)?.steps.last?.hasPrefix("Part 2999") == true)
try (line("user", "New") + Data("\n".utf8)).write(to: growing)
check("a replaced file starts over", peeks.read(growing) == ChatPeek(asked: "New"))
let notes = Date()
_ = ChatPeek(lines: [line("user", String(repeating: "<system-reminder> a ", count: 3000))])
check("odd notes don't freeze the app", Date().timeIntervalSince(notes) < 1)
check("a missing chat shows nothing", peeks.read(root.appendingPathComponent("none.jsonl")) == nil)
try write(40, ["sessionId": session, "status": "idle", "statusUpdatedAt": ms(1)])
check("resting chats are never opened", try reader.read(processes: processes([40])).first?.peek == nil)

// A folder that can't be opened is a problem, not "nobody"
try files.setAttributes([.posixPermissions: 0], ofItemAtPath: sessions.path)
var refused = false
do { _ = try reader.read(processes: processes([40])) } catch { refused = true }
check("unreadable folder is reported", refused)
try files.setAttributes([.posixPermissions: 0o700], ofItemAtPath: sessions.path)
try files.removeItem(at: root)

// Folder names
check("plain folder", FolderName.short(for: "/Users/k/Projects/website", home: "/Users/k") == "website")
check("home folder", FolderName.short(for: "/Users/k", home: "/Users/k") == "Home folder")
check("worktree shows its project", FolderName.short(for: "/Users/k/OS/cafe/.claude/worktrees/odd-name-1", home: "/Users/k") == "cafe")
check("the app's own folders", FolderName.short(for: "/Users/k/Library/Application Support/Claude/scratch-workspaces/a/b") == "No folder")
check("no folder", FolderName.short(for: nil) == "No folder" && FolderName.short(for: "") == "No folder")

// Words
@MainActor func made(_ state: Agent.State, ago: Double? = 300, id: Int32 = 1) -> Agent {
    Agent(id: id, title: "T", folder: "F", state: state, since: ago.map { now.addingTimeInterval(-$0) }, home: .terminal)
}
@MainActor func panel(_ states: Agent.State...) -> PanelState {
    PanelState(agents: states.enumerated().map { made($1, id: Int32($0)) }, now: now)
}
check("nobody", PanelState().headline == "No agents are running" && PanelState().mood == .empty)
check("one working", panel(.working, .idle).headline == "1 agent is working")
check("two working", panel(.working, .working).headline == "2 agents are working")
check("waiting comes first", panel(.waiting(reason: nil), .working).headline == "1 agent needs you" && panel(.waiting(reason: nil), .working).mood == .needsYou)
check("only resting", panel(.idle, .idle).mood == .resting && panel(.idle, .idle).resting.count == 2)
check("a leftover command doesn't count as working", panel(.background).workingCount == 0 && panel(.background).active.count == 1)
check("can't look is not the same as nobody", PanelState(problem: true).headline == "I can't see your agents")
check("working time", panel(.working).active[0].status == "Working for 5 min")
check("permission", panel(.waiting(reason: "permission prompt")).active[0].status == "Needs your OK, 5 min")
check("less than a minute", PanelState(agents: [made(.working, ago: 5)], now: now).active[0].status == "Just started"
      && PanelState(agents: [made(.idle, ago: 5)], now: now).resting[0].status == "Just finished")
check("unknown time is left out", PanelState(agents: [made(.working, ago: nil)], now: now).active[0].status == "Working")
let spans: [(Double, String?)] = [(-5, nil), (59, nil), (60, "1 min"), (3599, "59 min"),
                                 (3600, "1 hour"), (7200, "2 hours"), (172_799, "47 hours"), (172_800, "2 days")]
check("lengths of time", spans.allSatisfy { Elapsed.words(from: now.addingTimeInterval(-$0.0), to: now) == $0.1 })

// Letting go of quiet chats
@MainActor func after(_ hours: Double, _ state: Agent.State, keep: KeepResting = .hour) -> PanelState {
    PanelState(agents: [made(state, ago: hours * 3600)], now: now, keepResting: keep)
}
check("a resting chat leaves after an hour, not before", after(0.99, .idle).resting.count == 1 && after(1, .idle).resting.isEmpty)
check("or after the time you choose", after(23, .idle, keep: .day).resting.count == 1 && after(24, .idle, keep: .day).resting.isEmpty
      && after(900, .idle, keep: .always).resting.count == 1)
check("hidden chats still count as open", after(5, .idle).mood == .resting && after(5, .idle).headline == "Nobody is working")
check("a real question stays until you answer", ["input needed", "permission prompt", "sandbox request", nil, "new word"].allSatisfy {
    after(90, .waiting(reason: $0)).mood == .needsYou })
check("an open menu is not called a question", after(0.5, .waiting(reason: "dialog open")).active.first?.status == "Has a menu open, 30 min")
check("a forgotten menu stops asking for you", after(34, .waiting(reason: "dialog open")).mood == .resting
      && after(34, .waiting(reason: "dialog open"), keep: .always).resting.count == 1)
check("working, commands and unknowns stay", [.working, .background, .unknown].allSatisfy { after(90, $0).active.count == 1 })
check("a chat with no time stays", PanelState(agents: [made(.idle, ago: nil)], now: now).resting.count == 1)

// Rows you closed
var cleared = ClearedRows()
let question = made(.waiting(reason: "input needed"))
cleared.clear(question)
let left = PanelState(agents: [question, made(.working, id: 2)], now: now, cleared: cleared.update(for: [question, made(.working, id: 2)]))
check("a cleared question is gone, the rest stays", left.mood == .working && left.active.map(\.id) == [2] && left.hiddenCount == 1)
check("it stays away while nothing changes", cleared.update(for: [question]) == [1])
check("a new question brings it back", cleared.update(for: [made(.waiting(reason: "input needed"), ago: 5)]).isEmpty)
check("and it isn't hidden again later", cleared.update(for: [question]).isEmpty)
cleared.clear(question)
check("so does working again", cleared.update(for: [made(.working)]).isEmpty)
cleared.clear(question)
check("a chat that closed is forgotten", cleared.update(for: []).isEmpty && cleared.update(for: [question]).isEmpty)
check("working rows can't be cleared", !panel(.working).active[0].canClear && panel(.waiting(reason: nil)).active[0].canClear)

// The real process list
let table = try ProcessTable.current()
check("sees itself", table.entries[getpid()]?.name == "tests" && table.ancestors(of: getpid()).first == getppid())
check("sees the system's processes too", table.entries[1] != nil)
let tab = ProcessTable(entries: [9: .init(parent: 8, start: now, name: "claude"), 8: .init(parent: 7, start: now, name: "zsh"),
                                 7: .init(parent: 6, start: now, name: "login"), 6: .init(parent: 1, start: now, name: "Terminal")])
check("finds the terminal behind an agent", tab.ancestors(of: 9) == [8, 7, 6])

// The first time it opens
let settingsName = "busy-bees-tests-\(getpid())"
let settings = UserDefaults(suiteName: settingsName)!
check("a new person gets the welcome", FirstOpen.needsWelcome(settings))
FirstOpen.welcomeSeen(settings)
check("the welcome shows only once", !FirstOpen.needsWelcome(settings))
settings.removePersistentDomain(forName: settingsName)
let app = URL(fileURLWithPath: "/Applications/Busy Bees.app")
let homeCopy = URL(fileURLWithPath: "/Users/k/Applications/Busy Bees.app")
check("starts when it is installed and alone", FirstOpen.problem(app: app, isReadOnly: false, openCopies: []) == nil)
check("asks to be installed when opened from the disk image", FirstOpen.problem(app: app, isReadOnly: true, openCopies: [homeCopy]) == .notInstalled)
check("the same copy twice closes quietly", FirstOpen.problem(app: app, isReadOnly: false, openCopies: [URL(fileURLWithPath: "/Applications/Busy Bees.app/")]) == .alreadyOpen)
check("says where the other copy is", FirstOpen.problem(app: app, isReadOnly: false, openCopies: [homeCopy]) == .otherCopyOpen(homeCopy))

print(failures == 0 ? "All good." : "\(failures) failed.")
exit(failures == 0 ? 0 : 1)
