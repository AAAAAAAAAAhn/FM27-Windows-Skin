using System;
using System.Collections.Generic;
using System.Linq;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Lists of players elsewhere (search, shortlist, other clubs): a small sign behind the name of a player a scout is looking at for us.
    public static class Scouted
    {
        class Mark { public TextElement Name; public string Said; public Asking.Q Q, Who; public TypedValue Of; public VisualElement Sign; public float Since; }
        static readonly Dictionary<IntPtr, Mark> marks = new Dictionary<IntPtr, Mark>(); static float next, slow; static string look; static Asking.Q me; static VisualElement bar;
        public static void Tick(VisualElement root, bool on)
        {
            if (look != Theme.Seal || !on) { if (marks.Count > 0) { foreach (var m in marks.Values) Free(m); marks.Clear(); } look = Theme.Seal; if (!on || root == null) { Asking.Drop(me); me = null; return; } } if (!Look.Turn(ref next, 0.15f)) return;
            foreach (var m in marks.Values) { if (m.Name.panel == null) continue; if (m.Name.text != m.Said) { m.Said = m.Name.text; Asking.Drop(m.Q); Asking.Drop(m.Who); m.Q = m.Who = null; m.Since = Time.realtimeSinceStartup; } if (m.Q == null) { if (Time.realtimeSinceStartup - m.Since > 0.1f) Ask(m); Seen(m, false); } else if (m.Q.Come) { bool yes = Live.Bool(m.Q.Text); if (yes && m.Who == null) m.Who = Asking.Ask(m.Of, "Name"); Seen(m, yes && m.Who.Come && Finder.Plain(m.Who.Text ?? "").Trim() == Finder.Plain(m.Said).Trim()); } }  // the club and the country in the same row belong to the same player, only the name gets the sign
            if (!Look.Turn(ref slow, 0.7f)) return; foreach (var k in marks.Where(x => x.Value.Name.panel == null).Select(x => x.Key).ToList()) { Free(marks[k]); marks.Remove(k); }
            if (Look.Up(root, "SquadScreen") != null || Look.Up(root, "TacticalPlannerTool") != null) return; var b = Roster.Bar; var g = Roster.Game; if (b == null || g == null) return; if (me == null || bar == null || bar.Pointer != b.Pointer) { Asking.Drop(me); bar = b; me = Asking.Ask(b, g, "GameCurrentManager"); return; } if (!me.Come || me.Raw == null) return;
            var tables = UQueryExtensions.Query(root, (string)null, "streamed-list-view").ToList(); for (int i = 0; i < tables.Count; i++) { if (!UiFind.Visible(tables[i])) continue; var rows = UQueryExtensions.Query(tables[i], (string)null, "streamed-table__row").ToList(); for (int r = 0; r < rows.Count && marks.Count < 200; r++) { if (!UiFind.Visible(rows[r])) continue; var cell = rows[r].Q((string)null, "streamed-table__cell"); if (cell == null) continue; foreach (var t in Numbers.NamesOf(cell)) if (!marks.ContainsKey(t.Pointer) && !string.IsNullOrEmpty(t.text)) { marks[t.Pointer] = new Mark { Name = t, Said = t.text, Since = Time.realtimeSinceStartup }; break; } } }
        }
        static void Ask(Mark m) { foreach (string w in Numbers.Who(m.Name)) { var p = Asking.Source(m.Name, w); if (p == null || p.DataType?.Name != "PersonReference") continue; m.Of = p; m.Q = Asking.Ask(p, "IsBeingScouted", ("human", me.Raw)); return; } m.Since = Time.realtimeSinceStartup + 3f; }  // a club, a score: not a person
        static void Seen(Mark m, bool yes)
        {
            if (m.Sign == null) { if (!yes || m.Name.hierarchy.parent == null) return; m.Sign = Lines.Tag(m.Name, "맡김", "맡김", Theme.Light ? new Color(0.45f, 0.28f, 0.72f) : new Color(0.78f, 0.66f, 1f)); m.Sign.name = "FMWindowsScouted"; } var d = yes ? DisplayStyle.Flex : DisplayStyle.None; if (m.Sign.style.display != d) m.Sign.style.display = d;
        }
        static void Free(Mark m) { Asking.Drop(m.Q); Asking.Drop(m.Who); m.Who = null; if (m.Sign != null) m.Sign.RemoveFromHierarchy(); m.Sign = null; m.Q = null; }
        public static string Dump() => "me=" + (me?.Raw != null) + " " + string.Join("\n", marks.Values.Where(m => m.Name.panel != null).Select(m => Finder.Plain(m.Said) + " " + (m.Q == null ? "not asked: " + string.Join(",", Numbers.Who(m.Name)) : m.Q.Come + " " + m.Q.Text)));
    }
}
