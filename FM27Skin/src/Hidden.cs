using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SI.Bindable;

namespace FM27Browser
{
    // The second tab of the chart's place on the player screen: ability and the attributes the game keeps to itself, names and numbers only. They are asked for the way the game's own screens ask
    // for the others (reading only); what the game does not know about a player comes back as a range or not at all.
    public static partial class Player
    {
        static readonly (string Id, string Name, bool Low)[] Play = {
            ("Consistency", "꾸준함", false), ("ImportantMatches", "중요 경기", false), ("Versatility", "다재다능", false),
            ("InjuryProneness", "부상 빈도", true), ("Dirtiness", "더티 플레이", true) };
        static readonly (string Id, string Name, bool Low)[] Mind = {
            ("AttributeProfessionalism", "프로 의식", false), ("AttributeAmbition", "포부", false), ("AttributePressure", "압박감 대처", false), ("AttributeTemperament", "참을성", false),
            ("AttributeLoyalty", "의리", false), ("AttributeAdaptability", "적응력", false), ("AttributeSportsmanship", "스포츠맨십", false), ("AttributeControversy", "논쟁성", true) };

        class Line { public string Id; public bool Low; public string Name; public Label Num; public VisualElement Row; public Bindings.Key Min, Max; public Bindings.ValueChangedCallback OnMin, OnMax; public float A = -1, B = -1, GotA = -1, GotB = -1; }
        // Single numbers about the player: ability (of 200).
        class Stat { public string Id; public Label Num; public Bindings.Key K; public Bindings.ValueChangedCallback On; public float Got = float.NaN; }
        class Page
        {
            public bool Mute; public VisualElement Tabs, Body; public Label Why; public VisualElement[] Tab = new VisualElement[2]; public readonly List<Line> Lines = new List<Line>(); public string For; public Asking.Q Who; public bool Waiting; public int Turn; public float Since, Next; public string Look;
            public readonly List<Stat> Stats = new List<Stat>();
        }
        static readonly Dictionary<IntPtr, Page> pages = new Dictionary<IntPtr, Page>(); static bool hiddenTab;
        const float TabRow = 30f;

        static BindingSubsystem Net => SI.Core.GameSubsystems.Get<BindingSubsystem>();
        static Bindings.Node NodeAt(Bindings.Key k) => Net.GetNode(ref k)?.TryCast<Bindings.Node>();
        static bool Ready(Bindings.Key k) => k.IsValid();

        static void Hidden(View v, float x, float y, float w, float h)
        {
            var frame = v.Layer; string look = Theme.Seal;
            if (!pages.TryGetValue(v.Panel.Pointer, out var g) || g.Tabs.panel == null || g.Look != look) { if (g != null) { g.Tabs.RemoveFromHierarchy(); g.Body.RemoveFromHierarchy(); Drop(g); } g = Make(frame); g.Look = look; pages[v.Panel.Pointer] = g; Mark2(g); }
            Put(g.Tabs, x, y, w, TabRow); Put(g.Body, x, y + TabRow + 10f, w, h - TabRow - 10f); float line = Mathf.Clamp((h - TabRow - 10f - 62f) / 7f, 19f, 28f); foreach (var q in g.Lines) if (Off(q.Row.style.height, line)) q.Row.style.height = line; g.Body.style.display = hiddenTab ? DisplayStyle.Flex : DisplayStyle.None;
            float now = Time.realtimeSinceStartup; if (!hiddenTab || now < g.Next) return; g.Next = now + 0.25f;
            if (v.Seen != null && g.For != v.Seen) { g.For = v.Seen; Ask(v, g); } if (g.Waiting) Read(g, now); else if (g.Mute) Silent(v, g, now); if (g.Waiting) { } else if (g.For != null && now - g.Since > 8f) Again(v, g);
        }

        // Which tab was pressed. Only a press on the tab itself counts, not on something lying over it.
        static void Press(VisualElement root)
        {
            var m = Mouse.current; if (m == null || !m.leftButton.wasPressedThisFrame || pages.Count == 0) return; var at = m.position.ReadValue(); var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(at.x, Screen.height - at.y));
            var hit = root.panel.Pick(p); if (hit == null || Pressed(hit) || Swapped(hit)) return; foreach (var g in pages.Values) for (int i = 0; i < 2; i++) if (g.Tab[i].panel != null && (hit.Pointer == g.Tab[i].Pointer)) { hiddenTab = i == 1; foreach (var x in pages.Values) { Mark2(x); x.Next = 0; } return; }
        }

