using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace BusyBees;

/// <summary>Reads JSON that may be broken, half-written or have parts we don't know.</summary>
static class Json
{
    /// <summary>null when it isn't a whole JSON object.</summary>
    public static Dictionary<string, object>? Parse(string text)
    {
        try
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(text) as Dictionary<string, object>;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException or OverflowException)
        {
            return null;
        }
    }

    public static Dictionary<string, object>? ReadFile(string file)
    {
        try
        {
            // Claude may be writing, renaming or removing the file at this moment. Never stand in its way.
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return Parse(reader.ReadToEnd());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static object? Get(this Dictionary<string, object> json, string key) => json.TryGetValue(key, out var value) ? value : null;
    public static string? Text(this Dictionary<string, object> json, string key) => json.Get(key) as string;
    public static bool IsTrue(this Dictionary<string, object> json, string key) => json.Get(key) is true;

    public static double? Number(this Dictionary<string, object> json, string key) => json.Get(key) switch
    {
        int number => number,
        long number => number,
        decimal number => (double)number,
        double number => number,
        _ => null,
    };
}
