using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The game draws 1680 wide and lets the height follow the shape of the screen: 1050 on 16:10, 945 on 16:9.
    // With the taskbar below, 945 is too little and the lowest cards were cut. So a lower screen is drawn a little smaller, which gives the full height back.
    public static class Fit
    {
        const float Need = 1050f, Least = 0.8f;
        static readonly Dictionary<IntPtr, (PanelSettings P, float Given, float Set)> known = new Dictionary<IntPtr, (PanelSettings, float, float)>();

        // Has something changed that the size depends on? Cheap enough to ask often; the full look is taken every half minute besides.
        static float full; static Vector2 seen; static float scale;
        public static void Check(bool on)
        {
            try { Frame(); } catch (Exception e) { Core.L.LogWarning("frame: " + e.Message); }
            var d = UiFind.Main(); if (d == null || d.panelSettings == null) return; var a = Css.Area(); float k = d.panelSettings.scale, now = Time.realtimeSinceStartup;
            if (!Look.Old && now < full && a == seen && k == scale) return; Tick(on); full = now + 30f; seen = Css.Area(); scale = d.panelSettings.scale;
        }
        // The game writes the height of the screen into the frame that holds every page, and during a match does not write it again when the window
        // changes its size: a smaller window then cut off the foot of the page, with the button that applies a change of tactics.
        static float look, wrong;
        static void Frame()
        {
            if (!Look.Turn(ref look, 0.2f)) return; var e = UiFind.Main()?.rootVisualElement; var over = e?.hierarchy.parent; if (over == null) return;
            var h = e.style.height; var t = e.style.top; float real = over.layout.height, now = Time.realtimeSinceStartup;
            if (!(real > 200f) || h.keyword != StyleKeyword.Undefined || h.value.unit != LengthUnit.Pixel || Mathf.Abs(t.value.value) > 0.5f || Mathf.Abs(h.value.value - real) < 1f) { wrong = 0f; return; }
            if (wrong == 0f) { wrong = now; return; } if (now - wrong < 0.3f) return;   // the game may still be at it
            Core.L.LogInfo("Frame " + h.value.value + " -> " + real); e.style.height = real; wrong = 0f;
        }
        public static void Tick(bool on)
        {
            try
            {
                var docs = UiFind.Docs(); var main = docs.Find(x => x.gameObject.name == "MainUIDocument"); if (main == null || main.panelSettings == null || main.panelSettings.scaleMode != PanelScaleMode.ScaleWithScreenSize) return;
                var area = Css.Area(); var mine = Entry(main.panelSettings); float natural = area.y * mine.P.scale / mine.Given, k = on ? Mathf.Clamp(natural / Need, Least, 1f) : 1f; if (k > 0.985f) k = 1f;
                foreach (var d in docs)
                {
                    var p = d.panelSettings; if (p == null || p.scaleMode != PanelScaleMode.ScaleWithScreenSize || p.referenceResolution != main.panelSettings.referenceResolution) continue;
                    var e = Entry(p); float want = e.Given * k; if (Mathf.Abs(p.scale - want) < 0.004f) continue; p.scale = want; known[p.Pointer] = (p, e.Given, want);
                }
            }
            catch (Exception e) { Core.L.LogWarning("fit: " + e.Message); }
        }
        // A scale that is not ours came from the game (its own size setting) and is the new starting point.
        static (PanelSettings P, float Given, float Set) Entry(PanelSettings p)
        {
            if (!known.TryGetValue(p.Pointer, out var e) || Mathf.Abs(p.scale - e.Set) > 0.002f) { e = (p, p.scale, p.scale); known[p.Pointer] = e; } return e;
        }
    }
}