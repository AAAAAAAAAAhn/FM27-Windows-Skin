using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // A player's page of the resource skin. The game gives the tiles below the attributes places that jump with the shape of the page, and a rule cannot ask where
    // they are: the skin fits them for the shapes it has with its side bar. With the taskbar the page has others, so here they are measured and set in line:
    // the small tiles and the season as wide together as the attributes, the career as wide as the facts.
    public static class Tiles
    {
        static readonly string[] Small = { "Happiness", "FItness", "PlayerForm", "PlayerTrainingOverview" };
        static readonly Dictionary<IntPtr, VisualElement> set = new Dictionary<IntPtr, VisualElement>(); static float next;

        public static void Tick(VisualElement root, bool on)
        {
            if (!on || root == null || root.panel == null) { if (set.Count > 0) { foreach (var e in set.Values) try { Free(e); } catch { } set.Clear(); } return; }
            if (!Look.Turn(ref next, Look.Old ? 0.05f : 0.2f)) return; var page = Look.Up(root, "PlayerReport"); if (page == null) { set.Clear(); return; }
            var sheet = page.Q("PlayerAttributesBlock", (string)null); if (sheet == null) return; Rect? main = null; VisualElement card = null;
            foreach (var x in new[] { sheet.Q((string)null, "player-attributes-block-min-width"), sheet.Q("frames-player-attributes-standard-and-min", (string)null), Mid(sheet) }) if (x != null && Seen(x) && x.resolvedStyle.position == Position.Absolute) { main = x.worldBound; card = x; break; }
            if (main == null || !(main.Value.width > 100f)) return; var m = main.Value; var row = new List<VisualElement>(); foreach (string n in Small) { var t = page.Q(n, (string)null); if (t != null && Seen(t)) row.Add(t); }
            if (row.Count > 0)
            {
                float k = Scale(row[0]), gap = 14f * k, w = (m.width - gap * (row.Count - 1)) / row.Count;
                for (int i = 0; i < row.Count; i++) { float x = m.x + i * (w + gap); Put(row[i].Q("TileBindingExpect", (string)null), x, w); Put(row[i].Q("GridElementControls", (string)null), x, w); }
            }
            var season = page.Q("PlayerSeasonStats", (string)null); var games = season == null ? null : Body(season); if (games != null) { Put(games, m.x, m.width); Tall(card, games.worldBound.y - m.y); }
            var facts = sheet.Q("InfoBlockFrame", (string)null); var career = page.Q("CareerStats", (string)null); if (facts == null || career == null || !Seen(facts) || !Seen(career)) return;
            var f = facts.worldBound; Put(Body(career), f.x, f.width); Put(career.Q("GridElementControls", (string)null), f.x, f.width);
        }
        static VisualElement Mid(VisualElement sheet) { var s = sheet.Q((string)null, "frames-player-attributes-full-block-size-mid-player-attributes-property-3-compact"); if (s == null) return null; for (int i = 0; i < s.hierarchy.childCount; i++) if (s.hierarchy[i].ClassListContains("bindable-switch-element")) return s.hierarchy[i]; return null; }
        static bool Seen(VisualElement e) => e.layout.width > 1f && e.resolvedStyle.display == DisplayStyle.Flex;
        static float Scale(VisualElement e) => e.layout.width > 1f ? e.worldBound.width / e.layout.width : 1f;
        // The one of the tile's contents that is on the screen.
        static VisualElement Body(VisualElement tile) { var l = UQueryExtensions.Query(tile, (string)null, "tile-content").ToList(); for (int i = 0; i < l.Count; i++) if (Seen(l[i])) return l[i]; return null; }
        static void Put(VisualElement e, float x, float width)
        {
            var p = e?.hierarchy.parent; if (p == null || !(p.layout.width > 0f)) return; float k = Scale(p); if (!(k > 0.05f)) return; float l = (x - p.worldBound.x) / k, w = width / k; var s = e.style;
            if (set.ContainsKey(e.Pointer) && s.left.keyword == StyleKeyword.Undefined && Mathf.Abs(s.left.value.value - l) < 0.6f && Mathf.Abs(s.width.value.value - w) < 0.6f) return;
            if (e.resolvedStyle.position != Position.Absolute) { s.position = Position.Absolute; s.top = 0; s.height = Length.Percent(100); }
            s.left = l; s.right = StyleKeyword.Auto; s.width = w; s.minWidth = 0; s.maxWidth = StyleKeyword.None; s.marginLeft = 0; s.marginRight = 0; set[e.Pointer] = e;
        }
        // The attributes end where the season begins.
        static void Tall(VisualElement e, float height)
        {
            float k = Scale(e), h = height / k - 9f; if (!(h > 200f)) return; var s = e.style; if (s.height.keyword == StyleKeyword.Undefined && Mathf.Abs(s.height.value.value - h) < 0.6f) return;
            s.height = h; s.bottom = StyleKeyword.Auto; set[e.Pointer] = e;
        }
        static void Free(VisualElement e) { var s = e.style; s.position = StyleKeyword.Null; s.bottom = s.top = s.left = s.right = s.width = s.height = s.minWidth = s.maxWidth = s.marginLeft = s.marginRight = StyleKeyword.Null; }
    }
}
