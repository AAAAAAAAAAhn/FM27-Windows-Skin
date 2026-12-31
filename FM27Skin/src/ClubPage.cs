using System.Collections.Generic;
using SI.Bindable;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The profile of a club: the people who matter as photos in place of the table of two names, and what the club has won in the empty room beside the kits.
    public static class ClubPage
    {
        static readonly (string Role, string Path, string Value, string Unit)[] Who = {
            ("감독", "MainTeam.Manager", null, null), ("주장", "MainTeam.Captain", null, null), ("부주장", "MainTeam.ViceCaptain", null, null), ("핵심 선수", "MainTeam.KeyPlayer", null, null), ("유망주", "MainTeam.HotProspect", null, null),
            ("최다 득점", "MainTeam.TopGoalscorerPlayer.Player", "MainTeam.TopGoalscorerPlayer.StatValue", "골"), ("최다 도움", "MainTeam.MostAssistsPlayer.Player", "MainTeam.MostAssistsPlayer.StatValue", "도움"), ("최고 평점", "MainTeam.HighestAverageRatingPlayer.Player", "MainTeam.HighestAverageRatingPlayer.StatValue", "") };
        class Card { public VisualElement Box; public Person P; public Label Value; public Asking.Q N; }
        class Prize { public Asking.Q Count, Name, Id, Stage; public VisualElement Box; public SIImage Pic; public Label No; public SIText Says; public bool Done; }
        static readonly List<Card> cards = new List<Card>(); static readonly List<Prize> prizes = new List<Prize>(); static VisualElement people, kits, row, shelf, grid; static Asking.Q list; static string look; static float next, since; static long club = -1; static Asking.Q which; static float again;

        public static void Tick(VisualElement root, bool faces, bool cups)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.2f; var at = (faces || cups) && root != null ? Look.Up(root, "KeyPeopleFrame") : null; if (at != null && !UiFind.Visible(at)) at = null;
            if (people != null && (at == null || at.Pointer != people.Pointer || look != Theme.Seal || (row != null) != faces || (shelf != null) != cups)) Undo(); if (at == null) return;
            if (people == null) { people = at; look = Theme.Seal; kits = at.hierarchy.parent?.Q("KitsTitleText", (string)null)?.hierarchy.parent; if (faces) Row(); if (cups && kits != null) Shelf(); club = -1; again = 0f; }
            var src = Asking.Source(at, "Club") ?? Asking.Source(at, "club"); if (src == null) return;
            // The page stays and gets another club.
            if (which == null && now > again) { which = Asking.Ask(at, src, "UniqueId"); again = now + 1f; }
            if (which != null && which.Come) { long n = float.IsNaN(which.N) ? 0 : (long)which.N; Asking.Drop(which); which = null; if (n != club) { club = n; Fill(at, src); } }
            foreach (var c in cards) { c.P.Tick(); if (c.N != null && c.N.Come) { c.Value.text = float.IsNaN(c.N.N) ? "" : c.N.N.ToString(c.N.N % 1f == 0f ? "0" : "0.00") + Who[cards.IndexOf(c)].Unit; Asking.Drop(c.N); c.N = null; } bool any = c.P.Says != "" || now - since < 1.5f; var d = any ? DisplayStyle.Flex : DisplayStyle.None; if (c.Box.style.display.value != d) c.Box.style.display = d; }
            Cups(at, now);
        }
        static void Fill(VisualElement at, TypedValue src)
        {
            since = Time.realtimeSinceStartup; for (int i = 0; i < cards.Count; i++) { var c = cards[i]; c.P.Clear(); if (i == 0) c.P.Other = people.Q("manager-frame", (string)null)?.Q("PersonImage", (string)null)?.TryCast<SIImage>(); c.P.From(at, src, Who[i].Path); if (c.Value != null) { c.Value.text = ""; Asking.Drop(c.N); c.N = Asking.Ask(at, src, Who[i].Value); } }
            if (shelf != null) { foreach (var p in prizes) Drop(p); prizes.Clear(); Asking.Drop(list); list = Asking.Ask(at, src, "HistoryHonours.HistoryHonoursList"); }
        }
        static void Row()
        {
            row = new VisualElement { name = "FMWindowsPeople", pickingMode = PickingMode.Ignore }; var s = row.style; s.flexDirection = FlexDirection.Row; s.alignSelf = Align.Stretch; s.flexShrink = 0; s.justifyContent = Justify.SpaceBetween; var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f));
            for (int i = 1; i < people.hierarchy.childCount; i++) people.hierarchy[i].style.display = DisplayStyle.None;
            foreach (var w in Who)
            {
                var b = new VisualElement { pickingMode = PickingMode.Ignore }; var q = b.style; q.width = new Length(12f, LengthUnit.Percent); q.alignItems = Align.Center; q.paddingTop = 10; q.paddingBottom = 10; q.paddingLeft = q.paddingRight = 6; Ui.Radius(b, 10); q.backgroundColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.07f));
                var t = Ui.Text(w.Role, 12); Tight(t); t.style.color = grey; t.style.marginBottom = 8; b.Add(t); Css.Apply(t); var c = new Card { Box = b, P = new Person(84f, 14f) }; b.Add(c.P.Frame); var n = c.P.Name.style; n.marginTop = 8; n.maxWidth = new Length(100f, LengthUnit.Percent); n.unityTextAlign = TextAnchor.MiddleCenter; b.Add(c.P.Name);
                c.Value = null; if (w.Value != null) { c.Value = Ui.Text("", 14); Tight(c.Value); c.Value.style.color = Theme.C(new Color(0.46f, 0.74f, 1f, 1f)); c.Value.style.marginTop = 2; b.Add(c.Value); Css.Apply(c.Value, true); }
                cards.Add(c); row.Add(b);
            }
            people.hierarchy.Add(row);
        }
        static void Shelf()
        {
            kits.style.position = Position.Relative; shelf = new VisualElement { name = "FMWindowsHonours", pickingMode = PickingMode.Ignore }; var s = shelf.style; s.position = Position.Absolute; s.top = 0; s.right = 0; s.bottom = 0; s.left = 0; s.overflow = Overflow.Hidden;
            var h = Ui.Text("우승 기록", 14); Tight(h); shelf.Add(h); Css.Apply(h, true); grid = new VisualElement { pickingMode = PickingMode.Ignore }; var g = grid.style; g.flexDirection = FlexDirection.Row; g.flexWrap = Wrap.Wrap; g.marginTop = 12; g.flexGrow = 1; g.alignContent = Align.FlexStart; shelf.Add(grid); shelf.style.visibility = Visibility.Hidden; kits.hierarchy.Add(shelf);
        }
        static void Cups(VisualElement at, float now)
        {
            if (shelf == null) return;
            // Beside the last kit, as far as there is room for at least two in a row.
            float right = 0f; var third = kits.Q("ThirdKitFrame", (string)null); var away = kits.Q("AwayKitFrame", (string)null); foreach (var k in new[] { away, third }) if (k != null && k.worldBound.width > 1f) right = Mathf.Max(right, k.worldBound.xMax); float from = right - kits.worldBound.xMin + 28f, room = kits.layout.width - from; bool fits = right > 0f && room > 200f && prizes.Count > 0;
            var v = fits ? Visibility.Visible : Visibility.Hidden; if (shelf.style.visibility.value != v) shelf.style.visibility = v; if (fits && Mathf.Abs(shelf.style.left.value.value - from) > 1f) shelf.style.left = from;
            if (list != null && list.Come)
            {
                foreach (var t in Asking.Items(list)) if (prizes.Count < 40) prizes.Add(new Prize { Count = Asking.Ask(at, t, "Winners.Count"), Name = Asking.Ask(at, t, "Competition.Name"), Id = Asking.Ask(at, t, "Competition.UniqueId"), Stage = Asking.Ask(at, t, "StageName") });
                Asking.Drop(list); list = null; since = now;
            }
            bool wait = false; foreach (var p in prizes) wait |= p.Count != null && !(p.Count.Come && p.Name.Come && p.Id.Come); if (wait && now - since < 2f) return;
            if (prizes.Count > 0 && prizes[0].Count != null)
            {
                var won = new List<Prize>(); foreach (var p in prizes) if (p.Count.N > 0f && Finder.Plain(p.Stage.Text ?? "") == "") won.Add(p); won.Sort((a, b) => b.Count.N.CompareTo(a.Count.N)); grid.Clear(); float high = kits.layout.height - 30f; int across = Mathf.Max(1, Mathf.FloorToInt(room / 104f)), down = Mathf.Max(1, Mathf.FloorToInt(high / 84f)); if (room < 150f) across = 5;
                for (int i = 0; i < won.Count && i < across * down; i++) Cup(won[i]);
                foreach (var p in prizes) { Asking.Drop(p.Count); Asking.Drop(p.Name); Asking.Drop(p.Id); Asking.Drop(p.Stage); p.Count = p.Name = p.Id = p.Stage = null; }
            }
        }
        static void Cup(Prize p)
        {
            var b = p.Box = new VisualElement { pickingMode = PickingMode.Ignore }; var s = b.style; s.width = 100; s.height = 82; s.marginRight = 4; s.alignItems = Align.Center; var top = new VisualElement { pickingMode = PickingMode.Ignore }; top.style.flexDirection = FlexDirection.Row; top.style.alignItems = Align.Center; b.Add(top);
            p.Pic = new SIImage { pickingMode = PickingMode.Ignore }; p.Pic.style.width = 48; p.Pic.style.height = 52; p.Pic.scaleMode = ScaleMode.ScaleToFit; top.Add(p.Pic); p.No = Ui.Text(p.Count.N.ToString("0"), 20); Tight(p.No); p.No.style.marginLeft = 4; p.No.style.color = Theme.C(new Color(1f, 0.80f, 0.30f, 1f)); top.Add(p.No); Css.Apply(p.No, true);
            p.Says = Person.Written(11f); p.Says.style.marginTop = 4; p.Says.style.maxWidth = 98; p.Says.style.unityTextAlign = TextAnchor.MiddleCenter; p.Says.SetText(p.Name.Text ?? ""); b.Add(p.Says); if (!float.IsNaN(p.Id.N)) p.Pic.SetImage("comp_" + (long)p.Id.N, null); grid.Add(b);
        }
        static void Drop(Prize p) { Asking.Drop(p.Count); Asking.Drop(p.Name); Asking.Drop(p.Id); Asking.Drop(p.Stage); try { p.Pic?.ClearImage(); p.Box?.RemoveFromHierarchy(); } catch { } }
        static void Undo()
        {
            foreach (var c in cards) { c.P.Clear(); Asking.Drop(c.N); } cards.Clear(); foreach (var p in prizes) Drop(p); prizes.Clear(); Asking.Drop(list); Asking.Drop(which); list = which = null;
            try { if (row != null && people != null) for (int i = 1; i < people.hierarchy.childCount; i++) people.hierarchy[i].style.display = StyleKeyword.Null; row?.RemoveFromHierarchy(); shelf?.RemoveFromHierarchy(); } catch { } people = kits = row = shelf = grid = null;
        }
        static void Tight(Label t) { var s = t.style; s.paddingTop = s.paddingBottom = s.paddingLeft = s.paddingRight = s.marginTop = s.marginBottom = s.marginLeft = s.marginRight = 0; }
    }
}
