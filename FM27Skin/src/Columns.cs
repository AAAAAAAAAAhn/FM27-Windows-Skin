using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The list beside the tactics board leaves an empty strip behind its last column while texts in other columns are cut.
    // Those columns share the strip first, and what is left goes to all columns by their width, so the list ends where its place ends (a window is wider for its height than the full screen). Only their least width is set: the width the player gave a column, and what the game keeps of it, stay as they are.
    public class Columns
    {
        // Torn off, the same screen stands in the window and in the tab behind it: one of these for each list.
        static readonly List<Columns> lists = new List<Columns>(); static float next;
        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.25f; var tool = on ? Look.Up(root, "TacticalPlannerTool") ?? Look.Up(root, "MatchTactics") ?? Look.Up(root, "FullScreenTeamSelection") : null;
            var tools = new List<VisualElement>(); if (tool != null) { tools.Add(tool); foreach (var w in Windows.All) if (w.P != null && w.P.panel != null && w.P.name == tool.name) { var other = w.P.Pointer != tool.Pointer ? w.P : root.Q(tool.name, (string)null); if (other != null && !tools.Exists(x => x.Pointer == other.Pointer)) tools.Add(other); } }
            for (int i = lists.Count - 1; i >= 0; i--) if (!tools.Exists(x => x.Pointer == lists[i].home)) { lists[i].Undo(); lists.RemoveAt(i); }
            foreach (var t in tools) { var c = lists.Find(x => x.home == t.Pointer); if (c == null) lists.Add(c = new Columns { home = t.Pointer }); c.Lay(t); }
        }
        IntPtr home;
        VisualElement table, head; readonly List<float> grow = new List<float>(), give = new List<float>(), known = new List<float>();
        void Lay(VisualElement tool)
        {
            if (table != null && (table.panel == null || !(table.worldBound.width > 50f))) Undo();
            if (table == null) { var l = UQueryExtensions.Query(tool, (string)null, "tactics-visualiser-table").ToList(); for (int i = 0; i < l.Count; i++) if (l[i].worldBound.width > 300f && l[i].resolvedStyle.display != DisplayStyle.None) table = l[i]; head = table?.Q("column-headers", (string)null); if (head == null) { table = null; return; } }
            // During a match the average beside the form is hidden (skin.css), so the title does not speak of it either.
            if (tool.name == "MatchTactics") { var l = UQueryExtensions.Query(head, (string)null, "sitext").ToList(); for (int i = 0; i < l.Count; i++) { var t = l[i].TryCast<TextElement>(); if (t != null && t.text == "경기력 및 평점") t.text = "경기력"; } }
            var panes = Across(head); int n = panes.Count; if (n < 4) return; if (grow.Count != n) { Undo(true); for (int i = 0; i < n; i++) { grow.Add(0); give.Add(0); known.Add(-1f); } }
            float all = head.hierarchy.parent.layout.width, sum = 0f; for (int i = 0; i < n; i++) { float w = panes[i].style.width.keyword == StyleKeyword.Undefined && panes[i].style.width.value.unit == LengthUnit.Pixel ? panes[i].style.width.value.value : panes[i].layout.width - give[i]; if (Mathf.Abs(w - known[i]) > 1f) { if (known[i] >= 0f) grow[i] = 0f; known[i] = w; } sum += w; }
            for (int i = 0; i < n; i++) Need(panes[i], i); var rows = UQueryExtensions.Query(table, (string)null, "streamed-table__row").ToList(); var lines = new List<List<VisualElement>>();
            for (int r = 0; r < rows.Count; r++) { var c = rows[r].Q((string)null, "streamed-table__cell"); if (c == null) continue; var line = Across(c.hierarchy.parent); if (line.Count != n) continue; lines.Add(line); for (int i = 0; i < n; i++) Need(line[i], i); }
            float free = all - sum - 8f, want = 0f; foreach (float g in grow) want += g; float k = free <= 0f || want <= 0f ? 0f : Mathf.Min(1f, free / want), rest = Mathf.Max(0f, free - want * k), part = 0f, laid = 0f;
            for (int i = 0; i < n; i++) { part += grow[i] * k + rest * known[i] / sum; give[i] = Mathf.Max(0f, Mathf.Floor(part - laid)); laid += give[i]; float w = give[i] < 1f ? -1f : known[i] + give[i]; Least(panes[i], w); foreach (var line in lines) Least(line[i], w); }
        }
        void Need(VisualElement cell, int i)
        {
            var l = UQueryExtensions.Query(cell, (string)null, "sitext").ToList(); for (int j = 0; j < l.Count; j++) { var t = l[j].TryCast<TextElement>(); if (t == null || string.IsNullOrEmpty(t.text) || t.resolvedStyle.textOverflow != TextOverflow.Ellipsis || !(t.contentRect.width > 4f)) continue; float more = t.MeasureTextSize(t.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x - t.contentRect.width; if (more > 0.8f && give[i] + more + 3f > grow[i]) grow[i] = Mathf.Min(140f, give[i] + more + 3f); }
        }
        static List<VisualElement> Across(VisualElement p) { var o = new List<VisualElement>(); for (int i = 0; i < p.hierarchy.childCount; i++) { var c = p.hierarchy[i]; if (c.layout.width > 1f && c.resolvedStyle.position != Position.Absolute) o.Add(c); } o.Sort((a, b) => a.layout.x.CompareTo(b.layout.x)); return o; }
        static void Least(VisualElement e, float w) { var now = e.style.minWidth; if (w < 0f) { if (now.keyword != StyleKeyword.Null) e.style.minWidth = StyleKeyword.Null; } else if (now.keyword != StyleKeyword.Undefined || Mathf.Abs(now.value.value - w) > 0.4f) e.style.minWidth = w; }
        void Undo(bool keep = false)
        {
            try { if (table != null && table.panel != null) { foreach (var p in Across(head)) Least(p, -1f); var c = UQueryExtensions.Query(table, (string)null, "streamed-table__cell").ToList(); for (int i = 0; i < c.Count; i++) Least(c[i], -1f); } } catch { } grow.Clear(); give.Clear(); known.Clear(); if (!keep) table = head = null;
        }
        public static string Dump() { string w = ""; foreach (var c in lists) { w += "list\n"; for (int i = 0; i < c.grow.Count; i++) w += i + ": " + c.known[i] + " +" + c.give[i] + " wants " + c.grow[i] + "\n"; } return w; }
    }
}
