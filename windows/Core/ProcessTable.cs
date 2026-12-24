using System;
using System.Collections.Generic;

namespace BusyBees;

/// <summary>A look at which processes exist right now.</summary>
/// <param name="start">When a process started, in UTC. null when Windows doesn't say.</param>
/// <param name="commandLine">What a process was started with. null when Windows doesn't say.</param>
sealed class ProcessTable(Dictionary<int, ProcessTable.Entry> entries, Func<int, DateTime?> start, Func<int, string?> commandLine)
{
    /// <param name="Name">The program's file name, in small letters and without .exe.</param>
    public sealed record Entry(int Parent, string Name);

    private static readonly HashSet<string> Shells = new() { "bash", "sh", "zsh", "pwsh", "powershell", "cmd" };
    private static readonly string[] Marks = { "shell-snapshots", "CLAUDE_CODE_SHELL_LAUNCHER_SCRIPT" };

    public Dictionary<int, Entry> Entries { get; } = entries;
    public DateTime? Start(int pid) => start(pid);

    /// <summary>
    /// Which of these agents have a command still running. Claude's own shells load a "shell snapshot" (Bash)
    /// or a launcher script (PowerShell), which tells them apart from its other child processes.
    /// The command itself is never kept or shown.
    /// </summary>
    public HashSet<int> AgentsWithRunningCommand(HashSet<int> agents)
    {
        var found = new HashSet<int>();
        foreach (var process in Entries)
        {
            if (!Shells.Contains(process.Value.Name)) continue;
            // PowerShell is started through one more process, so the agent isn't always the direct parent.
            var agent = Ancestors(process.Key).Find(agents.Contains);
            if (agent == 0 || found.Contains(agent) || commandLine(process.Key) is not string line) continue;
            foreach (var mark in Marks)
                if (line.IndexOf(mark, StringComparison.OrdinalIgnoreCase) >= 0) found.Add(agent);
        }
        return found;
    }

    /// <summary>The process that started this one, the one that started that, and so on.</summary>
    public List<int> Ancestors(int pid)
    {
        var chain = new List<int>();
        var child = pid;
        while (Entries.TryGetValue(child, out var entry))
        {
            var parent = entry.Parent;
            if (parent <= 4 || parent == pid || chain.Contains(parent) || !Entries.ContainsKey(parent) || !IsRealParent(parent, child)) break;
            chain.Add(parent);
            child = parent;
        }
        return chain;
    }

    /// <summary>Windows keeps a parent's number after the parent is gone, and may give it to a newer process.</summary>
    private bool IsRealParent(int parent, int child) => !(Start(parent) is DateTime older && Start(child) is DateTime younger && older > younger);
}
