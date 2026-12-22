// Prints the same list the app shows, to compare it with Claude's own.
import Foundation

@main struct List {
    static func main() throws {
        var reader = AgentReader()
        reader.detailed = CommandLine.arguments.contains("detailed")
        let panel = PanelState(agents: try reader.read(processes: ProcessTable.current()))
        print(panel.headline)
        for row in panel.active + panel.resting {
            print("\(row.id)\t\(row.status)\t\(row.title)\t\(row.folder)\t\(row.place)\(row.helpers.map { "\n\t  helper: \($0)" }.joined())\(row.peek.map { "\n\t  asked: \($0.asked ?? "-")" + $0.steps.map { "\n\t  step: \($0)" }.joined() } ?? "")")
        }
    }
}
