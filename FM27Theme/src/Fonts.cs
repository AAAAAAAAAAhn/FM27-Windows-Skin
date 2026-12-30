using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FM27Browser
{
    // The fonts to choose from: those of Windows that have Korean letters, and every file the player has added. Of each file only the tables with its names are read.
    public static class Fonts
    {
        public class Face { public string Path; public int Index, Weight; public bool Slanted, Korean; public string Key, Title; }
        public class Family { public string Title; public Face Plain, Bold; public bool Added; public string Text => Title.Replace('|', ' ') + "|" + Plain.Path + "|" + Plain.Index + "|" + Bold.Path + "|" + Bold.Index; }

        // Beside the resource skins when one of them is on, like the wallpapers (Taste.Pictures).
        static readonly string beside = Path.Combine(Taste.Beside, "fonts"), inside = Path.Combine(BepInEx.Paths.BepInExRootPath, "FM27Browser", "Fonts"); public static string Folder => Aside.Based ? beside : inside;
        static volatile List<Family> all; static bool busy, more; static readonly object door = new object();
        public static List<Family> All => all; public static int Turn { get; private set; }

        // The files are read beside the game; the list is there a moment later.
        public static void Look(bool again = false)
        {
            lock (door) { if (busy) { more |= again; return; } if (all != null && !again) return; busy = true; }
            Task.Run(() => { while (true) { try { all = Scan(); } catch { all = new List<Family>(); } lock (door) { if (more) { more = false; continue; } busy = false; } Turn++; return; } });
        }

        static List<Family> Scan()
        {
            string mine = Folder; var faces = new List<(Face F, bool Added)>(); string own = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            foreach (var (dir, added) in new[] { (mine, true), (Path.Combine(own, @"Microsoft\Windows\Fonts"), false), (Environment.GetFolderPath(Environment.SpecialFolder.Fonts), false) })
                if (Directory.Exists(dir)) foreach (string f in Directory.GetFiles(dir)) foreach (var x in Read(f)) if (added || x.Korean) faces.Add((x, added));
            // The font in use stays in the list when it lies in the folder of the other set-up.
            foreach (string f in Core.FontChoice.Value.Split('|').Where(x => x != "" && Path.GetDirectoryName(x) is string d && !d.Equals(mine, StringComparison.OrdinalIgnoreCase) && (d.Equals(beside, StringComparison.OrdinalIgnoreCase) || d.Equals(inside, StringComparison.OrdinalIgnoreCase)) && File.Exists(x)).Distinct().ToList()) foreach (var x in Read(f)) faces.Add((x, true));
            var l = new List<Family>();
            foreach (var g in faces.GroupBy(x => (x.F.Key, x.Added)))
            {
                var up = g.Where(x => !x.F.Slanted).Select(x => x.F).ToList(); if (up.Count == 0) up = g.Select(x => x.F).ToList();
                var plain = up.OrderBy(x => Math.Abs(x.Weight - 450)).First(); var bold = up.OrderBy(x => Math.Abs(x.Weight - 700)).First(); if (bold.Weight < plain.Weight) bold = plain;
                if (g.Key.Added || !l.Exists(x => x.Title == plain.Title)) l.Add(new Family { Title = plain.Title, Plain = plain, Bold = bold, Added = g.Key.Added });
            }
            return l.OrderBy(x => !x.Added).ThenBy(x => x.Title[0] < 0xAC00).ThenBy(x => x.Title, StringComparer.CurrentCulture).ToList();
        }

        // ---- one file
        static int U16(byte[] b, int i) => b[i] << 8 | b[i + 1]; static uint U32(byte[] b, int i) => (uint)(b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]);
        static byte[] Part(FileStream s, long at, int n) { var b = new byte[n]; s.Position = at; int k = 0; while (k < n) { int r = s.Read(b, k, n - k); if (r <= 0) throw new EndOfStreamException(); k += r; } return b; }
        public static List<Face> Read(string path)
        {
            var l = new List<Face>(); string e = Path.GetExtension(path).ToLowerInvariant(); if (e != ".ttf" && e != ".otf" && e != ".ttc") return l;
            try
            {
                using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var h = Part(s, 0, 12); var at = new List<long>();
                    if (U32(h, 0) == 0x74746366) { int n = (int)Math.Min(U32(h, 8), 32); var o = Part(s, 12, n * 4); for (int i = 0; i < n; i++) at.Add(U32(o, i * 4)); } else at.Add(0);
                    for (int i = 0; i < at.Count; i++) { var f = One(s, at[i]); if (f != null) { f.Path = path; f.Index = i; l.Add(f); } }
                }
            }
            catch { }
            return l;
        }
        static Face One(FileStream s, long at)
        {
            int n = U16(Part(s, at, 12), 4); if (n < 1 || n > 100) return null; var d = Part(s, at + 12, n * 16); var t = new Dictionary<string, (long At, int N)>();
            for (int i = 0; i < n; i++) t[Encoding.ASCII.GetString(d, i * 16, 4)] = (U32(d, i * 16 + 8), (int)U32(d, i * 16 + 12));
            if (!t.TryGetValue("name", out var nt) || !t.TryGetValue("cmap", out var ct) || nt.N > 4000000 || ct.N > 8000000) return null;
            // The name of the whole family (16) before that of the four usual cuts (1), and the Korean one before the English one.
            var b = Part(s, nt.At, nt.N); int count = U16(b, 2), text = U16(b, 4); string title = null, key = null; int bestTitle = 0, bestKey = 0;
            for (int i = 0; i < count; i++)
            {
                int r = 6 + i * 12, platform = U16(b, r), lang = U16(b, r + 4), id = U16(b, r + 6), len = U16(b, r + 8), from = text + U16(b, r + 10); if (platform != 3 || id != 1 && id != 16 || from + len > b.Length) continue;
                int one = (id == 16 ? 10 : 0) + (lang == 0x412 ? 3 : lang == 0x409 ? 2 : 1), other = (id == 16 ? 10 : 0) + (lang == 0x409 ? 3 : lang == 0x412 ? 2 : 1); string v = Encoding.BigEndianUnicode.GetString(b, from, len).Trim('\0', ' ');
                if (v == "") continue; if (one > bestTitle) { bestTitle = one; title = v; } if (other > bestKey) { bestKey = other; key = v; }
            }
            if (title == null) return null; int weight = 400; bool slanted = false; if (t.TryGetValue("OS/2", out var o) && o.N >= 64) { var q = Part(s, o.At, 64); weight = U16(q, 4); slanted = (U16(q, 62) & 1) != 0; }
            var c = Part(s, ct.At, ct.N); return new Face { Title = title, Key = key, Weight = weight, Slanted = slanted, Korean = Knows(c, 0xAC00) && Knows(c, 0xD55C) && Knows(c, 'A') };
        }
        static bool Knows(byte[] c, int letter)
        {
            int n = U16(c, 2);
            for (int i = 0; i < n; i++)
            {
                int p = U16(c, 4 + i * 8), kind = U16(c, 6 + i * 8), at = (int)U32(c, 8 + i * 8); if (!(p == 0 || p == 3 && (kind == 1 || kind == 10)) || at + 16 > c.Length) continue; int format = U16(c, at);
                if (format == 4) { int segs = U16(c, at + 6) / 2; for (int k = 0; k < segs; k++) if (U16(c, at + 14 + k * 2) >= letter) { if (U16(c, at + 16 + segs * 2 + k * 2) <= letter) return true; break; } }
                else if (format == 12) { long g = U32(c, at + 12); for (int k = 0; k < g; k++) if (U32(c, at + 20 + k * 12) >= letter) { if (U32(c, at + 16 + k * 12) <= letter) return true; break; } }
            }
            return false;
        }
    }
}
