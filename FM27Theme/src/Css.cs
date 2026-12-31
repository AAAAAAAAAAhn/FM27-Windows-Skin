using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine.UIElements.StyleSheets;

namespace FM27Browser
{
    // Turns art/skin.css into a live style sheet. Removing the sheet from the document gives the game's look back.
    public static class Css
    {
        const string Scope = "#MainUIDocument-container ";
        static readonly string[] Sides = { "top", "right", "bottom", "left" }, Corners = { "top-left", "top-right", "bottom-right", "bottom-left" };
        static int built; static readonly Dictionary<string, FontAsset> fonts = new Dictionary<string, FontAsset>();

        // The size of the game's drawing area. It follows the resolution and the shape of the screen.
        public static Vector2 Area()
        {
            var d = UiFind.Main(); if (d != null && d.rootVisualElement != null && d.rootVisualElement.panel != null) { var l = d.rootVisualElement.panel.visualTree.layout; if (l.width > 200f && l.height > 200f) return new Vector2(l.width, l.height); } return new Vector2(1680f, 1050f);
        }
        public static StyleSheet Build(string text, string scope = Scope)
        {
            // In the text the area is 1050 high; here the pictures get the height that fills the real one.
            var area = Area(); float fill = Mathf.Ceil(Mathf.Max(area.y, area.x * 9f / 16f)); text = text.Replace("top -85px", "top " + Mathf.Round((area.y - fill) / 2f - 85f).ToString(CultureInfo.InvariantCulture) + "px").Replace("auto 1050px", "auto " + fill.ToString(CultureInfo.InvariantCulture) + "px");
            var sheet = ScriptableObject.CreateInstance<StyleSheet>(); sheet.name = "FMWindows"; sheet.hideFlags = HideFlags.HideAndDontSave; int bad = 0, n = 0;
            foreach (Match m in Regex.Matches(Regex.Replace(text, @"/\*.*?\*/", "", RegexOptions.Singleline), @"([^{}]+)\{([^{}]*)\}"))
            {
                foreach (var raw in m.Groups[1].Value.Split(','))
                {
                    var rule = sheet.AddRule();
                    if (!rule.TryAddSelector(scope + raw.Trim(), out var sel, out var err)) { Core.L.LogWarning("css selector: " + raw.Trim() + " " + err); bad++; continue; }
                    foreach (var line in m.Groups[2].Value.Split(';'))
                    {
                        int c = line.IndexOf(':'); if (c < 0) continue; string name = line.Substring(0, c).Trim(), val = line.Substring(c + 1).Trim();
                        if (val.StartsWith("font(") && !Core.UseFont.Value) continue;
                        try { foreach (var p in Expand(name)) { var h = Values(sheet, val, p); rule.AddProperty(p).m_Values = h; } n++; } catch (Exception e) { bad++; if (bad < 6) Core.L.LogWarning("css " + name + ": " + val + " " + e); }
                    }
                }
            }
            sheet.RebuildIfNecessary(); sheet.contentHash = 0x464D5700 + ++built;
            sheet.SetupReferences();
            Core.L.LogInfo("Style sheet: " + n + " properties, " + bad + " skipped");
            return sheet;
        }

        static IEnumerable<string> Expand(string n)
        {
            if (n == "border-radius") foreach (var c in Corners) yield return "border-" + c + "-radius";
            else if (n == "border-width") foreach (var s in Sides) yield return "border-" + s + "-width";
            else if (n == "border-color") foreach (var s in Sides) yield return "border-" + s + "-color";
            else yield return n;
        }

