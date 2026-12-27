using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The bars at the top lie on a strip in the colours of the club, and for a club in white or yellow the game writes them in dark letters.
    // The skin leaves that strip out, and dark letters on its dark ground could not be seen (the instant result, the search, the date).
    // So while the strip is hidden the bar keeps the letters for a dark ground, which every theme turns into its own.
    public static class Strip
    {
        const string Pale = "nav-on-light", Deep = "nav-on-dark"; static readonly string[] Bars = { "OverviewTitleBar", "TeamSelectionTitleBar" };
        static readonly List<VisualElement> turned = new List<VisualElement>(); static float next;
        public static void Tick()
        {
            if (!Look.Turn(ref next, 0.3f)) return; var root = Ui.Root; if (root == null) return; turned.RemoveAll(e => e.panel == null);
            foreach (string n in Bars)
            {
                var bar = Look.Up(root, n); var strip = bar?.Q("Gradients", (string)null); if (strip == null) continue; var s = strip.resolvedStyle;
                if (s.display == DisplayStyle.None || s.visibility == Visibility.Hidden)
                {
                    var l = UQueryExtensions.Query(bar, (string)null, Pale).ToList();
                    for (int i = 0; i < l.Count; i++) { var e = l[i]; e.RemoveFromClassList(Pale); e.AddToClassList(Deep); if (!turned.Exists(x => x.Pointer == e.Pointer)) turned.Add(e); }
                }
                else for (int i = turned.Count - 1; i >= 0; i--) { var e = turned[i]; if (!bar.Contains(e)) continue; turned.RemoveAt(i); if (e.ClassListContains(Deep)) { e.RemoveFromClassList(Deep); e.AddToClassList(Pale); } }
            }
        }
    
        // Some pages (recruitment, club) lay a dark picture over the ground of the theme. Its colour is set in code, so a style rule cannot reach it.
        // With the skin its own part does this; the light edition has only this one.
        static readonly List<(Image I, Color Was)> sheets = new List<(Image, Color)>(); static float after;
        public static void Sheets(bool on)
        {
            if (Core.HasSkin) return;
            if (!on) { if (sheets.Count > 0) { foreach (var x in sheets) try { x.I.tintColor = x.Was; } catch { } sheets.Clear(); } foreach (var e in plain) try { if (e.panel != null) Bare(e, false); } catch { } plain.Clear(); return; }
            if (!Look.Turn(ref after, 0.3f)) return; var root = Ui.Root; if (root == null) return; plain.RemoveAll(e => e.panel == null);
            var match = Look.Up(root, "OverviewPrototype"); if (match != null) { var c = UQueryExtensions.Query(match, "Player Info", (string)null).ToList(); for (int i = 0; i < c.Count; i++) Bare(c[i], true); }
            if (match != null || Look.Up(root, "OverviewHeader") != null || Look.Up(root, "ContinuePanel") != null) return; var news = Look.Up(root, "TeamNewsPanel"); if (news != null) News(news);
            sheets.RemoveAll(x => x.I.panel == null); var l = UQueryExtensions.Query(root, (string)null, "panel").ToList();
            for (int i = 0; i < l.Count; i++)
            {
                var p = l[i]; var e = p.Q("Card-frame", (string)null)?.TryCast<Image>(); if (e == null || !(e.tintColor.a > 0.01f)) continue;
                var a = p.worldBound; var b = e.worldBound; if (!(a.width > root.worldBound.width * 0.9f) || !(b.width > a.width * 0.9f) || !(b.height > a.height * 0.9f)) continue;
                if (!sheets.Exists(x => x.I.Pointer == e.Pointer)) sheets.Add((e, e.tintColor)); e.tintColor = new Color(1f, 1f, 1f, 0f);
            }
        }
            // Grounds and edges written into the layout of the match cards and the team sheet: dark for every theme. Without a value of their own they fall back to the layout.
        static readonly List<VisualElement> plain = new List<VisualElement>();
        static void Bare(VisualElement e, bool on)
        {
            if (!on) { e.style.backgroundColor = StyleKeyword.Null; e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = StyleKeyword.Null; return; }
            if (plain.Exists(x => x.Pointer == e.Pointer)) return; plain.Add(e); e.style.backgroundColor = Color.clear;
        }
        static void News(VisualElement p)
        {
            var h = p.Q("upper-frame", (string)null); if (h == null) return; Bare(h, true); var n = p.Q("TeamNews", (string)null); var l = UQueryExtensions.Query(p, "StaffAdvice", (string)null).ToList(); var a = l.Count > 0 ? l[l.Count - 1] : null;
            var edge = Theme.Light ? new Color(0.44f, 0.64f, 0.88f, 0.55f) : Theme.C(new Color(0.49f, 0.71f, 1f, 0.40f));
            foreach (var x in new[] { n, a, h }) for (var e = x; e != null && e.Pointer != p.Pointer; e = e.hierarchy.parent)
            {
                if (!(e.resolvedStyle.borderTopWidth > 0.5f)) continue; Bare(e, true); var s = e.style;
                s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = edge;
            }
        }
    }
}
