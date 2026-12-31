using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Lists: the day a contract ends in red when it is this season and in yellow when it is the next, and a small sign behind the name of a player who has come lately.
    public static class Lines
    {
        static readonly Regex day = new Regex(@"(20\d\d)\D{1,3}(\d{1,2})\D{1,3}(\d{1,2})"), back = new Regex(@"(\d{1,2})\D{1,3}(\d{1,2})\D{1,3}(20\d\d)"); static readonly string[] Heads = { "만료", "계약 종료", "Expir", "Contract End" };
        static readonly Dictionary<IntPtr, (TextElement T, string Said)> inked = new Dictionary<IntPtr, (TextElement, string)>(); static readonly Dictionary<IntPtr, (TextElement Name, VisualElement Sign, string Said)> fresh = new Dictionary<IntPtr, (TextElement, VisualElement, string)>(); static float next, quick; static string look; static Dictionary<string, Roster.Man> lately; static int turn = -1; static string months; static int columns;
        public static void Tick(VisualElement root, bool ends, bool news)
        {
            if (look != Theme.Seal || !ends && inked.Count > 0) { foreach (var k in inked.Values) if (k.T.panel != null) k.T.style.color = StyleKeyword.Null; inked.Clear(); } if (look != Theme.Seal || !news && fresh.Count > 0) { foreach (var f in fresh.Values) f.Sign.RemoveFromHierarchy(); fresh.Clear(); } look = Theme.Seal; if (root == null || !ends && !news) return;
            if (Look.Turn(ref quick, 0.15f)) { foreach (var k in inked.Values.ToList()) if (k.T.panel != null && k.T.text != k.Said) Ink(k.T); foreach (var f in fresh.Values.ToList()) if (f.Name.panel != null && f.Name.text != f.Said) New(f.Name); }
            if (!Look.Turn(ref next, 0.7f)) return; foreach (var k in inked.Where(x => x.Value.T.panel == null).Select(x => x.Key).ToList()) inked.Remove(k); foreach (var k in fresh.Where(x => x.Value.Name.panel == null).Select(x => x.Key).ToList()) fresh.Remove(k);
            var tables = UQueryExtensions.Query(root, (string)null, "streamed-list-view").ToList(); columns = 0; for (int i = 0; i < tables.Count; i++) { if (!UiFind.Visible(tables[i])) continue; if (ends) Dates(tables[i]); if (news) Names(root, tables[i]); }
        }
        // ---- contracts
        static void Dates(VisualElement table)
        {
            var spans = new List<Vector2>(); var h = table.Q("column-headers", (string)null); if (h == null) return; var l = UQueryExtensions.Query(h, (string)null, "sitext").ToList(); for (int i = 0; i < l.Count; i++) { string t = l[i].TryCast<TextElement>()?.text; if (string.IsNullOrEmpty(t)) continue; t = Finder.Plain(t); if (!Heads.Any(x => t.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)) continue; var cell = l[i]; for (int up = 0; up < 8 && cell.hierarchy.parent != null && cell.hierarchy.parent.Pointer != h.Pointer; up++) cell = cell.hierarchy.parent; var r = cell.worldBound; if (r.width > 10f) spans.Add(new Vector2(r.xMin, r.xMax)); }
            if (spans.Count == 0) return; columns += spans.Count; var rows = UQueryExtensions.Query(table, (string)null, "streamed-table__row").ToList(); for (int i = 0; i < rows.Count; i++) { if (!UiFind.Visible(rows[i])) continue; var cells = UQueryExtensions.Query(rows[i], (string)null, "streamed-table__cell").ToList(); for (int c = 0; c < cells.Count; c++) { float x = cells[c].worldBound.center.x; if (!spans.Exists(s => x > s.x && x < s.y)) continue; var t = UQueryExtensions.Query(cells[c], (string)null, "sitext").ToList(); for (int k = 0; k < t.Count; k++) { var e = t[k].TryCast<TextElement>(); if (e != null && !inked.ContainsKey(e.Pointer) && Read(e.text) != null) Ink(e); } } }
        }
        static System.DateTime? Read(string t)
        {
            if (string.IsNullOrEmpty(t)) return null; t = Finder.Plain(t); var m = day.Match(t); int y, mo, d; if (m.Success) { y = int.Parse(m.Groups[1].Value); mo = int.Parse(m.Groups[2].Value); d = int.Parse(m.Groups[3].Value); } else { m = back.Match(t); if (!m.Success) return null; y = int.Parse(m.Groups[3].Value); mo = int.Parse(m.Groups[2].Value); d = int.Parse(m.Groups[1].Value); if (mo > 12) { int q = mo; mo = d; d = q; } }
            try { return new System.DateTime(y, mo, d); } catch { return null; }
        }
        static void Ink(TextElement t)
        {
            inked[t.Pointer] = (t, t.text); var on = Read(t.text); var now = Flow.Today; if (on == null || now == null) { t.style.color = StyleKeyword.Null; return; } var end = new System.DateTime(now.Value.Month >= 7 ? now.Value.Year + 1 : now.Value.Year, 7, 1);
            if (on.Value <= end) t.style.color = Theme.Light ? new Color(0.76f, 0.12f, 0.12f) : new Color(1f, 0.46f, 0.44f); else if (on.Value <= end.AddYears(1)) t.style.color = Theme.Light ? new Color(0.56f, 0.38f, 0f) : new Color(1f, 0.84f, 0.36f); else t.style.color = StyleKeyword.Null;
        }
        // ---- new players
        static void Names(VisualElement root, VisualElement table)
        {
            if (!Inside(table, "SquadScreen", "TacticalPlannerTool", "TeamSquadReport")) return; Roster.Want(); if (!Roster.Ready) return; if (turn != Roster.Turn || months != Core.NewFor.Value) { turn = Roster.Turn; months = Core.NewFor.Value; int days = months == "3" ? 92 : months == "12" ? 366 : 183; lately = new Dictionary<string, Roster.Man>(); foreach (var m in Roster.Men) if (m.Days >= 0f && m.Days <= days && m.Name != "") lately[m.Name] = m; foreach (var f in fresh.Values) f.Sign.RemoveFromHierarchy(); fresh.Clear(); }
            var rows = UQueryExtensions.Query(table, (string)null, "streamed-table__row").ToList(); for (int i = 0; i < rows.Count; i++) { if (!UiFind.Visible(rows[i])) continue; var cell = rows[i].Q((string)null, "streamed-table__cell"); if (cell == null) continue; foreach (var t in Numbers.NamesOf(cell)) if (!fresh.ContainsKey(t.Pointer) && lately.ContainsKey(Finder.Plain(t.text ?? "").Trim())) New(t); }
        }
        public static bool Inside(VisualElement e, params string[] pages) { for (var u = e; u != null; u = u.hierarchy.parent) if (Array.IndexOf(pages, u.name) >= 0) return true; return false; }
        static void New(TextElement t)
        {
            bool yes = lately != null && lately.ContainsKey(Finder.Plain(t.text ?? "").Trim()); if (fresh.TryGetValue(t.Pointer, out var f)) { f.Sign.style.display = yes ? DisplayStyle.Flex : DisplayStyle.None; fresh[t.Pointer] = (t, f.Sign, t.text); return; } if (!yes || t.hierarchy.parent == null) return;
            fresh[t.Pointer] = (t, Tag(t, "새 선수", "N", Theme.Light ? new Color(0.02f, 0.42f, 0.36f) : new Color(0.36f, 0.90f, 0.78f)), t.text);
        }
        // A small sign right behind a name; the short word where the column is narrow.
        public static VisualElement Tag(TextElement t, string word, string small, Color c)
        {
            float room = t.hierarchy.parent.layout.width; var s = Ui.Text(room > 0f && room < 175f ? small : word, 10.5f); s.name = "FMWindowsNew"; s.pickingMode = PickingMode.Ignore; var q = s.style; q.flexShrink = 0; q.marginLeft = 6; q.marginTop = q.marginBottom = q.marginRight = 0; q.paddingLeft = q.paddingRight = 5; q.paddingTop = q.paddingBottom = 1; Ui.Radius(s, 4); q.alignSelf = Align.Center; q.color = c; Ui.Border(s, new Color(c.r, c.g, c.b, 0.55f)); q.backgroundColor = new Color(c.r, c.g, c.b, 0.14f); q.whiteSpace = WhiteSpace.NoWrap;
            var into = t.hierarchy.parent; into.hierarchy.Insert(into.hierarchy.IndexOf(t) + 1, s); Css.Apply(s, true); return s;
        }
        public static string Dump() => "columns=" + columns + " dates=" + inked.Count + " new=" + fresh.Count + " of " + (lately == null ? "-" : string.Join(", ", lately.Keys));
    }
}
