using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace BusyBees;

enum Theme { Honey, Mint, Sky, Lavender, Rose }
enum Appearance { Automatic, Light, Dark }

/// <summary>What you chose. Kept in one small file.</summary>
sealed class Settings
{
    public bool Detailed;
    public KeepResting KeepResting = KeepResting.Hour;
    public Theme Theme = Theme.Honey;
    public Appearance Appearance = Appearance.Automatic;
    public bool ShowsCount = true;
    public bool ShowsWindowAtStart = true;
    public bool WelcomeSeen;

    /// <summary>A missing or broken file, or a word we don't know, means the usual choice.</summary>
    public static Settings Load(string file)
    {
        var settings = new Settings();
        if (Json.ReadFile(file) is not { } json) return settings;
        bool Flag(string key, bool usual) => json.Get(key) is bool value ? value : usual;
        T Choice<T>(string key, T usual) where T : struct =>
            json.Text(key) is string word && Enum.TryParse<T>(word, out var value) && Enum.GetName(typeof(T), value) == word ? value : usual;
        settings.Detailed = Flag("detailed", false);
        settings.KeepResting = Choice("keepResting", settings.KeepResting);
        settings.Theme = Choice("theme", settings.Theme);
        settings.Appearance = Choice("appearance", settings.Appearance);
        settings.ShowsCount = Flag("showsCount", true);
        settings.ShowsWindowAtStart = Flag("showsWindowAtStart", true);
        settings.WelcomeSeen = Flag("welcomeSeen", false);
        return settings;
    }

    /// <summary>Writes a new file first and then swaps it in, so a power cut can't leave half a file.</summary>
    public bool Save(string file)
    {
        var json = new JavaScriptSerializer().Serialize(new Dictionary<string, object>
        {
            ["detailed"] = Detailed,
            ["keepResting"] = KeepResting.ToString(),
            ["theme"] = Theme.ToString(),
            ["appearance"] = Appearance.ToString(),
            ["showsCount"] = ShowsCount,
            ["showsWindowAtStart"] = ShowsWindowAtStart,
            ["welcomeSeen"] = WelcomeSeen,
        });
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var fresh = file + ".new";
            using (var stream = new FileStream(fresh, FileMode.Create, FileAccess.Write))
            {
                var bytes = Encoding.UTF8.GetBytes(json);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(file)) File.Replace(fresh, file, null); else File.Move(fresh, file);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
