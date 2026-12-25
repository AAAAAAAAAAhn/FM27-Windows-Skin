using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The search field of the start menu: apps, bookmarks, pages, open tabs and visited screens at once,
    // players and clubs through the game's own search, which stays where it is and gets the words typed here.
    public static class Search
    {
        class Hit { public string Title, Kind, Pic; public App App; public Action Act; public VisualElement El; }
        static TextField field; static Label hint; static VisualElement box, results, normal, lens; static readonly List<Hit> all = new List<Hit>(), shown = new List<Hit>();
        static string seen; static int sel; static float focusAt; static bool big;
        // Pages of a section, learnt while they are on screen.
        static readonly Dictionary<string, List<string>> pages = new Dictionary<string, List<string>>(); static float nextLearn;
        static string pendingPage, pendingText; static float pendingUntil;

        public static bool Active => field != null && field.panel != null;
        static string Fold(string s) => (s ?? "").ToLowerInvariant().Replace(" ", "");

        public static VisualElement Build(VisualElement whenEmpty, VisualElement resultBox, bool wide)
        {
            normal = whenEmpty; results = resultBox; results.style.display = DisplayStyle.None; big = wide; seen = ""; sel = 0; shown.Clear();
            box = new VisualElement(); var s = box.style; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.height = 42; s.flexShrink = 0; Desk.Radius(box, wide ? 21 : 8); s.backgroundColor = Theme.C(new Color(0.02f, 0.06f, 0.16f, 0.72f)); Bar.Border(box, new Color(0.55f, 0.76f, 1f, 0.45f)); s.borderBottomWidth = 2; s.borderBottomColor = Theme.Accent; Desk.Pad(box, 12, 0);
            lens = new VisualElement { pickingMode = PickingMode.Ignore }; lens.style.width = 20; lens.style.height = 20; lens.style.marginRight = 8; lens.style.flexShrink = 0; lens.style.backgroundImage = new StyleBackground(Desk.Tex("g_find.png")); lens.style.unityBackgroundImageTintColor = Theme.C(Color.white); box.Add(lens);
            field = new TextField(); var f = field.style; f.flexGrow = 1; f.height = 34; f.marginLeft = 0; f.marginRight = 0; f.marginTop = 0; f.marginBottom = 0; box.Add(field);
            var input = field.Q("unity-text-input", (string)null);
            if (input != null) { var i = input.style; i.backgroundColor = Color.clear; i.backgroundImage = StyleKeyword.None; i.borderTopWidth = 0; i.borderBottomWidth = 0; i.borderLeftWidth = 0; i.borderRightWidth = 0; i.color = Theme.C(Color.white); i.fontSize = 15; i.unityTextAlign = TextAnchor.MiddleLeft; Desk.Pad(input, 0, 0); }
            Css.Apply(field);
            hint = Bar.Text("앱, 화면, 선수, 구단 검색", 14.5f); hint.style.position = Position.Absolute; hint.style.left = 42; hint.style.top = 0; hint.style.bottom = 0; hint.style.color = Theme.C(new Color(0.72f, 0.80f, 0.92f, 0.75f)); box.Add(hint); Css.Apply(hint);
            Gather(); focusAt = Time.realtimeSinceStartup + 0.05f; KeyGuard.Block(true);
            return box;
        }
        public static void Drop() { if (field != null) try { field.Blur(); } catch { } field = null; box = results = normal = null; hint = null; shown.Clear(); all.Clear(); KeyGuard.Block(false); }

        static void Gather()
        {
            all.Clear();
            foreach (var a in Desk.Apps) { var app = a; all.Add(new Hit { Title = a.Title, Kind = a.Mark ? "책갈피" : "앱", App = a, Act = () => Desk.Launch(app, 0) }); }
            foreach (var kv in pages) { var app = Desk.Apps.Find(x => x.Screen == kv.Key); if (app == null) continue; foreach (string p in kv.Value) { string page = p; all.Add(new Hit { Title = p, Kind = app.Title + " 화면", App = app, Act = () => OpenPage(app, page) }); } }
            foreach (var w in Windows.All) { var win = w; all.Add(new Hit { Title = w.Title, Kind = "열린 창", Pic = "window.png", Act = () => { win.Min = false; Windows.Front(win); Windows.Focus = win; Windows.Apply(win); Bar.Dirty(); } }); }
            foreach (var v in Tabs.Visited(80)) { var x = v; if (!all.Exists(h => h.Title == x.Title)) all.Add(new Hit { Title = x.Title, Kind = x.Current ? "열린 탭" : "최근 본 화면", Pic = "window.png", Act = () => Tabs.Go(x.Tab, x.Index) }); }
            all.Add(new Hit { Title = Desk.IsDock ? "작업 표시줄로 바꾸기" : "Dock으로 바꾸기", Kind = "설정", Pic = "tile.png", Act = Desk.SwapStyle });
            all.Add(new Hit { Title = "원래 화면으로 돌아가기", Kind = "설정", Pic = "tile.png", Act = () => Plugin.DeskEnabled.Value = false });
            if (Bar.Shown) { all.Add(new Hit { Title = "새 탭", Kind = "명령", Pic = "window.png", Act = Tabs.New }); all.Add(new Hit { Title = "현재 화면을 새 창으로", Kind = "명령", Pic = "window.png", Act = Tabs.PopOut }); }
        }

        public static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now > nextLearn) { nextLearn = now + 1.5f; try { Learn(); } catch (Exception e) { Plugin.L.LogWarning("pages: " + e.Message); nextLearn = now + 60f; } }
            if (pendingUntil > 0) try { Pending(now); } catch (Exception e) { Plugin.L.LogWarning("search: " + e.Message); pendingUntil = 0; }
            if (!Active) { if (field != null) Drop(); return; }
            if (focusAt > 0 && now > focusAt) { focusAt = 0; field.Focus(); }
            string v = field.text ?? ""; hint.style.display = v == "" ? DisplayStyle.Flex : DisplayStyle.None;
            if (v != seen) { seen = v; sel = 0; Fill(v.Trim()); }
            var kb = Keyboard.current; if (kb == null || shown.Count == 0) return;
            int move = kb.downArrowKey.wasPressedThisFrame ? 1 : kb.upArrowKey.wasPressedThisFrame ? -1 : 0; if (move != 0) { sel = (sel + move + shown.Count) % shown.Count; Mark(); }
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && sel < shown.Count) Run(shown[sel]);
        }
        static void Run(Hit h) { var act = h.Act; Desk.Escape(); act(); }

        static int Score(Hit h, string q) { string t = Fold(h.Title); int i = t.IndexOf(q, StringComparison.Ordinal); if (i < 0) return -1; return (t == q ? 100 : i == 0 ? 60 : 30) + (h.Kind == "앱" ? 12 : h.Kind.EndsWith("화면") ? 6 : 3); }
        static void Fill(string q)
        {
            foreach (var h in shown) Desk.Cool(h.El); shown.Clear(); results.Clear(); bool on = q != "";
            normal.style.display = on ? DisplayStyle.None : DisplayStyle.Flex; results.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (!on) return;
            string f = Fold(q); var list = new List<(int S, Hit H)>(); foreach (var h in all) { int s = Score(h, f); if (s > 0) list.Add((s, h)); }
            list.Sort((a, b) => b.S.CompareTo(a.S)); int max = big ? 7 : 6;
            for (int i = 0; i < list.Count && i < max; i++) shown.Add(list[i].H);
            string text = q; shown.Add(new Hit { Title = "“" + q + "”", Kind = "선수·구단·스태프 전체 검색", Pic = "app3.png", Act = () => { pendingText = text; pendingPage = null; pendingUntil = Time.realtimeSinceStartup + 4f; Desk.PressGameSearch(); } });
            var head = Bar.Text(list.Count > 0 ? "가장 일치하는 항목" : "게임 데이터에서 찾기", 13); head.style.color = Theme.C(new Color(0.68f, 0.80f, 0.98f, 1f)); head.style.marginTop = 12; head.style.marginBottom = 6; results.Add(head); Css.Apply(head, true);
            for (int i = 0; i < shown.Count; i++)
            {
                var h = shown[i]; bool top = i == 0 && list.Count > 0; var r = new VisualElement(); var s = r.style; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.height = top ? 64 : 42; Desk.Pad(r, 12, 0); Desk.Radius(r, 8); s.marginBottom = 2;
                float size = top ? 42 : 26; var pic = h.App != null ? Desk.IconOf(h.App, size) : Desk.Picture(h.Pic, size); pic.style.marginRight = 12; r.Add(pic);
                var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.flexGrow = 1; c.style.flexShrink = 1; c.style.flexDirection = top ? FlexDirection.Column : FlexDirection.Row; c.style.justifyContent = top ? Justify.Center : Justify.SpaceBetween; c.style.overflow = Overflow.Hidden;
                var t = Bar.Text(h.Title, top ? 17 : 14); Css.Apply(t, top); c.Add(t); var k = Bar.Text(h.Kind, 12); k.style.color = Theme.C(new Color(0.66f, 0.76f, 0.90f, 1f)); k.style.flexShrink = 0; Css.Apply(k); c.Add(k); r.Add(c); results.Add(r); h.El = r; var hit = h; Desk.Heat(r, () => hit.Act());
            }
            Mark();
        }
        static void Mark() { for (int i = 0; i < shown.Count; i++) { var s = shown[i].El.style; s.borderLeftWidth = 3; s.borderLeftColor = i == sel ? Theme.Accent : Color.clear; s.backgroundImage = i == sel ? new StyleBackground(Desk.Raw("s_pref.png")) : StyleKeyword.None; } }

        // ---- pages of a section ----
        static void Learn()
        {
            if (!Desk.Shown || Tabs.Armed) return; string at = Tabs.ScreenOf(Tabs.Cur); if (at == null || !Desk.Apps.Exists(a => a.Screen == at && a.Act == null) || pages.ContainsKey(at)) return;
            var l = new List<string>(); foreach (var b in PageButtons()) { string t = UiFind.Text(b); if (!string.IsNullOrWhiteSpace(t) && !l.Contains(t.Trim())) l.Add(t.Trim()); }
            if (l.Count > 1) pages[at] = l;
        }
        static List<SIButton> PageButtons() { var r = new List<SIButton>(); Desk.Each(Desk.Named("OverviewTitleBar"), e => { if (e.name == null || !UiFind.Visible(e)) return; var b = e.TryCast<SIButton>(); if (b != null && UiFind.Up<SIDropdown>(b) == null) r.Add(b); }, 0, 60); return r; }
        static void OpenPage(App app, string page) { pendingText = null; pendingPage = page; pendingUntil = Time.realtimeSinceStartup + 5f; if (Tabs.ScreenOf(Tabs.Cur) != app.Screen) Desk.Launch(app, 0); }
        static void Pending(float now)
        {
            if (now > pendingUntil) { pendingUntil = 0; return; }
            if (pendingPage != null) { var b = PageButtons().Find(x => (UiFind.Text(x) ?? "").Trim() == pendingPage); if (b != null) { pendingUntil = 0; b.SimulateButtonClick(false); } return; }
            FM.UI.SearchBox sb = null; Desk.Each(Desk.Root, e => { if (sb == null && UiFind.Visible(e)) { var q = e.TryCast<FM.UI.SearchBox>(); if (q != null) sb = q; } }, 0, 90);
            if (sb != null) { pendingUntil = 0; sb.SetValue(pendingText); sb.OnNewValue(pendingText); }
        }
        public static string Dump() { var sb = new System.Text.StringBuilder(); foreach (var h in all) sb.AppendLine(h.Kind + " | " + h.Title); sb.AppendLine("text=" + (field == null ? "-" : field.text) + " typing=" + Input.Typing()); foreach (var h in shown) sb.AppendLine("> " + h.Title); return sb.ToString(); }
        public static void Type(string s) { if (field != null) field.value = s; }
    }
}
