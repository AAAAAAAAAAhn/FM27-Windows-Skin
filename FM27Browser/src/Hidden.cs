using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SI.Bindable;

namespace FM27Browser
{
    // The second tab of the player screen: attributes the game keeps to itself. They are asked for the way the game's own screens ask
    // for the others (reading only); what the game does not know about a player comes back as a range or not at all.
    public static partial class Player
    {
        static readonly (string Id, string Name, string Note, bool Low)[] Play = {
            ("Consistency", "일관성", "경기마다 제 실력을 내는 정도", false), ("ImportantMatches", "중요한 경기", "큰 경기에서 힘을 내는 정도", false), ("Versatility", "다재다능함", "낯선 포지션에 적응하는 정도", false),
            ("InjuryProneness", "부상 빈도", "낮을수록 잘 다치지 않음", true), ("Dirtiness", "거친 플레이", "낮을수록 깨끗한 플레이", true) };
        static readonly (string Id, string Name, string Note, bool Low)[] Mind = {
            ("AttributeProfessionalism", "프로 의식", "훈련 태도와 자기 관리", false), ("AttributeAmbition", "야망", "더 높은 곳을 향한 욕심", false), ("AttributePressure", "압박감 대처", "부담스러운 상황을 견디는 힘", false), ("AttributeTemperament", "감정 조절", "화를 참고 침착함을 지키는 힘", false),
            ("AttributeLoyalty", "충성심", "구단에 대한 애착", false), ("AttributeAdaptability", "적응력", "새 나라와 환경에 적응하는 힘", false), ("AttributeSportsmanship", "스포츠맨십", "정정당당한 태도", false), ("AttributeControversy", "논란 유발", "낮을수록 말썽이 적음", true) };

        class Line { public string Id; public bool Low; public string Name; public Label Num; public VisualElement Fill; public Bindings.Key Min, Max; public Bindings.ValueChangedCallback OnMin, OnMax; public float A = -1, B = -1, GotA = -1, GotB = -1; }
        // Single numbers about the player: ability (of 200) and the state of the body.
        class Stat { public string Id; public Label Num; public Bindings.Key K; public Bindings.ValueChangedCallback On; public float Got = float.NaN; public string Unit; }
        class Page
        {
            public VisualElement Tabs, Body; public VisualElement[] Tab = new VisualElement[2]; public readonly List<Line> Lines = new List<Line>(); public string For; public bool Waiting; public int Turn; public float Since, Next; public string Look;
            public VisualElement Good, Weak; public Label Kind; public readonly List<Stat> Stats = new List<Stat>(); public VisualElement Now, Room; public Label Left;
        }
        static readonly Dictionary<IntPtr, Page> pages = new Dictionary<IntPtr, Page>(); static bool hiddenTab;
        const float TabRow = 30f;

        static BindingSubsystem Net => SI.Core.GameSubsystems.Get<BindingSubsystem>();
        static Bindings.Node NodeAt(Bindings.Key k) => Net.GetNode(ref k)?.TryCast<Bindings.Node>();
        static bool Ready(Bindings.Key k) => k.IsValid();

        static void Hidden(View v, float w, float h)
        {
            var frame = v.Attrs.hierarchy.parent; if (frame == null) return; string look = Theme.Mode;
            if (!pages.TryGetValue(v.Panel.Pointer, out var g) || g.Tabs.panel == null || g.Look != look) { if (g != null) { g.Tabs.RemoveFromHierarchy(); g.Body.RemoveFromHierarchy(); Drop(g); } g = Make(frame); g.Look = look; pages[v.Panel.Pointer] = g; Mark2(g); }
            Put(g.Tabs, 14f, 8f, 300f, TabRow); Put(g.Body, 14f, 8f + TabRow + 10f, w, h - TabRow - 32f);
            g.Body.style.display = hiddenTab ? DisplayStyle.Flex : DisplayStyle.None; var vis = hiddenTab ? Visibility.Hidden : Visibility.Visible;
            foreach (var e in new[] { v.Attrs, v.Roles, v.Chart }) if (e.style.visibility.keyword != StyleKeyword.Undefined || e.style.visibility.value != vis) e.style.visibility = vis;
            float now = Time.realtimeSinceStartup; if (!hiddenTab || now < g.Next) return; g.Next = now + 0.25f;
            if (v.Seen != null && g.For != v.Seen) { g.For = v.Seen; Ask(v, g); } if (g.Waiting) Read(g, now); else if (g.For != null && now - g.Since > 8f) Again(v, g);
        }

