using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;
using Digits = FM27Browser.Numbers;

namespace FM27Browser
{
    // The lower part of the player's card: how his value moved beside the value, from when until when his contract runs above what he earns,
    // and at the foot his condition, sharpness and fatigue as signs with numbers.
    public static partial class Player
    {
        class Deal { public VisualElement Box, Row, State, Trend, Value; public Label Term, Moved; public float MovedAt; public readonly VisualElement[] Pic = new VisualElement[3]; public readonly Label[] Num = new Label[3]; public readonly string[] Cls = new string[3]; public readonly List<Asking.Q> Q = new List<Asking.Q>(); public string For, Look; public float Since, Next; public DateTime? From, To; public bool Waiting; public float Morale = float.NaN; public readonly float[] Got = { float.NaN, float.NaN, float.NaN }; }
        static readonly Dictionary<IntPtr, Deal> deals = new Dictionary<IntPtr, Deal>();
        const float DealH = 38f;

        static void Deals(View v)
        {
            if (!deals.TryGetValue(v.Panel.Pointer, out var d) || d.Box.panel == null || d.Look != Theme.Seal) { if (d != null) End(d); d = Contracted(v); deals[v.Panel.Pointer] = d; }
            Put(d.Box, Pad, v.Header.layout.height - DealH - 12f, Side - Pad * 2f, DealH);
            Beside(v, d); float now = Time.realtimeSinceStartup; if (now < d.Next) return; d.Next = now + 0.2f;
            if (!d.Waiting)
            {
                if (v.Seen != null && (d.For != v.Seen || now - d.Since > 15f))
                {
                    if (d.For != v.Seen) { d.From = d.To = null; for (int i = 0; i < 3; i++) d.Got[i] = float.NaN; d.Morale = float.NaN; Written(v, d); } d.For = v.Seen; d.Since = now; var src = Who(v); if (src == null || src.IsNull) { d.For = null; return; }
                    foreach (string p in new[] { "Condition", "Sharpness", "Fatigue", "FullContract.StartDate", "FullContract.EndDate", "Morale" }) d.Q.Add(Asking.Ask(v.Block, src, p)); d.Waiting = true;
                }
                else Written(v, d); return;
            }
            if (!Asking.All(d.Q) && now - d.Since < 2.5f) return; for (int i = 0; i < 3; i++) d.Got[i] = i < 2 ? Known(d.Q[i].N) : d.Q[i].N; d.From = Asking.Day(d.Q[3]); d.To = Asking.Day(d.Q[4]); d.Morale = Known(d.Q[5].N); Asking.Drop(d.Q); d.Waiting = false; Written(v, d);
        }
        // Of an injured player of another club the game says -1: not known.
        static float Known(float n) => n < 0f ? float.NaN : n;
        static void Written(View v, Deal d)
        {
            // What he earns stands on the card already, in the money and per week, month or year as the player has set it. That line moves down here.
            if (d.Row == null || d.Row.panel == null) { d.Row = null; if (d.To != null) { var l = UQueryExtensions.Query(v.Header, "secondary-text", (string)null).ToList(); for (int i = 0; i < l.Count; i++) { var t = l[i].TryCast<TextElement>(); if (t != null && (t.text ?? "").Contains(d.To.Value.Year.ToString()) && l[i].hierarchy.parent?.name == "CellButton") d.Row = l[i].hierarchy.parent; } } }
            string end = Said(d.Row, "secondary-text"), term = d.Row != null && d.From != null && d.To != null ? Dated(end, d.To.Value, d.From.Value) + " ~ " + Dated(end, d.To.Value, d.To.Value) : "";
            if (d.Term.text != term) d.Term.text = term;
            if (term == "") { if (d.Term.panel != null) d.Term.RemoveFromHierarchy(); }
            else
            {
                var line = d.Row; for (int i = 0; i < 6 && line.hierarchy.parent != null && line.hierarchy.parent.name != "Frame"; i++) line = line.hierarchy.parent; var frame = line.hierarchy.parent;
                if (frame != null && frame.name == "Frame" && (d.Term.hierarchy.parent == null || d.Term.hierarchy.parent.Pointer != frame.Pointer || frame.hierarchy.IndexOf(d.Term) != frame.hierarchy.IndexOf(line) - 1)) { d.Term.RemoveFromHierarchy(); frame.hierarchy.Insert(frame.hierarchy.IndexOf(line), d.Term); }
            }
            Ended(d, term != "");
            bool any = false;
            for (int i = 0; i < 3; i++)
            {
                float n = d.Got[i]; string cls = "", text = "–"; Color c = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f));
                if (!float.IsNaN(n)) { any = true; int step; if (i == 2) { float t = Digits.Tired(n); text = Mathf.RoundToInt(t).ToString(); step = t < 40f ? 5 : t < 55f ? 4 : t < 70f ? 3 : t < 85f ? 2 : 1; c = Digits.Shade(5, step); cls = "game-concepts-fatigue-" + (step == 5 ? "fresh" : step == 4 ? "low" : step == 3 ? "becoming-fatigued" : step == 2 ? "fatigued" : "exhuasted") + "_small"; } else { text = Mathf.RoundToInt(n).ToString(); int top = i == 0 ? 5 : 7; step = Mathf.Clamp(Mathf.CeilToInt((n - 50f) / 50f * top), 1, top); c = Digits.Shade(top, step); cls = (i == 0 ? "scaling-icons-condition-level-" : "scaling-icons-sharpness-sharpness-") + step + "-size-small-16px"; } }
                if (d.Num[i].text != text) d.Num[i].text = text; d.Num[i].style.color = c;
                if (d.Cls[i] != cls) { if (!string.IsNullOrEmpty(d.Cls[i])) d.Pic[i].RemoveFromClassList(d.Cls[i]); if (cls != "") d.Pic[i].AddToClassList(cls); d.Cls[i] = cls; }
            }
            d.State.style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
        }
        // The day it ends stands in the line above now.
        static void Ended(Deal d, bool away) { var e = d.Row?.Q("secondary-text", (string)null); if (e == null) return; if (away != (e.style.display.keyword == StyleKeyword.Undefined && e.style.display.value == DisplayStyle.None)) e.style.display = away ? DisplayStyle.None : StyleKeyword.Null; }
        // Another plugin writes below the value how it moved, and hides its sign as soon as it finds it anywhere else. So the sign stays where it is,
        // unseen, and what it says is shown beside the value. Where there is no room for that, its own sign is seen as before.
        static void Beside(View v, Deal d)
        {
            var t = d.Trend; if (t == null || t.panel == null) { d.Value = null; t = d.Trend = v.Header.Q("FM27TransferValueTrend-Badge", (string)null); }
            float now = Time.realtimeSinceStartup; bool there = t != null && t.resolvedStyle.display != DisplayStyle.None && t.layout.height > 4f, said = there && t.resolvedStyle.opacity > 0.5f; var text = t?.TryCast<TextElement>()?.text ?? "";
            if (said && text.Length > 1) { d.MovedAt = now; if (d.Moved.text != text) d.Moved.text = text; d.Moved.style.color = Theme.Light ? Theme.Letter(t.resolvedStyle.color) : t.resolvedStyle.color; d.Moved.style.backgroundColor = t.resolvedStyle.backgroundColor; }
            bool on = false; var row = t?.hierarchy.parent; if (row != null && (d.Value == null || d.Value.panel == null)) { var i = row.Q("game-concepts-transfer-value_small", (string)null); d.Value = i?.hierarchy.parent; }
            if (d.Value != null && d.MovedAt > 0f && now - d.MovedAt < 1.5f && d.Value.layout.width > 20f)
            {
                float k = v.Header.worldBound.width / v.Header.layout.width; var c = d.Value.worldBound; var o = v.Header.worldBound; float x = (c.xMax - o.x) / k + 8f, room = Side - Pad - x + 4f, w = d.Moved.MeasureTextSize(d.Moved.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x + 13f, size = d.Moved.resolvedStyle.fontSize, want = Mathf.Min(13.5f, size * room / w);
                if (k > 0.05f && size > 1f && want >= 10f) { on = true; if (Mathf.Abs(want - size) > 0.35f) d.Moved.style.fontSize = Mathf.Floor(want * 4f) / 4f; var s = d.Moved.style; if (Off(s.left, x)) s.left = x; float y = (c.y - o.y) / k + (c.height / k - 21f) / 2f; if (Off(s.top, y)) s.top = y; }
            }
            var see = on ? DisplayStyle.Flex : DisplayStyle.None; if (d.Moved.style.display.keyword != StyleKeyword.Undefined || d.Moved.style.display.value != see) d.Moved.style.display = see;
            if (t != null) { var hide = on ? Visibility.Hidden : Visibility.Visible; if (t.style.visibility.keyword != StyleKeyword.Undefined || t.style.visibility.value != hide) t.style.visibility = hide; }
            // The line its sign takes is closed again.
            float up = on && there ? 2f - t.layout.height - t.resolvedStyle.marginTop - t.resolvedStyle.marginBottom : 2f; if (Off(d.Term.style.marginTop, up)) d.Term.style.marginTop = up;
        }
        static string Said(VisualElement row, string name) { var t = row?.Q(name, (string)null)?.TryCast<TextElement>(); return t == null ? "" : tags.Replace(t.text ?? "", "").Trim(); }
        // The other day, written the way the game writes this one.
        static string Dated(string sample, DateTime was, DateTime day)
        {
            var n = Regex.Matches(sample ?? "", @"\d+"); if (n.Count != 3) return day.Year + "년/" + day.Month + "월/" + day.Day + "일";
            bool first = n[0].Value.Length == 4; int k = 0; bool monthFirst = int.Parse(n[first ? 1 : 0].Value) == was.Month && (was.Month != was.Day || first);
            return Regex.Replace(sample, @"\d+", m => { int i = k++; if (i == (first ? 0 : 2)) return m.Value.Length == 2 ? (day.Year % 100).ToString("00") : day.Year.ToString(); bool month = (i == (first ? 1 : 0)) == monthFirst; int x = month ? day.Month : day.Day; return m.Value.StartsWith("0") ? x.ToString("00") : x.ToString(); });
        }
        static Deal Contracted(View v)
        {
            var d = new Deal { Look = Theme.Seal }; var b = d.Box = Flat(); b.name = "FMWindowsDeal"; b.style.justifyContent = Justify.FlexEnd; v.Header.hierarchy.Add(b);
            var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); d.Term = Ui.Text("", 14); d.Term.name = "FMWindowsTerm"; Tight(d.Term); d.Term.style.height = 24; d.Term.style.unityTextAlign = TextAnchor.UpperLeft; d.Term.style.marginTop = 2; Css.Apply(d.Term);
            d.Moved = Ui.Text("", 13); d.Moved.name = "FMWindowsMoved"; var ms = d.Moved.style; ms.position = Position.Absolute; ms.height = 21; ms.marginLeft = ms.marginRight = ms.marginTop = ms.marginBottom = ms.paddingTop = ms.paddingBottom = 0; ms.paddingLeft = ms.paddingRight = 6; ms.unityTextAlign = TextAnchor.MiddleLeft; ms.whiteSpace = WhiteSpace.NoWrap; ms.display = DisplayStyle.None; Ui.Radius(d.Moved, 4); v.Header.hierarchy.Add(d.Moved); Css.Apply(d.Moved, true);
            d.State = Flat(true); d.State.style.height = 38; d.State.style.flexShrink = 0; b.Add(d.State); string[] names = { "컨디션", "경기력", "피로도" };
            for (int i = 0; i < 3; i++)
            {
                var c = Flat(true); c.name = "FMWindowsState" + i; c.style.flexGrow = 1; c.style.flexBasis = 0; c.style.height = 38; c.style.justifyContent = Justify.Center; c.style.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.12f); Ui.Radius(c, 7); if (i < 2) c.style.marginRight = 6; d.State.Add(c);
                var p = d.Pic[i] = Flat(); p.style.width = 16; p.style.height = 16; p.style.flexShrink = 0; p.style.marginRight = 5; p.style.alignSelf = Align.Center; c.Add(p); var n = Ui.Text(names[i], Sizes.Fit(11.5f)); Tight(n); Middle(n); n.style.color = grey; n.style.marginRight = 5; c.Add(n); Css.Apply(n); var x = d.Num[i] = Ui.Text("–", Sizes.Fit(15)); x.style.flexShrink = 0; Tight(x); Middle(x); c.Add(x); Css.Apply(x, true);
            }
            return d;
        }
        static void Middle(Label t) { t.style.height = 38; t.style.unityTextAlign = TextAnchor.MiddleCenter; t.style.alignSelf = Align.Center; }
        static void End(Deal d) { Asking.Drop(d.Q); if (d.Row != null && d.Row.panel != null) Ended(d, false); d.Term.RemoveFromHierarchy(); d.Moved.RemoveFromHierarchy(); if (d.Trend != null && d.Trend.panel != null) d.Trend.style.visibility = StyleKeyword.Null; d.Box.RemoveFromHierarchy(); }
        static void NoDeal(View v) { if (!deals.TryGetValue(v.Panel.Pointer, out var d)) return; try { End(d); } catch { } deals.Remove(v.Panel.Pointer); }
        public static string DealDump() { string w = ""; foreach (var d in deals.Values) w += d.Got[0] + "/" + d.Got[1] + "/" + d.Got[2] + " " + d.From + " " + d.To + " | " + d.Term.text + " row=" + (d.Row != null) + "\n"; return w; }
    }
}
