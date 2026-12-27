using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Player screen: the list behind the button for actions opens beside the player's card, as wide as its own entries, where all of them have room.
    // The game opens it above the button, as wide as the button: over the photo, half of it empty, and with a bar to scroll when the room above runs out.
    // It writes place and size of its box anew all the time, so the box stays as it is, unseen (class fmw-menu), and only the list in it is moved.
    public static class Menu
    {
        const float Bar = 48f; const string Mark = "fmw-menu";
        static VisualElement box, card, list, pad, veil; static float look;

        public static void Tick(VisualElement root, bool on)
        {
            if (!on || root == null || root.panel == null) { Undo(); return; }
            var all = Look.Up(root, "floating-element-root"); if (all == null) { Undo(); return; }
            if (box != null && (box.panel == null || box.hierarchy.parent == null || list.panel == null || card.panel == null || box.resolvedStyle.display == DisplayStyle.None)) Undo();
            if (box == null) { for (int i = 0; i < all.hierarchy.childCount && box == null; i++) Take(root, all.hierarchy[i]); if (box == null) return; }
            Place(all);
        }
        // The game darkens everything else on the screen while a list, a filter or the like is open. One veil in a document of its own does it for all of them; it stays clear, so that it does not flash up first.
        public static void Clear(bool on)
        {
            if (veil != null && veil.panel == null) veil = null;
            if (veil == null) { if (!on || Time.unscaledTime < look) return; look = Time.unscaledTime + 1f; var d = UiFind.Docs().Find(x => x.gameObject.name == "UIHighlighting"); if (d == null) return; veil = d.rootVisualElement.Q((string)null, "highlighting"); if (veil == null) return; }
            var o = veil.style.opacity; if (on) { if (o.keyword != StyleKeyword.Undefined || o.value != 0f) veil.style.opacity = 0f; } else { veil.style.opacity = StyleKeyword.Null; veil = null; }
        }
        static void Take(VisualElement root, VisualElement e)
        {
            if (!e.ClassListContains("floating-element") || e.resolvedStyle.display == DisplayStyle.None) return; var m = e.Q((string)null, "cascading-menu"); if (m == null || !(e.layout.width > 50f)) return;
            var page = root.Q((string)null, "fmw-player"); var b = page?.Q("FrameActions", (string)null); if (b == null) return; var at = b.worldBound; var w = e.worldBound; if (Mathf.Abs(at.x - w.x) > 8f || Mathf.Abs(at.width - w.width) > 12f) return;
            box = e; card = b; list = m; pad = e.Q("floating-element-mouse-over-padding", (string)null); e.AddToClassList(Mark); e.pickingMode = PickingMode.Ignore; if (pad != null) pad.pickingMode = PickingMode.Ignore;
        }
        static void Place(VisualElement all)
        {
            var a = all.worldBound; var w = box.worldBound; var b = card.worldBound; float room = a.height - Bar - 16f; var s = list.style;
            if (s.maxHeight.keyword != StyleKeyword.Undefined || Mathf.Abs(s.maxHeight.value.value - room) > 0.5f) s.maxHeight = room;
            float tall = list.layout.height; if (!(tall > 10f)) return; float edge = box.resolvedStyle.borderLeftWidth;
            float x = b.xMax + 12f - w.x - edge, y = Mathf.Clamp(b.yMin, a.yMin + 8f, Mathf.Max(a.yMin + 8f, a.yMax - Bar - 8f - tall)) - w.y - edge;
            if (Off(s.left, x)) s.left = x; if (Off(s.top, y)) s.top = y;
        }
        static bool Off(StyleLength l, float v) => l.keyword != StyleKeyword.Undefined || Mathf.Abs(l.value.value - v) > 0.5f;
        static void Undo()
        {
            if (box == null) return;
            try { box.RemoveFromClassList(Mark); box.pickingMode = PickingMode.Position; if (pad != null) pad.pickingMode = PickingMode.Position; var s = list.style; s.left = s.top = s.maxHeight = StyleKeyword.Null; } catch { }
            box = card = list = pad = null;
        }
        public static string Dump() => "veil " + (veil == null ? "none" : veil.resolvedStyle.opacity + " shown " + veil.resolvedStyle.display + " in it " + veil.hierarchy.childCount) + "\n" + (box == null ? "menu closed\n" : "menu box " + box.worldBound + " list " + list.worldBound + " card " + card.worldBound + "\n");
    }
}
