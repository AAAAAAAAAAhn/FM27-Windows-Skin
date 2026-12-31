using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Lists of players: condition, sharpness and fatigue as a bar or a ring in place of the number. It goes over the numbers that are there already, those of this plugin
    // (Numbers) and those in the screens of the resource skin, and takes their value and their colour. Morale stays a number: it counts to 20.
    public static class Gauges
    {
        class Mark { public TextElement Text; public VisualElement Box, Fill, Track; public string Was; public Color Tint; public Vector2 At; public bool Seen; public float Idle; }
        static readonly Dictionary<IntPtr, Mark> marks = new Dictionary<IntPtr, Mark>(); static float next, scan; static string shape; static readonly List<IntPtr> gone = new List<IntPtr>();
        public static readonly (string Key, string Name)[] Kinds = { ("Number", "숫자"), ("Bar", "막대"), ("Ring", "고리") };
        const float Wide = 34f, Thin = 7f, Round = 21f;

        public static void Tick(VisualElement root, bool on)
        {
            string want = on && root != null && root.panel != null ? Core.NumberShape.Value : "Number"; if (want != "Bar" && want != "Ring") { if (marks.Count > 0) Clear(); shape = null; return; }
            if (shape != want + Theme.Seal) { Clear(); shape = want + Theme.Seal; scan = 0; } if (!Look.Turn(ref next, 0.25f)) return;
            if (Look.Turn(ref scan, 0.75f)) { foreach (var m in marks.Values) m.Seen = false; Scan(root, "FMWNumber"); Scan(root, "FMWindowsNumber"); gone.Clear(); foreach (var m in marks) if (!m.Value.Seen) { Bare(m.Value); gone.Add(m.Key); } foreach (var k in gone) marks.Remove(k); }
            foreach (var m in marks.Values) Show(m);
        }
        static void Scan(VisualElement root, string name)
        {
            var l = UQueryExtensions.Query(root, name, (string)null).ToList();
            for (int i = 0; i < l.Count; i++) { if (marks.TryGetValue(l[i].Pointer, out var had)) { had.Seen = true; continue; } var t = l[i].TryCast<TextElement>(); var up = t?.hierarchy.parent; if (up == null || !Listed(up)) continue; marks[t.Pointer] = new Mark { Text = t, Seen = true }; }
        }
        static bool Listed(VisualElement e) { for (int i = 0; i < 14 && e != null; i++, e = e.hierarchy.parent) if (e.ClassListContains("streamed-table__cell")) return true; return false; }
        static bool Morale(VisualElement e) { var l = e.GetClassesForIteration(); if (l != null) for (int i = 0; i < l.Count; i++) if (l[i].StartsWith("scaling-icons-form-morale", StringComparison.Ordinal)) return true; return false; }

        static void Show(Mark m)
        {
            // The number of the resource skin is in the screens of the game with every skin, only not to be seen: it gets no sign of its own.
            if (m.Text.resolvedStyle.display == DisplayStyle.None) { if (m.Box != null) { Bare(m); m.Box = null; m.Was = null; } return; }
            if (Morale(m.Text.hierarchy.parent)) { if (m.Box != null) { Bare(m); m.Box = null; m.Was = null; } return; }  // the sign may get its class after it was taken
            string w = m.Text.text; var c = m.Text.resolvedStyle.color; var at = m.Text.layout.center; if (float.IsNaN(at.x)) return;
            if (w == m.Was && c == m.Tint && (at - m.At).sqrMagnitude < 0.3f) return; m.Was = w; m.Tint = c; m.At = at;
            if (!float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out float n)) { if (m.Box != null) m.Box.style.display = DisplayStyle.None; m.Text.style.opacity = StyleKeyword.Null; return; }
            if (m.Box == null) Make(m); bool ring = Core.NumberShape.Value == "Ring"; float width = ring ? Round : Wide, high = ring ? Round : Thin, part = Mathf.Clamp01(n / 100f);
            var s = m.Box.style; s.display = DisplayStyle.Flex; s.left = at.x - width / 2f; s.top = at.y - high / 2f; m.Text.style.opacity = 0f;
            if (ring) { m.Fill.style.backgroundImage = new StyleBackground(Arc(Mathf.RoundToInt(part * 20f))); m.Fill.style.unityBackgroundImageTintColor = c; } else { m.Fill.style.width = Length.Percent(part * 100f); m.Fill.style.backgroundColor = c; }
        }
        static void Make(Mark m)
        {
            bool ring = Core.NumberShape.Value == "Ring"; var b = m.Box = Piece(); b.name = "FMWindowsGauge"; var s = b.style; s.position = Position.Absolute; s.width = ring ? Round : Wide; s.height = ring ? Round : Thin; s.visibility = Visibility.Visible; m.Fill = Piece(); var back = Theme.Light ? new Color(0.09f, 0.17f, 0.29f, 0.20f) : new Color(1f, 1f, 1f, 0.19f);
            if (ring) { b.style.backgroundImage = new StyleBackground(Arc(20)); b.style.unityBackgroundImageTintColor = back; var f = m.Fill.style; f.position = Position.Absolute; f.left = f.top = f.right = f.bottom = 0; }
            else { b.style.backgroundColor = back; Ui.Radius(b, Thin / 2f); Ui.Radius(m.Fill, Thin / 2f); m.Fill.style.height = Length.Percent(100); }
            b.Add(m.Fill); m.Text.hierarchy.parent.Add(b);
        }
        static VisualElement Piece() => new VisualElement { pickingMode = PickingMode.Ignore };
        // A ring that is filled up to one of twenty steps, drawn once and white; the colour comes with the sign.
        static readonly Texture2D[] arcs = new Texture2D[21];
        static Texture2D Arc(int step)
        {
            if (arcs[step] != null) return arcs[step]; const int n = 64; const float mid = (n - 1) / 2f, outer = 31f, inner = 20.5f; var p = new Color32[n * n]; float end = step / 20f * 360f;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = x - mid, dy = y - mid, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Clamp01(outer - r + 0.5f) * Mathf.Clamp01(r - inner + 0.5f);
                if (step < 20) { float turn = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; if (turn < 0f) turn += 360f; float off = turn <= end ? Mathf.Min(end - turn, turn) : -Mathf.Min(turn - end, 360f - turn); a *= step == 0 ? 0f : Mathf.Clamp01(off * Mathf.Deg2Rad * r + 0.5f); }
                p[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels32(p); t.Apply(true, true); return arcs[step] = t;
        }
        static void Bare(Mark m) { try { m.Box?.RemoveFromHierarchy(); m.Text.style.opacity = StyleKeyword.Null; } catch { } }
        static void Clear() { foreach (var m in marks.Values) Bare(m); marks.Clear(); }
        public static string Dump() { int shown = 0; foreach (var m in marks.Values) if (m.Box != null) shown++; return "shape " + shape + " signs " + marks.Count + " drawn " + shown; }
    }
}
