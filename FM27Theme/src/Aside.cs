using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The resource skin (FM27Resource), chosen in the game's own preferences, draws the screens by itself. While it is chosen the plugin keeps its hands off them:
    // no theme, no arrangement of pages. It adds what a skin of files cannot have: the taskbar with its windows and settings, the letters, and the few parts that
    // need code. The theme (blue, light, dark) is then that of the chosen skin. The side bar of that skin does the work of the taskbar, so it goes while the taskbar stands.
    public static class Aside
    {
        const string Main = "fm-windows-skin", Side = "fm-windows-side"; public static readonly string[] Looks = { "Blue", "Light", "Dark" };
        public static bool Based { get; private set; } public static FM.Lattice.LatticeSubsystem Game => lattice; public static string Look { get; private set; } = "Blue"; static float since = -9f;
        public static bool Settled => Time.realtimeSinceStartup > since + 1.2f;  // the plugin arranges pages again only when those of the other skin are gone
        static readonly List<StyleSheet> held = new List<StyleSheet>(); static bool covered; static float next, choose; static string wanted; static StyleSheet letters; static VisualElement lettersOn; static FM.Lattice.LatticeSubsystem lattice;

        static string Sign(StyleSheet s, int rule) { try { return s != null && s.rules != null && s.rules.Length > rule ? s.rules[rule].complexSelectors[0].selectors[0].parts[0].value : null; } catch { return null; } }
        public static bool Main_(StyleSheet s) => Sign(s, 0) == Main;
        static VisualElement Root { get { var d = UiFind.Main(); return d == null ? null : d.rootVisualElement; } }

        public static void Hook(Harmony h) => h.Patch(AccessTools.Method(typeof(FM.Lattice.LatticeSubsystem), "ApplySelectedSkin"), prefix: new HarmonyMethod(typeof(Aside), nameof(Chosen)));
        // Another skin was chosen in the preferences: what was held belongs to the old one.
        public static void Chosen(FM.Lattice.LatticeSubsystem __instance) { lattice = __instance; held.Clear(); next = 0f; }

        // The resource skin comes up a few seconds after the game's first screen. Until then the plugin put its whole theme on, only to take it off again, which made every start 2 seconds
        // longer. So when it was in use the last time, the theme waits for it: until the start screen is there, or 40 seconds.
        static bool known; public static bool Waiting => !known && Core.Stood.Value;

        // True when something changed: the skin was chosen or left, or another of its themes.
        public static bool Tick()
        {
            float now = Time.realtimeSinceStartup; if (wanted != null && now > choose) { string w = wanted; wanted = null; try { lattice?.SelectSkin(w); } catch (Exception e) { Core.L.LogWarning("skin: " + e.Message); } }
            if (now < next) return false; next = now + 0.25f; var root = Root; if (root == null) return false; bool on = false; string look = Look;
            for (int i = 0; i < root.styleSheets.count; i++) { var s = root.styleSheets[i]; if (Sign(s, 0) != Main) continue; on = true; string t = Sign(s, 1) ?? ""; foreach (var k in Looks) if (t == "fm-windows-" + k.ToLowerInvariant()) look = k; }
            if (on) known = true; else if (!known && (now > 40f || root.Q("MainMenu", (string)null) != null)) known = true; if (known && Core.Stood.Value != on) Core.Stood.Value = on;
            bool changed = on != Based || on && look != Look; if (on != Based) since = now; Based = on; Look = look; if (changed) Core.L.LogInfo(on ? "Resource skin " + look + ": the screens are left to it" : "No resource skin"); if (changed) stir = now + 0.9f; Stir(root, now);
            Cover(root); return changed;
        }
        // The game empties its store of styles when it takes another skin, and what the plugins give back in that moment keeps its old place. A rule without any effect,
        // there for a moment, makes the game work out every element again.
        static float stir; static StyleSheet spoon; static VisualElement stirred;
        static void Stir(VisualElement root, float now)
        {
            if (stirred != null) { try { stirred.styleSheets.Remove(spoon); } catch { } stirred = null; return; }
            if (stir == 0f || now < stir) return; stir = 0f; if (spoon == null) spoon = Css.Build("* { flex-grow: 0; }", ""); root.styleSheets.Add(spoon); stirred = root;
        }
        // Another font was chosen.
        public static void Fresh() { if (lettersOn != null) try { lettersOn.styleSheets.Remove(letters); } catch { } lettersOn = null; letters = null; }
        public static void Letters() { var root = Root; if (root == null) return; bool on = Based && Core.DeskEnabled.Value; Signs(root, on); Letters(root, on); }

        // ---- the side bar
        public static void Cover(bool on) { covered = on; var root = Root; if (root != null) Cover(root); }
        static void Cover(VisualElement root)
        {
            if (covered) for (int i = root.styleSheets.count - 1; i >= 0; i--) { var s = root.styleSheets[i]; if (Sign(s, 0) != Side) continue; root.styleSheets.Remove(s); if (!held.Exists(h => h.Pointer == s.Pointer)) held.Insert(0, s); }
            else if (held.Count > 0) { foreach (var s in held) if (s != null && !root.styleSheets.Contains(s)) root.styleSheets.Add(s); held.Clear(); }
        }

        // ---- the letters: a skin of files that names a font makes the game crash, so they come from here, out of the same skin.css
        // Whole rules for marks that are set in code. A skin of files has none of them.
        static StyleSheet signs; static VisualElement signsOn;
        static void Signs(VisualElement root, bool on)
        {
            if (signsOn != null && (!on || signsOn.Pointer != root.Pointer)) { try { signsOn.styleSheets.Remove(signs); } catch { } signsOn = null; }
            if (!on || signsOn != null && root.styleSheets.Contains(signs)) return; if (signs == null) { var b = new StringBuilder(); foreach (Match m in Rules(Ui.TextFile("skin.css"))) if (m.Groups[1].Value.Contains("fmw-folded") || m.Groups[1].Value.Contains("fmw-staff")) b.Append(m.Value); signs = Css.Build(b.ToString()); } root.styleSheets.Add(signs); signsOn = root;
        }
        static MatchCollection Rules(string css) => Regex.Matches(Regex.Replace(css, @"/\*.*?\*/", "", RegexOptions.Singleline), @"([^{}]+)\{([^{}]*)\}");
        static void Letters(VisualElement root, bool on)
        {
            on &= Core.UseFont.Value;
            if (lettersOn != null && (!on || lettersOn.Pointer != root.Pointer)) { try { lettersOn.styleSheets.Remove(letters); } catch { } lettersOn = null; if (!on) Theme.Again(); }
            if (!on || lettersOn != null && root.styleSheets.Contains(letters)) return; if (letters == null) letters = Css.Build(Only(Ui.TextFile("skin.css"))); root.styleSheets.Add(letters); lettersOn = root; Theme.Again();
        }
        // Of every rule the font.
        static string Only(string css)
        {
            var b = new StringBuilder(); foreach (Match m in Rules(css))
            {
                string to = m.Groups[1].Value.Replace(".fmw-player", "#PlayerReport.panel");
                foreach (var line in m.Groups[2].Value.Split(';')) if (line.TrimStart().StartsWith("-unity-font-definition")) b.Append(to).Append(" {").Append(line).Append("; }\n");
            }
            return b.ToString();
        }

        // ---- another theme is another skin of the game. The list of the game holds only what is installed.
        public static bool Has(string look) { try { if (lattice != null) foreach (var s in lattice.Skins.m_skins) if (s.Id == "FM Windows " + look) return true; } catch { } return false; }
        public static void Choose(string look) { if (look != Look && Has(look)) { wanted = "FM Windows " + look; choose = Time.realtimeSinceStartup + 0.05f; } }
    }
}
