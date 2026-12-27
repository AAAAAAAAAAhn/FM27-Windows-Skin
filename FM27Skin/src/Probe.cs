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
            foreach (string n in names) { string nm = n; var cb = DelegateSupport.ConvertDelegate<SI.Bindable.Bindings.ValueChangedCallback>(new Action<SI.Bindable.Bindings.Key, SI.Core.TypedValue>((_, t) => { try { said[nm] = t == null || t.IsNull ? "null" : (t.DataType == null ? "?" : t.DataType.Name) + ":" + Few(t); } catch (Exception e) { said[nm] = "!" + e.Message; } })); keep.Add(cb); asked.Add((n, SI.Bindable.BindingUtils.Request(Net, SI.Bindable.BindingUtils.GetViewKey(at), src, n, at, cb))); }
        }
        static string Few(SI.Core.TypedValue t)
        {
            var l = t.Get()?.TryCast<Il2CppSystem.Collections.Generic.List<SI.Core.TypedValue>>(); if (l == null) return t.AsString(); string w = l.Count + " items"; for (int i = 0; i < l.Count && i < 4; i++) w += " | " + l[i].DataType?.Name + ":" + l[i].AsString(); return w;
        }
        // What an object of the game holds, a few levels down (the chart and the paths of its corners).
        public static void Inside(object x, int d, int max, System.Text.StringBuilder o)
        {
            if (x == null || o.Length > 30000) return; string pad = new string(' ', d * 2);
            foreach (var p in x.GetType().GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            {
                if (p.GetIndexParameters().Length > 0 || !p.CanRead) continue; object v; try { v = p.GetValue(x); } catch { continue; } if (v == null) continue; o.AppendLine(pad + p.Name + " : " + p.PropertyType.Name + " = " + v);
                if (d >= max || v is string || v.GetType().IsPrimitive || v.GetType().IsEnum) continue; int n = 0; var c = v.GetType().GetProperty("Count") ?? v.GetType().GetProperty("Length"); var at = v.GetType().GetProperty("Item");
                if (c != null && at != null) { n = Convert.ToInt32(c.GetValue(v)); for (int i = 0; i < n && i < 10; i++) try { var e = at.GetValue(v, new object[] { i }); o.AppendLine(pad + " [" + i + "] " + e); Inside(e, d + 1, max, o); } catch { } } else if ((v.GetType().Namespace ?? "").StartsWith("SI.") || (v.GetType().Namespace ?? "").StartsWith("FM.")) Inside(v, d + 1, max, o);
            }
        }
        // What the parts above and below an element ask for.
        public static void Paths(UnityEngine.UIElements.VisualElement at, System.Text.StringBuilder o)
        {
            int left = 500; void One(UnityEngine.UIElements.VisualElement e, int d)
            {
                string w = ""; try { var l = e.TryCast<SI.Bindable.StreamedListView>(); if (l != null) w += " list=" + l.m_binding?.m_direct?.Path.m_path; } catch (Exception x) { w += " !" + x.Message; }
                try { var r = e.TryCast<SI.Bindable.BindingRemapper>(); if (r != null) foreach (var m in r.Mappings) w += " map " + m.from + "=" + m.to.m_path; } catch (Exception x) { w += " !" + x.Message; }
                try { var b = e.TryCast<SI.Bindable.SIText>(); if (b != null) w += " text=" + b.text; } catch { }
                if (w != "") o.AppendLine(new string(' ', d) + e.name + w);
            }
            void Down(UnityEngine.UIElements.VisualElement e, int d) { if (left-- <= 0) return; One(e, d); for (int i = 0; i < e.hierarchy.childCount; i++) Down(e.hierarchy[i], d + 1); }
            for (var q = at.hierarchy.parent; q != null; q = q.hierarchy.parent) One(q, 0); o.AppendLine("--"); Down(at, 1);
        }
        // Which of the game's kinds of object know a value, with what it is and what it needs.
        public static void Knows(string pattern, System.Text.StringBuilder o)
        {
            var rx = new System.Text.RegularExpressions.Regex(pattern); int n = 0; var want = new System.Collections.Generic.List<(string, uint)>(); foreach (var kv in SI.Bindable.Reference.Core.PropertyID.Invalid.GetIdentifierSet().m_idToInfo) if (rx.IsMatch(kv.Value.Name ?? "")) want.Add((kv.Value.Name, kv.Value.ID));
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string f = asm.GetName().Name; if (!f.StartsWith("FM.") && !f.StartsWith("SI.")) continue; Type[] all; try { all = asm.GetTypes(); } catch (System.Reflection.ReflectionTypeLoadException e) { all = e.Types; }
                foreach (var t in all)
                {
                    if (t == null || t.IsGenericTypeDefinition || !t.Name.EndsWith("Reference")) continue; var m = t.GetMethod("AcceptsPropertyInternal", new[] { typeof(uint) }); if (m == null) continue;
                    foreach (var w in want) try
                        {
                            if (!(bool)m.Invoke(null, new object[] { w.Item2 })) continue; string kind = t.GetMethod("GetPropertyTypeInternal")?.Invoke(null, new object[] { w.Item2 })?.ToString(), what = t.GetMethod("GetPropertyDescriptionInternal")?.Invoke(null, new object[] { w.Item2 }) as string, need = ""; var c = t.GetMethod("GetContextsInternal"); if (c != null) { var l = Activator.CreateInstance(c.GetParameters()[1].ParameterType); c.Invoke(null, new[] { (object)w.Item2, l }); int k = (int)l.GetType().GetProperty("Count").GetValue(l); for (int i = 0; i < k; i++) need += " " + l.GetType().GetProperty("Item").GetValue(l, new object[] { i }); }
                            o.AppendLine(t.Name + "." + w.Item1 + " " + kind + (need == "" ? "" : " needs" + need) + " : " + what); if (++n > 200) return;
                        }
                        catch (Exception e) { o.AppendLine(t.Name + "." + w.Item1 + " !" + (e.InnerException ?? e).Message.Split((char)10)[0]); if (++n > 200) return; }
                }
            }
            o.AppendLine("known by " + n);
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