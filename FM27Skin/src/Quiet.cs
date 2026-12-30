using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The round buttons other plugins keep on top of the game are moved off the screen while a match is on, and come back after it. Nothing of those plugins is changed:
    // only the shift of the element is set, which none of them uses for its button. (Merely unseen, a button would still answer to clicks: they look for the pointer themselves.)
    public static class Quiet
    {
        static readonly List<VisualElement> away = new List<VisualElement>(); static readonly List<UIDocument> docs = new List<UIDocument>(); static float next, search, last = -9f;
        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup;
            if (!on || root == null) { Back(); return; }
            if (!Look.Turn(ref next, 0.3f)) return;
            if (Look.Up(root, "OverviewHeader") != null || Look.Up(root, "OverviewPrototype") != null || Look.Up(root, "TeamTalkPanel") != null || Look.Up(root, "TeamLineupPanel") != null || Look.Up(root, "HalfTimeTeamReport") != null) last = now;
            if (now - last > 1f) { Back(); return; }  // between two screens of a match there is a moment without either
            // Looking through all objects takes milliseconds, so the documents are looked for only now and then.
            if (now > search) { search = now + 10f; docs.Clear(); docs.AddRange(UiFind.Docs()); }
            foreach (var d in docs)
            {
                if (d == null) { search = 0f; continue; } var r = d.rootVisualElement; if (r == null || r.panel == null) { search = Mathf.Min(search, now + 1f); continue; }
                Named(r); Named(r.panel.visualTree); if (d.gameObject.name == "FM27 Talk") Talk(r);
            }
        }
        static void Named(VisualElement p) { for (int i = 0; i < p.hierarchy.childCount; i++) { var e = p.hierarchy[i]; if (e.name == "PromiseKeeperChatIcon" || e.name == "fm27-stafffollow-button") Away(e); } }
        // Its button has no name: a small square with nothing but letters or a picture in it, and beside it the red dot. The chat window is far larger, and a button of another plugin put here is a Button.
        static void Talk(VisualElement r)
        {
            for (int i = 0; i < r.hierarchy.childCount; i++)
            {
                var e = r.hierarchy[i]; if (e.TryCast<Button>() != null || e.TryCast<TextElement>() != null) continue; var l = e.layout;
                if (l.width > 0f && l.width < 200f && Mathf.Abs(l.width - l.height) < 2f && e.hierarchy.childCount <= 2) Away(e);
            }
        }
        static void Away(VisualElement e) { e.style.translate = new Translate(-20000f, 0f); if (!away.Exists(x => x.Pointer == e.Pointer)) { away.RemoveAll(x => x.panel == null); away.Add(e); } }
        static void Back() { if (away.Count == 0) { search = 0f; return; } foreach (var e in away) try { e.style.translate = StyleKeyword.Null; } catch { } away.Clear(); docs.Clear(); search = 0f; }
        public static string Dump() { string s = "on " + Core.QuietMatch.Value + ", away " + away.Count; foreach (var e in away) s += "\n" + e.name + " " + e.worldBound.ToString(); return s; }
    }
}
