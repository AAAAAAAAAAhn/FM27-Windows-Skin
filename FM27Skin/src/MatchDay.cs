using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Match day: the 2D pitch moves to the top of the screen and grows, the row of small panels that was above it goes below.
    // Panels the game has put somewhere else (its own tabs, own arrangements) are left where they are.
    public static class MatchDay
    {
        static readonly List<(VisualElement E, Rect Was, Rect Now)> moved = new List<(VisualElement, Rect, Rect)>(); static float next;

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup;
            if (!on || root == null || root.panel == null) { Undo(); Narrow(later); report = null; foreach (var e in tinted) try { Plain(e); } catch { } tinted.Clear(); return; }
            if (Look.Turn(ref next, 0.25f))
            {
                Board(root); Strip(root); Signs(root); Report(root); var body = Look.Up(root, "OverviewPrototype"); var hero = body == null ? null : body.Q("MatchViewer", (string)null);
                if (hero == null || hero.hierarchy.parent == null) { Undo(); return; }
                if (moved.Exists(m => m.E.panel == null)) moved.Clear();
                if (moved.Count == 0) try { Find(hero); Edges(hero.hierarchy.parent); } catch (Exception e) { Core.L.LogWarning("match: " + e.Message); }
            }
            foreach (var l in new[] { edges, later }) foreach (var w in l) { var s = w.E.style; if (Mathf.Abs(s.left.value.value - w.Was.x) < 0.5f && Mathf.Abs(s.width.value.value - w.Was.width) < 0.5f) { s.left = w.Now.x; s.width = w.Now.width; } }
            for (int i = moved.Count - 1; i >= 0; i--)
            {
                var m = moved[i]; var s = m.E.style; float top = s.top.keyword == StyleKeyword.Undefined ? s.top.value.value : float.NaN, h = s.height.keyword == StyleKeyword.Undefined ? s.height.value.value : float.NaN;
                if (Mathf.Abs(top - m.Now.y) < 0.5f && Mathf.Abs(h - m.Now.height) < 0.5f) continue;
                if (!(Mathf.Abs(top - m.Was.y) < 0.5f && Mathf.Abs(h - m.Was.height) < 0.5f)) { Undo(); next = now + 0.4f; return; }  // the game has a new arrangement
                s.top = m.Now.y; s.height = m.Now.height;
            }
        }

        // The row of players: every card gets the colour of its position on top and a darker foot for condition, rating and mood.
        static readonly List<VisualElement> tinted = new List<VisualElement>();
        static Color Tint(string p)
        {
            if (p.StartsWith("GK")) return new Color(0.42f, 0.49f, 0.68f, 1f); if (p.StartsWith("DM")) return new Color(0.09f, 0.63f, 0.37f, 1f); if (p.StartsWith("D") || p.StartsWith("WB")) return new Color(0.04f, 0.58f, 0.68f, 1f);
            if (p.StartsWith("AM")) return new Color(0.48f, 0.27f, 0.90f, 1f); if (p.StartsWith("M")) return new Color(0.12f, 0.44f, 0.92f, 1f); if (p.StartsWith("ST")) return new Color(0.89f, 0.25f, 0.49f, 1f); return new Color(0.16f, 0.32f, 0.62f, 1f);
        }
        // Going through all the cards takes 2 to 7 ms, so between two such walks only the titles found by the last one are looked at.
        static readonly List<VisualElement> titles = new List<VisualElement>(); static float walk, fresh; static VisualElement seen;
        static void Title(VisualElement e)
        {
            var t = e.Q("text", (string)null)?.TryCast<TextElement>(); var head = e.hierarchy.parent?.hierarchy.parent; if (t == null || head == null) return;
            var c = Tint((t.text ?? "").Trim()); if (head.style.backgroundColor.value != c) { head.style.backgroundColor = c; Keep(head); }
            if (Theme.Light && t.style.color.keyword != StyleKeyword.Undefined) t.style.color = Color.white;
            var card = head.hierarchy.parent; if (card != null && card.name == "Player Info" && card.style.backgroundColor.keyword != StyleKeyword.Undefined) { card.style.backgroundColor = Color.clear; Keep(card); }
        }
        static void Strip(VisualElement root)
        {
            tinted.RemoveAll(e => e.panel == null); var o = Look.Up(root, "OverviewPrototype"); var list = o == null ? null : o.Q("PlayersList", (string)null); if (list == null) return;
            float now = Time.realtimeSinceStartup; if (now < walk && titles.Count > 0 && titles.TrueForAll(e => e.panel != null)) { foreach (var e in titles) Title(e); return; } if (seen == null || seen.Pointer != list.Pointer) { seen = list; fresh = now + 12f; } walk = now + (now < fresh ? 0f : 1.5f); titles.Clear();  // while the cards of a match that begins are being filled, every one is looked at each time
            Ui.Each(list, e =>
            {
                if (e.name == "PosTitleSwitch")
                {
                    titles.Add(e); Title(e);
                }
                else if (e.name == "Background" && e.hierarchy.parent != null)
                {
                    var foot = e.hierarchy.parent.hierarchy.parent; if (foot == null || foot.style.backgroundColor.value == Foot) return; var s = foot.style;
                    s.backgroundColor = Foot; s.marginLeft = -8; s.marginRight = -8; s.marginBottom = -8; s.paddingLeft = 9; s.paddingRight = 9; s.height = 36; s.justifyContent = Justify.Center; Keep(foot);
                }
            }, 0, 60);
        }
        static Color Foot => Theme.Light ? new Color(0.80f, 0.89f, 0.98f, 0.9f) : Theme.C(new Color(0.01f, 0.04f, 0.12f, 0.62f));
        static void Keep(VisualElement e) { if (!tinted.Exists(x => x.Pointer == e.Pointer)) tinted.Add(e); }
        static void Plain(VisualElement e) { var s = e.style; var n = StyleKeyword.Null; s.backgroundColor = n; s.marginLeft = n; s.marginRight = n; s.marginBottom = n; s.paddingLeft = n; s.paddingRight = n; s.height = n; s.justifyContent = n; }

        // The names over the players on the 3D pitch stand on a dark plate in both themes.
        static VisualElement plates;
        static void Signs(VisualElement root)
        {
            if (!Theme.Light) return; if (plates == null || plates.panel == null) { plates = null; var all = root.panel.visualTree; for (int i = 0; i < all.hierarchy.childCount; i++) if (all.hierarchy[i].name.StartsWith("PlayerBillboards")) plates = all.hierarchy[i]; if (plates == null) return; }
            Ui.Each(plates, e => { if (e.TryCast<TextElement>() != null && e.style.color.keyword != StyleKeyword.Undefined) e.style.color = Color.white; });
        }

        // The scoreboard: the game paints it white from code, whatever the style sheet says.
        static readonly Color Dark = new Color(0.024f, 0.082f, 0.20f, 1f), Clock = new Color(0.122f, 0.435f, 0.922f, 1f);
        static void Board(VisualElement root)
        {
            foreach (string layer in new[] { "OverviewHeader", "ContinuePanel" })
            {
                var h = Look.Up(root, layer); if (h == null) continue; var sc = h.Q("Scores", (string)null); if (sc == null) continue; Paint(sc, Dark);
                var t = h.Q("Time", (string)null); if (t != null) Paint(t.TryCast<TextElement>() != null ? t.hierarchy.parent : t, Clock);
            }
        }
        static void Paint(VisualElement e, Color c)
        {
            if (e == null) return; if (e.style.backgroundColor.value != c) e.style.backgroundColor = c;
            void Text(VisualElement x) { if (x.TryCast<TextElement>() != null && x.style.color.value != Color.white) x.style.color = Color.white; for (int i = 0; i < x.hierarchy.childCount; i++) Text(x.hierarchy[i]); }
            Text(e);
        }

        static void Find(VisualElement hero)
        {
            var g = hero.hierarchy.parent; var H = Inline(hero); if (H.width < 600f || H.height < 150f) return; var up = new List<(VisualElement, Rect)>(); float top = H.y;
            for (int i = 0; i < g.hierarchy.childCount; i++) { var e = g.hierarchy[i]; if (e.Pointer == hero.Pointer || e.resolvedStyle.display == DisplayStyle.None) continue; var r = Inline(e); if (r.width < 60f || r.x < H.x - 4f || r.xMax > H.xMax + 4f || r.yMax > H.y + 4f) continue; up.Add((e, r)); top = Mathf.Min(top, r.y); }
            if (up.Count < 2) return; float gap = H.y - Mathf.Max(up[0].Item2.yMax, up[up.Count - 1].Item2.yMax), all = H.yMax - top; foreach (var u in up) if (Mathf.Abs(u.Item2.y - top) > 3f || Mathf.Abs(u.Item2.height - up[0].Item2.height) > 3f) return;
            float big = Mathf.Round((all - gap) * 0.60f), low = all - gap - big; if (low < 200f) return;
            moved.Add((hero, H, new Rect(H.x, top, H.width, big))); foreach (var u in up) moved.Add((u.Item1, u.Item2, new Rect(u.Item2.x, top + big + gap, u.Item2.width, low)));
            foreach (var m in moved) { m.E.style.top = m.Now.y; m.E.style.height = m.Now.height; }
        }
        // On a wide screen two panels are narrower than the ones above them; they get the same edges.
        static readonly List<(VisualElement E, Rect Was, Rect Now)> edges = new List<(VisualElement, Rect, Rect)>();
        static void Edges(VisualElement g)
        {
            Line(g, edges);
        }
        // The report of half time and full time has the same panels on a screen of its own.
        static readonly List<(VisualElement E, Rect Was, Rect Now)> later = new List<(VisualElement, Rect, Rect)>(); static VisualElement report; static float ask;
        static void Report(VisualElement root)
        {
            if (Look.Up(root, "ContinuePanel") == null) { report = null; later.Clear(); return; } float now = Time.realtimeSinceStartup;
            if (report == null || report.panel == null) { if (now < ask) return; ask = now + 0.5f; report = null; foreach (string n in new[] { "LatestScores", "LiveTable", "MatchMomentum" }) { var e = root.Q(n, (string)null); if (e != null && e.hierarchy.parent != null && e.layout.width > 100f) { report = e.hierarchy.parent; break; } } }
            if (report != null && (later.Count == 0 || later.Exists(m => m.E.panel == null))) Line(report, later);
        }
        static void Line(VisualElement g, List<(VisualElement E, Rect Was, Rect Now)> edges)
        {
            // Whatever panel the player has put there (momentum, scores, the table as it stands): one that shares an edge with the wider panel above it gets that one's width.
            edges.Clear(); for (int k = 0; k < g.hierarchy.childCount; k++)
            {
                var e = g.hierarchy[k]; if (e.resolvedStyle.display == DisplayStyle.None || moved.Exists(m => m.E.Pointer == e.Pointer)) continue; var r = Inline(e); if (r.width < 200f || r.height < 60f) continue; Rect best = default;
                for (int i = 0; i < g.hierarchy.childCount; i++) { var o = g.hierarchy[i]; if (o.Pointer == e.Pointer || o.resolvedStyle.display == DisplayStyle.None) continue; var q = Inline(o); if (q.yMax > r.y + 4f || q.x > r.x + 2f || q.xMax < r.xMax - 2f || q.width < r.width + 8f || q.width > r.width * 1.6f) continue; if (q.yMax > best.yMax) best = q; }
                if (best.width > 0f && (Mathf.Abs(best.x - r.x) < 4f || Mathf.Abs(best.xMax - r.xMax) < 4f)) { edges.Add((e, r, new Rect(best.x, r.y, best.width, r.height))); e.style.left = best.x; e.style.width = best.width; }
            }
        }
        static Rect Inline(VisualElement e) { var s = e.style; float V(StyleLength l, float d) => l.keyword == StyleKeyword.Undefined && l.value.unit == LengthUnit.Pixel && l.value.value > 0f ? l.value.value : d; var r = e.layout; return new Rect(V(s.left, r.x), V(s.top, r.y), V(s.width, r.width), V(s.height, r.height)); }
        static void Undo() { foreach (var m in moved) try { if (m.E.panel != null && Mathf.Abs(m.E.style.top.value.value - m.Now.y) < 0.5f) { m.E.style.top = m.Was.y; m.E.style.height = m.Was.height; } } catch { } moved.Clear(); Narrow(edges); }
        static void Narrow(List<(VisualElement E, Rect Was, Rect Now)> l) { foreach (var w in l) try { if (w.E.panel != null && Mathf.Abs(w.E.style.width.value.value - w.Now.width) < 0.5f) { w.E.style.left = w.Was.x; w.E.style.width = w.Was.width; } } catch { } l.Clear(); }
    }
}