        // The game ships without StyleProperty.Set...(), so the value tables are filled directly.
        // The values come first: a property left without values crashes the game.
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<StyleValueHandle> Values(StyleSheet s, string v, string name)
        {
            var parts = v.IndexOf('(') >= 0 ? new[] { v } : v.Split(' '); var h = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<StyleValueHandle>(parts.Length);
            for (int k = 0; k < parts.Length; k++) h[k] = Value(s, parts[k], name);
            return h;
        }
        static StyleValueHandle Value(StyleSheet s, string v, string name)
        {
            int i; StyleValueType t;
            // A colour with ! stays as written in every theme, one with ~ only in the presets, one with ^ is what can be read on the accent colour,
            // and one with * marks attributes, which have three own colours.
            if (v[0] == '#')
            {
                char mark = v[v.Length - 1]; if (!ColorUtility.TryParseHtmlString(v.TrimEnd('!', '~', '^', '*'), out var c)) throw new FormatException("colour"); bool line = name.StartsWith("border"), word = name == "color";
                if (mark == '^') c = Palette.OnAccent; else if (mark == '*' && Theme.Own) c = Palette.Marked(c);
                else if (Theme.Own && mark != '!') { var kind = line ? Palette.Kind.Line : word || name.EndsWith("tint-color") ? Palette.Kind.Letter : Palette.Kind.Ground; c = mark == '~' ? Palette.FromLight(c, kind) : Palette.Map(c, kind); }
                else if (Theme.Light && mark != '!' && mark != '~') c = line ? Theme.Edge(c) : word ? Theme.Letter(c) : Theme.Flip(c);
                else if (Theme.Gray && mark != '!') c = Theme.Ash(c);
                i = s.AddValue(c); t = StyleValueType.Color;
            }
            else if (v.StartsWith("img(")) { string im = v.Substring(4, v.Length - 5); i = s.AddValue((im == "front" ? Taste.Front() ?? Ui.Tex("home.jpg") : im.StartsWith("wallpaper") ? Ui.WallTex() : Ui.Tex(im)).Cast<UnityEngine.Object>()); t = StyleValueType.AssetReference; }
            else if (v.StartsWith("font(")) { i = s.AddValue(Font(v.Substring(5, v.Length - 6)).Cast<UnityEngine.Object>()); t = StyleValueType.AssetReference; }
            else if (v.EndsWith("px")) { i = s.AddValue(new Dimension(Num(v.Substring(0, v.Length - 2)), Dimension.Unit.Pixel)); t = StyleValueType.Dimension; }
            else if (v.EndsWith("%")) { i = s.AddValue(new Dimension(Num(v.Substring(0, v.Length - 1)), Dimension.Unit.Percent)); t = StyleValueType.Dimension; }
            else if (char.IsDigit(v[0]) || v[0] == '-') { i = s.AddValue(Num(v)); t = StyleValueType.Float; }
            else if (v == "auto") { i = s.AddValue(StyleValueKeyword.Auto); t = StyleValueType.Keyword; }
            else if (v == "none") { i = s.AddValue(StyleValueKeyword.None); t = StyleValueType.Keyword; }
            else { i = s.AddValue(v); t = StyleValueType.Enum; }
            return new StyleValueHandle(i, t);
        }
        static float Num(string v) => float.Parse(v, CultureInfo.InvariantCulture);

