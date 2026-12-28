using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// The game's screen files, read and written without any other program. The same as FM27Native\bundle.py, where the format is explained; both make the same files byte for byte.
// Values: byte[] as they are, string for texts (one letter for each byte, so nothing is lost), List<object> for lists, Fields for groups of named values, List<Ref> for the references.
class KV { public string N; public object V; public KV(string n, object v) { N = n; V = v; } }
class Fields : List<KV>
{
    public object this[string n] { get { foreach (var k in this) if (k.N == n) return k.V; throw new Bad("no field " + n); } set { foreach (var k in this) if (k.N == n) { k.V = value; return; } throw new Bad("no field " + n); } }
    public Fields In(string n) { return (Fields)this[n]; }
    public List<object> List(string n) { return (List<object>)this[n]; }
    public static Fields Rid(long id) { return new Fields { new KV("rid", BitConverter.GetBytes(id)) }; }
    public long Id { get { return B.Num(this["rid"]); } }
}
class Ref { public long Id; public string[] K; public Fields V; }
class Bad : Exception { public Bad(string m) : base(m) { } }

static class B
{
    public static readonly Encoding Raw = Encoding.GetEncoding(28591);
    public static long Num(object o) { var b = (byte[])o; return b.Length == 8 ? BitConverter.ToInt64(b, 0) : b.Length == 4 ? BitConverter.ToInt32(b, 0) : (sbyte)b[0]; }
    public static byte[] I32(int n) { return BitConverter.GetBytes(n); }
    public static uint Big32(byte[] b, int p) { return (uint)(b[p] << 24 | b[p + 1] << 16 | b[p + 2] << 8 | b[p + 3]); }
    public static ulong Big64(byte[] b, int p) { return (ulong)Big32(b, p) << 32 | Big32(b, p + 4); }
    public static byte[] Big(uint v) { return new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; }
    public static byte[] Big(ulong v) { return Join(Big((uint)(v >> 32)), Big((uint)v)); }
    public static byte[] Join(params byte[][] a) { var o = new byte[a.Sum(x => x.Length)]; int p = 0; foreach (var x in a) { Buffer.BlockCopy(x, 0, o, p, x.Length); p += x.Length; } return o; }
    public static byte[] Cut(byte[] b, long at, long n) { var o = new byte[n]; Buffer.BlockCopy(b, (int)at, o, 0, (int)n); return o; }
    public static int Find(byte[] b, byte[] w, int from = 0)
    {
        for (int i = from; (i = Array.IndexOf(b, w[0], i)) >= 0 && i + w.Length <= b.Length; i++) { int k = 1; while (k < w.Length && b[i + k] == w[k]) k++; if (k == w.Length) return i; }
        return -1;
    }
    public static int Count(byte[] b, byte[] w) { int n = 0; for (int i = 0; (i = Find(b, w, i)) >= 0; i += w.Length) n++; return n; }
    public static bool Has(byte[] b, string w) { return Find(b, Raw.GetBytes(w)) >= 0; }
    public static bool Same(byte[] a, byte[] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
    public static object Copy(object o)
    {
        if (o == null || o is string) return o; if (o is byte[]) return ((byte[])o).Clone();
        if (o is Fields) { var f = new Fields(); foreach (var k in (Fields)o) f.Add(new KV(k.N, Copy(k.V))); return f; }
        if (o is List<object>) return ((List<object>)o).Select(Copy).ToList(); throw new Bad("copy");
    }
    static uint[] crc;
    public static uint Crc(byte[] b)
    {
        if (crc == null) { var t = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; t[i] = c; } crc = t; }
        uint r = 0xFFFFFFFF; foreach (byte x in b) r = crc[(r ^ x) & 255] ^ r >> 8; return ~r;
    }
    public static void Unpack(int kind, byte[] s, int i, int size, byte[] o, int at, int n)
    {
        if (kind == 0) { if (size != n) throw new Bad("size"); Buffer.BlockCopy(s, i, o, at, n); return; }
        if (kind != 2 && kind != 3) throw new Bad("packed in another way: " + kind);
        int end = i + size, p = at;
        while (i < end)
        {
            int t = s[i++], k = t >> 4, b; if (k == 15) do { b = s[i++]; k += b; } while (b == 255);
            Buffer.BlockCopy(s, i, o, p, k); i += k; p += k; if (i >= end) break;
            int d = s[i] | s[i + 1] << 8, m = t & 15; i += 2; if (m == 15) do { b = s[i++]; m += b; } while (b == 255);
            m += 4; if (d == 0 || d > p - at) throw new Bad("packed data"); for (; m > 0; m--, p++) o[p] = o[p - d];
        }
        if (p != at + n) throw new Bad("size");
    }
}

