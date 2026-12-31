using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The number of a person, "(ID: 28120042)" beside the name: one press puts it on the clipboard, for those who make face packs. The words stay the game's own,
    // so the line shows only where the game itself writes it.
    public static class Ident
    {
        static readonly List<TextElement> all = new List<TextElement>(); static float next; static IntPtr lit; static bool down;
        static string Digits(TextElement t) { string w = t.text ?? ""; if (!w.StartsWith("(ID")) return null; string n = ""; foreach (char c in w) if (c >= '0' && c <= '9') n += c; return n == "" ? null : n; }

        public static void Tick(VisualElement root, bool on)
        {
            if (!on || root == null || root.panel == null) { foreach (var t in all) Free(t); all.Clear(); lit = IntPtr.Zero; return; }
            if (Look.Turn(ref next, 0.4f)) Scan(root); if (all.Count == 0) return;
            var m = Mouse.current; if (m == null) return; var at = m.position.ReadValue(); TextElement over = null; Vector2 p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(at.x, Screen.height - at.y));
            foreach (var t in all) if (t.panel != null && t.worldBound.Contains(p)) { var hit = UiFind.At(at); if (hit != null && hit.Pointer == t.Pointer) over = t; }
            var now = over == null ? IntPtr.Zero : over.Pointer; if (now != lit) { lit = now; foreach (var t in all) Paint(t); }
            if (m.leftButton.wasPressedThisFrame) down = over != null; if (!m.leftButton.wasReleasedThisFrame) return; if (down && over != null) Copy(over); down = false;
        }
        static void Scan(VisualElement root)
        {
            var found = new List<TextElement>(); var heads = UQueryExtensions.Query(root, "ReportHeader", (string)null).ToList();
            for (int i = 0; i < heads.Count; i++) { var l = UQueryExtensions.Query(heads[i], (string)null, "sitext").ToList(); for (int j = 0; j < l.Count; j++) { var t = l[j].TryCast<TextElement>(); if (t != null && Digits(t) != null) found.Add(t); } }
            foreach (var t in all) if (!found.Exists(x => x.Pointer == t.Pointer)) Free(t); all.Clear(); all.AddRange(found); foreach (var t in all) Paint(t);
        }
        static void Paint(TextElement t)
        {
            bool on = t.Pointer == lit; var s = t.style; var c = Theme.Accent; Ui.Radius(t, 6); Ui.Border(t, new Color(c.r, c.g, c.b, on ? 0.9f : 0.4f)); s.paddingLeft = s.paddingRight = 6; s.paddingTop = s.paddingBottom = 2; s.backgroundColor = new Color(c.r, c.g, c.b, on ? 0.32f : 0.10f); t.pickingMode = PickingMode.Position;
        }
        static void Free(TextElement t)
        {
            try
            {
                var s = t.style; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = StyleKeyword.Null; s.backgroundColor = StyleKeyword.Null; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = StyleKeyword.Null;
                s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = StyleKeyword.Null; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = StyleKeyword.Null;
            }
            catch { }
        }
        static string Copy(TextElement t) { string n = Digits(t); if (n == null) return "no number"; GUIUtility.systemCopyBuffer = n; Toast.Note("고유번호를 복사했습니다", n); return n; }
        public static string Dump(bool copy) { var o = ""; foreach (var t in all) o += t.text + " " + t.worldBound + " visible=" + UiFind.Visible(t) + "\n"; if (copy && all.Count > 0) o += "copied " + Copy(all.Find(UiFind.Visible) ?? all[0]) + " -> " + GUIUtility.systemCopyBuffer + "\n"; return o + all.Count + "\n"; }
    }
}
