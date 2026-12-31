using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // On the page of a club, below the line about it: what it can spend, what it pays and what it has. The resource skin has the same out of the game's screen
    // files (FM27Native, money). Asked for the way the game does, reading only.
    public static class Money
    {
        static readonly (string Name, string Path)[] All = { ("이적 자금", "TransferBudget"), ("남은 급여 예산 (주당)", "RemainingWageBudget"), ("현재 급여 지출 (주당)", "CurrentWageSpending"), ("구단 잔고", "OverallBalance"), ("이달 수입", "TotalIncomeThisMonth"), ("이달 지출", "TotalExpenditureThisMonth"), ("지난달 수입", "TotalIncomeLastMonth"), ("지난달 지출", "TotalExpenditureLastMonth"), ("시즌 말 예상 잔고", "ProjectionBalance.ProjectionEndOfSeasonOne.PropertyValue"), ("재정 상태", "FinancialStatus.DisplayValue") };
        static VisualElement box, line; static string look, shown; static float next, since; static bool waiting; static readonly List<Label> says = new List<Label>(); static readonly List<Asking.Q> asked = new List<Asking.Q>();

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.2f; VisualElement text = on ? Look.Up(root, "About")?.Q("ClubInfoText", (string)null) : null; if (text == null && on) { var h = Look.Up(root, "TransferHistory"); if (h != null && h.hierarchy.childCount > 1 && h.Q("InMainText", (string)null) != null) text = h.hierarchy[0]; }  // small windows have a page without that column: there it stands above the transfers
            if (box != null && (text == null || box.panel == null || line == null || line.Pointer != text.Pointer || look != Theme.Seal)) Undo(); if (text == null || text.panel == null) return;
            if (box == null) Make(text);
            if (waiting)
            {
                if (!Asking.All(asked) && now - since < 2.5f) return; for (int i = 0; i < asked.Count; i++) says[i].text = Say(asked[i], i < All.Length - 1); Asking.Drop(asked); waiting = false; return;
            }
            string club = text.TryCast<TextElement>()?.text ?? Of(text)?.AsString() ?? ""; if (club == shown && now - since < 15f) return;   // another line, another club
            var src = Of(text); if (src == null) return; if (club != shown) foreach (var l in says) l.text = "…"; shown = club; since = now; foreach (var a in All) asked.Add(Asking.Ask(text, src, a.Path)); waiting = true;
        }
        static SI.Core.TypedValue Of(VisualElement at) => Asking.Source(at, "Club") ?? Asking.Source(at, "club");
        static string Say(Asking.Q q, bool cash)
        {
            if (!cash) { string t = Finder.Plain(q.Text ?? "").Trim(); return t == "" ? "–" : t; }
            if (float.IsNaN(q.N)) return "–"; try { return FM.UI.ChartCurrencyVisualFunctionLibrary.TranslateCurrencyValue(q.N); } catch { return "–"; }
        }
        static void Undo() { Asking.Drop(asked); waiting = false; says.Clear(); shown = null; if (box != null) box.RemoveFromHierarchy(); box = line = null; }
        static void Make(VisualElement text)
        {
            look = Theme.Seal; line = text; var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); box = new VisualElement { name = "FMWindowsMoney", pickingMode = PickingMode.Ignore }; foreach (string c in new[] { "greyed-out-background-colour", "sitiles-padding", "report-states-card-states-save-load-generic", "margin-bottom-12" }) box.AddToClassList(c);
            var s = box.style; s.flexShrink = 0; s.alignSelf = Align.Stretch; var h = Ui.Text("구단 재정", 14); Tight(h); h.style.marginBottom = 6; box.Add(h); Css.Apply(h, true);
            foreach (var a in All)
            {
                var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.style.alignSelf = Align.Stretch; r.style.height = 28; r.style.flexShrink = 0; r.style.borderTopWidth = 1; r.style.borderTopColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.14f)); box.Add(r);
                var n = Ui.Text(a.Name, 13); Tight(n); n.style.flexGrow = 1; n.style.color = grey; r.Add(n); Css.Apply(n); var x = Ui.Text("…", 14); Tight(x); x.style.flexShrink = 0; r.Add(x); Css.Apply(x, true); says.Add(x);
            }
            if (text.name != "ClubInfoText") for (int i = 1; i < box.hierarchy.childCount; i++) { box.hierarchy[i].style.height = 23; if (i >= 5 && i <= 9) box.hierarchy[i].style.display = DisplayStyle.None; } var up = text.hierarchy.parent; up.hierarchy.Insert(up.hierarchy.IndexOf(text) + 1, box);
        }
        static void Tight(Label t) { var s = t.style; s.paddingTop = s.paddingBottom = s.paddingLeft = s.paddingRight = s.marginTop = s.marginBottom = s.marginLeft = s.marginRight = 0; }
    }
}
