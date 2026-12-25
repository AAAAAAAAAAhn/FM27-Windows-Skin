using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;

namespace FM27Browser
{
    // For development: names and numbers of constants the interop files leave out.
    public static unsafe class Probe
    {
        static SI.Bindable.BindingSubsystem Net => SI.Core.GameSubsystems.Get<SI.Bindable.BindingSubsystem>();
        public static void Props(string pattern, System.Text.StringBuilder o)
        {
            var rx = new System.Text.RegularExpressions.Regex(pattern); int n = 0, all = 0; var set = SI.Bindable.Reference.Core.PropertyID.Invalid.GetIdentifierSet();
            foreach (var kv in set.m_idToInfo) { all++; var i = kv.Value; string name = i.Name ?? ""; if (!rx.IsMatch(name) || n++ > 300) continue; o.AppendLine(name + " " + i.ID.ToString("X8")); }
            o.AppendLine("matched " + n + " of " + all);
        }
        static string Val(SI.Bindable.Bindings.Node n) { try { var v = n.Value; return v == null ? "null" : (v.DataType == null ? "?" : v.DataType.Name) + ":" + v.AsString(); } catch (Exception e) { return "!" + e.GetType().Name; } }
        static void Tree(SI.Bindable.Bindings.Node n, int d, int max, System.Text.StringBuilder o, ref int left)
        {
            if (n == null || left-- <= 0) return; string v = Val(n); o.AppendLine(new string(' ', d * 2) + n.Name + " = " + (v.Length > 90 ? v.Substring(0, 90) : v)); if (d >= max) return;
            for (var c = n.FirstChild; c != null; c = c.NextSibling) Tree(c, d + 1, max, o, ref left);
        }
        static SI.Bindable.Bindings.Node At(SI.Bindable.Bindings.Key k) => Net.GetNode(ref k)?.TryCast<SI.Bindable.Bindings.Node>();
        public static void Nodes(UnityEngine.UIElements.VisualElement at, int up, int max, System.Text.StringBuilder o)
        {
            var node = At(SI.Bindable.BindingUtils.GetViewKey(at)); if (node == null) { o.AppendLine("no node"); return; }
            string path = ""; for (var q = node; q != null; q = q.Parent) path = q.Name + " / " + path; o.AppendLine(path); for (int i = 0; i < up && node.Parent != null; i++) node = node.Parent; int left = 400; Tree(node, 0, max, o, ref left);
        }
        // Asks the game for values of the object a node stands for, the way its own screens do.
        static readonly System.Collections.Generic.List<(string Name, SI.Bindable.Bindings.Key K)> asked = new System.Collections.Generic.List<(string, SI.Bindable.Bindings.Key)>();
        static readonly System.Collections.Generic.Dictionary<string, string> said = new System.Collections.Generic.Dictionary<string, string>(); static readonly System.Collections.Generic.List<object> keep = new System.Collections.Generic.List<object>();
        public static void Ask(UnityEngine.UIElements.VisualElement at, string node, string[] names, System.Text.StringBuilder o)
        {
            SI.Bindable.Bindings.Node hit = null; for (var q = At(SI.Bindable.BindingUtils.GetViewKey(at)); q != null && hit == null; q = q.Parent) for (var c = q.FirstChild; c != null; c = c.NextSibling) if (c.Name == node) hit = c;
            if (hit == null) { o.AppendLine("node not found"); return; } asked.Clear(); said.Clear(); var src = hit.Value; o.AppendLine("source " + Val(hit));
            foreach (string n in names) { string nm = n; var cb = DelegateSupport.ConvertDelegate<SI.Bindable.Bindings.ValueChangedCallback>(new Action<SI.Bindable.Bindings.Key, SI.Core.TypedValue>((_, t) => { try { said[nm] = t == null || t.IsNull ? "null" : (t.DataType == null ? "?" : t.DataType.Name) + ":" + t.AsString(); } catch (Exception e) { said[nm] = "!" + e.Message; } })); keep.Add(cb); asked.Add((n, SI.Bindable.BindingUtils.Request(Net, src, n, at, cb))); }
        }
        public static void Got(System.Text.StringBuilder o) { foreach (var a in asked) try { o.AppendLine(a.Name + " -> " + (said.TryGetValue(a.Name, out var w) ? w : "no answer")); } catch (Exception e) { o.AppendLine(a.Name + " !" + e.Message); } }
        public static void Fields(string pattern, System.Text.StringBuilder o)
        {
            var rx = new System.Text.RegularExpressions.Regex(pattern); uint count = 0; var asm = IL2CPP.il2cpp_domain_get_assemblies(IL2CPP.il2cpp_domain_get(), ref count); int hits = 0;
            for (int a = 0; a < count; a++)
            {
                var img = IL2CPP.il2cpp_assembly_get_image(asm[a]); uint n = IL2CPP.il2cpp_image_get_class_count(img); string file = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_image_get_name(img)); if (file.StartsWith("Unity") || file.StartsWith("System") || file.StartsWith("mscorlib")) continue;
                for (uint c = 0; c < n; c++)
                {
                    var k = IL2CPP.il2cpp_image_get_class(img, c); IntPtr it = IntPtr.Zero, f; int here = 0;
                    while ((f = IL2CPP.il2cpp_class_get_fields(k, ref it)) != IntPtr.Zero)
                    {
                        string name = Marshal.PtrToStringAnsi(IL2CPP.il2cpp_field_get_name(f)); if (!rx.IsMatch(name)) continue; if (here++ == 0) o.AppendLine("== " + file + " " + Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_namespace(k)) + "." + Marshal.PtrToStringAnsi(IL2CPP.il2cpp_class_get_name(k)));
                        int flags = (int)IL2CPP.il2cpp_field_get_flags(f); string v = ""; if ((flags & 0x40) != 0) { long* buf = stackalloc long[4]; buf[0] = 0; IL2CPP.il2cpp_field_static_get_value(f, buf); v = " = 0x" + ((ulong)buf[0]).ToString("X"); }
                        o.AppendLine("  " + name + " flags=" + flags.ToString("X") + v); if (++hits > 400) return;
                    }
                }
            }
            o.AppendLine("hits " + hits);
        }
    }
}