        public static void Tab(bool on) { hiddenTab = on; foreach (var x in pages.Values) { Mark2(x); x.Next = 0; } }
        static void Mark2(Page g) { for (int i = 0; i < 2; i++) { bool on = (i == 1) == hiddenTab; g.Tab[i].style.backgroundColor = on ? Theme.Accent : new Color(0.30f, 0.60f, 1f, 0.12f); g.Tab[i].hierarchy[0].style.color = on ? Color.white : Theme.C(new Color(0.80f, 0.87f, 0.97f, 1f)); } }

        static void Ask(View v, Page g)
        {
            Drop(g); g.Mute = false; foreach (var l in g.Lines) { l.A = l.B = -1; Show(l); } foreach (var t in g.Stats) t.Got = float.NaN; Figures(g);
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
        // The numbers may change while the screen stays open, so they are asked for again now and then.
        static void Again(View v, Page g) { var src = Who(v); g.Since = Time.realtimeSinceStartup; if (src == null || src.IsNull) return; Drop(g); g.Turn++; Stats(v, g, src); g.Waiting = true; }
        static void Figures(Page g) { foreach (var t in g.Stats) t.Num.text = float.IsNaN(t.Got) ? "–" : Mathf.RoundToInt(t.Got).ToString(); }
        // The game calls back with the answer; when all are in, the questions are put away.
        static float Number(SI.Core.TypedValue t, float was) { try { return t != null && !t.IsNull && float.TryParse(t.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : was; } catch { return was; } }
        static void Read(Page g, float now)
        {
            bool all = true; foreach (var t in g.Stats) if (float.IsNaN(t.Got)) all = false; Figures(g); if (!g.Mute) foreach (var l in g.Lines) { float a = l.GotA, b = l.GotB; if (a < 0 || b < 0) { if (Ready(l.Min)) all = false; if (a < 0 && b < 0) continue; } l.A = a < 0 ? b : a; l.B = b < 0 ? a : b; Show(l); }
            if (all || now - g.Since > 4f)
            {
                // The game gives none of them in a career that does not allow its editor.
                g.Waiting = false; bool mute = g.Mute || Secret.Always || g.Lines.TrueForAll(l => l.A < 1f) && g.Stats.TrueForAll(t => float.IsNaN(t.Got)); g.Mute = mute; Drop(g); if (!mute) g.Why.style.display = DisplayStyle.None;
            }
        }
        // Then they are looked up where the game keeps them.
        static void Silent(View v, Page g, float now)
        {
            if (g.Who == null) { var src = Who(v); if (src != null && !src.IsNull) g.Who = Asking.Ask(v.Block, src, "UniqueId"); return; } if (!double.TryParse(g.Who.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double id)) return;
            var s = Secret.Get((uint)id, now); g.Why.style.display = s == null ? DisplayStyle.Flex : DisplayStyle.None; g.Why.text = Secret.Busy ? "값을 찾는 중…" : NoWord; if (s == null) return;
            foreach (var t in g.Stats) t.Got = t.Id == "PlayerCurrentAbility" ? s.Now : s.Most; Figures(g); foreach (var l in g.Lines) if (s.Of.TryGetValue(l.Id, out int n)) { l.A = l.B = n; Show(l); }
        }
        const string NoWord = "게임 내 에디터 사용을 허용한 커리어에서만 나옵니다";
        static void Drop(Page g) { Asking.Drop(g.Who); g.Who = null; foreach (var t in g.Stats) { if (Ready(t.K)) try { var q = t.K; if (Net.Exists(ref q)) Net.Remove(ref q); } catch { } t.K = default; } foreach (var l in g.Lines) { foreach (var k in new[] { l.Min, l.Max }) if (Ready(k)) try { var q = k; if (Net.Exists(ref q)) Net.Remove(ref q); } catch { } l.Min = default; l.Max = default; } }

        // The bright accent is too pale for thin figures on a light ground.
        static Color Blue => Theme.Light ? new Color(0.08f, 0.33f, 0.62f, 1f) : Theme.Accent;
        static Color Shade(float good) => good >= 14.5f ? Up : good >= 9.5f ? Blue : good >= 6.5f ? Down : Theme.C(new Color(1f, 0.42f, 0.42f, 1f));
        static float GoodOf(Line l) { float m = (l.A + l.B) / 2f; return l.Low ? 21f - m : m; }
        static void Show(Line l)
        {
            bool known = l.A >= 1f && l.B >= 1f; l.Num.text = !known ? "–" : Mathf.Abs(l.A - l.B) < 0.5f ? Mathf.RoundToInt(l.A).ToString() : Mathf.RoundToInt(l.A) + "–" + Mathf.RoundToInt(l.B);
            var c = known ? Shade(GoodOf(l)) : Theme.C(new Color(0.60f, 0.68f, 0.80f, 1f)); l.Num.style.color = c;
        }
        static VisualElement Flat(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static Page Make(VisualElement frame)
        {
            var g = new Page(); g.Tabs = new VisualElement { name = "FMWindowsTabs", pickingMode = PickingMode.Ignore }; g.Tabs.style.flexDirection = FlexDirection.Row;
            for (int i = 0; i < 2; i++) { var b = new VisualElement { name = "FMWindowsTab" + i, pickingMode = PickingMode.Position }; b.style.flexGrow = 1; b.style.flexBasis = 0; if (i == 0) b.style.marginRight = 6; b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center; Ui.Radius(b, 8); var t = Ui.Text(i == 0 ? "능력 그래프" : "히든 능력치", 14); b.Add(t); Css.Apply(t, true); g.Tab[i] = b; g.Tabs.Add(b); }
            var body = g.Body = Flat(); body.name = "FMWindowsHidden"; g.Why = Ui.Text(NoWord, 12.5f); g.Why.style.display = DisplayStyle.None; g.Why.style.color = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); body.Add(g.Why); var top = Flat(true); top.style.marginBottom = 8; body.Add(top); Big(g, top, "현재 능력", "PlayerCurrentAbility", Blue, true); Big(g, top, "잠재 능력", "PlayerPotentialAbility", Up, false);
            var cols = Flat(true); cols.style.alignItems = Align.FlexStart; body.Add(cols); var all = new List<(string Id, string Name, bool Low)>(Play); all.AddRange(Mind); int half = (all.Count + 1) / 2;
            for (int k = 0; k < 2; k++) { var col = Flat(); col.style.flexGrow = 1; col.style.flexBasis = 0; if (k == 0) col.style.marginRight = 14; cols.Add(col); for (int i = k * half; i < Mathf.Min(all.Count, (k + 1) * half); i++) Row(g, col, all[i]); }
            frame.Add(g.Tabs); frame.Add(body); return g;
        }
        static void Tight(Label t) { var s = t.style; s.paddingTop = 0; s.paddingBottom = 0; s.paddingLeft = 0; s.paddingRight = 0; s.marginTop = 0; s.marginBottom = 0; s.marginLeft = 0; s.marginRight = 0; }
        static void Big(Page g, VisualElement to, string name, string id, Color ink, bool gap)
        {
            var c = Flat(); c.style.flexGrow = 1; c.style.flexBasis = 0; if (gap) c.style.marginRight = 14; to.Add(c); var h = Ui.Text(name, 12.5f); Tight(h); h.style.height = 18; h.style.color = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f)); c.Add(h); Css.Apply(h, true);
            var n = Ui.Text("–", 26); Tight(n); n.style.height = 32; n.style.color = ink; c.Add(n); Css.Apply(n, true); g.Stats.Add(new Stat { Id = id, Num = n });
        }
        static void Row(Page g, VisualElement to, (string Id, string Name, bool Low) x)
        {
            var r = Flat(true); r.style.height = 28; r.style.borderTopWidth = 1; r.style.borderTopColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.14f)); to.Add(r); var n = Ui.Text(x.Name, 13.5f); Tight(n); n.style.flexGrow = 1; r.Add(n); Css.Apply(n);
            var num = Ui.Text("–", 15); Tight(num); num.style.flexShrink = 0; num.style.unityTextAlign = TextAnchor.MiddleRight; r.Add(num); Css.Apply(num, true); g.Lines.Add(new Line { Id = x.Id, Low = x.Low, Name = x.Name, Num = num, Row = r });
        }
        static void Forget(View v) { if (!pages.TryGetValue(v.Panel.Pointer, out var g)) return; try { Drop(g); g.Tabs.RemoveFromHierarchy(); g.Body.RemoveFromHierarchy(); } catch { } pages.Remove(v.Panel.Pointer); }
    }
}