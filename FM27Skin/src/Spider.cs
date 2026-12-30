using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The game's own chart with its eight sides, for those who are used to it. The game itself builds it on wide screens only, so its names and numbers
    // are asked for (reading only), reckoned by the game itself and drawn in the place of the skin's chart. A small button in the corner changes between the two.
    public static partial class Player
    {
        class Web
        {
            public VisualElement Draw, Chip; public Label Says; public readonly Label[] Side = new Label[8]; public readonly float[] N = new float[8]; public readonly string[] Name = new string[8]; public readonly Color[] Ink = new Color[8];
            public Asking.Q Q; public string For; public float Since, Next, W, H; public bool Has;
        }
        static readonly Dictionary<IntPtr, Web> webs = new Dictionary<IntPtr, Web>();

        static void Spider(View v)
        {
            if (!webs.TryGetValue(v.Panel.Pointer, out var g) || g.Draw.panel == null || g.Draw.hierarchy.parent.Pointer != v.Chart.Pointer) { NoWeb(v); g = webs[v.Panel.Pointer] = Spin(v); }
            bool on = Core.GameChart.Value; string say = on ? "스킨 그래프" : "게임 그래프"; if (g.Says.text != say) g.Says.text = say;
            bool shown = on && g.Has; Shown(g.Draw, shown); Veil(v.Draw, hiddenTab || v.Seen == null || shown);
            if (shown && (Mathf.Abs(g.W - g.Draw.layout.width) > 0.5f || Mathf.Abs(g.H - g.Draw.layout.height) > 0.5f)) Sides(g);
            float now = Time.realtimeSinceStartup; if (!on || now < g.Next) return; g.Next = now + 0.1f;
            if (g.Q == null)
            {
                if (v.Seen == null || g.For == v.Seen && now - g.Since < (g.Has ? 20f : 4f)) return; if (g.For != v.Seen) g.Has = false; var src = Who(v); if (src == null || src.IsNull) return;
                g.For = v.Seen; g.Since = now; g.Q = Asking.Ask(v.Block, src, "SpiderChartAttributes"); return;
            }
            if (g.For != v.Seen || now - g.Since > 3f) { Asking.Drop(g.Q); g.Q = null; return; }
            if (!g.Q.Come || g.Q.Raw == null || g.Q.Raw.IsNull) return;
            var its = g.Q.Raw.Get()?.TryCast<SI.Bindable.DynamicReference>(); if (its == null) return;
            // The game's own reckoning; the second player is for comparing two.
            var field = v.Attrs.Q("Outfielder", (string)null); var got = FM.UI.SpiderChartVisualFunctionLibrary.SetPlayerAttributeAnalysis(its, null, !(field != null && UiFind.Visible(field)));
            if (got == null || got.Count == 0 || got[0].DataPoints == null || got[0].DataPoints.Count != 8) return; var all = got[0].DataPoints; for (int i = 0; i < 8; i++) if (string.IsNullOrEmpty(all[i].Label)) return;
            for (int i = 0; i < 8; i++) { g.Name[i] = all[i].Label; g.N[i] = all[i].StatValue; g.Ink[i] = Shade(g.N[i]); } g.Has = true; Sides(g); Asking.Drop(g.Q); g.Q = null;
        }
        static void Shown(VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display.keyword != StyleKeyword.Undefined || e.style.display.value != d) e.style.display = d; }
        static float Reach(float w, float h) => Mathf.Min(w * 0.30f, h * 0.5f - 44f);
        static Vector2 Corner(int i, float r, float w, float h) { float t = -Mathf.PI / 2f + i * Mathf.PI / 4f; return new Vector2(w / 2f + r * Mathf.Cos(t), h / 2f + r * Mathf.Sin(t)); }
        static void Sides(Web g)
        {
            float w = g.W = g.Draw.layout.width, h = g.H = g.Draw.layout.height; if (!(w > 60f && h > 100f)) return; float r = Reach(w, h);
            for (int i = 0; i < 8; i++) { var q = Corner(i, r + 22f, w, h); q.x += Mathf.Cos(-Mathf.PI / 2f + i * Mathf.PI / 4f) * 14f; var l = g.Side[i]; l.style.left = Mathf.Clamp(q.x - 38f, -8f, w - 68f); l.style.top = q.y - 17f; l.text = g.Name[i] + "\n<color=#" + ColorUtility.ToHtmlStringRGB(g.Ink[i]) + ">" + Mathf.RoundToInt(g.N[i]) + "</color>"; }
            g.Draw.MarkDirtyRepaint();
        }
        static Web Spin(View v)
        {
            var g = new Web(); var d = g.Draw = new VisualElement { name = "FMWindowsWeb", pickingMode = PickingMode.Ignore }; var s = d.style; s.position = Position.Absolute; s.left = 0; s.right = 0; s.top = 24; s.bottom = 0; s.display = DisplayStyle.None; v.Chart.Add(d);
            d.generateVisualContent = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<MeshGenerationContext>>(new Action<MeshGenerationContext>(m => { try { Weave(g, m, d.layout.width, d.layout.height); } catch { } }));
            for (int i = 0; i < 8; i++) { var t = g.Side[i] = Ui.Text("", Sizes.Fit(12)); Tight(t); t.enableRichText = true; t.style.position = Position.Absolute; t.style.width = 76; t.style.height = 34; t.style.unityTextAlign = TextAnchor.MiddleCenter; t.style.whiteSpace = WhiteSpace.Normal; d.Add(t); Css.Apply(t, true); }
            var b = g.Chip = new VisualElement { name = "FMWindowsWebChip", pickingMode = PickingMode.Position }; var c = b.style; c.position = Position.Absolute; c.right = -4; c.bottom = -4; c.height = 22; c.paddingLeft = 7; c.paddingRight = 7; c.justifyContent = Justify.Center; c.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.16f); Ui.Radius(b, 6); var l = g.Says = Ui.Text("", 11); Tight(l); l.style.color = Theme.C(new Color(0.80f, 0.87f, 0.97f, 1f)); b.Add(l); Css.Apply(l); v.Chart.Add(b); return g;
        }
        static void Weave(Web g, MeshGenerationContext m, float w, float h)
        {
            if (!g.Has || !(w > 60f && h > 100f)) return; float r = Reach(w, h); var p = m.painter2D;
            void Ring(Func<int, float> f) { p.BeginPath(); for (int i = 0; i < 8; i++) { var q = Corner(i, f(i), w, h); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); }
            p.fillColor = Theme.C(new Color(0.03f, 0.10f, 0.26f, 0.60f)); p.strokeColor = new Color(0.55f, 0.76f, 1f, 0.55f); p.lineWidth = 1f; Ring(_ => r); p.Fill(FillRule.NonZero); p.Stroke();
            for (int i = 0; i < 8; i++) { p.strokeColor = new Color(0.55f, 0.76f, 1f, 0.16f); p.BeginPath(); p.MoveTo(new Vector2(w / 2f, h / 2f)); p.LineTo(Corner(i, r, w, h)); p.Stroke(); }
            p.fillColor = new Color(0.20f, 0.72f, 1f, 0.42f); p.strokeColor = Theme.Light ? Theme.Accent : new Color(0.56f, 0.90f, 1f, 1f); p.lineWidth = 2f; Ring(i => r * Mathf.Clamp01(g.N[i] / 20f)); p.Fill(FillRule.NonZero); p.Stroke();
            p.fillColor = Theme.C(Color.white); for (int i = 0; i < 8; i++) { p.BeginPath(); p.Arc(Corner(i, r * Mathf.Clamp01(g.N[i] / 20f), w, h), 3f, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree), ArcDirection.Clockwise); p.Fill(FillRule.NonZero); }
        }
        static bool Swapped(VisualElement hit) { if (!hiddenTab) foreach (var g in webs.Values) if (g.Chip.panel != null && g.Chip.Pointer == hit.Pointer) { Core.GameChart.Value = !Core.GameChart.Value; return true; } return false; }
        static void NoWeb(View v) { if (!webs.TryGetValue(v.Panel.Pointer, out var g)) return; webs.Remove(v.Panel.Pointer); try { Asking.Drop(g.Q); g.Draw.RemoveFromHierarchy(); g.Chip.RemoveFromHierarchy(); } catch { } }
        // For testing without a mouse.
        public static string WebDump() { string w = "game chart " + Core.GameChart.Value + "\n"; foreach (var g in webs.Values) { w += "has " + g.Has + " chip " + g.Chip.worldBound + "\n"; for (int i = 0; i < 8; i++) w += "  " + g.Name[i] + " " + g.N[i] + "\n"; } return w; }
    }
}