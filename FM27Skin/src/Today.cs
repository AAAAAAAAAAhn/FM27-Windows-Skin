using System;
using System.Collections.Generic;
using SI.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The home page: below the last small card the things that ask for attention today, and on the card of the next opponent the two players to look out for.
    public static class Today
    {
        class Chip { public VisualElement Box; public Label Big, Small; }
        static readonly (string Name, string Path, uint Go)[] All = {
            ("다친 선수", "MainTeam.CurrentInjuryListCount", 1331635968u), ("부상 위험", "MainTeam.HighRiskInjuryListCount", 3979388416u), ("불만 선수", "MainTeam.HappinessIssuesPlayerCount", 3334350336u),
            ("추천 선수", "MainTeam.Manager.ScoutingCentreActions.ScoutingCentreCounts.RecommendedPlayerCount", 3638344704u), ("이적 마감", "MainTeam.Manager.TransferWindowData.TransferWindowDaysRemaining", 1361953024u), ("운영진", "MainTeam.TeamConfidence.BoardConfidenceOverallGrade", 2362315008u) };
        static readonly string[] Grades = { "F", "D-", "D", "D+", "C-", "C", "C+", "B-", "B", "B+", "A-", "A", "A+" }; public const float High = 80f; public static float Bottom { get; private set; }   // what the plugin's own home leaves free below its third column
        static readonly List<Chip> chips = new List<Chip>(); static readonly List<Asking.Q> asked = new List<Asking.Q>(), window = new List<Asking.Q>(); static VisualElement page, tile, box, watch, shape, foot; static Label form, boss, kick; static VisualElement side; static readonly Asking.Q[] more = new Asking.Q[3]; static readonly Person[] face = new Person[2]; static readonly Label[] worth = new Label[2]; static readonly Asking.Q[] value = new Asking.Q[2];
        static string look; static float next, since, foe; static Asking.Q who; static long rival = -1;

        public static void Tick(VisualElement root, bool todo, bool opponent)
        {
            var p = (todo || opponent) && root != null ? Look.Up(root, "PortalScreen") : null; Bottom = todo && p != null ? High + 14f : 0f; if (page != null && p != null) Press(); float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.2f;
            if (page != null && (p == null || p.Pointer != page.Pointer || page.panel == null || look != Theme.Seal)) Undo(); if (p == null) return; page = p; look = Theme.Seal;
            var card = p.Q("ClubTeamReport", (string)null); if (card == null || !UiFind.Visible(card)) { Shut(); Bare(); return; } var club = Asking.Source(card, "Club"); if (club == null) return;
            if (todo) List(card, club, now); else Shut(); if (opponent) Opponent(card, club, now); else Bare();
        }
        // ---- what to see to
        static void List(VisualElement card, TypedValue club, float now)
        {
            var grid = card.hierarchy.parent; if (box != null && (box.panel == null || box.hierarchy.parent.Pointer != grid.Pointer)) Shut();
            if (box == null) { Make(); grid.hierarchy.Add(box); since = 0f; }
            // Below the lowest card of its column, as wide as that.
            float low = 0f; for (int i = 0; i < grid.hierarchy.childCount; i++) { var e = grid.hierarchy[i]; if (e.Pointer != box.Pointer && e.layout.width > 40f && e.resolvedStyle.display != DisplayStyle.None && Mathf.Abs(e.layout.x - card.layout.x) < 4f) low = Mathf.Max(low, e.layout.yMax); }
            float full = page.worldBound.yMax - grid.worldBound.y, room = full - low - 26f; bool fits = room > 58f; var v = fits ? Visibility.Visible : Visibility.Hidden; if (box.style.visibility.value != v) box.style.visibility = v; float h = Mathf.Min(High, room);
            var s = box.style; if (fits && (Mathf.Abs(s.top.value.value - low - 14f) > 0.6f || Mathf.Abs(s.width.value.value - card.layout.width) > 0.6f || Mathf.Abs(s.height.value.value - h) > 0.6f || Mathf.Abs(s.left.value.value - card.layout.x) > 0.6f)) { s.left = card.layout.x; s.top = low + 14f; s.width = card.layout.width; s.height = h; }
            if (asked.Count > 0) { if (!Asking.All(asked) && now - since < 2.5f) return; for (int i = 0; i < All.Length; i++) Say(i, asked[i]); Asking.Drop(asked); return; }
            if (now - since < 20f && since > 0f) return; since = now; foreach (var a in All) asked.Add(Asking.Ask(card, club, a.Path));
        }
        static void Say(int i, Asking.Q q)
        {
            float n = q.N; string t = float.IsNaN(n) ? "–" : i == 5 ? Grades[Mathf.Clamp((int)n, 0, 12)] : i == 4 ? n > 0f ? n.ToString("0") + "일" : "닫힘" : n.ToString("0"); bool off = float.IsNaN(n) || i != 5 && n <= 0f;
            Color c = off ? new Color(0.62f, 0.68f, 0.78f) : i == 0 ? new Color(1f, 0.48f, 0.46f) : i == 1 ? new Color(1f, 0.70f, 0.32f) : i == 2 ? new Color(1f, 0.48f, 0.46f) : i == 3 ? new Color(0.46f, 0.74f, 1f) : i == 4 ? n <= 14f ? new Color(1f, 0.70f, 0.32f) : new Color(0.94f, 0.96f, 1f) : n >= 9f ? new Color(0.42f, 0.86f, 0.55f) : n >= 6f ? new Color(1f, 0.70f, 0.32f) : new Color(1f, 0.48f, 0.46f);
            var x = chips[i]; x.Big.text = t; x.Big.style.color = Ink(c); x.Box.style.opacity = off ? 0.55f : 1f;
        }
        static Color Ink(Color c) { if (!Theme.Light) return c; Theme.Hsl(c, out float h, out float s, out float l); return Theme.Rgb(h, s, Mathf.Min(l, s < 0.3f ? 0.30f : 0.36f)); }
        static void Make()
        {
            box = new VisualElement { name = "FMWindowsToday", pickingMode = PickingMode.Ignore }; var s = box.style; s.position = Position.Absolute; s.flexDirection = FlexDirection.Row; s.flexWrap = Wrap.Wrap; s.justifyContent = Justify.SpaceBetween; s.alignContent = Align.Stretch; chips.Clear();
            foreach (var a in All)
            {
                var b = new VisualElement { name = "FMWindowsTodayChip", pickingMode = PickingMode.Position }; var q = b.style; q.width = new Length(32.2f, LengthUnit.Percent); q.height = new Length(47f, LengthUnit.Percent); q.flexDirection = FlexDirection.Row; q.alignItems = Align.Center; q.justifyContent = Justify.SpaceBetween; Ui.Pad(b, 8, 0); Ui.Radius(b, 8); q.backgroundColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.10f)); Ui.Border(b, new Color(0.50f, 0.72f, 1f, 0.28f));
                var n = Ui.Text(a.Name, 12); Tight(n); n.style.color = Theme.C(new Color(0.72f, 0.80f, 0.90f, 1f)); b.Add(n); Css.Apply(n); var t = Ui.Text("…", 15); Tight(t); b.Add(t); Css.Apply(t, true); box.Add(b); chips.Add(new Chip { Box = b, Big = t, Small = n });
            }
        }
        static void Press()
        {
            var m = Mouse.current; if (box == null || m == null || !m.leftButton.wasPressedThisFrame || page.panel == null) return; var at = m.position.ReadValue(); var hit = page.panel.Pick(RuntimePanelUtils.ScreenToPanel(page.panel, new Vector2(at.x, Screen.height - at.y))); if (hit == null) return;
            for (int i = 0; i < chips.Count; i++) if (chips[i].Box.Pointer == hit.Pointer) { Go(i); return; }
        }
        public static void Go(int i) => Marks.Page(All[i].Go);
        static void Shut() { Asking.Drop(asked); if (box != null) box.RemoveFromHierarchy(); box = null; chips.Clear(); }

        // ---- the next opponent
        static void Opponent(VisualElement card, TypedValue club, float now)
        {
            var form0 = card.Q("IsForm", (string)null); VisualElement line = form0; while (line != null && !(line.hierarchy.childCount == 2 && line.ClassListContains("row-direction-normal") && line.ClassListContains("align-self-start"))) line = line.hierarchy.parent; if (line == null || !UiFind.Visible(line)) { if (watch != null && (watch.panel == null || !UiFind.Visible(card))) Bare(); if (watch == null) return; }
            if (watch != null && (watch.panel == null || tile == null || tile.Pointer != card.Pointer)) Bare();
            if (watch == null)
            {
                tile = card; foot = line; shape = line.hierarchy[1]; shape.style.display = DisplayStyle.None; line.style.width = new Length(100f, LengthUnit.Percent); watch = new VisualElement { name = "FMWindowsWatch", pickingMode = PickingMode.Ignore }; var s = watch.style; s.flexGrow = 1; s.flexShrink = 1; s.minWidth = 0; s.marginTop = -4;
                for (int i = 0; i < 2; i++)
                {
                    var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.style.height = 24; watch.Add(r); var f = face[i] = new Person(22f, 13f, 6f); r.Add(f.Frame); f.Name.style.marginLeft = 8; f.Name.style.flexGrow = 1; f.Name.style.flexShrink = 1; f.Name.style.minWidth = 0; r.Add(f.Name);
                    var w = worth[i] = Ui.Text("", 13); Tight(w); w.style.color = Ink(new Color(0.46f, 0.74f, 1f)); w.style.flexShrink = 0; w.style.marginLeft = 6; r.Add(w); Css.Apply(w, true);
                }
                line.hierarchy.Add(watch); line.hierarchy[0].style.marginRight = 14; line.hierarchy[0].style.flexGrow = 0; line.hierarchy[0].style.flexShrink = 0; line.hierarchy[0].style.minWidth = 64; rival = -1;
                var first = card.Q("HasTeamReport", (string)null)?.Q("Horizontal", (string)null);
                if (first != null)
                {
                    side = new VisualElement { name = "FMWindowsWatchSide", pickingMode = PickingMode.Ignore }; var d = side.style; d.position = Position.Absolute; d.right = 0; d.top = 0; d.bottom = 0; d.width = new Length(42f, LengthUnit.Percent); d.justifyContent = Justify.Center; first.hierarchy.Add(side);
                    foreach (bool top in new[] { true, false }) { var l = Ui.Text("", 12); Tight(l); l.style.unityTextAlign = TextAnchor.MiddleRight; l.style.height = 18; l.style.whiteSpace = WhiteSpace.NoWrap; l.style.overflow = Overflow.Hidden; l.style.textOverflow = TextOverflow.Ellipsis; l.style.color = Theme.C(new Color(0.72f, 0.80f, 0.90f, 1f)); side.Add(l); Css.Apply(l); if (top) kick = l; else boss = l; }
                } foe = 0f; var head = card.Q("HasTeamReport", (string)null)?.Q("title area frame", (string)null);
                if (head != null) { form = Ui.Text("", 12); Tight(form); var q = form.style; q.position = Position.Absolute; q.right = 34; q.top = 0; q.bottom = 0; q.unityTextAlign = TextAnchor.MiddleRight; q.color = Theme.C(new Color(0.72f, 0.80f, 0.90f, 1f)); head.hierarchy.Add(form); Css.Apply(form); }
            }
            if (form != null) { string t = ""; Ui.Each(shape, e => { var x = e.TryCast<TextElement>()?.text; if (!string.IsNullOrEmpty(x)) t = x; }); t = Finder.Plain(t); if (form.text != t) form.text = t; }
            if (who == null && now > foe) { foe = now + 3f; who = Asking.Ask(card, club, "MainTeam.NextMatchOpponent.UniqueId"); }
            if (who != null && who.Come) { long n = float.IsNaN(who.N) ? 0 : (long)who.N; Asking.Drop(who); who = null; if (n != rival) { rival = n; string[] ps = { "MainTeam.NextMatchOpponent.Manager.Name", "MainTeam.NextFixture.KickoffTime", "MainTeam.NextFixture.Weather.WeatherDescriptionString" }; for (int i = 0; i < 3; i++) { Asking.Drop(more[i]); more[i] = Asking.Ask(card, club, ps[i]); } for (int i = 0; i < 2; i++) { string at = "MainTeam.NextMatchOpponent." + (i == 0 ? "TopGoalscorerPlayer" : "HighestAverageRatingPlayer"); face[i].Clear(); face[i].From(card, club, at + ".Player"); Asking.Drop(value[i]); value[i] = Asking.Ask(card, club, at + ".StatValue"); worth[i].text = ""; } } }
            if (boss != null && more[0] != null && more[0].Come && more[1].Come && more[2].Come)
            {
                string b = Finder.Plain(more[0].Text ?? "").Trim(); lead = b; boss.text = ""; hour = (more[1].Text ?? "").Trim(); sky = (more[2].Text ?? "").Trim(); kick.text = ""; for (int i = 0; i < 3; i++) { Asking.Drop(more[i]); more[i] = null; }
            }
            if (side != null && hour != null) Room();
            for (int i = 0; i < 2; i++) { face[i].Tick(); if (value[i] != null && value[i].Come) { worth[i].text = float.IsNaN(value[i].N) ? "" : i == 0 ? value[i].N.ToString("0") + "골" : "평점 " + value[i].N.ToString("0.00"); Asking.Drop(value[i]); value[i] = null; } }
        }
        // The kick-off with the weather, and the manager below, stand where the game's own line leaves room: all, a shorter form, or nothing.
        static string hour, sky, lead;
        static void Room() { Place(kick, (hour + "  " + sky).Trim(), hour); string b = lead ?? "", last = b.Substring(b.LastIndexOf(' ') + 1); Place(boss, b == "" ? "" : "감독 " + b, "감독 " + last, last); }
        static void Place(Label into, params string[] says)
        {
            var at = side.hierarchy.parent; var k = into.worldBound; if (at == null || k.width < 10f) return; float taken = 0f; float Wide(TextElement t, string x) => t.MeasureTextSize(x, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
            void In(VisualElement e) { if (e.Pointer == side.Pointer || e.resolvedStyle.display == DisplayStyle.None) return; var t = e.TryCast<TextElement>(); if (t != null && !string.IsNullOrEmpty(t.text)) { var r = t.worldBound; if (r.yMin < k.yMax - 4f && r.yMax > k.yMin + 4f) taken = Mathf.Max(taken, Mathf.Min(r.xMax, r.xMin + Wide(t, t.text))); } for (int i = 0; i < e.hierarchy.childCount; i++) In(e.hierarchy[i]); }
            In(at); float free = side.worldBound.xMax - taken - 10f; string pick = ""; foreach (string s in says) if (Wide(into, s) <= free) { pick = s; break; } if (into.text != pick) into.text = pick;
        }
        static void Bare()
        {
            if (watch == null) return; for (int i = 0; i < 2; i++) { face[i]?.Clear(); Asking.Drop(value[i]); value[i] = null; } Asking.Drop(who); who = null; try { shape.style.display = StyleKeyword.Null; foot.style.width = StyleKeyword.Null; foot.hierarchy[0].style.marginRight = StyleKeyword.Null; foot.hierarchy[0].style.flexGrow = StyleKeyword.Null; foot.hierarchy[0].style.flexShrink = StyleKeyword.Null; foot.hierarchy[0].style.minWidth = StyleKeyword.Null; } catch { } watch.RemoveFromHierarchy(); form?.RemoveFromHierarchy(); side?.RemoveFromHierarchy(); side = null; boss = kick = null; for (int i = 0; i < 3; i++) { Asking.Drop(more[i]); more[i] = null; } hour = sky = lead = null; watch = shape = foot = tile = null; form = null;
        }
        static void Undo() { Shut(); Bare(); page = null; }
        static void Tight(Label t) { var s = t.style; s.paddingTop = s.paddingBottom = s.paddingLeft = s.paddingRight = s.marginTop = s.marginBottom = s.marginLeft = s.marginRight = 0; }
    }
}