        // Pretendard lies next to the plugin. Scripts it has no letters for fall back to the game's own fonts.
        public static FontAsset Font(string file)
        {
            bool fix = file.EndsWith("!"); file = file.TrimEnd('!');  // with ! it stays Pretendard whatever the player has chosen
            if (!fix && Taste.File_(file, out string own, out int face)) { var o = Load(own, face, 64, 2048); if (o != null) return o; }
            if (fonts.TryGetValue(file, out var f) && f != null) return f;
            string path = Path.Combine(Path.GetDirectoryName(typeof(Css).Assembly.Location), file);
            if (!File.Exists(path)) throw new FileNotFoundException(path);
            f = FontAsset.CreateFontAsset(path, 0, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
            if (f == null) throw new InvalidOperationException("font not readable");
            f.hideFlags = HideFlags.HideAndDontSave; Source(f, path);
            var back = new Il2CppSystem.Collections.Generic.List<FontAsset>();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<FontAsset>())) { var a = o.TryCast<FontAsset>(); if (a != null && a.Pointer != f.Pointer && !a.name.StartsWith("Pretendard") && back.Count < 12) back.Add(a); }
            f.fallbackFontAssetTable = back;
            return fonts[file] = Sizes.Keep(f);
        }
        // Some texts of the game are set by Unity's newer engine, which reads the font file itself. Without one it writes a warning with its whole path of calls into the log for each such text,
        // every time it is measured: about 2000 in four minutes of a match, and the game stood still meanwhile.
        static void Source(FontAsset f, string path)
        {
            try { var o = new UnityEngine.Font(path); o.hideFlags = HideFlags.HideAndDontSave; f.m_SourceFontFile = o; } catch (Exception e) { Core.L.LogWarning("font source: " + e.Message); }
        }
        // A font of the player's choice. Letters it does not have come from Pretendard, then from the game. A small one is enough to show its name.
        static readonly HashSet<string> broken = new HashSet<string>();
        public static void Forget(string path) { foreach (string k in fonts.Keys.Where(x => x.StartsWith(path + "#")).ToList()) fonts.Remove(k); broken.RemoveWhere(x => x.StartsWith(path + "#")); }
        public static FontAsset Load(string path, int face, int size, int atlas)
        {
            string k = path + "#" + face + "#" + size; if (fonts.TryGetValue(k, out var f) && f != null) return f; if (broken.Contains(k)) return null;
            try { f = FontAsset.CreateFontAsset(path, face, size, 6, GlyphRenderMode.SDFAA, atlas, atlas, AtlasPopulationMode.Dynamic, true); } catch (Exception e) { Core.L.LogWarning("font: " + e.Message); f = null; }
            if (f == null) { broken.Add(k); Core.L.LogWarning("font not readable: " + Path.GetFileName(path)); return null; }
            f.hideFlags = HideFlags.HideAndDontSave; f.name = "Pretendard else " + Path.GetFileNameWithoutExtension(path); Source(f, path); var main = Font("Pretendard-Medium.ttf!"); var back = new Il2CppSystem.Collections.Generic.List<FontAsset>(); back.Add(main); foreach (var x in main.fallbackFontAssetTable) back.Add(x); f.fallbackFontAssetTable = back; Like(f, main); Thick(f); return fonts[k] = atlas > 1000 ? Sizes.Keep(f) : f;
        }
        // The middle of a Korean letter above the line, or of a capital one where there are none.
        static float Heart(FontAsset f, UnityEngine.TextCore.FaceInfo i) => Shape(f, '한', out var m) ? m.horizontalBearingY - m.height / 2f : i.capLine > 0f ? i.capLine / 2f : 0f;
        static bool Shape(FontAsset f, char letter, out UnityEngine.TextCore.GlyphMetrics m)
        {
            m = default; try { f.TryAddCharacters(letter.ToString()); var t = f.characterTable; for (int n = t.Count - 1; n >= 0; n--) { var c = t[n]; if (c == null || c.unicode != letter || c.glyph == null) continue; m = c.glyph.metrics; return m.height > 1f; } } catch (Exception e) { Core.L.LogWarning("font shape: " + e.Message); } return false;
        }
        // Other plugins ask for bold letters without a bold file, and the game then thickens what is there. A font that is thick by itself runs together that way, so the thicker its
        // strokes are (the upright line of the Korean alphabet), the less is added: all of it up to 8.5% of the height; from 11.5% a little is taken away, which reads best (tried with HMKMRHD: 0.75, 0 and -1).
        static void Thick(FontAsset f)
        {
            if (!Shape(f, 'ㅣ', out var m) || f.faceInfo.pointSize <= 0) return; float k = Mathf.Clamp01((0.115f - m.width / f.faceInfo.pointSize) / 0.03f); if (k >= 1f) return;
            f.boldStyleWeight = Mathf.Lerp(-1f, f.boldStyleWeight, k); f.boldStyleSpacing *= k; if (f.material != null && f.material.HasProperty("_WeightBold")) f.material.SetFloat("_WeightBold", f.boldStyleWeight);
        }
        // Lines get the height they have with Pretendard and the letters stand in their middle, so no other font moves or cuts what the skin has set. No UpdateFaceInfo() here: the game went down right after it (2026-12-31).
        static void Like(FontAsset f, FontAsset to)
        {
            var a = f.faceInfo; var b = to.faceInfo; float k = a.pointSize / (float)b.pointSize, mine = Heart(f, a), theirs = Heart(to, b) * k, up = mine > 0f && theirs > 0f ? mine - theirs : 0f;
            a.ascentLine = b.ascentLine * k + up; a.descentLine = b.descentLine * k + up; a.lineHeight = b.lineHeight * k; f.faceInfo = a;
        }
        public static bool Apply(VisualElement e, bool bold = false)
        {
            if (!Core.DeskEnabled.Value || !Core.UseFont.Value) return false;
            try { e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(Font(bold ? "Pretendard-Bold.ttf" : "Pretendard-Medium.ttf"))); return true; } catch { return false; }
        }
    }
}
