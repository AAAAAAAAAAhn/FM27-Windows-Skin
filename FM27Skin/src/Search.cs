using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The search field of the start menu: apps, bookmarks, pages, open tabs and visited screens at once,
    // players, clubs and staff through the game's own search (Finder), whose full page is one more line below.
    public static class Search
    {
        class Hit { public string Title, Kind, Pic, Image; public bool Cog; public App App; public Action Act; public VisualElement El; }
        static TextField field; static Label hint; static VisualElement box, results, normal, lens; static readonly List<Hit> all = new List<Hit>(), shown = new List<Hit>();
        static string seen; static int sel, version; static float focusAt; static bool big;
        // Pages of a section, learnt while they are on screen.
        static readonly Dictionary<string, List<string>> pages = new Dictionary<string, List<string>>(); static float nextLearn;
        static string pendingPage, pendingText; static float pendingUntil;

        public static bool Active => field != null && field.panel != null;
        static string Fold(string s) => (s ?? "").ToLowerInvariant().Replace(" ", "");

        public static VisualElement Build(VisualElement whenEmpty, VisualElement resultBox, bool wide)
        {
            normal = whenEmpty; results = resultBox; results.style.display = DisplayStyle.None; big = wide; seen = ""; sel = 0; shown.Clear();
            box = new VisualElement(); var s = box.style; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.height = 42; s.flexShrink = 0; Ui.Radius(box, wide ? 21 : 8); s.backgroundColor = Theme.C(new Color(0.02f, 0.06f, 0.16f, 0.72f)); Ui.Border(box, new Color(0.55f, 0.76f, 1f, 0.45f)); s.borderBottomWidth = 2; s.borderBottomColor = Theme.Accent; Ui.Pad(box, 12, 0);
            lens = new VisualElement { pickingMode = PickingMode.Ignore }; lens.style.width = 20; lens.style.height = 20; lens.style.marginRight = 8; lens.style.flexShrink = 0; lens.style.backgroundImage = new StyleBackground(Ui.Tex("g_find.png")); lens.style.unityBackgroundImageTintColor = Theme.C(Color.white); box.Add(lens);
            field = new TextField(); var f = field.style; f.flexGrow = 1; f.height = 34; f.marginLeft = 0; f.marginRight = 0; f.marginTop = 0; f.marginBottom = 0; box.Add(field);
            var input = field.Q("unity-text-input", (string)null);
            if (input != null) { var i = input.style; i.backgroundColor = Color.clear; i.backgroundImage = StyleKeyword.None; i.borderTopWidth = 0; i.borderBottomWidth = 0; i.borderLeftWidth = 0; i.borderRightWidth = 0; i.color = Theme.C(Color.white); i.fontSize = 15; i.unityTextAlign = TextAnchor.MiddleLeft; Ui.Pad(input, 0, 0); }
            Css.Apply(field);
            hint = Ui.Text("앱, 화면, 선수, 구단 검색", 14.5f); hint.style.position = Position.Absolute; hint.style.left = 42; hint.style.top = 0; hint.style.bottom = 0; hint.style.color = Theme.C(new Color(0.72f, 0.80f, 0.92f, 0.75f)); box.Add(hint); Css.Apply(hint);
            Gather(); focusAt = Time.realtimeSinceStartup + 0.05f; KeyGuard.Block(true);
            return box;
        }
        public static void Drop() { if (field != null) try { field.Blur(); } catch { } field = null; Finder.Close(); box = results = normal = null; hint = null; shown.Clear(); photos.Clear(); all.Clear(); KeyGuard.Block(false); }

        static void Gather()
        {
            all.Clear();
            foreach (var a in Desk.Apps) { var app = a; all.Add(new Hit { Title = a.Title, Kind = a.Mark ? "책갈피" : "앱", App = a, Act = () => Desk.Launch(app, 0) }); }
            foreach (var kv in pages) { var app = Desk.Apps.Find(x => x.Screen == kv.Key); if (app == null) continue; foreach (string p in kv.Value) { string page = p; all.Add(new Hit { Title = p, Kind = app.Title + " 화면", App = app, Act = () => OpenPage(app, page) }); } }
            foreach (var w in Windows.All) { var win = w; all.Add(new Hit { Title = w.Title, Kind = "열린 창", Pic = "window.png", Cog = w.Own != null, Act = () => { win.Min = false; Windows.Front(win); Windows.Focus = win; Windows.Apply(win); Bar.Dirty(); } }); }
            foreach (var v in Tabs.Visited(80)) { var x = v; if (!all.Exists(h => h.Title == x.Title)) all.Add(new Hit { Title = x.Title, Kind = x.Current ? "열린 탭" : "최근 본 화면", Pic = "window.png", Act = () => Tabs.Go(x.Tab, x.Index) }); }
            all.Add(new Hit { Title = Desk.IsDock ? "작업 표시줄로 바꾸기" : "Dock으로 바꾸기", Kind = "설정", Pic = "tile.png", Act = Desk.SwapStyle });
            all.Add(new Hit { Title = "설정", Kind = "설정", Cog = true, Act = Settings.Open }); foreach (string n in new[] { "색상", "글꼴", "배경화면", "작업 표시줄" }) { string s = n; all.Add(new Hit { Title = n + " 설정", Kind = "설정", Cog = true, Act = () => Settings.Open(s) }); }
            all.Add(new Hit { Title = "원래 화면으로 돌아가기", Kind = "설정", Pic = "tile.png", Act = () => Core.DeskEnabled.Value = false });
            if (Bar.Shown) { all.Add(new Hit { Title = "새 탭", Kind = "명령", Pic = "window.png", Act = Tabs.New }); all.Add(new Hit { Title = "현재 화면을 새 창으로", Kind = "명령", Pic = "window.png", Act = Tabs.PopOut }); }
        }

        public static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now > nextLearn) { nextLearn = now + 1.5f; try { Learn(); } catch (Exception e) { Core.L.LogWarning("pages: " + e.Message); nextLearn = now + 60f; } }
            try { Finder.Tick(); } catch (Exception e) { Core.L.LogWarning("finder: " + e.Message); Finder.Close(); }
            if (pendingUntil > 0) try { Pending(now); } catch (Exception e) { Core.L.LogWarning("search: " + e.Message); pendingUntil = 0; }
            if (!Active) { if (field != null) Drop(); return; }
            foreach (var p in photos) p.Look(now);
            if (focusAt > 0 && now > focusAt) { focusAt = 0; field.Focus(); }
            string v = field.text ?? ""; hint.style.display = v == "" ? DisplayStyle.Flex : DisplayStyle.None;
            if (v != seen) { seen = v; sel = 0; Finder.Ask(box, v.Trim()); version = Finder.Version; Fill(v.Trim()); } else if (version != Finder.Version) { version = Finder.Version; string keep = sel < shown.Count ? shown[sel].Title + shown[sel].Kind : null; bool moved = sel > 0; Fill(v.Trim()); sel = moved ? Mathf.Max(0, shown.FindIndex(h => h.Title + h.Kind == keep)) : 0; Mark(); }
            var kb = Keyboard.current; if (kb == null || shown.Count == 0) return;
            int move = kb.downArrowKey.wasPressedThisFrame ? 1 : kb.upArrowKey.wasPressedThisFrame ? -1 : 0; if (move != 0) { sel = (sel + move + shown.Count) % shown.Count; Mark(); }
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && sel < shown.Count) Run(shown[sel]);
        }
        static void Run(Hit h) { var act = h.Act; Desk.Escape(); if (h.Kind == "설정" || !Desk.Leave(act)) act(); }

        static int Score(Hit h, string q) { string t = Fold(h.Title); int i = t.IndexOf(q, StringComparison.Ordinal); if (i < 0) return -1; return (t == q ? 100 : i == 0 ? 60 : 30) + (h.Kind == "앱" ? 12 : h.Kind.EndsWith("화면") ? 6 : 3); }
        static void Fill(string q)
        {
            foreach (var h in shown) Desk.Cool(h.El); shown.Clear(); results.Clear(); photos.Clear(); bool on = q != "";
            normal.style.display = on ? DisplayStyle.None : DisplayStyle.Flex; results.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (!on) return;
            string f = Fold(q); var list = new List<(int S, Hit H)>(); foreach (var h in all) { int s = Score(h, f); if (s > 0) list.Add((s, h)); }
            list.Sort((a, b) => b.S.CompareTo(a.S)); int max = big ? 8 : 6, theirs = Finder.Now.Count, mine = theirs == 0 ? max : Mathf.Max(2, max - theirs); int own = Mathf.Min(list.Count, mine);
            for (int i = 0; i < own; i++) shown.Add(list[i].H);
            for (int i = 0; i < theirs && i < max - own; i++) { var g = Finder.Now[i]; shown.Add(new Hit { Title = g.Name, Kind = g.Kind, Pic = Picture(g.Type), Image = g.Image, Act = () => Finder.Open(g.Raw, () => Ask(g.Name)) }); }
            string text = q; shown.Add(new Hit { Title = "“" + q + "”", Kind = Finder.Busy && theirs == 0 ? "찾는 중…" : theirs > 0 ? "모든 결과 보기" : "선수·구단·스태프 전체 검색", Pic = "app3.png", Act = () => Ask(text) });
            var head = Ui.Text(list.Count > 0 ? "가장 일치하는 항목" : "게임 데이터에서 찾기", 13); head.style.color = Theme.C(new Color(0.68f, 0.80f, 0.98f, 1f)); head.style.marginTop = 12; head.style.marginBottom = 6; results.Add(head); Css.Apply(head, true);
            for (int i = 0; i < shown.Count; i++)
            {
                var h = shown[i]; bool top = i == 0 && list.Count > 0; var r = new VisualElement(); var s = r.style; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.height = top ? 64 : 42; Ui.Pad(r, 12, 0); Ui.Radius(r, 8); s.marginBottom = 2;
                float size = top ? 42 : 26; var pic = h.Image != null ? Photo(h.Image, size + (top ? 0 : 6)) : h.App != null ? Desk.IconOf(h.App, size)   : h.Cog ? Signs.App(size) : Desk.Picture(h.Pic, size); pic.style.marginRight = 12; r.Add(pic);
                var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.flexGrow = 1; c.style.flexShrink = 1; c.style.flexDirection = top ? FlexDirection.Column : FlexDirection.Row; c.style.justifyContent = top ? Justify.Center : Justify.SpaceBetween; c.style.overflow = Overflow.Hidden;
                var t = Ui.Text(h.Title, top ? 17 : 14); Css.Apply(t, top); c.Add(t); var k = Ui.Text(h.Kind, 12); k.style.color = Theme.C(new Color(0.66f, 0.76f, 0.90f, 1f)); k.style.flexShrink = 0; Css.Apply(k); c.Add(k); r.Add(c); results.Add(r); h.El = r; var hit = h; Desk.Heat(r, () => hit.Act());
            }
            Mark();
        }
        static void Ask(string text) { pendingText = text; pendingPage = null; pendingUntil = Time.realtimeSinceStartup + 4f; Desk.PressGameSearch(); }
        // The club's logo or the person's photo, from the game. Until it comes, and when there is none: a dark figure, or an emblem of our own.
        class Shot { public SIImage Img; public VisualElement Stand; public float Since; public bool Had; public void Look(float now) { var bg = Img.resolvedStyle.backgroundImage; bool has = (Img.image != null && Img.image.width > 8) || Img.sprite != null || Img.vectorImage != null || bg.texture != null || bg.sprite != null; if (has == Had && now - Since < 0.3f) return; Had = has; Img.style.opacity = has ? 1f : 0f; Stand.style.opacity = has || now - Since < 0.3f ? 0f : 1f; } }
        static readonly List<Shot> photos = new List<Shot>();
        static VisualElement Photo(string id, float size)
        {
            bool person = !id.StartsWith("club_"); var b = new VisualElement { pickingMode = PickingMode.Ignore }; b.style.width = size; b.style.height = size; b.style.flexShrink = 0; if (person) { Ui.Radius(b, size / 2); b.style.overflow = Overflow.Hidden; b.style.backgroundColor = new Color(0.66f, 0.70f, 0.76f, 1f); }
            var x = new Shot { Since = Time.realtimeSinceStartup, Stand = new VisualElement { pickingMode = PickingMode.Ignore }, Img = new SIImage { pickingMode = PickingMode.Ignore } }; foreach (var e in new VisualElement[] { x.Stand, x.Img }) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.right = 0; s.top = 0; s.bottom = 0; s.opacity = 0; b.Add(e); }
            x.Stand.style.backgroundImage = new StyleBackground(Ui.Raw(person ? "person.png" : "emblem.png")); if (person) x.Stand.style.unityBackgroundImageTintColor = new Color(0.07f, 0.07f, 0.08f, 1f); x.Img.scaleMode = person ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit; x.Img.SetImage(id, null); photos.Add(x); return b;
        }
        static string Picture(string kind) => kind.Contains("구단") || kind.Contains("팀") || kind == "남성" || kind == "여성" ? "b_first.png" : kind.Contains("대회") || kind.Contains("수상") ? "b_competitions.png" : kind.Contains("국가") ? "b_fixtures.png" : kind.Contains("선수") ? "b_players.png" : "b_staff.png";
        static void Mark() { for (int i = 0; i < shown.Count; i++) { var s = shown[i].El.style; s.borderLeftWidth = 3; s.borderLeftColor = i == sel ? Theme.Accent : Color.clear; s.backgroundImage = i == sel ? new StyleBackground(Ui.Raw("s_pref.png")) : StyleKeyword.None; } }

        // ---- pages of a section ----
        static void Learn()
        {
            if (!Desk.Shown || Desk.Waiting || Tabs.Armed) return; string at = Tabs.ScreenOf(Tabs.Cur); if (at == null || !Desk.Apps.Exists(a => a.Screen == at && a.Act == null) || pages.ContainsKey(at)) return;
            var l = new List<string>(); foreach (var b in PageButtons()) { string t = UiFind.Text(b); if (!string.IsNullOrWhiteSpace(t) && !l.Contains(t.Trim())) l.Add(t.Trim()); }
            if (l.Count > 1) pages[at] = l;
        }
        static List<SIButton> PageButtons() { var r = new List<SIButton>(); Ui.Each(Desk.Named("OverviewTitleBar"), e => { if (e.name == null || !UiFind.Visible(e)) return; var b = e.TryCast<SIButton>(); if (b != null && UiFind.Up<SIDropdown>(b) == null) r.Add(b); }, 0, 60); return r; }
        static void OpenPage(App app, string page) { pendingText = null; pendingPage = page; pendingUntil = Time.realtimeSinceStartup + 5f; if (Tabs.ScreenOf(Tabs.Cur) != app.Screen) Desk.Launch(app, 0); }
        static void Pending(float now)
        {
            if (now > pendingUntil) { pendingUntil = 0; return; }
            if (pendingPage != null) { var b = PageButtons().Find(x => (UiFind.Text(x) ?? "").Trim() == pendingPage); if (b != null) { pendingUntil = 0; b.SimulateButtonClick(false); } return; }
            FM.UI.SearchBox sb = null; Ui.Each(Desk.Root, e => { if (sb == null && UiFind.Visible(e)) { var q = e.TryCast<FM.UI.SearchBox>(); if (q != null) sb = q; } }, 0, 90);
            if (sb != null) { pendingUntil = 0; sb.SetValue(pendingText); sb.OnNewValue(pendingText); }
        }
        public static string Dump() { var sb = new System.Text.StringBuilder(); foreach (var h in all) sb.AppendLine(h.Kind + " | " + h.Title); sb.AppendLine("text=" + (field == null ? "-" : field.text) + " typing=" + Input.Typing()); foreach (var h in shown) sb.AppendLine("> " + h.Title); return sb.ToString(); }
        public static string Pictures() { string w = ""; foreach (var p in photos) w += p.Had ? "1" : "0"; return w; }
        public static void Go(int i) { if (i < shown.Count) Run(shown[i]); }
        public static void Type(string s) { if (field != null) field.value = s; }
    }
}
