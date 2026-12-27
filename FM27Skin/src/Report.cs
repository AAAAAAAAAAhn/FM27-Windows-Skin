using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SI.Bindable;

namespace FM27Browser
{
    // Three things the game's own screens keep elsewhere, asked for the same way (reading only): what the staff's report says for and against the player,
    // how good each foot is as a number, and what his club asks for him. The price stays covered until it is pressed, for every player anew.
    public static partial class Player
    {
        class Asked { public string Path; public Bindings.Key K; public Bindings.ValueChangedCallback On; public bool Come, Club; public float N = float.NaN; public string Text; public SI.Core.TypedValue Raw; }
        class Report
        {
            public VisualElement Foot, Box, View, Inner, Bar; public Label Left, Right, Home, Club, Price, Note; public readonly List<Asked> Trained = new List<Asked>(); public readonly List<VisualElement> Rows = new List<VisualElement>(); public readonly VisualElement[] Tab = new VisualElement[2]; public VisualElement Cover, Game;
            public readonly Dictionary<string, Asked> Q = new Dictionary<string, Asked>(); public readonly List<Asked>[] Say = { new List<Asked>(), new List<Asked>() }; public readonly List<string>[] Lines = { new List<string>(), new List<string>() };
            public string For, Look, Id = ""; public int Turn, Stage, Side; public float Since, Next, At, From; public bool Open, Has; public string Money = ""; public Vector2 Feet;
        }
        static readonly Dictionary<IntPtr, Report> reports = new Dictionary<IntPtr, Report>();
        // Names in a sentence are links: a mark, a long code, a mark, the name, a mark. Only the name is for reading.
        static readonly Regex tags = new Regex(@"<[^>]*>|[\p{Cc}\p{Co}\p{Cf}\uFFFD-[\n]][A-Za-z0-9+/=_-]{16,}(?=[\p{Cc}\p{Co}\p{Cf}\uFFFD])|[\p{Cc}\p{Co}\p{Cf}\uFFFD-[\n]]");
        const string Own = "ClubCoachReport.ScoutedProConsList.", Scout = "PlayerReportForContextTeam.ScoutedProConsList.", Rule = "HomegrownCurrentRule.HomegrownCurrentRule";
        static readonly string[] Wanted = { "UniqueId", "Footedness.LeftFootedness", "Footedness.RightFootedness", "TransferValueRange.AskingPrice", "TransferValueRange.BaseAskingPrice", Own + "ProsList", Own + "ConsList", Scout + "ProsList", Scout + "ConsList", Rule + "Nations", Rule + "Clubs" };

        static void Reports(View v)
        {
            if (!reports.TryGetValue(v.Panel.Pointer, out var r) || r.Foot.panel == null || r.Box.panel == null || r.Look != Theme.Seal) { if (r != null) Gone(r); r = Build(v); reports[v.Panel.Pointer] = r; }
            Feet(v, r); float now = Time.realtimeSinceStartup; Roll(r); if (now < r.Next) return; r.Next = now + 0.2f;
            if (r.Stage == 0) { if (v.Seen != null && (r.For != v.Seen || now - r.Since > 20f)) { if (r.For != v.Seen) Wait(v, r); r.For = v.Seen; Start(v, r, now); } return; }
            if (r.Stage == 1)
            {
                bool all = true; foreach (var q in r.Q.Values) if (!q.Come) all = false; if (!all && now - r.Since < 2.5f) return;
                Values(r); string from = Count(r, Own) > 0 ? Own : Scout; Items(v, r, 0, from + "ProsList"); Items(v, r, 1, from + "ConsList"); foreach (string w in new[] { "Nations", "Clubs" }) { var l = ListOf(r, Rule + w); if (l != null) for (int i = 0; i < l.Count && i < 8; i++) if (l[i] != null && !l[i].IsNull) { var q = Want(v, r, l[i], "Name"); q.Club = w == "Clubs"; r.Trained.Add(q); } } r.Stage = 2; r.From = now; return;
            }
            bool said = true; foreach (var s in r.Say) foreach (var q in s) if (!q.Come) said = false; foreach (var q in r.Trained) if (!q.Come) said = false; if (!said && now - r.From < 2.5f) return;
            for (int k = 0; k < 2; k++) { r.Lines[k].Clear(); foreach (var q in r.Say[k]) if (!string.IsNullOrWhiteSpace(q.Text)) r.Lines[k].Add(tags.Replace(q.Text, "").Replace("\n", " ").Trim()); }
            Grown(r); Done(r); r.Stage = 0; r.Has = r.Lines[0].Count + r.Lines[1].Count > 0; Words(v, r);
        }