class Node { public int Level, Size; public string Type, Name; public bool Align; public List<Node> Kids = new List<Node>(); }
class Tree
{
    public const string Array = "~49", Text = "~840"; public Node Root;
    public Tree(byte[] raw, byte[] text, bool reference)
    {
        Func<uint, string> w = o => { if (o >> 31 != 0) return "~" + (o & 0x7fffffff); int e = System.Array.IndexOf(text, (byte)0, (int)o); return B.Raw.GetString(text, (int)o, e - (int)o); };
        var up = new List<Node>();
        for (int i = 0; i < raw.Length; i += 32)
        {
            var n = new Node { Level = raw[i + 2], Type = w(BitConverter.ToUInt32(raw, i + 4)), Name = w(BitConverter.ToUInt32(raw, i + 8)), Size = BitConverter.ToInt32(raw, i + 12), Align = (BitConverter.ToInt32(raw, i + 20) & 0x4000) != 0 };
            if (Root == null) Root = n; else { while (up[up.Count - 1].Level >= n.Level) up.RemoveAt(up.Count - 1); up[up.Count - 1].Kids.Add(n); }
            up.Add(n);
        }
        if (Root != null && reference) Root.Kids.RemoveAll(k => k.Type == "ManagedReferencesRegistry");
    }
}

