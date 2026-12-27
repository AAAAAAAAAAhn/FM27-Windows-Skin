using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static FM27Browser.Ui;

namespace FM27Browser
{
    public class App { public string Title, Screen; public SIButton Src; public bool Mark; public VisualElement El, Icon, Dot; public float Zoom = 1f; public Win Win; public string Pic, Id, Glyph; public uint Uid; public bool First, Extra; public int Order; public IntPtr Drawn; public Action Act; public float Jump; }

    // The desktop: wallpaper, a taskbar or dock with the game's own sections and bookmarks as apps, a launcher and a context menu.
    // Every app presses the game's original button, which is only moved out of sight, so the game does the navigation itself.
    public static class Desk
    {
        public static bool Shown; public static float Height => Shown ? (IsDock ? 60f : 52f) : 0f;
        public static bool IsDock => Core.DeskStyle.Value.Equals("Dock", StringComparison.OrdinalIgnoreCase);
        static readonly string[] Names = { "포털", "선수단", "전술", "영입", "훈련", "구단" }; static float blank; static int tries; // blank: a bookmark had no picture yet, the bar is made again a moment later
        static readonly string[] Screens = { "PortalScreen", "SquadScreen", "TacticalPlannerTool", "RecruitmentScreen", "TrainingScreen", "ClubScreen" };

        static VisualElement root, dock, pill, tray, tip, menu, start, wall; static Label tipText, clock, date1; static VisualElement clockBox;
        static VisualElement menuBar, marks, day, nav, body; static bool parked;
        static readonly List<App> apps = new List<App>(); static readonly List<App> items = new List<App>();
        static readonly List<(VisualElement, Action)> hot = new List<(VisualElement, Action)>();
        static string built; static float next, hoverSince; static App hover, pressed; static bool pressedStart; static VisualElement startEl; static string wallUsed;
        static Color White => Theme.C(new Color(0.94f, 0.96f, 1f, 1f)); static Color Dim => Theme.C(new Color(0.68f, 0.74f, 0.84f, 1f)); static readonly Color Hot = new Color(0.30f, 0.60f, 1f, 0.26f);
        // After the theme changed: everything drawn by the plugin is made again in the new colours.
        public static void Repaint() { bool keep = start != null && colours; built = null; if (wall != null) wall.RemoveFromHierarchy(); wall = null; wallUsed = null; if (tip != null) tip.RemoveFromHierarchy(); tip = null; CloseMenus(); foreach (var w in Windows.All) Windows.Dress(w); if (keep) { later = () => OpenStart(true); laterAt = Time.realtimeSinceStartup + 0.12f; } }
        // The start menu has two pages: the apps, and the colours.
        static bool colours; public static bool Colours() { if (!Shown || IsDock) return false; if (start != null && colours) CloseMenus(); else OpenStart(true); return true; }
        static void Page(VisualElement row, string name, bool colour)
        {
            bool on = colour == colours; var t = new VisualElement(); t.style.height = 34; t.style.justifyContent = Justify.Center; Pad(t, 14, 0); Radius(t, 7); t.style.marginRight = 4; t.style.borderBottomWidth = 3; t.style.borderBottomColor = on ? Theme.Accent : Color.clear; var l = Text(name, 14); l.style.color = colours ? on ? Picker.Ink : Picker.Soft : on ? White : Dim; t.Add(l); row.Add(t); hot.Add((t, () => OpenStart(colour)));
        }

        const string Days = "일월화수목금토";
        public static string ClockText(DateTime t) => (t.Hour < 12 ? "오전 " : "오후 ") + ((t.Hour + 11) % 12 + 1) + ":" + t.Minute.ToString("00");
        public static string DateText(DateTime t) => t.ToString("yyyy-MM-dd") + " (" + Days[(int)t.DayOfWeek] + ")";
        public static string LongDate(DateTime t) => t.Year + "년 " + t.Month + "월 " + t.Day + "일 " + Days[(int)t.DayOfWeek] + "요일";
        static VisualElement Find(string name) => root.Q(name, (string)null);
        public static VisualElement Root => root; public static VisualElement Named(string n) => root == null ? null : Find(n);
        public static List<App> Apps => apps; public static VisualElement Strip => dock;
        public static VisualElement Picture(string file, float size) => Img(file, size);
        public static VisualElement IconOf(App a, float size) => AppIcon(a, apps.IndexOf(a), size);
        public static void Heat(VisualElement e, Action act) => hot.Add((e, act));
        public static void Cool(VisualElement e) => hot.RemoveAll(h => h.Item1.Pointer == e.Pointer);
        public static void SwapStyle() { Core.DeskStyle.Value = IsDock ? "Taskbar" : "Dock"; foreach (var w in Windows.All) Windows.Dress(w); Show(true); }
        public static void PressGameSearch() { SIButton b = null; Each(Find("NonDiegeticContainer"), e => { if (b == null && UiFind.Visible(e)) b = e.TryCast<SIButton>(); }); if (b != null) b.SimulateButtonClick(false); }

        // The original element stays alive (its texts and buttons keep working) but far outside the screen.
        public static void Park(VisualElement e, bool on)
        {
            if (e == null) return;
            if (on) { e.style.position = Position.Absolute; e.style.left = -6000; } else { e.style.position = StyleKeyword.Null; e.style.left = StyleKeyword.Null; }
        }
        static void Hide(VisualElement e, bool on) { if (e != null) { if (on) e.style.display = DisplayStyle.None; else e.style.display = StyleKeyword.Null; } }

        public static float NavLeft => 152f;
        public static float NavRight { get { try { var r = Find("RightAlignedContainer"); var n = r == null ? null : r.Q("NonDiegeticContainer", (string)null); return n == null ? 1000f : n.worldBound.x - 10f; } catch { return 1000f; } } }

        static bool loading; public static string State => "loading=" + loading + " shown=" + Shown + " home=" + Home.Shown + " wall=" + (wall == null ? "none" : wallUsed + (wall.panel == null ? " detached" : ""));
        public static void Tick(VisualElement gameRoot, bool inGame)
        {
            float now = Time.realtimeSinceStartup;
            if (gameRoot != null && gameRoot != root) { root = gameRoot; dock = null; menuBar = null; built = null; parked = false; wall = null; menu = start = tip = null; Shown = false; }
            if (root == null) return;
            if (Look.Turn(ref next, 0.4f))
            {
                bool match = false; var mb = Look.Up(root, "MenuBodyMatch"); if (mb != null && mb.hierarchy.childCount > 0) match = true;
                bool want = inGame && !match && Core.DeskEnabled.Value;
                // While a career loads the game shows its own neon pitch behind everything, until the first screen is there.
                var ls = Look.Up(root, "LoadingScreen"); if (ls != null) for (int i = 0; i < ls.hierarchy.childCount; i++) if (ls.hierarchy[i].name == "LoadingScreen") loading = true;
                bool day = !inGame && Core.DeskEnabled.Value && !Home.Shown && Prep(); bool off = matchDay && !day; matchDay = day; if (want || day) Strips(true); else if (off) Strips(false);
                if (want || match || Home.Shown || day || Look.Up(root, "GameCreationBackground") != null) loading = false;
                if (want) FindParts();
                Wall(want ? (string.IsNullOrEmpty(Core.Wallpaper.Value) ? "wallpaper.jpg" : Core.Wallpaper.Value) : !inGame && Home.Shown ? "home.jpg" : day ? (string.IsNullOrEmpty(Core.Wallpaper.Value) ? "wallpaper.jpg" : Core.Wallpaper.Value) : loading && Core.DeskEnabled.Value ? "wallpaper.jpg" : null);
                Waiting = day && apps.Count > 0 && Back() != null; bool stand = want || Waiting; career = want;
                if (stand != Shown || (want && !parked)) Show(stand); else if (!stand && Away()) { menuBar = null; FindParts(); Show(false); }
                if (Waiting) Clock(); else if (Shown) { Learn(); Collect(); if (built != null && blank == 0f && Stale()) { blank = now; tries = 0; } Clock(); try { Profile(); } catch (Exception e) { Core.L.LogWarning("profile: " + e.Message); stepUntil = 0; } }
            }
            if (later != null && now > laterAt) { var x = later; later = null; x(); }
            Going(now); Search.Tick(); if (!Shown) return;
            string key = (IsDock ? "D" : "T"); foreach (var a in apps) key += "|" + a.Title; key += "@" + Core.Pins.Value; key += "#"; foreach (var w in Windows.All) key += "|" + w.Ident + w.Title;
            if (key != built && start != null && pinsNow != Core.Pins.Value && built != "") { pinsNow = Core.Pins.Value; bool pad = IsDock; Build(); built = key; if (pad) Launchpad(); else OpenStart(); }
            else if (key != built && (start == null || built == null || built[0] != key[0])) { if (built == null || built[0] != key[0]) { Show(true); foreach (var w in Windows.All) Windows.Dress(w); } Build(); built = key; tries = 0; pinsNow = Core.Pins.Value; }
            else if (blank > 0f && now > blank) { blank = 0f; if (tries++ < 8 && menu == null && start == null) Build(); }
            Animate();
        }

