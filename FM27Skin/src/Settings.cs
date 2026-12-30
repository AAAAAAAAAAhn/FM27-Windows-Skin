using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The settings of all three plugins in a window of their own. It is a window like those of the browser plugin: dragged, sized, put away
    // to the taskbar, maximised and closed the same way. On the left the sections, on the right what belongs to the chosen one.
    public static class Settings
    {
        static readonly string[] Names = { "색상", "글꼴", "배경화면", "작업 표시줄", "화면", "탭과 창", "업데이트와 정보" };
        const float Wide = 980f, High = 640f, Nav = 214f;
        static Win win; static VisualElement body, side, page; static int section; static float again; static bool typing;
        static readonly List<(VisualElement El, Action Do, Color Base)> hits = new List<(VisualElement, Action, Color)>(); static int over = -1, down = -1;
        static Color Ink => Picker.Ink; static Color Soft => Picker.Soft;
        static Color Plate => Theme.Light ? new Color(1f, 1f, 1f, 0.72f) : new Color(1f, 1f, 1f, 0.055f); static Color Lit => new Color(0.45f, 0.60f, 0.85f, 0.24f);

        public static bool Shown => win != null && !win.Min;
        public static void Open() => Open(section); public static void Open(string name) { int i = Array.IndexOf(Names, name); Open(i < 0 ? section : i); }
        static void Open(int s)
        {
            bool turn = s != section || win == null; section = s;
            if (win == null)
            {
                body = new VisualElement { name = "FMWindowsSettings" }; body.style.flexDirection = FlexDirection.Row;
                win = Windows.Open("설정", body, new Vector2(Wide, High), Signs.App, Gone); if (win == null) return;
            }
            if (turn) Fill(); win.Min = false; Windows.Front(win); Windows.Focus = win; Windows.Apply(win); Bar.Dirty();
        }
        // The key of the colours: opens their page, and closes the window when it is there already.
        public static bool Colours() { if (Shown && section == 0) Close(); else Open(0); return true; }
        public static void Close() { if (win != null) Windows.Close(win); }
        static void Gone() { Picker.Flush(); win = null; body = side = page = null; hits.Clear(); over = down = -1; if (typing) { typing = false; KeyGuard.Block(false); } }
        public static void Repaint() { if (win != null) again = Time.realtimeSinceStartup + 0.12f; }

        // ---- the pieces
        static VisualElement Box(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static Label Say(VisualElement into, string t, float size, Color c, bool bold = false) { var l = Ui.Text(t, size); l.style.color = c; l.style.flexShrink = 0; into.Add(l); Css.Apply(l, bold); return l; }
        static void Press(VisualElement e, Action act, Color rest) { e.pickingMode = PickingMode.Position; e.style.backgroundColor = rest; hits.Add((e, act, rest)); }
        static void Head(string t, float gap = 0) { var l = Say(page, t, 14, Ink, true); l.style.marginTop = gap; l.style.marginBottom = 8; }

        static VisualElement Card(string title, string note, VisualElement end, Action act, VisualElement into = null)
        {
            var r = Box(true); r.style.minHeight = 62; r.style.marginBottom = 6; Ui.Pad(r, 18, 8); Ui.Radius(r, 9); Ui.Border(r, Theme.Line); r.style.backgroundColor = Plate; (into ?? page).Add(r);
            var c = Box(); c.style.flexGrow = 1; c.style.flexShrink = 1; r.Add(c); Say(c, title, 14, Ink); if (note != null) { var n = Say(c, note, 12, Soft); n.style.marginTop = 3; } if (end != null) { end.style.marginLeft = 16; r.Add(end); }
            if (act != null) Press(r, act, Plate); return r;
        }
        static void Toggle(string title, string note, bool on, Action act) => Card(title, note, Features.Switch(on), () => { act(); Fill(); });
        static Label Word(string t) { var l = Ui.Text(t, 13); l.style.color = Soft; l.style.flexShrink = 0; return l; }

        // A small screen that shows where the bar stands and what it looks like.
        static void Look(VisualElement into, string title, bool on, int at, bool dock, Action act)
        {
            var c = Box(); c.style.width = 158; c.style.marginRight = 10; Ui.Pad(c, 9, 9); Ui.Radius(c, 10); Ui.Border(c, on ? Theme.Accent : Theme.Line); if (on) c.style.borderBottomWidth = 3; into.Add(c);
            var v = Box(); v.style.height = 82; Ui.Radius(v, 6); v.style.overflow = Overflow.Hidden; v.style.backgroundImage = new StyleBackground(Ui.Tex("wallpaper.jpg")); v.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Cover)); Ui.Border(v, Theme.Line); c.Add(v);
            bool up = at > 1; var b = Box(!up); var s = b.style; s.position = Position.Absolute; s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.backgroundColor = Theme.Light ? new Color(0.98f, 0.99f, 1f, 0.95f) : new Color(0.03f, 0.05f, 0.10f, 0.85f); const float t = 13f; float edge = dock ? 4f : 0f, half = dock ? 24f : 0f;
            if (up) { s.width = t; s.top = half * 0.55f; s.bottom = half * 0.55f; if (at == 2) s.left = edge; else s.right = edge; } else { s.height = t; s.left = half; s.right = half; if (at == 0) s.bottom = edge; else s.top = edge; }
            if (dock) Ui.Radius(b, 5); for (int i = 0; i < 5; i++) { var d = Box(); d.style.width = 6; d.style.height = 6; d.style.marginLeft = d.style.marginRight = d.style.marginTop = d.style.marginBottom = 1.5f; Ui.Radius(d, 2); d.style.backgroundColor = Theme.Accent; b.Add(d); } v.Add(b);
            var l = Say(c, title, 13, Ink, on); l.style.marginTop = 8; l.style.unityTextAlign = TextAnchor.MiddleCenter; Press(c, act, Color.clear);
        }

        // What the page shows can also be changed elsewhere, by a key or a menu.
        static string shows; static string Now => Desk.Side + Core.DeskStyle.Value + (Core.Pins.Value == "") + Core.Enabled.Value + Core.DeskEnabled.Value + Core.Updates.Value + Core.SideBar.Value + Core.HomeNew.Value + Core.GameChart.Value + Core.ShowNumbers.Value + Core.ShowClock.Value + Core.ShowDate.Value + Aside.Based + Core.UseFont.Value + "/" + Core.TextSize.Value + "/" + Core.FontChoice.Value + Core.Wallpaper.Value + Core.MailPhoto.Value + "/" + Core.PlayerPhoto.Value + "/" + Core.PanelClear.Value + "/" + Taste.Turn;

        // ---- the window's content
        static void Fill()
        {
            if (win == null) return; Picker.Flush(); again = 0; hits.Clear(); over = down = -1; body.Clear(); shows = Now;
            side = Box(); side.style.width = Nav; side.style.flexShrink = 0; Ui.Pad(side, 12, 16); side.style.borderRightWidth = 1; side.style.borderRightColor = Theme.Line; body.Add(side);
            var top = Box(true); top.style.marginBottom = 18; top.style.paddingLeft = 6; side.Add(top); top.Add(Ui.Img("start.png", 34)); var who = Box(); who.style.marginLeft = 11; top.Add(who); Say(who, "FM Windows", 14.5f, Ink, true); Say(who, Core.Version, 12, Soft).style.marginTop = 1;
            for (int i = 0; i < Names.Length; i++)
            {
                int k = i; bool on = i == section; var r = Box(true); r.style.height = 40; r.style.marginBottom = 3; Ui.Pad(r, 12, 0); Ui.Radius(r, 7); r.style.borderLeftWidth = 3; r.style.borderLeftColor = on ? Theme.Accent : Color.clear; Say(r, Names[i], 13.5f, on ? Ink : Soft, on); side.Add(r); Press(r, () => Open(k), on ? Plate : Color.clear);
            }
            page = Box(); page.style.flexGrow = 1; page.style.flexShrink = 1; page.style.maxWidth = 1100; Ui.Pad(page, 34, 22); body.Add(page); Say(page, Names[section], 22, Ink, true).style.marginBottom = 18;
            switch (section)
            {
                case 0: page.Add(Picker.Build()); break;
                case 1: Letters(); break;
                case 2: Walls(); break;
                case 3: Taskbar(); break;
                case 4:
                    if (Aside.Based) { var w = Say(page, "홈, 메시지, 선수 화면의 배치와 목록의 숫자는 게임 환경 설정에서 고른 FM Windows 스킨이 맡습니다.", 13, Soft).style; w.whiteSpace = WhiteSpace.Normal; w.marginBottom = 16; }
                    else {
                    Toggle("홈 새 배치", "홈 화면을 세 칸 배치로 봅니다. 끄면 게임 원래 홈입니다.", Core.HomeNew.Value, () => Core.HomeNew.Value = !Core.HomeNew.Value);
                    Toggle("선수 목록 숫자 표시", "컨디션, 경기 감각, 사기를 아이콘 대신 숫자로 봅니다.", Core.ShowNumbers.Value, () => Core.ShowNumbers.Value = !Core.ShowNumbers.Value);
                    Toggle("스킨 능력 그래프", "선수 화면 그래프를 스킨의 일곱 항목으로 봅니다. 끄면 게임 원래 그래프입니다.", !Core.GameChart.Value, () => Core.GameChart.Value = !Core.GameChart.Value); }
                    Percent("수신함 사진 크기", "메시지 화면 왼쪽 위에 나오는 보낸 사람 사진입니다.", Taste.Mail, Taste.Least, Taste.Most, Taste.SetMail);
                    Percent("선수 프로필 사진 크기", "선수 화면 왼쪽의 큰 사진입니다. 100%가 카드에 들어가는 가장 큰 크기입니다.", Taste.Player, Taste.LeastPlayer, Taste.MostPlayer, Taste.SetPlayer);
                    Toggle("경기 중 다른 플러그인 단추 숨기기", "톡, 단톡방, 스태프 단추를 경기 중에만 감춥니다. 경기가 끝나면 다시 나옵니다.", Core.QuietMatch.Value, () => Core.QuietMatch.Value = !Core.QuietMatch.Value);
                    Toggle("시작 로고", "게임을 켤 때 FM Windows 로고를 보여 줍니다.", Core.ShowSplash.Value, () => Core.ShowSplash.Value = !Core.ShowSplash.Value);
                    break;
                case 5:
                    Toggle("탭과 창", "화면을 탭으로 나누거나 창으로 띄웁니다.  " + Core.ToggleKey.Value, Core.Enabled.Value, () => Features.SetTabs(!Core.Enabled.Value));
                    Toggle("새 탭을 뒤에서 열기", "Ctrl+클릭한 화면을 새 탭에 열고 지금 화면에 머무릅니다.", Core.Background.Value, () => Core.Background.Value = !Core.Background.Value);
                    Toggle("사이드바 남기기", "스킨을 껐을 때 최대화한 창이 다른 스킨의 사이드바를 가리지 않습니다.", Core.SideBar.Value, () => Core.SideBar.Value = !Core.SideBar.Value);
                    break;
                default:
                    Toggle("업데이트 알림", "새 버전이 나오면 게임 안에서 알려 줍니다. 지금 " + Core.Version, Core.Updates.Value, () => Updater.Set(!Core.Updates.Value));
                    Toggle("스킨", "작업 표시줄, 테마, 배경과 화면 배치를 씁니다.", Core.DeskEnabled.Value, () => Features.SetSkin(!Core.DeskEnabled.Value));
                    Head("단축키", 16);
                    foreach (var k in new[] { ("시작 메뉴", Core.StartKey.Value), ("스킨 켜기/끄기", Core.DeskKey.Value), ("탭과 창 켜기/끄기", Core.ToggleKey.Value), ("색상 설정", Core.ColourKey.Value) })
                    { var r = Box(true); r.style.height = 32; Ui.Pad(r, 18, 0); r.style.borderBottomWidth = 1; r.style.borderBottomColor = Theme.Line; page.Add(r); var n = Say(r, k.Item1, 13, Ink); n.style.flexGrow = 1; Say(r, k.Item2, 13, Soft); }
                    break;
            }
            try { Ui.ApplyFont(body); } catch { }
        }
        // ---- the font, the wallpaper and the picture above the messages
        static int fontPage = -1, wallPage = -1; static string fontWas, wallWas; const int FontsAt = 15, WallsAt = 8;
        static VisualElement Button(VisualElement into, string text, Action act, bool can = true)
        {
            var e = Box(); var q = e.style; q.height = 34; q.justifyContent = Justify.Center; q.alignItems = Align.Center; q.flexShrink = 0; q.marginRight = 8; Ui.Pad(e, 15, 0); Ui.Radius(e, 8); Ui.Border(e, Theme.Line); Say(e, text, 13, can ? Ink : Soft); if (can) Press(e, act, Plate); else e.style.opacity = 0.45f; into.Add(e); return e;
        }
        static VisualElement Grid() { var g = Box(true); g.style.flexWrap = Wrap.Wrap; g.style.alignItems = Align.FlexStart; g.style.alignContent = Align.FlexStart; g.style.marginRight = -10; g.style.flexShrink = 0; page.Add(g); return g; }
        static VisualElement Tile(VisualElement into, bool on, float width, float high, Action act)
        {
            var c = Box(); c.style.width = Length.Percent(width); c.style.height = high; c.style.paddingRight = 10; c.style.paddingBottom = 8; var i = Box(); i.style.flexGrow = 1; Ui.Radius(i, 9); Ui.Border(i, on ? Theme.Accent : Theme.Line); if (on) i.style.borderBottomWidth = 3; c.Add(i); into.Add(c); Press(i, act, Plate); return i;
        }
        static void Foot(string add, bool font, string folder, int at, int pages, Action<int> turn)
        {
            var f = Box(true); f.style.marginTop = 8; f.style.flexShrink = 0; page.Add(f); Button(f, add, () => Taste.Add(font)); Button(f, "폴더 열기", () => Taste.Open(folder)); var n = Say(f, Taste.Note, 12.5f, Ink); n.style.flexGrow = 1; n.style.flexShrink = 1;
            if (pages > 1) { Button(f, "‹", () => { turn(at - 1); Fill(); }, at > 0); var t = Say(f, (at + 1) + " / " + pages, 13, Soft); t.style.marginRight = 8; Button(f, "›", () => { turn(at + 1); Fill(); }, at < pages - 1).style.marginRight = 0; }
        }
        static void Letters()
        {
            Fonts.Look(); var all = Fonts.All ?? new List<Fonts.Family>(); string now = Core.UseFont.Value + Core.FontChoice.Value + all.Count; int pages = Mathf.Max(1, (all.Count + 2 + FontsAt - 1) / FontsAt);
            if (fontPage < 0 || fontWas != now) { fontWas = now; int k = all.FindIndex(Taste.Uses); fontPage = k < 0 ? 0 : (k + 2) / FontsAt; } fontPage = Mathf.Clamp(fontPage, 0, pages - 1);
            Percent("글자 크기", "모든 화면의 글자를 키우거나 줄입니다. 크게 하면 긴 글자가 잘릴 수 있습니다.", Taste.Letters, Taste.LeastText, Taste.MostText, Taste.SetText, 5); var g = Grid();
            for (int i = fontPage * FontsAt; i < Mathf.Min(all.Count + 2, (fontPage + 1) * FontsAt); i++)
            {
                var f = i > 1 ? all[i - 2] : null; bool on = f != null ? Taste.Uses(f) : i == 0 ? Taste.FontTitle == "" : Taste.FontTitle == null; string set = f != null ? f.Text : i == 0 ? "" : null; var c = Tile(g, on, 33.33f, 74, () => { if (!on) { Taste.SetFont(set); } Fill(); }); Ui.Pad(c, 14, 0); c.style.justifyContent = Justify.Center;
                var t = Say(c, f != null ? f.Title : i == 0 ? "Pretendard" : "게임 글꼴", 16, Ink); var n = Say(c, i == 0 ? "기본" : i == 1 ? "스킨 글꼴을 쓰지 않습니다" : f.Added ? "직접 추가한 글꼴" : "가나다 라마바 Abc 0123", 12, Soft); n.style.marginTop = 3; foreach (var l in new[] { t, n }) { l.style.overflow = Overflow.Hidden; l.style.textOverflow = TextOverflow.Ellipsis; }
                UnityEngine.TextCore.Text.FontAsset face = null; try { face = i == 0 ? Css.Font("Pretendard-Medium.ttf!") : f != null ? Css.Load(f.Plain.Path, f.Plain.Index, 40, 512) : null; } catch { } if (face != null) foreach (var l in new[] { t, n }) l.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(face));
            }
            if (Fonts.All == null) Say(page, "이 컴퓨터의 글꼴을 찾는 중입니다", 13, Soft); Foot("글꼴 파일 추가", true, Fonts.Folder, fontPage, pages, k => fontPage = k);
        }
        static void Walls()
        {
            var all = Taste.Files(); var l = new List<string> { "" }; if (!Aside.Based) l.Add("Game"); l.AddRange(all); string now = Core.Wallpaper.Value; int at = l.FindIndex(x => x.Equals(now, StringComparison.OrdinalIgnoreCase)); if (at < 0) at = 0; int pages = (l.Count + WallsAt - 1) / WallsAt;
            if (wallPage < 0 || wallWas != now) { wallWas = now; wallPage = at / WallsAt; } wallPage = Mathf.Clamp(wallPage, 0, pages - 1);
            Percent("패널 투명도", "화면의 칸을 비치게 해서 배경이 보이게 합니다. 메뉴와 창은 그대로입니다.", Taste.Clear, 0, Taste.MostClear, Taste.SetClear, 10, 0); var g = Grid();
            for (int i = wallPage * WallsAt; i < Mathf.Min(l.Count, (wallPage + 1) * WallsAt); i++)
            {
                string f = l[i]; bool on = i == at; var c = Tile(g, on, 25f, 138, () => { if (!on) Taste.SetWall(f); Fill(); }); Ui.Pad(c, 7, 7); var v = Box(); v.style.height = 88; Ui.Radius(v, 6); v.style.overflow = Overflow.Hidden; v.style.backgroundColor = new Color(0f, 0f, 0f, 0.25f); v.style.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Cover)); c.Add(v);
                v.style.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center)); v.style.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
                if (f == "") v.style.backgroundImage = new StyleBackground(Ui.Tex("wallpaper.jpg")); else if (f != "Game") Taste.Small(f, v); var t = Say(c, f == "" ? "기본 배경" : f == "Game" ? "게임 원래 배경" : System.IO.Path.GetFileNameWithoutExtension(f), 12.5f, Ink, on); t.style.marginTop = 7; t.style.unityTextAlign = TextAnchor.MiddleCenter; t.style.overflow = Overflow.Hidden; t.style.textOverflow = TextOverflow.Ellipsis;
            }
            Foot("사진 추가", false, Taste.Pictures, wallPage, pages, k => wallPage = k);
        }
        static void Percent(string title, string note, int n, int least, int most, Action<int> set, int step = 10, int usual = 100)
        {
            var b = Box(true); void Set(int v) { set(v); Fill(); } b.style.flexShrink = 0; if (n != usual) Button(b, "기본값", () => Set(usual)); Button(b, "−", () => Set(n - step), n > least); var t = Say(b, n + "%", 14, Ink, true); t.style.width = 50; t.style.unityTextAlign = TextAnchor.MiddleCenter; t.style.marginRight = 8; Button(b, "+", () => Set(n + step), n < most).style.marginRight = 0; var card = Card(title, note, b, null); var words = card.hierarchy[0]; words.style.flexBasis = 0; words.style.overflow = Overflow.Hidden; words.hierarchy[1].style.whiteSpace = WhiteSpace.Normal;
        }
        static void Taskbar()
        {
            Head("모양"); var a = Box(true); a.style.flexShrink = 0; a.style.marginBottom = 12; page.Add(a); bool dock = Desk.IsDock; int at = Desk.Side;
            Look(a, "작업 표시줄", !dock, at, false, () => { if (Desk.IsDock) Desk.SwapStyle(); Fill(); }); Look(a, "Dock", dock, at, true, () => { if (!Desk.IsDock) Desk.SwapStyle(); Fill(); });
            Head("위치"); var b = Box(true); b.style.flexShrink = 0; b.style.marginBottom = 12; page.Add(b); for (int i = 0; i < 4; i++) { int k = i; Look(b, Desk.Sides[i], at == i, i, dock, () => { Desk.SetSide(k); Fill(); }); }
            Head("시계와 날짜"); var t = Box(true); t.style.flexShrink = 0; page.Add(t);
            void Half(string name, bool on, Action act) { var r = Card(name, null, Features.Switch(on), () => { act(); Fill(); }, t); r.style.flexGrow = 1; r.style.flexBasis = 0; r.style.minHeight = 48; if (name == "시계") r.style.marginRight = 10; }
            Half("시계", Core.ShowClock.Value, () => Desk.SetClock(!Core.ShowClock.Value, Core.ShowDate.Value)); Half("날짜", Core.ShowDate.Value, () => Desk.SetClock(Core.ShowClock.Value, !Core.ShowDate.Value));
            Head("고정한 앱", 8); Card("처음 배치로 되돌리기", Core.Pins.Value == "" ? "지금 처음 배치입니다. 앱을 끌어서 순서를 바꾸거나 오른쪽 클릭으로 고정할 수 있습니다." : "직접 고정한 앱과 순서를 지우고 처음 상태로 돌립니다.", null, () => { Desk.ResetPins(); Fill(); });
        }

        // ---- every frame
        static bool Mine(Vector2 p) { if (!Shown || win.Frame.panel == null || !win.Frame.worldBound.Contains(p)) return false; var e = win.Frame.panel.Pick(p); for (; e != null; e = e.hierarchy.parent) if (e.Pointer == win.Frame.Pointer) return !win.Grip.worldBound.Contains(p); return false; }
        public static bool Free(Vector2 p) => Mine(p) && !Desk.MenuOpen;
        public static void Tick()
        {
            if (win == null) return; Windows.Keep(win); if (Shown && !win.Min) { if (section == 2) Taste.Watch(); else if (section == 1) Taste.WatchFonts(); } if (again > 0 && Time.realtimeSinceStartup > again || section > 0 && !win.Min && shows != Now) Fill(); bool t = Shown && Picker.Typing; if (t != typing) { typing = t; KeyGuard.Block(t); }
            // Put away it can only be found again on a bar; without one the button is not there.
            var way = Desk.Shown || Bar.Shown ? DisplayStyle.Flex : DisplayStyle.None; if (win.BMin.style.display != way) win.BMin.style.display = way; if (win.Min && way == DisplayStyle.None && !Home.Shown) Open(section);
            var m = UnityEngine.InputSystem.Mouse.current; if (m == null) return; var p = Ui.ToPanel(m.position.ReadValue()); int k = !Bar.Busy && Free(p) ? At(p) : -1; if (k == over) return;
            if (over >= 0 && over < hits.Count) hits[over].El.style.backgroundColor = hits[over].Base; over = k; if (k >= 0) hits[k].El.style.backgroundColor = Lit;
        }
        static int At(Vector2 p) => hits.FindIndex(h => h.El.panel != null && h.El.worldBound.Contains(p));
        // Only watches the button: the window underneath still hears of the click, for coming to the front.
        public static void Pointer(Vector2 screen, bool pressed, bool released)
        {
            if (!pressed && !released) return; var p = Ui.ToPanel(screen); int k = win != null && Free(p) ? At(p) : -1; if (pressed) down = k; if (!released) return; int was = down; down = -1; if (k >= 0 && k == was) hits[k].Do();
        }
        public static string Press(string text)
        {
            if (win == null) return "closed"; int k = hits.FindIndex(h => (UiFind.Text(h.El) ?? "").Contains(text)); if (k < 0) return Picker.Press(text) ? "done on the page of colours" : "not there"; hits[k].Do(); return "done " + win.Frame.worldBound;
        }
    }
}
