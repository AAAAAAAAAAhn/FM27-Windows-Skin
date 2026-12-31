using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // A part of a window that may be longer than its room: moved with the wheel, or by the thin line at its right, which is only there when there is something to move.
    public sealed class Scrolled
    {
        const string Name = "FMWScroll"; const float Step = 96f;
        public readonly VisualElement View, Inner; readonly VisualElement rail, bar; float at, goal, grab; bool held, hot;
        public Scrolled(VisualElement into, float from = 0f)
        {
            View = new VisualElement { name = Name, pickingMode = PickingMode.Ignore }; var v = View.style; v.flexGrow = 1; v.flexShrink = 1; v.flexBasis = 0; v.minHeight = 0; v.overflow = Overflow.Hidden;
            Inner = new VisualElement { pickingMode = PickingMode.Ignore }; var i = Inner.style; i.flexShrink = 0; i.minHeight = new Length(100f, LengthUnit.Percent); i.paddingRight = 16; View.Add(Inner);
            rail = new VisualElement { pickingMode = PickingMode.Ignore }; var r = rail.style; r.position = Position.Absolute; r.right = 0; r.top = 0; r.bottom = 0; r.width = 12; r.display = DisplayStyle.None; View.Add(rail);
            bar = new VisualElement { pickingMode = PickingMode.Ignore }; var b = bar.style; b.position = Position.Absolute; b.right = 2; b.width = 6; Ui.Radius(bar, 3); rail.Add(bar); into.Add(View); at = goal = from;
        }
        public float At => goal; public bool Held => held;
        float Room => View.layout.height; float Most => Mathf.Max(0f, Inner.layout.height - Room);
        public void To(float y) => goal = Mathf.Max(0f, y); public void To(VisualElement e) => goal = Mathf.Max(0f, e.worldBound.y - Inner.worldBound.y);
        // Every frame. free: the pointer is over this window and nothing lies above it.
        public void Tick(bool free, Vector2 p)
        {
            float all = Inner.layout.height, room = Room; if (View.panel == null || float.IsNaN(all) || float.IsNaN(room) || room < 20f) return; float most = Most; var m = Mouse.current; bool over = free && View.worldBound.Contains(p);
            if (m != null && over && most > 0f && !held) { float w = m.scroll.ReadValue().y; if (w != 0f) goal -= Mathf.Sign(w) * Step * Mathf.Max(1f, Mathf.Abs(w) / 120f); }
            float h = most > 0f ? Mathf.Max(32f, room * room / all) : 0f; if (held) { if (m == null || !m.leftButton.isPressed) held = false; else at = goal = (p.y - View.worldBound.y - grab) / Mathf.Max(1f, room - h) * most; }
            goal = Mathf.Clamp(goal, 0f, most); at = Mathf.Abs(goal - at) < 0.6f ? goal : Mathf.Lerp(at, goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 20f)); at = Mathf.Clamp(at, 0f, most); if (Inner.style.top.value.value != -at) Inner.style.top = -at;
            var see = most > 0.5f ? DisplayStyle.Flex : DisplayStyle.None; if (rail.style.display != see) rail.style.display = see; if (most <= 0.5f) return; bar.style.height = h; bar.style.top = (room - h) * at / most;
            bool now = held || over && rail.worldBound.Contains(p); if (now != hot || bar.style.backgroundColor.keyword != StyleKeyword.Undefined || bar.style.backgroundColor.value.a == 0f) { hot = now; var c = Theme.Accent; c.a = hot ? 0.95f : 0.5f; bar.style.backgroundColor = c; bar.style.width = hot ? 8 : 6; bar.style.right = hot ? 1 : 2; }
        }
        // True when the press belongs to the line at the side. Beside the line itself, it jumps there.
        public bool Press(Vector2 p)
        {
            if (View.panel == null || rail.style.display == DisplayStyle.None || !rail.worldBound.Contains(p)) return false; var b = bar.worldBound; grab = b.Contains(new Vector2(b.center.x, p.y)) ? p.y - b.y : b.height / 2f; held = true; return true;
        }
        // What has been moved out of sight is not under the pointer.
        public static bool Seen(VisualElement e, Vector2 p) { for (var u = e.hierarchy.parent; u != null; u = u.hierarchy.parent) if (u.name == Name) return u.worldBound.Contains(p); return true; }
    }
}