        // Before a match the game has its own menu bar and no main screen; the team, the tactics and the player reports are full screens then.
        static bool matchDay;
        static bool Prep()
        {
            if (Look.Up(root, "MainMenu") != null || Look.Up(root, "OverviewPrototype") != null || Look.Up(root, "TeamTalkPanel") != null) return false;
            return Look.Up(root, "TeamSelectionTitleBar") != null;
        }
        // The way back to the career is open until the match begins, so the taskbar stands there too. The game has no menu on these pages:
        // an app first presses the game's own back button, as often as it takes, and opens when the career is there again.
        public static bool Waiting; static bool career; static Action go; static float goUntil, goNext;
        static SIButton Back()
        {
            var l = UQueryExtensions.Query(Look.Up(root, "TeamSelectionTitleBar"), "BackButton", (string)null).ToList();
            for (int i = 0; i < l.Count; i++) { var b = l[i].TryCast<SIButton>(); if (b != null && b.enabledInHierarchy && UiFind.Visible(b)) return b; }
            return null;
        }
        public static bool Leave(Action then) { if (!Waiting) return false; go = then; goUntil = Time.realtimeSinceStartup + 9f; goNext = 0f; return true; }
        static void Going(float now)
        {
            if (go == null) return; if (now > goUntil) { go = null; return; }
            if (career) { var x = go; go = null; later = x; laterAt = now + 0.7f; }
            else if (Waiting && now > goNext) { goNext = now + 1.5f; Back()?.SimulateButtonClick(false); }
        }
        // The game can rebuild its menu while the skin goes off, and there can be two of them for a while; whatever is still set aside then has to come back.
        // Looked for anew each time, but only in the layer of the title bar: what Look remembers may be the other one.
        static readonly string[] Aside = { "MenuBar", "BookmarksList" };
        static bool Away()
        {
            var bar = Look.Up(root, "MenuTitle"); if (bar == null) return false; bool any = false;
            foreach (string n in Aside)
            {
                var l = UQueryExtensions.Query(bar, n, (string)null).ToList();
                for (int i = 0; i < l.Count; i++) if (l[i].style.left.value.value < -5000f) { Park(l[i], false); any = true; }
            }
            return any;
        }
        // The strips in club colours. While pages change the bar of the career and that of a match day are there together, each with its own.
        static void Strips(bool hide)
        {
            foreach (string b in new[] { "OverviewTitleBar", "TeamSelectionTitleBar" }) { var bar = Look.Up(root, b); if (bar == null) continue; foreach (string n in new[] { "Gradients", "EntityGradient" }) { var e = bar.Q(n, (string)null); if (e != null && (e.style.display.keyword == StyleKeyword.Undefined && e.style.display.value == DisplayStyle.None) != hide) Hide(e, hide); } }
        }
        static void FindParts()
        {
            if (menuBar != null && menuBar.panel != null && marks != null && marks.panel != null) return;
            menuBar = Find("MenuBar"); marks = Find("BookmarksList"); day = Find("CurrentDayTutorialAnchor"); nav = Find("MainNav");
            body = Find("MenuBody"); parked = false;
        }

