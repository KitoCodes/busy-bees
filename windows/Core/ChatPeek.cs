using System;
using System.Collections.Generic;
using System.Linq;

namespace BusyBees;

/// <summary>What detailed mode shows of a chat: the last thing you asked, and the newest steps since then.</summary>
sealed record ChatPeek(string? Asked, Lines Steps)
{
    public const int StepLimit = 3;
    public static readonly ChatPeek Empty = new(null, Lines.None);

    /// <summary>Lines that are cut off or have an unfamiliar shape are skipped.</summary>
    public ChatPeek Add(IEnumerable<string> lines)
    {
        var asked = Asked;
        var steps = Steps.ToList();
        foreach (var line in lines)
        {
            var entry = Json.Parse(line);
            if (entry == null || entry.IsTrue("isSidechain") || entry.IsTrue("isMeta") || entry.IsTrue("isCompactSummary")) continue;
            if (entry.Get("message") is not Dictionary<string, object> message) continue;
            var content = message.Get("content");
            var blocks = content is string text
                ? new[] { new Dictionary<string, object> { ["type"] = "text", ["text"] = text } }
                : (content as object[] ?? Array.Empty<object>()).OfType<Dictionary<string, object>>().ToArray();
            switch (entry.Text("type"))
            {
                case "user":
                    var said = string.Join("\n", blocks.Where(block => block.Text("type") == "text").Select(block => block.Text("text")).Where(part => part != null));
                    if (Question(said) is not string question) continue;
                    asked = question;
                    steps.Clear();
                    break;
                case "assistant":
                    steps.AddRange(blocks.Select(Step).OfType<string>());
                    if (steps.Count > StepLimit) steps.RemoveRange(0, steps.Count - StepLimit);
                    break;
            }
        }
        return new ChatPeek(asked, new Lines(steps));
    }

    /// <summary>Your own words, without the notes that apps add around them.</summary>
    private static string? Question(string text)
    {
        const string open = "<system-reminder>", close = "</system-reminder>";
        var own = new System.Text.StringBuilder();
        var from = 0;
        while (text.IndexOf(open, from, StringComparison.Ordinal) is var start and >= 0
               && text.IndexOf(close, start + open.Length, StringComparison.Ordinal) is var end and >= 0)
        {
            own.Append(text, from, start - from);
            from = end + close.Length;
        }
        var words = own.Append(text, from, text.Length - from).ToString().Trim();
        return words.StartsWith("<", StringComparison.Ordinal) ? null : Words.FirstLine(words);
    }

    private static string? Step(Dictionary<string, object> block) => block.Text("type") switch
    {
        "text" => Words.FirstLine(block.Text("text")),
        "tool_use" when block.Text("name") is string tool => Action(tool, block.Get("input") as Dictionary<string, object> ?? new()),
        _ => null,
    };

    /// <summary>Commands themselves are never shown, because they can hold passwords.</summary>
    private static string? Action(string tool, Dictionary<string, object> input)
    {
        var path = input.Text("file_path") ?? input.Text("notebook_path");
        var file = path == null ? "a file" : FolderName.Last(path);
        switch (tool)
        {
            case "Read": return $"Reading {file}";
            case "Edit" or "Write" or "NotebookEdit": return $"Changing {file}";
            case "Grep" or "Glob": return "Searching files";
            case "WebSearch": return "Searching the web";
            case "WebFetch": return "Reading a web page";
            case "TodoWrite" or "ToolSearch": return null;
            case "AskUserQuestion":
                var first = (input.Get("questions") as object[])?.FirstOrDefault() as Dictionary<string, object>;
                return Words.FirstLine(first?.Text("question")) is string question ? $"Asks: {question}" : "Asks you something";
        }
        if (Words.FirstLine(input.Text("description")) is string description) return description;
        if (tool is "Bash" or "PowerShell") return "Running a command";
        // Connected tools are named like mcp__server__do_something.
        var name = tool.Split(new[] { "__" }, StringSplitOptions.None).Last();
        return name is "update_plan" or "wrap_up" ? null : $"Using {name.Replace('_', ' ')}";
    }
}
