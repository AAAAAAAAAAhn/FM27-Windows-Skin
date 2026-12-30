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
            if (!on || root == null || root.panel == null) { Show(); if (set.Count > 0) { foreach (var e in set.Values) try { Free(e); } catch { } set.Clear(); } return; }
            Cover(root);
            if (covered.Count == 0 && !Look.Turn(ref next, Look.Old ? 0.05f : 0.2f)) return; var page = Look.Up(root, "PlayerReport"); if (page == null) { set.Clear(); return; }
            var sheet = page.Q("PlayerAttributesBlock", (string)null); if (sheet == null) return; try { Told(sheet); } catch (Exception e) { Core.L.LogWarning("hidden: " + e.Message); } Rect? main = null; VisualElement card = null;
            foreach (var x in new[] { sheet.Q((string)null, "player-attributes-block-min-width"), sheet.Q("frames-player-attributes-standard-and-min", (string)null), Mid(sheet) }) if (x != null && Seen(x) && x.resolvedStyle.position == Position.Absolute) { main = x.worldBound; card = x; break; }
            if (main == null || !(main.Value.width > 100f)) return; var m = main.Value; var row = new List<VisualElement>(); VisualElement season = null, career = null; Slots(page, sheet, row, ref season, ref career);
            if (row.Count > 0)
            {
                float k = Scale(row[0]), gap = 14f * k, w = (m.width - gap * (row.Count - 1)) / row.Count;
                for (int i = 0; i < row.Count; i++) { float x = m.x + i * (w + gap); Put((Ours(row[i]) ? row[i].Q("TileBindingExpect", (string)null) : null) ?? Room(row[i]), x, w); Change(row[i], x, w); Low(row[i]); }
            }
            var games = season == null ? null : season.name == "PlayerSeasonStats" ? Body(season) : Room(season); if (games != null) { Put(games, m.x, m.width); if (season.name != "PlayerSeasonStats") { games.style.top = Length.Percent(-105); Low(season, false); } Tall(card, games.worldBound.y - m.y); card.EnableInClassList("fwn-tall", card.layout.height > 636f); }
            var facts = sheet.Q("InfoBlockFrame", (string)null); if (facts == null || career == null || !Seen(facts) || !Seen(career)) return;
            var f = facts.worldBound; var past = career.name == "CareerStats" ? Body(career) : Room(career); Put(past, f.x, f.width); if (past != null && facts.resolvedStyle.position == Position.Absolute && past.worldBound.y > f.y) Tall(facts, past.worldBound.y - f.y); Change(career, f.x, f.width); if (career.name != "CareerStats") Low(career, false); Fit(page, sheet, facts);
        }
        // When the window changes its size the game lays the page out anew, three or four times, and what is new is drawn once before it can be set in line: for a moment the career
        // lay over the card beside it. So the tiles stay unseen from the change until the page keeps its size and they stand in their places.
        static readonly List<VisualElement> covered = new List<VisualElement>(); static Vector2 screen, size; static int still; static float until;
        static void Cover(VisualElement root)
        {
            var now = new Vector2(Screen.width, Screen.height); var page = Look.Up(root, "PlayerReport"); if (page == null || page.panel == null) { Show(); screen = now; size = Vector2.zero; return; }
            var r = page.worldBound; var to = new Vector2(r.width, r.height); bool turn = screen != Vector2.zero && screen != now, grew = size != Vector2.zero && (size - to).sqrMagnitude > 4f; screen = now; size = to;
            if (turn || grew) { still = 0; if (covered.Count == 0) until = Time.realtimeSinceStartup + 4f; } else if (covered.Count == 0) return; else still++;
            if (still >= 2 && Set(page) || Time.realtimeSinceStartup > until) { Show(); return; }
            var grid = Grid(page.Q("PlayerAttributesBlock", (string)null)); if (grid == null) return;
            for (int i = 0; i < grid.hierarchy.childCount; i++) { var t = grid.hierarchy[i]; if (!t.ClassListContains("si-tile") || t.name == "PlayerAttributesBlock" || t.style.opacity.keyword == StyleKeyword.Undefined && t.style.opacity.value == 0f) continue; t.style.opacity = 0f; covered.Add(t); }
        }
        static void Show() { foreach (var t in covered) try { t.style.opacity = StyleKeyword.Null; } catch { } covered.Clear(); }
        // Whether what the tiles of the season and the career show has been set in line.
        static bool Set(VisualElement page) { foreach (string n in new[] { "PlayerSeasonStats", "CareerStats" }) { var t = page.Q(n, (string)null); if (t == null || !Seen(t)) continue; var b = Body(t); if (b == null || !set.ContainsKey(b.Pointer) && !(Room(t) is VisualElement m && set.ContainsKey(m.Pointer))) return false; } return true; }
        static VisualElement Grid(VisualElement sheet) { while (sheet != null && !sheet.ClassListContains("si-tile")) sheet = sheet.hierarchy.parent; return sheet?.hierarchy.parent; }
        // The player may put other tiles in these places (the arrow in the corner of a tile), and a tile carries the name of what it shows. So they are taken by their order on the
        // game's grid: the last two are the season and the career (the wider one is the season, in the smallest arrangement it comes last), the rest are the small ones.
        static void Slots(VisualElement page, VisualElement sheet, List<VisualElement> small, ref VisualElement season, ref VisualElement career)
        {
            var grid = Grid(sheet); if (grid == null) return; var all = new List<VisualElement>();
            for (int i = 0; i < grid.hierarchy.childCount; i++) { var t = grid.hierarchy[i]; if (t.ClassListContains("si-tile") && t.name != "PlayerAttributesBlock" && Seen(t)) all.Add(t); }
            all.Sort((a, b) => a.layout.x.CompareTo(b.layout.x)); int n = all.Count; if (n < 3) return; float W(VisualElement e) => e.style.width.value.value; bool turned = W(all[n - 1]) > W(all[n - 2]) + 1f; career = all[turned ? n - 2 : n - 1]; season = all[turned ? n - 1 : n - 2]; for (int i = 0; i < n - 2; i++) small.Add(all[i]);
        }
        // A tile in another place than its own: what the rules do to its inside is meant for its own place, so there it only fills the tile. A tile keeps its name until the page is opened again, so what it shows is asked as well.
        static void Low(VisualElement t, bool small = true)
        {
            if (!small && Ours(t) || t.name == "CareerStats") Fill(t.Q("TileBindingExpect", (string)null)); var b = Body(t); if (b != null && ((b.name ?? "").EndsWith("-season") || t.name == "CareerStats")) Fill(b);
        }
        static void Fill(VisualElement e)
        {
            if (e == null) return; var s = e.style; if (set.ContainsKey(e.Pointer) && s.right.keyword == StyleKeyword.Undefined && s.top.keyword == StyleKeyword.Undefined && s.top.value.value == 0f) return;
            s.top = 0; s.left = 0; s.right = 0; s.width = StyleKeyword.Auto; s.minWidth = 0; s.maxWidth = StyleKeyword.None; s.marginLeft = 0; s.marginRight = 0; s.translate = new Translate(0, 0); set[e.Pointer] = e;
        }
        // In the narrowest windows the cards end behind the edge of the screen: the page is drawn a little smaller there.
        static void Fit(VisualElement page, VisualElement sheet, VisualElement facts)
        {
            var box = page.Q("content-container", (string)null); if (box == null || !(box.layout.width > 1f)) return; float k = Scale(box), to = page.worldBound.xMax, one = Scale(page), need = (facts.worldBound.xMax - box.worldBound.x) / k + 10f, room = (to - box.worldBound.x) / one;
            if (!(need > 100f) || !(room > 100f)) return; float now = k / one, want = Mathf.Min(0.785f, room / need); if (Mathf.Abs(want - now) < 0.004f || want < 0.6f) return;
            if (want > 0.784f) { box.style.scale = StyleKeyword.Null; box.style.height = StyleKeyword.Null; } else { box.style.scale = new Scale(new Vector3(want, want, 1f)); box.style.height = Length.Percent(100f / want); } set[box.Pointer] = box;
        }
        static bool Ours(VisualElement t) => Array.IndexOf(Small, t.name) >= 0;
        static VisualElement Room(VisualElement t) => t.Q((string)null, "grid-element--Tile");
        // The rules hide the arrow, for without the plugin a tile that is changed loses its place.
        static void Change(VisualElement t, float x, float w) { var e = t.Q("GridElementControls", (string)null); if (e == null) return; Put(e, x, w); if (e.style.visibility.keyword != StyleKeyword.Undefined || e.style.visibility.value != Visibility.Visible) { e.style.visibility = Visibility.Visible; set[e.Pointer] = e; } }
        // The tab with the hidden attributes stays empty in a career for which the game does not tell them: then they are looked up (Secret) and written into it.
        static Asking.Q who; static VisualElement asked; static float askedAt;
        static void Told(VisualElement sheet)
        {
            var tab = sheet.Q("FMWHidden", (string)null); var none = tab?.Q("FMWHiddenNone", (string)null); if (none == null || !UiFind.Visible(tab) || !Secret.Always && none.resolvedStyle.display == DisplayStyle.None && !(asked != null && asked.Pointer == none.Pointer)) return;
            float now = Time.realtimeSinceStartup; uint id = 0; if (who != null && double.TryParse(who.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f)) id = (uint)f;
            if (who == null || asked == null || asked.Pointer != none.Pointer || now - askedAt > 1f) { if (asked == null || asked.Pointer != none.Pointer) id = 0; var src = Asking.Source(tab, "Person"); if (src != null) { var old = who; who = Asking.Ask(tab, src, "UniqueId"); Asking.Drop(old); asked = none; askedAt = now; } }
            if (id == 0) return; var s = Secret.Get(id, now); var why = none.Q("FMWHiddenWhy", (string)null); if (why != null) why.style.display = s == null ? DisplayStyle.Flex : DisplayStyle.None; if (s == null) return;
            void Write(string name, int n) { var e = tab.Q(name, (string)null); var t = (e?.Q("badge-text", (string)null) ?? e)?.TryCast<TextElement>(); string w = n.ToString(); if (t != null && t.text != w) t.text = w; }
            Write("FMWValueCA", s.Now); Write("FMWValuePA", s.Most); foreach (var x in s.Of) Write("FMWValue" + x.Key, x.Value);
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
            s.left = l; s.right = StyleKeyword.Auto; s.width = w; s.minWidth = 0; s.maxWidth = StyleKeyword.None; s.marginLeft = 0; s.marginRight = 0; s.translate = new Translate(0, 0); set[e.Pointer] = e;
        }
        // The attributes end where the season begins.
        static void Tall(VisualElement e, float height)
        {
            float k = Scale(e), h = height / k - 9f; if (!(h > 200f)) return; var s = e.style; if (s.height.keyword == StyleKeyword.Undefined && Mathf.Abs(s.height.value.value - h) < 0.6f) return;
            s.height = h; s.bottom = StyleKeyword.Auto; set[e.Pointer] = e;
        }
        static void Free(VisualElement e) { e.RemoveFromClassList("fwn-tall"); var s = e.style; s.visibility = StyleKeyword.Null; s.translate = StyleKeyword.Null; s.scale = StyleKeyword.Null; s.position = StyleKeyword.Null; s.bottom = s.top = s.left = s.right = s.width = s.height = s.minWidth = s.maxWidth = s.marginLeft = s.marginRight = StyleKeyword.Null; }
    }
}
