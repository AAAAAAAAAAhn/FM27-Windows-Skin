using System;
using System.Collections.Generic;
using System.Globalization;
using Il2CppInterop.Runtime;
using SI.Bindable;
using SI.Core;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Asks the game for one value the way its own screens do. Reading only.
    public static class Asking
    {
        public class Q { public string Path, Text; public float N = float.NaN; public bool Come; public TypedValue Raw; public Bindings.Key K, Root; public Bindings.ValueChangedCallback On; public bool Over; }
        static BindingSubsystem Net => SI.Core.GameSubsystems.Get<BindingSubsystem>();
        static Bindings.Node Node(Bindings.Key k) => Net.GetNode(ref k)?.TryCast<Bindings.Node>();

        // What the page around an element calls by this name (its team, its person).
        public static TypedValue Source(VisualElement at, string name)
        {
            try { for (var q = Node(BindingUtils.GetViewKey(at)); q != null; q = q.Parent) for (var c = q.FirstChild; c != null; c = c.NextSibling) if (c.Name == name) { var v = c.Value; if (v != null && !v.IsNull) return v; } } catch { }
            return null;
        }
        public static Q Ask(VisualElement at, TypedValue src, string path)
        {
            var q = new Q { Path = path };
            q.On = Hears(q);
            q.K = BindingUtils.Request(Net, BindingUtils.GetViewKey(at), src, path, at, q.On); return q;
        }
        // Some answers depend on something beside the one asked (the rating of a player on the team, a list of matches on how many): that is told with the question.
        public static Q Ask(TypedValue src, string path, params (string Name, TypedValue Value)[] with)
        {
            var q = new Q { Path = path }; q.On = Hears(q); var b = BindingUtils.BuildRequest(Net, src); foreach (var w in with) if (w.Value != null) b = b.AddContext(Il2CppSystem.MemoryExtensions.AsSpan(w.Name), w.Value); q.Root = b.Root; q.K = b.Bind(Il2CppSystem.MemoryExtensions.AsSpan(path), Bar(), q.On); return q;
        }
        static Il2CppSystem.Object Bar() => Desk.Named("OverviewTitleBar") ?? Ui.Root;
        static Bindings.ValueChangedCallback Hears(Q q) => DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, TypedValue>((_, t) => { if (q.Over) return; try { q.Come = true; q.Raw = t; q.Text = t == null || t.IsNull ? null : t.AsString(); q.N = q.Text != null && float.TryParse(q.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : float.NaN; } catch { } }));
        public static void Drop(Q q) { if (q == null) return; q.Over = true; if (q.Root.IsValid()) try { var r = q.Root; if (Net.Exists(ref r)) Net.Remove(ref r); q.K = default; } catch { } q.Root = default; if (q.K.IsValid()) try { var k = q.K; if (Net.Exists(ref k)) Net.Remove(ref k); } catch { } q.K = default; q.Raw = null; }
        public static void Drop(List<Q> l) { foreach (var q in l) Drop(q); l.Clear(); }
        public static bool All(List<Q> l) { foreach (var q in l) if (!q.Come) return false; return true; }
        public static List<TypedValue> Items(Q q)
        {
            var o = new List<TypedValue>(); try { var l = q?.Raw?.Get()?.TryCast<Il2CppSystem.Collections.Generic.List<TypedValue>>(); if (l != null) for (int i = 0; i < l.Count; i++) if (l[i] != null && !l[i].IsNull) o.Add(l[i]); } catch { } return o;
        }
        // The game keeps a day as one number: the year, the day of the year, the time of day.
        public static System.DateTime? Day(Q q)
        {
            if (q?.Text == null) return null; var m = System.Text.RegularExpressions.Regex.Match(q.Text, @"Data1 = (\d+)"); if (!m.Success || !long.TryParse(m.Groups[1].Value, out long n)) return null;
            int year = (int)(n >> 17), day = (int)(n >> 8) & 511; if (year < 1900 || year > 2300 || day < 1 || day > 366) return null; return new System.DateTime(year, 1, 1).AddDays(day - 1);
        }
        public static bool Drawn(SIImage p) { var bg = p.resolvedStyle.backgroundImage; return (p.image != null && p.image.width > 8) || p.sprite != null || p.vectorImage != null || bg.texture != null || bg.sprite != null; }
    }
}
