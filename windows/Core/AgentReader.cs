using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace BusyBees;

/// <summary>Reads who is running from the small files Claude Code keeps in <c>.claude</c>. Never writes there.</summary>
sealed class AgentReader(string claudeFolder, string home)
{
    /// <summary>Also look inside the chats of busy agents.</summary>
    public bool Detailed;
    private readonly ChatPeekReader peeks = new();
    private readonly Dictionary<int, DateTime> turns = new(); // when each running turn began
    private readonly Dictionary<string, string> chatFolders = new();
    private readonly Dictionary<int, (DateTime Changed, SessionRecord Record)> records = new();

    /// <summary>Fails only when the folder exists but can't be read. No folder means nobody has run yet.</summary>
    public List<Agent> Read(ProcessTable processes)
    {
        string[] files;
        try { files = Directory.GetFiles(Path.Combine(claudeFolder, "sessions")); }
        catch (DirectoryNotFoundException) { return new List<Agent>(); }

        var found = new List<SessionRecord>();
        var unreadable = new Dictionary<int, string>();
        foreach (var file in files)
        {
            // The file is named after the process, so dead agents can be skipped without opening it.
            // The .key files next to them hold secrets and are never opened.
            if (!string.Equals(Path.GetExtension(file), ".json", StringComparison.OrdinalIgnoreCase)) continue;
            var name = Path.GetFileNameWithoutExtension(file);
            if (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var pid)
                || name != pid.ToString(CultureInfo.InvariantCulture) || !processes.Entries.ContainsKey(pid)) continue;
            if (Record(file, pid) is { } record) found.Add(record); else unreadable[pid] = file;
        }
        // Claude may be in the middle of writing. One short wait for all of them, so many bad files can't slow us down.
        if (unreadable.Count > 0) Thread.Sleep(20);
        foreach (var bad in unreadable.ToList())
        {
            if (Record(bad.Value, bad.Key) is not { } record) continue;
            found.Add(record);
            unreadable.Remove(bad.Key);
        }
        found.RemoveAll(record => !record.IsOnWindows || !record.BelongsTo(processes.Start(record.Pid)));

        var agents = unreadable.Where(bad => File.Exists(bad.Value))
            .Select(bad => new Agent(bad.Key, "Untitled chat", "Unknown folder", AgentState.Unknown, null, Home.Other)).ToList();
        // Only a resting agent's leftover command says anything new, so only look at those.
        var withCommand = processes.AgentsWithRunningCommand(new HashSet<int>(found.Where(record => record.State == AgentState.Idle).Select(record => record.Pid)));
        agents.AddRange(found.Select(record => MakeAgent(record, withCommand.Contains(record.Pid))));

        var alive = new HashSet<int>(agents.Select(agent => agent.Id));
        foreach (var gone in turns.Keys.Where(id => !alive.Contains(id)).ToList()) turns.Remove(gone);
        foreach (var gone in records.Keys.Where(id => !alive.Contains(id)).ToList()) records.Remove(gone);
        peeks.ForgetExcept(Detailed ? new HashSet<string>(chatFolders.Values.Select(ChatFile)) : new HashSet<string>());
        return Agent.Sorted(agents);
    }

    private Agent MakeAgent(SessionRecord record, bool hasCommand)
    {
        var agent = new Agent(record.Pid, record.Title, FolderName.Short(record.Folder, home), record.State, record.Since, record.Home)
        {
            Reason = record.State == AgentState.Waiting ? record.WaitingFor : null,
            Chat = record.Chat,
        };
        // Chats in the Claude app say "idle" even while a command they started still runs.
        if (agent.State == AgentState.Idle && hasCommand) agent = agent with { State = AgentState.Background };

        if (TurnStart(agent) is not DateTime turn) return agent;
        if (agent.State == AgentState.Working) agent = agent with { Since = turn };
        agent = agent with { Helpers = Helpers(record.SessionId, turn) };
        if (Detailed && ChatFolder(record.SessionId) is string folder) agent = agent with { Peek = peeks.Read(ChatFile(folder)) };
        return agent;
    }

    /// <summary>
    /// When the current turn began. Answering a permission question restarts Claude's own
    /// clock, so remember the start for as long as the agent keeps going.
    /// </summary>
    private DateTime? TurnStart(Agent agent)
    {
        if (agent.State is not (AgentState.Working or AgentState.Waiting) || agent.Since is not DateTime since)
        {
            turns.Remove(agent.Id);
            return null;
        }
        if (turns.TryGetValue(agent.Id, out var turn)) return turn;
        turns[agent.Id] = since;
        return since;
    }

    /// <summary>
    /// Subagents started in this turn that haven't finished. Claude marks finished ones, but not
    /// ones that were stopped, so anything from an earlier turn is left out.
    /// </summary>
    private Lines Helpers(string session, DateTime turnStart)
    {
        if (ChatFolder(session) is not string chat) return Lines.None;
        try
        {
            return new Lines(new DirectoryInfo(Path.Combine(chat, "subagents")).GetFiles()
                .Where(file => file.Name.EndsWith(".meta.json", StringComparison.OrdinalIgnoreCase) && file.CreationTimeUtc >= turnStart.AddSeconds(-1))
                .OrderBy(file => file.CreationTimeUtc)
                .Select(file => Json.ReadFile(file.FullName))
                .Where(helper => helper != null && !helper.IsTrue("finished"))
                .Select(helper => helper!.Text("description") ?? helper!.Text("agentType") ?? "Helper"));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Lines.None; // no folder means no helpers yet
        }
    }

    private static string ChatFile(string folder) => folder + ".jsonl";

    /// <summary>
    /// Claude files each chat under a name made from its project. Long names get shortened in
    /// ways we can't predict, so look for the chat's id instead.
    /// </summary>
    private string? ChatFolder(string session)
    {
        if (chatFolders.TryGetValue(session, out var known)) return known;
        if (!Guid.TryParseExact(session, "D", out _)) return null; // it becomes part of a path
        try
        {
            foreach (var project in Directory.GetDirectories(Path.Combine(claudeFolder, "projects")))
            {
                var chat = Path.Combine(project, session);
                // The chat's own file appears first. Its folder only comes with the first helper.
                if (File.Exists(ChatFile(chat)) || Directory.Exists(chat)) return chatFolders[session] = chat;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return null;
    }

    /// <summary>Most files don't change between two looks, so only read the ones that did.</summary>
    private SessionRecord? Record(string file, int pid)
    {
        var changed = File.GetLastWriteTimeUtc(file);
        if (records.TryGetValue(pid, out var known) && known.Changed == changed) return known.Record;
        records.Remove(pid);
        if (SessionRecord.From(Json.ReadFile(file)) is not { } record || record.Pid != pid) return null;
        // Two changes can share one moment on the clock, so read a file that just changed again next time.
        if (DateTime.UtcNow - changed > TimeSpan.FromSeconds(2)) records[pid] = (changed, record);
        return record;
    }
}
