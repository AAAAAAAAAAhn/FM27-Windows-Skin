using System;
using System.Collections.Generic;
using System.Linq;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // A penalty shoot-out in one strip: the two teams one above the other with every kick, the score, and the photo of whoever took the last one.
    // It stands where the game's own sign stands, and that one is not shown meanwhile.
    public static class Shootout
    {
        class Side { public Asking.Q Name, Score, List; public readonly List<(Asking.Q Hit, TypedValue Of)> Kicks = new List<(Asking.Q, TypedValue)>(); public int Seen; public Label Says, Goals; public VisualElement Dots; }
        static readonly Side[] sides = { new Side(), new Side() }; static VisualElement box, own; static Person who; static Asking.Q info; static float next; static string drawn, look; static IntPtr of; static readonly List<bool>[] fake = { null, null };
        static Color Good => Theme.Light ? new Color(0.05f, 0.45f, 0.22f) : new Color(0.35f, 0.85f, 0.55f); static Color Bad => Theme.Light ? new Color(0.72f, 0.16f, 0.16f) : new Color(1f, 0.45f, 0.43f);
        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.2f)) return; var m = on ? Live.Match : null; if (m == null || of != IntPtr.Zero && Live.At.Pointer != of) { if (of != IntPtr.Zero) Undo(); if (m == null) return; }
            if (of == IntPtr.Zero) { of = Live.At.Pointer; info = Asking.Ask(m, "PenaltyShootoutIncidents"); return; } if (fake[0] == null && (!info.Come || info.Raw == null || info.Raw.IsNull)) return;
            if (sides[0].List == null) for (int i = 0; i < 2; i++) { string s = i == 0 ? "Home" : "Away"; var t = sides[i]; t.Name = Asking.Ask(m, s + "Team.Name"); if (info.Raw == null) continue; t.Score = Asking.Ask(info.Raw, "PenaltyShootout" + s + "Score"); t.List = Asking.Ask(info.Raw, "PenaltyShootoutResults" + s + "Team"); }
            foreach (var t in sides) { if (t.List == null) continue; var l = Asking.Items(t.List); if (l.Count == t.Seen) continue; t.Seen = l.Count; foreach (var k in t.Kicks) Asking.Drop(k.Hit); t.Kicks.Clear(); foreach (var v in l) t.Kicks.Add((Asking.Ask(v, "PenaltyShootoutKickResult"), v)); }
            int kicks = fake[0] != null ? 1 : sides[0].Kicks.Count + sides[1].Kicks.Count; if (kicks == 0) { Take(); return; } if (box == null || look != Theme.Seal) { Take(); Make(root); } Fill(); who.Tick(); Place(root);
        }
        static List<bool> Hits(int i) => fake[i] ?? sides[i].Kicks.Where(k => k.Hit.Come).Select(k => k.Hit.Text == "1" || Live.Bool(k.Hit.Text)).ToList();
        static void Make(VisualElement root)
        {
            look = Theme.Seal; drawn = null; box = Live.Plate("FMWindowsPens", 12f); box.pickingMode = PickingMode.Ignore; box.style.flexDirection = FlexDirection.Row; box.style.alignItems = Align.Center; Ui.Pad(box, 14, 10); who = new Person(58f, 12f, 10f); who.Frame.style.marginRight = 14; box.Add(who.Frame); var rows = Live.Box(); box.Add(rows);
            foreach (var t in sides) { var r = Live.Box(true); r.style.height = 30; rows.Add(r); t.Says = Live.Say(r, "", 14, Live.Ink, true); t.Says.style.width = 150; t.Says.style.overflow = Overflow.Hidden; t.Says.style.textOverflow = TextOverflow.Ellipsis; t.Dots = Live.Box(true); r.Add(t.Dots); t.Goals = Live.Say(r, "", 18, Live.Ink, true); t.Goals.style.width = 34; t.Goals.style.unityTextAlign = TextAnchor.MiddleRight; }
            root.Add(box);
        }
        static void Fill()
        {
            var a = Hits(0); var b = Hits(1); int slots = Mathf.Max(5, Mathf.Max(a.Count, b.Count)); string now = string.Concat(a.Select(x => x ? "1" : "0")) + "/" + string.Concat(b.Select(x => x ? "1" : "0")) + "/" + sides[0].Name?.Text + sides[1].Name?.Text + sides[0].Score?.Text + sides[1].Score?.Text; if (now == drawn) return; drawn = now;
            for (int i = 0; i < 2; i++)
            {
                var t = sides[i]; var l = i == 0 ? a : b; t.Says.text = Finder.Plain(t.Name?.Text ?? ""); t.Goals.text = fake[i] != null || t.Score?.Text == null ? l.Count(x => x).ToString() : t.Score.Text; t.Dots.Clear();
                // A goal is a full disc, a miss a cross in a ring, so that nobody needs the colours. What is still to come is a faint ring.
                for (int k = 0; k < slots; k++) { var d = Live.Box(); d.style.width = d.style.height = 18; d.style.marginRight = 6; d.style.alignItems = Align.Center; d.style.justifyContent = Justify.Center; Ui.Radius(d, 9); if (k >= l.Count) Ui.Border(d, Theme.Line); else if (l[k]) d.style.backgroundColor = Good; else { Ui.Border(d, Bad); Live.Say(d, "×", 14, Bad, true); } t.Dots.Add(d); }
            }
            // The home and the away team take turns; whoever has more kicks took the last one, and with the same number the side that did not begin.
            if (fake[0] != null) return; int by = a.Count > b.Count ? 0 : b.Count > a.Count ? 1 : 1 - first; if (a.Count + b.Count == 1) first = by; var last = sides[by].Kicks; if (last.Count > 0) { who.Clear(); who.From(Live.At, last[last.Count - 1].Of, "PenaltyShootoutKickTaker"); }
        }
        static int first;
        static void Place(VisualElement root)
        {
            if (own == null || own.panel == null) own = Theirs(Live.At, 0);
            var o = root.worldBound; var r = own != null ? own.worldBound : default; float w = box.layout.width, h = box.layout.height; if (own != null && r.width > 20f) { box.style.left = Mathf.Clamp(r.center.x - w / 2f - o.xMin, 6f, o.width - w - 6f); box.style.top = Mathf.Clamp(r.center.y - h / 2f - o.yMin, 70f, o.height - h - 6f); own.style.opacity = 0; } else { box.style.left = (o.width - w) / 2f; box.style.top = 150; } box.BringToFront();
        }
        static VisualElement Theirs(VisualElement e, int deep) { if (e == null || deep > 40) return null; if (e.name != null && e.name.StartsWith("BindingExpect_") && e.name.Contains("PenaltyShootouts") && UiFind.Visible(e)) return e; for (int i = 0; i < e.hierarchy.childCount; i++) { var f = Theirs(e.hierarchy[i], deep + 1); if (f != null) return f; } return null; }
        static void Take() { if (own != null) own.style.opacity = StyleKeyword.Null; own = null; who?.Clear(); who = null; if (box != null) box.RemoveFromHierarchy(); box = null; drawn = null; }
        static void Undo() { Take(); foreach (var t in sides) { Asking.Drop(t.Name); Asking.Drop(t.Score); Asking.Drop(t.List); foreach (var k in t.Kicks) Asking.Drop(k.Hit); t.Kicks.Clear(); t.Name = t.Score = t.List = null; t.Seen = 0; } Asking.Drop(info); info = null; of = IntPtr.Zero; first = 0; }
        // For trying it out without a shoot-out: kicks as 1 and 0, home/away. Nothing: back to the match.
        public static string Try(string a) { if (string.IsNullOrEmpty(a)) { fake[0] = fake[1] = null; Undo(); return "off"; } var p = a.Split('/'); fake[0] = p[0].Select(c => c == '1').ToList(); fake[1] = (p.Length > 1 ? p[1] : "").Select(c => c == '1').ToList(); return "on"; }
        public static string Dump() => "at=" + (of != IntPtr.Zero) + " info=" + info?.Text + " kicks=" + string.Join(" / ", sides.Select(t => string.Join(",", t.Kicks.Select(k => k.Hit.Text)))) + " own=" + own?.name + " box=" + box?.worldBound;
    }
}
