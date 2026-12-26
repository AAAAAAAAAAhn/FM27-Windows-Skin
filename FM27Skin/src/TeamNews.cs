using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The team sheet before a match: shirt numbers on plates in the club's colour, both sides lined up along the middle,
    // and no empty box when the staff have nothing to say.
    public static class TeamNews
    {
        static float next; static VisualElement seen; static readonly List<VisualElement> done = new List<VisualElement>();

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (!Look.Turn(ref next, 0.3f)) return;
            try
            {
                var p = Look.Up(root, "TeamNewsPanel"); if (p == null) { seen = null; done.Clear(); return; }
                if (!on) { if (seen != null) Undo(p); return; }
                if (seen == null || seen.Pointer != p.Pointer) { done.Clear(); seen = p; }
                var sheet = p.Q("DisplayMatchSquad", (string)null); if (sheet == null) return;
                Head(sheet); var bars = sheet.Q("starting_11", (string)null); if (bars == null) return;
                Color home = Bar(bars, "HomeTeamBar"), away = Bar(bars, "AwayTeamBar");
                foreach (string n in new[] { "HomeStarters", "HomeSubs" }) Side(sheet.Q(n, (string)null), home, true);
                foreach (string n in new[] { "AwayStarters", "AwaySubs" }) Side(sheet.Q(n, (string)null), away, false);
                Staff(p, sheet);
            }
            catch (Exception e) { next = now + 5f; Core.L.LogWarning("team news: " + e.Message); }
        }

        static void Head(VisualElement sheet)
        {
            var h = sheet.Q("upper-frame", (string)null); if (h == null) return; Keep(h);
            h.style.backgroundImage = new StyleBackground(Ui.Tex("s_head.png")); h.style.backgroundColor = Color.clear;
            var clubs = sheet.Q("Clubs", (string)null); if (clubs != null) Ui.Each(clubs, e => { if (e.name != "Bg") return; Keep(e); e.style.backgroundColor = Color.clear; e.style.width = 64; e.style.height = 60; var i = e.Q("ClubIcon", (string)null); if (i != null) { Keep(i); i.style.width = 58; i.style.height = 58; } }, 0, 12);
            if (!Theme.Light) Ui.Each(sheet, e => { if (!(e.ClassListContains("game-concepts-stadium_small") || e.ClassListContains("game-concepts-captain_small") || e.name == "WeatherIcon")) return; Keep(e); e.style.unityBackgroundImageTintColor = new Color(0.94f, 0.97f, 1f, 1f); var i = e.TryCast<Image>(); if (i != null) i.tintColor = Color.white; }, 0, 60);
            var news = seen.Q("TeamNews", (string)null); foreach (var b in new[] { news?.parent, news?.hierarchy.parent, news?.hierarchy.parent?.hierarchy.parent, h.hierarchy.parent }) if (b != null) { Keep(b); var s = b.style; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = Theme.Light ? new Color(0.44f, 0.64f, 0.88f, 0.55f) : Theme.C(new Color(0.49f, 0.71f, 1f, 0.40f)); }
        }

        static Color Bar(VisualElement at, string name)
        {
            var c = new Color(0.12f, 0.44f, 0.92f); var b = at.Q(name, (string)null); if (b == null) return c;
            Ui.Each(b, e => { var x = e.resolvedStyle.backgroundColor; if (x.a > 0.5f) c = x; }, 0, 8); return c;
        }

        static void Side(VisualElement list, Color club, bool home)
        {
            if (list == null) return; bool big = list.name.EndsWith("Starters"), bright = club.r * 0.299f + club.g * 0.587f + club.b * 0.114f > 0.62f; var ink = bright ? new Color(0.04f, 0.10f, 0.22f) : Color.white;
            Ui.Each(list, e =>
            {
                if (e.name != "person_number") return; var s = e.style; if (s.backgroundColor.keyword == StyleKeyword.Undefined && s.backgroundColor.value == club && s.width.keyword == StyleKeyword.Undefined) return;
                Keep(e); s.backgroundColor = club; s.color = ink; s.width = 32; s.height = 20; s.paddingLeft = 0; s.paddingRight = 0; s.marginLeft = 0; s.marginRight = 0; s.flexShrink = 0; s.unityTextAlign = TextAnchor.MiddleCenter;
                s.borderTopLeftRadius = 6; s.borderTopRightRadius = 6; s.borderBottomLeftRadius = 6; s.borderBottomRightRadius = 6;
                var hold = e.hierarchy.parent; Keep(hold); var o = hold.style; o.width = 32; o.height = 20; o.flexShrink = 0; o.marginLeft = home ? 8 : 0; o.marginRight = home ? 0 : 8; o.marginTop = 0; o.marginBottom = 0; o.paddingTop = 0; o.paddingBottom = 0; o.paddingLeft = 0; o.paddingRight = 0; o.alignSelf = Align.Center; VisualElement outer = null, item = null; for (var q = e.hierarchy.parent; q != null && !q.ClassListContains("virtualised-list__item"); q = q.hierarchy.parent)
                {
                    item = q.hierarchy.parent; if (!q.ClassListContains("row-direction-normal")) continue; Keep(q); var r = q.style; r.justifyContent = home ? Justify.FlexEnd : Justify.FlexStart; r.alignItems = Align.Center; outer = q;
                }
                if (outer != null) outer.style.height = big ? 28 : 24; if (item != null) { Keep(item); item.style.height = big ? 28 : 24; }
            }, 0, 60);
        }

        // Nothing from the staff: the box goes and the two others move to the middle.
        static void Staff(VisualElement p, VisualElement sheet)
        {
            var box = p.Q("StaffAdvice", (string)null); var left = p.Q("OppositionTeamChanges", (string)null); if (box == null || left == null) return;
            var view = box.Q("View", (string)null); bool empty = view != null && view.hierarchy.childCount == 0; float dx = empty ? (box.worldBound.width > 0 ? box.worldBound.width + 15f : 327f) / 2f : 0f;
            if (empty == (box.style.visibility.keyword == StyleKeyword.Undefined && box.style.visibility.value == Visibility.Hidden)) return;
            Keep(box); Keep(left); Keep(sheet); box.style.visibility = empty ? Visibility.Hidden : Visibility.Visible; foreach (var e in new[] { left, sheet }) e.style.translate = new Translate(dx, 0f);
        }

        static void Keep(VisualElement e) { if (!done.Exists(x => x.Pointer == e.Pointer)) done.Add(e); }
        static void Undo(VisualElement p)
        {
            var n = StyleKeyword.Null; seen = null;
            foreach (var e in done) try { var s = e.style; s.backgroundImage = n; s.backgroundColor = n; s.color = n; s.width = n; s.height = n; s.paddingLeft = n; s.paddingRight = n; s.marginLeft = n; s.marginRight = n; s.unityTextAlign = n; s.borderTopLeftRadius = n; s.borderTopRightRadius = n; s.borderBottomLeftRadius = n; s.borderBottomRightRadius = n; s.justifyContent = n; s.alignItems = n; s.alignSelf = n; s.unityBackgroundImageTintColor = n; s.flexShrink = n; s.marginTop = n; s.marginBottom = n; s.paddingTop = n; s.paddingBottom = n; s.borderTopColor = n; s.borderBottomColor = n; s.borderLeftColor = n; s.borderRightColor = n; if (e.name == "StaffAdvice") s.visibility = n; if (e.name == "OppositionTeamChanges" || e.name == "DisplayMatchSquad") s.translate = n; } catch { }
            done.Clear();
        }
    }
}