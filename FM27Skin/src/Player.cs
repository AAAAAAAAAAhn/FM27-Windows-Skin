using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Player screen, rearranged: a large picture and who he is on the left; attributes, the season and his state in the middle; the strength chart,
    // positions and roles beside them; strengths, facts and the career at the right edge.
    // Only places and sizes change; every part stays the game's own live element. The looks are in art/skin.css under .fmw-player.
    public static partial class Player
    {
        class View
        {
            public float LargeAt; public VisualElement Banner;
            public VisualElement Panel, Area, Header, Content, Block, Attrs, Roles, Info, Chart, Draw, Points, Photo, Stand, Season, Career, Ground, Layer, PicFrame, Pic, Where; public Label Places; public float PlacesAt; public readonly VisualElement[] Plates = new VisualElement[4]; public float Scale = 1f; public float Seeing = Time.realtimeSinceStartup; public Label Style; public readonly VisualElement[] Good = new VisualElement[3], Weak = new VisualElement[3];
            public readonly List<(VisualElement E, Rect Was)> Tiles = new List<(VisualElement, Rect)>(); public readonly List<VisualElement> Low = new List<VisualElement>(); public readonly Dictionary<string, float> Values = new Dictionary<string, float>(); public float[] Axes; public string Seen, Look; public int HeaderAt;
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
            if (!on || root == null || root.panel == null) { Show(); if (views.Count > 0) { foreach (var v in views) Undo(v); views.Clear(); } if (roomed.Count > 0) { foreach (var e in roomed) if (e.panel != null) Natural(e); roomed.Clear(); } return; }
            Cover(root, now);
            if (now > nextScan || covered != null)
            {
                nextScan = now + 0.15f; bool swept = false;
                // The game builds the areas below the header anew when their room changes size or the player changes. They are taken over where they are;
                // putting everything back first would change the room again, and so on without end.
                for (int i = views.Count - 1; i >= 0; i--)
                {
                    var v = views[i]; if (v.Panel.panel == null) { Forget(v); Bare(v); views.RemoveAt(i); continue; }
                    if (v.Header.panel == null || v.Layer.panel == null) { Undo(v); views.RemoveAt(i); swept = true; continue; }
                    if (Whole(v)) continue; v.Seen = null; try { Aside(v, now); if (Attach(v)) Core.L.LogInfo("player: areas built anew by the game, taken over"); } catch (Exception e) { Core.L.LogWarning("player attach: " + e.Message); }
                }
                if (swept) return;
                var panels = new List<VisualElement>(); var l = Look.Up(root, "ReportBody"); if (l != null) for (int i = 0; i < l.hierarchy.childCount; i++) panels.Add(l.hierarchy[i]); foreach (var w in Windows.All) if (w.P != null) panels.Add(w.P);
                foreach (var p in panels) if (p.name == "PlayerReport" && !views.Exists(v => v.Panel.Pointer == p.Pointer)) try { Adopt(p); } catch (Exception e) { Core.L.LogWarning("player: " + e.Message); }
            }
            foreach (var v in views) if (v.Block.panel != null && v.Attrs.panel != null && v.Header.panel != null) try { if (v.Look != Theme.Seal && v.Chart.hierarchy.parent != null) { var f = v.Chart.hierarchy.parent; Bare(v); v.Seen = null; Panel(v, f); } Layout(v); Photo(v); Numbers(v); Reports(v); Deals(v); Beside(v); Spider(v); } catch (Exception e) { Core.L.LogWarning("player layout: " + e.Message); }
        }

        // When the window changes its size the game lays the page out anew, three or four times, and its parts and ours stood in the wrong places meanwhile, one over the other.
        // So the page stays unseen from the change until it keeps its size and everything is taken over again (Tiles.cs does the same beside a resource skin).
        static VisualElement covered; static Vector2 screen, size; static int still; static float until, since;
        static void Cover(VisualElement root, float now)
        {
            var to = new Vector2(Screen.width, Screen.height); bool turn = screen != Vector2.zero && screen != to; screen = to; if (covered == null && !turn) return;
            var body = Look.Up(root, "ReportBody"); VisualElement page = null; for (int i = 0; body != null && i < body.hierarchy.childCount; i++) if (body.hierarchy[i].name == "PlayerReport") page = body.hierarchy[i]; body = page?.Q("CardContent", (string)null); if (body == null) { Show(); return; }  // the wallpaper hangs around it and stays
            var r = page.worldBound; var at = new Vector2(r.width, r.height); still = turn || (at - size).sqrMagnitude > 4f ? 0 : still + 1; size = at; if (covered == null) { until = now + 4f; since = now; }
            if (covered != null && (now > until || still > 2 && views.Exists(v => v.Panel.Pointer == page.Pointer && Whole(v)))) { if (Core.Debug.Value) Core.L.LogInfo("player: unseen for " + (now - since).ToString("0.0") + " s" + (now > until ? ", time over" : "")); Show(); return; }
            if (covered != null && covered.Pointer != body.Pointer) Show(); if (covered == null) { covered = body; body.style.opacity = 0f; }
        }
        static void Show() { if (covered != null) try { covered.style.opacity = StyleKeyword.Null; } catch { } covered = null; }
        static bool Whole(View v) { if (v.Block.panel == null || v.Attrs.panel == null || v.Roles.panel == null || v.Info.panel == null) return false; foreach (var t in v.Tiles) if (t.E.panel == null) return false; return true; }
        static void Adopt(VisualElement p)
        {
            var v = new View { Panel = p, Area = p.Q("GridSafeArea", (string)null), Header = p.Q("ReportHeader", (string)null), Content = p.Q("content-container", (string)null) };
            if (v.Area == null || v.Header == null || v.Content == null || float.IsNaN(v.Area.layout.width) || v.Area.layout.width < 600f || p.Q("PlayerAttributesBlock", (string)null) == null) return;
            Aside(v, Time.realtimeSinceStartup); if (!Attach(v)) return;
            foreach (var name in new[] { "FMWindowsLayer", "FMWindowsPlate" }) { var old = UQueryExtensions.Query(p, name, (string)null).ToList(); for (int i = 0; i < old.Count; i++) old[i].RemoveFromHierarchy(); }
            v.HeaderAt = v.Area.hierarchy.IndexOf(v.Header); p.AddToClassList(Mark);
            // What is added lies in a layer of its own, not between the parts the game counts and exchanges.
            v.Layer = new VisualElement { name = "FMWindowsLayer", pickingMode = PickingMode.Ignore }; var ls = v.Layer.style; ls.position = Position.Absolute; ls.left = 0; ls.top = 0; ls.right = 0; ls.bottom = 0; v.Area.hierarchy.Add(v.Layer); Panel(v, v.Layer); views.Add(v);
        }
        // Finds the parts of the game's grid. False while they are not all there and placed yet; then nothing of the view changes.
        static bool Attach(View v)
        {
            var block = v.Panel.Q("PlayerAttributesBlock", (string)null); if (block == null) return false;
            var frame = block.Q((string)null, "frames-player-attributes-full-block-size-max-rows"); var info = block.Q("InfoBlockFrame", (string)null); var main = block.Q("main-frame", (string)null); var field = block.Q("TechList", (string)null) ?? block.Q("MentalsFrame", (string)null);
            if (frame != null && (info == null || main == null || field == null)) Fill(frame); if (frame == null || info == null || main == null || field == null) return false;
            VisualElement Child(VisualElement e) { while (e != null && (e.hierarchy.parent == null || e.hierarchy.parent.Pointer != frame.Pointer)) e = e.hierarchy.parent; return e; }
            var roles = Child(main); var attrs = Child(field); info = Child(info); if (roles == null || attrs == null || info == null) return false;
            var tiles = new List<(VisualElement E, Rect Was)>(); var grid = block.hierarchy.parent; for (int i = 0; i < grid.hierarchy.childCount; i++) { var t = grid.hierarchy[i]; if (t.layout.width > 40f && t.resolvedStyle.display != DisplayStyle.None && (t.Pointer == block.Pointer || t.layout.y > block.layout.y + 100f)) tiles.Add((t, t.layout)); }
            if (tiles.Count < 3) return false;
            v.Block = block; v.Roles = roles; v.Attrs = attrs; v.Info = info; v.Season = v.Career = null; var had = new List<(VisualElement E, Rect Was)>(v.Tiles); v.Tiles.Clear(); v.Tiles.AddRange(tiles); v.Low.Clear();
            // A tile has the name of what it shows, and the player may show something else in its place: so the places go by their order on the game's grid, small ones, season, career.
            float X((VisualElement E, Rect Was) t) { int i = had.FindIndex(h => h.E.Pointer == t.E.Pointer); return i < 0 ? t.Was.x : had[i].Was.x; }
            float Wide((VisualElement E, Rect Was) t) { int i = had.FindIndex(h => h.E.Pointer == t.E.Pointer); return i < 0 ? t.Was.width : had[i].Was.width; }
            var row = tiles.FindAll(t => t.E.Pointer != block.Pointer); row.Sort((a, b) => X(a).CompareTo(X(b))); int n = row.Count;
            if (n < 4) { foreach (var t in row) if (t.E.name == "PlayerSeasonStats") v.Season = t.E; else if (t.E.name == "CareerStats") v.Career = t.E; else v.Low.Add(t.E); return true; }
            bool turned = Wide(row[n - 1]) > Wide(row[n - 2]) + 1f; v.Career = row[turned ? n - 2 : n - 1].E; v.Season = row[turned ? n - 1 : n - 2].E; for (int i = 0; i < n - 2; i++) v.Low.Add(row[(i + 2) % (n - 2)].E); return true;  // form and training first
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
        // In a narrow frame the game does not even build the parts it leaves out; ask for them, they are there at the next look.
        static void Fill(VisualElement frame)
        {
            var f = frame.TryCast<SI.Bindable.ExpandableContentElement>(); if (f == null) return;
            for (int i = 0; i < f.hierarchy.childCount; i++) { string n = f.hierarchy[i].name ?? ""; if (n.StartsWith("layout-divider") || n.StartsWith("AttributeSpider") || f.IsBound(i)) continue; f.Bind(i); f.ElementVisibilityChanged(i, true); if (f.hierarchy[i].resolvedStyle.display == DisplayStyle.None) f.hierarchy[i].style.display = DisplayStyle.Flex; }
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

        const float Side = 352f, Gap = 12f, Edge = 16f, Pad = 14f, WideAt = 1660f, HighAt = 880f;
        // A goalkeeper has more in the third column: his card is higher.
        static float List(View v) { var k = v.Attrs.Q("Goalkeeper", (string)null); return k != null && k.layout.width > 60f && UiFind.Visible(k) ? 482f : 452f; }
        // Four columns: who he is | attributes, season, state | chart, positions, roles | strengths, facts, career. Below the size they need, the whole screen is drawn smaller.
        static void Layout(View v)
        {
            var outer = v.Area.hierarchy.parent; float W0 = outer.layout.width, H0 = outer.layout.height; if (float.IsNaN(W0) || W0 < 600f || H0 < 400f) return;
            float k = Room(v);
            float W = W0 / k, H = H0 / k; if (Mathf.Abs(v.Area.layout.width - W) > 2f || Mathf.Abs(v.Area.layout.height - H) > 2f) return;  // the new size counts from the next frame
            var o = v.Block.hierarchy.parent.LocalToWorld(Vector2.zero); var a = v.Area.LocalToWorld(Vector2.zero); float sc = v.Area.worldBound.width / W, dx = (o.x - a.x) / sc, dy = (o.y - a.y) / sc;
            void At(VisualElement e, float x, float y, float w, float h) => Put(e, x - dx, y - dy, w, h);
            float extra = Mathf.Max(0f, W - 1866f), full = H - Edge * 2f, chartW = 330f + extra * 0.12f, factW = 300f + extra * 0.10f;
            float x0 = Edge + Side + Gap, x3 = W - Edge - factW, x2 = x3 - Gap - chartW, midW = x2 - Gap - x0;

            if (v.Area.hierarchy.IndexOf(v.Header) != v.Area.hierarchy.childCount - 1) v.Header.BringToFront(); Put(v.Header, Edge, Edge, Side, full); Large(v); Picture(v, full);
            At(v.Block, x0, Edge, W - Edge - x0, full);

            float top = 12f, attrs = midW - Pad * 2f, list = List(v), headH = top + list + 6f, rest = full - headH - Gap * (v.Low.Count > 0 ? 2 : 1), statH = v.Low.Count > 0 ? Mathf.Floor(rest / 2f) : rest;
            Keep(v); Others(v, true); foreach (var e in new[] { v.Attrs, v.Roles, v.Info }) if (Off(e.style.minWidth, 0f)) { e.style.minWidth = 0; e.style.maxWidth = StyleKeyword.None; }
            Put(v.Attrs, Pad, top, attrs, list); Columns(v, attrs);
            if (v.Season != null) At(v.Season, x0, Edge + headH + Gap, midW, statH);
            float lowY = Edge + headH + Gap + (v.Season == null ? 0f : statH + Gap), lowH = H - Edge - lowY, lowW = v.Low.Count == 0 ? 0f : (midW - Gap * (v.Low.Count - 1)) / v.Low.Count;
            for (int i = 0; i < v.Low.Count; i++) At(v.Low[i], x0 + i * (lowW + Gap), lowY, lowW, lowH);

            float rolesH = Mathf.Clamp(full * 0.42f, 370f, 470f), moreH = Mathf.Clamp(full * 0.2f, 154f, 214f), chartH = full - rolesH - moreH - Gap * 2f, bx = x2 - x0, fx = x3 - x0;
            Put(v.Chart, x2 + Pad, Edge + 12f + TabRow + 6f, chartW - Pad * 2f, chartH - 20f - TabRow - 6f); Hidden(v, x2 + Pad, Edge + 12f, chartW - Pad * 2f, chartH - 20f); Put(v.Roles, bx + Pad, chartH + Gap + 12f, chartW - Pad * 2f, rolesH - 24f);
            float careerH = v.Career == null ? 0f : 152f, infoH = full - (careerH > 0 ? careerH + Gap : 0f);
            Words(v); Put(v.Info, fx + Pad, 12f, factW - Pad * 2f, infoH - 24f);
            if (v.Career != null) At(v.Career, x3, H - Edge - careerH, factW, careerH);

            Plate(v, 0, x0, Edge, midW, headH); Plate(v, 1, x2, Edge, chartW, chartH); Plate(v, 2, x2, Edge + chartH + Gap, chartW, rolesH); Plate(v, 3, x2, H - Edge - moreH, chartW, moreH); Standing(v, x2 + Pad, H - Edge - moreH + 10f, chartW - Pad * 2f, moreH - 18f); Facts(v, x3, Edge, factW, infoH);
            Veil(v.Chart, hiddenTab || v.Seen == null); Veil(v.Points, v.Seen == null);
        }
        // The strong and weak points stand at the top of the card of the facts, as on the page of the resource skin.
        static void Words(View v)
        {
            var at = v.Info.Q("InfoBlockHeaderFrame", (string)null); var p = at?.hierarchy.parent; if (p == null || v.Points.hierarchy.parent != null && v.Points.hierarchy.parent.Pointer == p.Pointer) return;
            v.Points.RemoveFromHierarchy(); p.hierarchy.Insert(p.hierarchy.IndexOf(at), v.Points); var s = v.Points.style; s.alignSelf = Align.Stretch; s.flexGrow = 1; s.flexShrink = 1; s.flexBasis = 0; s.minHeight = 0; s.marginTop = 0; s.marginBottom = 8; s.overflow = Overflow.Hidden;
            var t = v.Info.Q("PlayerTraitsFrameList", (string)null); if (t != null) { var q = t.style; q.flexGrow = 0; q.flexShrink = 0; q.flexBasis = StyleKeyword.Auto; q.height = 106; q.overflow = Overflow.Hidden; }
        }
        // Parts inside may say of themselves that they are visible (numbers of other plugins do), so what is put away is also made see-through.
        static void Veil(VisualElement e, bool away)
        {
            if (e == null) return; var vis = away ? Visibility.Hidden : Visibility.Visible; if (e.style.visibility.keyword != StyleKeyword.Undefined || e.style.visibility.value != vis) e.style.visibility = vis;
            float o = away ? 0f : 1f; if (e.style.opacity.keyword != StyleKeyword.Undefined || e.style.opacity.value != o) e.style.opacity = o;
        }
        // On a wide screen the game puts its own attribute chart (AttributeSpiderChartExpanded) and dividers into the same frame; they would lie over the lists.
        static void Others(View v, bool away)
        {
            var f = v.Attrs.hierarchy.parent; if (f == null) return;
            for (int i = 0; i < f.hierarchy.childCount; i++)
            {
                var e = f.hierarchy[i]; if (e.Pointer == v.Attrs.Pointer || e.Pointer == v.Roles.Pointer || e.Pointer == v.Info.Pointer) continue;
                if (away) { Veil(e, true); if (e.style.display.keyword != StyleKeyword.Undefined || e.style.display.value != DisplayStyle.None) e.style.display = DisplayStyle.None; } else { e.style.display = StyleKeyword.Null; e.style.visibility = StyleKeyword.Null; e.style.opacity = StyleKeyword.Null; }
            }
        }
        // On a small screen the game picks a narrower arrangement with other parts. So the room is made first (more of it, drawn smaller), then the parts are looked for.
        static readonly List<VisualElement> roomed = new List<VisualElement>();
        static float Room(View v)
        {
            var o = v.Area.hierarchy.parent.layout; if (float.IsNaN(o.width) || o.width < 600f || o.height < 400f) return 1f;
            float k = Mathf.Clamp(Mathf.Min(o.width / WideAt, o.height / HighAt), 0.5f, 1f); if (k > 0.985f) k = 1f; Shrink(v, k, o.width, o.height);
            if (k != 1f && !roomed.Exists(e => e.Pointer == v.Area.Pointer)) { roomed.RemoveAll(e => e.panel == null); roomed.Add(v.Area); } return k;
        }
        // In the flow the header takes a third of a small screen, and the game then builds a short form of the attributes. It steps aside before the parts
        // are looked for. A page that never gets the long form (after three seconds) goes back to how the game draws it.
        static IntPtr waited; static float waitedAt; static bool waitedOut;
        static void Aside(View v, float now)
        {
            float k = Room(v); if (k == 1f) return; var o = v.Area.hierarchy.parent.layout; if (waited != v.Block?.Pointer && waited != v.Header.Pointer || now - waitedAt > 20f) { waited = v.Header.Pointer; waitedAt = now; waitedOut = false; }
            if (!waitedOut && now - waitedAt > 3f) { waitedOut = true; if (!Whole2(v)) Natural(v.Header); } if (waitedOut) return;
            Put(v.Header, Edge, Edge, Side, o.height / k - Edge * 2f); if (!roomed.Exists(e => e.Pointer == v.Header.Pointer)) roomed.Add(v.Header);
        }
        static bool Whole2(View v) => v.Block != null && Whole(v);
        // On a small screen the header has two shorter forms as well; the card needs the full one.
        static void Large(View v)
        {
            float now = Time.realtimeSinceStartup; if (now < v.LargeAt) return; v.LargeAt = now + 0.25f;
            foreach (var (name, shorter) in new[] { ("UseSmall", "report-player-banner-min"), ("UseStandard", "report-player-banner-mid") })
            {
                var e = v.Header.Q(name, (string)null); var w = e?.TryCast<SI.Bindable.BindableSwitchElement>(); var c = e?.Q(shorter, (string)null); if (w == null || c == null) continue; bool seen = true; for (var u = c; u != null && u.Pointer != e.Pointer; u = u.hierarchy.parent) if (u.resolvedStyle.display == DisplayStyle.None) seen = false; if (!seen) continue;
                w.SetVisible(w.IsVisible(0) ? 1 : 0); return;
            }
        }
        static void Shrink(View v, float k, float w, float h)
        {
            var s = v.Area.style; if (k == 1f) { if (v.Scale != 1f || s.scale.keyword == StyleKeyword.Undefined) { v.Scale = 1f; Natural(v.Area); } return; }
            if (v.Scale != k) { v.Scale = k; s.position = Position.Absolute; s.left = 0; s.top = 0; s.transformOrigin = new StyleTransformOrigin(new TransformOrigin(new Length(0f), new Length(0f), 0f)); s.scale = new StyleScale(new Scale(new Vector3(k, k, 1f))); }
            if (Off(s.width, w / k)) s.width = w / k; if (Off(s.height, h / k)) s.height = h / k;
        }
        static void Natural(VisualElement e) { var s = e.style; var n = StyleKeyword.Null; s.position = n; s.left = n; s.top = n; s.width = n; s.height = n; s.scale = n; s.transformOrigin = n; }
        // The grounds of the areas lie behind everything the game draws.
        static void Plate(View v, int i, float x, float y, float w, float h)
        {
            var p = v.Plates[i]; if (p == null) { p = v.Plates[i] = Ground(); v.Area.hierarchy.Insert(0, p); } Put(p, x, y, w, h);
        }
        static void Facts(View v, float x, float y, float w, float h) { if (v.Ground == null) { v.Ground = Ground(); v.Area.hierarchy.Insert(0, v.Ground); } Put(v.Ground, x, y, w, h); }
        static VisualElement Ground() { var p = new VisualElement { name = "FMWindowsPlate", pickingMode = PickingMode.Ignore }; p.AddToClassList("fmw-plate"); return p; }
        static void Picture(View v, float h)
        {
            if (v.Banner == null || v.Banner.panel == null) { v.Banner = v.Header.Q("report-player-banner-max", (string)null); if (v.Banner != null) NoPlaces(v); } Places(v);
            if (v.PicFrame == null || v.PicFrame.panel == null || v.Pic == null || v.Pic.panel == null) { v.PicFrame = v.Header.Q("PersonPictureFrame", (string)null); v.Pic = v.Header.Q("PersonPicture", (string)null); } var f = v.PicFrame; var p = v.Pic; if (f == null || p == null) return; float side = Mathf.Clamp(h - 500f, 150f, Side - 2f);
            // What the card says below the photo comes first: the photo gives way so that the row at the foot stays free.
            if (v.Banner != null && v.Banner.layout.height > 200f) side = Mathf.Clamp(Mathf.Round(h - v.Banner.layout.height - DealH - 24f), 180f, side); side = Mathf.Round(side * Taste.Player / 100f); if (Mathf.Abs(side - f.style.height.value.value) < 3f) side = f.style.height.value.value;
            // The game writes a margin inside the frame on the element itself; it would push the photo to the right, past the edge of the card.
            if (Off(f.style.paddingLeft, 0f)) { f.style.paddingLeft = 0f; f.style.paddingRight = 0f; }
            if (Off(f.style.height, side)) f.style.height = side; float pic = side - 16f; if (Off(p.style.width, pic)) p.style.width = pic; if (Off(p.style.height, pic)) p.style.height = pic;
        }
        // The game cuts a long list of positions off; the same words are shown here on as many lines as they need.
        static void Places(View v)
        {
            float now = Time.realtimeSinceStartup; if (now < v.PlacesAt) return; v.PlacesAt = now + 0.2f;
            if (v.Where == null || v.Where.panel == null || v.Places == null || v.Places.panel == null || v.Places.name != "FMWindowsPlaces" + Theme.Seal)
            {
                NoPlaces(v); var cell = (v.Banner ?? v.Header).Q("data_display-cell-standard-regular-1", (string)null); var t = cell == null || cell.hierarchy.childCount == 0 ? null : cell.Q("text", (string)null); if (t == null || t.TryCast<TextElement>() == null) return;
                v.Where = t; var l = v.Places = Ui.Text("", 14); l.name = "FMWindowsPlaces" + Theme.Seal; var s = l.style; s.whiteSpace = WhiteSpace.Normal; s.width = Side - 34f; s.paddingLeft = 0; s.paddingRight = 0; s.paddingTop = 2; s.paddingBottom = 2; s.marginLeft = 0; s.unityTextAlign = TextAnchor.UpperLeft; cell.hierarchy[0].style.display = DisplayStyle.None; cell.hierarchy.Add(l); Css.Apply(l);
            }
            string text = v.Where.Cast<TextElement>().text ?? ""; if (v.Places.text != text) v.Places.text = text;
            // A long name puts the number behind it on a second line; the row does not grow by itself, so the next one moves down.
            var mine = v.Places.hierarchy.parent.hierarchy.parent; var row = NameRow(v); if (row == null) return; float low = 0f; for (int i = 0; i < row.hierarchy.childCount; i++) { var r = row.hierarchy[i].layout; if (!float.IsNaN(r.yMax)) low = Mathf.Max(low, r.yMax - row.layout.height); } if (low < 1f || low > 60f) low = 0f; if (Off(mine.style.marginTop, low)) mine.style.marginTop = low;
        }
        static VisualElement NameRow(View v) { var mine = v.Places == null || v.Places.hierarchy.parent == null ? null : v.Places.hierarchy.parent.hierarchy.parent; var col = mine == null ? null : mine.hierarchy.parent; int at = col == null ? 0 : col.hierarchy.IndexOf(mine); return at > 0 ? col.hierarchy[at - 1] : null; }
        static void NoPlaces(View v) { if (v.Places == null) return; if (v.Places.hierarchy.parent != null && v.Places.hierarchy.parent.hierarchy.parent != null) v.Places.hierarchy.parent.hierarchy.parent.style.marginTop = StyleKeyword.Null; var cell = v.Places.hierarchy.parent; v.Places.RemoveFromHierarchy(); if (cell != null && cell.hierarchy.childCount > 0) cell.hierarchy[0].style.display = StyleKeyword.Null; v.Places = null; v.Where = null; }
        static void Bare(View v) { NoWeb(v); NoReport(v); NoDeal(v); NoFigures(v); NoStanding(v); v.Chart.RemoveFromHierarchy(); v.Points.RemoveFromHierarchy(); if (v.Info != null) { var t = v.Info.Q("PlayerTraitsFrameList", (string)null); if (t != null) { var q = t.style; var n = StyleKeyword.Null; q.flexGrow = n; q.flexShrink = n; q.flexBasis = n; q.height = n; q.overflow = n; } } for (int i = 0; i < v.Plates.Length; i++) { if (v.Plates[i] != null) v.Plates[i].RemoveFromHierarchy(); v.Plates[i] = null; } if (v.Ground != null) { v.Ground.RemoveFromHierarchy(); v.Ground = null; } }

        // A player without a photo gets the head-and-shoulders picture.
        static void Photo(View v)
        {
            if (v.Photo == null || v.Photo.panel == null) { v.Photo = v.Header.Q("PersonPicture", (string)null); if (v.Photo == null) return; v.Stand = null; }
            var i = v.Photo.Q("PersonImage", (string)null); var pic = i == null ? null : i.TryCast<Image>(); bool has = false;
            if (i != null && i.resolvedStyle.display != DisplayStyle.None && i.layout.width > 4f) { var b = i.resolvedStyle.backgroundImage; has = (pic != null && (pic.image != null || pic.sprite != null || pic.vectorImage != null)) || b.texture != null || b.sprite != null || b.vectorImage != null || b.renderTexture != null; }
            if (has) v.Seeing = Time.realtimeSinceStartup; bool stand = !has && Time.realtimeSinceStartup - v.Seeing > 0.5f;
            if (stand && v.Stand == null) { v.Stand = new VisualElement { name = "FMWindowsPerson", pickingMode = PickingMode.Ignore }; var s = v.Stand.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; s.backgroundImage = new StyleBackground(Ui.Tex("person.png")); v.Photo.Add(v.Stand); }
            if (v.Stand != null) v.Stand.style.display = stand ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---- strength chart ----
        static void Panel(View v, VisualElement frame)
        {
            var c = new VisualElement { name = "FMWindowsChart", pickingMode = PickingMode.Ignore }; v.Chart = c; v.Look = Theme.Seal;
            v.Style = Ui.Text("", 16); v.Style.style.height = 24; v.Style.style.flexShrink = 0; v.Style.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(v.Style); Css.Apply(v.Style, true);
            var draw = new VisualElement { pickingMode = PickingMode.Ignore }; draw.style.flexGrow = 1; draw.style.flexBasis = 0; draw.style.alignSelf = Align.Stretch; c.Add(draw); v.Draw = draw;
            draw.generateVisualContent = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<MeshGenerationContext>>(new Action<MeshGenerationContext>(m => { try { Draw(v, m, draw.layout.width, draw.layout.height); } catch { } }));
            for (int i = 0; i < Field.Length; i++) { var t = Ui.Text(Field[i].Name, Sizes.Fit(12)); t.name = "axis" + i; t.style.position = Position.Absolute; t.style.width = 76; t.style.height = 30; t.style.unityTextAlign = TextAnchor.MiddleCenter; t.style.whiteSpace = WhiteSpace.Normal; draw.Add(t); Css.Apply(t, true); }
            var cols = new VisualElement { name = "FMWindowsPoints", pickingMode = PickingMode.Ignore }; v.Points = cols;
            for (int k = 0; k < 2; k++)
            {
                var col = new VisualElement { pickingMode = PickingMode.Ignore }; col.style.flexShrink = 0; col.style.marginBottom = 5; cols.Add(col);
                var h = Ui.Text(k == 0 ? "강점" : "보완할 점", 12.5f); h.style.color = k == 0 ? Up : Down; h.style.height = 18; h.style.paddingTop = 0; h.style.paddingBottom = 0; h.style.marginBottom = 2; col.Add(h); Css.Apply(h, true);
                for (int i = 0; i < 3; i++) { var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.style.height = 21; r.style.marginBottom = 2; r.style.paddingLeft = 10; r.style.paddingRight = 10; r.style.borderLeftWidth = 3; r.style.borderLeftColor = k == 0 ? Up : Down; r.style.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.10f); Ui.Radius(r, 5); var n = Ui.Text("", 13); var a = Ui.Text("", 14); a.style.flexShrink = 0; a.style.width = 30; r.Add(a); r.Add(n);  // the number first: other plugins keep buttons at the right edge
                     col.Add(r); Css.Apply(n); Css.Apply(a, true); (k == 0 ? v.Good : v.Weak)[i] = r; }
            }
            frame.Add(c);
        }
        static Color Up => Theme.C(new Color(0.21f, 0.88f, 0.56f, 1f)); static Color Down => Theme.C(new Color(1f, 0.70f, 0.28f, 1f));
        static Vector2 At(int i, float r, float w, float h) { float t = -Mathf.PI / 2f + i * 2f * Mathf.PI / Field.Length; return new Vector2(w / 2f + r * Mathf.Cos(t), h / 2f + 4f + r * Mathf.Sin(t)); }
        static void Shape(Painter2D p, Func<int, float> r, float w, float h) { p.BeginPath(); for (int i = 0; i < Field.Length; i++) { var q = At(i, r(i), w, h); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); }
        static float Radius(float w, float h) => Mathf.Min(w * 0.31f, h * 0.5f - 34f);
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
            var got = Attr.ValuesIn(v.Panel); if (got.Count < 8) return; string key = ""; foreach (var g in got) key += g.Name + g.Value + ColorUtility.ToHtmlStringRGB(g.C); float w = v.Draw.layout.width, h = v.Draw.layout.height; key += (int)w + "x" + (int)h; if (key == v.Seen || !(w > 60f)) return; v.Seen = key;
            float Of(string n) { foreach (var g in got) if (g.Name == n) return g.Value; return 0; }
            bool gk = got.Exists(g => g.Name == "반사 신경"); var field = gk ? Keeper : Field; if (gk) { var used = new List<string>(); foreach (var f in Keeper) used.AddRange(f.Of); if (got.FindAll(g => used.Contains(g.Name)).Count >= 8) got.RemoveAll(g => !used.Contains(g.Name)); }
            var ax = new float[Field.Length]; int known = 0; for (int i = 0; i < ax.Length; i++) { float s = 0; int n = 0; foreach (string a in field[i].Of) { float q = Of(a); if (q > 0) { s += q; n++; } } if (n > 0) known++; ax[i] = n == 0 ? 0 : s / n; }
            // Other languages have other names: then only the lists are shown.
            bool chart = known == ax.Length; v.Axes = chart ? ax : null; var draw = v.Draw; draw.style.display = chart ? DisplayStyle.Flex : DisplayStyle.None; float R = Radius(w, h);
            for (int i = 0; i < ax.Length; i++) { var t = draw.hierarchy[i].Cast<Label>(); var q = At(i, R + 20f, w, h); q.x += Mathf.Cos(-Mathf.PI / 2f + i * 2f * Mathf.PI / ax.Length) * 14f; t.style.left = q.x - 38; t.style.top = q.y - 15; t.text = field[i].Name + " " + Mathf.RoundToInt(ax[i]); }
            int best = 0; for (int i = 1; i < ax.Length; i++) if (ax[i] > ax[best]) best = i; v.Style.text = chart ? (gk ? KeeperTypes : Types)[best] : "능력치 요약";
            got.Sort((a, b) => b.Value.CompareTo(a.Value)); for (int i = 0; i < 3; i++) { Fill(v.Good[i], got[i]); Fill(v.Weak[i], got[got.Count - 1 - i]); }
            draw.MarkDirtyRepaint();
        }
        static void Fill(VisualElement r, (string Name, float Value, Color C) x) { r.hierarchy[1].Cast<Label>().text = x.Name; var a = r.hierarchy[0].Cast<Label>(); a.text = Mathf.RoundToInt(x.Value).ToString(); a.style.color = x.C; }

        static void Undo(View v)
        {
            try
            {
                Forget(v); Others(v, false); v.Panel.RemoveFromClassList(Mark); Bare(v); v.Scale = 1f; Natural(v.Area); v.Layer.RemoveFromHierarchy(); if (v.Stand != null) v.Stand.RemoveFromHierarchy(); var n = StyleKeyword.Null;
                var gk = v.Attrs.Q("IsGoalkeeper", (string)null); if (gk != null) { void Free(VisualElement e, int d) { var s = e.style; s.width = n; s.minWidth = n; s.maxWidth = n; if (d == 0) { s.marginRight = n; s.marginLeft = n; s.flexGrow = n; s.flexShrink = n; s.flexBasis = n; } else for (int i = 0; i < e.hierarchy.childCount; i++) Free(e.hierarchy[i], d - 1); } Free(gk, 2); for (var e = gk.hierarchy.parent; e != null && e.Pointer != v.Attrs.Pointer; e = e.hierarchy.parent) { e.style.width = n; e.style.minWidth = n; e.style.maxWidth = n; } }
                foreach (var e in new[] { v.Header, v.Attrs, v.Roles, v.Info }) { var s = e.style; s.position = n; s.left = n; s.top = n; s.width = n; s.height = n; s.minWidth = n; s.maxWidth = n; s.visibility = n; s.opacity = n; }
                foreach (var name in new[] { "PersonPictureFrame", "PersonPicture" }) { var e = v.Header.Q(name, (string)null); if (e != null) { e.style.width = n; e.style.height = n; e.style.paddingLeft = n; e.style.paddingRight = n; } } NoPlaces(v);
                foreach (var t in v.Tiles) { var s = t.E.style; s.visibility = n; s.opacity = n; s.left = t.Was.x; s.top = t.Was.y; s.width = t.Was.width; s.height = t.Was.height; }
                v.Area.hierarchy.Remove(v.Header); v.Area.hierarchy.Insert(v.HeaderAt, v.Header);
            }
            catch (Exception e) { Core.L.LogWarning("player undo: " + e.Message); }
        }
    }
}
