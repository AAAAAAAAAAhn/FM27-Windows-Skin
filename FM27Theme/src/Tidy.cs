using System;
using System.Diagnostics;
using System.Threading;
using UnityEngine;

namespace FM27Browser
{
    // All plugins share one memory of their own beside the game's. On a PC with much memory its cleaning starts very late: on the way into a match
    // several GB of things nobody uses any more pile up. When that gets large it is cleaned in the background; nothing in use is touched.
    public static class Tidy
    {
        const long MB = 1048576; static float next = 30f; static long low = long.MaxValue;  // what stays in use: the least seen since the last cleaning
        static volatile bool busy; public static int Times; public static string Last = "never";
        public static void Tick(bool on)
        {
            float now = Time.realtimeSinceStartup; if (!on || now < next || busy) return; next = now + 3f; long used = GC.GetTotalMemory(false) / MB;
            low = Math.Min(low, used); if (used < 1024 || used / 2 < low) return; Clean(used);
        }
        public static void Clean(long used)
        {
            busy = true; next = Time.realtimeSinceStartup + 20f;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { var w = Stopwatch.StartNew(); int n = GC.CollectionCount(2); GC.Collect(2, GCCollectionMode.Forced, false, false); for (int i = 0; i < 100 && GC.CollectionCount(2) == n; i++) Thread.Sleep(50); Thread.Sleep(200); long left = GC.GetTotalMemory(false) / MB; low = long.MaxValue; Times++; Last = used + " -> " + left + " MB in " + w.ElapsedMilliseconds + " ms, longest stop " + Longest(); }
                catch (Exception e) { Last = e.Message; } finally { busy = false; }
            });
        }
        static string Longest() { double m = 0; foreach (var p in GC.GetGCMemoryInfo(GCKind.Background).PauseDurations) m = Math.Max(m, p.TotalMilliseconds); return m.ToString("0.0") + " ms"; }
    }
}
