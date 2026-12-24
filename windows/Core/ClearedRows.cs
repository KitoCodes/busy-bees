using System;
using System.Collections.Generic;
using System.Linq;

namespace BusyBees;

/// <summary>
/// Rows you closed. Each stays away until something new happens in that chat, such as a new question.
/// The chat itself is never touched.
/// </summary>
sealed class ClearedRows
{
    private readonly Dictionary<int, (AgentState, string?, DateTime?)> moments = new();

    public void Clear(Agent agent) => moments[agent.Id] = Moment(agent);

    /// <summary>The ids still cleared. Forgets those that moved on or are gone.</summary>
    public HashSet<int> Update(IEnumerable<Agent> agents)
    {
        var current = agents.ToDictionary(agent => agent.Id, Moment);
        foreach (var id in moments.Keys.ToList())
        {
            if (!current.TryGetValue(id, out var now) || !now.Equals(moments[id])) moments.Remove(id);
        }
        return new HashSet<int>(moments.Keys);
    }

    private static (AgentState, string?, DateTime?) Moment(Agent agent) => (agent.State, agent.Reason, agent.Since);
}
