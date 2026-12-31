using System;
using System.Collections.Generic;
using System.Linq;
using SI.Bindable;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // While the days go by: the next match and the seven days to come. Everything is read beforehand on ordinary pages; while the game works nothing is asked of it,
    // other skins report that it can close then.
    public static class Flow
    {
        class Match { public System.DateTime Day; public string Time = "", Rival = "", Venue = "", Cup = ""; public long Club, Comp; public List<Asking.Q> Q; }
        static readonly string[] Paths = { "FixtureDate", "KickoffTime", "TeamOpponent.Name", "MatchVenueShort", "Competition.Name", "TeamOpponent.Club.UniqueId", "Competition.UniqueId", "HasResult" }; static readonly string[] Week = { "일", "월", "화", "수", "목", "금", "토" };
        static readonly List<Match> all = new List<Match>(); static readonly List<Match> open = new List<Match>(); static List<TypedValue> left; static Asking.Q day, list, team; static string of; static float since, next, pause; static System.DateTime? today; public static System.DateTime? Today => today ?? Roster.Today; static VisualElement card, host; static string look; static bool ready; static float test;

        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.15f)) return; if (!on || root == null) { Shut(); Drop(); return; }
            bool busy = Going(root);
            if (!busy && Time.realtimeSinceStartup < test) return; if (!busy) { Shut(); if (Look.Up(root, "TeamNewsPanel") == null) Read(); return; }
            Drop(); if (card != null && (card.panel == null || look != Theme.Seal || Now() is System.DateTime d && d != drawn || Over(shown))) Shut(); if (card == null) Draw(root);
        }
        // The layer of that name stays up over the whole screen for some time after the card in it is gone, so the card itself is asked.
        public static bool Going(VisualElement root)
        {
            var layer = Look.Up(root, "ProcessingCard"); if (layer == null || layer.panel == null || !UiFind.Visible(layer)) return false; if (layer.TryCast<SI.Bindable.Panel>() != null) return true;
            for (int i = 0; i < layer.hierarchy.childCount; i++) if (UiFind.Visible(layer.hierarchy.ElementAt(i))) return true; return false;
        }
        // ---- beforehand
        static void Read()
        {
            float now = Time.realtimeSinceStartup; if (now < pause) return; var bar = Roster.Bar; var game = Roster.Game; if (bar == null || game == null) return;
            if (day == null) { day = Asking.Ask(bar, game, "CurrentGameDate"); team = Asking.Ask(bar, game, "GameCurrentManager.Team"); return; } if (!day.Come || !team.Come || team.Raw == null) return;
            if (day.Text != of) { of = day.Text; today = Asking.Day(day); ready = false; all.Clear(); left = null; foreach (var m in open) Asking.Drop(m.Q); open.Clear(); Asking.Drop(list); list = Asking.Ask(team.Raw, "FixtureList", ("previousamount", TypedValue.Create(0)), ("futureamount", TypedValue.Create(9)), ("fixturepadding", TypedValue.Create(false)), ("yearindex", TypedValue.Create(0)), ("team", team.Raw)); since = now; return; }
            if (ready || list == null) { pause = now + 1f; return; } if (left == null) { if (!list.Come) { if (now - since > 6f) ready = true; return; } left = Asking.Items(list); if (left.Count > 9) left.RemoveRange(9, left.Count - 9); }
            for (int i = open.Count - 1; i >= 0; i--) { var m = open[i]; if (!Asking.All(m.Q) && now - since < 3f) continue; var d = Asking.Day(m.Q[0]); if (d != null && !Newgen.Yes(m.Q[7].Text)) { m.Day = d.Value; m.Time = m.Q[1].Text ?? ""; m.Rival = Plain(m.Q[2]); m.Venue = Plain(m.Q[3]); m.Cup = Plain(m.Q[4]); m.Club = Id(m.Q[5]); m.Comp = Id(m.Q[6]); all.Add(m); } Asking.Drop(m.Q); open.RemoveAt(i); }
            if (open.Count == 0) { if (left.Count == 0) { all.Sort((a, b) => a.Day.CompareTo(b.Day)); ready = true; Asking.Drop(list); list = null; return; } for (int i = 0; i < 3 && left.Count > 0; i++) { var m = new Match { Q = new List<Asking.Q>() }; foreach (string p in Paths) m.Q.Add(Asking.Ask(left[0], p, ("team", team.Raw))); left.RemoveAt(0); open.Add(m); } since = now; }
        }
        static string Plain(Asking.Q q) => Finder.Plain(q.Text ?? "").Trim(); static long Id(Asking.Q q) => double.TryParse(q.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) ? (long)d : 0;
        static void Drop() { Asking.Drop(day); Asking.Drop(list); Asking.Drop(team); day = list = team = null; foreach (var m in open) Asking.Drop(m.Q); if (open.Count > 0 || left != null && !ready) of = null; open.Clear(); }

        // ---- the card
        // The day the bar at the top shows; it is read off the screen, so nothing is asked of the game.
        static System.DateTime? Now()
        {
            var bar = Roster.Bar; if (bar == null) return null; if (clock == null || clock.panel == null || !date.IsMatch(clock.text ?? "")) { clock = null; Ui.Each(bar, e => { if (clock != null) return; var t = e.TryCast<TextElement>(); if (t != null && date.IsMatch(t.text ?? "") && UiFind.Visible(t)) clock = t; }); } if (clock == null) return null;
            var m = date.Match(clock.text); try { return new System.DateTime(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)); } catch { return null; }
        }
        // Played already today: the clock beside the date is past the kick-off. The list of the game still counts such a match for a while.
        static Match shown; static TextElement hour;
        static bool Over(Match m)
        {
            if (m == null || m.Day.Date != drawn.Date || !System.TimeSpan.TryParse(m.Time, out var kick)) return false; var bar = Roster.Bar; if (bar == null) return false; if (hour == null || hour.panel == null || !clockAt.IsMatch(hour.text ?? "")) { hour = null; Ui.Each(bar, e => { if (hour != null) return; var t = e.TryCast<TextElement>(); if (t != null && clockAt.IsMatch(t.text ?? "") && UiFind.Visible(t)) hour = t; }); }
            return hour != null && System.TimeSpan.TryParse(hour.text.Trim(), out var now) && now > kick;
        }
        static readonly System.Text.RegularExpressions.Regex clockAt = new System.Text.RegularExpressions.Regex(@"^\s*\d{1,2}:\d\d\s*$");
        static readonly System.Text.RegularExpressions.Regex date = new System.Text.RegularExpressions.Regex(@"(20\d\d)\D{1,3}(\d{1,2})\D{1,3}(\d{1,2})"); static TextElement clock; static System.DateTime drawn;
        static void Draw(VisualElement root)
        {
            drawn = Now() ?? today ?? default; var coming = all.Where(m => m.Day.Date >= drawn.Date && !Over(m)).ToList(); if (coming.Count == 0) return; shown = coming[0]; host = root; look = Theme.Seal; var first = coming[0]; var from = drawn == default ? first.Day : drawn; card = Box(false); card.name = "FMWindowsFlow"; var s = card.style; s.position = Position.Absolute; s.width = 760; s.left = new Length(50f, LengthUnit.Percent); s.bottom = 150; s.translate = new StyleTranslate(new Translate(-380f, 0f)); Ui.Pad(card, 22, 18); Ui.Radius(card, 14); Ui.Border(card, Theme.Line); s.backgroundColor = Theme.C(new Color(0.06f, 0.09f, 0.16f, 0.94f)); root.Add(card);
            var top = Box(true); top.style.alignItems = Align.Center; card.Add(top); top.Add(Logo(first.Club, 64f)); var w = Box(false); w.style.marginLeft = 16; w.style.flexGrow = 1; top.Add(w); int n = Mathf.Max(0, (first.Day.Date - from.Date).Days);
            Word(w, "다음 경기", 13, Soft, false); Word(w, first.Rival + (first.Venue == "" ? "" : " (" + first.Venue + ")"), 24, Theme.C(Color.white), true); Word(w, first.Cup, 13.5f, Soft, false);
            var r = Box(false); r.style.alignItems = Align.FlexEnd; r.style.flexShrink = 0; top.Add(r); Word(r, n == 0 ? "오늘" : n + "일 뒤", 24, Theme.Accent, true); Word(r, first.Day.Month + "월 " + first.Day.Day + "일 " + first.Time, 13.5f, Soft, false);
            var line = Box(true); line.style.marginTop = 16; line.style.justifyContent = Justify.SpaceBetween; card.Add(line);
            for (int i = 0; i < 7; i++)
            {
                var d = from.Date.AddDays(i); var m = coming.Find(x => x.Day.Date == d); var c = Box(false); var q = c.style; q.width = 97; q.height = 92; q.alignItems = Align.Center; Ui.Pad(c, 4, 7); Ui.Radius(c, 9); Ui.Border(c, m != null ? Theme.Accent : Theme.Line); q.backgroundColor = Theme.C(m != null ? new Color(0.16f, 0.36f, 0.66f, 0.45f) : new Color(0.5f, 0.72f, 1f, 0.07f)); line.Add(c);
                Word(c, Week[(int)d.DayOfWeek] + " " + d.Day, 12.5f, i == 0 ? Theme.C(Color.white) : Soft, i == 0); if (m == null) continue; var l = Logo(m.Club, 30f); l.style.marginTop = 5; c.Add(l); var t = Word(c, m.Rival, 11.5f, Theme.C(Color.white), true); t.style.marginTop = 4; t.style.maxWidth = 90; t.style.overflow = Overflow.Hidden; t.style.textOverflow = TextOverflow.Ellipsis;
            }
        }
        static Color Soft => Theme.C(new Color(0.68f, 0.76f, 0.87f, 1f));
        static VisualElement Box(bool row) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) e.style.flexDirection = FlexDirection.Row; return e; }
        static Label Word(VisualElement into, string t, float size, Color c, bool bold) { var l = Ui.Text(t, size); l.style.color = c; l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0; l.style.whiteSpace = WhiteSpace.NoWrap; into.Add(l); Css.Apply(l, bold); return l; }
        static VisualElement Logo(long club, float size) { var i = new SIImage { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit }; i.style.width = size; i.style.height = size; i.style.flexShrink = 0; if (club > 0) i.SetImage("club_" + club, null); return i; }
        static void Shut() { if (card == null) return; card.RemoveFromHierarchy(); card = host = null; }
        public static string Dump() { var b = new System.Text.StringBuilder("ready=" + ready + " today=" + today + " list=" + (list?.Come) + " left=" + left?.Count + " shown=" + (card != null) + "\n"); foreach (var m in all) b.AppendLine(m.Day.ToString("yyyy-MM-dd") + " | " + m.Time + " | " + m.Rival + " | " + m.Venue + " | " + m.Cup + " | " + m.Club); return b.ToString(); }
        public static void Show(VisualElement root) { if (card != null) Shut(); else { Draw(root); test = Time.realtimeSinceStartup + 8f; } }
    }
}
