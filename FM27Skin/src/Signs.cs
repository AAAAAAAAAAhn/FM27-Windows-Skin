using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Two signs of our own, drawn once by the plugin itself: the switch and the cog wheel.
    public static class Signs
    {
        static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>(); const int N = 96;
        static float Power(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), ring = Mathf.Abs(r - 0.33f) - 0.05f; if (y > 0f && Mathf.Abs(x) < y * 0.75f) ring = Mathf.Max(ring, 0.6f * (y * 0.75f - Mathf.Abs(x)));
            float line = Mathf.Max(Mathf.Abs(x) - 0.05f, Mathf.Abs(y - 0.24f) - 0.20f); return Mathf.Min(ring, line);
        }
        static float Cog(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), tooth = Mathf.Clamp(Mathf.Cos(Mathf.Atan2(y, x) * 8f) * 2.2f, -1f, 1f); return Mathf.Max(r - (0.375f + 0.055f * tooth), 0.15f - r);
        }
        static Texture2D Draw(string name)
        {
            if (made.TryGetValue(name, out var t) && t != null) return t; t = new Texture2D(N, N, TextureFormat.RGBA32, true); var p = new Color32[N * N];
            for (int i = 0; i < p.Length; i++) { float x = (i % N + 0.5f) / N - 0.5f, y = (i / N + 0.5f) / N - 0.5f, d = name == "power" ? Power(x, y) : Cog(x, y); p[i] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(0.5f - d * N))); }
            t.SetPixels32(p); t.Apply(true, true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.hideFlags = HideFlags.HideAndDontSave; return made[name] = t;
        }
        public static VisualElement Img(string name, float size, Color c)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.width = size; s.height = size; s.flexShrink = 0; s.backgroundImage = new StyleBackground(Draw(name)); s.unityBackgroundImageTintColor = c; return e;
        }
        // The cog on the plate all apps stand on.
        public static VisualElement App(float size) { var t = Ui.Img("tile.png", size); t.style.alignItems = Align.Center; t.style.justifyContent = Justify.Center; t.Add(Img("cog", size * 0.62f, Color.white)); return t; }
    }
}
