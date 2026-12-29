using System;
using System.Collections.Generic;
using FM.UI;
using Il2CppInterop.Runtime;
using UnityEngine;
using Nodes = Il2CppSystem.Collections.Generic.List<FM.UI.PanelHistoryNode>;

namespace FM27Browser
{
    public class Tab { public Nodes Hist; public int Idx; public string Title = "새 탭"; }

    // Every tab owns a PanelHistoryNode list; the active tab's list is the game's own m_history.
    public static class Tabs
    {
        public static readonly List<Tab> All = new List<Tab>();
        public static readonly List<Tab> Closed = new List<Tab>();
        public static int Active = -1;
        public static Tab Cur => Active >= 0 && Active < All.Count ? All[Active] : null;

        static Tab armedFrom; static Nodes armedTemp; static float armedUntil; static bool armedBack;
        static bool armedWindow; static float backAt; static Tab backTo;
        static float nextTitle; static Tab tearing, tearBack; static float tearAt, tearUntil; static Vector2 tearPos;

        public static string ScreenOf(Tab t) { try { return t == null || t.Idx < 0 || t.Idx >= t.Hist.Count ? null : t.Hist[t.Idx].Name; } catch { return null; } }
        // An ordinary click after a Ctrl+click that opened nothing must stay an ordinary click.
        public static void Cancel() { var m = Mgr; if (m != null && Armed && (armedWindow ? armedTemp.Count == 0 : armedTemp.Count < 2)) Disarm(m); }

        public static PanelHistoryManager Mgr
        {
            get
            {
                try { if (!PanelHistoryManagerModule.Exists()) return null; var m = PanelHistoryManagerModule.Instance; return m == null ? null : m.PanelHistoryManager; }
                catch { return null; }
            }
        }
        public static bool Armed => armedFrom != null;

        // PanelHistoryNode is a struct holding references: passing one through interop corrupts memory.
        // Nodes are therefore only ever copied by the game's own List code, as ranges.
        static Nodes Slice(Nodes l, int i) => l.GetRange(i, 1);
        static void Append(Nodes l, Nodes s) => l.InsertRange(l.Count, s.Cast<Il2CppSystem.Collections.Generic.IEnumerable<PanelHistoryNode>>());
        static void Replace(Nodes l, int i, Nodes s) { l.RemoveAt(i); l.InsertRange(i, s.Cast<Il2CppSystem.Collections.Generic.IEnumerable<PanelHistoryNode>>()); }

        static int curOffset = -1;
        static unsafe void SetCurrent(PanelHistoryManager m, int i, bool notify)
        {
            if (curOffset < 0) curOffset = (int)IL2CPP.il2cpp_field_get_offset(IL2CPP.GetIl2CppField(Il2CppClassPointerStore<PanelHistoryManager>.NativeClassPtr, "m_current"));
            int* f = (int*)(m.Pointer + curOffset);
            if (*f != m.m_current.Value) throw new InvalidOperationException("m_current layout changed");
            *f = i;
            if (notify) m.OnHistoryIndexChanged(i);
        }

        public static int Resets { get; private set; }   // the game clears its history when another career comes
        public static void Reset(string why)
        {
            Resets++;
            Core.L.LogInfo("Tabs reset: " + why);
            armedFrom = null; armedTemp = null; backTo = null; Closed.Clear(); Windows.Forget();
            var keep = Cur; All.Clear(); Active = -1;
            if (keep != null) { All.Add(keep); Active = 0; }
        }

        public static void Tick()
        {
            var m = Mgr; if (m == null) return;
            var h = m.m_history; if (h == null) return;
            if (Cur == null) { All.Add(new Tab { Hist = h, Idx = m.m_current.Value }); Active = All.Count - 1; }

            if (armedFrom != null)
            {
                if (armedWindow && armedTemp.Count > 0) { var np = Windows.Find(armedTemp[0].Identifier); if ((np == null || !Windows.Settled(np)) && Time.realtimeSinceStartup < armedUntil + 1f) return; uint ident = armedTemp[0].Identifier; string title = Label(m, armedTemp, 0); var wt = new Tab { Hist = Slice(armedTemp, 0), Idx = 0, Title = title }; Disarm(m); Windows.Adopt(ident, title, wt); Reshow(m, true); }
                else if (!armedWindow && armedTemp.Count > 1 && m.m_current.Value >= 1) FinishArm(m);
                else if (Time.realtimeSinceStartup > armedUntil) Disarm(m);
                return;
            }
            var c = Cur;
            if (c.Hist.Pointer != h.Pointer) c.Hist = h;
            c.Idx = m.m_current.Value;
            if (tearing != null) Tear(m, h);
            if (backTo != null && Time.realtimeSinceStartup > backAt)
            {
                int i = All.IndexOf(backTo); backTo = null; if (i >= 0) Switch(i);
            }
            if (Time.realtimeSinceStartup > nextTitle) { nextTitle = Time.realtimeSinceStartup + 0.4f; c.Title = TitleOf(m, c) ?? c.Title; }
        }

