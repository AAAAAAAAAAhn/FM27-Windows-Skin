using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Tactics with both formations at once: art/skin.css gives the two boards a fixed width beside the list of players.
    // On a small screen the game hides that list, so there the boards take the whole row.
    public static class Boards
    {
        static readonly List<VisualElement> wide = new List<VisualElement>(); static float next;

        public static void Tick(VisualElement root, bool on)
        {
            if (!on || root == null || root.panel == null) { foreach (var b in wide) Fill(b, false); wide.Clear(); return; }
            float now = Time.realtimeSinceStartup; if (!Look.Turn(ref next, Look.Old ? 0.1f : 0.25f)) return;
            for (int i = wide.Count - 1; i >= 0; i--) if (wide[i].panel == null || !Alone(wide[i])) { Fill(wide[i], false); wide.RemoveAt(i); }
            var all = UQueryExtensions.Query(root, "PitchesWidthStyleSetter", (string)null).ToList();
            for (int i = 0; i < all.Count; i++) { var b = all[i]; if (wide.Exists(x => x.Pointer == b.Pointer) || !Alone(b)) continue; Fill(b, true); wide.Add(b); }
        }
        static bool Alone(VisualElement board)
        {
            if (!board.ClassListContains("fmc-left-content")) return false;
            return Hidden(board, "HideOnBothForSmallBreakpoint") || Hidden(board, "HideOnBothForFMCTactics");
        }
        static bool Hidden(VisualElement board, string list) { var e = board.hierarchy.parent?.Q(list, (string)null); return e != null && e.resolvedStyle.display == DisplayStyle.None; }
        static void Fill(VisualElement board, bool on)
        {
            board.style.flexGrow = on ? 1f : StyleKeyword.Null; board.style.marginLeft = on ? 0f : StyleKeyword.Null;
            var row = board.hierarchy.parent; if (row == null) return;
            for (int i = 0; i < row.hierarchy.childCount; i++) { var c = row.hierarchy[i]; if (c.Pointer != board.Pointer && c.Q("HideOnBothForSmallBreakpoint", (string)null) != null) c.style.flexGrow = on ? 0f : StyleKeyword.Null; }
        }
    }
}
