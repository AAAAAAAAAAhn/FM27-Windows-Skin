using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Tab strip. It lives inside the game's main document (so fonts match), 30px above the game's own UI, which is moved down.
    public static class Bar
    {
        static bool numbersFailed, contractFailed, boardsFailed;
        public const float H = 30f;



        static UIDocument doc; static VisualElement root, bar; public static VisualElement Root => root; public static VisualElement Host;
        static VisualElement plus;
        static readonly List<VisualElement> tabEls = new List<VisualElement>(), closeEls = new List<VisualElement>(), chipEls = new List<VisualElement>();
        static string built; static float nextCheck; static bool shown, inGame; public static bool InNav; static VisualElement ghost;
        static Win dragWin; static bool resizing; static Vector2 grab; static float lastTitleClick; static int dragTab = -1;
        public static bool Shown => shown; public static bool InGame => inGame;

        static Color Bg => Theme.C(new Color(0.03f, 0.08f, 0.19f, 1f)); static Color Tab_ => Theme.Light ? new Color(0.20f, 0.48f, 0.88f, 0.12f) : new Color(0.30f, 0.60f, 1f, 0.10f); static Color TabOn => Theme.Light ? new Color(0.98f, 0.99f, 1f, 1f) : Theme.C(new Color(0.12f, 0.30f, 0.62f, 1f));

        public static VisualElement Box(Color c) { var e = new VisualElement(); e.style.backgroundColor = c; return e; }
        public static Label Text(string t, float size)
        {
            var l = new Label(t); l.pickingMode = PickingMode.Ignore; var s = l.style;
            s.color = Theme.C(new Color(0.92f, 0.93f, 0.96f, 1f)); s.fontSize = size; s.unityTextAlign = TextAnchor.MiddleLeft; s.whiteSpace = WhiteSpace.NoWrap; s.overflow = Overflow.Hidden; s.textOverflow = TextOverflow.Ellipsis;
            s.marginLeft = 0; s.marginRight = 0; s.paddingLeft = 0; s.paddingRight = 0; s.flexShrink = 1;
            return l;
        }
        public static VisualElement Button(string t)
        {
            var b = new VisualElement(); b.style.width = 28; b.style.flexShrink = 0; b.style.justifyContent = Justify.Center; b.style.alignItems = Align.Center;
            hovers.Add(new Hover { E = b, C = t == "×" ? new Color(0.91f, 0.07f, 0.14f, 1f) : Theme.Light ? new Color(0.12f, 0.36f, 0.70f, 0.16f) : new Color(1f, 1f, 1f, 0.20f), Born = Time.realtimeSinceStartup });
            // Drawn, not written: a letter never sits exactly in the middle of its line.
            if (t == "□") { var q = new VisualElement { pickingMode = PickingMode.Ignore }; q.style.width = 10; q.style.height = 10; Border(q, Ink); Desk.Radius(q, 1.5f); b.Add(q); return b; }
            if (t == "–" || t == "×" || t == "+")
            {
                var g = new VisualElement { pickingMode = PickingMode.Ignore }; g.style.width = 12; g.style.height = 12; g.style.flexShrink = 0; b.Add(g);
                float len = t == "–" ? 10f : t == "+" ? 11f : 13f; foreach (float turn in t == "–" ? new[] { 0f } : t == "+" ? new[] { 0f, 90f } : new[] { 45f, -45f }) { var q = Box(Ink); q.pickingMode = PickingMode.Ignore; var s = q.style; s.position = Position.Absolute; s.width = len; s.height = 1.6f; s.left = 6f - len / 2; s.top = 5.2f; s.rotate = new StyleRotate(new Rotate(new Angle(turn, AngleUnit.Degree))); g.Add(q); }
                return b;
            }
            var l = Text(t, 15); l.style.unityTextAlign = TextAnchor.MiddleCenter; b.Add(l); return b;
        }
        static Color Ink => Theme.C(new Color(0.94f, 0.96f, 1f, 1f));
        public class Hover { public VisualElement E; public Color C; public float Born; public bool On; }
        static readonly List<Hover> hovers = new List<Hover>(); static float nextPrune;
        // The button under the pointer lights up, but only when nothing lies on top of it.
        public static void Hovers()
        {
            float now = Time.realtimeSinceStartup; if (now > nextPrune) { nextPrune = now + 5f; hovers.RemoveAll(h => h.E.panel == null && now - h.Born > 3f); }
            var m = UnityEngine.InputSystem.Mouse.current; if (m == null || root == null || root.panel == null || hovers.Count == 0) return;
            var p = ToPanel(m.position.ReadValue()); VisualElement at = null; bool looked = false;
            foreach (var h in hovers)
            {
                bool on = dragWin == null && In(h.E, p);
                if (on) { if (!looked) { looked = true; at = root.panel.Pick(p); } bool mine = false; var e = at; for (int i = 0; i < 4 && e != null && !mine; i++, e = e.hierarchy.parent) mine = e.Pointer == h.E.Pointer; on = mine; }
                if (on != h.On) { h.On = on; h.E.style.backgroundColor = on ? h.C : Color.clear; }
            }
        }
        public static void Border(VisualElement e, Color c)
        {
            var s = e.style; s.borderTopWidth = 1; s.borderBottomWidth = 1; s.borderLeftWidth = 1; s.borderRightWidth = 1;
            s.borderTopColor = c; s.borderBottomColor = c; s.borderLeftColor = c; s.borderRightColor = c;
        }
        public static void Dirty() => built = null;

        // The document default font has no Hangul, so borrow the font of a game text that shows some.
        static VisualElement fontSource;
        public static void ApplyFont(VisualElement e)
        {
            if (Css.Apply(e)) return;
            if (fontSource == null || fontSource.panel == null)
            {
                fontSource = null; VisualElement any = null;
                UiFind.Walk(root, (x, _) =>
                {
                    if (fontSource != null) return;
                    var te = x.TryCast<TextElement>(); if (te == null || string.IsNullOrWhiteSpace(te.text)) return;
                    if (any == null) any = x;
                    foreach (char ch in te.text) if (ch >= 0xAC00 && ch <= 0xD7A3) { fontSource = x; return; }
                });
                if (fontSource == null) fontSource = any;
            }
            if (fontSource == null) return;
            var r = fontSource.resolvedStyle; var fd = r.unityFontDefinition;
            if (fd is object && !fd.IsEmpty()) e.style.unityFontDefinition = new StyleFontDefinition(fd);
            else if (r.unityFont != null) e.style.unityFont = new StyleFont(r.unityFont);
        }

        static bool FindRoot()
        {
            if (doc != null && root != null && root.panel != null) return true;
            doc = null; root = null; bar = null; Host = null; shown = false; built = null;
            foreach (var d in UiFind.Docs()) if (d.gameObject.name == "MainUIDocument") { doc = d; root = d.rootVisualElement; }
            if (root == null) return false;
            bar = Box(Bg); bar.name = "FM27BrowserBar"; bar.style.position = Position.Absolute; bar.style.left = 0; bar.style.right = 0; bar.style.top = -H; bar.style.height = H; bar.style.flexDirection = FlexDirection.Row;
            Host = new VisualElement { name = "FM27BrowserWindows", pickingMode = PickingMode.Ignore }; Host.style.position = Position.Absolute; Host.style.left = 0; Host.style.right = 0; Host.style.top = 0; Host.style.bottom = 0;
            root.Add(Host); root.Add(bar);
            return true;
        }

        public static void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (now > nextCheck)
            {
                nextCheck = now + 0.4f;
                if (!FindRoot()) return; Fit.Tick(Plugin.DeskEnabled.Value);
                inGame = Tabs.Mgr != null && root.Q("OverviewTitleBar", (string)null) != null;
                float full = root.panel.visualTree.layout.height;
                bool want = Plugin.Enabled.Value && inGame && (!Plugin.DeskEnabled.Value || Desk.Shown);
                InNav = Desk.Shown;
                if (want && !InNav) { root.style.top = H; root.style.height = full - H; }
                else if (shown || InNav) { root.style.top = 0; root.style.height = full; }
                bar.style.backgroundColor = InNav ? Color.clear : Bg; bar.style.top = InNav ? 14 : -H; bar.style.height = InNav ? 39 : H; bar.style.left = InNav ? Desk.NavLeft : 0;
                if (InNav) { bar.style.right = StyleKeyword.Auto; bar.style.width = Mathf.Max(200f, Desk.NavRight - Desk.NavLeft); } else { bar.style.right = 0; bar.style.width = StyleKeyword.Auto; }
                Host.style.bottom = Desk.Height; Host.style.top = InNav ? 54 : 0; if (want && Windows.All.Exists(w => w.Max && !w.Min) && (MeasureRoom(false) || Room.Changed)) { Room.Changed = false; foreach (var w in Windows.All) if (w.Max) Windows.Apply(w); }
                bar.style.display = Host.style.display = want ? DisplayStyle.Flex : DisplayStyle.None;
                if (shown && !want) KeyGuard.Set(false);
                shown = want;
                if (shown || Desk.Shown) Desk.Order(Host, bar);
            }
            if (inGame || (root != null && root.Q("MainMenu", (string)null) != null)) Splash.Ready();
            Home.Tick(root, inGame);
            Desk.Tick(root, inGame); Hovers(); if (bar != null && bar.panel != null && Host != null) Motion(); bool career = Tabs.Mgr != null && root != null && root.Q("MainMenu", (string)null) == null && Plugin.DeskEnabled.Value; Attr.Tick(root, career); try { Numbers.Tick(root, career && Plugin.ShowNumbers.Value); Faces.Tick(root, career); } catch (Exception e) { if (!numbersFailed) { numbersFailed = true; Plugin.L.LogWarning("numbers: " + e); } } Player.Tick(root, career); try { Contract.Tick(root, career); } catch (Exception e) { if (!contractFailed) { contractFailed = true; Plugin.L.LogWarning("contract: " + e); } } Cards.Tick(root, Plugin.DeskEnabled.Value); try { Boards.Tick(root, career); } catch (Exception e) { if (!boardsFailed) { boardsFailed = true; Plugin.L.LogWarning("boards: " + e); } } TeamNews.Tick(root, Plugin.Enabled.Value && Plugin.DeskEnabled.Value); MatchDay.Tick(root, Plugin.Enabled.Value && Plugin.DeskEnabled.Value);
            if (!shown || root == null || root.panel == null) return;
            string key = (InNav ? "N" : "") + Tabs.Active + "|" + string.Join("|", Tabs.All.ConvertAll(t => t.Title)) + "#" + string.Join("|", Windows.All.ConvertAll(w => w.Min ? "-" + w.Title : ""));
            if (key != built) { Build(); built = key; }
        }

        static void Build()
        {
            bar.Clear(); tabEls.Clear(); closeEls.Clear(); chipEls.Clear();
            for (int i = 0; i < Tabs.All.Count; i++)
            {
                bool on = i == Tabs.Active;
                var t = Box(on ? TabOn : Tab_); var s = t.style; s.flexDirection = FlexDirection.Row; s.width = 190; s.flexShrink = 1; s.minWidth = 44; s.marginTop = 3; s.marginLeft = 3; s.paddingLeft = 9;
                s.borderTopLeftRadius = 9; s.borderTopRightRadius = 9; if (on) s.backgroundImage = new StyleBackground(Desk.Tex("s_panel.png"));
                if (on) { s.borderTopWidth = 2; s.borderTopColor = Theme.Accent; }
                var l = Text(Tabs.All[i].Title, 12.5f); l.style.flexGrow = 1; t.Add(l);
                var x = Button("×"); x.style.width = 20; x.style.height = 20; x.style.alignSelf = Align.Center; x.style.marginRight = 5; Desk.Radius(x, 5); t.Add(x);
                bar.Add(t); tabEls.Add(t); closeEls.Add(x);
            }
            plus = Button("+"); plus.style.height = 26; plus.style.alignSelf = Align.Center; plus.style.marginLeft = 4; Desk.Radius(plus, 7); bar.Add(plus);
            var gap = new VisualElement(); gap.pickingMode = PickingMode.Ignore; gap.style.flexGrow = 1; bar.Add(gap);
            if (!InNav) foreach (var w in Windows.All) { var c = Box(TabOn); c.style.display = w.Min ? DisplayStyle.Flex : DisplayStyle.None; c.style.width = 130; c.style.marginTop = 4; c.style.marginBottom = 4; c.style.marginRight = 4; c.style.paddingLeft = 8; c.style.justifyContent = Justify.Center; c.Add(Text(w.Title, 12)); bar.Add(c); chipEls.Add(c); }
            try { ApplyFont(bar); } catch (Exception e) { Plugin.L.LogWarning("font: " + e.Message); }
           
        }

        static bool In(VisualElement e, Vector2 p) { try { return e != null && e.panel != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.Contains(p); } catch { return false; } }
        public static Vector2 ToPanel(Vector2 screen) => RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));


        static float HostY => Host.worldBound.y;
        public static bool MeasureRoom(bool now) => Room.Measure(root, Host, bar, InNav, now);
        // One of the game's drop-down lists lies over the window here.
        static bool Covered(Win w, Vector2 p) { for (var e = root.panel.Pick(p); e != null; e = e.hierarchy.parent) { if (e.Pointer == w.Frame.Pointer) return false; if (e.Pointer == Host.Pointer) return false; if (e.hierarchy.parent == null) return true; } return false; }
        public static bool Busy => dragWin != null || dragTab >= 0 || dropWin != null;

        // Putting a window back: the tabs move apart, a lit gap shows the place, and on release the window shrinks into it.
        static VisualElement slot; static float slotW, dropT; static int slotAt = -1, slotIn = -1; static Win dropWin;
        static readonly List<(Win W, float T)> pops = new List<(Win, float)>();
        static int SlotFor(Vector2 p) { int n = 0; foreach (var e in tabEls) if (e.worldBound.center.x < p.x) n++; return n; }
        public static void Pop(Win w) => pops.Add((w, Time.realtimeSinceStartup));
        static float Ease(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }
        static void Shape(Win w, Vector2 move, float sx, float sy, float alpha)
        {
            var s = w.Frame.style; s.transformOrigin = new StyleTransformOrigin(new TransformOrigin(new Length(0f), new Length(0f), 0f));
            s.translate = new StyleTranslate(new Translate(new Length(move.x), new Length(move.y), 0f)); s.scale = new StyleScale(new Scale(new Vector3(sx, sy, 1f))); s.opacity = alpha;
        }
        static void Unshape(Win w) { var s = w.Frame.style; s.translate = StyleKeyword.Null; s.scale = StyleKeyword.Null; s.transformOrigin = StyleKeyword.Null; s.opacity = 1f; }
        static void Motion()
        {
            float now = Time.realtimeSinceStartup;
            for (int i = pops.Count - 1; i >= 0; i--) { var x = pops[i]; float k = Ease((now - x.T) / 0.22f); if (k >= 1f || x.W == dropWin) { if (x.W != dropWin) Unshape(x.W); pops.RemoveAt(i); continue; } float z = 0.90f + 0.10f * k; Shape(x.W, new Vector2(x.W.R.width * (1f - z) / 2f, x.W.R.height * (1f - z) / 2f), z, z, 0.3f + 0.7f * k); }
            bool want = slotAt >= 0; if (!want && slotW <= 0f) return;
            slotW = want ? Mathf.Lerp(slotW, 190f, Mathf.Min(1f, Time.unscaledDeltaTime * 18f)) : slotW - Time.unscaledDeltaTime * 1400f;
            if (!want && slotW <= 0f) { slotW = 0f; if (slot != null) slot.RemoveFromHierarchy(); slot = null; slotIn = -1; return; }
            if (slot == null || slot.panel == null || (want && slotIn != slotAt))
            {
                if (slot == null) { slot = Box(new Color(0.24f, 0.62f, 1f, 0.38f)); slot.pickingMode = PickingMode.Ignore; var q = slot.style; q.marginTop = 3; q.marginLeft = 3; q.borderTopLeftRadius = 9; q.borderTopRightRadius = 9; Border(slot, new Color(0.62f, 0.86f, 1f, 0.95f)); q.flexShrink = 0; }
                else slot.RemoveFromHierarchy();
                slotIn = want ? slotAt : Math.Max(0, slotIn); bar.Insert(Math.Min(slotIn, tabEls.Count), slot);
            }
            slot.style.width = slotW;
            if (dropWin == null) return;
            var to = slot.worldBound; var from = dropWin.R; float t = Ease((now - dropT) / 0.24f);
            float w1 = Mathf.Max(60f, float.IsNaN(to.width) ? 190f : to.width), sx = Mathf.Lerp(1f, w1 / from.width, t), sy = Mathf.Lerp(1f, 34f / from.height, t);
            Shape(dropWin, new Vector2((to.x - Host.worldBound.x - from.x) * t, (to.y - HostY - from.y) * t), sx, sy, 0.72f - 0.5f * t); slot.style.backgroundColor = Color.Lerp(new Color(0.24f, 0.62f, 1f, 0.38f), new Color(0.20f, 0.50f, 0.95f, 1f), t);
            if (t < 0.999f) return;
            var w = dropWin; int at = slotAt; dropWin = null; slotAt = -1; slotW = 0f; slot.RemoveFromHierarchy(); slot = null; slotIn = -1; Unshape(w); Tabs.Attach(w, at);
        }

        static void Ghost(bool on, Vector2 p, string title)
        {
            if (!on) { if (ghost != null) ghost.RemoveFromHierarchy(); ghost = null; return; }
            if (ghost == null)
            {
                ghost = Box(Theme.C(new Color(0.05f, 0.14f, 0.34f, 0.82f))); ghost.pickingMode = PickingMode.Ignore; ghost.style.position = Position.Absolute; ghost.style.width = 420; ghost.style.height = 260; Border(ghost, Theme.Accent);
                var t = Box(TabOn); t.style.height = 26; t.style.paddingLeft = 10; t.style.justifyContent = Justify.Center; t.Add(Text(title, 12.5f)); ghost.Add(t); try { ApplyFont(ghost); } catch { } root.Add(ghost);
            }
            var r = root.worldBound; ghost.style.left = p.x - r.x - 90; ghost.style.top = p.y - r.y - 12;
        }

        // Returns true when the pointer is on our own chrome, so the click is not a click on the game.
        public static bool Pointer(Vector2 screen, bool down, bool held, bool up, bool middleUp)
        {
            if (!shown || root == null || root.panel == null) return false;
            var p = ToPanel(screen); if (dropWin != null) return true;
            if (dragWin != null)
            {
                if (held && !up) { if (resizing) { dragWin.R.width = p.x - dragWin.R.x + grab.x; dragWin.R.height = p.y - HostY - dragWin.R.y + grab.y; } else if (!dragWin.Max) { dragWin.R.x = p.x - grab.x; dragWin.R.y = p.y - grab.y; } Windows.Apply(dragWin); }
                else
                {
                    var w = dragWin; dragWin = null;
                    // Dropping a window on the tab strip turns it back into a tab.
                    if (!resizing && slotAt >= 0) { dropWin = w; dropT = Time.realtimeSinceStartup; } else { slotAt = -1; w.Frame.style.opacity = 1f; }
                }
                if (dragWin != null) { slotAt = !resizing && In(bar, p) ? SlotFor(p) : -1; dragWin.Frame.style.opacity = slotAt >= 0 ? 0.72f : 1f; }
                return true;
            }
            if (dragTab >= 0 && dragTab < Tabs.All.Count && !down)
            {
                // Pulled off the strip: the tab becomes a window where it is dropped.
                bool away = p.y > bar.worldBound.yMax + 18 || p.y < bar.worldBound.y - 40;
                if (held && !up) { Ghost(away, p, Tabs.All[dragTab].Title); return true; }
                Ghost(false, p, null);
                if (up && away) { int i = dragTab; dragTab = -1; Tabs.Detach(i, new Vector2(p.x - Host.worldBound.x - 90, p.y - HostY - 12)); return true; }
            }
            if (down) Windows.Focus = null; if (up) { var top = Windows.All.FindLast(w => !w.Min && In(w.Frame, p)); if (top == null || Covered(top, p)) Windows.Look(); }
            if (In(bar, p))
            {
                if (down) dragTab = tabEls.FindIndex(e => In(e, p));
                if (middleUp) { int i = tabEls.FindIndex(e => In(e, p)); if (i >= 0) Tabs.Close(i); }
                if (up)
                {
                    int x = closeEls.FindIndex(e => In(e, p)), i = tabEls.FindIndex(e => In(e, p)), c = chipEls.FindIndex(e => In(e, p));
                    if (x >= 0 && x == dragTab) Tabs.Close(x);
                    else if (i >= 0 && dragTab >= 0 && i != dragTab) Tabs.Move(dragTab, i);
                    else if (i >= 0 && i == dragTab) Tabs.Switch(i);
                    else if (c >= 0 && c < Windows.All.Count) { var w = Windows.All[c]; w.Min = false; Windows.Front(w); Windows.Apply(w); Dirty(); }
                    else if (In(plus, p)) Tabs.New();
        
        
                    dragTab = -1;
                }
                return true;
            }
            if (up) dragTab = -1;
            for (int i = Windows.All.Count - 1; i >= 0; i--)
            {
                var w = Windows.All[i]; if (w.Min || !In(w.Frame, p)) continue; if (Covered(w, p)) return false;
                if (down) { Windows.Front(w); Windows.Focus = w; }
                if (In(w.Grip, p)) { if (down) { dragWin = w; resizing = true; grab = new Vector2(w.R.xMax - p.x, w.R.yMax - (p.y - HostY)); } return true; }
                if (!In(w.Bar, p)) return false;
                // A fast click can go down and up within one frame, so both are looked at.
                if (up)
                {
                    if (In(w.BClose, p)) Windows.Close(w);
                    else if (In(w.BMax, p)) { w.Max = !w.Max; Windows.Apply(w); }
                    else if (In(w.BMin, p)) { w.Min = true; Windows.Focus = null; Windows.Apply(w); Dirty(); }
                }
                if (down && !In(w.BClose, p) && !In(w.BMax, p) && !In(w.BMin, p))
                {
                    if (Time.realtimeSinceStartup - lastTitleClick < 0.35f) { w.Max = !w.Max; Windows.Apply(w); lastTitleClick = 0; }
                    else { lastTitleClick = Time.realtimeSinceStartup; dragWin = w; resizing = false; grab = new Vector2(p.x - w.R.x, p.y - w.R.y); }
                }
                return true;
            }
            return false;
        }
    }
}