        static string Label(PanelHistoryManager m, Nodes l, int i)
        {
            var n = l[i]; string s = m.ComposeRowLabel(ref n);
            return string.IsNullOrWhiteSpace(s) ? n.Name : s;
        }

        static string TitleOf(PanelHistoryManager m, Tab t)
        {
            try
            {
                return t.Idx < 0 || t.Idx >= t.Hist.Count ? null : Label(m, t.Hist, t.Idx);
            }
            catch (Exception e) { Core.L.LogWarning("title: " + e.Message); return null; }
        }

        // The next screen the game opens goes to a new tab. Nothing opened in time: undo.
        public static void Arm(float seconds, bool background)
        {
            var m = Mgr; if (m == null || Cur == null || armedFrom != null) return;
            int i = m.m_current.Value;
            if (i < 0 || i >= m.m_history.Count) return;
            armedFrom = Cur; armedFrom.Idx = i; armedBack = background;
            armedWindow = false; armedTemp = Slice(armedFrom.Hist, i);
            m.m_history = armedTemp; SetCurrent(m, 0, false);
            armedUntil = Time.realtimeSinceStartup + seconds;
        }

        // Empty history while the screen opens: the game then has no "previous screen" to close.
        public static void ArmWindow(float seconds)
        {
            var m = Mgr; if (m == null || Cur == null || armedFrom != null) return;
            int i = m.m_current.Value; if (i < 0 || i >= m.m_history.Count) return;
            armedFrom = Cur; armedFrom.Idx = i; armedWindow = true; armedBack = false;
            armedTemp = new Nodes(); m.m_history = armedTemp; SetCurrent(m, -1, false);
            armedUntil = Time.realtimeSinceStartup + seconds;
        }

        static void Disarm(PanelHistoryManager m)
        {
            var a = armedFrom; armedFrom = null;
            if (!armedWindow && armedTemp.Count > 0) Replace(a.Hist, a.Idx, Slice(armedTemp, 0));
            m.m_history = a.Hist; SetCurrent(m, a.Idx, true); armedTemp = null;
        }

        static void FinishArm(PanelHistoryManager m)
        {
            var a = armedFrom; armedFrom = null;
            Replace(a.Hist, a.Idx, Slice(armedTemp, 0));
            armedTemp.RemoveAt(0);
            var t = new Tab { Hist = armedTemp, Idx = m.m_current.Value - 1 };
            armedTemp = null;
            SetCurrent(m, t.Idx, true); t.Title = TitleOf(m, t) ?? t.Title;
            Active = All.IndexOf(a) + 1; All.Insert(Active, t);
            Core.L.LogInfo("New tab, tabs=" + All.Count);
            if (armedBack) { backTo = a; backAt = Time.realtimeSinceStartup + 0.6f; }
        }

        // The leaving screen is appended to the target's list, so the game sees a normal jump inside one history.
        public static bool Switch(int index)
        {
            var m = Mgr; if (m == null || Armed || index < 0 || index >= All.Count || index == Active) return false;
            var from = Cur; var to = All[index]; int ai = m.m_current.Value;
            if (to.Hist.Count == 0) return false;
            if (ai < 0 || ai >= from.Hist.Count) return false;
            from.Idx = ai; from.Title = TitleOf(m, from) ?? from.Title;
            var leaving = Slice(from.Hist, ai);
            Active = index; to.Idx = Jump(m, to.Hist, Math.Min(Math.Max(to.Idx, 0), to.Hist.Count - 1), ref leaving);
            Replace(from.Hist, ai, leaving);
            return true;
        }

