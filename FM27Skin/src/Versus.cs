using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Comparing two players: the numbers take the colours chosen for abilities in the game's own preferences, a line above the tables says who is ahead and in what,
    // and both players are drawn over each other in the room the shortest table leaves. What is counted is what the tables show; the game reckons the eight sides.
    public static class Versus
    {
        class Side { public string Name = "", For; public readonly float[] N = new float[8]; public bool Has; public Asking.Q Q, Who; }
        static readonly Side[] sides = { new Side(), new Side() }; static readonly string[] names = new string[8]; static readonly Label[] says = new Label[8];
        static readonly string[] Tables = { "technical-attributes", "set-pieces-attributes", "mental-attributes", "physical-attributes", "goalkeeping-attributes" }, Means = { "technical-average-attributes", "set-pieces-average-attributes", "mental-average-attributes", "physical-average-attributes", "goalkeeping-average-attributes" };
        static VisualElement row, strip, bar, web, home, best; static Label left, right, even, more; static readonly Label[] key = new Label[2]; static readonly VisualElement[] part = new VisualElement[3];
        static readonly Dictionary<IntPtr, TextElement> inked = new Dictionary<IntPtr, TextElement>(); static readonly Dictionary<int, Color> shades = new Dictionary<int, Color>(); static float next, fresh, asked; static string look, told; static bool keeper;
        static Color Of(int i) => Theme.Light ? i == 0 ? new Color(0.07f, 0.47f, 0.26f) : new Color(0.10f, 0.38f, 0.78f) : i == 0 ? new Color(0.66f, 0.90f, 0.64f) : new Color(0.55f, 0.75f, 1f);

        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.2f)) return; var at = on && root != null && root.panel != null ? Look.Up(root, "TabButtonsRow") : null;
            if (at != null && (at.panel == null || !UiFind.Visible(at) || at.Q("AttributesTabOptions", (string)null) == null)) at = null; if (at == null) { if (row != null) Undo(); return; }
            if (row != null && (row.Pointer != at.Pointer || look != Theme.Seal)) Undo(); if (row == null) { row = at; look = Theme.Seal; }
            var page = at.hierarchy.parent; var seen = new List<VisualElement>(); keeper = false;
            foreach (string n in Tables) { var l = UQueryExtensions.Query(page, n, (string)null).ToList(); for (int i = 0; i < l.Count; i++) if (UiFind.Visible(l[i]) && l[i].worldBound.height > 40f) { seen.Add(l[i]); keeper |= n == Tables[4]; } }
            if (seen.Count == 0) { Veil(strip, false); Veil(web, false); return; }
            if (Look.Turn(ref fresh, 4f)) shades.Clear(); var all = new List<(string Name, float A, float B)>(); foreach (var t in seen) Read(t, all); foreach (string n in Means) { var l = UQueryExtensions.Query(page, n, (string)null).ToList(); for (int i = 0; i < l.Count; i++) if (UiFind.Visible(l[i])) Read(l[i], null); }
            Ask(at); if (strip == null) Line(at); Sum(all, at.layout.width); Draw(seen);
        }
        // ---- the numbers in the tables
        static void Read(VisualElement table, List<(string, float, float)> into)
        {
            var l = UQueryExtensions.Query(table, (string)null, "streamed-table__row").ToList();
            for (int i = 0; i < l.Count; i++)
            {
                if (!UiFind.Visible(l[i])) continue; string name = null; float a = 0f, b = 0f; var t = UQueryExtensions.Query(l[i], (string)null, "sitext").ToList();
                for (int k = 0; k < t.Count; k++)
                {
                    var x = t[k].TryCast<TextElement>(); string w = x?.text; if (string.IsNullOrEmpty(w)) continue; if (!x.ClassListContains("attributes-value-cell")) { name ??= w; continue; }
                    float n = Mid(w); if (n <= 0f) continue; if (a == 0f) a = n; else b = n; var c = Shade(Mathf.Clamp(Mathf.RoundToInt(n), 1, 20)); if (x.style.color.keyword != StyleKeyword.Undefined || x.style.color.value != c) x.style.color = c; inked[x.Pointer] = x;
                }
                if (into != null && name != null && a > 0f && b > 0f) into.Add((name, a, b));
            }
        }
        static float Mid(string w) { float sum = 0f; int n = 0; foreach (var p in w.Split('-', '–')) if (float.TryParse(p.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) { sum += f; n++; } return n == 0 ? 0f : sum / n; }
        // The game's own answer: the colours and the steps between them are set in its preferences.
        static Color Shade(int n)
        {
            if (shades.TryGetValue(n, out var c)) return c; c = Theme.C(Color.white);
            try { var v = FM.Graphics.Utility.UIColourPresetsDataHandler.GetTextColourForAttribute(SI.Core.TypedValue.Create(n)); if (v != null && !v.IsNull) c = v.As<Color>(); if (Theme.Light) c = Attr.Deep(c); } catch (Exception e) { if (told == null) { told = e.Message; Core.L.LogWarning("ability colours: " + e.Message); } }
            return shades[n] = c;
        }
        // ---- the names and the eight sides
        static void Ask(VisualElement at)
        {
            float now = Time.realtimeSinceStartup; for (int i = 0; i < 2; i++)
            {
                var s = sides[i]; if (s.Q == null) { if (now - asked < 1f) continue; if (i == 1) asked = now; var src = Asking.Source(at, i == 0 ? "selectedleftplayer" : "selectedrightplayer"); if (src == null || src.IsNull) { s.Has = false; s.Name = ""; continue; } s.Who = Asking.Ask(at, src, "Name"); s.Q = Asking.Ask(at, src, "SpiderChartAttributes"); s.Q.N = now; continue; }
                if (s.Who.Come && !string.IsNullOrEmpty(s.Who.Text)) { string n = Finder.Plain(s.Who.Text).Trim(); if (n != s.Name) { s.Name = n; s.Has = false; } }
                if (s.Q.Raw != null && !s.Q.Raw.IsNull) Eight(s); if (s.Has || now - s.Q.N > 3f) { Asking.Drop(s.Q); Asking.Drop(s.Who); s.Q = s.Who = null; }
            }
        }
        static void Eight(Side s)
        {
            var its = s.Q.Raw.Get()?.TryCast<SI.Bindable.DynamicReference>(); if (its == null) return; var got = FM.UI.SpiderChartVisualFunctionLibrary.SetPlayerAttributeAnalysis(its, null, keeper);
            if (got == null || got.Count == 0 || got[0].DataPoints == null || got[0].DataPoints.Count != 8) return; var p = got[0].DataPoints; for (int i = 0; i < 8; i++) if (string.IsNullOrEmpty(p[i].Label)) return;
            bool new_ = !s.Has; for (int i = 0; i < 8; i++) { names[i] = p[i].Label; if (s.N[i] != p[i].StatValue) { s.N[i] = p[i].StatValue; new_ = true; } } s.Has = true; if (new_) web?.MarkDirtyRepaint();
        }
        // ---- the line above the tables
        static void Line(VisualElement at)
        {
            var e = strip = Piece("FMWindowsVersus"); var s = e.style; s.position = Position.Absolute; s.top = 0; s.bottom = 0; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; at.hierarchy.Add(e);
            left = Word(e, 14, true); bar = Piece(null); s = bar.style; s.width = 210; s.height = 8; s.flexDirection = FlexDirection.Row; s.marginLeft = 12; s.marginRight = 12; s.flexShrink = 0; e.Add(bar);
            for (int i = 0; i < 3; i++) { var p = part[i] = Piece(null); p.style.height = 8; p.style.flexBasis = 0; Ui.Radius(p, 4); p.style.backgroundColor = i == 1 ? Theme.Light ? new Color(0.45f, 0.53f, 0.64f, 0.55f) : new Color(1f, 1f, 1f, 0.28f) : Of(i / 2); if (i > 0) p.style.marginLeft = 2; bar.Add(p); }
            right = Word(e, 14, true); even = Word(e, 12.5f, false); even.style.marginLeft = 14; even.style.color = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); best = Piece(null); best.style.marginLeft = 26; best.style.flexShrink = 1; e.Add(best); more = Word(best, 12.5f, false); more.enableRichText = true; more.style.whiteSpace = WhiteSpace.NoWrap;
        }
        static void Sum(List<(string Name, float A, float B)> all, float w)
        {
            if (all.Count < 8 || w < 760f) { Veil(strip, false); return; } Veil(strip, true); int a = 0, b = 0; foreach (var x in all) if (x.A > x.B + 0.49f) a++; else if (x.B > x.A + 0.49f) b++; int same = all.Count - a - b;
            var tabs = row.Q("TabButtons", (string)null); float l = (tabs?.layout.xMax ?? 290f) + 34f, r = row.Q("AttributesTabOptions", (string)null)?.layout.width ?? 60f; strip.style.left = l; strip.style.right = r + 24f;
            Put(left, "앞섬 " + a); Put(right, b + " 앞섬"); Put(even, "같음 " + same); part[0].style.flexGrow = a; part[1].style.flexGrow = same; part[2].style.flexGrow = b; left.style.color = Of(0); right.style.color = Of(1);
            bool roomy = w - l - r > 900f; Veil(best, roomy); if (roomy) Put(more, Lead(all, 0) + "      " + Lead(all, 1));
        }
        static string Lead(List<(string Name, float A, float B)> all, int i)
        {
            var l = all.FindAll(x => (i == 0 ? x.A - x.B : x.B - x.A) > 0.49f); l.Sort((x, y) => Mathf.Abs(y.A - y.B).CompareTo(Mathf.Abs(x.A - x.B))); if (l.Count > 3) l.RemoveRange(3, l.Count - 3);
            string o = "<color=#" + ColorUtility.ToHtmlStringRGB(Of(i)) + ">" + sides[i].Name + "</color>  "; if (l.Count == 0) return o + "앞서는 능력 없음"; for (int k = 0; k < l.Count; k++) o += (k > 0 ? ", " : "") + l[k].Name + " +" + Mathf.RoundToInt(Mathf.Abs(l[k].A - l[k].B)); return o;
        }
        // ---- both players in one drawing
        static void Draw(List<VisualElement> seen)
        {
            VisualElement to = null; float most = 0f, top = 0f; foreach (var t in seen)
            {
                var v = t.Q("View", (string)null); if (v == null) continue; float y = v.worldBound.yMax - t.worldBound.yMin + 10f, room = t.worldBound.height - y; if (room > most) { most = room; to = t; top = y; }
            }
            bool can = to != null && (most > 190f && to.layout.width > 240f || most > 150f && to.layout.width > 480f) && sides[0].Has && sides[1].Has; if (!can) { Veil(web, false); return; }
            if (web != null && (home == null || home.Pointer != to.Pointer || web.panel == null)) { web.RemoveFromHierarchy(); web = null; } if (web == null) Spin(to); Veil(web, true);
            float w = to.layout.width, h = Mathf.Min(most, 420f); var s = web.style; if (Mathf.Abs(web.layout.width - w) > 0.5f || Mathf.Abs(web.layout.height - h) > 0.5f || Mathf.Abs(web.layout.y - top) > 0.5f) { s.left = 0; s.top = top; s.width = w; s.height = h; web.MarkDirtyRepaint(); }
            float r = Reach(w, h); bool low = Low(h); if (low != flat) Shape(low); for (int i = 0; i < 8; i++)
            {
                float t = Turn(i); var q = Corner(i, r + 22f, w, h); q.x += Mathf.Cos(t) * 20f; var l = says[i]; if (low) { q = Corner(i, r + 11f, w, h); q.x += Way(i) * 76f; } float half = low ? 75f : 45f; l.style.left = Mathf.Clamp(q.x - half, 0f, w - half * 2f); l.style.top = q.y - (low ? 9f : 17f);
                string Num(int k) { int n = Mathf.RoundToInt(sides[k].N[i]); return "<color=#" + ColorUtility.ToHtmlStringRGB(Shade(Mathf.Clamp(n, 1, 20))) + ">" + n + "</color>"; } Put(l, names[i] + (low ? "  " : "\n") + Num(0) + "  :  " + Num(1));
            }
            for (int i = 0; i < 2; i++) Put(key[i], sides[i].Name);
        }
        // Two goalkeepers leave only a low, wide room (no table of set pieces): there each corner has one line and the names stand in the corner at the left.
        static bool Low(float h) => h <= 190f; static bool flat; static int Way(int i) => i == 0 || i == 4 ? 0 : i < 4 ? 1 : -1; static VisualElement keys;
        static void Shape(bool low)
        {
            flat = low; for (int i = 0; i < 8; i++) { var s = says[i].style; s.width = low ? 150 : 90; s.height = low ? 18 : 34; s.whiteSpace = low ? WhiteSpace.NoWrap : WhiteSpace.Normal; s.unityTextAlign = !low || Way(i) == 0 ? TextAnchor.MiddleCenter : Way(i) > 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight; }
            var k = keys.style; k.height = low ? 34 : 20; k.flexWrap = low ? Wrap.Wrap : Wrap.NoWrap; k.justifyContent = low ? Justify.FlexStart : Justify.Center; for (int i = 0; i < 2; i++) { lines[i].style.width = low ? Length.Percent(100) : StyleKeyword.Auto; lines[i].style.marginLeft = !low && i == 1 ? 18 : 0; }
        }
        static readonly VisualElement[] lines = new VisualElement[2];
        const float Key = 26f;
        static float Reach(float w, float h) => Low(h) ? h * 0.5f - 22f : Mathf.Max(30f, Mathf.Min(w * 0.30f, (h - Key) * 0.5f - 42f));
        static float Turn(int i) => -Mathf.PI / 2f + i * Mathf.PI / 4f;
        static Vector2 Corner(int i, float r, float w, float h) => new Vector2(w / 2f + r * Mathf.Cos(Turn(i)), (Low(h) ? h / 2f : Key + (h - Key) / 2f) + r * Mathf.Sin(Turn(i)));
        static void Spin(VisualElement to)
        {
            home = to; var d = web = Piece("FMWindowsVersusWeb"); d.style.position = Position.Absolute; to.hierarchy.Add(d);
            d.generateVisualContent = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<MeshGenerationContext>>(new Action<MeshGenerationContext>(m => { try { Weave(m, d.layout.width, d.layout.height); } catch { } }));
            for (int i = 0; i < 8; i++) { var t = says[i] = Word(d, 12, true); t.enableRichText = true; var s = t.style; s.position = Position.Absolute; s.width = 90; s.height = 34; s.unityTextAlign = TextAnchor.MiddleCenter; s.whiteSpace = WhiteSpace.Normal; }
            var k = keys = Piece(null); flat = false; var q = k.style; q.position = Position.Absolute; q.left = q.right = 0; q.top = 0; q.height = 20; q.flexDirection = FlexDirection.Row; q.alignItems = Align.Center; q.justifyContent = Justify.Center; d.Add(k);
            for (int i = 0; i < 2; i++) { var o = lines[i] = Piece(null); o.style.flexDirection = FlexDirection.Row; o.style.alignItems = Align.Center; o.style.marginLeft = i == 1 ? 18 : 0; k.Add(o); var c = Piece(null); c.style.width = 14; c.style.height = 3; Ui.Radius(c, 1.5f); c.style.backgroundColor = Of(i); c.style.marginRight = 6; o.Add(c); key[i] = Word(o, 12, false); }
        }
        static void Weave(MeshGenerationContext m, float w, float h)
        {
            if (!(w > 60f && h > 100f)) return; float r = Reach(w, h); var p = m.painter2D; var line = Theme.Light ? new Color(0.20f, 0.36f, 0.58f, 1f) : new Color(0.70f, 0.80f, 0.95f, 1f);
            void Ring(Func<int, float> f) { p.BeginPath(); for (int i = 0; i < 8; i++) { var q = Corner(i, f(i), w, h); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); }
            p.lineWidth = 1f; line.a = 0.45f; p.strokeColor = line; Ring(_ => r); p.Stroke(); line.a = 0.16f; p.strokeColor = line; Ring(_ => r * 0.5f); p.Stroke(); for (int i = 0; i < 8; i++) { p.BeginPath(); p.MoveTo(Corner(i, 0f, w, h)); p.LineTo(Corner(i, r, w, h)); p.Stroke(); }
            for (int k = 0; k < 2; k++) { var c = Of(k); p.strokeColor = c; c.a = 0.20f; p.fillColor = c; p.lineWidth = 2f; var s = sides[k]; Ring(i => r * Mathf.Clamp01(s.N[i] / 20f)); p.Fill(FillRule.NonZero); p.Stroke(); }
        }
        static VisualElement Piece(string name) => new VisualElement { name = name, pickingMode = PickingMode.Ignore };
        static Label Word(VisualElement into, float size, bool bold) { var l = Ui.Text("", Sizes.Fit(size)); l.pickingMode = PickingMode.Ignore; var s = l.style; s.paddingTop = s.paddingBottom = s.paddingLeft = s.paddingRight = s.marginTop = s.marginBottom = s.marginLeft = s.marginRight = 0; s.flexShrink = 0; into.Add(l); Css.Apply(l, bold); return l; }
        static void Put(Label l, string t) { if (l.text != t) l.text = t; }
        static void Veil(VisualElement e, bool on) { if (e == null) return; var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display.keyword != StyleKeyword.Undefined || e.style.display.value != d) e.style.display = d; }
        static void Undo()
        {
            foreach (var t in inked.Values) try { t.style.color = StyleKeyword.Null; } catch { } inked.Clear(); shades.Clear(); foreach (var s in sides) { Asking.Drop(s.Q); Asking.Drop(s.Who); s.Q = s.Who = null; s.Has = false; s.Name = ""; }
            try { strip?.RemoveFromHierarchy(); web?.RemoveFromHierarchy(); } catch { } strip = web = row = home = null;
        }
        public static string Dump() { string o = "versus " + (row != null) + " numbers " + inked.Count + " " + told + "\n"; foreach (var s in sides) o += s.Name + " " + s.Has + " " + string.Join(",", s.N) + "\n"; return o + left?.text + " " + even?.text + " " + right?.text + " | " + more?.text; }
    }
}
