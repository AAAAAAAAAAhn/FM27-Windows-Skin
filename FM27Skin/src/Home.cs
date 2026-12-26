using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The start screen as a Windows desktop: the picture stays free, live tiles stand above a taskbar.
    // The game's own tiles stay alive out of sight; ours press them, so everything behind them is the game's own.
    public static class Home
    {
        static VisualElement menu, panel, tray, startEl, meEl, tiles, header, logo; static SIButton profile; static VisualElement profileEl; static Label time, date; static float next, born; static string built; static bool open = true;
        static readonly List<(VisualElement El, SIButton Src)> rows = new List<(VisualElement, SIButton)>(); static VisualElement down;
        public static bool Shown => panel != null && panel.panel != null;
        const float BarH = 56, Wide = 560, Gap = 9; static VisualElement stage;

        public static void Tick(VisualElement root, bool inGame)
        {
            float now = Time.realtimeSinceStartup;
            if (now > next)
            {
                next = now + 0.25f;
                var m = root == null || inGame ? null : root.Q("MainMenu", (string)null);
                bool want = Core.DeskEnabled.Value && m != null && UiFind.Visible(m);
                if (!want) { if (panel != null) Drop(); return; }
                if (menu != m) { if (panel != null) Drop(); menu = m; built = null; }
                Build();
                if (time != null) { var t = DateTime.Now; time.text = Desk.ClockText(t); date.text = Desk.DateText(t); }
            }
            if (Shown) Pointer(root);
        }

        static void Drop()
        {
            try { if (panel != null) panel.RemoveFromHierarchy(); } catch { }
            panel = null; rows.Clear(); built = null; down = null; crestOf = crestIn = null; open = true; sheet = null; listed = false;
            try { Desk.Park(tiles, false); Desk.Park(profileEl, false); if (logo != null) logo.style.display = StyleKeyword.Null; if (header != null) { header.style.position = StyleKeyword.Null; header.style.left = StyleKeyword.Null; header.style.top = StyleKeyword.Null; } } catch { }
            menu = null; profileEl = null; profile = null;
        }

        static string TextOf(VisualElement e, string name) { var x = e.Q(name, (string)null); var t = x == null ? null : x.TryCast<TextElement>(); return t == null ? "" : (t.text ?? "").Trim(); }

        static void Build()
        {
            tiles = menu.Q("DemoSwitch", (string)null); header = menu.Q("headers-switch", (string)null); logo = menu.Q("logo_container", (string)null);
            if (tiles == null) return;
            var found = new List<(string Name, string Title, string Text, SIButton B, VisualElement El)>(); string key = "";
            Ui.Each(tiles, e =>
            {
                if (e.name == null || (!e.name.StartsWith("MainMenu") && e.name != "LoadMostRecentSave")) return;
                var q = e.Q("layout-tile-interaction-button", (string)null); var b = q == null ? null : q.TryCast<SIButton>(); if (b == null || e.resolvedStyle.display == DisplayStyle.None) return;
                string title = TextOf(e, "title-text"), text = e.name == "LoadMostRecentSave" ? TextOf(e, "club_name_data") + "\n" + TextOf(e, "game_date_label") + "  " + TextOf(e, "game_date_data") + "\n" + TextOf(e, "last_saved_label") + "  " + TextOf(e, "last_saved_data") : TextOf(e, "description");
                if (title == "") return; found.Add((e.name, title, text, b, e)); key += e.name + title + text + "|";
            });
            var pc = menu.Q("manager-button-container", (string)null); var pq = pc == null ? null : pc.Q("button-primary-leading-icon-trailing-icon-label", (string)null); if (pq != null && pq.TryCast<SIButton>() != null) { profile = pq.TryCast<SIButton>(); key += "P"; }
            if (key == built && Shown && crestIn != null && !crested) Crest(crestOf, crestIn);  // the badge may still be on its way
            if (found.Count == 0 || (key == built && Shown)) return;
            bool again = built == "" && Shown; built = key; if (panel != null) panel.RemoveFromHierarchy(); rows.Clear(); if (!again) born = Time.realtimeSinceStartup; sheet = null;
            Desk.Park(tiles, true); if (logo != null) logo.style.display = DisplayStyle.None; if (profile != null) { profileEl = profile; Desk.Park(profileEl, true); }

            panel = new VisualElement { name = "FMWindowsHome", pickingMode = PickingMode.Ignore }; var s = panel.style; s.position = Position.Absolute; s.left = 0; s.right = 0; s.top = 0; s.bottom = 0;
            // Made for an area of 1680 x 1050 and scaled to the one there is.
            var area = Css.Area(); float fit = Mathf.Clamp(Mathf.Min(area.x / 1680f, area.y / 1050f), 0.5f, 3f); stage = new VisualElement { pickingMode = PickingMode.Ignore }; stage.style.position = Position.Absolute; stage.style.left = 0; stage.style.top = 0; stage.style.width = 700; stage.style.height = 980; stage.style.transformOrigin = new StyleTransformOrigin(new TransformOrigin(new Length(0f), new Length(0f), 0f)); stage.style.scale = new StyleScale(new Scale(new Vector3(fit, fit, 1f))); panel.Add(stage);
            var lg = new VisualElement { pickingMode = PickingMode.Ignore }; lg.style.position = Position.Absolute; lg.style.left = 56; lg.style.top = 48; lg.style.width = 394; lg.style.height = 114; lg.style.backgroundImage = new StyleBackground(Ui.Tex("logo.png")); stage.Add(lg);

            var last = found.Find(f => f.Name == "LoadMostRecentSave"); float y = 190;
            if (last.B != null) { Career(Strip(y, 196), last.Title, last.Text.Split('\n'), last.B, last.El); y += 196 + Gap; }            string[] order = { "MainMenuStartNewCareer", "MainMenuLoadGame", "MainMenuOnline", "MainMenuStartNewCareerShuffleDraft", "MainMenuStartNewCareerNationalTeam" }, pics = { "g_new", "g_load", "g_online", "g_draft", "g_nation" };
            int Rank(string n) { int i = Array.IndexOf(order, n); return i < 0 ? 99 : i; }
            found.RemoveAll(f => f.Name == "LoadMostRecentSave"); found.Sort((a, b) => Rank(a.Name).CompareTo(Rank(b.Name)));
            goes.Clear(); if (last.B != null) goes.Add((last.Title + "  ·  " + last.Text.Split((char)10)[0], "g_go", last.B)); foreach (var f in found) goes.Add((f.Title, Rank(f.Name) < 99 ? pics[Rank(f.Name)] : "g_go", f.B));
            // A mosaic at eye level: two broad tiles, then a row of small ones.
            int big = Math.Min(2, found.Count), small = found.Count - big; VisualElement a1 = Strip(y, 154), a2 = Strip(y + 154 + Gap, 112);
            for (int i = 0; i < found.Count; i++)
            {
                var f = found[i]; int r = Rank(f.Name), n = i < big ? big : small; bool end = i == big - 1 || i == found.Count - 1;
                Tile(i < big ? a1 : a2, f.Title, f.Text, r < 99 ? pics[r] : "g_go", 1 + i % 5, f.B, (Wide - Gap * (n - 1)) / n, i < big ? 154 : 112, !end);
            }
            var bar = new VisualElement(); var bs = bar.style; bs.position = Position.Absolute; bs.left = 0; bs.right = 0; bs.bottom = 0; bs.height = BarH; bs.flexDirection = FlexDirection.Row; bs.alignItems = Align.Center; bs.justifyContent = Justify.Center; bs.backgroundImage = new StyleBackground(Ui.Tex("s_bar.png")); bs.borderTopWidth = 1; bs.borderTopColor = Theme.Line; panel.Add(bar);
            startEl = Button("start.png", 36); bar.Add(startEl); meEl = null;
            if (profile != null)
            {
                meEl = new VisualElement(); var ms = meEl.style; ms.position = Position.Absolute; ms.right = 56; ms.top = 48; ms.height = 62; ms.flexDirection = FlexDirection.Row; ms.alignItems = Align.Center; ms.backgroundImage = new StyleBackground(Ui.Tex("s_glass.png")); Ui.Radius(meEl, 31); Ui.Border(meEl, new Color(0.7f, 0.86f, 1f, 0.40f)); Ui.Pad(meEl, 12, 0);
                meEl.Add(Pic("me.png", 40)); var n = Line("감독 프로필", 15, Theme.C(Color.white), true); n.style.marginLeft = 12; n.style.marginRight = 12; meEl.Add(n); panel.Add(meEl);
            }
            tray = new VisualElement { pickingMode = PickingMode.Ignore }; tray.style.position = Position.Absolute; tray.style.right = 22; tray.style.top = 0; tray.style.bottom = 0; tray.style.alignItems = Align.FlexEnd; tray.style.justifyContent = Justify.Center; time = Ui.Text("", 14); date = Ui.Text("", 12.5f); date.style.marginTop = -3; tray.Add(time); tray.Add(date); bar.Add(tray);
            if (listed) OpenList(); menu.Insert(0, panel); Css.Apply(panel);
            // The game's own small buttons (preferences, more, quit ...) move into the taskbar and keep their menus.
            if (header != null) header.style.position = Position.Absolute;
        }

        public static void Repaint() { if (panel != null) built = ""; }
        static VisualElement Strip(float y, float h) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.position = Position.Absolute; s.left = 56; s.top = y; s.width = Wide; s.height = h; s.flexDirection = FlexDirection.Row; stage.Add(e); return e; }
        static VisualElement Button(string pic, float size) { var e = new VisualElement(); e.style.width = 48; e.style.height = 46; e.style.marginLeft = 3; e.style.marginRight = 3; e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center; Ui.Radius(e, 9); e.Add(Pic(pic, size)); return e; }
        static Label Line(string t, float size, Color c, bool bold) { var l = Ui.Text(t, size); l.style.color = c; Css.Apply(l, bold); return l; }
        static VisualElement Pic(string file, float size) { var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.style.width = size; p.style.height = size; p.style.flexShrink = 0; p.style.backgroundImage = new StyleBackground(Ui.Tex(file)); return p; }
        static VisualElement Plate(VisualElement into, string art, float w, float h, bool gap) { var e = new VisualElement(); var s = e.style; s.width = w; s.height = h; s.flexShrink = 0; if (gap) s.marginRight = Gap; s.backgroundImage = new StyleBackground(Ui.Tex(art)); Ui.Radius(e, 10); Ui.Pad(e, 18, 16); s.overflow = Overflow.Hidden; into.Add(e); return e; }

        static void Career(VisualElement into, string title, string[] text, SIButton src, VisualElement tile)
        {
            var e = Plate(into, "t_0.png", Wide, 196, false); var big = new VisualElement { pickingMode = PickingMode.Ignore }; big.style.position = Position.Absolute; big.style.right = 18; big.style.top = 17; big.style.width = 162; big.style.height = 162; crestOf = tile; crestIn = big; crested = false; Crest(tile, big); e.Add(big);
            e.style.justifyContent = Justify.FlexEnd; var head = Line(title, 14, Theme.C(new Color(0.86f, 0.94f, 1f, 1f)), false); head.style.position = Position.Absolute; head.style.left = 18; head.style.top = 16; e.Add(head);
            var n = Line(text[0], 35, Theme.C(Color.white), true); n.style.marginBottom = 8; n.style.maxWidth = 350; e.Add(n);
            for (int i = 1; i < text.Length; i++) { var l = Line(text[i], 13, Theme.C(new Color(0.86f, 0.94f, 1f, 1f)), false); l.style.marginTop = 3; e.Add(l); }
            rows.Add((e, src));
        }
        static void Tile(VisualElement into, string title, string text, string pic, int art, SIButton src, float w, float h, bool gap)
        {
            var e = Plate(into, "t_" + art + ".png", w, h, gap); var pale = Theme.C(new Color(0.88f, 0.95f, 1f, 0.92f));
            bool wide = h > 140; e.style.justifyContent = Justify.SpaceBetween; Ui.Pad(e, 16, 14); var p = Pic(pic + ".png", wide ? 50 : 40); p.style.marginLeft = -6; p.style.unityBackgroundImageTintColor = Sign(art); e.Add(p);
            var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.Add(Line(title, wide ? 17 : 14, Theme.C(Color.white), true));
            if (wide && text != "") { var d = Line(text, 11.5f, pale, false); d.style.whiteSpace = WhiteSpace.Normal; d.style.marginTop = 4; d.style.maxHeight = 36; c.Add(d); }
            e.Add(c);            rows.Add((e, src));
        }
        static VisualElement crestOf, crestIn; static bool crested;
        static void Crest(VisualElement tile, VisualElement into)
        {
            var q = tile.Q("Club", (string)null); if (q == null) return;
            try
            {
                var i = q.TryCast<UnityEngine.UIElements.Image>();
                if (i != null && i.image != null) { var t = i.image.TryCast<Texture2D>(); if (t != null) into.style.backgroundImage = new StyleBackground(t); else { var rt = i.image.TryCast<RenderTexture>(); if (rt != null) into.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt)); } }
                else if (i != null && i.sprite != null) into.style.backgroundImage = new StyleBackground(Background.FromSprite(i.sprite));
                else into.style.backgroundImage = new StyleBackground(q.resolvedStyle.backgroundImage);
                crested = i != null && (i.image != null || i.sprite != null) || !q.resolvedStyle.backgroundImage.IsEmpty();
            }
            catch (Exception e) { Core.L.LogWarning("crest: " + e.Message); }
        }

        static void Pointer(VisualElement root)
        {
            var mouse = Mouse.current; if (mouse == null) return; float now = Time.realtimeSinceStartup;
            if (header != null) { var par = header.hierarchy.parent.worldBound; var pb = panel.worldBound; if (!float.IsNaN(pb.yMax) && pb.height > 10) { header.style.left = 20 - par.x; header.style.top = pb.yMax - BarH / 2 - 18 - par.y; } }
            var p = Ui.ToPanel(mouse.position.ReadValue());
            var hit = root.panel.Pick(p); bool free = hit == null; int over = -1;
            for (; hit != null && !free; hit = hit.hierarchy.parent) free = hit.Pointer == menu.Pointer; // a menu or dialog on top takes the click
            bool onStart = free && startEl.worldBound.Contains(p), onMe = free && meEl != null && meEl.worldBound.Contains(p);
            if (free && open && sheet == null) over = rows.FindIndex(r => r.El.worldBound.Contains(p));
            for (int i = 0; i < rows.Count; i++)
            {
                // The tiles rise one after the other, and sink again when the start button hides them.
                float a = Mathf.Clamp01((now - born - 0.05f * i) / 0.32f); a = 1f - (1f - a) * (1f - a); if (!open) a = 1f - a;
                var st = rows[i].El.style; bool on = i == over; st.opacity = a; st.translate = new StyleTranslate(new Translate(new Length(0f), new Length((1f - a) * 60f - (on ? 5f : 0f)), 0f));
                Ui.Border(rows[i].El, Rim(on, 0.30f));
            }
            var hot = new Color(0.36f, 0.66f, 1f, 0.26f); startEl.style.backgroundColor = onStart ? hot : Color.clear; if (meEl != null) Ui.Border(meEl, Rim(onMe, 0.40f));
            if (sheet != null)
            {
                int k = free ? picks.FindIndex(x => x.El.worldBound.Contains(p)) : -1; for (int i = 0; i < picks.Count; i++) picks[i].El.style.backgroundColor = i == k ? hot : Color.clear;
                if (mouse.leftButton.wasPressedThisFrame) { downPick = k; if (free && k < 0 && !sheet.worldBound.Contains(p)) { Close(); down = null; return; } }
                if (mouse.leftButton.wasReleasedThisFrame && k >= 0 && k == downPick) { downPick = -1; picks[k].Do(); }
                return;
            }
            var target = over >= 0 ? rows[over].El : onStart ? startEl : onMe ? meEl : null;
            if (mouse.leftButton.wasPressedThisFrame) down = target;
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                if (target != null && down != null && down.Pointer == target.Pointer) { if (over >= 0) rows[over].Src.SimulateButtonClick(false); else if (onStart) OpenList(); else profile.SimulateButtonClick(false); }
                down = null;
            }
        }
        static Color Rim(bool on, float a) => Theme.Light ? (on ? new Color(0.10f, 0.42f, 0.88f, 1f) : new Color(0.30f, 0.50f, 0.80f, a + 0.10f)) : on ? new Color(1f, 1f, 1f, 0.95f) : Theme.Gray ? new Color(1f, 1f, 1f, a * 0.6f) : new Color(0.7f, 0.86f, 1f, a);
        // Outside the blue theme the colour of a tile lives in its picture.
        static readonly Color[] deep = { new Color(0.09f, 0.42f, 0.88f), new Color(0.09f, 0.42f, 0.88f), new Color(0.02f, 0.50f, 0.66f), new Color(0.30f, 0.33f, 0.82f), new Color(0.03f, 0.53f, 0.52f), new Color(0.16f, 0.30f, 0.62f) };
        static Color Sign(int i) => Theme.Light ? deep[i] : Theme.Gray ? Color.Lerp(deep[i], Color.white, 0.55f) : Color.white;

        // The start button opens a small menu: the theme, the ways into the game and the look of the desktop.
        static VisualElement sheet; static bool listed; static int downPick = -1; static readonly List<(VisualElement El, Action Do)> picks = new List<(VisualElement, Action)>();
        static void Close() { if (sheet != null) sheet.RemoveFromHierarchy(); sheet = null; listed = false; picks.Clear(); }
        public static void OpenList()
        {
            Close(); listed = true; sheet = Ui.Box(Theme.C(new Color(0.035f, 0.10f, 0.24f, 1f))); var s = sheet.style; s.position = Position.Absolute; s.width = 460; s.left = new StyleLength(new Length(50f, LengthUnit.Percent)); s.marginLeft = -230; s.bottom = BarH + 12; s.backgroundImage = new StyleBackground(Ui.Tex("s_block.png")); Ui.Radius(sheet, 14); Ui.Border(sheet, Rim(false, 0.38f)); Ui.Pad(sheet, 18, 16);
            var ink = Theme.C(Color.white); sheet.Add(Line("테마", 15, ink, true)); var three = new VisualElement(); three.style.flexDirection = FlexDirection.Row; three.style.justifyContent = Justify.SpaceBetween; three.style.marginTop = 10; sheet.Add(three);
            Look(three, "블루", "Blue", new Color(0.05f, 0.17f, 0.40f), new Color(0.12f, 0.50f, 1f)); Look(three, "라이트", "Light", new Color(0.89f, 0.93f, 0.98f), new Color(0.20f, 0.52f, 0.95f)); Look(three, "다크", "Dark", new Color(0.12f, 0.13f, 0.15f), new Color(0.42f, 0.45f, 0.50f));
            var h = Line("시작", 15, ink, true); h.style.marginTop = 16; h.style.marginBottom = 4; sheet.Add(h);
            foreach (var g in goes) { var x = g; Pick(sheet, x.Title, x.Pic, () => { Close(); x.B.SimulateButtonClick(false); }); }
            if (profile != null) Pick(sheet, "감독 프로필", "me", () => { Close(); profile.SimulateButtonClick(false); });
            var fh = Line("기능", 15, ink, true); fh.style.marginTop = 12; fh.style.marginBottom = 4; sheet.Add(fh);
            var f1 = Features.Row(Features.Tabs, Core.Enabled.Value, Core.ToggleKey.Value); sheet.Add(f1); picks.Add((f1, () => { Features.SetTabs(!Core.Enabled.Value); OpenList(); })); var f2 = Features.Row(Features.Skin, true, Core.DeskKey.Value); sheet.Add(f2); picks.Add((f2, () => { Close(); Features.SetSkin(false); })); var f3 = Features.Row(Features.Update, Core.Updates.Value, "지금 " + Core.Version); sheet.Add(f3); picks.Add((f3, () => { Updater.Set(!Core.Updates.Value); OpenList(); }));
            var foot = new VisualElement(); foot.style.flexDirection = FlexDirection.Row; foot.style.justifyContent = Justify.SpaceBetween; foot.style.marginTop = 10; foot.style.paddingTop = 8; foot.style.borderTopWidth = 1; foot.style.borderTopColor = Theme.Line; sheet.Add(foot);
            Pick(foot, open ? "타일 숨기기" : "타일 보이기", null, () => { Close(); open = !open; born = Time.realtimeSinceStartup; }); Pick(foot, Desk.IsDock ? "작업 표시줄로 바꾸기" : "Dock으로 바꾸기", null, () => { Core.DeskStyle.Value = Desk.IsDock ? "Taskbar" : "Dock"; OpenList(); }); Pick(foot, "색상 바꾸기", null, () => { Close(); Picker.Show(); });
            float k = Mathf.Min(1f, (Css.Area().y - BarH - 24f) / 730f); s.transformOrigin = new StyleTransformOrigin(new TransformOrigin(new Length(50f, LengthUnit.Percent), new Length(100f, LengthUnit.Percent), 0f)); s.scale = new StyleScale(new Scale(new Vector3(k, k, 1f)));
            panel.Add(sheet); Css.Apply(sheet);
        }
        static void Pick(VisualElement into, string text, string pic, Action act)
        {
            var r = new VisualElement(); r.style.height = 38; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; Ui.Pad(r, 10, 0); Ui.Radius(r, 8);
            if (pic != null) { var i = Pic(pic + ".png", 28); if (pic != "me") i.style.unityBackgroundImageTintColor = Theme.C(Color.white); i.style.marginRight = 10; r.Add(i); }
            r.Add(Line(text, 13.5f, Theme.C(Color.white), false)); into.Add(r); picks.Add((r, act));
        }
        static void Look(VisualElement into, string title, string mode, Color ground, Color bar)
        {
            bool on = Theme.Mode == mode; var c = new VisualElement(); c.style.width = 134; c.style.height = 112; Ui.Radius(c, 10); Ui.Pad(c, 7, 7); Ui.Border(c, on ? new Color(0.20f, 0.56f, 1f, 1f) : Rim(false, 0.22f));
            var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.style.height = 68; v.style.backgroundColor = ground; Ui.Radius(v, 7); v.style.overflow = Overflow.Hidden; v.style.justifyContent = Justify.FlexEnd;
            var w = new VisualElement(); w.style.position = Position.Absolute; w.style.left = 10; w.style.top = 10; w.style.width = 46; w.style.height = 30; w.style.backgroundColor = Color.Lerp(ground, bar, 0.75f); Ui.Radius(w, 4); v.Add(w); var u = new VisualElement(); u.style.position = Position.Absolute; u.style.left = 62; u.style.top = 10; u.style.width = 34; u.style.height = 30; u.style.backgroundColor = Color.Lerp(ground, bar, 0.35f); Ui.Radius(u, 4); v.Add(u); var b = new VisualElement(); b.style.height = 12; b.style.backgroundColor = Color.Lerp(ground, bar, 0.5f); v.Add(b); c.Add(v);
            var t = Line(on ? title + "  ✓" : title, 13, Theme.C(Color.white), on); t.style.marginTop = 7; t.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(t); into.Add(c); picks.Add((c, () => { if (Theme.Mode != mode) { Core.ThemeMode.Value = mode; Repaint(); } }));
        }
        static readonly List<(string Title, string Pic, SIButton B)> goes = new List<(string, string, SIButton)>();
        public static string Press(int i) { rows[i].Src.SimulateButtonClick(false); return "pressed " + i; }
    }
    // The logo screen from launch until the start screen is ready.
    public static class Splash
    {
        static float born = -1, end = -1; static bool done; public static bool Done => done; static float menuSeen = -1;
        public static void Ready() { if (menuSeen < 0) menuSeen = Time.realtimeSinceStartup; }
        static readonly GUIStyle style = new GUIStyle();
        static void Fill(Rect r, Texture2D t) { style.normal.background = t; style.Draw(r, false, false, false, false); }
        public static void Draw()
        {
            if (done || Event.current.type != EventType.Repaint) return;
            float now = Time.realtimeSinceStartup; if (born < 0) born = now;
            if (!Core.DeskEnabled.Value || !Core.ShowSplash.Value) { done = true; return; }
            if (end < 0 && ((menuSeen > 0 && now > menuSeen + 0.8f && now > born + 3f) || now > born + 60f || (now > born + 2f && Keyboard.current != null && Keyboard.current.escapeKey.isPressed))) end = now;
            float a = end < 0 ? Mathf.Clamp01((now - born) / 0.5f + 0.3f) : 1f - (now - end) / 0.6f; if (a <= 0) { done = true; return; }
            float w = Screen.width, h = Screen.height, lw = w * 0.34f, lh = lw * 176f / 608f; GUI.depth = -1000;
            GUI.color = new Color(1f, 1f, 1f, end < 0 ? 1f : a); float ch = Mathf.Max(h, w * 9f / 16f), cw = ch * 16f / 9f; Fill(new Rect((w - cw) / 2, (h - ch) / 2, cw, ch), Ui.Tex("wallpaper.jpg"));
            GUI.color = new Color(1f, 1f, 1f, a); Fill(new Rect((w - lw) / 2, h * 0.44f - lh / 2, lw, lh), Ui.Logo());
            // A bar with a light that runs along it.
            float bw = lw * 0.62f, bh = Mathf.Max(3f, h * 0.0035f), x = (w - bw) / 2, y = h * 0.62f, t = Mathf.Repeat(now - born, 1.6f) / 1.6f, sw = bw * 0.34f, sx = x - sw + (bw + sw) * t, l = Mathf.Max(x, sx), r = Mathf.Min(x + bw, sx + sw);
            GUI.color = Theme.Light ? new Color(0.10f, 0.30f, 0.60f, 0.20f * a) : new Color(1f, 1f, 1f, 0.18f * a); Fill(new Rect(x, y, bw, bh), Texture2D.whiteTexture);
            GUI.color = Theme.Light ? new Color(0.09f, 0.45f, 0.92f, a) : Theme.Gray ? new Color(0.86f, 0.89f, 0.94f, a) : new Color(0.36f, 0.75f, 1f, a); if (r > l) Fill(new Rect(l, y, r - l, bh), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
