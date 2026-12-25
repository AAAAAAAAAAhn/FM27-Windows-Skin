using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Player screen, rearranged: an identity card on the left, attributes in the middle with a strength chart below, roles and facts on the right.
    // Only places and sizes change; every part stays the game's own live element. The looks are in art/skin.css under .fmw-player.
    public static partial class Player
    {
        class View
        {
            public VisualElement Panel, Area, Header, Content, Block, Attrs, Roles, Info, Chart, Photo, Stand; public float Seeing = Time.realtimeSinceStartup; public Label Style; public readonly VisualElement[] Good = new VisualElement[3], Weak = new VisualElement[3];
            public readonly List<(VisualElement E, Rect Was)> Tiles = new List<(VisualElement, Rect)>(); public readonly Dictionary<string, float> Values = new Dictionary<string, float>(); public float[] Axes; public string Seen, Look; public int HeaderAt;
        }
        static readonly List<View> views = new List<View>(); static float nextScan; const string Mark = "fmw-player";

        // Seven sides of a player, each the mean of a few attributes.
        static readonly (string Name, string[] Of)[] Field = {
            ("공격", new[]{ "골 결정력", "오프 더 볼", "중거리 슛", "침착성", "헤더" }), ("창조", new[]{ "시야", "패스", "천재성", "크로스" }), ("기술", new[]{ "개인기", "퍼스트 터치", "드리블" }), ("스피드", new[]{ "가속도", "주력", "민첩성" }),
            ("피지컬", new[]{ "몸싸움", "지구력", "점프 거리", "균형 감각" }), ("수비", new[]{ "태클", "일대일 마크", "수비 위치 선정", "예측력" }), ("정신", new[]{ "팀워크", "활동량", "판단력", "집중력", "승부욕", "대담성" }) };

        // The same seven places for a goalkeeper, who has other attributes.
        static readonly (string Name, string[] Of)[] Keeper = {
            ("선방", new[]{ "반사 신경", "일대일 방어", "볼 핸들링" }), ("제공권", new[]{ "공중 장악력", "페널티 박스 장악력", "점프 거리" }), ("배급", new[]{ "골킥", "공 던지기", "패스", "퍼스트 터치" }), ("민첩", new[]{ "민첩성", "가속도", "주력" }),
            ("피지컬", new[]{ "몸싸움", "균형 감각", "지구력" }), ("지휘", new[]{ "수비 조율", "리더십", "수비 위치 선정" }), ("정신", new[]{ "집중력", "침착성", "판단력", "예측력", "대담성" }) };
        static readonly string[] KeeperTypes = { "골문을 지키는 선방형", "공중을 장악하는 제공권형", "공격의 시작이 되는 배급형", "빠르게 반응하는 민첩형", "힘으로 버티는 피지컬형", "수비진을 이끄는 지휘형", "흔들리지 않는 침착형" };

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (on && root != null && root.panel != null) Press(root);
            if (!on || root == null || root.panel == null) { if (views.Count > 0) { foreach (var v in views) Undo(v); views.Clear(); } return; }
            if (now > nextScan)
            {
                nextScan = now + 0.15f; foreach (var v in views) if (v.Panel.panel == null || v.Block.panel == null || v.Header.panel == null) Forget(v); views.RemoveAll(v => v.Panel.panel == null || v.Block.panel == null || v.Header.panel == null);
                var panels = new List<VisualElement>(); var l = root.Q("ReportBody", (string)null); if (l != null) for (int i = 0; i < l.hierarchy.childCount; i++) panels.Add(l.hierarchy[i]); foreach (var w in Windows.All) panels.Add(w.P);
                foreach (var p in panels) if (p.name == "PlayerReport" && !views.Exists(v => v.Panel.Pointer == p.Pointer)) try { Adopt(p); } catch (Exception e) { Plugin.L.LogWarning("player: " + e.Message); }
            }
            foreach (var v in views) if (v.Block.panel != null && v.Attrs.panel != null && v.Header.panel != null) try { if (v.Look != Theme.Mode && v.Chart.hierarchy.parent != null) { var f = v.Chart.hierarchy.parent; v.Chart.RemoveFromHierarchy(); v.Seen = null; Panel(v, f); } Layout(v); Photo(v); Numbers(v); } catch (Exception e) { Plugin.L.LogWarning("player layout: " + e.Message); }
        }

        static void Adopt(VisualElement p)
        {
            var v = new View { Panel = p, Area = p.Q("GridSafeArea", (string)null), Header = p.Q("ReportHeader", (string)null), Content = p.Q("content-container", (string)null), Block = p.Q("PlayerAttributesBlock", (string)null) };
            if (v.Area == null || v.Header == null || v.Content == null || v.Block == null || float.IsNaN(v.Area.layout.width) || v.Area.layout.width < 600f) return;
            var frame = v.Block.Q((string)null, "frames-player-attributes-full-block-size-max-rows"); v.Info = v.Block.Q("InfoBlockFrame", (string)null); var main = v.Block.Q("main-frame", (string)null); var field = v.Block.Q("TechList", (string)null) ?? v.Block.Q("MentalsFrame", (string)null);
            if (frame == null || v.Info == null || main == null || field == null) return;
            VisualElement Child(VisualElement e) { while (e != null && (e.hierarchy.parent == null || e.hierarchy.parent.Pointer != frame.Pointer)) e = e.hierarchy.parent; return e; }
            v.Roles = Child(main); v.Attrs = Child(field); v.Info = Child(v.Info); if (v.Roles == null || v.Attrs == null || v.Info == null) return;
            var grid = v.Block.hierarchy.parent; for (int i = 0; i < grid.hierarchy.childCount; i++) { var t = grid.hierarchy[i]; if (t.layout.width > 40f && t.resolvedStyle.display != DisplayStyle.None && (t.Pointer == v.Block.Pointer || t.layout.y > v.Block.layout.y + 100f)) v.Tiles.Add((t, t.layout)); }
            if (v.Tiles.Count < 3) return;
            v.HeaderAt = v.Area.hierarchy.IndexOf(v.Header); p.AddToClassList(Mark); Panel(v, frame); views.Add(v);
        }

        static void Put(VisualElement e, float x, float y, float w, float h)
        {
            var s = e.style; if (s.position != Position.Absolute) s.position = Position.Absolute;
            if (Off(s.left, x)) s.left = x; if (Off(s.top, y)) s.top = y; if (Off(s.width, w)) s.width = w; if (Off(s.height, h)) s.height = h;
        }
        // The game leaves parts out when it thinks there is no room for them in a row; here they have their own places.
        static void Keep(View v)
        {
            var f = v.Attrs.hierarchy.parent.TryCast<SI.Bindable.ExpandableContentElement>(); if (f == null) return;
            foreach (var e in new[] { v.Roles, v.Attrs, v.Info }) { int i = f.hierarchy.IndexOf(e); if (!f.IsBound(i)) { f.Bind(i); f.ElementVisibilityChanged(i, true); } if (e.resolvedStyle.display == DisplayStyle.None) e.style.display = DisplayStyle.Flex; }
        }
        // Every box from the attribute area down to its three columns gets its width from here; the game has fixed ones at several levels.
        static void Columns(View v, float all)
        {
            var k = v.Attrs.Q("IsGoalkeeper", (string)null); if (k == null) return;
            for (var e = k; e != null && e.Pointer != v.Attrs.Pointer; e = e.hierarchy.parent) Fix(e, all);
            for (int i = 0; i < k.hierarchy.childCount; i++)
            {
                var block = k.hierarchy[i]; if (block.resolvedStyle.display == DisplayStyle.None) continue; Fix(block, all); int n = 0;
                for (int j = 0; j < block.hierarchy.childCount; j++) if (block.hierarchy[j].resolvedStyle.display != DisplayStyle.None) n++; if (n < 2 || n > 5) continue;
                float gap = 10f, w = Mathf.Floor((all - gap * (n - 1)) / n); int at = 0;
                for (int j = 0; j < block.hierarchy.childCount; j++) { var c = block.hierarchy[j]; if (c.resolvedStyle.display == DisplayStyle.None) continue; at++; Fix(c, w); if (Off(c.style.marginRight, at == n ? 0f : gap)) { c.style.marginRight = at == n ? 0f : gap; c.style.marginLeft = 0; c.style.flexGrow = 0; c.style.flexShrink = 0; c.style.flexBasis = StyleKeyword.Auto; } }
            }
        }
        static void Fix(VisualElement e, float w) { var s = e.style; if (Off(s.width, w)) s.width = w; if (Off(s.minWidth, w)) s.minWidth = w; if (Off(s.maxWidth, w)) s.maxWidth = w; }
        static bool Off(StyleLength now, float want) => now.keyword != StyleKeyword.Undefined || now.value.unit != LengthUnit.Pixel || Mathf.Abs(now.value.value - want) > 0.4f;

        const float Side = 316f, Gap = 14f;
        static void Layout(View v)
        {
            float W = v.Area.layout.width, H = v.Area.layout.height; if (float.IsNaN(W) || W < 600f || H < 400f) return;
            var o = v.Block.hierarchy.parent.LocalToWorld(Vector2.zero); var a = v.Area.LocalToWorld(Vector2.zero); float sc = v.Area.worldBound.width / W, dx = (o.x - a.x) / sc, dy = (o.y - a.y) / sc;
            var small = v.Tiles.FindAll(t => t.E.Pointer != v.Block.Pointer && t.Was.width < 200f); var wide = v.Tiles.FindAll(t => t.E.Pointer != v.Block.Pointer && t.Was.width >= 200f); wide.Sort((p, q) => p.Was.x.CompareTo(q.Was.x)); small.Sort((p, q) => p.Was.x.CompareTo(q.Was.x));
            float cell = (Side - 10f) / 2f, th = 138f; int rows = (small.Count + 1) / 2; float cardH = H - Gap * 2f - rows * (th + 10f); bool narrow = W < 1300f;
            if (v.Area.hierarchy.IndexOf(v.Header) != v.Area.hierarchy.childCount - 1) v.Header.BringToFront();
            Put(v.Header, 16f, Gap, Side, cardH);
            for (int i = 0; i < small.Count; i++) Put(small[i].E, 16f + (i % 2) * (cell + 10f) - dx, Gap + cardH + 10f + (i / 2) * (th + 10f) - dy, cell, th);
            float x0 = 16f + Side + Gap, w0 = W - x0 - 16f, statH = wide.Count > 0 ? 176f : 0f, blockH = H - Gap * 2f - (statH > 0 ? statH + Gap : 0f);
            Put(v.Block, x0 - dx, Gap - dy, w0, blockH);
            float sum = 0; foreach (var t in wide) sum += t.Was.width; float x = x0; foreach (var t in wide) { float w = (w0 - Gap * (wide.Count - 1)) * t.Was.width / sum; Put(t.E, x - dx, H - Gap - statH - dy, w, statH); x += w + Gap; }
            float info = 246f, roles = 300f, attrs = w0 - info - roles - 28f - 44f, top = 14f + TabRow, list = 440f, wideC = attrs + 22f + roles;
            Keep(v); foreach (var e in new[] { v.Attrs, v.Roles, v.Info }) if (Off(e.style.minWidth, 0f)) { e.style.minWidth = 0; e.style.maxWidth = StyleKeyword.None; }
            Put(v.Attrs, 14f, top, attrs, list); Columns(v, attrs); Put(v.Chart, 14f, top + list + 8f, wideC, blockH - top - list - 8f - 14f);
            Put(v.Roles, 14f + attrs + 22f, top, roles, list); 
            v.Chart.style.display = blockH - list < 120f ? DisplayStyle.None : DisplayStyle.Flex; v.Chart.style.opacity = v.Seen == null ? 0f : 1f; Hidden(v, wideC, blockH); if (Off(v.Info.style.top, 14f)) Put(v.Info, 14f + attrs + 22f + roles + 22f, 14f, info, blockH - 28f);
        }

        // A player without a photo gets the head-and-shoulders picture.
        static void Photo(View v)
        {
            if (v.Photo == null || v.Photo.panel == null) { v.Photo = v.Header.Q("PersonPicture", (string)null); if (v.Photo == null) return; v.Stand = null; }
            var i = v.Photo.Q("PersonImage", (string)null); var pic = i == null ? null : i.TryCast<Image>(); bool has = false;
            if (i != null && i.resolvedStyle.display != DisplayStyle.None && i.layout.width > 4f) { var b = i.resolvedStyle.backgroundImage; has = (pic != null && (pic.image != null || pic.sprite != null || pic.vectorImage != null)) || b.texture != null || b.sprite != null || b.vectorImage != null || b.renderTexture != null; }
            if (has) v.Seeing = Time.realtimeSinceStartup; bool stand = !has && Time.realtimeSinceStartup - v.Seeing > 0.5f;
            if (stand && v.Stand == null) { v.Stand = new VisualElement { name = "FMWindowsPerson", pickingMode = PickingMode.Ignore }; var s = v.Stand.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; s.backgroundImage = new StyleBackground(Desk.Tex("person.png")); v.Photo.Add(v.Stand); }
            if (v.Stand != null) v.Stand.style.display = stand ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---- strength chart ----
        static void Panel(View v, VisualElement frame)
        {
            var c = new VisualElement { name = "FMWindowsChart", pickingMode = PickingMode.Ignore }; v.Chart = c; v.Look = Theme.Mode; c.style.flexDirection = FlexDirection.Row; c.style.alignItems = Align.Center; c.style.borderTopWidth = 1; c.style.borderTopColor = Theme.Line;
            var draw = new VisualElement { pickingMode = PickingMode.Ignore }; draw.style.width = 300; draw.style.alignSelf = Align.Stretch; draw.style.flexShrink = 0; c.Add(draw);
            draw.generateVisualContent = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<MeshGenerationContext>>(new Action<MeshGenerationContext>(m => { try { Draw(v, m, draw.layout.width, draw.layout.height); } catch { } }));
            for (int i = 0; i < Field.Length; i++) { var t = Bar.Text(Field[i].Name, 12); t.name = "axis" + i; t.style.position = Position.Absolute; t.style.width = 76; t.style.height = 30; t.style.unityTextAlign = TextAnchor.MiddleCenter; t.style.whiteSpace = WhiteSpace.Normal; draw.Add(t); Css.Apply(t, true); }
            var side = new VisualElement { pickingMode = PickingMode.Ignore }; side.style.flexGrow = 1; side.style.flexBasis = 0; side.style.marginLeft = 18; c.Add(side);
            v.Style = Bar.Text("", 19); v.Style.style.marginBottom = 8; side.Add(v.Style); Css.Apply(v.Style, true);
            var cols = new VisualElement { pickingMode = PickingMode.Ignore }; cols.style.flexDirection = FlexDirection.Row; side.Add(cols);
            for (int k = 0; k < 2; k++)
            {
                var col = new VisualElement { pickingMode = PickingMode.Ignore }; col.style.flexGrow = 1; col.style.flexBasis = 0; col.style.marginRight = 14; cols.Add(col);
                var h = Bar.Text(k == 0 ? "강점" : "보완할 점", 12.5f); h.style.color = k == 0 ? Up : Down; h.style.marginBottom = 5; col.Add(h); Css.Apply(h, true);
                for (int i = 0; i < 3; i++) { var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.style.flexDirection = FlexDirection.Row; r.style.justifyContent = Justify.SpaceBetween; r.style.alignItems = Align.Center; r.style.height = 27; r.style.marginBottom = 3; r.style.paddingLeft = 10; r.style.paddingRight = 10; r.style.borderLeftWidth = 3; r.style.borderLeftColor = k == 0 ? Up : Down; r.style.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.10f); Desk.Radius(r, 5); var n = Bar.Text("", 13); var a = Bar.Text("", 14); a.style.flexShrink = 0; r.Add(n); r.Add(a); col.Add(r); Css.Apply(n); Css.Apply(a, true); (k == 0 ? v.Good : v.Weak)[i] = r; }
            }
            frame.Add(c);
        }
        static Color Up => Theme.C(new Color(0.21f, 0.88f, 0.56f, 1f)); static Color Down => Theme.C(new Color(1f, 0.70f, 0.28f, 1f));
        static Vector2 At(int i, float r, float w, float h) { float t = -Mathf.PI / 2f + i * 2f * Mathf.PI / Field.Length; return new Vector2(w / 2f + r * Mathf.Cos(t), h / 2f + 4f + r * Mathf.Sin(t)); }
        static void Shape(Painter2D p, Func<int, float> r, float w, float h) { p.BeginPath(); for (int i = 0; i < Field.Length; i++) { var q = At(i, r(i), w, h); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); }
        static float Radius(float w, float h) => Mathf.Min(w * 0.34f, h * 0.5f - 30f);
        static void Draw(View v, MeshGenerationContext m, float w, float h)
        {
            if (v.Axes == null || !(w > 60f && h > 60f)) return; float R = Radius(w, h); var p = m.painter2D;
            for (int k = 4; k >= 1; k--) { float f = k / 4f; p.fillColor = k % 2 == 0 ? new Color(0.20f, 0.48f, 0.95f, 0.14f) : Theme.C(new Color(0.03f, 0.10f, 0.26f, 0.60f)); p.strokeColor = new Color(0.55f, 0.76f, 1f, k == 4 ? 0.55f : 0.20f); p.lineWidth = 1f; Shape(p, _ => R * f, w, h); p.Fill(FillRule.NonZero); p.Stroke(); }
            for (int i = 0; i < Field.Length; i++) { p.strokeColor = new Color(0.55f, 0.76f, 1f, 0.16f); p.BeginPath(); p.MoveTo(new Vector2(w / 2f, h / 2f + 4f)); p.LineTo(At(i, R, w, h)); p.Stroke(); }
            p.fillColor = new Color(0.20f, 0.72f, 1f, 0.42f); p.strokeColor = Theme.Light ? Theme.Accent : new Color(0.56f, 0.90f, 1f, 1f); p.lineWidth = 2f; Shape(p, i => R * Mathf.Clamp01(v.Axes[i] / 20f), w, h); p.Fill(FillRule.NonZero); p.Stroke();
            p.fillColor = Theme.C(Color.white); for (int i = 0; i < Field.Length; i++) { var q = At(i, R * Mathf.Clamp01(v.Axes[i] / 20f), w, h); p.BeginPath(); p.Arc(q, 3f, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree), ArcDirection.Clockwise); p.Fill(FillRule.NonZero); }
        }

        static readonly string[] Types = { "골을 노리는 공격 자원", "기회를 만드는 플레이메이커", "공을 다루는 테크니션", "빠르게 파고드는 스피드스타", "힘으로 버티는 피지컬형", "길목을 지키는 수비형", "팀을 이끄는 헌신형" };
        static void Numbers(View v)
        {
            var got = Attr.ValuesIn(v.Panel); if (got.Count < 8) return; string key = ""; foreach (var g in got) key += g.Name + g.Value + ColorUtility.ToHtmlStringRGB(g.C); float w = v.Chart.hierarchy[0].layout.width, h = v.Chart.hierarchy[0].layout.height; key += (int)w + "x" + (int)h; if (key == v.Seen || !(w > 60f)) return; v.Seen = key;
            float Of(string n) { foreach (var g in got) if (g.Name == n) return g.Value; return 0; }
            bool gk = got.Exists(g => g.Name == "반사 신경"); var field = gk ? Keeper : Field; if (gk) { var used = new List<string>(); foreach (var f in Keeper) used.AddRange(f.Of); if (got.FindAll(g => used.Contains(g.Name)).Count >= 8) got.RemoveAll(g => !used.Contains(g.Name)); }
            var ax = new float[Field.Length]; int known = 0; for (int i = 0; i < ax.Length; i++) { float s = 0; int n = 0; foreach (string a in field[i].Of) { float q = Of(a); if (q > 0) { s += q; n++; } } if (n > 0) known++; ax[i] = n == 0 ? 0 : s / n; }
            // Other languages have other names: then only the lists are shown.
            bool chart = known == ax.Length; v.Axes = chart ? ax : null; var draw = v.Chart.hierarchy[0]; draw.style.display = chart ? DisplayStyle.Flex : DisplayStyle.None; float R = Radius(w, h);
            for (int i = 0; i < ax.Length; i++) { var t = draw.hierarchy[i].Cast<Label>(); var q = At(i, R + 20f, w, h); q.x += Mathf.Cos(-Mathf.PI / 2f + i * 2f * Mathf.PI / ax.Length) * 14f; t.style.left = q.x - 38; t.style.top = q.y - 15; t.text = field[i].Name + " " + Mathf.RoundToInt(ax[i]); }
            int best = 0; for (int i = 1; i < ax.Length; i++) if (ax[i] > ax[best]) best = i; v.Style.text = chart ? (gk ? KeeperTypes : Types)[best] : "능력치 요약";
            got.Sort((a, b) => b.Value.CompareTo(a.Value)); for (int i = 0; i < 3; i++) { Fill(v.Good[i], got[i]); Fill(v.Weak[i], got[got.Count - 1 - i]); }
            draw.MarkDirtyRepaint();
        }
        static void Fill(VisualElement r, (string Name, float Value, Color C) x) { r.hierarchy[0].Cast<Label>().text = x.Name; var a = r.hierarchy[1].Cast<Label>(); a.text = Mathf.RoundToInt(x.Value).ToString(); a.style.color = x.C; }

        static void Undo(View v)
        {
            try
            {
                Forget(v); v.Panel.RemoveFromClassList(Mark); v.Chart.RemoveFromHierarchy(); if (v.Stand != null) v.Stand.RemoveFromHierarchy(); var n = StyleKeyword.Null;
                var gk = v.Attrs.Q("IsGoalkeeper", (string)null); if (gk != null) { void Free(VisualElement e, int d) { var s = e.style; s.width = n; s.minWidth = n; s.maxWidth = n; if (d == 0) { s.marginRight = n; s.marginLeft = n; s.flexGrow = n; s.flexShrink = n; s.flexBasis = n; } else for (int i = 0; i < e.hierarchy.childCount; i++) Free(e.hierarchy[i], d - 1); } Free(gk, 2); for (var e = gk.hierarchy.parent; e != null && e.Pointer != v.Attrs.Pointer; e = e.hierarchy.parent) { e.style.width = n; e.style.minWidth = n; e.style.maxWidth = n; } }
                foreach (var e in new[] { v.Header, v.Attrs, v.Roles, v.Info }) { var s = e.style; s.position = n; s.left = n; s.top = n; s.width = n; s.height = n; s.minWidth = n; s.maxWidth = n; }
                foreach (var t in v.Tiles) { var s = t.E.style; s.left = t.Was.x; s.top = t.Was.y; s.width = t.Was.width; s.height = t.Was.height; }
                v.Area.hierarchy.Remove(v.Header); v.Area.hierarchy.Insert(v.HeaderAt, v.Header);
            }
            catch (Exception e) { Plugin.L.LogWarning("player undo: " + e.Message); }
        }
    }
}
