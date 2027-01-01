using System;
using System.Collections.Generic;
using System.Linq;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The game's home page in three columns: league table over fixtures, the records of the own team over the budgets, and the reports.
    // The three large places can be given to any of six blocks (the arrow in their corner); the small tiles keep the game's own arrow.
    // Only places and sizes change: the blocks stay the game's own live elements. The records of the team are drawn here.
    public static class Portal
    {
        class Tile { public VisualElement E; public int Slot; public Rect Was; public Rect Now; }
        static readonly (string Id, string Name)[] Blocks = { ("League", "리그 순위"), ("Fixtures", "경기 일정"), ("Team", "우리 팀 선수 기록"), ("Stats", "리그 선수 기록"), ("News", "뉴스"), ("Messages", "메시지") };
        const float Gap = 14f; const string Card = "fmw-tile";
        static VisualElement page, grid, wide, mail, layer, menu, spare; static readonly List<Tile> tiles = new List<Tile>(); static Rect area, wideWas, mailWas; static readonly List<(VisualElement E, PickingMode P)> chain = new List<(VisualElement, PickingMode)>();
        static readonly Dictionary<string, VisualElement> parts = new Dictionary<string, VisualElement>(); static readonly VisualElement[] arrows = new VisualElement[3]; static float next, scan; static string look; static int open = -1; static readonly List<(VisualElement E, Action Do)> picks = new List<(VisualElement, Action)>();

        static string[] Chosen { get { var o = (Core.HomePage.Value ?? "").Split(',').Select(x => x.Trim()).Where(x => Blocks.Any(b => b.Id == x)).Distinct().Take(3).ToList(); foreach (var b in Blocks) if (o.Count < 3 && !o.Contains(b.Id)) o.Add(b.Id); return o.ToArray(); } }

        public static void Tick(VisualElement root, bool on)
        {
            var p = on && Core.HomeNew.Value ? Look.Up(root, "PortalScreen") : null; if (page != null && (p == null || page.panel == null || p.Pointer != page.Pointer || grid.panel == null || wide.panel == null || look != Theme.Seal || (Size(p, grid) - size).sqrMagnitude > 4f)) Undo(); if (p == null) return;
            if (page != null) Press(); float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.1f;
            if (page == null) { if (now < scan) return; scan = now + 0.2f; if (!Adopt(p)) return; }
            if (!Gather()) { Undo(); scan = now + 1f; return; } Place(); Squad.Tick(spare, now);
        }
        static bool Adopt(VisualElement p)
        {
            var w = p.Q("PortalAdaptiveContent", (string)null); var g = w?.hierarchy.parent; if (g == null || !(w.layout.width > 200f)) return false; var m = Child(g, "Messages"); if (m == null || !(m.layout.width > 100f)) return false; if (w.Q("LHS", (string)null) == null || w.Q("LeagueTable", (string)null) == null) return false;
            page = p; size = Size(p, g); grid = g; wide = w; mail = m; look = Theme.Seal; wideWas = w.layout; mailWas = m.layout; tiles.Clear(); int slot = 0; float r = w.layout.xMax;
            foreach (var e in Kids(g)) if (e.Pointer != w.Pointer && e.Pointer != m.Pointer && e.layout.width > 40f && !(e.name ?? "").StartsWith("FMWindows")) tiles.Add(new Tile { E = e, Was = e.layout }); tiles.Sort((a, b) => a.Was.y.CompareTo(b.Was.y)); foreach (var t in tiles) { t.Slot = slot++; r = Mathf.Max(r, t.Was.xMax); }
            if (tiles.Count != 5 && tiles.Count != 3) { page = null; return false; }  // another arrangement (a cup of nations, no club): the game's own page stays
            area = Rect.MinMaxRect(m.layout.xMin, m.layout.yMin, r, m.layout.yMax);
            // With a few pixels less the game makes its cards a good deal smaller and leaves the rest empty; the three columns take the whole height.
            float up = p.worldBound.y - g.worldBound.y, full = p.worldBound.height; if (full > 300f) { area.yMin = Mathf.Min(area.yMin, up + 12f); area.yMax = Mathf.Max(area.yMax, up + full - 12f); }
            layer = new VisualElement { name = "FMWindowsHome", pickingMode = PickingMode.Ignore }; var s = layer.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; g.hierarchy.parent.hierarchy.Add(layer); spare = Squad.Make(); spare.AddToClassList(Card); layer.Add(spare);
            for (int i = 0; i < 3; i++) { var a = arrows[i] = new VisualElement { name = "FMWindowsPick" + i, pickingMode = PickingMode.Position }; a.style.position = Position.Absolute; a.style.width = 24; a.style.height = 24; a.style.alignItems = Align.Center; a.style.justifyContent = Justify.Center; Ui.Radius(a, 6); var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.AddToClassList("ui-concepts-chevron-down_small"); v.style.width = 16; v.style.height = 16; a.Add(v); layer.Add(a); }
            Core.L.LogInfo("home: three columns"); return true;
        }
        static List<VisualElement> Kids(VisualElement e) { var o = new List<VisualElement>(); for (int i = 0; i < e.hierarchy.childCount; i++) o.Add(e.hierarchy[i]); return o; }
        static VisualElement Child(VisualElement e, string name) => Kids(e).Find(x => x.name == name);
        // The game exchanges parts while the page is open (a tile through its arrow, a table when the competition changes), so they are looked up again.
        static float gathered; static Vector3 size; static Vector3 Size(VisualElement p, VisualElement g) => new Vector3(p.layout.width, p.layout.height, p.worldBound.y - g.worldBound.y);
        static bool Gather()
        {
            foreach (var t in tiles) if (t.E.panel == null) t.E = null;
            foreach (var e in Kids(grid))
            {
                if (e.Pointer == wide.Pointer || e.Pointer == mail.Pointer || tiles.Exists(t => t.E != null && t.E.Pointer == e.Pointer)) continue; float y = e.style.top.keyword == StyleKeyword.Undefined ? e.style.top.value.value : e.layout.y; Tile best = null; foreach (var t in tiles) if (t.E == null && (best == null || Mathf.Abs(t.Was.y - y) < Mathf.Abs(best.Was.y - y))) best = t; if (best != null) best.E = e;
            }
            float now = Time.realtimeSinceStartup; bool lost = parts.Count == 0; foreach (var x in parts.Values) if (x.panel == null) lost = true; if (!lost && now < gathered + 1f) return true; gathered = now;
            var found = new Dictionary<string, VisualElement>(); var lhs = wide.Q("LHS", (string)null); if (lhs == null) return false; var news = Child(lhs, "News"); if (news != null) found["News"] = news;
            var fix = lhs.Q("FixtureSchedule", (string)null); if (fix != null) found["Fixtures"] = fix; var table = wide.Q("LeagueTable", (string)null); if (table != null) found["League"] = table; var stats = wide.Q("IsInCampFinalsVisible", (string)null); if (stats != null) found["Stats"] = stats;
            if (!found.ContainsKey("League") && !found.ContainsKey("Fixtures")) return false;
            foreach (var x in parts) if (!found.TryGetValue(x.Key, out var y) || y.Pointer != x.Value.Pointer) Free(x.Value); parts.Clear(); foreach (var x in found) { Keep(x.Value); parts[x.Key] = x.Value; x.Value.AddToClassList(Card); }
            // The frames around the blocks become one sheet over the whole page that lets the mouse through.
            foreach (var x in parts.Values) for (var e = x.hierarchy.parent; e != null; e = e.hierarchy.parent) { if (!chain.Exists(c => c.E.Pointer == e.Pointer)) { Keep(e); chain.Add((e, e.pickingMode)); e.pickingMode = PickingMode.Ignore; if (e.Pointer != wide.Pointer) Sheet(e); foreach (var k in Kids(e)) if (e.Pointer == wide.Pointer ? k.name == "GridElementControls" : !Leads(k)) { Keep(k); chain.Add((k, k.pickingMode)); k.style.display = DisplayStyle.None; } } if (e.Pointer == wide.Pointer) break; }
            return true;
        }
        static bool Leads(VisualElement k) { foreach (var x in parts.Values) for (var e = x; e != null && e.Pointer != wide.Pointer; e = e.hierarchy.parent) if (e.Pointer == k.Pointer) return true; return false; }
        static void Sheet(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = s.top = s.right = s.bottom = 0; s.marginLeft = s.marginTop = s.marginRight = s.marginBottom = 0; s.paddingLeft = s.paddingTop = s.paddingRight = s.paddingBottom = 0; s.borderLeftWidth = s.borderTopWidth = s.borderRightWidth = s.borderBottomWidth = 0; s.width = StyleKeyword.Auto; s.height = StyleKeyword.Auto; s.minWidth = 0; s.minHeight = 0; s.maxWidth = StyleKeyword.None; s.maxHeight = StyleKeyword.None; s.backgroundColor = Color.clear; s.backgroundImage = new StyleBackground(StyleKeyword.None); s.overflow = Overflow.Visible; }
        // The game writes places of its own into some of these blocks. They are noted before the first change and given back with the rest: the page may stay open when another skin is chosen.
        static readonly Dictionary<IntPtr, Action> own = new Dictionary<IntPtr, Action>();
        static void Keep(VisualElement e)
        {
            if (own.ContainsKey(e.Pointer)) return; var s = e.style; var pos = s.position; var dis = s.display; var ove = s.overflow; var a = new[] { s.left, s.top, s.right, s.bottom, s.width, s.height, s.marginLeft, s.marginTop, s.marginRight, s.marginBottom, s.paddingLeft, s.paddingTop, s.paddingRight, s.paddingBottom, s.minWidth, s.minHeight, s.maxWidth, s.maxHeight };
            own[e.Pointer] = () =>
            {
                var t = e.style; if (pos.keyword == StyleKeyword.Undefined) t.position = pos; if (dis.keyword == StyleKeyword.Undefined) t.display = dis; if (ove.keyword == StyleKeyword.Undefined) t.overflow = ove; bool Set(int i) => a[i].keyword != StyleKeyword.Null;
                if (Set(0)) t.left = a[0]; if (Set(1)) t.top = a[1]; if (Set(2)) t.right = a[2]; if (Set(3)) t.bottom = a[3]; if (Set(4)) t.width = a[4]; if (Set(5)) t.height = a[5]; if (Set(6)) t.marginLeft = a[6]; if (Set(7)) t.marginTop = a[7]; if (Set(8)) t.marginRight = a[8]; if (Set(9)) t.marginBottom = a[9];
                if (Set(10)) t.paddingLeft = a[10]; if (Set(11)) t.paddingTop = a[11]; if (Set(12)) t.paddingRight = a[12]; if (Set(13)) t.paddingBottom = a[13]; if (Set(14)) t.minWidth = a[14]; if (Set(15)) t.minHeight = a[15]; if (Set(16)) t.maxWidth = a[16]; if (Set(17)) t.maxHeight = a[17];
            };
        }
        static void Free(VisualElement e) { try { e.RemoveFromClassList(Card); var s = e.style; var n = StyleKeyword.Null; s.position = n; s.left = n; s.top = n; s.right = n; s.bottom = n; s.width = n; s.height = n; s.marginLeft = n; s.marginTop = n; s.marginRight = n; s.marginBottom = n; s.paddingLeft = n; s.paddingTop = n; s.paddingRight = n; s.paddingBottom = n; s.borderLeftWidth = n; s.borderTopWidth = n; s.borderRightWidth = n; s.borderBottomWidth = n; s.minWidth = n; s.minHeight = n; s.maxWidth = n; s.maxHeight = n; s.backgroundColor = n; s.backgroundImage = n; s.overflow = n; s.display = n; if (own.TryGetValue(e.Pointer, out var back)) { own.Remove(e.Pointer); back(); } } catch { } }

        static bool Off(StyleLength now, float want) => now.keyword != StyleKeyword.Undefined || now.value.unit != LengthUnit.Pixel || Mathf.Abs(now.value.value - want) > 0.4f;
        static void At(VisualElement e, float x, float y, float w, float h) { var s = e.style; if (s.position.keyword != StyleKeyword.Undefined || s.position.value != Position.Absolute) s.position = Position.Absolute; if (Off(s.left, x)) s.left = x; if (Off(s.top, y)) s.top = y; if (Off(s.width, w)) s.width = w; if (Off(s.height, h)) s.height = h; }
        static void See(VisualElement e, bool on) { var want = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display.keyword != StyleKeyword.Undefined || e.style.display.value != want) e.style.display = want; }
        static void Place()
        {
            float W = area.width, H = area.height, a = Mathf.Round(W * 0.36f), b = Mathf.Round((W - a - Gap * 2f) / 2f), low = 158f, top = Mathf.Round(H * 0.605f), foot = tiles.Count == 5 && H > 700f ? Today.Bottom : 0f, third = Mathf.Floor((H - low - foot - Gap * 3f) / 3f), x1 = a + Gap, x2 = x1 + b + Gap;
            var big = new[] { new Rect(0, 0, a, top), new Rect(0, top + Gap, a, H - top - Gap), new Rect(x1, 0, b, H - low - Gap) };
            var small = new[] { new Rect(x2, 0, b, third), new Rect(x2, third + Gap, b, third), new Rect(x1, H - low, b, low), new Rect(x2, H - low - foot, b, low), new Rect(x2, (third + Gap) * 2f, b, third) };
            // On a small screen the game makes three tiles, without the budgets.
            if (tiles.Count == 3) { third = Mathf.Floor((H - Gap * 2f) / 3f); big[2].height = H; small = new[] { new Rect(x2, 0, b, third), new Rect(x2, third + Gap, b, third), new Rect(x2, (third + Gap) * 2f, b, third) }; }
            At(wide, area.x, area.y, W, H); foreach (var t in tiles) if (t.E != null) { var r = small[t.Slot]; At(t.E, area.x + r.x, area.y + r.y, r.width, r.height); }
            // What this page does not have (a small screen has the fixtures as a tile already) gives its place to something else.
            var want = Chosen; for (int i = 0; i < want.Length; i++) if (!There(want[i])) foreach (var x in new[] { "Team", "News", "Stats", "League", "Fixtures", "Messages" }) if (There(x) && Array.IndexOf(want, x) < 0) { want[i] = x; break; }
            foreach (var bl in Blocks)
            {
                int i = Array.IndexOf(want, bl.Id); var e = bl.Id == "Team" ? spare : bl.Id == "Messages" ? mail : parts.TryGetValue(bl.Id, out var q) ? q : null; if (e == null) continue;
                // A block of the game that is not wanted goes out of sight, it is not switched off: with it off, the game left the shirt number out of the next player page.
                if (bl.Id == "Team") See(e, i >= 0); else if (i < 0) At(e, -6000f, area.y, big[2].width, big[2].height); if (i < 0) continue; var r = big[i];
                if (bl.Id == "Team") At(e, r.x + Ox, r.y + Oy, r.width, r.height); else if (bl.Id == "Messages") At(e, area.x + r.x, area.y + r.y, r.width, r.height); else { At(e, r.x, r.y, r.width, r.height); if (Off(e.style.minHeight, 0f) || Off(e.style.maxHeight, r.height)) { e.style.minHeight = 0; e.style.maxHeight = r.height; e.style.overflow = Overflow.Hidden; } }
            }
            for (int i = 0; i < 3; i++) At(arrows[i], big[i].xMax - 32f + Ox, big[i].y + 6f + Oy, 24f, 24f);
        }
        static bool There(string id) => id == "Team" || id == "Messages" || parts.ContainsKey(id);
        // Where the page's area begins inside the layer of the skin.
        static float Ox => area.x + grid.layout.x; static float Oy => area.y + grid.layout.y;

        static void Press()
        {
            var m = Mouse.current; if (m == null || !m.leftButton.wasPressedThisFrame || page.panel == null) return; var at = m.position.ReadValue(); var hit = page.panel.Pick(RuntimePanelUtils.ScreenToPanel(page.panel, new Vector2(at.x, Screen.height - at.y)));
            Hit(hit);
        }
        static void Hit(VisualElement hit)
        {
            if (hit != null) foreach (var p in picks) if (p.E.Pointer == hit.Pointer) { p.Do(); Shut(); return; }
            for (int i = 0; i < 3; i++) if (hit != null && arrows[i].Pointer == hit.Pointer) { if (open == i) Shut(); else Choose(i); return; } Shut(); if (hit != null) Squad.Pressed(hit);
        }
        static void Shut() { if (menu != null) menu.RemoveFromHierarchy(); menu = null; open = -1; picks.Clear(); }
        static void Choose(int slot)
        {
            Shut(); open = slot; var now = Chosen; menu = new VisualElement { name = "FMWindowsHomeMenu", pickingMode = PickingMode.Position }; var s = menu.style; s.position = Position.Absolute; s.width = 230; Ui.Pad(menu, 6, 6); Ui.Radius(menu, 10); menu.AddToClassList("fmw-plate"); s.backgroundColor = Theme.Light ? new Color(0.95f, 0.98f, 1f, 1f) : Theme.Own ? Palette.Panel : new Color(0.10f, 0.13f, 0.20f, 1f);
            void Row(string text, bool on, Action act) { var r = new VisualElement { name = "FMWindowsHomeRow", pickingMode = PickingMode.Position }; r.style.height = 32; r.style.justifyContent = Justify.Center; Ui.Pad(r, 10, 0); Ui.Radius(r, 6); if (on) r.style.backgroundColor = Theme.Accent; var t = Ui.Text(text, 14); r.Add(t); Css.Apply(t); if (on) t.style.color = Color.white; menu.Add(r); picks.Add((r, act)); }
            foreach (var b in Blocks) { if (!There(b.Id)) continue; string id = b.Id; int was = Array.IndexOf(now, id); Row(b.Name, was == slot, () => { var n = Chosen; if (was >= 0) n[was] = n[slot]; n[slot] = id; Core.HomePage.Value = string.Join(",", n); }); }
            var line = new VisualElement { pickingMode = PickingMode.Ignore }; line.style.height = 1; line.style.marginTop = line.style.marginBottom = 5; line.style.backgroundColor = new Color(0.45f, 0.65f, 1f, 0.35f); menu.Add(line); Row("처음 배치로", false, () => Core.HomePage.Value = (string)Core.HomePage.DefaultValue); Row("게임 원래 홈으로", false, () => Core.HomeNew.Value = false);
            var a = arrows[slot].layout; s.left = a.xMax - 230f; s.top = a.yMax + 4f; layer.Add(menu);
        }
        static void Undo()
        {
            Shut(); Squad.Close(); scan = Time.realtimeSinceStartup + 0.3f;  // not before the game has laid the page out again: until then it still measures as ours
            try { foreach (var x in parts.Values) Free(x); foreach (var c in chain) if (c.E.panel != null) { if (c.E.Pointer != wide.Pointer) Free(c.E); c.E.pickingMode = c.P; } } catch { } parts.Clear(); chain.Clear(); own.Clear();
            void Back(VisualElement e, Rect r) { if (e == null || e.panel == null) return; var s = e.style; s.left = r.x; s.top = r.y; s.width = r.width; s.height = r.height; s.display = DisplayStyle.Flex; } try { Back(wide, wideWas); Back(mail, mailWas); foreach (var t in tiles) Back(t.E, t.Was); } catch { }
            tiles.Clear(); if (layer != null) layer.RemoveFromHierarchy(); page = grid = wide = mail = layer = spare = null;
        }
        // For testing without a mouse.
        public static string Try(string a) { if (a == "") { string w = "page=" + (page != null) + " chosen=" + string.Join(",", Chosen) + " new=" + Core.HomeNew.Value + "\n"; foreach (var t in tiles) w += t.Slot + " " + (t.E == null ? "-" : t.E.name) + " was " + t.Was.ToString() + "\n"; return w + Squad.Dump(); } if (a.StartsWith("at ")) { var q = a.Split(' '); Hit(page.panel.Pick(RuntimePanelUtils.ScreenToPanel(page.panel, new Vector2(float.Parse(q[1]) * Screen.width, float.Parse(q[2]) * Screen.height)))); return "open=" + open; } if (a == "new" || a == "old") Core.HomeNew.Value = a == "new"; else Core.HomePage.Value = a; return "set"; }
    }

    // The home page of the resource skin: its rules know how wide the large part is, not how wide the messages beside it were, and with the side bar gone some windows
    // (1280 x 720, 1920 x 800) get a division the rules do not fit: the left stays empty. Here the place is known, so it is given.
    public static class Wide
    {
        static VisualElement block, inner, body; static float next, put = -1f;
        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (on && now < next) return; next = now + 0.2f; if (!on) { if (block != null) Back(); return; }
            var p = Look.Up(root, "PortalScreen"); if (p == null) { if (block != null) Back(); return; } var w = p.Q("PortalAdaptiveContent", (string)null); var g = w?.hierarchy.parent; if (g == null) return;
            VisualElement mail = null; for (int i = 0; i < g.hierarchy.childCount; i++) if (g.hierarchy[i].name == "Messages") mail = g.hierarchy[i];
            var b = w.Q((string)null, "grid-element--Block"); var t = b == null || b.hierarchy.childCount == 0 ? null : b.hierarchy[0]; var c = t == null || t.hierarchy.childCount == 0 ? null : t.hierarchy[0];
            if (mail == null || c == null || mail.layout.width < 100f || w.Q("block-figma-base-template", "border-color-layout-modules-block-border-colour") != null) { if (block != null) Back(); return; }  // in one column the rules are right
            if (block != null && (block.Pointer != b.Pointer || body.Pointer != c.Pointer)) Back(); float left = mail.layout.x - w.layout.x; if (left > -50f || block != null && Mathf.Abs(left - put) < 0.5f) return;
            block = b; inner = t; body = c; put = left; b.style.left = left; t.style.width = new Length(100f, LengthUnit.Percent); c.style.marginLeft = 0; c.style.maxWidth = StyleKeyword.None;
        }
        static void Back() { try { block.style.left = StyleKeyword.Null; inner.style.width = StyleKeyword.Null; body.style.marginLeft = StyleKeyword.Null; body.style.maxWidth = StyleKeyword.Null; } catch { } block = inner = body = null; put = -1f; }
    }

    // Who of the own team leads in what this season.
    static class Squad
    {
        class Man { public SI.Core.TypedValue It; public readonly List<Asking.Q> Q = new List<Asking.Q>(); public float[] N; }
        class Line { public VisualElement Box, Stand; public Label Title, Name, Value; public SIImage Photo; public Man Who; public List<Asking.Q> Q = new List<Asking.Q>(); public string Raw; public long Id = -1, Drawn = -1; public float Since; public bool Made; }
        static readonly (string Title, string Path, string Form)[] Kinds = { ("최고 평균 평점", "OverallAverageRating", "0.00"), ("최다 득점", "OverallGoals", "0"), ("최다 도움", "OverallAssists", "0"), ("최다 출전", "OverallAppearances", "0"), ("최다 기대 득점", "ExpectedGoals", "0.00"), ("최다 중요 패스", "KeyPasses", "0"), ("최다 드리블 성공", "DribblesMade", "0"), ("최고 패스 성공률", "PassCompletionPercentage", "0") };
        static VisualElement box; static readonly List<Line> lines = new List<Line>(); static readonly List<Man> men = new List<Man>(); static Asking.Q all; static float at; static int stage, turn, shown; static float tall; static string seen;

        public static VisualElement Make()
        {
            box = new VisualElement { name = "FMWindowsTeam", pickingMode = PickingMode.Ignore }; var h = Ui.Text("우리 팀 선수 기록", 14); Bare(h); h.style.height = 22; h.style.marginBottom = 6; h.style.flexShrink = 0; box.Add(h); Css.Apply(h, true); lines.Clear(); var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f));
            for (int i = 0; i < Kinds.Length; i++)
            {
                var l = new Line(); var b = l.Box = new VisualElement { name = "FMWindowsLeader" + i, pickingMode = PickingMode.Position }; var s = b.style; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.flexGrow = 1; s.flexBasis = 0; s.paddingLeft = 8; s.paddingRight = 14; s.overflow = Overflow.Hidden; Ui.Radius(b, 6); if (i % 2 == 0) s.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.09f); box.Add(b);
                var f = new VisualElement { pickingMode = PickingMode.Ignore }; f.style.width = 58; f.style.height = 58; f.style.marginRight = 12; f.style.flexShrink = 0; b.Add(f); l.Stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(l.Stand); l.Stand.style.backgroundImage = new StyleBackground(Ui.Raw("person.png")); l.Stand.style.unityBackgroundImageTintColor = new Color(0.07f, 0.07f, 0.08f, 1f); l.Stand.style.opacity = 0; f.Add(l.Stand);
                l.Photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(l.Photo); l.Photo.scaleMode = ScaleMode.ScaleToFit; l.Photo.style.opacity = 0; f.Add(l.Photo);
                var m = new VisualElement { pickingMode = PickingMode.Ignore }; m.style.flexGrow = 1; m.style.flexBasis = 0; b.Add(m); l.Title = Ui.Text(Kinds[i].Title, 12.5f); Bare(l.Title); l.Title.style.color = grey; m.Add(l.Title); Css.Apply(l.Title); l.Name = Ui.Text("…", 15.5f); Bare(l.Name); l.Name.style.marginTop = 3; m.Add(l.Name); Css.Apply(l.Name, true);
                l.Value = Ui.Text("", 20); Bare(l.Value); l.Value.style.color = Theme.Light ? new Color(0.08f, 0.33f, 0.62f, 1f) : Theme.Accent; l.Value.style.flexShrink = 0; b.Add(l.Value); Css.Apply(l.Value, true); lines.Add(l);
            }
            stage = 0; at = 0; shown = 0; tall = 0f; return box;
        }
        static void Bare(Label t) { var s = t.style; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0; }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }

        // A few players at a time, so that no frame has to wait for the whole team.
        public static void Tick(VisualElement e, float now)
        {
            if (box == null || box.panel == null || box.resolvedStyle.display == DisplayStyle.None) return; Fit(); Pictures(now);
            if (stage == 0) { if (at > 0 && now < at) return; var team = Asking.Source(e.hierarchy.parent, "Team"); if (team == null) { at = now + 0.5f; return; } Forget(); all = Asking.Ask(e, team, "Players"); stage = 1; at = now; return; }
            if (stage == 1) { if (!all.Come && now - at < 3f) return; foreach (var x in Asking.Items(all)) men.Add(new Man { It = x }); if (men.Count == 0) { Forget(); stage = 0; at = now + 2f; return; } stage = 2; turn = 0; return; }
            if (stage == 2) { for (int n = 0; n < 4 && turn < men.Count; n++, turn++) { foreach (var k in Kinds) men[turn].Q.Add(Asking.Ask(e, men[turn].It, k.Path + ".PropertyValue")); foreach (string p in new[] { "Club.UniqueId" }) men[turn].Q.Add(Asking.Ask(e, men[turn].It, p)); } if (turn >= men.Count) { stage = 3; at = now; } return; }
            if (stage == 3)
            {
                bool done = true; foreach (var m in men) if (!Asking.All(m.Q)) done = false; if (!done && now - at < 3f) return; float most = 0f; foreach (var m in men) { m.N = m.Q.Select(q => q.N).ToArray(); }
                // The list also holds those who play for another club this season, on loan. The club most of them play for is the own one.
                string own = men.Where(m => m.Q[8].Text != null).GroupBy(m => m.Q[8].Text).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key; int whole = men.Count; if (own != null) foreach (var m in men.Where(m => m.Q[8].Text != own).ToList()) { Asking.Drop(m.Q); men.Remove(m); } foreach (var m in men) if (m.N[3] > most) most = m.N[3]; seen = men.Count + " of " + whole + "\n";
                for (int i = 0; i < Kinds.Length; i++)
                {
                    // A mean says little after one or two matches.
                    bool mean = i == 0 || i == 7; float need = mean ? Mathf.Max(1f, most * 0.3f) : 0f; Man best = null; foreach (var m in men) if (!float.IsNaN(m.N[i]) && m.N[i] > 0f && (!mean || m.N[3] >= need) && (best == null || m.N[i] > best.N[i] || m.N[i] == best.N[i] && m.N[0] > best.N[0])) best = m;
                    var l = lines[i]; l.Who = best; l.Value.text = best == null ? "" : best.N[i].ToString(Kinds[i].Form, System.Globalization.CultureInfo.InvariantCulture) + (i == 7 ? "%" : ""); if (best == null) { l.Name.text = "–"; l.Raw = null; l.Id = -1; } else foreach (string p in new[] { "Name", "UniqueId", "Regenerated" }) l.Q.Add(Asking.Ask(e, best.It, p));
                }
                stage = 4; at = now; return;
            }
            if (stage == 4)
            {
                bool done = true; foreach (var l in lines) if (!Asking.All(l.Q)) done = false; if (!done && now - at < 2.5f) return;
                foreach (var l in lines) if (l.Q.Count == 3) { l.Made = Newgen.Yes(l.Q[2].Text); l.Raw = l.Q[0].Text; l.Name.text = Finder.Plain(l.Raw); l.Id = double.TryParse(l.Q[1].Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f) ? (long)f : -1; }
                Forget(); stage = 0; at = now + 60f;
            }
        }
        // A low tile holds fewer lines: the first ones stay, the rest go, and the photo is never higher than its line.
        static void Fit()
        {
            float room = box.contentRect.height - 28f; if (!(room > 40f)) return; int n = Mathf.Clamp((int)(room / 46f), 1, lines.Count); if (n == shown && Mathf.Abs(room - tall) < 1f) return; shown = n; tall = room; float side = Mathf.Min(58f, room / n - 2f);
            for (int i = 0; i < lines.Count; i++) { lines[i].Box.style.display = i < n ? DisplayStyle.Flex : DisplayStyle.None; var f = lines[i].Stand.hierarchy.parent.style; f.width = f.height = side; }
        }
        static void Pictures(float now)
        {
            foreach (var l in lines) { if (l.Id != l.Drawn && l.Photo.layout.width > 1f) { l.Drawn = l.Id; l.Since = now; try { l.Photo.ClearImage(); } catch { } if (l.Id > 0) l.Photo.SetImage(Newgen.Picture(l.Id, l.Made), null); } bool has = l.Id > 0 && Asking.Drawn(l.Photo); float a = has ? 1f : 0f, b = !has && l.Id > 0 && now - l.Since > 0.5f ? 1f : 0f; if (l.Photo.style.opacity.value != a) l.Photo.style.opacity = a; if (l.Stand.style.opacity.value != b) l.Stand.style.opacity = b; }
        }
        static void Forget() { foreach (var l in lines) Asking.Drop(l.Q); foreach (var m in men) Asking.Drop(m.Q); men.Clear(); Asking.Drop(all); all = null; }
        public static void Close() { Forget(); stage = 0; lines.Clear(); box = null; }
        public static bool Pressed(VisualElement hit) { foreach (var l in lines) if (l.Box.Pointer == hit.Pointer && !string.IsNullOrEmpty(l.Raw)) { Finder.Open(l.Raw, () => { }); return true; } return false; }
        public static string Dump() { string w = "stage " + stage + " men " + men.Count + "\n"; foreach (var l in lines) w += l.Title.text + " = " + l.Name.text + " " + l.Value.text + " id " + l.Id + (l.Made ? " new" : "") + " drawn " + Asking.Drawn(l.Photo) + "\n"; return w + seen; }
    }
}
