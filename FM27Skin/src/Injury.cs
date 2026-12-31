using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The medical centre writes how long a player has been out (its own name for it: injurytimemissed) and how long he still will be, both as a bare length of time.
    // Here the words say which is which, and the time that is left takes a colour: days green, weeks amber, months red.
    public static class Injury
    {
        static readonly Regex since = new Regex(@"^(\d+) ?(일|주|개월|년) \(현재 부상\)$"), left = new Regex(@"^\d+( ?- ?\d+)? ?(일|주|개월|년)$");
        static readonly Dictionary<IntPtr, (TextElement T, string Was, string Now)> words = new Dictionary<IntPtr, (TextElement, string, string)>(); static readonly Dictionary<IntPtr, (VisualElement Box, VisualElement Text)> pills = new Dictionary<IntPtr, (VisualElement, VisualElement)>(); static float next;

        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.2f)) return; var page = on ? Look.Up(root, "MedicalCentreCurrentInjuriesReport") : null; if (page == null || page.panel == null) { if (words.Count + pills.Count > 0) Clear(); return; }
            var l = UQueryExtensions.Query(page, (string)null, "sitext").ToList();
            for (int i = 0; i < l.Count; i++)
            {
                var t = l[i].TryCast<TextElement>(); string w = t?.text; if (string.IsNullOrEmpty(w) || w.Length > 24) continue;
                var m = since.Match(w); if (m.Success) Write(t, w, "다친 지 " + m.Groups[1].Value + m.Groups[2].Value); else if (w == "복귀" && t.ClassListContains("table-header-xs")) Write(t, w, "복귀까지");
                var box = t.hierarchy.parent; if (box == null || box.name != "Background") continue; var q = left.Match(w); if (q.Success) { box.style.backgroundColor = Shade(q.Groups[2].Value); t.style.color = Color.white; pills[box.Pointer] = (box, t); } else if (pills.Remove(box.Pointer, out var was)) Bare(was);
            }
        }
        static Color Shade(string unit) => unit == "일" ? new Color(0.10f, 0.50f, 0.29f) : unit == "주" ? new Color(0.66f, 0.40f, 0.04f) : new Color(0.72f, 0.17f, 0.19f);  // white letters are read on all three, in every theme
        static void Write(TextElement t, string was, string now) { t.text = now; words[t.Pointer] = (t, was, now); }
        static void Bare((VisualElement Box, VisualElement Text) p) { p.Box.style.backgroundColor = StyleKeyword.Null; p.Text.style.color = StyleKeyword.Null; }
        static void Clear()
        {
            foreach (var x in words.Values) try { if (x.T.panel != null && x.T.text == x.Now) x.T.text = x.Was; } catch { } foreach (var b in pills.Values) try { Bare(b); } catch { } words.Clear(); pills.Clear();
        }
    }
}
