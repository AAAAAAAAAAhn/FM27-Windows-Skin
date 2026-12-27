using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Rows that other plugins put into the game's message list. They are written for the dark ground, some in plain white. On a pale ground
    // their letters get a colour that can be read; nothing of those plugins is changed, and their own colour comes back with the theme.
    public static class Guests
    {
        static readonly Dictionary<IntPtr, (TextElement E, Color Was, Color Set)> known = new Dictionary<IntPtr, (TextElement, Color, Color)>(); static float next; static string seal; static bool turned; // A row also keeps the letters of the theme it was made in, so after a change dark ones are looked for as well.
        public static void Tick(bool on)
        {
            if (!on || seal != Theme.Seal) { if (known.Count > 0) Back(); if (on && seal != null) turned = true; seal = Theme.Seal; if (!on) return; } if (!Theme.Light && !turned) return;
            if (!Look.Turn(ref next, 0.6f)) return; if (list != null && !Good(list)) list = null; if (list == null && !Find()) { next = Time.realtimeSinceStartup + 1.2f; return; }
            for (int i = 0; i < list.hierarchy.childCount; i++) { var row = list.hierarchy[i]; if (Row(row)) Ui.Each(row, e => { var t = e.TryCast<TextElement>(); if (t != null) Fix(t); }, 0, 12); }
        }
        // Several parts of the screen are called Messages; the right one holds such a row.
        static VisualElement list; static bool Row(VisualElement e) => e.name != null && e.name.Contains("InboxRow");
        // The game builds the list anew now and then and may keep the old one, out of sight or without the rows.
        static bool Good(VisualElement e)
        {
            if (e.panel == null || !(e.worldBound.width > 1f)) return false; for (var p = e; p != null; p = p.hierarchy.parent) if (p.resolvedStyle.display == DisplayStyle.None) return false;
            for (int k = 0; k < e.hierarchy.childCount && k < 12; k++) if (Row(e.hierarchy[k])) return true; return false;
        }
        static bool Find()
        {
            if (Ui.Root == null) return false; var all = UQueryExtensions.Query(Ui.Root, "Messages", (string)null).ToList(); for (int i = 0; i < all.Count; i++) if (Good(all[i])) { list = all[i]; return true; } return false;
        }
        static void Fix(TextElement t)
        {
            var c = t.resolvedStyle.color; if (known.TryGetValue(t.Pointer, out var k) && Near(k.Set, c)) return; if (c.a <= 0f || (Theme.Light ? Palette.Light(c) < 0.16f : Palette.Light(c) > 0.16f)) return;
            var to = !Theme.Light ? new Color(0.93f, 0.93f, 0.94f, c.a) : Theme.Own ? Palette.Map(c, Palette.Kind.Letter) : Theme.Letter(c); if (Near(to, c)) return; known[t.Pointer] = (t, c, to); t.style.color = to;
        }
        static void Back() { foreach (var k in known.Values) try { if (Near(k.E.style.color.value, k.Set)) k.E.style.color = k.Was; } catch { } known.Clear(); }
        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;
    }
}
