import Foundation

/// What detailed mode shows of a chat: the last thing you asked, and the newest steps since then.
struct ChatPeek: Equatable {
    var asked: String?
    var steps: [String] = []

    static let stepLimit = 3
}

/// Reads the end of a chat file. Only used in detailed mode, and nothing read here is ever saved or sent.
struct ChatPeekReader {
    /// Chat files grow to many megabytes. The newest steps are always at the end.
    var tailSize = 512 * 1024
    /// How far back to look for your question when a long turn has pushed it out of the tail.
    var furthest = 8 * 1024 * 1024

    private struct Known {
        var size: Int // how big the file was
        var end: Int // where the last finished line ended
        var peek: ChatPeek
    }
    private var known: [URL: Known] = [:]

    init() {}

    mutating func read(_ file: URL) -> ChatPeek? {
        guard let handle = try? FileHandle(forReadingFrom: file) else { return nil }
        defer { try? handle.close() }
        guard let size = (try? handle.seekToEnd()).map(Int.init) else { return nil }
        if let known = known[file], size >= known.size, size - known.end <= tailSize {
            if size == known.size { return known.peek }
            // Only the new lines. What was found earlier still holds.
            self.known[file] = Self.read(handle, from: known.end, adding: known.peek)
        } else {
            var length = tailSize
            repeat {
                known[file] = Self.read(handle, from: max(0, size - length), adding: ChatPeek())
                length *= 4
            } while known[file]?.peek.asked == nil && length / 4 < size && length <= furthest
        }
        return known[file]?.peek
    }

    private static func read(_ handle: FileHandle, from start: Int, adding peek: ChatPeek) -> Known? {
        guard (try? handle.seek(toOffset: UInt64(start))) != nil, let data = try? handle.readToEnd() ?? Data() else { return nil }
        // The last line may still be being written, so leave it for next time.
        let finished = data.lastIndex(of: UInt8(ascii: "\n")).map { data[...$0] } ?? Data()
        var peek = peek
        peek.add(lines: finished.split(separator: UInt8(ascii: "\n")))
        return Known(size: start + data.count, end: start + finished.count, peek: peek)
    }

    mutating func forget(except files: Set<URL>) { known = known.filter { files.contains($0.key) } }
}

extension ChatPeek {
    init(lines: some Sequence<Data>) { add(lines: lines) }

    /// Lines that are cut off or have an unfamiliar shape are skipped.
    mutating func add(lines: some Sequence<Data>) {
        for line in lines {
            guard let entry = try? JSONSerialization.jsonObject(with: line) as? [String: Any],
                  entry["isSidechain"] as? Bool != true, entry["isMeta"] as? Bool != true, entry["isCompactSummary"] as? Bool != true,
                  let content = (entry["message"] as? [String: Any])?["content"]
            else { continue }
            let blocks = content as? [[String: Any]] ?? (content as? String).map { [["type": "text", "text": $0]] } ?? []
            switch entry["type"] as? String {
            case "user":
                let text = blocks.compactMap { $0["type"] as? String == "text" ? $0["text"] as? String : nil }.joined(separator: "\n")
                guard let question = Self.question(in: text) else { continue }
                self = ChatPeek(asked: question)
            case "assistant":
                steps += blocks.compactMap(Self.step)
                steps = steps.suffix(Self.stepLimit)
            default: continue
            }
        }
    }

    /// Your own words, without the notes that apps add around them.
    private static func question(in text: String) -> String? {
        var own = text
        while let start = own.range(of: "<system-reminder>"),
              let end = own.range(of: "</system-reminder>", range: start.upperBound..<own.endIndex) {
            own.removeSubrange(start.lowerBound..<end.upperBound)
        }
        own = own.trimmingCharacters(in: .whitespacesAndNewlines)
        return own.hasPrefix("<") ? nil : firstLine(of: own)
    }

    private static func step(_ block: [String: Any]) -> String? {
        switch block["type"] as? String {
        case "text": (block["text"] as? String).flatMap(firstLine)
        case "tool_use": (block["name"] as? String).flatMap { action($0, block["input"] as? [String: Any] ?? [:]) }
        default: nil
        }
    }

    /// Commands themselves are never shown, because they can hold passwords.
    private static func action(_ tool: String, _ input: [String: Any]) -> String? {
        let file = ((input["file_path"] ?? input["notebook_path"]) as? String).map { ($0 as NSString).lastPathComponent }
        switch tool {
        case "Read": return "Reading \(file ?? "a file")"
        case "Edit", "Write", "NotebookEdit": return "Changing \(file ?? "a file")"
        case "Grep", "Glob": return "Searching files"
        case "WebSearch": return "Searching the web"
        case "WebFetch": return "Reading a web page"
        case "TodoWrite", "ToolSearch": return nil
        case "AskUserQuestion":
            let first = (input["questions"] as? [[String: Any]])?.first?["question"] as? String
            return first.flatMap(firstLine).map { "Asks: \($0)" } ?? "Asks you something"
        default:
            if let description = (input["description"] as? String).flatMap(firstLine) { return description }
            if tool == "Bash" { return "Running a command" }
            // Connected tools are named like mcp__server__do_something.
            let name = tool.components(separatedBy: "__").last ?? tool
            return ["update_plan", "wrap_up"].contains(name) ? nil : "Using \(name.replacing("_", with: " "))"
        }
    }

    private static func firstLine(of text: String) -> String? {
        guard let line = text.split(whereSeparator: \.isNewline).lazy
            .map({ $0.trimmingCharacters(in: CharacterSet(charactersIn: "#>*` \t")).replacing("**", with: "").replacing("`", with: "") })
            .first(where: { !$0.isEmpty }) else { return nil }
        return line.count > 160 ? line.prefix(159) + "…" : line
    }
}