class Obj { public long Id, At; public uint Size; public int Type, Entry; }
class Bundle
{
    public byte[] D; readonly byte[] raw; readonly uint ver, flags; readonly byte[] hash; readonly List<uint[]> blocks = new List<uint[]>(); readonly ulong nodeAt; readonly uint nodeFlags; readonly string nodeName; readonly long start;
    readonly long @base; public readonly List<Obj> Objects = new List<Obj>(); readonly List<Tree> trees = new List<Tree>(); public readonly Dictionary<string, Tree> Refs = new Dictionary<string, Tree>(); public readonly Dictionary<long, byte[]> New = new Dictionary<long, byte[]>();
    static int Zero(byte[] b, int p) { p = Array.IndexOf(b, (byte)0, p); if (p < 0) throw new Bad("end"); return p; }
    static int Up(int p, int n) { return p + n - 1 & ~(n - 1); }
    public Bundle(string path)
    {
        raw = File.ReadAllBytes(path); if (raw.Length < 64 || B.Raw.GetString(raw, 0, 8) != "UnityFS\0") throw new Bad("not a bundle");
        ver = B.Big32(raw, 8); int at = Sizes(); int ci = (int)B.Big32(raw, at + 8), ui = (int)B.Big32(raw, at + 12); flags = B.Big32(raw, at + 16); at += 20; if (ver >= 7) at = Up(at, 16);
        var info = new byte[ui]; if ((flags & 0x80) != 0) B.Unpack((int)flags & 63, raw, raw.Length - ci, ci, info, 0, ui); else { B.Unpack((int)flags & 63, raw, at, ci, info, 0, ui); at += ci; }
        if ((flags & 0x200) != 0) at = Up(at, 16); start = at; hash = B.Cut(info, 0, 16); int p = 16, n = (int)B.Big32(info, p); p += 4; long total = 0;
        for (int i = 0; i < n; i++, p += 10) { var b = new[] { B.Big32(info, p), B.Big32(info, p + 4), (uint)(info[p + 8] << 8 | info[p + 9]) }; blocks.Add(b); total += b[0]; }
        if (B.Big32(info, p) != 1) throw new Bad("more than one file in the bundle"); p += 4; nodeAt = B.Big64(info, p); nodeFlags = B.Big32(info, p + 16); p += 20; nodeName = B.Raw.GetString(info, p, Zero(info, p) - p);
        D = new byte[total]; int to = 0; foreach (var b in blocks) { B.Unpack((int)b[2] & 63, raw, at, (int)b[1], D, to, (int)b[0]); at += (int)b[1]; to += (int)b[0]; }

        var d = D; if (B.Big32(d, 8) != 22 || d[16] != 0) throw new Bad("another version of the format"); @base = (long)B.Big64(d, 32); p = Zero(d, 48) + 1 + 4; if (d[p] != 1) throw new Bad("no types"); p++;
        n = Int(ref p); for (int i = 0; i < n; i++) { string k; trees.Add(Type(ref p, false, out k)); }
        n = Int(ref p); for (int i = 0; i < n; i++) { p = Up(p, 4); Objects.Add(new Obj { Id = BitConverter.ToInt64(d, p), At = BitConverter.ToInt64(d, p + 8), Size = BitConverter.ToUInt32(d, p + 16), Type = BitConverter.ToInt32(d, p + 20), Entry = p }); p += 24; }
        n = Int(ref p); for (int i = 0; i < n; i++) p = Up(p + 4, 4) + 8;
        n = Int(ref p); for (int i = 0; i < n; i++) { p = Zero(d, p) + 21; p = Zero(d, p) + 1; }
        n = Int(ref p); for (int i = 0; i < n; i++) { string k; var t = Type(ref p, true, out k); Refs[k] = t; }
    }
    int Sizes() { int q = 12; for (int i = 0; i < 2; i++) q = Zero(raw, q) + 1; return q; }  // where the sizes stand in the head: behind the two names
    int Int(ref int p) { p += 4; return BitConverter.ToInt32(D, p - 4); }
    Tree Type(ref int p, bool reference, out string key)
    {
        int cid = BitConverter.ToInt32(D, p); short script = BitConverter.ToInt16(D, p + 5); p += 7; if (reference && script >= 0 || !reference && cid == 114) p += 16; p += 16;
        int n = Int(ref p), s = Int(ref p); var nodes = B.Cut(D, p, 32 * n); p += 32 * n; var text = B.Cut(D, p, s); p += s; key = null;
        if (reference) { var names = new string[3]; for (int i = 0; i < 3; i++) { int e = Zero(D, p); names[i] = B.Raw.GetString(D, p, e - p); p = e + 1; } key = string.Join("\0", names); }
        else { int k = Int(ref p); p += 4 * k; }
        return new Tree(nodes, text, reference);
    }
    public Fields Open(Obj o) { return new Reader(Get(o), Refs).All(trees[o.Type]); }
    public byte[] Pack(Obj o, Fields v) { return new Writer(Refs).All(trees[o.Type], v); }
    public void Close(Obj o, Fields v) { New[o.Id] = Pack(o, v); }
    public byte[] Get(Obj o) { byte[] b; return New.TryGetValue(o.Id, out b) ? b : B.Cut(D, @base + o.At, o.Size); }
    public string Name(Obj o)
    {
        byte[] b; int at = 0; long size; if (New.TryGetValue(o.Id, out b)) size = b.Length; else { b = D; at = (int)(@base + o.At); size = o.Size; }
        if (size <= 32) return ""; uint n = BitConverter.ToUInt32(b, at + 28); return n > 0 && n < 200 ? B.Raw.GetString(b, at + 32, (int)Math.Min(n, size - 32)) : "";
    }
    // Changed objects are put behind the others and only their entries are turned to them, so every block that was not touched stays as it was packed.
    public void Save(string path)
    {
        int old = D.Length; long len = old; foreach (var o in Objects) if (New.ContainsKey(o.Id)) len = (len + 15 & ~15L) + New[o.Id].Length;
        var d = new byte[len]; Buffer.BlockCopy(D, 0, d, 0, old); int e = old;
        foreach (var o in Objects) { byte[] b; if (!New.TryGetValue(o.Id, out b)) continue; e = Up(e, 16); Buffer.BlockCopy(b, 0, d, e, b.Length); Buffer.BlockCopy(BitConverter.GetBytes(e - @base), 0, d, o.Entry + 8, 8); Buffer.BlockCopy(B.I32(b.Length), 0, d, o.Entry + 16, 4); e += b.Length; }
        Buffer.BlockCopy(B.Big((ulong)len), 0, d, 24, 8);
        int q = Sizes(), top = q + 20; if (ver >= 7) top = Up(top, 16); bool front = (flags & 0x80) == 0;
        var body = new MemoryStream(); var now = new List<uint[]>(); int u = 0, c = (int)start;
        foreach (var b in blocks)
        {
            int n = (int)b[0]; bool same = true; for (int i = u; i < u + n && same; i++) same = d[i] == D[i];
            if (same) { body.Write(raw, c, (int)b[1]); now.Add(b); } else { body.Write(d, u, n); now.Add(new[] { b[0], b[0], b[2] & ~63u }); }
            u += n; c += (int)b[1];
        }
        for (; u < len; u += 131072) { int n = (int)Math.Min(131072, len - u); body.Write(d, u, n); now.Add(new[] { (uint)n, (uint)n, 0u }); }
        var info = new MemoryStream(); Action<byte[]> w = x => info.Write(x, 0, x.Length); w(hash); w(B.Big((uint)now.Count)); foreach (var b in now) { w(B.Big(b[0])); w(B.Big(b[1])); w(new[] { (byte)(b[2] >> 8), (byte)b[2] }); }
        w(B.Big(1u)); w(B.Big(nodeAt)); w(B.Big((ulong)len)); w(B.Big(nodeFlags)); w(B.Raw.GetBytes(nodeName)); info.WriteByte(0);
        int ui = (int)info.Length; if (front && (flags & 0x200) != 0) w(new byte[Up(top + ui, 16) - top - ui]); var head = B.Cut(raw, 0, front ? top : start);
        ulong all = (ulong)(head.Length + info.Length + body.Length); Buffer.BlockCopy(B.Join(B.Big(all), B.Big((uint)ui), B.Big((uint)ui), B.Big(flags & ~63u)), 0, head, q, 20);
        using (var f = File.Create(path)) { f.Write(head, 0, head.Length); if (front) { info.WriteTo(f); body.WriteTo(f); } else { body.WriteTo(f); info.WriteTo(f); } }
    }
}

