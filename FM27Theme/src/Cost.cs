using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FM27Browser
{
    // How long each part of the plugin takes per frame. Only counts while the test mode is on and a measurement runs ("cost 1", then "cost").
    public static class Cost
    {
        class Sum { public double Total, Most; public int Over; public long Bytes; }
        static readonly Dictionary<string, Sum> sums = new Dictionary<string, Sum>(); static readonly List<float> frames = new List<float>(); static bool on; static int gc; static long made, mine, whole, began;
        static readonly double tick = 1000.0 / Stopwatch.Frequency;
        public static long Start { get { if (!on) return 0; mine = GC.GetAllocatedBytesForCurrentThread(); return Stopwatch.GetTimestamp(); } }
        public static long Lap(string name, long from)
        {
            if (!on || from == 0) return 0; long now = Stopwatch.GetTimestamp(); double ms = (now - from) * tick; if (!sums.TryGetValue(name, out var s)) sums[name] = s = new Sum(); s.Total += ms; if (ms > s.Most) s.Most = ms; if (ms > 2) s.Over++; long b = GC.GetAllocatedBytesForCurrentThread(); s.Bytes += b - mine; mine = b; return Stopwatch.GetTimestamp();
        }
        public static void Frame() { if (on) frames.Add(UnityEngine.Time.unscaledDeltaTime * 1000f); }
        public static string Run(string a)
        {
            if (a == "1") { sums.Clear(); frames.Clear(); on = true; whole = GC.GetTotalAllocatedBytes(); made = GC.GetAllocatedBytesForCurrentThread(); began = Stopwatch.GetTimestamp(); gc = GC.CollectionCount(0); return ""; }
            on = false; if (frames.Count == 0) return "nothing measured\n"; var f = new List<float>(frames); f.Sort(); double all = 0; foreach (var x in f) all += x; var b = new System.Text.StringBuilder(); string N(double d) => d.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            b.AppendLine("frames " + f.Count + " mean " + N(all / f.Count) + " median " + N(f[f.Count / 2]) + " p95 " + N(f[(int)(f.Count * 0.95)]) + " p99 " + N(f[(int)(f.Count * 0.99)]) + " max " + N(f[f.Count - 1]) + " ms; collections " + (GC.CollectionCount(0) - gc) + "; memory own " + GC.GetTotalMemory(false) / 1048576 + " MB");
            double sec = (Stopwatch.GetTimestamp() - began) * tick / 1000; b.AppendLine("garbage per second: all plugins " + N((GC.GetTotalAllocatedBytes() - whole) / 1048576.0 / sec) + " MB, of it on the game's own thread " + N((GC.GetAllocatedBytesForCurrentThread() - made) / 1048576.0 / sec) + " MB");
            var l = new List<KeyValuePair<string, Sum>>(sums); l.Sort((x, y) => y.Value.Total.CompareTo(x.Value.Total)); foreach (var s in l) b.AppendLine(s.Key.PadRight(12) + " mean " + N(s.Value.Total / f.Count) + " max " + N(s.Value.Most) + " over2ms " + s.Value.Over + " garbage KB/s " + N(s.Value.Bytes / 1024.0 / sec)); return b.ToString();
        }
    }
}
