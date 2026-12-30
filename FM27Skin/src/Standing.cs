using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The third card of the column with the chart and the positions: how the player stands in his club, with the manager and on the market; and his agent, beside
    // height and character. The resource skin has the same out of the game's screen files (FM27Native, more and words). Asked for the way the game does, reading only.
    public static partial class Player
    {
        static readonly (string Name, string Path)[] Standings = {
            ("약속한 출전 시간", "FullContract.AgreedPlayingTime.DisplayValue"), ("실제 출전 시간", "ContextTeamContract.ActualPlayingTime.DisplayValue"), ("팀 내 영향력", "HierarchyInfluenceCategoryString"), ("나와의 관계", "RelationshipWithHuman.RelationshipString"),
            ("이적 상태", "TransferStatusDetails.TransferStatusDescription.Text"), ("관심 구단 수", "ActiveInterestedClubsCount"), ("언론 평가", "MediaDescription"), ("에이전트", "Agent.Name"), ("에이전트와 나의 관계", "Agent.RelationshipWithHuman.RelationshipString") };
        const int InCard = 7;
        class Stood { public VisualElement Box; public readonly List<VisualElement> Rows = new List<VisualElement>(), Cells = new List<VisualElement>(); public readonly List<Label> Says = new List<Label>(); public readonly List<Asking.Q> Q = new List<Asking.Q>(); public string For, Look; public float Since, Next; public bool Waiting; }
        static readonly Dictionary<IntPtr, Stood> stood = new Dictionary<IntPtr, Stood>();

        static void Standing(View v, float x, float y, float w, float h)
        {
            if (!stood.TryGetValue(v.Panel.Pointer, out var g) || g.Box.panel == null || g.Look != Theme.Seal) { NoStanding(v); g = stood[v.Panel.Pointer] = Stand(v); }
            Put(g.Box, x, y, w, h); int fit = Mathf.Clamp(Mathf.FloorToInt((h - 24f) / 19f), 0, InCard); float line = fit == 0 ? 19f : Mathf.Min(26f, (h - 24f) / fit);
            for (int i = 0; i < InCard; i++) { Shown(g.Rows[i], i < fit); if (Off(g.Rows[i].style.height, line)) g.Rows[i].style.height = line; }
            var facts = v.Info.Q("PersonHeightTextFrame", (string)null)?.hierarchy.parent; if (facts != null) foreach (var c in g.Cells) if (c.hierarchy.parent == null || c.hierarchy.parent.Pointer != facts.Pointer) { c.RemoveFromHierarchy(); facts.hierarchy.Add(c); }
            float now = Time.realtimeSinceStartup; if (now < g.Next) return; g.Next = now + 0.2f; Changes(v);
            if (g.Waiting)
            {
                if (!Asking.All(g.Q) && now - g.Since < 2.5f) return; for (int i = 0; i < g.Q.Count; i++) { string t = tags.Replace(g.Q[i].Text ?? "", "").Trim(); g.Says[i].text = t == "" ? "–" : t; } Asking.Drop(g.Q); g.Waiting = false; return;
            }
            if (v.Seen == null || g.For == v.Seen && now - g.Since < 15f) return; if (g.For != v.Seen) foreach (var l in g.Says) l.text = "…";
            var src = Who(v); if (src == null || src.IsNull) { g.For = null; return; } g.For = v.Seen; g.Since = now; foreach (var s in Standings) g.Q.Add(Asking.Ask(v.Block, src, s.Path)); g.Waiting = true;
        }
        static Stood Stand(View v)
        {
            var g = new Stood { Look = Theme.Seal }; var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); var o = g.Box = Flat(); o.name = "FMWindowsStanding"; o.style.overflow = Overflow.Hidden;
            var h = Ui.Text("팀 내 상황", 12.5f); Tight(h); h.style.height = 20; h.style.flexShrink = 0; h.style.color = grey; o.Add(h); Css.Apply(h, true);
            for (int i = 0; i < Standings.Length; i++)
            {
                bool cell = i >= InCard; var r = Flat(!cell); var n = Ui.Text(Standings[i].Name, cell ? 12.5f : Sizes.Fit(13f)); Tight(n); n.style.flexShrink = 0; n.style.color = grey; r.Add(n); Css.Apply(n);
                var x = Ui.Text("…", cell ? 14f : Sizes.Fit(14f)); Tight(x); x.style.overflow = Overflow.Hidden; x.style.textOverflow = TextOverflow.Ellipsis; x.style.whiteSpace = WhiteSpace.NoWrap; r.Add(x); Css.Apply(x, !cell); g.Says.Add(x);
                if (cell) { r.name = "FMWindowsAgent"; r.style.width = Length.Percent(50); r.style.marginBottom = 6; n.style.marginBottom = 4; g.Cells.Add(r); }
                else { r.style.borderTopWidth = 1; r.style.borderTopColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.14f)); r.style.flexShrink = 0; x.style.flexGrow = 1; x.style.flexShrink = 1; x.style.flexBasis = 0; x.style.marginLeft = 10; x.style.unityTextAlign = TextAnchor.MiddleRight; o.Add(r); g.Rows.Add(r); }
            }
            v.Layer.hierarchy.Add(o); return g;
        }
        static void NoStanding(View v)
        {
            if (!stood.TryGetValue(v.Panel.Pointer, out var g)) return; Asking.Drop(g.Q); g.Box.RemoveFromHierarchy(); foreach (var c in g.Cells) c.RemoveFromHierarchy(); stood.Remove(v.Panel.Pointer);
        }
        // The numbers of Attribute Growth stand before the arrows. It measures that place on the screen; where the page is drawn smaller they come out too far to the right, over the arrow.
        static void Changes(View v)
        {
            float k = v.Attrs.layout.width > 1f ? v.Attrs.worldBound.width / v.Attrs.layout.width : 1f; if (!(k > 0.2f)) return; var l = UQueryExtensions.Query(v.Attrs, "FM27AttributeGrowth-Delta", (string)null).ToList();
            for (int i = 0; i < l.Count; i++) { var r = l[i].style.right; if (r.keyword != StyleKeyword.Undefined) continue; float by = k > 0.99f ? 0f : r.value.value - r.value.value / k; var t = l[i].style.translate; if (t.keyword != StyleKeyword.Undefined || Mathf.Abs(t.value.x.value - by) > 0.5f) l[i].style.translate = new Translate(new Length(by), new Length(0f)); }
        }
    }
}
