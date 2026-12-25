using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Player screen: a bar next to every attribute value, in the colour the game gives that value.
    // Also clears the picture the game puts behind its large screens, so the wallpaper shows.
    public static class Attr
    {
        static Color StripA => Theme.Light ? new Color(0.74f, 0.86f, 0.98f, 1f) : Theme.C(new Color(0.11f, 0.30f, 0.60f, 1f)); static Color StripB => Theme.Light ? new Color(0.92f, 0.96f, 1f, 1f) : Theme.C(new Color(0.04f, 0.15f, 0.37f, 1f));
        class Row { public VisualElement El, Track, Fill; public TextElement Title; public string Fitted; public TextElement Value; public string Seen; public Color Ink; }
        // Values are coloured by the game itself, for a dark ground. In the light theme they get the same hue, dark enough to read.
        class Ink { public TextElement T; public StyleColor Was; public Color Mine; public bool On; public string Text; }
        static readonly List<Ink> inks = new List<Ink>();
        static void Inks()
        {
            foreach (var k in inks)
            {
                if (k.T.panel == null) continue; var s = k.T.style;
                if (!Theme.Light) { if (k.On) { s.color = k.Was; k.On = false; } continue; }
                bool mine = k.On && s.color.keyword == StyleKeyword.Undefined && Near(s.color.value, k.Mine);
                if (mine && k.Text == k.T.text) continue;
                if (mine && k.Was.keyword != StyleKeyword.Undefined) { s.color = StyleKeyword.Null; k.On = false; k.Text = k.T.text; continue; }
                if (!mine) k.Was = s.color.keyword == StyleKeyword.Undefined ? new StyleColor(s.color.value) : new StyleColor(StyleKeyword.Null);
                k.Text = k.T.text; k.Mine = Deep(k.Was.keyword == StyleKeyword.Undefined ? k.Was.value : k.T.resolvedStyle.color); s.color = k.Mine; k.On = true;
            }
        }
        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;
        internal static Color Deep(Color c)
        {
            if (Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 0.7f) return new Color(0.36f, 0.44f, 0.55f, c.a);
            for (int i = 0; i < 30; i++) { var l = c.linear; if (0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b < 0.20f) break; c = new Color(c.r * 0.95f, c.g * 0.95f, c.b * 0.95f, c.a); }
            return c;
        }
        static readonly List<Row> rows = new List<Row>(); static readonly List<(Image I, Color Was)> frames = new List<(Image, Color)>(); static readonly List<(SI.Bindable.SIGradient G, Color A, Color B)> strips = new List<(SI.Bindable.SIGradient, Color, Color)>(); static float next, nextScan;

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.2f;
            if (!on || root == null || root.panel == null) { if (inks.Count > 0 || rows.Count > 0 || frames.Count > 0 || strips.Count > 0) Clear(); return; }
            if (now > nextScan) { nextScan = now + 1f; Scan(root); }
            if (Theme.Light) { var fl = root.Q("FloatingElement", (string)null); if (fl != null && fl.Q("badge-text", (string)null) != null) Badges(fl); }
            Inks();
            foreach (var r in rows)
            {
                if (r.El.panel == null) continue; Fit(r); string v = r.Value.text ?? ""; var ink = r.Value.resolvedStyle.color; if (v == r.Seen && ink == r.Ink) continue; r.Seen = v; r.Ink = ink;
                float n = Number(v); r.Track.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None; if (n <= 0) continue;
                r.Fill.style.width = new StyleLength(new Length(Mathf.Clamp01(n / 20f) * 100f, LengthUnit.Percent)); r.Fill.style.backgroundColor = r.Value.resolvedStyle.color;
            }
        }
        // A long name keeps its full wording; the bar begins after it and gets shorter.
        static void Fit(Row r)
        {
            var t = r.Title; if (t == null || t.panel == null) { t = r.Title = Named(r.El, r.Value); if (t == null) return; } float w = r.El.layout.width; if (!(w > 1f)) return;
            string key = t.text + "/" + Mathf.RoundToInt(w) + "/" + t.resolvedStyle.fontSize; if (key == r.Fitted) return; r.Fitted = key;
            float k = r.El.worldBound.width / w; if (!(k > 0.01f)) return; float end = (t.worldBound.x - r.El.worldBound.x) / k + t.resolvedStyle.paddingLeft + t.MeasureTextSize(t.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            float room = w - 54f - end - 6f; if (float.IsNaN(room)) return; r.Track.style.width = Mathf.Clamp(room, 0f, 46f); r.Track.style.visibility = room < 8f ? Visibility.Hidden : Visibility.Visible;
        }
        static TextElement Named(VisualElement e, TextElement not) { var t = e.TryCast<TextElement>(); if (t != null && t.Pointer != not.Pointer && !string.IsNullOrWhiteSpace(t.text) && !char.IsDigit(t.text[0])) return t; for (int i = 0; i < e.hierarchy.childCount; i++) { var s = Named(e.hierarchy[i], not); if (s != null) return s; } return null; }
        // "14", or the middle of a range such as "10-14" while a player is not fully known.
        static float Number(string s)
        {
            float sum = 0; int n = 0; foreach (var p in s.Split('-')) if (float.TryParse(p.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f)) { sum += f; n++; }
            return n == 0 ? 0 : sum / n;
        }

        static void Scan(VisualElement root)
        {
            rows.RemoveAll(r => r.El.panel == null); inks.RemoveAll(k => k.T.panel == null); frames.RemoveAll(f => f.I.panel == null); strips.RemoveAll(x => x.G.panel == null);
            var panels = new List<VisualElement>();
            foreach (string layer in new[] { "MenuBody", "ReportBody", "CardBody" }) { var l = root.Q(layer, (string)null); if (l != null) for (int i = 0; i < l.hierarchy.childCount; i++) panels.Add(l.hierarchy[i]); }
            foreach (var w in Windows.All) panels.Add(w.P);
            var mt = root.Q("MatchTactics", (string)null); if (mt != null) Strip(mt);
            foreach (var p in panels)
            {
                var c = p.Q("Card-frame", (string)null); var img = c == null ? null : c.TryCast<Image>();
                if (img != null && img.tintColor.a > 0.01f) { if (!frames.Exists(f => f.I.Pointer == img.Pointer)) frames.Add((img, img.tintColor)); img.tintColor = new Color(1f, 1f, 1f, 0f); }
                // The strip above the tactics board is a gradient set in code, so a style rule cannot reach it.
                if (p.name == "TacticalPlannerTool") Strip(p);
                var block = p.Q("PlayerAttributesBlock", (string)null);
                if (block != null || p.name.StartsWith("PlayerInstruction")) Badges(p);
                if (block == null) continue;
                Desk.Each(block, e =>
                {
                    if (e.name == null || !e.name.EndsWith("clickable-attributes_row") || rows.Exists(r => r.El.Pointer == e.Pointer)) return;
                    var b = e.Q("badge-text", (string)null); var t = b == null ? null : b.TryCast<TextElement>(); if (t == null) return;
                    var track = new VisualElement { name = "FMWindowsBar", pickingMode = PickingMode.Ignore }; var s = track.style; s.position = Position.Absolute; s.right = 54; s.width = 46; s.height = 5; s.top = new StyleLength(new Length(50f, LengthUnit.Percent)); s.marginTop = -2.5f; s.backgroundColor = new Color(0.45f, 0.68f, 0.96f, 0.22f); s.overflow = Overflow.Hidden; Desk.Radius(track, 2.5f);
                    var fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.style.height = 5; Desk.Radius(fill, 2.5f); track.Add(fill); e.Add(track); rows.Add(new Row { El = e, Track = track, Fill = fill, Value = t, Title = Named(e, t) });
                }, 0, 100);
            }
        }
        static void Strip(VisualElement p)
        {
            var sq = p.Q((string)null, "frame-tactics-nav-menu"); var sg = sq == null ? null : sq.TryCast<SI.Bindable.SIGradient>();
            if (sg != null && sg.m_startColour != StripA) { if (!strips.Exists(x => x.G.Pointer == sg.Pointer)) strips.Add((sg, sg.m_startColour, sg.m_endColour)); sg.ApplyColours(StripA, StripB); }
        }
        static void Badges(VisualElement p) => Desk.Each(p, e => { if (e.name != "badge-text" || inks.Exists(k => k.T.Pointer == e.Pointer)) return; var t = e.TryCast<TextElement>(); if (t != null) inks.Add(new Ink { T = t }); }, 0, 100);
        // Name, value and colour of every attribute shown inside one screen.
        public static List<(string Name, float Value, Color C)> ValuesIn(VisualElement panel)
        {
            var r = new List<(string, float, Color)>();
            foreach (var x in rows) { if (x.El.panel == null || !panel.Contains(x.El)) continue; float n = Number(x.Value.text ?? ""); if (n <= 0) continue; string name = Name(x.El, x.Value); if (name != null) r.Add((name, n, x.Value.resolvedStyle.color)); }
            return r;
        }
        static string Name(VisualElement e, TextElement not) { var t = e.TryCast<TextElement>(); if (t != null && t.Pointer != not.Pointer && !string.IsNullOrWhiteSpace(t.text) && !char.IsDigit(t.text[0])) return t.text.Trim(); for (int i = 0; i < e.hierarchy.childCount; i++) { var s = Name(e.hierarchy[i], not); if (s != null) return s; } return null; }
        static void Clear()
        {
            foreach (var r in rows) try { r.Track.RemoveFromHierarchy(); } catch { }
            foreach (var f in frames) try { f.I.tintColor = f.Was; } catch { }
            foreach (var g in strips) try { g.G.ApplyColours(g.A, g.B); } catch { }
            foreach (var k in inks) try { if (k.On) k.T.style.color = k.Was; } catch { }
            inks.Clear(); rows.Clear(); frames.Clear(); strips.Clear();
        }
    }
}
