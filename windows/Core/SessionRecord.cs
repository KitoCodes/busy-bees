using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BusyBees;

/// <summary>The parts we use of the status file Claude Code keeps for every running session.</summary>
sealed record SessionRecord(int Pid, string SessionId)
{
    private static readonly DateTime Epoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public string? Folder { get; init; }
    public string? Name { get; init; }
    public string? NameSource { get; init; }
    public string? Entrypoint { get; init; }
    public string? HostSessionId { get; init; }
    public string? Status { get; init; }
    public string? WaitingFor { get; init; }
    public double? StatusUpdatedAt { get; init; }
    public string? ProcStart { get; init; }
    public string? PidDomain { get; init; }

    /// <summary>Only the ids are a must. If Claude changes another part, that part goes missing, not the whole agent.</summary>
    public static SessionRecord? From(Dictionary<string, object>? json)
    {
        if (json?.Get("pid") is not int pid || json.Text("sessionId") is not string session) return null;
        return new SessionRecord(pid, session)
        {
            Folder = json.Text("cwd"),
            Name = json.Text("name"),
            NameSource = json.Text("nameSource"),
            Entrypoint = json.Text("entrypoint"),
            HostSessionId = json.Text("hostSessionId"),
            Status = json.Text("status"),
            WaitingFor = json.Text("waitingFor"),
            StatusUpdatedAt = json.Number("statusUpdatedAt"),
            ProcStart = json.Text("procStart"),
            PidDomain = json.Text("pidDomain"),
        };
    }

    public AgentState State => Status switch
    {
        "busy" => AgentState.Working,
        "waiting" => AgentState.Waiting,
        "shell" => AgentState.Background, // Claude's word for "finished talking, but a command is still running"
        "idle" => AgentState.Idle,
        _ => AgentState.Unknown,
    };

    /// <summary>null for a time that can't be right, such as zero.</summary>
    public DateTime? Since => StatusUpdatedAt is >= 1e12 and < 1e13 // the years 2001 to 2286
        ? Epoch.AddMilliseconds(StatusUpdatedAt.Value) : null;

    public string Title
    {
        get
        {
            if (NameSource == "derived" || Name == null) return "Untitled chat";
            var words = string.Join(" ", Words.Cut(Name, 200).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return words == "" ? "Untitled chat" : words;
        }
    }

    /// <summary>The id ends up in a link, so only accept the exact shape the Claude app uses.</summary>
    public string? Chat => HostSessionId != null && Regex.IsMatch(HostSessionId, @"\Alocal_[0-9a-fA-F\-]{36}\z") ? HostSessionId : null;

    public Home Home => Chat != null ? Home.ClaudeApp : Entrypoint == "cli" ? Home.Terminal : Home.Other;

    /// <summary>Claude inside Linux on Windows (WSL) has its own process numbers, which we can't check.</summary>
    public bool IsOnWindows => PidDomain == null || PidDomain.StartsWith("win32:", StringComparison.Ordinal);

    /// <summary>
    /// Process numbers get reused. A leftover file must not claim someone else's process.
    /// Claude writes the start as a Windows file time. When either time is unreadable, believe the file.
    /// </summary>
    public bool BelongsTo(DateTime? processStart)
    {
        if (processStart == null || !long.TryParse(ProcStart, NumberStyles.None, CultureInfo.InvariantCulture, out var recorded)) return true;
        if (recorded <= 0 || recorded > DateTime.MaxValue.Ticks - Epoch.Ticks) return true;
        return Math.Abs(recorded - (double)processStart.Value.ToFileTimeUtc()) < 2 * TimeSpan.TicksPerSecond;
    }
}
