using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The resource skin (FM27Resource) and this plugin draw the same screens. While the plugin's theme is on, the skin's style sheets are taken off the
    // screen; when it goes off they come back. Only sheets with our mark: the skins of others stay.
    public static class Aside
    {
        const string Mark = "fm-windows-skin"; static readonly List<StyleSheet> held = new List<StyleSheet>(); static bool heard;
        static bool Ours(StyleSheet s) { try { return s != null && s.rules != null && s.rules.Length > 0 && s.rules[0].complexSelectors[0].selectors[0].parts[0].value == Mark; } catch { return false; } }
        // Another skin was chosen in the preferences: what was held belongs to the old one.
        static void Chosen() => held.Clear();
        public static void Take(VisualElement root)
        {
            if (root == null) return;
            if (!heard) { heard = true; try { new Harmony(ThemePlugin.Guid + ".aside").Patch(AccessTools.Method(typeof(FM.Lattice.LatticeSubsystem), "ApplySelectedSkin"), prefix: new HarmonyMethod(typeof(Aside), nameof(Chosen))); } catch (Exception e) { Core.L.LogWarning("aside: " + e.Message); } }
            int n = 0; for (int i = root.styleSheets.count - 1; i >= 0; i--) { var s = root.styleSheets[i]; if (!Ours(s)) continue; root.styleSheets.Remove(s); if (!held.Exists(h => h.Pointer == s.Pointer)) held.Insert(0, s); n++; }
            if (n > 0) Core.L.LogInfo("Resource skin set aside: " + n + " sheets");
        }
        public static void Give(VisualElement root)
        {
            if (root == null) return; foreach (var s in held) if (s != null && !root.styleSheets.Contains(s)) root.styleSheets.Add(s); held.Clear();
        }
    }
}
