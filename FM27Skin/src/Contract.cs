using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Contract talks: a button on each bonus and clause that picks the game's own "remove and exclude" from the list behind the padlock,
    // so that it takes one press. Only the game's own choice is used; rows without that choice get no button.
    public static class Contract
    {
        class Row { public VisualElement Bin, Button, Hold; public Label Text; public SIDropdown Lock; public string Look, State; public bool Over, Open; }
        static readonly Dictionary<IntPtr, Row> rows = new Dictionary<IntPtr, Row>(); static float next; static Vector2 last;

        public static void Tick(VisualElement root, bool on)
        {
            if (!on || root == null || root.panel == null) { if (rows.Count > 0) Clear(); return; }
            Press(); float now = Time.realtimeSinceStartup; if (Look.Turn(ref next, 0.3f)) Scan(root); if (rows.Count == 0) return;
            var m = Mouse.current; VisualElement over = null; if (m != null) { last = m.position.ReadValue(); over = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(last.x, Screen.height - last.y))); }
            foreach (var r in rows.Values) { if (r.Button.panel == null) { r.Over = r.Open = false; continue; } r.Over = over != null && over.Pointer == r.Button.Pointer; var mid = root.panel.Pick(r.Button.worldBound.center); r.Open = mid != null && mid.Pointer == r.Button.Pointer; Show(r); }
        }
        static void Scan(VisualElement root)
        {
            List<IntPtr> gone = null; foreach (var k in rows) if (k.Value.Bin.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { try { rows[k].Hold.RemoveFromHierarchy(); } catch { } rows.Remove(k); }
            var lists = UQueryExtensions.Query(root, "add-on-list", (string)null).ToList();
            for (int i = 0; i < lists.Count; i++) { var bins = UQueryExtensions.Query(lists[i], "remove-button-enabled", (string)null).ToList(); for (int j = 0; j < bins.Count; j++) Take(bins[j]); }
        }
        static void Take(VisualElement bin)
        {
            if (rows.ContainsKey(bin.Pointer)) return; var line = bin.hierarchy.parent; var hold = line?.Q("lock-button-enabled", (string)null); var d = hold?.Q("buttons-dropdown-icon-base-default", (string)null)?.TryCast<SIDropdown>(); if (d == null) return;
            var b = new VisualElement { name = "FMWindowsExclude", pickingMode = PickingMode.Position }; var s = b.style; s.height = 26; s.flexShrink = 0; s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 1; Ui.Pad(b, 10, 0); Ui.Radius(b, 6);
            var t = Ui.Text("제외", 13); t.pickingMode = PickingMode.Ignore; b.Add(t); Css.Apply(t, true); 
            // The place around the button takes the colour the game gives the row (agreed, refused), or the row would have a hole there.
            var w = new VisualElement { name = "FMWindowsExcludeHold", pickingMode = PickingMode.Ignore }; w.style.flexShrink = 0; w.style.alignSelf = Align.Stretch; w.style.justifyContent = Justify.Center; w.Add(b); line.hierarchy.Insert(line.hierarchy.IndexOf(bin), w); rows[bin.Pointer] = new Row { Bin = bin, Hold = w, Button = b, Text = t, Lock = d };
        }
        static readonly string[] States = { "contract-negotiation-status-accepted", "contract-negotiation-status-changed", "contract-negotiation-status-rejected", "contract-negotiation-status-invalid" };
        static readonly Color Red = new Color(1f, 0.42f, 0.42f, 1f);
        static void Show(Row r)
        {
            string st = null; foreach (string x in States) if (r.Bin.ClassListContains(x)) st = x; if (st != r.State) { if (r.State != null) r.Hold.RemoveFromClassList(r.State); if (st != null) r.Hold.AddToClassList(st); r.State = st; }
            bool can = Can(r); string look = can + "/" + r.Over + Theme.Seal; if (look == r.Look) return; r.Look = look; var c = Theme.Light ? new Color(0.78f, 0.16f, 0.18f, 1f) : Red; var s = r.Button.style;
            s.visibility = can ? StyleKeyword.Null : Visibility.Hidden;  // keeps its place, so that the amounts stay in line
            s.backgroundColor = new Color(c.r, c.g, c.b, r.Over ? 0.30f : 0.12f); s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = new Color(c.r, c.g, c.b, 0.55f); r.Text.style.color = c;
        }
        static bool Can(Row r) { try { return r.Lock.panel != null && r.Lock.enabledInHierarchy && Choice(r.Lock) >= 0; } catch { return false; } }
        // The place of "remove and exclude" in the list, or -1: three steps of the padlock, then this one. Pay, fees and length only have the three, locked rows none.
        static int Choice(SIDropdown d) => d.ChoicesCount == 4 ? 3 : -1;
        // The game closes an open list on the press itself, before this looks. So the button must have been free in the frame before: under the
        // mouse, or, when the mouse came in the same moment, in its middle.
        static void Press()
        {
            var m = Mouse.current; if (rows.Count == 0 || m == null || !m.leftButton.wasPressedThisFrame) return; var at = m.position.ReadValue(); bool still = (at - last).sqrMagnitude < 4f; var hit = UiFind.At(at); if (hit == null || hit.name != "FMWindowsExclude") return;
            foreach (var r in rows.Values) if (r.Button.Pointer == hit.Pointer) { if ((still ? r.Over : r.Open) && Can(r)) r.Lock.OnSelectionChangedInternal(Choice(r.Lock)); next = 0; return; }
        }
        static void Clear() { foreach (var r in rows.Values) try { r.Hold.RemoveFromHierarchy(); } catch { } rows.Clear(); }

        public static string Dump() { var o = new System.Text.StringBuilder(); foreach (var r in rows.Values) o.AppendLine(UiFind.Text(r.Bin.hierarchy.parent.Q("primary-text", (string)null)) + " choices=" + r.Lock.ChoicesCount + " index=" + r.Lock.SelectedIndex + " " + r.Look + " " + r.Button.worldBound.ToString()); return o.Append("rows " + rows.Count + "\n").ToString(); }
    }
}
