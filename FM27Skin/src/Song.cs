using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace FM27Browser
{
    // What plays on this computer (Windows' own list of players: Spotify, a browser, Melon and so on), and pause, next and back for it.
    // Windows is asked on a thread of its own, so the game never waits. Only while somebody wants to know.
    public static class Song
    {
        public static volatile string Title = "", Artist = ""; public static volatile bool Playing, Known; public static volatile string Trouble = "";
        static Thread hand; static volatile int press; static long last;
        [DllImport("combase.dll")] static extern int RoInitialize(int kind);
        [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int n, out IntPtr h);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
        [DllImport("combase.dll")] static extern IntPtr WindowsGetStringRawBuffer(IntPtr h, out int n);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr name, ref Guid iid, out IntPtr f);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Out(IntPtr me, out IntPtr x);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int OutInt(IntPtr me, out int x);

        // Called again and again by the bar while it shows the song.
        public static void Want() { Interlocked.Exchange(ref last, Environment.TickCount64); if (hand != null) return; hand = new Thread(Run) { IsBackground = true, Name = "FM Windows song" }; hand.Start(); }
        public static void Toggle() => press = 20; public static void Next() => press = 16; public static void Back() => press = 17;

        static void Run()
        {
            IntPtr manager = IntPtr.Zero; try
            {
                RoInitialize(1); const string name = "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager"; WindowsCreateString(name, name.Length, out var h); var iid = new Guid("2050C4EE-11A0-57DE-AED7-C97C70338245"); int r = RoGetActivationFactory(h, ref iid, out var factory); WindowsDeleteString(h); if (r < 0) { Trouble = "factory " + r.ToString("x"); return; }
                Get(factory, 6, out var op); Marshal.Release(factory); manager = Done(op); if (manager == IntPtr.Zero) { Trouble = "no manager"; return; } int wait = 0;
                while (Environment.TickCount64 - Interlocked.Read(ref last) < 5000)
                {
                    int p = press; if (p != 0 || wait <= 0) { press = 0; Look(manager, p); wait = p != 0 ? 4 : 10; } wait--; Thread.Sleep(150);
                }
            }
            catch (Exception e) { Trouble = e.Message; }
            finally { if (manager != IntPtr.Zero) Marshal.Release(manager); Known = false; hand = null; }
        }
        static void Look(IntPtr manager, int press)
        {
            if (Get(manager, 6, out var now) < 0 || now == IntPtr.Zero) { Known = false; Title = Artist = ""; return; }
            try
            {
                if (press != 0 && Get(now, press, out var did) >= 0 && did != IntPtr.Zero) Marshal.Release(did);
                if (Get(now, 9, out var info) >= 0 && info != IntPtr.Zero) { Call<OutInt>(info, 7)(info, out int state); Playing = state == 4; Marshal.Release(info); }
                if (Get(now, 7, out var op) >= 0) { var m = Done(op); if (m != IntPtr.Zero) { Title = Text(m, 6); Artist = Text(m, 9); Known = Title != ""; Marshal.Release(m); } }
            }
            finally { Marshal.Release(now); }
        }
        static T Call<T>(IntPtr o, int slot) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), slot * IntPtr.Size));
        static int Get(IntPtr o, int slot, out IntPtr x) => Call<Out>(o, slot)(o, out x);
        static string Text(IntPtr o, int slot) { if (Get(o, slot, out var h) < 0 || h == IntPtr.Zero) return ""; var p = WindowsGetStringRawBuffer(h, out int n); string s = Marshal.PtrToStringUni(p, n); WindowsDeleteString(h); return s; }
        // Waits for something Windows is still working on, two seconds at the most, and lets go of the errand.
        static IntPtr Done(IntPtr op)
        {
            if (op == IntPtr.Zero) return IntPtr.Zero; try
            {
                var iid = new Guid("00000036-0000-0000-C000-000000000046"); if (Marshal.QueryInterface(op, ref iid, out var info) < 0) return IntPtr.Zero; int state = 0; for (int i = 0; i < 100; i++) { Call<OutInt>(info, 7)(info, out state); if (state != 0) break; Thread.Sleep(20); } Marshal.Release(info);
                return state == 1 && Get(op, 8, out var x) >= 0 ? x : IntPtr.Zero;
            }
            finally { Marshal.Release(op); }
        }
    }
}
