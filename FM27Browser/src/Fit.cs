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
            catch (Exception e) { Plugin.L.LogWarning("fit: " + e.Message); }
        }
        // A scale that is not ours came from the game (its own size setting) and is the new starting point.
        static (PanelSettings P, float Given, float Set) Entry(PanelSettings p)
        {
            if (!known.TryGetValue(p.Pointer, out var e) || Mathf.Abs(p.scale - e.Set) > 0.002f) { e = (p, p.scale, p.scale); known[p.Pointer] = e; } return e;
        }
    }
}