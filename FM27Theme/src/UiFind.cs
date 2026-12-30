using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    public static class UiFind
    {
        // For tests: the pointer comes to rest on a place, without the real mouse.
        public static string Hover(string xy)
        {
            var q = xy.Split((char)32); var at = new Vector2(float.Parse(q[0]), float.Parse(q[1])); var t = Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement.panel.Pick(at); if (t == null) return "nothing there";
            for (var p = t; p != null; p = p.hierarchy.parent)
            {
                SI.Bindable.Tooltip tip = null; Ui.Each(p, e => { tip ??= e.TryCast<SI.Bindable.Tooltip>(); }); if (tip == null) continue; if (tip.m_manipulator == null) return "no manipulator"; tip.m_manipulator.Show(); return "shown for " + t.name;
            }
            return "no preview here";
        }
        public static List<UIDocument> Docs()
        {
            var r = new List<UIDocument>();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UIDocument>()))
            {
                var d = o.TryCast<UIDocument>();
                try { if (d != null && d.isActiveAndEnabled && d.rootVisualElement != null && d.rootVisualElement.panel != null) r.Add(d); } catch { }
            }
            r.Sort((a, b) => Order(b).CompareTo(Order(a)));
            return r;
        }
        // The game's own document. Looking through all objects takes several milliseconds, so it is remembered while it is on the screen.
        static UIDocument main; static float again;
        public static UIDocument Main()
        {
            if (!FM27Browser.Look.Old) try { if (main != null && main.isActiveAndEnabled && main.rootVisualElement != null && main.rootVisualElement.panel != null) return main; } catch { }
            if (Time.realtimeSinceStartup < again) return null; main = Docs().Find(x => x.gameObject.name == "MainUIDocument"); if (main == null) again = Time.realtimeSinceStartup + 0.2f; return main;
        }
        static float Order(UIDocument d) => (d.panelSettings != null ? d.panelSettings.sortingOrder * 1000f : 0f) + d.sortingOrder;

        public static VisualElement At(Vector2 screen)
        {
            foreach (var d in Docs())
            {
                var p = d.rootVisualElement.panel;
                var e = p.Pick(RuntimePanelUtils.ScreenToPanel(p, new Vector2(screen.x, Screen.height - screen.y)));
                if (e != null) return e;
            }
            return null;
        }
        public static SI.Bindable.SIButton FirstButton(string name)
        {
            SI.Bindable.SIButton hit = null;
            foreach (var d in Docs()) Walk(d.rootVisualElement, (e, _) => { if (hit == null && e.name == name) hit = e.TryCast<SI.Bindable.SIButton>(); });
            return hit;
        }
        public static T Up<T>(VisualElement e) where T : VisualElement
        {
            for (int i = 0; e != null && i < 40; i++, e = e.hierarchy.parent) { var t = e.TryCast<T>(); if (t != null) return t; }
            return null;
        }
        public static bool Visible(VisualElement e)
        {
            try { var r = e.worldBound; return e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility != Visibility.Hidden && r.width > 1 && r.height > 1; } catch { return false; }
        }
        public static string Text(VisualElement e, int depth = 0)
        {
            if (e == null || depth > 5) return null;
            var te = e.TryCast<TextElement>(); if (te != null && !string.IsNullOrWhiteSpace(te.text)) return te.text;
            for (int i = 0; i < e.hierarchy.childCount; i++) { var s = Text(e.hierarchy[i], depth + 1); if (s != null) return s; }
            return null;
        }
        public static void Walk(VisualElement e, Action<VisualElement, int> f, int depth = 0, int max = 60)
        {
            if (e == null || depth > max || !Visible(e)) return;
            f(e, depth);
            for (int i = 0; i < e.hierarchy.childCount; i++) Walk(e.hierarchy[i], f, depth + 1, max);
        }
    }
}
