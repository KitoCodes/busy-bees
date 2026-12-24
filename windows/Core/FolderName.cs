using System;

namespace BusyBees;

static class FolderName
{
    /// <summary>The project's name as you know it, not the hidden places Claude may work in.</summary>
    public static string Short(string? path, string home)
    {
        if (string.IsNullOrWhiteSpace(path)) return "No folder";
        var folder = Tidy(path!);
        if (Find(folder, @"\Claude\scratch-workspaces\") >= 0) return "No folder";
        var worktree = Find(folder + @"\", @"\.claude\worktrees\");
        if (worktree >= 0) folder = folder.Substring(0, worktree);
        if (string.Equals(folder, Tidy(home), StringComparison.OrdinalIgnoreCase)) return "Home folder";
        var name = Last(folder);
        return name == "" ? "No folder" : name; // a whole drive keeps its letter, such as "D:"
    }

    /// <summary>The last part of a path, whichever way its slashes lean.</summary>
    public static string Last(string path)
    {
        var tidy = Tidy(path);
        return tidy.Substring(tidy.LastIndexOf('\\') + 1);
    }

    private static string Tidy(string path)
    {
        var tidy = path.Trim().Replace('/', '\\');
        if (tidy.StartsWith(@"\\?\", StringComparison.Ordinal)) tidy = tidy.Substring(4); // the long way to write a path
        return tidy.TrimEnd('\\');
    }

    private static int Find(string path, string part) => path.IndexOf(part, StringComparison.OrdinalIgnoreCase);
}
