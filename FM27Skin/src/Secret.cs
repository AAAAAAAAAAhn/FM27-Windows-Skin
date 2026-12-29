using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace FM27Browser
{
    // Ability and the attributes the game keeps to itself, for careers in which the game does not tell them (its editor was not allowed when the career was made). The game holds them in memory
    // all the same. They are looked up there, reading only, on a thread of its own and only when somebody opens the tab. Nothing is known by address: the kind of object is found by its name in
    // the game's own list of types, and unless nearly all players found look like players, nothing is shown.
    public static unsafe class Secret
    {
        public sealed class Values { public int Now, Most; public readonly Dictionary<string, int> Of = new Dictionary<string, int>(); }
        [StructLayout(LayoutKind.Sequential)] struct Region { public ulong Base, Alloc; public uint AllocProtect, Partition; public ulong Size; public uint State, Protect, Type, Pad; }
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, ulong at, byte* to, UIntPtr n, out UIntPtr got);
        [DllImport("kernel32.dll")] static extern UIntPtr VirtualQuery(ulong at, out Region r, UIntPtr n);

        // Where things lie, counted from the part of a player the type name leads to.
        const int Id = 0x10, Id2 = 0x0C, Ability = -0x24, Marks = -0x129, Mind = 0x70, First = -0x140, Room = 0x1C0;
        static readonly (string Name, int At)[] Fields = { ("Dirtiness", 41), ("Consistency", 44), ("ImportantMatches", 47), ("InjuryProneness", 48), ("Versatility", 49) };
        static readonly string[] Minds = { "AttributeAdaptability", "AttributeAmbition", "AttributeLoyalty", "AttributePressure", "AttributeProfessionalism", "AttributeSportsmanship", "AttributeTemperament", "AttributeControversy" };

        static volatile Dictionary<uint, ulong> players; static volatile bool busy; static bool broken; static ulong table; static float again; static int career = -1;
        public static bool Busy => busy;
        public static bool Always;   // for testing: as if the game told nothing
        public static string Said { get; private set; } = "not used";

        // Null while nothing is known (yet); ask again.
        public static Values Get(uint id, float now)
        {
            if (Tabs.Resets != career) { career = Tabs.Resets; players = null; again = 0f; }   // another career has its players elsewhere
            if (broken || id == 0) return null; var all = players;
            if (all != null && all.TryGetValue(id, out ulong at)) { var v = Read(at, id); if (v != null) return v; }
            if (!busy && now > again) { busy = true; again = now + 20f; Task.Run(() => { try { Find(); } catch (Exception e) { Said = e.Message; broken = true; } finally { busy = false; } }); }
            return null;
        }
        static bool Copy(ulong at, byte* to, int n) => ReadProcessMemory(GetCurrentProcess(), at, to, (UIntPtr)(uint)n, out var got) && (uint)got == (uint)n;
        static Values Read(ulong at, uint id)
        {
            byte* all = stackalloc byte[Room]; if (!Copy((ulong)((long)at + First), all, Room)) return null; byte* p = all - First; if (*(ulong*)p != table || *(uint*)(p + Id) != id || !Fair(p)) return null;
            var v = new Values { Now = *(short*)(p + Ability), Most = *(short*)(p + Ability + 2) }; foreach (var f in Fields) v.Of[f.Name] = Math.Max(1, (p[Marks + f.At] + 2) / 5); for (int i = 0; i < 8; i++) v.Of[Minds[i]] = p[Mind + i]; return v;
        }
        static bool Fair(byte* p)
        {
            int a = *(short*)(p + Ability), b = *(short*)(p + Ability + 2); if (a < 1 || a > b || b > 200) return false;
            for (int i = 0; i < 8; i++) if (p[Mind + i] < 1 || p[Mind + i] > 20) return false; for (int i = 0; i < 54; i++) if (p[Marks + i] < 1 || p[Marks + i] > 100) return false; return true;
        }

        static void Find()
        {
            var w = Stopwatch.StartNew(); if (table == 0) table = Table(); if (table == 0) { Said = "type not found"; broken = true; return; }
            var found = new Dictionary<uint, ulong>(); int odd = 0; const int Step = 1 << 22; var buffer = new byte[Step]; byte* one = stackalloc byte[Room];
            fixed (byte* b = buffer)
                for (ulong at = 0; VirtualQuery(at, out var r, (UIntPtr)(uint)sizeof(Region)) != UIntPtr.Zero && r.Base + r.Size > at; at = r.Base + r.Size)
                {
                    if (r.State != 0x1000 || r.Type != 0x20000 || r.Protect != 4) continue;   // its own memory, in use, for reading and writing
                    for (ulong o = 0; o < r.Size; o += Step)
                    {
                        int n = (int)Math.Min(Step, r.Size - o) & ~7; if (!Copy(r.Base + o, b, n)) continue; var words = new ReadOnlySpan<ulong>(b, n / 8);
                        for (int i = 0; ;)
                        {
                            int k = words.Slice(i).IndexOf(table); if (k < 0) break; i += k; ulong p = r.Base + o + (ulong)i * 8; if (++i >= words.Length) i = words.Length;
                            if (!Copy((ulong)((long)p + First), one, Room)) continue; byte* q = one - First; uint id = *(uint*)(q + Id); if (id == 0 || id != *(uint*)(q + Id2)) continue; if (Fair(q)) found[id] = p; else odd++;
                        }
                    }
                }
            Said = found.Count + " players, " + odd + " unlike one, " + w.ElapsedMilliseconds + " ms"; if (found.Count < 500 || odd > found.Count / 5) { Said += ": not used"; broken = found.Count > 0; return; } players = found;
        }

        // The game names its types for itself (RTTI): name -> description -> what stands before the table of functions -> the table every such object begins with.
        static ulong Table()
        {
            ProcessModule m = null; foreach (ProcessModule x in Process.GetCurrentProcess().Modules) if (x.ModuleName.Equals("game_plugin.dll", StringComparison.OrdinalIgnoreCase)) m = x; if (m == null) return 0;
            ulong home = (ulong)m.BaseAddress; int size = m.ModuleMemorySize; ulong name = 0; foreach (ulong x in Seek(home, size, Encoding.ASCII.GetBytes(".?AVACTUAL_PLAYER@db@@\0"), 8)) name = x; if (name == 0) return 0;
            uint kind = (uint)(name - 0x10 - home), best = uint.MaxValue; ulong head = 0; uint* c = stackalloc uint[6];
            foreach (ulong x in Seek(home, size, BitConverter.GetBytes(kind), 4)) if (Copy(x - 0xC, (byte*)c, 24) && c[0] == 1 && c[5] == (uint)(x - 0xC - home) && c[1] >= 0x100 && c[1] < best) { best = c[1]; head = x - 0xC; }
            if (head == 0) return 0; foreach (ulong x in Seek(home, size, BitConverter.GetBytes(head), 8)) return x + 8; return 0;
        }
        static List<ulong> Seek(ulong from, long size, byte[] what, int even)
        {
            var l = new List<ulong>(); const int Step = 1 << 22; var buffer = new byte[Step + 64]; fixed (byte* b = buffer)
                for (ulong at = from; at < from + (ulong)size;)
                {
                    if (VirtualQuery(at, out var r, (UIntPtr)(uint)sizeof(Region)) == UIntPtr.Zero) break; ulong end = Math.Min(r.Base + r.Size, from + (ulong)size); if (r.State != 0x1000 || (r.Protect & 0x101) != 0) { at = end; continue; }
                    for (; at < end; at += Step) { int n = (int)Math.Min((ulong)(Step + what.Length - 1), end - at); if (!Copy(at, b, n)) continue; var s = new ReadOnlySpan<byte>(b, n); for (int i = 0; ;) { int k = s.Slice(i).IndexOf(what); if (k < 0) break; i += k; if ((at + (ulong)i) % (ulong)even == 0 && !l.Contains(at + (ulong)i)) l.Add(at + (ulong)i); i++; } }
                    at = end;
                }
            return l;
        }
    }
}
