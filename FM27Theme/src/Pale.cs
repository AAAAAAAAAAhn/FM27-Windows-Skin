using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Pictures drawn all in white (the lion of the Premier League, small signs) are made for dark ground. The light theme cannot turn them with
    // the colours of the style sheet, for they carry no tint of their own. This finds them by their pixels, a small copy of each picture once.
    public static class Pale
    {
        static readonly Dictionary<(IntPtr, int), bool> seen = new Dictionary<(IntPtr, int), bool>();
        // All that can be seen of it is white, and it is no plain white sheet.
        static bool White(Texture t, Rect uv)
        {
            var key = (t.Pointer, uv.GetHashCode()); if (seen.TryGetValue(key, out bool w)) return w; if (seen.Count > 3000) seen.Clear();
            const int n = 16; var rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32); var was = RenderTexture.active; var copy = new Texture2D(n, n, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(t, rt, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y)); RenderTexture.active = rt; copy.ReadPixels(new Rect(0, 0, n, n), 0, 0); copy.Apply(); int solid = 0, white = 0;
                for (int i = 0; i < n * n; i++) { var c = copy.GetPixel(i % n, i / n); if (c.a < 0.6f) continue; solid++; if (Mathf.Min(c.r, Mathf.Min(c.g, c.b)) > 0.80f) white++; }
                w = solid >= 5 && solid < n * n * 0.88f && white >= solid * 0.96f;
            }
            catch { w = false; }
            finally { RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(copy); }
            seen[key] = w; return w;
        }
        static bool White(Sprite s) { var t = s.texture; if (t == null) return false; var r = s.textureRect; return White(t, new Rect(r.x / t.width, r.y / t.height, r.width / t.width, r.height / t.height)); }
        static readonly Rect All = new Rect(0, 0, 1, 1);
        public static bool Is(VisualElement e)
        {
            var i = e.TryCast<Image>(); if (i != null) { if (i.sprite != null) return White(i.sprite); if (i.image != null) return White(i.image, All); }
            var b = e.resolvedStyle.backgroundImage; return b.sprite != null ? White(b.sprite) : b.texture != null && White(b.texture, All);
        }
        // Emblems of clubs and competitions.
        static readonly Dictionary<IntPtr, Image> dark = new Dictionary<IntPtr, Image>(); static readonly Color ink = new Color(0.086f, 0.149f, 0.235f, 1f); static float next, rest = 0.4f;
        // Letters the game paints one by one (attributes, "fine", "done"): yellow, green or grey, made for a dark ground.
        // Some have it written into the layout itself, where no rule of a sheet reaches it.
        static readonly Dictionary<IntPtr, (TextElement E, StyleColor Was, Color Set)> words = new Dictionary<IntPtr, (TextElement, StyleColor, Color)>();
        public static void Tick(bool on)
        {
            if (!on || !Theme.Light) { if (dark.Count > 0) { foreach (var i in dark.Values) try { if (i.panel != null) i.tintColor = Color.white; } catch { } dark.Clear(); } if (words.Count > 0) { foreach (var w in words.Values) try { if (Near(w.E.style.color.value, w.Set)) w.E.style.color = w.Was; } catch { } words.Clear(); } if (plates.Count > 0) { foreach (var e in plates.Values) try { e.style.backgroundColor = StyleKeyword.Null; } catch { } plates.Clear(); } rest = 0.4f; list.Clear(); at = 0; kind = 99; return; }
            if (seal != Theme.Seal) { seal = Theme.Seal; Tick(false); return; }
            // A page holds many hundred of them, so they are looked at some at a time: one kind after the other, a part of it in each frame.
            if (at < list.Count) { int to = Mathf.Min(list.Count, at + 30); for (; at < to; at++) try { if (list[at].panel != null) One(list[at]); } catch { } return; }
            if (kind < Kinds.Length) { list.Clear(); at = 0; Collect(Kinds[kind++]); if (kind == Kinds.Length) { rest = done > before ? 0.4f : Mathf.Min(2f, rest * 1.5f); next = Time.realtimeSinceStartup + rest; } return; }
            if (!Look.Turn(ref next, rest)) return; before = done; kind = 0;
            List<IntPtr> gone = null; foreach (var k in dark) if (k.Value.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { dark[k].tintColor = Color.white; dark.Remove(k); }
            if (plates.Count > 400) { gone = new List<IntPtr>(); foreach (var k in plates) if (k.Value.panel == null) gone.Add(k.Key); foreach (var g in gone) { plates[g].style.backgroundColor = StyleKeyword.Null; plates.Remove(g); } }
            if (words.Count > 400) { gone = new List<IntPtr>(); foreach (var w in words) if (w.Value.E.panel == null) gone.Add(w.Key); foreach (var g in gone) { var w = words[g]; if (Near(w.E.style.color.value, w.Set)) w.E.style.color = w.Was; words.Remove(g); } }
        }
        static readonly string[] Kinds = { "CompImage", "ClubImage", "Image", "comp-icon", "badges-generic-competition-league", "badge-text", "numbers-badge", "text", "InvalidRating", "actions-dropdown" };
        static readonly List<VisualElement> list = new List<VisualElement>(); static int at, kind = 99, done, before; static string seal;
        static void Collect(string name)
        {
            // The score board of a match has a dark ground of its own.
            var root = Ui.Root; if (root == null) return; if (Look.Up(root, "OverviewHeader") != null || Look.Up(root, "ContinuePanel") != null) { root = Look.Up(root, "MatchTactics"); if (root == null) return; }
            var l = UQueryExtensions.Query(root, name, (string)null).ToList(); for (int i = 0; i < l.Count; i++) list.Add(l[i]);
        }
        static void One(VisualElement e)
        {
            string name = Kinds[kind - 1]; if (Aside.Based && (name == "badge-text" || name == "numbers-badge")) Unplate(e);
            if (name == "badge-text") { Word(e, 0f, Bare(e)); return; } if (name == "numbers-badge") { if (Aside.Based) Word(e, 0f, true); return; } if (name == "text") { Word(e, 0.25f, false); return; } if (name == "InvalidRating") { Word(e.Q((string)null, "unity-text-element"), 0f, true); return; }
            if (name == "actions-dropdown")
            {
                // Dark letters on a blue button.
                var f = e.Q("SelectionField", (string)null); if (f == null) return; var g = f.resolvedStyle.backgroundColor; if (!(g.a > 0.5f) || Palette.Light(g) >= 0.3f) return;
                Ui.Each(f, x => { var t = x.TryCast<TextElement>(); if (t == null) return; var c = t.resolvedStyle.color; if (Palette.Light(c) < 0.12f) Paint(t, new Color(1f, 1f, 1f, c.a)); }, 0, 6); return;
            }
            var i = e.TryCast<Image>(); if (i == null || i.sprite == null && i.image == null) return; bool mine = dark.ContainsKey(i.Pointer), want = Is(i) && !Deep(i);
            if (want && !mine) { if (i.tintColor != Color.white) return; i.tintColor = ink; dark[i.Pointer] = i; done++; } else if (!want && mine) { i.tintColor = Color.white; dark.Remove(i.Pointer); }
        }
        // An attribute's figure on the page itself, not in a coloured badge: there white letters cannot be read either.
        static bool Bare(VisualElement e) { int up = 0; for (var p = e.hierarchy.parent; p != null && up < 4; p = p.hierarchy.parent, up++) if (p.ClassListContains("data_display-string-thematic-accent")) return p.resolvedStyle.backgroundColor.a < 0.1f; return false; }
        static void Word(VisualElement e, float strong, bool white)
        {
            var t = e?.TryCast<TextElement>(); if (t == null) return; var c = t.resolvedStyle.color; if (c.a < 0.1f || words.TryGetValue(t.Pointer, out var w) && Near(w.Set, c)) return;
            float light = Palette.Light(c); if (light < 0.24f || light > 0.86f && !white) return; Color.RGBToHSV(c, out _, out float s, out _); if (s < strong || Deep(t)) return;
            var to = Theme.Own ? Palette.Map(c, Palette.Kind.Letter) : Theme.Letter(c); if (!Near(to, c)) Paint(t, to);
        }
        // The skin of files puts a dark plate below the figures of attributes, for it cannot change their colours. Here they are changed, so the plate goes.
        static readonly Dictionary<IntPtr, VisualElement> plates = new Dictionary<IntPtr, VisualElement>();
        static void Unplate(VisualElement e) { var c = e.resolvedStyle.backgroundColor; if (c.a > 0.9f && Palette.Light(c) < 0.01f) { e.style.backgroundColor = Color.clear; plates[e.Pointer] = e; } }
        static void Paint(TextElement t, Color to) { words[t.Pointer] = (t, words.TryGetValue(t.Pointer, out var w) ? w.Was : t.style.color, to); t.style.color = to; done++; }
        // Whether the letters stand on a dark ground of their own.
        static bool Deep(VisualElement e) { int up = 0; for (var p = e; p != null && up < 7; p = p.hierarchy.parent, up++) { var g = p.resolvedStyle.backgroundColor; if (g.a > 0.5f) return Palette.Light(g) < 0.3f; } return false; }
        static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;
        public static void Dump(StringBuilder o)
        {
            o.AppendLine("painted " + done + " rest " + rest + " words " + words.Count + " pictures " + dark.Count);
            foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) =>
            {
                var r = e.worldBound; if (!(r.width > 5f) || !UiFind.Visible(e) || !Is(e)) return; var i = e.TryCast<Image>(); var c = i != null ? i.tintColor : e.resolvedStyle.unityBackgroundImageTintColor; var q = e.resolvedStyle.unityBackgroundImageTintColor;
                string up = ""; int k = 0; for (var p = e.hierarchy.parent; p != null && k < 5; p = p.hierarchy.parent) if (!string.IsNullOrEmpty(p.name)) { up = p.name + "/" + up; k++; }
                o.AppendLine(e.name + " | " + Mathf.RoundToInt(r.x) + "," + Mathf.RoundToInt(r.y) + " " + Mathf.RoundToInt(r.width) + "x" + Mathf.RoundToInt(r.height) + " | tint " + ColorUtility.ToHtmlStringRGBA(c) + " " + ColorUtility.ToHtmlStringRGBA(q) + " | " + up + " | " + Commands.Cls(e));
            });
        }
    }
}
