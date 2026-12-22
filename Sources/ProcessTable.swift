import Darwin
import Foundation

/// A look at which processes exist right now.
struct ProcessTable {
    struct Entry { var parent: Int32; var start: Date; var name: String }
    var entries: [Int32: Entry]
    var arguments: (Int32) -> Data? = ProcessTable.readArguments

    struct Unreadable: Error {}

    /// Throws when macOS doesn't answer, because an empty list would look like "nobody is running".
    static func current() throws -> ProcessTable {
        // The list can outgrow its room between the two calls, so try again.
        for _ in 0..<5 {
            if let list = readList() { return ProcessTable(entries: entries(from: list)) }
        }
        throw Unreadable()
    }

    private static func readList() -> ArraySlice<kinfo_proc>? {
        // Every user's, not only yours: Terminal starts its tabs through `login`, which runs as root.
        var query = [CTL_KERN, KERN_PROC, KERN_PROC_ALL]
        var size = 0
        guard sysctl(&query, 3, nil, &size, nil, 0) == 0 else { return nil }
        var list = [kinfo_proc](repeating: kinfo_proc(), count: size / MemoryLayout<kinfo_proc>.stride + 32)
        size = list.count * MemoryLayout<kinfo_proc>.stride
        guard sysctl(&query, 3, &list, &size, nil, 0) == 0, size > 0 else { return nil }
        return list.prefix(size / MemoryLayout<kinfo_proc>.stride)
    }

    private static func entries(from list: ArraySlice<kinfo_proc>) -> [Int32: Entry] {
        var entries: [Int32: Entry] = [:]
        for process in list {
            let start = process.kp_proc.p_starttime
            let name = withUnsafeBytes(of: process.kp_proc.p_comm) { String(decoding: $0.prefix { $0 != 0 }, as: UTF8.self) }
            entries[process.kp_proc.p_pid] = Entry(
                parent: process.kp_eproc.e_ppid,
                start: Date(timeIntervalSince1970: Double(start.tv_sec) + Double(start.tv_usec) / 1_000_000),
                name: name)
        }
        return entries
    }

    /// Which of these agents have a command still running. Claude starts its commands in a shell that first
    /// loads a "shell snapshot", which tells them apart from its other child processes.
    /// The command itself is never kept or shown.
    func agentsWithRunningCommand(among agents: Set<Int32>) -> Set<Int32> {
        var found: Set<Int32> = []
        for (pid, entry) in entries where agents.contains(entry.parent) && !found.contains(entry.parent) && ["zsh", "bash", "sh"].contains(entry.name) {
            if arguments(pid)?.range(of: Data("/shell-snapshots/".utf8)) != nil { found.insert(entry.parent) }
        }
        return found
    }

    func ancestors(of pid: Int32) -> [Int32] {
        var chain: [Int32] = []
        var next = entries[pid]?.parent
        while let parent = next, parent > 1, !chain.contains(parent) {
            chain.append(parent)
            next = entries[parent]?.parent
        }
        return chain
    }

    private static func readArguments(of pid: Int32) -> Data? {
        var query = [CTL_KERN, KERN_PROCARGS2, pid]
        var size = 0
        guard sysctl(&query, 3, nil, &size, nil, 0) == 0, size > 0 else { return nil }
        var data = Data(count: size)
        let ok = data.withUnsafeMutableBytes { sysctl(&query, 3, $0.baseAddress, &size, nil, 0) == 0 }
        return ok ? data.prefix(size) : nil
    }
}
