using System;
using System.Linq;

namespace BusyBees;

static class Words
{
    /// <summary>The first part of a text, without cutting an emoji in half.</summary>
    public static string Cut(string text, int length)
    {
        if (text.Length <= length) return text;
        return text.Substring(0, char.IsHighSurrogate(text[length - 1]) ? length - 1 : length);
    }

    /// <summary>The first line with something on it, without the marks used for formatting.</summary>
    public static string? FirstLine(string? text)
    {
        var line = text?.Split('\n', '\r')
            .Select(part => part.Trim('#', '>', '*', '`', ' ', '\t').Replace("**", "").Replace("`", ""))
            .FirstOrDefault(part => part != "");
        return line is { Length: > 160 } ? Cut(line, 159) + "…" : line;
    }

    /// <summary>One rounded-down unit is enough at a glance. null for less than a minute.</summary>
    public static string? Elapsed(DateTime from, DateTime to)
    {
        var minutes = (long)Math.Max(0, (to - from).TotalMinutes);
        return minutes switch
        {
            0 => null,
            < 60 => $"{minutes} min",
            < 120 => "1 hour",
            < 48 * 60 => $"{minutes / 60} hours",
            _ => $"{minutes / (24 * 60)} days",
        };
    }
}
