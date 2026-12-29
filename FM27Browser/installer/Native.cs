using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

// Puts the changed screens into the game, or the game's own ones back: FM27Native\install.py. What was there is kept in FMWindowsBackup\<build of the game>, and the change is
// always made on that copy, so it can be repeated. The copies are never deleted. Both programs read each other's notes.
class Native
{
    const string Data = @"fm_Data\StreamingAssets\aa";
    readonly string root, build, catalog; string Keep { get { return Path.Combine(root, build); } }
    Native(string game) { root = Path.Combine(game, "FMWindowsBackup"); catalog = Path.Combine(game, Data, "catalog.bin"); this.game = game; build = Build(game); }
    readonly string game;
    string Live(string k) { return Path.Combine(game, Data, "StandaloneWindows64", Screens.FileOf(k)); }
    string Kept(string k) { return Path.Combine(Keep, k == "catalog" ? "catalog.bin" : Screens.FileOf(k)); }
    // The number Steam gives this state of the game; without Steam, what tells one program file from another.
    static string Build(string game)
    {
        string apps = Path.GetFullPath(Path.Combine(game, @"..\..")), name = Path.GetFileName(Path.GetFullPath(game).TrimEnd('\\'));
        try { foreach (string f in Directory.GetFiles(apps, "appmanifest_*.acf")) { string t = File.ReadAllText(f); if (!t.Contains("\"" + name + "\"")) continue; var m = Regex.Match(t, "\"buildid\"\\s+\"(\\d+)\""); if (m.Success) return m.Groups[1].Value; } } catch (IOException) { } catch (UnauthorizedAccessException) { }
        using (var s = File.OpenRead(Path.Combine(game, "GameAssembly.dll"))) { var h = new byte[4096]; s.Read(h, 0, h.Length); return "file-" + s.Length.ToString("x") + "-" + BitConverter.ToUInt32(h, BitConverter.ToInt32(h, 60) + 8).ToString("x"); }
    }
    static string Seal(string p) { using (var h = SHA256.Create()) using (var s = File.OpenRead(p)) return string.Concat(h.ComputeHash(s).Select(b => b.ToString("x2"))); }
    static Dictionary<string, string> Note(string folder)
    {
        var d = new Dictionary<string, string>(); string p = Path.Combine(folder, "installed.json"); if (File.Exists(p)) foreach (Match m in Regex.Matches(File.ReadAllText(p), "\"(\\w+)\"\\s*:\\s*\"([0-9a-f]{64})\"")) d[m.Groups[1].Value] = m.Groups[2].Value; return d;
    }
    static bool Ours(string k, Bundle b)
    {
        if (k == "tiles") return Screens.Stands(b);
        var names = new[] { "PlayerReportFootednessBlock", "PlayerNameButton", "PlayerConditionIconCell", "EmbeddedDataStyleSheet" };
        return b.Objects.Where(o => names.Contains(b.Name(o))).Any(o => k == "letters" ? B.Has(b.Get(o), "</color>") : B.Has(b.Get(o), "FMWNumber") || B.Has(b.Get(o), "FMWFace"));
    }
    // Copied beside the old file first, then put in its place in one step.
    static void Swap(string from, string to) { string t = to + ".fmw"; try { File.Copy(from, t, true); if (Seal(t) != Seal(from)) throw new IOException("복사한 파일이 원본과 다릅니다."); File.Replace(t, to, null); } finally { if (File.Exists(t)) File.Delete(t); } }