        static Asked Want(View v, Report r, SI.Core.TypedValue src, string path)
        {
            var q = new Asked { Path = path }; int turn = r.Turn;
            q.On = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { if (turn != r.Turn) return; try { q.Come = true; q.Raw = t; q.N = Number(t, float.NaN); q.Text = t == null || t.IsNull ? null : t.AsString(); } catch { } }));
            q.K = BindingUtils.Request(Net, BindingUtils.GetViewKey(v.Block), src, path, v.Block, q.On); return q;
        }
        static void Start(View v, Report r, float now)
        {
            Done(r); r.Since = now; r.Turn++; var src = Who(v); if (src == null || src.IsNull) { r.For = null; r.Has = false; Words(v, r); return; } foreach (string w in Wanted) r.Q[w] = Want(v, r, src, w); r.Stage = 1;
        }
        static Il2CppSystem.Collections.Generic.List<SI.Core.TypedValue> ListOf(Report r, string path) { try { return r.Q.TryGetValue(path, out var q) && q.Raw != null && !q.Raw.IsNull ? q.Raw.Get()?.TryCast<Il2CppSystem.Collections.Generic.List<SI.Core.TypedValue>>() : null; } catch { return null; } }
        static int Count(Report r, string from) { int n = 0; foreach (string s in new[] { "ProsList", "ConsList" }) { var l = ListOf(r, from + s); if (l != null) n += l.Count; } return n; }
        static void Items(View v, Report r, int k, string path) { var l = ListOf(r, path); if (l != null) for (int i = 0; i < l.Count && i < 40; i++) if (l[i] != null && !l[i].IsNull) r.Say[k].Add(Want(v, r, l[i], "ProConsLongString")); }
        static void Put(Asked q) { if (Ready(q.K)) try { var k = q.K; if (Net.Exists(ref k)) Net.Remove(ref k); } catch { } q.K = default; q.Raw = null; }
        // The lines go first, then the lists they came from.
        static void Done(Report r) { foreach (var s in r.Say) { foreach (var q in s) Put(q); s.Clear(); } foreach (var q in r.Trained) Put(q); r.Trained.Clear(); foreach (var q in r.Q.Values) Put(q); r.Q.Clear(); }
        static void Gone(Report r) { r.Turn++; Done(r); if (r.Game != null && r.Game.panel != null) Show(r.Game); r.Game = null; r.Foot.RemoveFromHierarchy(); r.Box.RemoveFromHierarchy(); r.Note.RemoveFromHierarchy(); }
        static void Show(VisualElement e) { e.style.visibility = StyleKeyword.Null; e.style.opacity = StyleKeyword.Null; }
        static void NoReport(View v) { if (!reports.TryGetValue(v.Panel.Pointer, out var r)) return; try { Gone(r); } catch { } reports.Remove(v.Panel.Pointer); }

        static void Values(Report r)
        {
            float N(string p) => r.Q.TryGetValue(p, out var q) ? q.N : float.NaN; string id = r.Q["UniqueId"].Text ?? ""; if (id != r.Id) { r.Id = id; r.Open = false; r.At = 0; r.Side = 0; }
            r.Feet = new Vector2(N(Wanted[1]), N(Wanted[2])); void One(Label l, float f) { l.text = f >= 1f ? Mathf.RoundToInt(f).ToString() : "–"; l.style.color = Shade(f >= 1f ? f : 10f); } One(r.Left, r.Feet.x); One(r.Right, r.Feet.y);
            // What the club has set itself, otherwise what the game reckons it would ask before anyone shows interest.
            float set = N(Wanted[3]), usual = N(Wanted[4]), m = set > 0f ? set : usual; r.Money = "–"; if (m > 0f) try { r.Money = FM.UI.ChartCurrencyVisualFunctionLibrary.TranslateCurrencyValue(m); } catch (Exception e) { Core.L.LogWarning("price: " + e.Message); } Covered(r);
        }
        // Where he was trained: the countries and the clubs the game counts for the homegrown rules. Some players have more than one of them.
        static void Grown(Report r)
        {
            var land = new List<string>(); var club = new List<string>(); foreach (var q in r.Trained) { string n = tags.Replace(q.Text ?? "", "").Trim(); var l = q.Club ? club : land; if (n != "" && n != "-" && !l.Contains(n)) l.Add(n); }
            Trained(r.Home, land); Trained(r.Club, club);
        }
        static void Trained(Label x, List<string> l) { x.text = l.Count == 0 ? "–" : string.Join("  |  ", l); x.style.fontSize = l.Count > 2 ? 11.5f : 13f; }
        static void Covered(Report r) { r.Price.text = r.Open ? r.Money : "눌러서 보기"; r.Price.style.color = r.Open ? Up : Theme.C(new Color(0.80f, 0.87f, 0.97f, 1f)); r.Cover.style.backgroundColor = r.Open ? new Color(0.30f, 0.60f, 1f, 0.10f) : new Color(0.30f, 0.60f, 1f, 0.22f); }

        // The numbers lie where the game shows its bars, which are put away as long as there are numbers to show.
        static void Feet(View v, Report r)
        {
            if (r.Game == null || r.Game.panel == null) r.Game = v.Attrs.Q("PlayerReportFootednessBlock", (string)null); var g = r.Game; bool known = g != null && r.Feet.x >= 1f && r.Feet.y >= 1f && !float.IsNaN(g.layout.width) && g.layout.width > 60f;
            var want = known ? DisplayStyle.Flex : DisplayStyle.None; if (r.Foot.style.display.keyword != StyleKeyword.Undefined || r.Foot.style.display.value != want) r.Foot.style.display = want; if (g != null) Veil(g, known); if (!known) return;
            var b = g.worldBound; var a = v.Layer.worldBound; float sc = a.width / v.Layer.layout.width; if (!(sc > 0.05f)) return; float y = (b.y - a.y) / sc, room = Edge + 12f + List + 6f - y; bool tight = room < 106f; if (tight) { y -= 4f; room += 4f; } Put(r.Foot, (b.x - a.x) / sc, y, b.width / sc, tight ? Mathf.Max(60f, room) : 104f); float line = tight ? Mathf.Clamp((room - 24f) / 3f, 14f, 20f) : 22f; foreach (var w in r.Rows) if (Off(w.style.height, line)) w.style.height = line;
            // A goalkeeper's column is fuller; the row of the price is lower there.
            float high = tight ? 19f : 32f, gap = tight ? 1f : 6f; if (Off(r.Cover.style.height, high)) r.Cover.style.height = high; if (Off(r.Cover.style.marginTop, gap)) r.Cover.style.marginTop = gap;
        }

        static Report Build(View v)
        {
            var r = new Report { Look = Theme.Seal }; var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f));
            var f = r.Foot = Flat(); f.name = "FMWindowsFoot"; f.style.display = DisplayStyle.None; string[] names = { "왼발", "오른발", "국가 홈그로운", "클럽 홈그로운" }; VisualElement row = null;
            for (int i = 0; i < 4; i++)
            {
                if (i != 1) { row = Flat(true); r.Rows.Add(row); f.Add(row); } var c = Flat(true); c.style.flexGrow = 1; c.style.flexBasis = 0; if (i == 0) c.style.marginRight = 14; row.Add(c); var n = Ui.Text(names[i], 13.5f); Tight(n); n.style.flexGrow = 1; n.style.flexShrink = 0; c.Add(n); Css.Apply(n);
                var x = Ui.Text("–", i < 2 ? 15 : 13.5f); Tight(x); x.style.flexShrink = i < 2 ? 0 : 1; if (i > 1) { x.style.marginLeft = 10; x.style.overflow = Overflow.Hidden; x.style.textOverflow = TextOverflow.Ellipsis; } x.style.unityTextAlign = TextAnchor.MiddleRight; c.Add(x); Css.Apply(x, true); if (i == 0) r.Left = x; else if (i == 1) r.Right = x; else if (i == 2) r.Home = x; else r.Club = x;
            }
            var p = r.Cover = Flat(true); p.name = "FMWindowsPrice"; p.pickingMode = PickingMode.Position; p.style.height = 34; p.style.marginTop = 8; p.style.paddingLeft = 10; p.style.paddingRight = 10; Ui.Radius(p, 6); f.Add(p);
            var h = Ui.Text("이적 시 요구 금액", 13); Tight(h); h.style.flexGrow = 1; h.style.color = grey; p.Add(h); Css.Apply(h); r.Price = Ui.Text("", 14); Tight(r.Price); r.Price.style.flexShrink = 0; p.Add(r.Price); Css.Apply(r.Price, true); v.Layer.hierarchy.Add(f);

            var o = r.Box = Flat(); o.name = "FMWindowsReport"; o.style.display = DisplayStyle.None; o.style.flexGrow = 1; var t = Flat(true); t.style.height = TabRow; t.style.flexShrink = 0; t.style.marginBottom = 8; o.Add(t);
            for (int i = 0; i < 2; i++) { var b = new VisualElement { name = "FMWindowsSay" + i, pickingMode = PickingMode.Position }; b.style.flexGrow = 1; b.style.flexBasis = 0; b.style.height = TabRow; if (i == 0) b.style.marginRight = 6; b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center; Ui.Radius(b, 8); var l = Ui.Text("", 14); b.Add(l); Css.Apply(l, true); r.Tab[i] = b; t.Add(b); }
            var w = r.View = new VisualElement { name = "FMWindowsSayings", pickingMode = PickingMode.Position }; w.style.flexGrow = 1; w.style.flexBasis = 0; w.style.overflow = Overflow.Hidden; o.Add(w); r.Inner = Flat(); r.Inner.style.position = Position.Absolute; r.Inner.style.left = 0; r.Inner.style.right = 24; r.Inner.style.top = 0; w.Add(r.Inner);
            r.Bar = Flat(); r.Bar.style.position = Position.Absolute; r.Bar.style.right = 0; r.Bar.style.width = 3; r.Bar.style.backgroundColor = Theme.Accent; Ui.Radius(r.Bar, 2); w.Add(r.Bar); v.Points.Add(o); r.Note = Ui.Text("보고서를 받지 못해 능력치로 대신 표시합니다", 12); r.Note.name = "FMWindowsNote"; Tight(r.Note); r.Note.style.height = 18; r.Note.style.flexShrink = 0; r.Note.style.color = grey; r.Note.style.display = DisplayStyle.None; v.Points.Add(r.Note); Css.Apply(r.Note); Covered(r); return r;
        }
        // Nothing of the player before is left to be seen while the answers about the next one are on their way.
        static void Wait(View v, Report r) { r.Price.text = r.Home.text = r.Club.text = "…"; for (int i = 0; i < v.Points.hierarchy.childCount; i++) v.Points.hierarchy[i].style.display = DisplayStyle.None; }
        // Without a report (a player nobody has scouted) the highest and lowest attributes stay.
        static void Words(View v, Report r)
        {
            r.Box.style.display = r.Has ? DisplayStyle.Flex : DisplayStyle.None; for (int i = 0; i < v.Points.hierarchy.childCount; i++) { var e = v.Points.hierarchy[i]; if (e.Pointer != r.Box.Pointer) e.style.display = r.Has ? DisplayStyle.None : DisplayStyle.Flex; } if (!r.Has) return;
            for (int k = 0; k < 2; k++) { bool on = k == r.Side; r.Tab[k].style.backgroundColor = on ? Theme.Accent : new Color(0.30f, 0.60f, 1f, 0.12f); var l = r.Tab[k].hierarchy[0].Cast<Label>(); l.text = (k == 0 ? "장점 " : "단점 ") + r.Lines[k].Count; l.style.color = on ? Color.white : k == 0 ? Up : Down; }
            r.Inner.Clear(); var ink = r.Side == 0 ? Up : Down;
            foreach (string s in r.Lines[r.Side]) { var l = Ui.Text(s, 13); l.enableRichText = false; var y = l.style; y.whiteSpace = WhiteSpace.Normal; y.unityTextAlign = TextAnchor.UpperLeft; y.marginTop = 0; y.marginLeft = 0; y.marginRight = 0; y.marginBottom = 4; y.paddingTop = 3; y.paddingBottom = 3; y.paddingLeft = 9; y.paddingRight = 6; y.borderLeftWidth = 3; y.borderLeftColor = ink; y.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.10f); Ui.Radius(l, 4); r.Inner.Add(l); Css.Apply(l); }
        }
        // The list is moved by hand: the wheel over it, a thin line at the right shows where one is.
        static void Roll(Report r)
        {
            if (!r.Has || r.View.panel == null) return; float all = r.Inner.layout.height, room = r.View.layout.height; if (float.IsNaN(all) || float.IsNaN(room) || room < 20f) return; float most = Mathf.Max(0f, all - room);
            var m = Mouse.current; float w = m == null ? 0f : m.scroll.ReadValue().y; if (w != 0f && most > 0f) { var at = m.position.ReadValue(); if (r.View.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(r.View.panel, new Vector2(at.x, Screen.height - at.y)))) r.At -= Mathf.Sign(w) * 44f; }
            r.At = Mathf.Clamp(r.At, 0f, most); if (Off(r.Inner.style.top, -r.At)) r.Inner.style.top = -r.At; float bar = most > 0f ? Mathf.Max(18f, room * room / all) : 0f, y = most > 0f ? (room - bar) * r.At / most : 0f; if (Off(r.Bar.style.height, bar)) r.Bar.style.height = bar; if (Off(r.Bar.style.top, y)) r.Bar.style.top = y;
        }
        static bool Pressed(VisualElement hit)
        {
            foreach (var v in views) if (reports.TryGetValue(v.Panel.Pointer, out var r))
                {
                    if (hit.Pointer == r.Cover.Pointer) { r.Open = !r.Open; Covered(r); return true; }
                    for (int k = 0; k < 2; k++) if (hit.Pointer == r.Tab[k].Pointer) { r.Side = k; r.At = 0; Words(v, r); return true; }
                }
            return false;
        }
        // For testing without a mouse.
        public static string Reveal(int what) { string w = ""; foreach (var v in views) if (reports.TryGetValue(v.Panel.Pointer, out var r)) { if (what == 2) Pressed(r.Cover); else if (what < 2) Pressed(r.Tab[what]); w += r.Id + " feet " + r.Feet.x + "/" + r.Feet.y + " open " + r.Open + " report " + r.Lines[0].Count + "/" + r.Lines[1].Count + " stage " + r.Stage + " asked " + r.Q.Count + "\n"; } return w; }
    }
}
