import Foundation

/// Rows you closed. Each stays away until something new happens in that chat, such as a new question.
/// The chat itself is never touched.
struct ClearedRows {
    private struct Moment: Equatable { var state: Agent.State; var since: Date? }
    private var moments: [Int32: Moment] = [:]

    mutating func clear(_ agent: Agent) { moments[agent.id] = Moment(state: agent.state, since: agent.since) }

    /// The ids still cleared. Forgets those that moved on or are gone.
    mutating func update(for agents: [Agent]) -> Set<Int32> {
        let current = Dictionary(uniqueKeysWithValues: agents.map { ($0.id, Moment(state: $0.state, since: $0.since)) })
        moments = moments.filter { current[$0.key] == $0.value }
        return Set(moments.keys)
    }
}
