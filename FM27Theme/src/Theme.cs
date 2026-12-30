using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Recolours the game's own style sheets in memory: only its brand colours (violet, magenta, midnight).
    // Colours that carry meaning (positions, attributes, ratings, charts, clubs) are left alone. No game file is touched.
    public static class Theme
    {
        public static event Action Changed;  // everything the plugins have drawn has to be made again
        static readonly Dictionary<int, Color[]> originals = new Dictionary<int, Color[]>();
        static readonly List<StyleSheet> sheets = new List<StyleSheet>();
        static float tidy; static bool applied, wasLight; static string was; static float next; static string used;
        public static Color Accent = new Color(0.118f, 0.545f, 1f, 1f);
        public static Color Line { get { var c = Own ? Palette.Line : new Color(0.40f, 0.65f, 0.95f); c.a = 0.34f; return c; } }

        public static bool Own => Mode == "Custom"; public static bool Light => Mode == "Light" || Own && Palette.Pale; public static bool Gray => Mode == "Dark";
        public static string Mode { get { if (Aside.Based) return Aside.Look; string m = Core.ThemeMode.Value; return m.Equals("Light", StringComparison.OrdinalIgnoreCase) ? "Light" : m.Equals("Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : m.Equals("Custom", StringComparison.OrdinalIgnoreCase) ? "Custom" : "Blue"; } }
        static int turn, dress; public static string Seal => (Own ? "Custom" + turn : Mode) + (dress > 0 ? "/" + dress : "");  // changes whenever something drawn in the old colours has to be made again
        public static string Title => Own ? "내 색상" : Light ? "라이트" : Gray ? "다크" : "블루";
        public static Color C(Color c) => Own ? Palette.Map(c, Palette.Kind.Any) : Light ? Flip(c) : Gray ? Ash(c) : c;
        public static void Swap() { string m = Mode; if (Aside.Based) { Aside.Choose(m == "Blue" ? "Light" : m == "Light" ? "Dark" : "Blue"); return; } Core.ThemeMode.Value = m == "Blue" ? "Light" : m == "Light" ? "Dark" : m == "Dark" && Palette.Made ? "Custom" : "Blue"; }

        // The dark theme: blue grounds and blue-white letters lose their blue, the lively accents and thin veils keep it.
        public static Color Ash(Color c)
        {
            if (c.a < 0.35f) return c; Hsl(c, out float h, out float s, out float l); if (h < 185f || h > 285f || s < 0.08f) return c; if (s > 0.55f && l > 0.40f && l < 0.80f) return c;
            var r = l > 0.55f ? Rgb(220, Mathf.Min(s, 0.12f), l) : Rgb(220, 0.09f, 0.03f + l * 0.52f); r.a = c.a; return r;
        }
        // The same for the drawn grounds.
        public static void Ash(Color32[] p) { for (int i = 0; i < p.Length; i++) { var c = p[i]; int hi = Math.Max(c.r, Math.Max(c.g, c.b)), lo = Math.Min(c.r, Math.Min(c.g, c.b)); if (c.b < hi) continue; float l = (hi + lo) / 510f, k = l > 0.55f ? 1f : 0.52f + 0.48f * Mathf.Clamp01((l - 0.25f) / 0.30f), v = (0.03f * (1f - l) + l * k) * 255f; p[i] = new Color32((byte)(v * 0.95f), (byte)(v * 0.98f), (byte)Mathf.Min(255f, v * 1.06f), c.a); } }

        // Turns a colour made for a dark screen into its partner for a light one: dark surfaces become pale blue, white becomes navy,
        // bright yellow and green become deep enough to read. Lively mid tones (buttons, positions) stay.
        public static Color Flip(Color c)
        {
            if (c.a <= 0f) return c; Hsl(c, out float h, out float s, out float l); if (c.a < 0.3f && l > 0.9f) return new Color(0.16f, 0.42f, 0.76f, c.a); bool blue = h >= 195 && h <= 265, plain = s < 0.25f || (blue && (l > 0.72f || l < 0.32f)) || l > 0.97f || l < 0.03f; Color r;
            if (l > 0.62f) { if (blue && s > 0.6f && l < 0.72f) return c; r = plain ? Rgb(215, 0.46f, 0.16f + (1f - l) * 0.72f) : Rgb(h, Mathf.Min(s, 0.85f), h > 40 && h < 185 ? 0.27f : 0.40f); }
            else if (l < 0.30f || (s < 0.25f && l < 0.48f)) r = plain ? Rgb(211, 0.50f, 0.945f - l * 0.28f) : Rgb(h, Mathf.Min(s, 0.5f), 0.83f);
            else if (!plain && h > 38 && h < 185 && l > 0.40f) r = Rgb(h, Mathf.Min(s, 0.85f), 0.30f);
            else if (!plain && h >= 15 && h <= 38 && l > 0.45f) r = Rgb(h, s, 0.40f);
            else return c;
            r.a = c.a; return r;
        }
        // The same for a colour that only letters have: whatever its hue, deep enough to read on pale ground, and never fainter than half.
        public static Color Letter(Color c)
        {
            if (c.a <= 0f) return c; float a = Mathf.Max(c.a, 0.66f); c = Flip(new Color(c.r, c.g, c.b, 1f)); Hsl(c, out float h, out float s, out float l);
            for (int i = 0; i < 40; i++) { var q = c.linear; if (0.2126f * q.r + 0.7152f * q.g + 0.0722f * q.b < 0.125f) break; l *= 0.96f; c = Rgb(h, s, l); } c.a = a; return c;
        }
        // Colours of a sheet that are used for letters and nothing else, directly or by a variable.
        static HashSet<int> Inks(StyleSheet s)
        {
            var ink = new HashSet<int>(); var other = new HashSet<int>(); if (s.rules == null) return ink; var vi = new HashSet<string>(); var vo = new HashSet<string>(); var def = new List<(string N, int I, string Of)>();
            foreach (var rule in s.rules) foreach (var p in rule.properties)
            {
                bool var = p.name.StartsWith("--"), text = p.name == "color";
                foreach (var h in p.values) { if (h.valueType == StyleValueType.Color) { if (var) def.Add((p.name, h.valueIndex, null)); else (text ? ink : other).Add(h.valueIndex); } else if (h.valueType == StyleValueType.Variable) { string v = s.strings[h.valueIndex]; if (var) def.Add((p.name, -1, v)); else (text ? vi : vo).Add(v); } }
            }
            for (int k = 0; k < 6; k++) foreach (var d in def) if (d.Of != null) { if (vi.Contains(d.N)) vi.Add(d.Of); if (vo.Contains(d.N)) vo.Add(d.Of); }
            foreach (var d in def) if (d.I >= 0) { if (vi.Contains(d.N) && !vo.Contains(d.N)) ink.Add(d.I); else other.Add(d.I); }
            ink.ExceptWith(other); return ink;
        }
        // Most letters take their colour from a variable that grounds and lines use too. Where the partner of such a colour is too pale to read,
        // the letters get a colour of their own at the end of the table; the variable stays as it is for all others.
        static readonly List<(StyleProperty P, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<StyleValueHandle> Was)> split = new List<(StyleProperty, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<StyleValueHandle>)>();
        static readonly Dictionary<int, int> own = new Dictionary<int, int>();
        static readonly HashSet<int> brand = new HashSet<int>();  // the game's own accent colours
        static int Split(Dictionary<int, Color> map)
        {
            var defs = new Dictionary<string, (Color C, string Of, bool Odd, bool Hot)>(); Color Now(Color c) { if (map.TryGetValue(Key(c), out var t)) { t.a = c.a; return t; } return c; }
            foreach (var s in sheets)
            {
                var cols = s.colors; if (cols == null || s.rules == null) continue;
                foreach (var rule in s.rules) foreach (var p in rule.properties)
                {
                    if (!p.name.StartsWith("--")) continue; (Color, string, bool, bool) d = (default, null, true, false);
                    foreach (var h in p.values) { if (h.valueType == StyleValueType.Color) d = (Now(cols[h.valueIndex]), null, false, brand.Contains(Key(cols[h.valueIndex]))); else if (h.valueType == StyleValueType.Variable) d = (default, s.strings[h.valueIndex], false, false); }
                    if (defs.TryGetValue(p.name, out var o) && (o.C != d.Item1 || o.Of != d.Item2)) d.Item3 = true; defs[p.name] = d;
                }
            }
            int n = 0;
            foreach (var s in sheets)
            {
                var cols = s.colors; if (cols == null || s.rules == null) continue; var more = new List<Color>(); 
                foreach (var p in Words(s))
                {
                    var vals = p.values; Color c = default; bool ok = false, hot = false;
                    foreach (var h in vals) { if (h.valueType == StyleValueType.Color) { c = Now(cols[h.valueIndex]); hot = brand.Contains(Key(cols[h.valueIndex])); ok = true; } else if (h.valueType == StyleValueType.Variable) { string v = s.strings[h.valueIndex]; for (int k = 0; k < 8 && v != null; k++) { if (!defs.TryGetValue(v, out var d) || d.Odd) break; if (d.Of == null) { c = d.C; hot = d.Hot; ok = true; break; } v = d.Of; } } }
                    if (!ok || c.a <= 0f) continue; Hsl(c, out float ch, out float cs, out float cl); if (cl < 0.30f && (cs < 0.25f || ch >= 195f && ch <= 265f || cl < 0.03f)) continue;  // dark letters lie on bright signs, which turn deep: they turn pale
                    Color word; if (Own) { word = hot ? Palette.Accent : Palette.Map(c, Palette.Kind.Letter); word.a = c.a; if (!hot && Same(word, Palette.Map(c, Palette.Kind.Any))) continue; }
                    else { word = Letter(c); var f = Flip(c); var q = f.linear; if (0.2126f * q.r + 0.7152f * q.g + 0.0722f * q.b < 0.14f && f.a >= 0.6f) continue; }
                    split.Add((p, vals)); p.values = new[] { new StyleValueHandle(cols.Length + more.Count, StyleValueType.Color) }; more.Add(word); n++;
                }
                if (more.Count == 0) continue; var all = new Color[cols.Length + more.Count]; for (int i = 0; i < cols.Length; i++) all[i] = cols[i]; for (int i = 0; i < more.Count; i++) all[cols.Length + i] = more[i]; s.colors = all; own[s.GetInstanceID()] = cols.Length;
            }
            return n;
        }
        // Lines on pale ground: a soft blue in place of the glow.
        public static Color Edge(Color c) { if (c.a <= 0f) return c; Hsl(c, out float h, out float s, out float l); if (h >= 195 && h <= 265 || l > 0.9f) { var r = Rgb(212, 0.62f, 0.62f); r.a = Mathf.Min(1f, c.a * 0.9f); return r; } return Flip(c); }
        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;
        public static void Hsl(Color c, out float h, out float s, out float l)
        {
            float a = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), b = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), d = a - b; l = (a + b) / 2; h = 0; s = 0; if (d < 0.0001f) return;
            s = d / (1f - Mathf.Abs(2f * l - 1f)); h = 60f * (a == c.r ? (c.g - c.b) / d + 6f : a == c.g ? (c.b - c.r) / d + 2f : (c.r - c.g) / d + 4f); h %= 360f;
        }
        public static Color Rgb(float h, float s, float l)
        {
            float k = (1f - Mathf.Abs(2f * l - 1f)) * s, x = k * (1f - Mathf.Abs(h / 60f % 2f - 1f)), m = l - k / 2; int i = (int)(h / 60f) % 6;
            var v = i == 0 ? new Vector3(k, x, 0) : i == 1 ? new Vector3(x, k, 0) : i == 2 ? new Vector3(0, k, x) : i == 3 ? new Vector3(0, x, k) : i == 4 ? new Vector3(x, 0, k) : new Vector3(k, 0, x); return new Color(v.x + m, v.y + m, v.z + m, 1f);
        }

        // The properties of a sheet that give letters their colour, without those of Unity's own controls.
        static List<StyleProperty> Words(StyleSheet s)
        {
            var r = new List<StyleProperty>();
            foreach (var rule in s.rules)
            {
                bool unity = false; if (rule.complexSelectors != null) foreach (var c in rule.complexSelectors) try { var p = c.selectors[c.selectors.Length - 1].parts; unity = p.Length > 0 && (p[0].value ?? "").StartsWith("unity-"); break; } catch { }
                if (!unity) foreach (var p in rule.properties) if (p.name == "color") r.Add(p);
            }
            return r;
        }
        // Which entries of a sheet's colour table belong to the game (Unity's own controls are light already).
        static HashSet<int> Games(StyleSheet s)
        {
            var r = new HashSet<int>(); if (s.rules == null) return r;
            foreach (var rule in s.rules)
            {
                bool unity = false; if (rule.complexSelectors != null) foreach (var c in rule.complexSelectors) try { var p = c.selectors[c.selectors.Length - 1].parts; unity = p.Length > 0 && (p[0].value ?? "").StartsWith("unity-"); break; } catch { }
                foreach (var p in rule.properties)
                {
                    if (unity || p.name.StartsWith("--unity-") || (p.name.StartsWith("--theme-") && !p.name.StartsWith("--theme-co"))) continue;
                    foreach (var h in p.values) if (h.valueType == StyleValueType.Color) r.Add(h.valueIndex);
                }
            }
            return r;
        }

        static Color Hex(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        static int Key(Color c) => (Mathf.RoundToInt(c.r * 255) << 16) | (Mathf.RoundToInt(c.g * 255) << 8) | Mathf.RoundToInt(c.b * 255);

        static Dictionary<int, Color> Map()
        {
            var a = Accent; var deep = Color.Lerp(a, Color.black, 0.24f); var light = Color.Lerp(a, Color.white, 0.30f); var pale = Color.Lerp(a, Color.white, 0.68f);
            var m = new Dictionary<int, Color>();
            foreach (int k in new[] { 0xA300DB, 0x6E0FD7, 0x8B3FDF, 0x882DF0, 0x641EAA, 0x570DA8, 0xA40FC7 }) m[k] = deep;
            foreach (int k in new[] { 0xC20FFF, 0xC7005A, 0xFA0070, 0xE50F51, 0x8959C5, 0x7871F7 }) m[k] = a;
            foreach (int k in new[] { 0xDA71FE, 0xAF78FF, 0xC299FF, 0xEB85FF, 0xD493F5, 0xF23670 }) m[k] = light;
            // The game keeps a green of its own for everything about tactics: here its buttons and lines take the accent, its grounds (below) those of the skin.
            m[0x126658] = deep; m[0x188B78] = a; m[0x1DA68F] = light;
            m[0xF2CCFF] = pale; brand.Clear(); foreach (int k in m.Keys) brand.Add(k); m[0xE6E6FA] = Hex(0xE6EDF7); m[0xD2C8F5] = Hex(0xC9D6E8);
            m[0x6F5282] = Color.Lerp(deep, Hex(0x3A4454), 0.55f);
            m[0x321450] = Hex(0x14366F); m[0x190A28] = Hex(0x0C2350); m[0x0F1025] = Hex(0x0A1D45); m[0x15122C] = Hex(0x102A5C);
            m[0x0A0F1E] = Hex(0x0A1A3C); m[0x232735] = Hex(0x1D3F7A); m[0x16181D] = Hex(0x0E2350); m[0x0D0E11] = Hex(0x081735); m[0x1C202F] = Hex(0x15336A);
            m[0x0E1219] = Hex(0x0A1A3C); m[0x1E2129] = Hex(0x11295A); m[0x2E3138] = Hex(0x1B3D78); m[0x252931] = Hex(0x17356C);
            m[0x0C433A] = Hex(0x11295A); m[0x072722] = Hex(0x0C2350); m[0x051A16] = Hex(0x0A1A3C); m[0x0E4740] = Hex(0x17356C); m[0x32755D] = Hex(0x3D6199);
            return m;
        }

        // The game keeps a screen far off to the left until it is ready. When the colours change at that moment it never comes in, so they wait for it, though not for ever.
        static float held;
        static bool Opening()
        {
            try { var l = new Il2CppSystem.Collections.Generic.List<SI.Bindable.Panel>(); SI.Bindable.PanelManager.Instance.GetAllOpenPanels(l); for (int i = 0; i < l.Count; i++) if (l[i] != null && l[i].worldBound.x < -10000f) return true; } catch { } return false;
        }

        // The panel looks up every style anew.
        public static void Again() { Restyle(); fresh = 2; }
        // The resource skin came, went or took another theme: what the plugins draw follows it.
        static float hold, opened;
        static void Follow() { if (Aside.Based) { Accent = new Color(0.118f, 0.545f, 1f, 1f); used = null; } Ui.Forget(); turn++; next = 0f; Changed?.Invoke(); }

        // The player chose another font or wallpaper: the same colours, but every sheet and everything drawn by the plugins is made again.
        public static void Redress() { dress++; Aside.Fresh(); if (applied) Reload(); else Again(); next = 0f; Changed?.Invoke(); }

        public static void Tick(bool want)
        {
            if (Aside.Tick()) { Follow(); hold = Time.realtimeSinceStartup + 0.5f; }
            // First the other parts put the pages back, then the sheets change: that empties the style cache, and a place that is given up while it is empty keeps its old value.
            if (Time.realtimeSinceStartup < hold) return; if (Aside.Based || Aside.Waiting) want = false; Dye();
            // Never longer than three seconds: after a match one panel of the game stays unsettled for good.
            if (!Opening()) { opened = 0f; Aside.Letters(); } else if (opened == 0f) opened = Time.realtimeSinceStartup; else if (Time.realtimeSinceStartup - opened > 3f) Aside.Letters();
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + (fresh > 0 ? 0.15f : 0.5f);
            if (applied != want || fresh > 0 || applied && (was != Mode || used != (Own ? "own" + Palette.Stamp : Core.AccentHex.Value))) { if (Opening()) { if (held == 0f) held = now; if (now - held < 3f) { next = now + 0.1f; return; } } else held = 0f; } else held = 0f;
            string ask = Own ? "own" + Palette.Stamp : Core.AccentHex.Value; if (want && used != ask) { used = ask; if (Own) { Palette.Read(); Accent = Palette.Accent; } else if (ColorUtility.TryParseHtmlString(used, out var c)) Accent = c; if (applied) { Restore(); sheet = null; } Ui.Forget(); turn++; next = 0; }
            if (applied && want && was != Mode) { Restore(); sheet = null; }
            if (applied && want && (sheetRoot == null || sheetRoot.panel == null || !sheetRoot.styleSheets.Contains(sheet))) { Attach(true); Restyle(); if (lost++ < 5) Core.L.LogInfo("Style sheet attached again"); }
            if (applied && want) { var a = Css.Area(); if (area == Vector2.zero) area = a; else if (Mathf.Abs(a.x - area.x) > 1f || Mathf.Abs(a.y - area.y) > 1f) { area = a; Reload(); Changed?.Invoke(); Core.L.LogInfo("Screen area now " + a.x + "x" + a.y); } }
            if (fresh > 0 && want == applied && --fresh == 0) Refresh(); if (want != applied) next = now + 0.15f;
            if (tidy > 0f && now > tidy) { tidy = 0f; Ui.Tidy(); }
            if (want == applied) return;
            if (!want) { Restore(); return; }
            Collect(); if (sheets.Count < 3) return; area = Css.Area();
            var map = Map(); int n = 0, parted = Light || Own ? Split(map) : 0;
            foreach (var s in sheets)
            {
                var cols = s.colors; if (cols == null) continue;
                var keep = new Color[cols.Length]; for (int i = 0; i < keep.Length; i++) keep[i] = cols[i];
                originals[s.GetInstanceID()] = keep;
                for (int i = 0; i < keep.Length; i++) if (map.TryGetValue(Key(keep[i]), out var t)) { if (Gray) t = Ash(t); t.a = keep[i].a; cols[i] = t; n++; }
                if (Own) { var ink = Inks(s); foreach (int i in Games(s)) if (i < keep.Length && !(own.TryGetValue(s.GetInstanceID(), out int from) && i >= from) && !brand.Contains(Key(keep[i]))) { cols[i] = Palette.Map(cols[i], ink.Contains(i) ? Palette.Kind.Letter : Palette.Kind.Any); n++; } }
                else if (Light) { var ink = Inks(s); foreach (int i in Games(s)) if (i < keep.Length) { if (own.TryGetValue(s.GetInstanceID(), out int from) && i >= from) continue; cols[i] = ink.Contains(i) ? Letter(cols[i]) : Flip(cols[i]); n++; } }
            }
            foreach (var s in sheets)
            {
                if (s.name != "default") continue; var cols = s.colors; var rules = s.rules; if (rules == null) continue;
                foreach (var r in rules) foreach (var p in r.properties) if (p.name == "--continue-button-default-border" || p.name == "--continue-button-default-background-secondary") foreach (var h in p.values) if (h.valueType == StyleValueType.Color) cols[h.valueIndex] = Color.Lerp(Accent, Color.white, 0.3f);
            }
            // A new number for each change, or panes that were closed meanwhile take their old look from memory.
            foreach (var s in sheets) try { s.contentHash = s.contentHash + 7; } catch { }
            sheet = null; wasLight = Light; was = Mode; Attach(true); applied = true; Signs(wasLight); if (wasLight) Repaint(true); Restyle(); tidy = now + 3f; Changed?.Invoke(); Core.L.LogInfo("Theme on: " + n + " colours in " + sheets.Count + " sheets, " + parted + " letters on their own");
        }

        // Names of players and clubs carry their colour inside the text, so it is changed on the way to the screen.
        static readonly System.Text.RegularExpressions.Regex tag = new System.Text.RegularExpressions.Regex("<color=\"?#([0-9A-Fa-f]{6})([0-9A-Fa-f]{2})?\"?>"); static readonly Dictionary<string, string> flipped = new Dictionary<string, string>(), back = new Dictionary<string, string>();
        public static void Hook(HarmonyLib.Harmony h) { h.Patch(HarmonyLib.AccessTools.PropertySetter(typeof(TextElement), "text"), prefix: new HarmonyLib.HarmonyMethod(typeof(Theme), nameof(Rich))); }
        public static void Rich(TextElement __instance, ref string __0) { try { if (__0 == null || __0.Length < 40 || !__0.Contains("<style=\"")) { } else if (Core.DeskEnabled.Value) __0 = named.Replace(__0, Coloured); if ((applied && wasLight || dyed) && __0 != null && __0.Contains("<color=") && Ours(__instance)) __0 = Recolour(__0, true); } catch { } }
        // Where the game's file for names was changed (FM27Native, ink) the style of a name ends its colour, so that it can be read on every skin. That takes the colours of the own club
        // and players too, so they are written once more inside the style. White ones, and what the light look makes of white, are left as they are: they take the colour of the letters around them.
        static readonly System.Text.RegularExpressions.Regex named = new System.Text.RegularExpressions.Regex("(<color=\"?#(?!FFFFFF|16263C)[0-9A-Fa-f]{6,8}\"?>)(<link=\"[^\"]*\">)(<style=\"(?:Norml|Hover|Click)\">)(?!<color)(.*?)</style>");
        static string Coloured(System.Text.RegularExpressions.Match m) => m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value + m.Groups[1].Value + m.Groups[4].Value + "</color></style>";
        // On the light resource skin the names are white too, unless the game's file for them was changed (install.py install): then there is no colour in them and nothing to do here.
        static bool dyed;
        static void Dye() { bool on = Aside.Based && Aside.Look == "Light" && Core.DeskEnabled.Value; if (on == dyed || on && applied) return; dyed = on; if (on) Repaint(true); else if (!(applied && wasLight)) Repaint(false); }
        static string Recolour(string t, bool light) => tag.Replace(t, m =>
        {
            string k = m.Groups[1].Value.ToUpperInvariant(), a = m.Groups[2].Value; if (!light) return back.TryGetValue(k, out var o) ? "<color=\"#" + o + a + "\">" : m.Value;
            if (back.ContainsKey(k)) return m.Value; if (!flipped.TryGetValue(k, out var v)) { ColorUtility.TryParseHtmlString("#" + k, out var c); v = ColorUtility.ToHtmlStringRGB(Letter(c)); flipped[k] = v; if (v != k) back[v] = k; }
            return "<color=\"#" + v + a + "\">";
        });
        // Windows of other plugins lie in panels of their own and keep their colours.
        static bool Ours(VisualElement e) { if (e.TryCast<SI.Bindable.SIText>() == null) return false; var p = e.panel; for (var u = e; u != null; u = u.hierarchy.parent) if (u.name != null && u.name.StartsWith("PlayerBillboards")) return false; return p == null || sheetRoot == null || sheetRoot.panel == null || p.Pointer == sheetRoot.panel.Pointer; }
        static void Repaint(bool light) { foreach (var d in UiFind.Docs()) if (d.gameObject.name == "MainUIDocument") try { Ui.Each(d.rootVisualElement, e => { var t = e.TryCast<TextElement>(); if (t == null) return; string s = t.text; if (s != null && s.Contains("<color=")) { string n = Recolour(s, light); if (n != s) t.text = n; } }, 0, 120); } catch (Exception e) { Core.L.LogWarning("names: " + e.Message); } }

        // Is every visible point of this picture white? The atlas is read once through the graphics card.
        static readonly Dictionary<int, Texture2D> pages = new Dictionary<int, Texture2D>();
        static readonly Dictionary<string, int> odd = new Dictionary<string, int>(); static bool vague;
        static bool White(UnityEngine.Object o)
        {
            try
            {
                vague = false; if (o == null) return false; var sp = o.TryCast<Sprite>(); var t = sp != null ? sp.texture : o.TryCast<Texture2D>(); if (t == null) { vague = true; string y = o.GetIl2CppType().Name; odd.TryGetValue(y, out int z); odd[y] = z + 1; return false; } float u0 = 0, v0 = 0, u1 = 1, v1 = 1;
                if (sp != null) { u0 = v0 = 1; u1 = v1 = 0; foreach (var q in sp.uv) { u0 = Mathf.Min(u0, q.x); v0 = Mathf.Min(v0, q.y); u1 = Mathf.Max(u1, q.x); v1 = Mathf.Max(v1, q.y); } }
                if (!pages.TryGetValue(t.GetInstanceID(), out var page))
                {
                    var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var was = RenderTexture.active; Graphics.Blit(t, rt); RenderTexture.active = rt;
                    page = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); page.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); page.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); pages[t.GetInstanceID()] = page;
                }
                int seen = 0, white = 0; for (int i = 1; i < 24; i++) for (int k = 1; k < 24; k++) { var c = page.GetPixel((int)((u0 + (u1 - u0) * i / 24f) * page.width), (int)((v0 + (v1 - v0) * k / 24f) * page.height)); if (c.a < 0.6f) continue; seen++; float hi = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), lo = Mathf.Min(c.r, Mathf.Min(c.g, c.b)); if (lo > 0.6f && hi - lo < 0.16f) white++; }
                return seen > 3 && white > seen * 0.88f;
            }
            catch { return false; }
        }

        // The game's signs are white pictures. A sheet below the game's own gives them a dark colour and leaves every colour with a meaning alone.
        static StyleSheet signs; static VisualElement signRoot;
        // For the resource skin (FM27Resource/build.py signs).
        public static string SignNames() { var l = new List<string>(Names()); l.Sort(StringComparer.Ordinal); return string.Join("\n", l) + "\n"; }
        static HashSet<string> Names()
        {
                    var names = new HashSet<string>();
                    foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<StyleSheet>())) { if (o.name == "inlineStyle" || o.name == "FMWindows" || o.name == "") continue; var s = o.Cast<StyleSheet>(); if (s.rules == null) continue; int before = names.Count; foreach (var r in s.rules)
                    {
                        bool pic = false, maybe = false; foreach (var p in r.properties) if (p.name == "background-image") foreach (var h in p.values) if (h.valueType == StyleValueType.AssetReference) { if (White(s.assets[h.valueIndex])) pic = true; else if (vague) maybe = true; } if (!(pic || maybe) || r.complexSelectors == null) continue;
                        foreach (var c in r.complexSelectors) try { foreach (var p in c.selectors[c.selectors.Length - 1].parts) if (p.type == StyleSelectorType.Class && !p.value.Contains("body_language") && !p.value.Contains("-morale-morale") && (pic || System.Text.RegularExpressions.Regex.IsMatch(p.value, "^(game-concepts|ui-concepts|scaling-icons|gn-|nd-|icon-|cross-icon|tick-icon)"))) names.Add(p.value); } catch { }
                    } if (names.Count > before) Core.L.LogInfo("Signs in " + s.name + ": " + (names.Count - before)); }
                    foreach (var p in pages.Values) if (p != null) UnityEngine.Object.Destroy(p); pages.Clear(); return names;
        }
        static void Signs(bool on)
        {
            try
            {
                if (signRoot != null && signs != null) signRoot.styleSheets.Remove(signs); signRoot = null; if (!on) return;
                if (signs == null)
                {
                    var names = Names(); foreach (var x in odd) Core.L.LogInfo("Pictures of another kind: " + x.Key + " " + x.Value); var b = new System.Text.StringBuilder(); foreach (var n in names) b.Append('.').Append(n).Append(" { -unity-background-image-tint-color: #FFFFFF; }\n"); signs = Css.Build(b.ToString(), "");
                }
                var d = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument"); if (d == null) return; signRoot = d.rootVisualElement.panel.visualTree; signRoot.styleSheets.Insert(0, signs);
            }
            catch (Exception e) { Core.L.LogWarning("signs: " + e.Message); }
        }

        static Vector2 area; static int lost; static StyleSheet sheet; public static StyleSheet Sheet => sheet; static VisualElement sheetRoot;
        static void Attach(bool on)
        {
            try
            {
                if (sheetRoot != null && sheet != null) sheetRoot.styleSheets.Remove(sheet); sheetRoot = null; if (!on) return;
                var d = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument"); if (d == null) return;
                if (sheet == null) sheet = Css.Build(Ui.TextFile("skin.css") + (Light ? "\n" + Ui.TextFile("light.css") : "") + (Core.HasSkin ? "" : "\n" + Ui.TextFile("lite.css")) + (Own ? "\n" + Ui.TextFile("own.css") : ""));
                sheetRoot = d.rootVisualElement; sheetRoot.styleSheets.Add(sheet);
            }
            catch (Exception e) { Core.L.LogWarning("style sheet: " + e); }
        }
        public static void Reload() { Attach(false); sheet = null; Attach(true); Restyle(); }

        public static string Usage()
        {
            var b = new System.Text.StringBuilder(); Collect();
            foreach (var s in sheets)
            {
                var cols = s.colors; var use = new Dictionary<string, int>(); var first = new Dictionary<string, string>();
                b.AppendLine("SHEET " + s.name + " colours " + (cols == null ? 0 : cols.Length)); if (s.rules == null) continue; var sel = new Dictionary<int, string>();
                for (int k = 0; k < s.rules.Length; k++) if (s.rules[k].complexSelectors != null) foreach (var c in s.rules[k].complexSelectors) try { if (!sel.ContainsKey(k)) { string t = ""; foreach (var x in c.selectors) foreach (var p in x.parts) t += (p.type == StyleSelectorType.Class ? "." : p.type == StyleSelectorType.ID ? "#" : p.type == StyleSelectorType.PseudoClass ? ":" : "") + p.value; sel[k] = t; } } catch { }
                for (int r = 0; r < s.rules.Length; r++) foreach (var p in s.rules[r].properties) foreach (var h in p.values)
                {
                    string v = h.valueType == StyleValueType.Color ? "#" + ColorUtility.ToHtmlStringRGBA(cols[h.valueIndex]) : h.valueType == StyleValueType.Variable ? "var " + s.strings[h.valueIndex] : p.name.Contains("image") ? h.valueType.ToString() : null; if (v == null) continue;
                    string k = p.name + " | " + v + " | " + h.valueIndex; use.TryGetValue(k, out int n); use[k] = n + 1; if (n < 1) first[k] = sel.TryGetValue(r, out var q) ? q : "?";
                }
                foreach (var k in use) b.AppendLine(k.Key + " | " + k.Value + " | " + first[k.Key]);
            }
            return b.ToString();
        }

        static void Collect()
        {
            sheets.Clear();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<StyleSheet>())) { string n = o.name; if (n == "default" || n == "AlwaysAppliedStyleSheet") sheets.Add(o.Cast<StyleSheet>()); }
        }

        static void Restore()
        {
            foreach (var q in split) try { q.P.values = q.Was; } catch { } split.Clear(); own.Clear();
            foreach (var s in sheets) if (s != null && originals.TryGetValue(s.GetInstanceID(), out var keep)) { var cols = s.colors; for (int i = 0; i < keep.Length && i < cols.Length; i++) cols[i] = keep[i]; }
            applied = false; Attach(false); Signs(false); if (wasLight) Repaint(false); originals.Clear(); Restyle(); fresh = 2;
        }

        // Grounds of screens that are open keep the colour they had. Setting a colour and taking it away again makes the panel look it up anew.
        static int fresh;
        static void Refresh()
        {
            foreach (var d in UiFind.Docs()) try
            {
                Ui.Each(d.rootVisualElement, e =>
                {
                    var s = e.style; var r = e.resolvedStyle; string own = Inline(e);
                    if (r.backgroundColor.a > 0f && !own.Contains("background-color") && s.backgroundColor.keyword == StyleKeyword.Null) { s.backgroundColor = Color.clear; s.backgroundColor = StyleKeyword.Null; }
                    if (r.borderTopWidth > 0f && !own.Contains("border") && s.borderTopColor.keyword == StyleKeyword.Null) { s.borderTopColor = Color.clear; s.borderTopColor = StyleKeyword.Null; }
                    if (r.borderBottomWidth > 0f && !own.Contains("border") && s.borderBottomColor.keyword == StyleKeyword.Null) { s.borderBottomColor = Color.clear; s.borderBottomColor = StyleKeyword.Null; }
                }, 0, 120);
            }
            catch (Exception e) { Core.L.LogWarning("refresh: " + e.Message); }
            Restyle();
        }

        // Names of the values written on the element itself (the score, for one); those would not come back.
        static string Inline(VisualElement e) { try { var a = e.inlineStyleAccess; var p = a == null || a.inlineRule.rule == null ? null : a.inlineRule.rule.properties; if (p == null) return ""; string t = ""; foreach (var x in p) t += x.name + " "; return t; } catch { return ""; } }

        static void Restyle()
        {
            try { StyleCache.ClearStyleCache(); } catch (Exception e) { Core.L.LogWarning("style cache: " + e.Message); }
            foreach (var d in UiFind.Docs()) try { d.rootVisualElement.panel.visualTree.IncrementVersion(VersionChangeType.StyleSheet); } catch (Exception e) { Core.L.LogWarning("restyle: " + e.Message); }
        }
    }
}
