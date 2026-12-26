using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;
using Panel = SI.Bindable.Panel;

namespace FM27Browser
{
    // The part of the window area that a maximised window may fill while our own skin is off: the game's menu rows
    // and the side bars of other skins stay free. Side bars are found by their shape, not by name: many buttons
    // stacked along the left or right edge, outside the game's screens.
    public static class Room
    {
        public static float Left, Top, Right; public static bool Changed; static float next; const float Widest = 420f;
        static bool Shown(VisualElement e) { var r = e.resolvedStyle; return r.display != DisplayStyle.None && r.visibility == Visibility.Visible && r.opacity > 0.05f; }

        public static void Again() => next = 0f;
        // True when the room has changed.
        public static bool Measure(VisualElement root, VisualElement host, VisualElement bar, bool ours, bool now)
        {
            float t = Time.realtimeSinceStartup; if (!now && t < next) return false; next = t + 0.8f;
            float l = 0f, u = 0f, r = 0f; var h = host.worldBound;
            if (!ours && h.width > 400f && h.height > 200f)
            {
                u = Rows(root, h); var found = new List<VisualElement>(); int left = 6000;
                try { Buttons(root, host, bar, found, 0, ref left); } catch (Exception e) { Core.L.LogWarning("room: " + e.Message); }
                l = Side(found, h, true); r = Side(found, h, false); if (u <= 0f) u = Strip(found, h);
                // Some skins push the body of the game aside for their bar; that says it even when the buttons do not.
                var body = root.Q("MenuBody", (string)null); if (body != null && Shown(body)) { var b = body.worldBound; if (b.width > h.width * 0.5f) { float bl = b.x - h.x, br = h.xMax - b.xMax; if (bl > 30f && bl < Widest) l = Mathf.Max(l, bl); if (br > 30f && br < Widest) r = Mathf.Max(r, br); } }
                if (!Core.SideBar.Value || l + r > h.width * 0.6f) l = r = 0f;
            }
            if (Mathf.Abs(l - Left) < 0.5f && Mathf.Abs(u - Top) < 0.5f && Mathf.Abs(r - Right) < 0.5f) return false;
            Left = l; Top = u; Right = r; return Changed = true;
        }
        // The game's own two menu rows.
        static float Rows(VisualElement root, Rect h)
        {
            float y = 0f;
            foreach (string n in new[] { "MainNav", "EntityGradient" }) { var e = root.Q(n, (string)null); if (e == null || !Shown(e)) continue; var b = e.worldBound; if (b.width > h.width * 0.4f && b.x > h.x - 10f && b.height < 160f) y = Mathf.Max(y, b.yMax - h.y); }
            return y > 20f && y < 160f ? y : 0f;
        }
        static void Buttons(VisualElement e, VisualElement host, VisualElement bar, List<VisualElement> into, int depth, ref int left)
        {
            for (int i = 0; i < e.hierarchy.childCount && left > 0; i++)
            {
                var c = e.hierarchy[i]; left--; if (c.Pointer == host.Pointer || c.Pointer == bar.Pointer || !Shown(c)) continue; string n = c.name ?? "";
                if (n == "Overlay" || n.StartsWith("FMWindows") || c.TryCast<Panel>() != null) continue;
                if (n.Contains("Button") && c.worldBound.height < 120f || c.TryCast<SIButton>() != null || c.TryCast<Button>() != null) { var b = c.worldBound; if (b.width > 12f && b.height > 12f) { into.Add(c); continue; } }
                if (depth < 45) Buttons(c, host, bar, into, depth + 1, ref left);
            }
        }
        // The outermost holder of a button that is still as narrow as a side bar.
        static Rect Holder(VisualElement e, Func<Rect, bool> fits) { var b = e.worldBound; for (var p = e.hierarchy.parent; p != null && fits(p.worldBound); p = p.hierarchy.parent) { var q = p.worldBound; if (q.width >= b.width && q.height >= b.height) b = q; } return b; }
        static float Side(List<VisualElement> all, Rect h, bool left)
        {
            var near = all.FindAll(e => { var b = e.worldBound; return b.width < Widest && (left ? b.x - h.x < 60f && b.x > h.x - 10f : h.xMax - b.xMax < 60f && b.xMax < h.xMax + 10f); });
            var rows = new List<float>(); float lo = float.MaxValue, hi = float.MinValue;
            foreach (var e in near) { var b = e.worldBound; lo = Mathf.Min(lo, b.y); hi = Mathf.Max(hi, b.yMax); if (!rows.Exists(y => Mathf.Abs(y - b.y) < 10f)) rows.Add(b.y); }
            if (rows.Count < 5 || hi - lo < h.height * 0.3f) return 0f;
            float far = 0f; foreach (var e in near) { var b = Holder(e, q => q.width <= Widest && (left ? q.x > h.x - 10f && q.x - h.x < 60f : q.xMax < h.xMax + 10f && h.xMax - q.xMax < 60f)); far = Mathf.Max(far, left ? b.xMax - h.x : h.xMax - b.x); }
            return Mathf.Clamp(far, 0f, Widest + 60f);
        }
        // A menu row along the top that is not where the game keeps it.
        static float Strip(List<VisualElement> all, Rect h)
        {
            var near = all.FindAll(e => { var b = e.worldBound; return b.height < 90f && b.y > h.y - 10f && b.yMax - h.y < 110f; }); if (near.Count < 5) return 0f;
            float lo = float.MaxValue, hi = float.MinValue, far = 0f; foreach (var e in near) { var b = e.worldBound; lo = Mathf.Min(lo, b.x); hi = Mathf.Max(hi, b.xMax); far = Mathf.Max(far, b.yMax - h.y); }
            return hi - lo > h.width * 0.35f ? far + 4f : 0f;
        }
    }
}