    public static bool Can(string game) { return File.Exists(Path.Combine(game, Data, "catalog.bin")); }
    // Quick answers for the window, by the notes: is anything of ours in the game, and is all of it?
    static bool Look(string game, bool every)
    {
        try
        {
            string r = Path.Combine(game, "FMWindowsBackup"); if (!Directory.Exists(r)) return false; var notes = Directory.GetDirectories(r).Select(Note).ToList(); if (!notes.Any(n => n.Count > 0)) return false;
            Func<string, bool> mine = k => { string p = Path.Combine(game, Data, "StandaloneWindows64", Screens.FileOf(k)); if (!File.Exists(p)) return false; string s = Seal(p); return notes.Any(n => n.ContainsKey(k) && n[k] == s); };
            return every ? Screens.Work.All(mine) : Screens.Work.Any(mine);
        }
        catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
    public static bool Present(string game) { return Look(game, false); }
    public static bool Whole(string game) { return Look(game, true); }

    // An update of the game may leave a file of ours where it was: its copy is then among those of an earlier build.
    void Carry(string k)
    {
        if (File.Exists(Kept(k))) return; string now = Seal(Live(k));
        foreach (string d in Directory.GetDirectories(root)) { string h, p = Path.Combine(d, Screens.FileOf(k)); if (Note(d).TryGetValue(k, out h) && h == now && File.Exists(p)) { File.Copy(p, Kept(k)); return; } }
        throw new Bad("고치기 전 파일의 사본이 없습니다. Steam에서 게임 파일 무결성 검사를 한 뒤 다시 설치해 주세요.");
    }
    public static void Install(string game)
    {
        var n = new Native(game); Directory.CreateDirectory(n.Keep); string temp = Path.Combine(Path.GetTempPath(), "fmw-" + Guid.NewGuid().ToString("N"));
        // Anything that is not ours is the state to go back to: the game's own file, or one with another mod's changes.
        foreach (string k in Screens.Work) if (Ours(k, new Bundle(n.Live(k)))) n.Carry(k); else File.Copy(n.Live(k), n.Kept(k), true);
        if (!File.Exists(n.Kept("catalog"))) File.Copy(n.catalog, n.Kept("catalog"));
        try
        {
            Directory.CreateDirectory(temp); Screens.Build(n.Keep, temp); var table = File.ReadAllBytes(n.catalog); bool changed = false;
            foreach (string k in Screens.Work)  // the game compares each file with a number in its catalog; 0 means it does not compare
            {
                var c = B.I32((int)B.Crc(new Bundle(n.Kept(k)).D)); int times = B.Count(table, c); if (times > 1) throw new Bad("catalog: " + k + " " + times); if (times == 1) { Array.Clear(table, B.Find(table, c), 4); changed = true; }
            }
            string list = Path.Combine(temp, "catalog.bin"), before = Path.Combine(temp, "catalog.before"); File.WriteAllBytes(list, table); File.Copy(n.catalog, before);
            foreach (string k in Screens.Work) File.Copy(n.Live(k), Path.Combine(temp, k + ".before"));
            try { if (changed) Swap(list, n.catalog); foreach (string k in Screens.Work) Swap(Path.Combine(temp, Screens.FileOf(k)), n.Live(k)); }
            catch { foreach (string k in Screens.Work) try { Swap(Path.Combine(temp, k + ".before"), n.Live(k)); } catch { } if (changed) try { Swap(before, n.catalog); } catch { } throw; }
            File.WriteAllText(Path.Combine(n.Keep, "installed.json"), "{\n" + string.Join(",\n", Screens.Work.Select(k => " \"" + k + "\": \"" + Seal(n.Live(k)) + "\"")) + ",\n \"catalog\": \"" + Seal(n.catalog) + "\"\n}");
        }
        finally { try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { } }
    }
    public static void Restore(string game)
    {
        var n = new Native(game); Directory.CreateDirectory(n.Keep); var mine = Screens.Work.Where(k => Ours(k, new Bundle(n.Live(k)))).ToList(); foreach (string k in mine) n.Carry(k);
        foreach (string k in mine) Swap(n.Kept(k), n.Live(k));
        string h; var note = Note(n.Keep); if (note.TryGetValue("catalog", out h) && h == Seal(n.catalog) && File.Exists(n.Kept("catalog"))) Swap(n.Kept("catalog"), n.catalog);
        foreach (string d in Directory.GetDirectories(n.root)) File.Delete(Path.Combine(d, "installed.json"));
    }
}