class Reader
{
    readonly byte[] b; int p; readonly Dictionary<string, Tree> refs;
    public Reader(byte[] b, Dictionary<string, Tree> refs) { this.b = b; this.refs = refs; }
    public Fields All(Tree t) { var v = Group(t.Root); if (p != b.Length) throw new Bad("length"); return v; }
    Fields Group(Node n) { var f = new Fields(); foreach (var k in n.Kids) f.Add(new KV(k.Name, One(k))); return f; }
    int Int() { p += 4; return BitConverter.ToInt32(b, p - 4); }
    byte[] Take(int n) { p += n; return B.Cut(b, p - n, n); }
    void Fill() { p = p + 3 & ~3; }
    object One(Node n)
    {
        if (n.Type == "ManagedReferencesRegistry") return Registry(); object v;
        if (n.Kids.Count > 0 && n.Kids[0].Type == Tree.Array)
        {
            var a = n.Kids[0]; int c = Int(); var e = a.Kids[1];
            if (n.Type == Tree.Text) v = B.Raw.GetString(Take(c)); else if (e.Size == 1 && e.Kids.Count == 0) v = Take(c); else { var l = new List<object>(); for (int i = 0; i < c; i++) l.Add(One(e)); v = l; }
            if (n.Align || a.Align) Fill(); return v;
        }
        v = n.Kids.Count > 0 ? (object)Group(n) : Take(n.Size); if (n.Align) Fill(); return v;
    }
    string Word() { string s = B.Raw.GetString(Take(Int())); Fill(); return s; }
    List<Ref> Registry()
    {
        if (Int() != 2) throw new Bad("references"); int c = Int(); var l = new List<Ref>();
        for (int i = 0; i < c; i++) { var r = new Ref { Id = BitConverter.ToInt64(Take(8), 0) }; r.K = new[] { Word(), Word(), Word() }; if (r.K[0] != "") r.V = Group(refs[string.Join("\0", r.K)].Root); l.Add(r); }
        return l;
    }
}
class Writer
{
    readonly MemoryStream o = new MemoryStream(); readonly Dictionary<string, Tree> refs;
    public Writer(Dictionary<string, Tree> refs) { this.refs = refs; }
    public byte[] All(Tree t, Fields v) { Group(t.Root, v); return o.ToArray(); }
    void Put(byte[] x) { o.Write(x, 0, x.Length); }
    void Fill() { while (o.Length % 4 != 0) o.WriteByte(0); }
    void Group(Node n, Fields v) { if (n.Kids.Count != v.Count) throw new Bad("fields"); for (int i = 0; i < v.Count; i++) One(n.Kids[i], v[i].V); }
    void One(Node n, object v)
    {
        if (n.Type == "ManagedReferencesRegistry")
        {
            var l = (List<Ref>)v; Put(B.I32(2)); Put(B.I32(l.Count));
            foreach (var r in l) { Put(BitConverter.GetBytes(r.Id)); foreach (string w in r.K) { Put(B.I32(w.Length)); Put(B.Raw.GetBytes(w)); Fill(); } if (r.K[0] != "") Group(refs[string.Join("\0", r.K)].Root, r.V); }
            return;
        }
        if (n.Kids.Count > 0 && n.Kids[0].Type == Tree.Array)
        {
            var a = n.Kids[0]; var w = v is string ? B.Raw.GetBytes((string)v) : v as byte[];
            if (w != null) { Put(B.I32(w.Length)); Put(w); } else { var l = (List<object>)v; Put(B.I32(l.Count)); foreach (var x in l) One(a.Kids[1], x); }
            if (n.Align || a.Align) Fill(); return;
        }
        if (n.Kids.Count > 0) Group(n, (Fields)v); else Put((byte[])v); if (n.Align) Fill();
    }
}