        static int Jump(PanelHistoryManager m, Nodes hist, int target, ref Nodes leaving)
        {
            Append(hist, leaving);
            int last = hist.Count - 1, now = target;
            m.m_history = hist; SetCurrent(m, last, false);
            try { m.ReturnToPanel(target); }
            finally
            {
                if (hist.Count > last) { leaving = Slice(hist, last); hist.RemoveAt(last); }
                now = m.m_current.Value; if (now < 0 || now >= hist.Count) now = target;
                SetCurrent(m, now, true);
            }
            return now;
        }

        // Opens the current screen of the main view again if the game closed it (or it became a window).
        // always: also when it is still open, because the title bar shows the menu of the screen that was opened last.
        static void Reshow(PanelHistoryManager m, bool always = false)
        {
            int i = m.m_current.Value; if (i < 0 || i >= m.m_history.Count || (!always && Windows.Find(m.m_history[i].Identifier) != null)) return;
            var leaving = Slice(m.m_history, i); Cur.Idx = Jump(m, m.m_history, i, ref leaving);
        }

        // Ctrl+N: the current screen becomes a window and the main view opens it again.
        public static void PopOut()
        {
            var m = Mgr; if (m == null || Armed || Cur == null) return;
            int i = m.m_current.Value; if (i < 0 || i >= m.m_history.Count) return;
            if (Windows.Adopt(m.m_history[i].Identifier, Cur.Title, new Tab { Hist = Slice(m.m_history, i), Idx = 0, Title = Cur.Title })) Reshow(m);
        }

        // Tab dragged off the strip. A tab behind is shown first, because only an open screen can become a window.
        public static void Detach(int index, Vector2 at)
        {
            if (Armed || tearing != null || index < 0 || index >= All.Count) return;
            if (All.Count == 1) { PopOut(); if (Windows.Focus != null) { Windows.Focus.R.x = at.x; Windows.Focus.R.y = at.y; Windows.Apply(Windows.Focus); } return; }
            var t = All[index]; tearBack = index == Active ? All[index > 0 ? index - 1 : 1] : Cur;
            if (index != Active && !Switch(index)) return;
            tearing = t; tearPos = at; tearAt = Time.realtimeSinceStartup + 0.05f; tearUntil = tearAt + 3f;
        }
        static void Tear(PanelHistoryManager m, Nodes h)
        {
            float now = Time.realtimeSinceStartup; if (now < tearAt) return;
            if (Cur != tearing || now > tearUntil) { if (Cur == tearing) Core.L.LogWarning("detach: screen not found"); tearing = null; return; }
            int i = m.m_current.Value; if (i < 0 || i >= h.Count ) return;
            // While a screen is loading the game keeps it far off screen.
            var ready = Windows.Find(h[i].Identifier); if (ready == null && now > tearUntil - 2.5f) ready = Windows.FindByName(h[i].Name); if (ready == null || !Windows.Settled(ready)) { tearAt = now + 0.1f; return; }
            var t = tearing; tearing = null; t.Title = TitleOf(m, t) ?? t.Title;
            if (!Windows.Adopt(h[i].Identifier, t.Title, t, tearPos)) return;
            int back = Math.Max(0, All.IndexOf(tearBack)); if (Switch(back)) { var c = Cur; All.Remove(t); Active = All.IndexOf(c); }
            Core.L.LogInfo("Tab detached: " + t.Title);
        }
        // Closing a window must not touch the main view: the game takes "a player report was closed" for the one shown there
        // and steps back in its history. While the window goes, the game sees an empty history.
        public static void Quiet(Action a)
        {
            var m = Mgr; if (m == null || m.m_history == null) { a(); return; } var h = m.m_history; int i = m.m_current.Value;
            m.m_history = new Nodes(); SetCurrent(m, -1, false);
            try { a(); } finally { m.m_history = h; SetCurrent(m, i, false); }
        }
        public static void Attach(Win w, int at)
        {
            if (Armed || Cur == null || w.Own != null) return; var t = w.Tab; Windows.Close(w); if (t == null || All.Contains(t)) return;
            at = Math.Min(Math.Max(at, 0), All.Count); var c = Cur; All.Insert(at, t); Active = All.IndexOf(c); Switch(at);
            Core.L.LogInfo("Window attached: " + t.Title);
        }
        public class Seen { public string Title; public Tab Tab; public int Index; public bool Current; }
        // Screens in the history of every tab, newest first.
        public static List<Seen> Visited(int max)
        {
            var r = new List<Seen>(); var m = Mgr; if (m == null || Armed || Cur == null) return r; Cur.Idx = m.m_current.Value;
            foreach (var t in All) for (int k = t.Hist.Count - 1; k >= 0 && r.Count < max; k--) { string s = null; try { s = Label(m, t.Hist, k); } catch { } if (!string.IsNullOrWhiteSpace(s) && !r.Exists(x => x.Title == s)) r.Add(new Seen { Title = s, Tab = t, Index = k, Current = k == t.Idx }); }
            return r;
        }
        public static void Go(Tab t, int index)
        {
            var m = Mgr; if (m == null || Armed) return; int i = All.IndexOf(t); if (i < 0 || index < 0 || index >= t.Hist.Count) return;
            if (i != Active) { t.Idx = index; Switch(i); return; }
            if (index != m.m_current.Value) m.ReturnToPanel(index);
        }
        // A card (such as player instructions) lies over a screen. Leaves the card and returns the name of the screen below, or null when there is no card.
        public static string LeaveCard()
        {
            var m = Mgr; if (m == null || Armed || Cur == null) return null; var h = m.m_history; int i = m.m_current.Value, k = i;
            while (k > 0 && k < h.Count && h[k].Layer.Name != "MenuBody" && h[k].Layer.Name != "ReportBody") k--;
            if (k == i) return null; string n = h[k].Name; m.ReturnToPanel(k); return n;
        }
        public static void Duplicate()
        {
            var m = Mgr; if (m == null || Armed || Cur == null) return; int i = m.m_current.Value; if (i < 0 || i >= m.m_history.Count) return;
            var from = Cur; from.Idx = i; var t = new Tab { Hist = Slice(m.m_history, i), Idx = 0, Title = from.Title };
            All.Insert(Active + 1, t); Active++; m.m_history = t.Hist; SetCurrent(m, 0, true);
        }

