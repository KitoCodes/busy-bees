using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BusyBees;

/// <summary>Reads the end of a chat file. Only used in detailed mode, and nothing read here is ever saved or sent.</summary>
sealed class ChatPeekReader
{
    /// <summary>Chat files grow to many megabytes. The newest steps are always at the end.</summary>
    public long TailSize = 512 * 1024;
    /// <summary>How far back to look for your question when a long turn has pushed it out of the tail.</summary>
    public long Furthest = 8 * 1024 * 1024;

    /// <param name="Size">How big the file was.</param>
    /// <param name="End">Where the last finished line ended.</param>
    private sealed record Known(long Size, long End, ChatPeek Peek);
    private readonly Dictionary<string, Known> known = new();

    public ChatPeek? Read(string file)
    {
        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var size = stream.Length;
            if (known.TryGetValue(file, out var last) && size >= last.Size && size - last.End <= TailSize)
            {
                // Only the new lines. What was found earlier still holds.
                if (size > last.Size) known[file] = Read(stream, last.End, last.Peek);
            }
            else
            {
                for (var length = TailSize; ; length *= 4)
                {
                    known[file] = Read(stream, Math.Max(0, size - length), ChatPeek.Empty);
                    if (known[file].Peek.Asked != null || length >= size || length * 4 > Furthest) break;
                }
            }
            return known[file].Peek;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static Known Read(FileStream stream, long start, ChatPeek peek)
    {
        stream.Position = start;
        using var data = new MemoryStream();
        stream.CopyTo(data);
        var bytes = data.GetBuffer();
        // The last line may still be being written, so leave it for next time.
        var finished = Array.LastIndexOf(bytes, (byte)'\n', Math.Max(0, (int)data.Length - 1), (int)data.Length) + 1;
        var lines = Encoding.UTF8.GetString(bytes, 0, finished).Split('\n').Where(line => line != "");
        return new Known(start + data.Length, start + finished, peek.Add(lines));
    }

    public void ForgetExcept(ICollection<string> files)
    {
        foreach (var file in known.Keys.Where(file => !files.Contains(file)).ToList()) known.Remove(file);
    }
}
