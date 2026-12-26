using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The list beside the tactics board leaves an empty strip behind its last column while texts in other columns are cut.
    // Those columns share the strip. Only their least width is set: the width the player gave a column, and what the game keeps of it, stay as they are.
    public static class Columns
    {
        static VisualElement table, head; static readonly List<float> grow = new List<float>(), give = new List<float>(); static readonly List<float> known = new List<float>(); static float next;
        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.25f; var tool = on ? Look.Up(root, "TacticalPlannerTool") ?? Look.Up(root, "FullScreenTeamSelection") : null;
            if (table != null && (tool == null || table.panel == null || !(table.worldBound.width > 50f))) { Undo(); } if (tool == null) return;
            if (table == null) { var l = UQueryExtensions.Query(tool, (string)null, "tactics-visualiser-table").ToList(); for (int i = 0; i < l.Count; i++) if (l[i].worldBound.width > 300f && l[i].resolvedStyle.display != DisplayStyle.None) table = l[i]; head = table?.Q("column-headers", (string)null); if (head == null) { table = null; return; } }
            var panes = Across(head); int n = panes.Count; if (n < 4) return; if (grow.Count != n) { Undo(true); for (int i = 0; i < n; i++) { grow.Add(0); give.Add(0); known.Add(-1f); } }
            float all = head.hierarchy.parent.layout.width, sum = 0f; for (int i = 0; i < n; i++) { float w = panes[i].style.width.keyword == StyleKeyword.Undefined && panes[i].style.width.value.unit == LengthUnit.Pixel ? panes[i].style.width.value.value : panes[i].layout.width - give[i]; if (Mathf.Abs(w - known[i]) > 1f) { if (known[i] >= 0f) grow[i] = 0f; known[i] = w; } sum += w; }
            for (int i = 0; i < n; i++) Need(panes[i], i); var rows = UQueryExtensions.Query(table, (string)null, "streamed-table__row").ToList(); var lines = new List<List<VisualElement>>();
            for (int r = 0; r < rows.Count; r++) { var c = rows[r].Q((string)null, "streamed-table__cell"); if (c == null) continue; var line = Across(c.hierarchy.parent); if (line.Count != n) continue; lines.Add(line); for (int i = 0; i < n; i++) Need(line[i], i); }
            float free = all - sum - 8f, want = 0f; foreach (float g in grow) want += g; float k = free <= 0f || want <= 0f ? 0f : Mathf.Min(1f, free / want);
            for (int i = 0; i < n; i++) { give[i] = Mathf.Floor(grow[i] * k); float w = give[i] < 2f ? -1f : known[i] + give[i]; Least(panes[i], w); foreach (var line in lines) Least(line[i], w); }
        }
        static void Need(VisualElement cell, int i)
        {
            var l = UQueryExtensions.Query(cell, (string)null, "sitext").ToList(); for (int j = 0; j < l.Count; j++) { var t = l[j].TryCast<TextElement>(); if (t == null || string.IsNullOrEmpty(t.text) || t.resolvedStyle.textOverflow != TextOverflow.Ellipsis || !(t.contentRect.width > 4f)) continue; float more = t.MeasureTextSize(t.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x - t.contentRect.width; if (more > 0.8f && give[i] + more + 3f > grow[i]) grow[i] = Mathf.Min(140f, give[i] + more + 3f); }
        }
        static List<VisualElement> Across(VisualElement p) { var o = new List<VisualElement>(); for (int i = 0; i < p.hierarchy.childCount; i++) { var c = p.hierarchy[i]; if (c.layout.width > 1f && c.resolvedStyle.position != Position.Absolute) o.Add(c); } o.Sort((a, b) => a.layout.x.CompareTo(b.layout.x)); return o; }
        static void Least(VisualElement e, float w) { var now = e.style.minWidth; if (w < 0f) { if (now.keyword != StyleKeyword.Null) e.style.minWidth = StyleKeyword.Null; } else if (now.keyword != StyleKeyword.Undefined || Mathf.Abs(now.value.value - w) > 0.4f) e.style.minWidth = w; }
        static void Undo(bool keep = false)
        {
            try { if (table != null && table.panel != null) { foreach (var p in Across(head)) Least(p, -1f); var c = UQueryExtensions.Query(table, (string)null, "streamed-table__cell").ToList(); for (int i = 0; i < c.Count; i++) Least(c[i], -1f); } } catch { } grow.Clear(); give.Clear(); known.Clear(); if (!keep) table = head = null;
        }
        public static string Dump() { string w = ""; for (int i = 0; i < grow.Count; i++) w += i + ": " + known[i] + " +" + give[i] + " wants " + grow[i] + "\n"; return w; }
    }
}