        public static void New()
        {
            var m = Mgr; if (m == null || Armed || Cur == null) return;
            int i = m.m_current.Value; if (i < 0 || i >= m.m_history.Count) return;
            if (m.m_history[i].Name == "PortalScreen") { Duplicate(); return; }
            var portal = UiFind.FirstButton("buttons-button-navigation-default"); if (portal == null) return;
            Arm(2f, false); portal.SimulateButtonClick(false);
        }
        public static void Move(int a, int b) { var c = Cur; var t = All[a]; All.RemoveAt(a); All.Insert(b, t); Active = All.IndexOf(c); }
        public static void Close(int index)
        {
            if (index < 0 || index >= All.Count || All.Count < 2 || Armed) return;
            var t = All[index];
            if (index == Active && !Switch(index + 1 < All.Count ? index + 1 : index - 1)) return;
            var cur = Cur; All.Remove(t); Active = All.IndexOf(cur);
            Closed.Add(t); if (Closed.Count > 20) Closed.RemoveAt(0);
        }

        public static void Reopen()
        {
            if (Closed.Count == 0 || Armed) return;
            var t = Closed[Closed.Count - 1]; Closed.RemoveAt(Closed.Count - 1);
            All.Insert(Active + 1, t); Switch(Active + 1);
        }
        public static void Cycle(int d) { if (All.Count > 1) Switch((Active + d + All.Count) % All.Count); }

        public static string Dump()
        {
            var sb = new System.Text.StringBuilder(); var m = Mgr;
            sb.AppendLine("mgr=" + (m != null) + " active=" + Active + " armed=" + Armed + (m != null ? " cur=" + m.m_current.Value + " count=" + m.m_history.Count : ""));
            for (int i = 0; i < All.Count; i++)
            {
                sb.AppendLine((i == Active ? "* " : "  ") + i + " [" + All[i].Title + "] idx=" + All[i].Idx);
                for (int k = 0; k < All[i].Hist.Count; k++) { var n = All[i].Hist[k]; sb.AppendLine("      " + k + " " + n.Name + " layer=" + n.Layer.Name + " id=" + n.PanelID + " ident=" + n.Identifier + " tracks=" + n.TracksOpenPanel); }
            }
            return sb.ToString();
        }
    }
}
