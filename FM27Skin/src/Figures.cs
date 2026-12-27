using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Digits = FM27Browser.Numbers;

namespace FM27Browser
{
    // The three small areas of a player's page that begin with a sign (training, happiness, condition): the number the sign stands for, beside it.
    // The numbers lie in the layer of the skin, not between the parts of the game.
    public static partial class Player
    {
        class Figure { public VisualElement Tile, Icon; public Label Text; public TextElement Rating; public string Shown; public float Again; }
        static readonly Dictionary<IntPtr, List<Figure>> figures = new Dictionary<IntPtr, List<Figure>>();
        static readonly string[] Signed = { "PlayerTrainingOverview", "Happiness", "FItness" };

        static void Beside(View v)
        {
            if (!figures.TryGetValue(v.Layer.Pointer, out var l)) figures[v.Layer.Pointer] = l = new List<Figure>();
            l.RemoveAll(f => { if (f.Tile.panel != null && f.Text.panel != null && v.Low.Exists(e => e.Pointer == f.Tile.Pointer)) return false; f.Text.RemoveFromHierarchy(); return true; });
            foreach (var e in v.Low) if (Array.IndexOf(Signed, e.name) >= 0 && !l.Exists(f => f.Tile.Pointer == e.Pointer)) { var t = Ui.Text("", 16); t.name = "FMWindowsFigure"; t.pickingMode = PickingMode.Ignore; Tight(t); var s = t.style; s.position = Position.Absolute; s.height = 24; s.unityTextAlign = TextAnchor.MiddleLeft; s.whiteSpace = WhiteSpace.NoWrap; v.Layer.Add(t); Css.Apply(t, true); l.Add(new Figure { Tile = e, Text = t }); }
            deals.TryGetValue(v.Panel.Pointer, out var d); float now = Time.realtimeSinceStartup;
            foreach (var f in l)
            {
                if (now > f.Again || f.Icon != null && f.Icon.panel == null) { f.Again = now + 0.4f; f.Icon = Sign(f.Tile); f.Rating = f.Tile.name != Signed[0] ? null : f.Tile.Q("data_display-average_rating-default-default-unpacked", (string)null)?.Q("text", (string)null)?.TryCast<TextElement>(); }
                string text = ""; Color c = Color.white; bool there = f.Icon != null && v.Seen != null;
                if (there && f.Tile.name == Signed[0]) { string w = f.Rating?.text ?? ""; if (float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) && n > 0f) { text = w; c = Digits.Shade(5, n >= 7.5f ? 5 : n >= 6.5f ? 4 : n >= 6f ? 3 : n >= 5f ? 2 : 1); } }
                else if (there && d != null) { bool mood = f.Tile.name == Signed[1]; float n = mood ? d.Morale : d.Got[0]; if (!float.IsNaN(n)) { int k = Mathf.RoundToInt(n); text = k.ToString(); c = mood ? Digits.Shade(20, Mathf.Clamp(k, 1, 20)) : Digits.Shade(5, Mathf.Clamp(Mathf.CeilToInt((n - 50f) / 10f), 1, 5)); } }
                string look = text + ColorUtility.ToHtmlStringRGB(c); if (look != f.Shown) { f.Shown = look; f.Text.text = text; f.Text.style.color = c; } if (text == "") continue;
                var at = v.Layer.WorldToLocal(new Vector2(f.Icon.worldBound.xMax, f.Icon.worldBound.center.y)); if (Off(f.Text.style.left, at.x + 7f)) f.Text.style.left = at.x + 7f; if (Off(f.Text.style.top, at.y - 12f)) f.Text.style.top = at.y - 12f;
            }
        }
        // The sign at the top of an area. An injured player, or one on holiday, has another or none.
        static VisualElement Sign(VisualElement tile)
        {
            var body = tile.Q("states-templates-tile-content", (string)null); if (body == null) return null; VisualElement hit = null;
            UiFind.Walk(body, (e, _) => { if (hit != null || !(e.layout.width > 12f) || !UiFind.Visible(e)) return; var l = e.GetClassesForIteration(); for (int i = 0; i < l.Count; i++) if (l[i].StartsWith("game-concepts-trends-") || l[i].StartsWith("scaling-icons-morale-") || l[i].StartsWith("scaling-icons-condition-level-")) { hit = e; return; } }); return hit;
        }
        static void NoFigures(View v) { if (v.Layer == null || !figures.TryGetValue(v.Layer.Pointer, out var l)) return; foreach (var f in l) f.Text.RemoveFromHierarchy(); figures.Remove(v.Layer.Pointer); }
    }
}