        static void Show(bool on)
        {
            Shown = on; parked = on;
            Park(menuBar, on); Park(marks, on); 
            Strips(on);
            if (nav != null) { if (on) nav.style.backgroundColor = new Color(0.04f, 0.12f, 0.30f, 0f); else nav.style.backgroundColor = StyleKeyword.Null; }
            foreach (string n in Bodies) { var e = Find(n); if (e != null) { if (on) e.style.marginBottom = Height; else e.style.marginBottom = StyleKeyword.Null; } }
            if (dock != null) dock.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) { CloseMenus(); if (tip != null) tip.style.display = DisplayStyle.None; }
            Bar.Dirty(); foreach (var w in Windows.All) Windows.Apply(w);
        }
        static readonly string[] Bodies = { "MenuBody", "ReportBody", "CardBody" };
        static void Wall(string want)
        {
            if (want == null) { if (wall != null) wall.RemoveFromHierarchy(); wall = null; wallUsed = null; return; }
            if (wall != null && wall.panel != null && wallUsed == want) { var up = wall.hierarchy.parent; if (up.hierarchy[up.hierarchy.childCount - 1].Pointer != wall.Pointer) wall.BringToFront(); return; }
            wallUsed = want; if (wall != null) wall.RemoveFromHierarchy(); wall = null;
            if (want.Equals("Game", StringComparison.OrdinalIgnoreCase)) return;
            var bg = Find("Background"); if (bg == null) return;
            wall = new VisualElement { name = "FM27DesktopWallpaper", pickingMode = PickingMode.Ignore }; var s = wall.style;
            s.position = Position.Absolute; s.left = 0; s.right = 0; s.top = 0; s.bottom = 0;
            Texture2D t; try { t = Tex(want == "home.jpg" || File.Exists(want) ? want : "wallpaper.jpg"); } catch (Exception e) { Core.L.LogWarning("wallpaper: " + e.Message); t = Tex("wallpaper.jpg"); }
            s.backgroundImage = new StyleBackground(t); s.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Cover));
            s.backgroundPositionX = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center)); s.backgroundPositionY = new StyleBackgroundPosition(new BackgroundPosition(BackgroundPositionKeyword.Center));
            bg.Add(wall);
        }


        // On a small screen the game empties the words of its bookmarks and keeps only the picture. The name last seen with that picture is used then.
        static readonly Dictionary<string, string> Usual = new Dictionary<string, string> { ["speech-bubble_medium"] = "메시지", ["player_medium"] = "1군", ["player-search_medium"] = "선수 데이터베이스", ["transfer_medium"] = "이적 활동", ["trophy_medium"] = "대회" };
        static string MarkName(SIButton b, string text, int place)
        {
            string pic = null; Each(b, e => { if (pic != null || e.name != "BookmarkImage") return; var en = e.GetClassesForIteration(); if (en != null) for (int i = 0; i < en.Count; i++) if (!en[i].StartsWith("unity-") && !en[i].StartsWith("margin-")) pic = en[i]; });
            var known = Core.KnownMarks.Value.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList(); int at = pic == null ? -1 : known.FindIndex(x => x.StartsWith(pic + "="));
            if (string.IsNullOrWhiteSpace(text)) return at >= 0 ? known[at].Substring(pic.Length + 1) : pic != null && Usual.TryGetValue(pic.Substring(pic.IndexOf("concepts-") < 0 ? 0 : pic.IndexOf("concepts-") + 9), out var usual) ? usual : "바로가기 " + place;
            if (pic != null && text.IndexOf('|') < 0) { string line = pic + "=" + text; if (at < 0) known.Add(line); else if (known[at] != line) known[at] = line; else return text; Core.KnownMarks.Value = string.Join("|", known); }
            return text;
        }
        static void Collect()
        {
            var found = new List<App>(); int k = 0;
            Each(menuBar, e => { if (e.name != "buttons-button-navigation-default") return; var b = e.TryCast<SIButton>(); if (b == null) return; string t = UiFind.Text(b); if (string.IsNullOrWhiteSpace(t)) t = k < apps.Count && apps[k].Screen != null && apps[k].Screen == (k < Screens.Length ? Screens[k] : "") ? apps[k].Title : k < Names.Length ? Names[k] : null; if (string.IsNullOrWhiteSpace(t) || found.Exists(x => x.Title == t)) return; string sc = k < Screens.Length ? Screens[k] : null; found.Add(new App { Title = t, Src = b, Screen = sc, Id = "s:" + (sc ?? t), Pic = k < 6 ? "app" + k + ".png" : null, First = true }); k++; });
            if (found.Count > 0) { found.Add(new App { Title = "달력", Screen = "CalendarTool", Pic = "cal.png", Act = OpenCalendar, Id = "cal", First = true }); found.Add(new App { Title = "내 프로필", Screen = "MyCareerMyProfileCard", Pic = "me.png", Act = OpenProfile, Id = "me", First = true }); }
            if (found.Count == 0) return;
            var places = Marks.All();
            if (places.Count == 0) Each(marks, e => { if (e.name != "BookmarkButton") return; var b = e.TryCast<SIButton>(); if (b == null) return; string t = MarkName(b, UiFind.Text(b), found.FindAll(x => x.Mark).Count + 1); found.Add(new App { Title = t, Src = b, Mark = true, Id = "t:" + t, First = true }); });
            else
            {
                // The bookmarks the game shows at the top come first; they are what the bar holds until the user arranges it.
                var bar = new List<string>(); Each(marks, e => { if (e.name == "BookmarkButton") { string c = IconClass(e); if (c != null) bar.Add(c); } });
                foreach (var p in places)
                {
                    if (found.Exists(x => x.Title == p.Title)) continue; var q = p; int w = Array.IndexOf(Marks.Wanted, p.Uid), top = p.Chosen ? bar.IndexOf(p.Icon ?? "") : -1;
                    screenOf.TryGetValue(p.Uid, out string sc); found.Add(new App { Title = p.Title, Mark = true, Uid = p.Uid, Id = "b:" + p.Uid, Glyph = p.Icon, Screen = sc, Act = () => Marks.Open(q), First = top >= 0, Extra = w < 0 && !p.Chosen, Order = top >= 0 ? top : 100 + (w < 0 ? 99 : w) });
                }
                found = found.Where(x => !x.Mark).Concat(found.Where(x => x.Mark).OrderBy(x => x.Order)).ToList();
            }
            bool same = found.Count == apps.Count; for (int i = 0; same && i < found.Count; i++) same = found[i].Id == apps[i].Id && found[i].Title == apps[i].Title && found[i].First == apps[i].First;
            if (same) { for (int i = 0; i < found.Count; i++) { apps[i].Src = found[i].Src; apps[i].Screen = found[i].Screen; apps[i].Act = found[i].Act; var it = items.Find(x => x.Id == apps[i].Id); if (it != null) it.Screen = apps[i].Screen; } return; }
            apps.Clear(); apps.AddRange(found);
        }
        static string IconClass(VisualElement b) { string pic = null; Each(b, e => { if (pic != null || e.name != "BookmarkImage") return; var en = e.GetClassesForIteration(); if (en != null) for (int i = 0; i < en.Count; i++) if (!en[i].StartsWith("unity-") && !en[i].StartsWith("margin-")) pic = en[i]; }); return pic; }
        // Which screen a bookmark leads to is learned the first time it is open; then its icon shows it as open.
        static readonly Dictionary<uint, string> screenOf = new Dictionary<uint, string>();
        static void Learn() { try { var m = Tabs.Mgr; if (m == null || Tabs.Armed) return; int i = m.m_current.Value; if (i < 0 || i >= m.m_history.Count) return; var n = m.m_history[i]; if (n.PanelID != 0 && !screenOf.ContainsKey(n.PanelID)) screenOf[n.PanelID] = n.Name; } catch { } }

        // What stands on the bar: the user's own arrangement, or the usual one as long as nothing was moved.
        static bool Own => !string.IsNullOrEmpty(Core.Pins.Value);
        static List<App> Pinned()
        {
            if (!Own) return apps.FindAll(a => a.First);
            var r = new List<App>(); foreach (string id in Core.Pins.Value.Split('|')) { var a = apps.Find(x => x.Id == id); if (a != null && !r.Contains(a)) r.Add(a); } return r;
        }
        static bool IsPinned(App a) => Pinned().Exists(x => x.Id == a.Id);
        // An app the current job does not offer keeps its place in the list, so it is back with the next club.
        static void Save(List<string> ids) { Core.Pins.Value = ids.Count == 0 ? "none" : string.Join("|", ids); Core.L.LogInfo("Bar: " + ids.Count + " apps"); }
        static List<string> Ids() => Own ? Core.Pins.Value.Split('|').Where(x => x != "none").ToList() : Pinned().ConvertAll(a => a.Id);
        public static void Pin(App a, string before = null)
        {
            var ids = Ids(); if (before == a.Id) return; ids.Remove(a.Id); int at = before == null ? -1 : ids.IndexOf(before); if (at < 0) ids.Add(a.Id); else ids.Insert(at, a.Id); Save(ids);
        }
        public static void Unpin(App a) { var ids = Ids(); if (ids.Remove(a.Id)) Save(ids); }
        public static void ResetPins() { Core.Pins.Value = ""; }
        static string BarName => IsDock ? "Dock" : "작업 표시줄";
        static void Clock()
        {
            if (clock == null) return;
            var t = DateTime.Now; clock.text = ClockText(t); date1.text = DateText(t);
        }

        static void OpenCalendar() { SIButton b = null; Each(day, e => { if (b == null) b = e.TryCast<SIButton>(); }); if (b != null) b.SimulateButtonClick(false); }
        // The manager's own profile. The game hands the page the person to show, so that person is remembered from the first
        // visit. Before that the page is opened the way the portal does it, by its last tab.
        const string ProfileScreen = "MyCareerMyProfileCard", ProfilePage = "91b6526ebabc40047adb3280a897e0a0";
        static SI.Core.TypedValue me; static float stepUntil; static bool stepWindow; static int launchHow;
        public static void ForgetPerson() { me = null; stepUntil = 0; }
        static void OpenProfile()
        {
            if (Tabs.ScreenOf(Tabs.Cur) == ProfileScreen && launchHow == 0) return;
            if (me != null)
            {
                try { PanelManager.Instance.Open(new UnityEngine.AddressableAssets.AssetReferenceT<PanelID>(ProfilePage), "Person", me, null, null, default(RebindMethod)); return; }
                catch (Exception e) { Core.L.LogWarning("profile: " + e.Message); me = null; }
            }
            var portal = apps.Find(x => x.Screen == "PortalScreen"); stepWindow = launchHow == 2; stepUntil = Time.realtimeSinceStartup + 6f;
            if (stepWindow) { Tabs.Cancel(); Tabs.Arm(2.5f, false); }
            if ((launchHow > 0 || Tabs.ScreenOf(Tabs.Cur) != "PortalScreen") && portal != null) portal.Src.SimulateButtonClick(false);
        }
        static void Profile()
        {
            string at = Tabs.ScreenOf(Tabs.Cur);
            if (at == ProfileScreen)
            {
                if (me == null) { var h = Tabs.Mgr; var n = h.m_history[h.m_current.Value]; if (n.Name == ProfileScreen && n.m_arguments != null) foreach (var x in n.m_arguments) if (x.Name == "Person") me = x.Value; }
                if (stepUntil > 0) { stepUntil = 0; if (stepWindow) { stepWindow = false; Tabs.PopOut(); } }
                return;
            }
            if (stepUntil == 0) return; if (Time.realtimeSinceStartup > stepUntil) { stepUntil = 0; return; }
            if (at != "PortalScreen" || Tabs.Armed) return;
            bool done = false; Each(Find("OverviewTitleBar"), e => { if (done) return; var q = e.TryCast<FM.UI.Widgets.SecondaryNavigationBarShortcutElement>(); if (q != null && q.m_sections != null) { q.OpenStep(-1); done = true; } }, 0, 60);
        }

        // The month at a glance, like a click on the clock in Windows.
        static void OpenMonth(int shift)
        {
            CloseMenus(); start = Sheet("FMWindowsMonth"); Pad(start, 18, 16); start.style.width = 330; start.style.right = 10; start.style.bottom = Height + 10;
            var now = DateTime.Now; var first = new DateTime(now.Year, now.Month, 1).AddMonths(shift);
            var d = Ui.Text(LongDate(now), 14); d.style.color = Dim; d.style.marginBottom = 10; start.Add(d);
            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; head.style.marginBottom = 6; start.Add(head);
            var m = Ui.Text(first.Year + "년 " + first.Month + "월", 16); m.style.flexGrow = 1; head.Add(m); Css.Apply(m, true);
            foreach (int step in new[] { -1, 1 }) { var b = Bar.Button(step < 0 ? "‹" : "›"); b.style.height = 28; Radius(b, 7); head.Add(b); hot.Add((b, () => OpenMonth(shift + step))); }
            var grid = new VisualElement(); grid.style.flexDirection = FlexDirection.Row; grid.style.flexWrap = Wrap.Wrap; start.Add(grid);
            for (int i = 0; i < 49; i++)
            {
                var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.width = 41; c.style.height = i < 7 ? 26 : 36; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center; Radius(c, 18);
                var day1 = first.AddDays(i - 7 - (int)first.DayOfWeek); var l = Ui.Text(i < 7 ? Days[i].ToString() : day1.Day.ToString(), 13); l.style.unityTextAlign = TextAnchor.MiddleCenter;
                l.style.color = i < 7 ? Dim : day1.Month != first.Month ? Theme.C(new Color(1f, 1f, 1f, 0.28f)) : i % 7 == 0 ? Theme.C(new Color(1f, 0.55f, 0.58f, 1f)) : White;
                if (i >= 7 && day1 == now.Date) { c.style.backgroundImage = new StyleBackground(Tex("s_btn.png")); l.style.color = Color.white; }
                c.Add(l); grid.Add(c);
            }
        }
        static App Item(string title, VisualElement icon, float cell)
        {
            var a = new App { Title = title }; var e = new VisualElement(); e.style.width = cell; e.style.height = cell; e.style.alignItems = Align.Center; e.style.justifyContent = Justify.Center; e.style.flexShrink = 0; e.style.marginLeft = 2; e.style.marginRight = 2; Radius(e, 9);
            e.Add(icon); var d = new VisualElement { pickingMode = PickingMode.Ignore }; d.style.position = Position.Absolute; d.style.bottom = IsDock ? -3 : 1; d.style.height = 3; d.style.width = 6; d.style.left = cell / 2 - 3; Radius(d, 1.5f); e.Add(d);
            e.style.overflow = Overflow.Visible; icon.style.transformOrigin = new StyleTransformOrigin(new TransformOrigin(new Length(50f, LengthUnit.Percent), new Length(100f, LengthUnit.Percent), 0f));
            a.El = e; a.Icon = icon; a.Dot = d; return a;
        }
        static VisualElement Sep(float h) { var e = Ui.Box(Theme.Line); e.style.width = 1; e.style.height = h; e.style.marginLeft = 7; e.style.marginRight = 7; e.style.alignSelf = Align.Center; e.style.flexShrink = 0; return e; }

        static VisualElement MarkPic(App a) { VisualElement pic = null; Each(a.Src, e => { if (pic == null && e.TryCast<SIImage>() != null) pic = e; }); return pic; }
        static IntPtr Ptr(VisualElement e) { if (e == null) return IntPtr.Zero; var b = e.resolvedStyle.backgroundImage; return b.sprite != null ? b.sprite.Pointer : b.texture != null ? b.texture.Pointer : b.vectorImage != null ? b.vectorImage.Pointer : IntPtr.Zero; }
        // With another screen size the game takes other files for its pictures and drops the old ones.
        static bool Stale() { foreach (var a in apps) if (a.Mark && a.Src != null) { var p = Ptr(MarkPic(a)); if (p != IntPtr.Zero && p != a.Drawn) return true; } return false; }
        static VisualElement AppIcon(App a, int index, float size)
        {
            if (a.Pic != null) return Img(a.Pic, size);
            var tile = Img("tile.png", size); tile.style.alignItems = Align.Center; tile.style.justifyContent = Justify.Center;
            // The game's own style sheet draws the sign of a bookmark from its class.
            if (a.Uid != 0 && Marks.Drawn.TryGetValue(a.Uid, out string own)) return Img("b_" + own + ".png", size);
            if (!string.IsNullOrEmpty(a.Glyph)) { var gl = new VisualElement { pickingMode = PickingMode.Ignore }; gl.AddToClassList(a.Glyph); gl.style.width = size * 0.52f; gl.style.height = size * 0.52f; gl.style.unityBackgroundImageTintColor = Color.white; tile.Add(gl); return tile; }
            var pic = MarkPic(a);
            bool ok = false; a.Drawn = Ptr(pic);
            if (pic != null) try { var bg = pic.resolvedStyle.backgroundImage; if (bg.texture != null || bg.sprite != null || bg.vectorImage != null) { var g = new VisualElement { pickingMode = PickingMode.Ignore }; g.style.width = size * 0.52f; g.style.height = size * 0.52f; g.style.backgroundImage = new StyleBackground(bg); g.style.unityBackgroundImageTintColor = Color.white; tile.Add(g); ok = true; } } catch { }
            if (!ok && a.Mark) blank = Time.realtimeSinceStartup + 1f; if (ok && a.Mark) tries = 0;
            if (!ok) { var t = Ui.Text(a.Title.Substring(0, 1), size * 0.42f); t.style.color = Color.white; t.style.unityTextAlign = TextAnchor.MiddleCenter; tile.Add(t); }
            return tile;
        }

        static void Build()
        {
            if (dock != null) dock.RemoveFromHierarchy(); items.Clear(); hover = pressed = null; CloseMenus();
            bool d = IsDock; float cell = d ? 48 : 44, icon = d ? 42 : 32;
            dock = new VisualElement { name = "FM27Desktop", pickingMode = d ? PickingMode.Ignore : PickingMode.Position }; var s = dock.style;
            s.position = Position.Absolute; s.left = 0; s.right = 0; s.bottom = 0; s.height = d ? 60 : 52; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.justifyContent = Justify.Center;
            if (!d) { s.backgroundImage = new StyleBackground(Tex("s_bar.png")); s.borderTopWidth = 1; s.borderTopColor = Theme.Line; }
            pill = new VisualElement(); pill.style.flexDirection = FlexDirection.Row; pill.style.alignItems = Align.Center; pill.style.flexShrink = 0;
            if (d) { pill.style.backgroundImage = new StyleBackground(Tex("s_frost.png")); Radius(pill, 18); Pad(pill, 8, 1); pill.style.marginBottom = 6; Ui.Border(pill, new Color(1f, 1f, 1f, 0.42f)); }

            var st = Item("시작", Img("start.png", icon * 1.06f), cell); startEl = st.El; items.Add(st); pill.Add(st.El);
            var onBar = Pinned(); bool own = Own;
            for (int i = 0; i < onBar.Count; i++)
            {
                var a = onBar[i]; if (!own && i > 0 && (a.Mark != onBar[i - 1].Mark || (a.Act != null && onBar[i - 1].Act == null))) pill.Add(Sep(cell * 0.6f));
                var it = Item(a.Title, AppIcon(a, i, icon), cell); it.Src = a.Src; it.Screen = a.Screen; it.Mark = a.Mark; it.Act = a.Act; it.Id = a.Id; it.Uid = a.Uid; items.Add(it); pill.Add(it.El);
            }
            if (Windows.All.Count > 0) pill.Add(Sep(cell * 0.6f));
            var wins = new List<Win>(Windows.All); wins.Sort((a, b) => a.Ident.CompareTo(b.Ident));
            foreach (var w in wins)
            {
                int k = Array.IndexOf(Screens, w.Screen); var it = Item(w.Title, Img(k >= 0 ? "app" + k + ".png" : "window.png", d ? icon : 22), cell); it.Win = w;
                if (!d) { it.El.style.width = 150; it.El.style.height = 38; it.El.style.flexDirection = FlexDirection.Row; it.El.style.justifyContent = Justify.FlexStart; Pad(it.El, 9, 0); it.El.style.backgroundColor = Hot; var t = Ui.Text(w.Title, 12); t.style.marginLeft = 8; t.style.flexGrow = 1; it.El.Insert(1, t); it.Dot.style.left = 62; }
                items.Add(it); pill.Add(it.El);
            }

            {
                var l = new VisualElement { pickingMode = PickingMode.Ignore }; l.style.flexGrow = 1; l.style.flexBasis = 0;
                tray = new VisualElement { pickingMode = PickingMode.Ignore }; tray.style.flexGrow = 1; tray.style.flexBasis = 0; tray.style.flexDirection = FlexDirection.Row; tray.style.justifyContent = Justify.FlexEnd; tray.style.alignItems = Align.Center; tray.style.paddingRight = 8;
                clockBox = new VisualElement(); clockBox.style.flexDirection = FlexDirection.Row; clockBox.style.alignItems = Align.Center; clockBox.style.height = 42; Pad(clockBox, 10, 0); Radius(clockBox, 8);
                var col = new VisualElement { pickingMode = PickingMode.Ignore }; col.style.alignItems = Align.FlexEnd; col.style.marginRight = 0;
                clock = Ui.Text("", 13); date1 = Ui.Text("", 12); date1.style.color = Dim; date1.style.marginTop = -3; col.Add(clock); col.Add(date1); clockBox.Add(col);
                
                tray.Add(clockBox);
                dock.Add(l); dock.Add(pill); dock.Add(tray);
                // The Dock has no bar behind it, so the clock floats on its own piece of glass.
                if (d) { clockBox.style.backgroundImage = new StyleBackground(Tex("s_frost.png")); clockBox.style.height = 46; Radius(clockBox, 14); Ui.Border(clockBox, new Color(1f, 1f, 1f, 0.42f)); clockBox.style.marginBottom = 6; date1.style.color = White; }
            }
            try { Ui.ApplyFont(dock); } catch { }
            root.Add(dock); Clock();
            if (tip == null) { tip = Ui.Box(Theme.C(new Color(0.07f, 0.19f, 0.42f, 0.98f))); tip.pickingMode = PickingMode.Ignore; tip.style.position = Position.Absolute; Pad(tip, 10, 5); Radius(tip, 7); Ui.Border(tip, Theme.Line); tipText = Ui.Text("", 12.5f); tip.Add(tipText); tip.style.display = DisplayStyle.None; try { Ui.ApplyFont(tip); } catch { } }
            root.Add(tip);
        }

        static Vector2 mouse; static bool In(VisualElement e, Vector2 p) { try { return e != null && e.panel != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.Contains(p); } catch { return false; } }

        static void Animate()
        {
            if (Mouse.current != null && !hold) mouse = Ui.ToPanel(Mouse.current.position.ReadValue());
            bool near = IsDock ? In(pill, mouse) : In(dock, mouse); float now = Time.realtimeSinceStartup;
            App h = near && menu == null ? items.Find(i => In(i.El, mouse)) : null;
            if (h != hover) { hover = h; hoverSince = Time.realtimeSinceStartup; }
            Dragging(); string cur = Tabs.ScreenOf(Tabs.Cur); float dt = Mathf.Min(1f, Time.unscaledDeltaTime * 16f);
            foreach (var i in items)
            {
                float target = 1f;
                if (IsDock && near) { float dist = Mathf.Abs(i.El.worldBound.center.x - mouse.x); target = 1f + 0.5f * Mathf.Clamp01(1f - dist / 120f); }
                else if (!IsDock && i == pressed) target = 0.86f;
                if (Mathf.Abs(i.Zoom - target) > 0.002f) { i.Zoom = Mathf.Lerp(i.Zoom, target, dt); i.Icon.style.scale = new StyleScale(new Scale(new Vector3(i.Zoom, i.Zoom, 1f))); }
                if (i.Jump > 0) { float t = (now - i.Jump) / 0.42f; bool end = t >= 3f; if (end) i.Jump = 0; i.Icon.style.translate = new StyleTranslate(new Translate(new Length(0f), new Length(end ? 0f : -26f * Mathf.Abs(Mathf.Sin(t * Mathf.PI)) * (1f - t / 3.4f)), 0f)); }
                bool here = i.Win != null ? Windows.Focus == i.Win && !i.Win.Min : i.Screen != null && i.Screen == cur;
                bool open = i.Win != null || (i.Screen != null && (Tabs.All.Exists(t => Tabs.ScreenOf(t) == i.Screen) || Windows.All.Exists(w => w.Screen == i.Screen)));
                // Like Windows: the screen in front stands on a lit plate with a long line, open ones on a faint plate with a short line.
                i.El.style.backgroundColor = i == hover && !IsDock ? Hot : here ? (Theme.Light ? new Color(1f, 1f, 1f, 0.72f) : new Color(0.45f, 0.70f, 1f, 0.26f)) : open ? (Theme.Light ? new Color(1f, 1f, 1f, 0.32f) : new Color(0.45f, 0.70f, 1f, 0.10f)) : Color.clear;
                float width = here ? 20 : 8; float cell = i.Win != null && !IsDock ? 150 : IsDock ? 48 : 44;
                i.Dot.style.width = width; i.Dot.style.left = cell / 2 - width / 2; i.Dot.style.backgroundColor = !open ? Color.clear : here ? Theme.Accent : Dim;
            }
            { clockBox.style.backgroundColor = In(clockBox, mouse) ? Hot : Color.clear; }
            bool onMenu = menu != null; for (int n = 0; n < hot.Count; n++) hot[n].Item1.style.backgroundColor = In(hot[n].Item1, mouse) && (!onMenu || n >= menuFrom) ? Hot : Color.clear;
            bool showTip = hover != null && start == null && (IsDock || Time.realtimeSinceStartup - hoverSince > 0.35f);
            tip.style.display = showTip ? DisplayStyle.Flex : DisplayStyle.None;
            if (showTip) { tipText.text = hover.El == startEl ? "시작 (" + Core.StartKey.Value + ")" : hover.Title; var b = hover.El.worldBound; var r = root.worldBound; float w = tip.worldBound.width; if (float.IsNaN(w)) w = 60; tip.style.left = b.center.x - r.x - w / 2; tip.style.bottom = (r.yMax - b.y) + (IsDock ? 30 : 10); }
        }

        // The small menu alone goes; a start menu below it stays.
        static string pinsNow; static int menuFrom; static void CloseSmall() { if (menu == null) return; menu.RemoveFromHierarchy(); menu = null; if (menuFrom < hot.Count) hot.RemoveRange(menuFrom, hot.Count - menuFrom); }
        static void CloseMenus() { if (menu != null) menu.RemoveFromHierarchy(); if (start != null) start.RemoveFromHierarchy(); menu = start = null; hot.Clear(); tiles.Clear(); EndDrag(); Search.Drop(); }
        public static bool MenuOpen => menu != null || start != null;
        public static void Escape() { if (menu != null) CloseSmall(); else CloseMenus(); }

        static VisualElement Sheet(string name)
        {
            var e = Ui.Box(Theme.C(new Color(0.035f, 0.10f, 0.24f, 1f))); e.style.backgroundImage = new StyleBackground(Tex("s_block.png")); e.name = name; e.style.position = Position.Absolute; Radius(e, 12); Ui.Border(e, new Color(0.55f, 0.76f, 1f, 0.38f)); Pad(e, 6, 6); root.Add(e); try { Ui.ApplyFont(e); } catch { }
            return e;
        }
        static void Row(VisualElement parent, string text, Action act, float size = 13)
        {
            var r = new VisualElement(); r.style.height = 32; r.style.justifyContent = Justify.Center; Pad(r, 12, 0); Radius(r, 7); r.Add(Ui.Text(text, size)); parent.Add(r); hot.Add((r, act));
        }

        public static void Context(App a)
        {
            bool onTile = a.El == null || a.Id != null && !items.Contains(a); var at = mouse; if (onTile && start != null) CloseSmall(); else CloseMenus(); menuFrom = hot.Count; menu = Sheet("FM27DesktopMenu"); menu.style.width = 210;
            if (a.El != null && a.El == startEl) { onTile = false; Row(menu, "시작 메뉴 열기", OpenStart); Row(menu, IsDock ? "작업 표시줄로 바꾸기" : "Dock으로 바꾸기", SwapStyle); Row(menu, ThemeText, Theme.Swap); if (Own) Row(menu, "처음 배치로 되돌리기", ResetPins); }
            else
            if (a.Win != null) { var w = a.Win; Row(menu, w.Min ? "복원" : "최소화", () => Toggle(w, true)); Row(menu, "최대화 / 이전 크기", () => { w.Min = false; w.Max = !w.Max; Windows.Front(w); Windows.Apply(w); }); Row(menu, "탭으로 합치기", () => Tabs.Attach(w, Tabs.All.Count)); Row(menu, "창 닫기", () => Windows.Close(w)); }
            else { Row(menu, "열기", () => Launch(a, 0)); if (Bar.Shown) { Row(menu, "새 탭에서 열기", () => Launch(a, 1)); Row(menu, "새 창으로 열기", () => Launch(a, 2)); }
                if (a.Id != null) { if (IsPinned(a)) Row(menu, BarName + "에서 제거", () => Unpin(a)); else Row(menu, BarName + "에 고정", () => Pin(a)); if (Own) Row(menu, "처음 배치로 되돌리기", ResetPins); } }
            if (onTile) { var q = root.worldBound; menu.style.left = Mathf.Clamp(at.x - q.x, 8, q.width - 222); menu.style.top = Mathf.Clamp(at.y - q.y + 6, 8, q.height - Height - 228); return; }
            var b = a.El.worldBound; var r = root.worldBound; menu.style.left = Mathf.Clamp(b.center.x - r.x - 95, 8, r.width - 198); menu.style.bottom = Height + 8;
        }

        // Switching tabs leaves the menu open, so the new state is seen; without the skin there is no menu.
        public static bool PressHot(string text) { var h = hot.Find(x => (UiFind.Text(x.Item1) ?? "").Contains(text)); if (h.Item1 == null) return false; CloseMenus(); h.Item2(); return true; }
        static void Switches(VisualElement into)
        {
            var a = Features.Row(Features.Tabs, Core.Enabled.Value, Core.ToggleKey.Value); into.Add(a); hot.Add((a, () => { Features.SetTabs(!Core.Enabled.Value); OpenStart(); }));
            var b = Features.Row(Features.Skin, Core.DeskEnabled.Value, Core.DeskKey.Value); into.Add(b); hot.Add((b, () => Features.SetSkin(!Core.DeskEnabled.Value)));
            var h = Features.Row("홈 새 배치", Core.HomeNew.Value, ""); into.Add(h); hot.Add((h, () => { Core.HomeNew.Value = !Core.HomeNew.Value; OpenStart(); }));
            var c = Features.Row(Features.Update, Core.Updates.Value, "지금 " + Core.Version); into.Add(c); hot.Add((c, () => { Updater.Set(!Core.Updates.Value); OpenStart(); }));
        }
        static string ThemeText => "테마: " + Theme.Title;
        public static void ToggleStart() { if (MenuOpen) CloseMenus(); else OpenStart(); }
        public static void OpenStart() => OpenStart(false);
        public static void OpenStart(bool page)
        {
            if (IsDock) { Launchpad(); return; }
            colours = page; CloseMenus(); start = Sheet("FM27DesktopStart"); Pad(start, 18, 16); start.style.width = 728; start.style.bottom = Height + 10; start.style.left = root.worldBound.width / 2 - 364;
            var whole = start; var body = new VisualElement { pickingMode = PickingMode.Ignore }; var found = new VisualElement { pickingMode = PickingMode.Ignore }; found.style.minHeight = 380;
            whole.Add(Search.Build(body, found, false)); var pages = new VisualElement { pickingMode = PickingMode.Ignore }; pages.style.flexDirection = FlexDirection.Row; pages.style.marginTop = 10; whole.Add(pages); Page(pages, "앱", false); Page(pages, "색상", true); try { ApplyFont(pages); } catch { } whole.Add(body); whole.Add(found);
            if (colours) { body.style.marginTop = 16; body.Add(Picker.Build()); Search.Rest(); return; } start = body;
            var h = Ui.Text("모든 앱", 15); h.style.marginTop = 14; h.style.marginBottom = 8; start.Add(h);
            var grid = new VisualElement(); grid.style.flexDirection = FlexDirection.Row; grid.style.flexWrap = Wrap.Wrap; start.Add(grid);
            for (int i = 0; i < apps.Count; i++)
            {
                var a = apps[i]; if (a.Extra && !IsPinned(a)) continue; var c = new VisualElement(); c.style.width = 86; c.style.height = 86; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center; Radius(c, 10); c.Add(AppIcon(a, i, 44));
                var t = Ui.Text(a.Title, 11.5f); t.style.marginTop = 7; t.style.maxWidth = 86; if (a.Title.Length > 8) t.style.fontSize = 10.5f; t.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(t); grid.Add(c); hot.Add((c, () => Launch(a, tileHow))); tiles.Add((c, a));
            }
            if (Bar.Shown && Core.Enabled.Value && Tabs.All.Count > 0)
            {
                var o = Ui.Text("현재 열린 탭", 15); o.style.marginTop = 10; o.style.marginBottom = 4; start.Add(o);
                for (int i = 0; i < Tabs.All.Count && i < 6; i++) { var t = Tabs.All[i]; Row(start, (t == Tabs.Cur ? "●  " : "○  ") + t.Title, () => { int k = Tabs.All.IndexOf(t); if (k >= 0) Tabs.Switch(k); }); }
            }
            start = whole; var fh = Ui.Text("기능", 15); fh.style.marginTop = 10; fh.style.marginBottom = 4; start.Add(fh); Switches(start); var foot = new VisualElement(); foot.style.flexDirection = FlexDirection.Row; foot.style.justifyContent = Justify.SpaceBetween; foot.style.marginTop = 10; foot.style.paddingTop = 8; foot.style.borderTopWidth = 1; foot.style.borderTopColor = Theme.Line; start.Add(foot);
            Row(foot, IsDock ? "작업 표시줄로 바꾸기" : "Dock으로 바꾸기", SwapStyle); Row(foot, "색상 바꾸기 · 테마: " + Theme.Title, () => OpenStart(true));
        }
        // The Dock's launcher fills the screen: large icons on the blurred picture, the search field on top.
        static void Launchpad()
        {
            CloseMenus(); start = Sheet("FMWindowsLaunchpad"); var s = start.style; s.left = 0; s.right = 0; s.top = 0; s.bottom = 0; Radius(start, 0); Ui.Border(start, Color.clear); s.alignItems = Align.Center; s.paddingTop = 96;
            s.backgroundImage = new StyleBackground(Tex("wallpaper.jpg")); s.backgroundSize = new StyleBackgroundSize(new BackgroundSize(BackgroundSizeType.Cover));
            var body = new VisualElement { pickingMode = PickingMode.Ignore }; body.style.width = 980; body.style.flexDirection = FlexDirection.Row; body.style.flexWrap = Wrap.Wrap; body.style.justifyContent = Justify.Center; body.style.marginTop = 46;
            var found = new VisualElement { pickingMode = PickingMode.Ignore }; found.style.width = 640; found.style.marginTop = 18; var f = Search.Build(body, found, true); f.style.width = 420; start.Add(f); start.Add(body); start.Add(found);
            for (int i = 0; i < apps.Count; i++)
            {
                var a = apps[i]; if (a.Extra && !IsPinned(a)) continue; var c = new VisualElement(); c.style.width = 140; c.style.height = 134; c.style.alignItems = Align.Center; c.style.justifyContent = Justify.Center; Radius(c, 22); c.Add(AppIcon(a, i, 74));
                var t = Ui.Text(a.Title, 14.5f); t.style.marginTop = 10; t.style.maxWidth = 134; t.style.unityTextAlign = TextAnchor.MiddleCenter; c.Add(t); body.Add(c); hot.Add((c, () => Launch(a, tileHow))); tiles.Add((c, a));
            }
            var foot = new VisualElement { pickingMode = PickingMode.Ignore }; foot.style.position = Position.Absolute; foot.style.bottom = 26; foot.style.flexDirection = FlexDirection.Row; start.Add(foot); Row(foot, "작업 표시줄로 바꾸기", SwapStyle); Row(foot, "색상 바꾸기 · 테마: " + Theme.Title, Picker.Show); var sw = new VisualElement { pickingMode = PickingMode.Ignore }; sw.style.position = Position.Absolute; sw.style.bottom = 70; sw.style.width = 440; start.Add(sw); Switches(sw);
            Ui.ApplyFont(start);
        }

        public static void Toggle(Win w, bool force = false)
        {
            if (w.Min) { w.Min = false; Windows.Front(w); Windows.Focus = w; }
            else if (force || Windows.Focus == w) { w.Min = true; Windows.Focus = null; }
            else { Windows.Front(w); Windows.Focus = w; }
            Windows.Apply(w); Bar.Dirty();
        }

        // how: 0 = in the current tab, 1 = new tab, 2 = new window
        static Action later; static float laterAt; static bool fromCard;
        public static void Launch(App a, int how)
        {
            if (Leave(() => Launch(a, how))) return;
            if (a.Win != null) { Toggle(a.Win); return; }
            var live = apps.Find(x => a.Id != null ? x.Id == a.Id : x.Title == a.Title && x.Mark == a.Mark); var b = live != null ? live.Src : a.Src; if (a.Act == null && (b == null || b.panel == null)) return;
            if (how == 0 && a.Screen != null) { var w = Windows.All.Find(x => x.Screen == a.Screen); if (w != null) { w.Min = false; Windows.Front(w); Windows.Focus = w; Windows.Apply(w); return; } }
            Windows.Focus = null;
            if (how > 0 && a.Screen != null && a.Screen == Tabs.ScreenOf(Tabs.Cur)) { if (how == 1) Tabs.Duplicate(); else Tabs.PopOut(); return; }
            // The game cannot open a screen that is still lying under a card, so the card goes first.
            string below = null; try { below = Tabs.LeaveCard(); } catch (Exception e) { Core.L.LogWarning("card: " + e.Message); }
            if (below != null) { fromCard = true; later = () => Launch(a, how); laterAt = Time.realtimeSinceStartup + 0.5f; return; }  // again, for cards may lie on cards
            bool card = fromCard; fromCard = false; if (card && how == 0 && a.Screen != null && a.Screen == Tabs.ScreenOf(Tabs.Cur)) return;
            Tabs.Cancel(); if (how == 1) Tabs.Arm(2.5f, false); else if (how == 2) Tabs.ArmWindow(2.5f);
            launchHow = how; if (a.Act != null) a.Act(); else b.SimulateButtonClick(false);
        }

        // An icon can be dragged along the bar, or from the start menu onto it. A line shows where it will stand.
        static readonly List<(VisualElement, App)> tiles = new List<(VisualElement, App)>(); static int tileHow; static bool swallow; static App drag, grabbed; static Vector2 downAt; static VisualElement ghost, line;
        // Where a dragged icon is let go decides: on the bar it is put in order, just outside it is taken off the bar,
        // further out on the screen it opens in a new tab.
        enum Zone { Bar, Off, Tab, None }
        static bool fromBar, hold; static VisualElement note; static Label noteText;
        static Zone At(Vector2 p)
        {
            var b = pill.worldBound; bool side = IsDock && (p.x < b.x - 14f || p.x > b.xMax + 14f); float up = dock.worldBound.y - p.y;
            if (up < 12f && !side) return Zone.Bar;
            if (!fromBar && start != null && In(start, p)) return Zone.None;
            if (up < 150f) return fromBar ? Zone.Off : Zone.None;
            return Bar.Shown && Core.Enabled.Value ? Zone.Tab : Zone.None;
        }
        static void Dragging()
        {
            if (drag != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { EndDrag(); return; }
            if (drag == null)
            {
                if (grabbed == null || Mouse.current == null || !Mouse.current.leftButton.isPressed || Vector2.Distance(mouse, downAt) < 9f) return;
                StartDrag();
            }
            Follow();
        }
        static void StartDrag()
        {
                drag = grabbed; fromBar = start == null; grabbed = null; pressed = null; if (tip != null) tip.style.display = DisplayStyle.None;
                if (start != null && start.name == "FMWindowsLaunchpad") start.style.display = DisplayStyle.None;
                ghost = AppIcon(drag, 0, 40); ghost.pickingMode = PickingMode.Ignore; ghost.style.position = Position.Absolute; ghost.style.opacity = 0.85f; root.Add(ghost);
                line = Ui.Box(Theme.Accent); line.pickingMode = PickingMode.Ignore; line.style.position = Position.Absolute; line.style.width = 3; line.style.height = 36; Radius(line, 1.5f); root.Add(line);
                note = Ui.Box(Theme.Accent); note.pickingMode = PickingMode.Ignore; note.style.position = Position.Absolute; Pad(note, 10, 5); Radius(note, 7); noteText = Ui.Text("", 14f); noteText.style.color = Color.white; note.Add(noteText); root.Add(note); try { Ui.ApplyFont(note); } catch { }
        }
        static void Follow()
        {
            var r = root.worldBound; ghost.style.left = mouse.x - r.x - 20; ghost.style.top = mouse.y - r.y - 20; var zone = At(mouse); bool over = zone == Zone.Bar; ghost.style.opacity = zone == Zone.Off || zone == Zone.None ? 0.5f : 0.9f;
            string say = zone == Zone.Off ? "고정 해제" : zone == Zone.Tab ? "새 탭" : null; note.style.display = say == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (say != null) { noteText.text = say; note.style.backgroundColor = zone == Zone.Off ? new Color(0.80f, 0.22f, 0.27f, 0.97f) : new Color(0.14f, 0.45f, 0.93f, 0.97f); note.style.left = mouse.x - r.x + 26; note.style.top = mouse.y - r.y - 14; }
            line.style.display = over ? DisplayStyle.Flex : DisplayStyle.None;
            if (over) { var next = Next(mouse, out float x); line.style.left = x - r.x - 1.5f; line.style.top = pill.worldBound.center.y - r.y - 18; }
        }
        // The app the dragged one will stand in front of; null is the end of the row.
        static App Next(Vector2 p, out float x)
        {
            var row = items.FindAll(i => i.Id != null); x = startEl.worldBound.xMax + 3f;
            foreach (var i in row) { if (p.x < i.El.worldBound.center.x) { x = i.El.worldBound.x - 2f; return i; } x = i.El.worldBound.xMax + 2f; }
            return null;
        }
        static void EndDrag() { if (ghost != null) ghost.RemoveFromHierarchy(); if (line != null) line.RemoveFromHierarchy(); if (note != null) note.RemoveFromHierarchy(); note = null; hold = false; ghost = line = null; drag = grabbed = null; }
        static void Drop(Vector2 p)
        {
            var a = drag; var zone = At(p); bool over = zone == Zone.Bar; var next = over ? Next(p, out _) : null; CloseMenus(); pressed = null; if (zone == Zone.Off) Unpin(a); else if (zone == Zone.Tab) Launch(a, 1); if (!over) return;
            var ids = Ids(); int i = ids.IndexOf(a.Id); if (next != null && (next.Id == a.Id || i >= 0 && i + 1 < ids.Count && ids[i + 1] == next.Id) || next == null && i >= 0 && i == ids.Count - 1) return;
            Pin(a, next?.Id);
        }
        // Test: the same steps a real drag takes, without the mouse.
        public static string DragPath(Vector2 from, Vector2 to, bool stay)
        {
            Pointer(from, true, false, false, false, false, false); if (grabbed == null) return "nothing there"; string who = grabbed.Title;
            mouse = Ui.ToPanel(to); StartDrag(); if (stay) { hold = true; return "holding " + who + " " + At(mouse); } Pointer(to, false, true, false, false, false, false); return who + " -> " + Core.Pins.Value;
        }

        // True when the pointer is on the desktop itself, so the click is not a click on the game.
        public static bool Pointer(Vector2 screen, bool down, bool up, bool rightUp, bool middleUp, bool ctrl, bool shift)
        {
            if (!Shown || root == null || root.panel == null) return false;
            var p = Ui.ToPanel(screen); if (hold) { if (up) EndDrag(); return true; } mouse = p;
            if (drag != null) { if (up) Drop(p); return true; }
            // With the small menu over the start menu, a click beside it only closes the small one.
            if (up && swallow) { swallow = false; return true; } if (down) swallow = false;
            if (menu != null && start != null && !In(menu, p)) { if (down) { CloseSmall(); swallow = true; } if (!rightUp) return true; CloseSmall(); }
            var open = menu ?? start;
            if (down) { downAt = p; grabbed = open == null ? null : open == start ? tiles.Find(x => In(x.Item1, p)).Item2 : null; }
            if (up) grabbed = null;
            if (open != null && open == start && (rightUp || middleUp) && In(open, p)) { var tile = tiles.Find(x => In(x.Item1, p)).Item2; if (tile != null) { if (rightUp) Context(tile); else { CloseMenus(); Launch(tile, 1); } } return true; }
            tileHow = ctrl ? 1 : shift ? 2 : 0;
            if (open != null)
            {
                if (In(open, p)) { if (up) { var h = hot.FindLast(x => In(x.Item1, p)); if (h.Item1 != null) { if (open == menu && start != null && hot.IndexOf(h) >= menuFrom) { bool pins = (UiFind.Text(h.Item1) ?? "").Contains(BarName + "에") || (UiFind.Text(h.Item1) ?? "").Contains("처음 배치"); if (pins) CloseSmall(); else CloseMenus(); } else CloseMenus(); h.Item2(); } else if (open.name == "FMWindowsLaunchpad" && !Search.Active) CloseMenus(); } return true; }
                if (down || rightUp) { bool onStart = In(startEl, p); CloseMenus(); if (onStart) { pressedStart = false; pressed = null; return true; } }
            }
            bool on = IsDock ? In(pill, p) || In(clockBox, p) : In(dock, p);
            if (!on) { if (up) pressed = null; return false; }
            var it = items.Find(i => In(i.El, p));
            if (down) { pressed = it; grabbed = it != null && it.Id != null ? apps.Find(x => x.Id == it.Id) : null; pressedStart = it != null && it.El == startEl; }
            if (up)
            {
                if (it != null && it == pressed) { if (IsDock) it.Jump = Time.realtimeSinceStartup; if (it.El == startEl) { if (pressedStart) OpenStart(); } else Launch(it, ctrl ? 1 : shift ? 2 : 0); }
                else if (pressed == null)
                {
                    if (In(clockBox, p)) OpenMonth(0);
                    
                }
                pressed = null;
            }
            if (it != null && it.El == startEl) { if (rightUp) Context(it); } else if (it != null) { if (rightUp) Context(it); else if (middleUp) { if (it.Win != null) Windows.Close(it.Win); else Launch(it, 1); } }
            return true;
        }
        public static string Dump() { var sb = new System.Text.StringBuilder("shown=" + Shown + " dock=" + IsDock + " parked=" + parked + "\n"); foreach (var i in items) sb.AppendLine(i.Title + " screen=" + i.Screen + " win=" + (i.Win != null) + " " + i.El.worldBound.ToString()); return sb.ToString(); }
        public static App ByTitle(string t) => items.Find(i => i.Title == t);
    }
}
