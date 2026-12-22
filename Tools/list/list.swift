// Prints the same list the app shows, to compare it with Claude's own.
import Foundation

@main struct List {
    static func main() throws {
        var reader = AgentReader()
        let panel = PanelState(agents: try reader.read(processes: .current()))
        print(panel.headline)
        for row in panel.active + panel.resting {
            print("\(row.id)\t\(row.status)\t\(row.title)\t\(row.folder)\t\(row.place)\(row.helpers.map { "\n\t  helper: \($0)" }.joined())")
        }
    }
}
