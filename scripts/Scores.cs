using Godot;
using System.Collections.Generic;

/// <summary>Local top-5 high scores, stored in user://highscores.json.</summary>
public static class Scores
{
    private const string Path = "user://highscores.json";
    public const int MaxEntries = 5;

    public static List<int> Load()
    {
        var list = new List<int>();
        if (!FileAccess.FileExists(Path)) return list;
        using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
        if (f == null) return list;
        var parsed = Json.ParseString(f.GetAsText());
        if (parsed.VariantType == Variant.Type.Array)
        {
            foreach (var v in (Godot.Collections.Array)parsed)
                list.Add((int)v);
        }
        list.Sort((a, b) => b.CompareTo(a));
        if (list.Count > MaxEntries) list = list.GetRange(0, MaxEntries);
        return list;
    }

    public static void Save(List<int> scores)
    {
        var arr = new Godot.Collections.Array();
        foreach (int s in scores) arr.Add(s);
        using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
        f?.StoreString(Json.Stringify(arr));
    }

    /// <summary>Adds a score, keeps the top 5. Returns the rank (0-based) or -1 if it did not make the board.</summary>
    public static int Add(int score)
    {
        var list = Load();
        list.Add(score);
        list.Sort((a, b) => b.CompareTo(a));
        int rank = list.IndexOf(score);
        if (list.Count > MaxEntries) list = list.GetRange(0, MaxEntries);
        Save(list);
        return rank < MaxEntries ? rank : -1;
    }

    public static int Best()
    {
        var l = Load();
        return l.Count > 0 ? l[0] : 0;
    }
}
