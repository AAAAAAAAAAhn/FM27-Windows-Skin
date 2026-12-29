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
        static readonly string[] Names = { "색상", "작업 표시줄", "화면", "탭과 창", "업데이트와 정보" };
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
        static string shows; static string Now => Desk.Side + Core.DeskStyle.Value + (Core.Pins.Value == "") + Core.Enabled.Value + Core.DeskEnabled.Value + Core.Updates.Value + Core.SideBar.Value + Core.HomeNew.Value + Core.GameChart.Value + Core.ShowNumbers.Value + Core.ShowClock.Value + Core.ShowDate.Value + Aside.Based;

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
                case 1: Taskbar(); break;
                case 2:
                    if (Aside.Based) { var w = Say(page, "홈, 메시지, 선수 화면의 배치와 목록의 숫자는 게임 환경 설정에서 고른 FM Windows 스킨이 맡습니다.", 13, Soft).style; w.whiteSpace = WhiteSpace.Normal; w.marginBottom = 16; }
                    else {
                    Toggle("홈 새 배치", "홈 화면을 세 칸 배치로 봅니다. 끄면 게임 원래 홈입니다.", Core.HomeNew.Value, () => Core.HomeNew.Value = !Core.HomeNew.Value);
                    Toggle("선수 목록 숫자 표시", "컨디션, 경기 감각, 사기를 아이콘 대신 숫자로 봅니다.", Core.ShowNumbers.Value, () => Core.ShowNumbers.Value = !Core.ShowNumbers.Value);
                    Toggle("스킨 능력 그래프", "선수 화면 그래프를 스킨의 일곱 항목으로 봅니다. 끄면 게임 원래 그래프입니다.", !Core.GameChart.Value, () => Core.GameChart.Value = !Core.GameChart.Value); }
                    Toggle("Pretendard 글꼴", "끄면 게임 글꼴을 씁니다. 게임을 다시 켜면 모두 바뀝니다.", Core.UseFont.Value, () => Core.UseFont.Value = !Core.UseFont.Value);
                    Toggle("시작 로고", "게임을 켤 때 FM Windows 로고를 보여 줍니다.", Core.ShowSplash.Value, () => Core.ShowSplash.Value = !Core.ShowSplash.Value);
                    break;
                case 3:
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
            if (win == null) return; Windows.Keep(win); if (again > 0 && Time.realtimeSinceStartup > again || section > 0 && !win.Min && shows != Now) Fill(); bool t = Shown && Picker.Typing; if (t != typing) { typing = t; KeyGuard.Block(t); }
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
