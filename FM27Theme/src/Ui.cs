using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // What everything drawn by the plugins is made of: the pictures, and the small building blocks of the screen.
    public static class Ui
    {
        public static VisualElement Root { get { var d = UiFind.Main(); return d == null ? null : d.rootVisualElement; } }
        // Each plugin carries its own pictures and adds itself here.
        public static readonly List<Assembly> Sources = new List<Assembly> { typeof(Ui).Assembly };
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        static bool Has(string name) { foreach (var a in Sources) if (a.GetManifestResourceInfo("img." + name) != null) return true; return false; }
        static Stream Open(string name) { foreach (var a in Sources) { var s = a.GetManifestResourceStream("img." + name); if (s != null) return s; } throw new FileNotFoundException(name); }

        public static Texture2D Tex(string name)
        {
            string asked = name; if (Theme.Light) { string l = name.StartsWith("s_") ? "l_" + name.Substring(2) : name == "wallpaper.jpg" ? "l_wallpaper.jpg" : null; if (l != null && Has(l)) name = l; }
            if (Theme.Own && (asked.StartsWith("s_") || asked == "wallpaper.jpg") && !(asked == "s_green.png" || asked == "s_grass.png" || asked == "s_key.png" || asked == "s_focus.png" || asked == "s_scene.png")) return Mine(name);
            if (Theme.Gray && (name.StartsWith("s_") || name == "wallpaper.jpg") && !(name.StartsWith("s_btn") || name == "s_green.png" || name == "s_grass.png")) return Gray(name);
            if (name.StartsWith("t_") && (Theme.Light || Theme.Gray || Theme.Own)) return Tile(name);
            return Raw(name);
        }
        // The name beside the sign is white; on the pale picture it is navy.
        public static Texture2D Logo()
        {
            if (!Theme.Light) return Raw("logo.png"); const string k = "logo@light"; if (tex.TryGetValue(k, out var t) && t != null) return t; var from = Raw("logo.png"); Color32[] q = from.GetPixels32(); int w = from.width, cut = (int)(w * 0.29f);
            for (int i = 0; i < q.Length; i++) if (i % w > cut) q[i] = new Color32(15, 44, 88, q[i].a);
            return tex[k] = Make(from, q);
        }
        // The tiles of the start screen keep only a breath of their colour outside the blue theme.
        static Texture2D Tile(string name)
        {
            string k = name + "@" + Theme.Mode; if (tex.TryGetValue(k, out var t) && t != null) return t; var from = Raw(name); Color32[] q = from.GetPixels32(); bool l = Theme.Light; float m = l ? 0.80f : 0.84f; var to = Theme.Own ? new Vector3(Palette.Panel.r, Palette.Panel.g, Palette.Panel.b) * 255f : l ? new Vector3(238, 245, 254) : new Vector3(27, 29, 33);
            for (int i = 0; i < q.Length; i++) { var c = q[i]; q[i] = new Color32((byte)(c.r + (to.x - c.r) * m), (byte)(c.g + (to.y - c.g) * m), (byte)(c.b + (to.z - c.b) * m), (byte)(c.a < 8 ? c.a : Math.Max((int)c.a, 236))); }
            return tex[k] = Make(from, q);
        }
        // A picture made from another one goes to the graphics card only, without a second copy in the main memory. The big ones are not kept in their first colour.
        static Texture2D Make(Texture2D from, Color32[] q)
        {
            var t = new Texture2D(from.width, from.height, TextureFormat.RGBA32, true); t.SetPixels32(q); t.Apply(true, true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.hideFlags = HideFlags.HideAndDontSave;
            if (from.width * from.height > 1000000) foreach (var x in tex) if (x.Value == from) { tex.Remove(x.Key); gone.Add(from); break; } return t;
        }
        // Pictures that are no longer asked for. The screen may still show them for a moment, so they go a little later.
        static readonly List<Texture2D> gone = new List<Texture2D>();
        public static void Tidy() { foreach (var t in gone) if (t != null) UnityEngine.Object.Destroy(t); gone.Clear(); }
        public static void Forget()
        {
            foreach (var k in new List<string>(tex.Keys)) if (k.EndsWith("@own") || k.EndsWith("@Custom")) { gone.Add(tex[k]); tex.Remove(k); }
        }
        static Texture2D Mine(string name)
        {
            string k = name + "@own"; if (tex.TryGetValue(k, out var t) && t != null) return t; var from = Raw(name); Color32[] q = from.GetPixels32(); Palette.Paint(name, q); return tex[k] = Make(from, q);
        }
        static Texture2D Gray(string name)
        {
            string k = name + "@gray"; if (tex.TryGetValue(k, out var t) && t != null) return t; var from = Raw(name); var p = from.GetPixels32(); Color32[] q = p; Theme.Ash(q);
            return tex[k] = Make(from, q);
        }
        // Test mode: how much memory the pictures of the skin hold, as Unity counts it.
        public static string Weight() { long n = 0; int c = 0; foreach (var t in tex.Values) if (t != null) { n += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); c++; } return c + " pictures " + n / 1048576 + " MB"; }
        public static Texture2D Raw(string name)
        {
            if (tex.TryGetValue(name, out var t) && t != null) return t;
            byte[] data;
            if (File.Exists(name)) data = File.ReadAllBytes(name);
            else using (var s = Open(name)) { data = new byte[s.Length]; int n = 0; while (n < data.Length) n += s.Read(data, n, data.Length - n); }
            t = new Texture2D(2, 2, TextureFormat.RGBA32, true); ImageConversion.LoadImage(t, data); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.hideFlags = HideFlags.HideAndDontSave;
            return tex[name] = t;
        }
        public static VisualElement Img(string name, float size) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.width = size; e.style.height = size; e.style.flexShrink = 0; e.style.backgroundImage = new StyleBackground(Tex(name)); return e; }
        public static void Radius(VisualElement e, float r) { var s = e.style; s.borderTopLeftRadius = r; s.borderTopRightRadius = r; s.borderBottomLeftRadius = r; s.borderBottomRightRadius = r; }
        public static void Pad(VisualElement e, float x, float y) { var s = e.style; s.paddingLeft = x; s.paddingRight = x; s.paddingTop = y; s.paddingBottom = y; }
        public static string TextFile(string name) { string f = Path.Combine(BepInEx.Paths.BepInExRootPath, "FM27Browser", name); if (Core.Debug.Value && File.Exists(f)) return File.ReadAllText(f); using (var r = new StreamReader(Open(name))) return r.ReadToEnd(); }
        // The wallpaper of the settings, or the one of the skin when that file is missing.
        public static Texture2D WallTex()
        {
            string w = Core.Wallpaper.Value; if (string.IsNullOrEmpty(w) || !File.Exists(w)) return Tex("wallpaper.jpg");
            try { return Tex(w); } catch { return Tex("wallpaper.jpg"); }
        }

        public static void Each(VisualElement e, Action<VisualElement> f, int depth = 0, int max = 40) { if (e == null || depth > max) return; f(e); for (int i = 0; i < e.hierarchy.childCount; i++) Each(e.hierarchy[i], f, depth + 1, max); }
        public static VisualElement Box(Color c) { var e = new VisualElement(); e.style.backgroundColor = c; return e; }
        public static Label Text(string t, float size)
        {
            var l = new Label(t); l.pickingMode = PickingMode.Ignore; var s = l.style;
            s.color = Theme.C(new Color(0.92f, 0.93f, 0.96f, 1f)); s.fontSize = size; s.unityTextAlign = TextAnchor.MiddleLeft; s.whiteSpace = WhiteSpace.NoWrap; s.overflow = Overflow.Hidden; s.textOverflow = TextOverflow.Ellipsis;
            s.marginLeft = 0; s.marginRight = 0; s.paddingLeft = 0; s.paddingRight = 0; s.flexShrink = 1;
            return l;
        }
        public static void Border(VisualElement e, Color c)
        {
            var s = e.style; s.borderTopWidth = 1; s.borderBottomWidth = 1; s.borderLeftWidth = 1; s.borderRightWidth = 1;
            s.borderTopColor = c; s.borderBottomColor = c; s.borderLeftColor = c; s.borderRightColor = c;
        }
        // The document default font has no Hangul, so borrow the font of a game text that shows some.
        static VisualElement fontSource;
        public static void ApplyFont(VisualElement e)
        {
            if (Css.Apply(e)) return;
            if (fontSource == null || fontSource.panel == null)
            {
                fontSource = null; VisualElement any = null;
                UiFind.Walk(Root, (x, _) =>
                {
                    if (fontSource != null) return;
                    var te = x.TryCast<TextElement>(); if (te == null || string.IsNullOrWhiteSpace(te.text)) return;
                    if (any == null) any = x;
                    foreach (char ch in te.text) if (ch >= 0xAC00 && ch <= 0xD7A3) { fontSource = x; return; }
                });
                if (fontSource == null) fontSource = any;
            }
            if (fontSource == null) return;
            var r = fontSource.resolvedStyle; var fd = r.unityFontDefinition;
            if (fd is object && !fd.IsEmpty()) e.style.unityFontDefinition = new StyleFontDefinition(fd);
            else if (r.unityFont != null) e.style.unityFont = new StyleFont(r.unityFont);
        }

        public static Vector2 ToPanel(Vector2 screen) { var r = Root; return r == null || r.panel == null ? Vector2.zero : RuntimePanelUtils.ScreenToPanel(r.panel, new Vector2(screen.x, Screen.height - screen.y)); }
    }
}
