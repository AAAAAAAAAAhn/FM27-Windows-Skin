using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The page of the dynamics of the squad: who stands on which step of influence, as faces, in the place for the problems while there are none.
    public static class Pyramid
    {
        static readonly (int From, string Name, Color Tone)[] Steps = { (9000, "리더", new Color(0.36f, 0.93f, 0.40f)), (7500, "영향력이 상당함", new Color(0.78f, 0.36f, 0.95f)), (6000, "영향력이 있음", new Color(0.30f, 0.58f, 1f)), (0, "기타", new Color(0.72f, 0.76f, 0.82f)) };
        static VisualElement tile, box; static int turn = -1; static string look; static float next, wide; static readonly List<Person> faces = new List<Person>();
        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.2f)) return; var at = on && root != null ? Look.Up(root, "SquadIssues") : null; if (at != null && (at.panel == null || !UiFind.Visible(at))) at = null; if (at == null) { Undo(); return; }
            Roster.Want(); if (tile != null && (tile.Pointer != at.Pointer || look != Theme.Seal)) Undo(); tile = at; look = Theme.Seal; if (Busy(at) || at.layout.height < 150f || at.layout.width < 700f) { if (box != null) box.style.display = DisplayStyle.None; return; } if (box != null) box.style.display = DisplayStyle.Flex;
            if (!Roster.Ready) return; if (box == null || turn != Roster.Turn || Mathf.Abs(wide - at.layout.width) > 2f) { turn = Roster.Turn; wide = at.layout.width; Fill(); } foreach (var f in faces) f.Tick();
        }
        // The game lists a problem as a line of a table.
        static bool Busy(VisualElement at) { var l = UQueryExtensions.Query(at, (string)null, "streamed-table__row").ToList(); for (int i = 0; i < l.Count; i++) if (UiFind.Visible(l[i]) && l[i].worldBound.height > 5f) return true; return false; }
        static void Fill()
        {
            foreach (var f in faces) f.Clear(); faces.Clear(); if (box != null) box.RemoveFromHierarchy(); box = new VisualElement { name = "FMWindowsPyramid", pickingMode = PickingMode.Ignore }; var s = box.style; s.position = Position.Absolute; s.left = 230; s.right = 18; s.top = 8; s.bottom = 8; s.justifyContent = Justify.SpaceBetween; tile.hierarchy.Add(box);
            var men = Roster.Men.Where(m => m.Rank >= 0 && !m.Out).ToList(); /* the game counts nobody who is out on loan */ float high = (tile.layout.height - 16f - 9f) / 4f, room = tile.layout.width - 250f - 176f;
            for (int i = 0; i < 4; i++)
            {
                int k = i; var here = men.Where(m => m.Rank >= Steps[k].From && (k == 0 || m.Rank < Steps[k - 1].From)).OrderByDescending(m => m.Up).ThenByDescending(m => m.Rank).ThenByDescending(m => m.Games).ToList(); var r = new VisualElement { pickingMode = PickingMode.Ignore }; var q = r.style; q.flexDirection = FlexDirection.Row; q.alignItems = Align.Center; q.height = high; Ui.Radius(r, 8); q.backgroundColor = Theme.C(new Color(0.5f, 0.72f, 1f, 0.07f)); q.borderLeftWidth = 4; q.borderLeftColor = Tone(i); q.marginLeft = q.marginRight = 0; box.Add(r);
                var n = Ui.Text(Steps[i].Name, 13); n.style.width = 116; n.style.flexShrink = 0; n.style.marginLeft = 10; n.style.color = Theme.C(Color.white); r.Add(n); Css.Apply(n, true); var c = Ui.Text(here.Count.ToString(), 15); c.style.width = 34; c.style.flexShrink = 0; c.style.color = Tone(i); r.Add(c); Css.Apply(c, true);
                var line = new VisualElement { pickingMode = PickingMode.Ignore }; line.style.flexGrow = 1; line.style.flexDirection = FlexDirection.Row; line.style.justifyContent = Justify.Center; line.style.alignItems = Align.Center; r.Add(line); float size = Mathf.Floor(Mathf.Min(high - 6f, 42f)), each = here.Count == 0 ? 0f : room / here.Count; bool names = each > size + 86f;
                foreach (var m in here)
                {
                    var p = new Person(size, 12.5f, size / 2f); p.From(Roster.Bar, m.Who); faces.Add(p); var g = new VisualElement { pickingMode = PickingMode.Ignore }; g.style.flexDirection = FlexDirection.Row; g.style.alignItems = Align.Center; g.style.width = names ? Mathf.Min(each, 190f) : Mathf.Min(each, size + 16f); g.style.flexShrink = 0; if (!names) g.style.justifyContent = Justify.Center; line.Add(g); g.Add(p.Frame); p.Frame.pickingMode = PickingMode.Position; p.Frame.tooltip = m.Name; if (names) { p.Name.style.marginLeft = 7; p.Name.style.flexShrink = 1; g.Add(p.Name); }
                    if (!m.Up && !m.Down) continue; var a = Ui.Text(m.Up ? "▲" : "▼", 11); a.style.paddingLeft = a.style.paddingRight = 0; a.style.marginLeft = 3; a.style.flexShrink = 0; a.style.color = m.Up ? Theme.Light ? new Color(0.05f, 0.45f, 0.22f) : new Color(0.42f, 0.90f, 0.50f) : Theme.Light ? new Color(0.72f, 0.16f, 0.16f) : new Color(1f, 0.52f, 0.50f); g.Add(a);
                }
            }
        }
        static Color Tone(int i) => Theme.Light ? Attr.Deep(Steps[i].Tone) : Steps[i].Tone;
        static void Undo() { if (tile == null) return; foreach (var f in faces) f.Clear(); faces.Clear(); if (box != null) box.RemoveFromHierarchy(); box = tile = null; turn = -1; }
    }
}