        // Which tab was pressed. Only a press on the tab itself counts, not on something lying over it.
        static void Press(VisualElement root)
        {
            var m = Mouse.current; if (m == null || !m.leftButton.wasPressedThisFrame || pages.Count == 0) return; var at = m.position.ReadValue(); var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(at.x, Screen.height - at.y));
            var hit = root.panel.Pick(p); if (hit == null) return; foreach (var g in pages.Values) for (int i = 0; i < 2; i++) if (g.Tab[i].panel != null && (hit.Pointer == g.Tab[i].Pointer)) { hiddenTab = i == 1; foreach (var x in pages.Values) { Mark2(x); x.Next = 0; } return; }
        }

        public static void Tab(bool on) { hiddenTab = on; foreach (var x in pages.Values) { Mark2(x); x.Next = 0; } }
        static void Mark2(Page g) { for (int i = 0; i < 2; i++) { bool on = (i == 1) == hiddenTab; g.Tab[i].style.backgroundColor = on ? Theme.Accent : new Color(0.30f, 0.60f, 1f, 0.12f); g.Tab[i].hierarchy[0].style.color = on ? Color.white : Theme.C(new Color(0.80f, 0.87f, 0.97f, 1f)); } }

        static void Ask(View v, Page g)
        {
            Drop(g); foreach (var l in g.Lines) { l.A = l.B = -1; Show(l); } foreach (var t in g.Stats) t.Got = float.NaN; Figures(g);
            var src = Who(v); if (src == null || src.IsNull) { g.For = null; return; } int turn = ++g.Turn; Stats(v, g, src);
            foreach (var l in g.Lines)
            {
                var x = l; l.OnMin = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { if (turn == g.Turn) x.GotA = Number(t, x.GotA); }));
                l.OnMax = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { if (turn == g.Turn) x.GotB = Number(t, x.GotB); }));
                l.GotA = l.GotB = -1; l.Min = BindingUtils.Request(Net, src, l.Id + ".AttributeMinValue", v.Block, l.OnMin); l.Max = BindingUtils.Request(Net, src, l.Id + ".AttributeMaxValue", v.Block, l.OnMax);
            }
            g.Waiting = true; g.Since = Time.realtimeSinceStartup;
        }
        static SI.Core.TypedValue Who(View v) { for (var q = NodeAt(BindingUtils.GetViewKey(v.Block)); q != null; q = q.Parent) for (var c = q.FirstChild; c != null; c = c.NextSibling) if (c.Name == "Person") return c.Value; return null; }
        static void Stats(View v, Page g, SI.Core.TypedValue src)
        {
            int turn = g.Turn; foreach (var t in g.Stats) { var x = t; t.On = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, a) => { if (turn == g.Turn) x.Got = Number(a, x.Got); })); t.K = BindingUtils.Request(Net, src, t.Id, v.Block, t.On); }
        }
        // The state of the body changes from day to day while the screen stays open, so those numbers are asked for again now and then.
        static void Again(View v, Page g) { var src = Who(v); g.Since = Time.realtimeSinceStartup; if (src == null || src.IsNull) return; Drop(g); g.Turn++; Stats(v, g, src); g.Waiting = true; }
        static void Figures(Page g)
        {
            foreach (var t in g.Stats) t.Num.text = float.IsNaN(t.Got) ? "–" : Mathf.RoundToInt(t.Got) + t.Unit; float a = g.Stats[0].Got, b = g.Stats[1].Got; bool known = a > 0 && b > 0;
            g.Now.style.width = new StyleLength(new Length(a > 0 ? Mathf.Clamp01(a / 200f) * 100f : 0f, LengthUnit.Percent)); g.Room.style.width = new StyleLength(new Length(b > 0 ? Mathf.Clamp01(b / 200f) * 100f : 0f, LengthUnit.Percent));
            g.Left.text = !known ? "200점 만점" : b - a >= 1f ? "200점 만점 · 성장 여유 " + Mathf.RoundToInt(b - a) : "200점 만점 · 잠재 능력에 도달";
        }
        // The game calls back with the answer; when all are in, the questions are put away.
        static float Number(SI.Core.TypedValue t, float was) { try { return t != null && !t.IsNull && float.TryParse(t.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : was; } catch { return was; } }
        static void Read(Page g, float now)
        {
            bool all = true; foreach (var t in g.Stats) if (float.IsNaN(t.Got)) all = false; Figures(g); foreach (var l in g.Lines) { float a = l.GotA, b = l.GotB; if (a < 0 || b < 0) { if (Ready(l.Min)) all = false; if (a < 0 && b < 0) continue; } l.A = a < 0 ? b : a; l.B = b < 0 ? a : b; Show(l); }
            Summary(g); if (all || now - g.Since > 4f) { g.Waiting = false; Drop(g); }
        }
        static void Drop(Page g) { foreach (var t in g.Stats) { if (Ready(t.K)) try { var q = t.K; if (Net.Exists(ref q)) Net.Remove(ref q); } catch { } t.K = default; } foreach (var l in g.Lines) { foreach (var k in new[] { l.Min, l.Max }) if (Ready(k)) try { var q = k; if (Net.Exists(ref q)) Net.Remove(ref q); } catch { } l.Min = default; l.Max = default; } }

        static Color Shade(float good) => good >= 14.5f ? Up : good >= 9.5f ? Theme.Accent : good >= 6.5f ? Down : Theme.C(new Color(1f, 0.42f, 0.42f, 1f));
        static float GoodOf(Line l) { float m = (l.A + l.B) / 2f; return l.Low ? 21f - m : m; }
        static void Show(Line l)
        {
            bool known = l.A >= 1f && l.B >= 1f; l.Num.text = !known ? "–" : Mathf.Abs(l.A - l.B) < 0.5f ? Mathf.RoundToInt(l.A).ToString() : Mathf.RoundToInt(l.A) + "–" + Mathf.RoundToInt(l.B);
            var c = known ? Shade(GoodOf(l)) : Theme.C(new Color(0.60f, 0.68f, 0.80f, 1f)); l.Num.style.color = c; l.Fill.style.backgroundColor = c; l.Fill.style.width = new StyleLength(new Length(known ? Mathf.Clamp01((l.A + l.B) / 40f) * 100f : 0f, LengthUnit.Percent));
        }
        static void Summary(Page g)
        {
            var k = g.Lines.FindAll(l => l.A >= 1f && l.B >= 1f); for (int i = 0; i < 3; i++) foreach (var box in new[] { g.Good, g.Weak }) box.hierarchy[i + 1].style.visibility = k.Count < 6 ? Visibility.Hidden : StyleKeyword.Null; if (k.Count < 6) { g.Kind.text = "이 선수에 대해 알려진 것이 적습니다"; return; }
            k.Sort((a, b) => GoodOf(b).CompareTo(GoodOf(a))); void Set(VisualElement r, Line l) { r.hierarchy[0].Cast<Label>().text = l.Name; var n = r.hierarchy[1].Cast<Label>(); n.text = l.Num.text; n.style.color = Shade(GoodOf(l)); }
            for (int i = 0; i < 3; i++) { Set(g.Good.hierarchy[i + 1], k[i]); Set(g.Weak.hierarchy[i + 1], k[k.Count - 1 - i]); }
            float mean = 0; foreach (var l in k) mean += GoodOf(l) / k.Count; g.Kind.text = mean >= 14f ? "믿고 맡길 수 있는 선수" : mean >= 11.5f ? "대체로 안정적인 선수" : mean >= 9f ? "장단점이 뚜렷한 선수" : "관리가 필요한 선수";
        }

        static VisualElement Flat(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static Page Make(VisualElement frame)
        {
            var g = new Page(); g.Tabs = new VisualElement { name = "FMWindowsTabs", pickingMode = PickingMode.Ignore }; g.Tabs.style.flexDirection = FlexDirection.Row;
            for (int i = 0; i < 2; i++) { var b = new VisualElement { name = "FMWindowsTab" + i, pickingMode = PickingMode.Position }; b.style.width = i == 0 ? 96 : 128; b.style.marginRight = 6; b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center; Desk.Radius(b, 8); var t = Bar.Text(i == 0 ? "능력치" : "히든 능력치", 14); b.Add(t); Css.Apply(t, true); g.Tab[i] = b; g.Tabs.Add(b); }
            var body = Flat(true); g.Body = body; body.name = "FMWindowsHidden"; body.style.alignItems = Align.Stretch;
            var left = Flat(); left.style.flexGrow = 1; left.style.flexBasis = 0; left.style.marginRight = 14; body.Add(left); var right = Flat(); right.style.flexGrow = 1; right.style.flexBasis = 0; body.Add(right);
            Card(g, left, "경기 성향", Play); Ability(g, right); Card(g, right, "성격", Mind).style.flexGrow = 1;
            var sum = Box(left, null); sum.style.marginTop = 14; sum.style.flexGrow = 1; g.Kind = Bar.Text("", 18); g.Kind.style.marginBottom = 10; sum.Add(g.Kind); Css.Apply(g.Kind, true); var cols = Flat(true); cols.style.alignItems = Align.FlexStart; sum.Add(cols); g.Good = Top(cols, "믿을 수 있는 점", Up, true); g.Weak = Top(cols, "주의할 점", Down, false);
            var foot = Bar.Text("게임이 알려 주는 값입니다. 다 알지 못하는 선수는 범위나 –로 나옵니다.", 11.5f); foot.style.color = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); foot.style.marginTop = StyleKeyword.Auto; foot.style.whiteSpace = WhiteSpace.Normal; sum.Add(foot); Css.Apply(foot);
            frame.Add(g.Tabs); frame.Add(body); return g;
        }
        static void Ability(Page g, VisualElement to)
        {
            var c = Box(to, null); c.style.marginBottom = 14; var top = Flat(true); top.style.alignItems = Align.FlexEnd; c.Add(top); var pale = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f));
            Label Big(string name, string id, Color ink) { var col = Flat(); col.style.marginRight = 30; top.Add(col); var h = Bar.Text(name, 12.5f); h.style.color = pale; col.Add(h); Css.Apply(h, true); var n = Bar.Text("–", 28); n.style.color = ink; n.style.height = 34; n.style.paddingTop = 0; n.style.paddingBottom = 0; col.Add(n); Css.Apply(n, true); g.Stats.Add(new Stat { Id = id, Num = n, Unit = "" }); return n; }
            Big("현재 능력", "PlayerCurrentAbility", Theme.Accent); Big("잠재 능력", "PlayerPotentialAbility", Up); g.Left = Bar.Text("", 12); g.Left.style.color = pale; g.Left.style.marginLeft = StyleKeyword.Auto; g.Left.style.marginBottom = 5; top.Add(g.Left); Css.Apply(g.Left);
            var track = Flat(); track.style.height = 8; track.style.marginTop = 6; track.style.marginBottom = 10; track.style.backgroundColor = new Color(0.45f, 0.60f, 0.85f, 0.24f); Desk.Radius(track, 4); c.Add(track);
            VisualElement Fill(Color k) { var f = Flat(); var s = f.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.bottom = 0; s.backgroundColor = k; Desk.Radius(f, 4); track.Add(f); return f; }
            var up = Up; g.Room = Fill(new Color(up.r, up.g, up.b, 0.42f)); g.Now = Fill(Theme.Accent);
            var row = Flat(true); row.style.justifyContent = Justify.SpaceBetween; c.Add(row); foreach (var x in new[] { ("컨디션", "Condition", "%"), ("경기 감각", "Sharpness", "%"), ("피로도", "Fatigue", "") }) { var p = Flat(true); row.Add(p); var h = Bar.Text(x.Item1, 12.5f); h.style.color = pale; h.style.marginRight = 6; p.Add(h); Css.Apply(h); var n = Bar.Text("–", 15); p.Add(n); Css.Apply(n, true); g.Stats.Add(new Stat { Id = x.Item2, Num = n, Unit = x.Item3 }); }
        }
        static VisualElement Box(VisualElement to, string title)
        {
            var c = Flat(); var s = c.style; s.backgroundColor = Theme.Light ? new Color(1f, 1f, 1f, 0.42f) : new Color(0.45f, 0.68f, 1f, 0.07f); Desk.Radius(c, 12); Desk.Pad(c, 16, 12); s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 1; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = Theme.Line; to.Add(c);
            if (title != null) { var t = Bar.Text(title, 15); t.style.marginBottom = 6; c.Add(t); Css.Apply(t, true); } return c;
        }
        static VisualElement Card(Page g, VisualElement to, string title, (string Id, string Name, string Note, bool Low)[] list)
        {
            var c = Box(to, title); foreach (var x in list)
            {
                var r = Flat(true); r.style.height = 52; r.style.borderTopWidth = 1; r.style.borderTopColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.14f)); c.Add(r); var words = Flat(); words.style.flexGrow = 1; words.style.flexBasis = 0; words.style.justifyContent = Justify.Center; r.Add(words);
                var n = Bar.Text(x.Name, 14.5f); var d = Bar.Text(x.Note, 11.5f); d.style.color = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); foreach (var y in new[] { n, d }) { y.style.paddingTop = 0; y.style.paddingBottom = 0; y.style.marginTop = 0; y.style.marginBottom = 0; } n.style.height = 20; d.style.height = 17; words.Add(n); words.Add(d); Css.Apply(n, true); Css.Apply(d);
                var track = Flat(); track.style.width = 104; track.style.height = 6; track.style.flexShrink = 0; track.style.marginLeft = 10; track.style.backgroundColor = new Color(0.45f, 0.60f, 0.85f, 0.24f); Desk.Radius(track, 3); var fill = Flat(); fill.style.height = 6; Desk.Radius(fill, 3); track.Add(fill); r.Add(track);
                var num = Bar.Text("–", 17); num.style.width = 54; num.style.flexShrink = 0; num.style.unityTextAlign = TextAnchor.MiddleRight; r.Add(num); Css.Apply(num, true); g.Lines.Add(new Line { Id = x.Id, Low = x.Low, Name = x.Name, Num = num, Fill = fill });
            }
            return c;
        }
        static VisualElement Top(VisualElement to, string title, Color c, bool gap)
        {
            var col = Flat(); col.style.flexGrow = 1; col.style.flexBasis = 0; if (gap) col.style.marginRight = 14; to.Add(col); var h = Bar.Text(title, 12.5f); h.style.color = c; h.style.marginBottom = 5; col.Add(h); Css.Apply(h, true);
            for (int i = 0; i < 3; i++) { var r = Flat(true); r.style.justifyContent = Justify.SpaceBetween; r.style.height = 27; r.style.marginBottom = 3; r.style.paddingLeft = 10; r.style.paddingRight = 10; r.style.borderLeftWidth = 3; r.style.borderLeftColor = c; r.style.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.10f); Desk.Radius(r, 5); var n = Bar.Text("", 13); var a = Bar.Text("", 14); a.style.flexShrink = 0; r.Add(n); r.Add(a); col.Add(r); Css.Apply(n); Css.Apply(a, true); }
            return col;
        }
        static void Forget(View v) { if (!pages.TryGetValue(v.Panel.Pointer, out var g)) return; try { Drop(g); g.Tabs.RemoveFromHierarchy(); g.Body.RemoveFromHierarchy(); foreach (var e in new[] { v.Attrs, v.Roles }) e.style.visibility = StyleKeyword.Null; } catch { } pages.Remove(v.Panel.Pointer); }
    }
}