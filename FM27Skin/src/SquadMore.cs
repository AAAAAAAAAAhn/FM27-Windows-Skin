using System;
using System.Collections.Generic;
using System.Linq;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The further pages of the window with the own team: playing time agreed and real, who is out on loan, the last matches, where the club finished, and the seasons of the manager.
    public static partial class SquadBoard
    {
        class Sheet { public string Key, Name; public Action Draw; public Fetch List; public Func<TypedValue> From; public Fetch[] Also = new Fetch[0]; public bool Ready => (List == null || List.Ready) && Also.All(f => f.Ready); }
        static (string, TypedValue)[] With() => new[] { ("human", Roster.Me), ("team", Roster.Team), ("club", Roster.Club) };
        // All matches of the season, and what every player did in it.
        static readonly Fetch games = new Fetch("FixtureList", new[] { "HasResult", "HomeTeam.UniqueId", "HomeScore", "AwayScore", "Competition.IsFriendly", "Attendance", "HomeTeam.Name", "AwayTeam.Name", "HomeExpectedGoals", "AwayExpectedGoals" }, 100, () => With().Concat(new[] { ("previousamount", TypedValue.Create(100)), ("futureamount", TypedValue.Create(0)), ("fixturepadding", TypedValue.Create(false)), ("yearindex", TypedValue.Create(0)) }).ToArray());
        static readonly Fetch marks = new Fetch("Players", new[] { "UniqueId", "PlayerOfTheMatchAwards", "CleanSheets", "ExpectedGoals", "DribblesMade", "PassCompletionPercentage", "YellowCards", "RedCards", "Conceded", "SubAppearances" }.Select(x => x == "UniqueId" ? x : "SeasonStatsCombinedRow." + x).ToArray(), 80, With);
        static readonly List<Sheet> more = new List<Sheet> {
            new Sheet { Key = "Minutes", Name = "출전 시간", Draw = Minutes },
            new Sheet { Key = "Loans", Name = "임대", Draw = Loans, From = () => Roster.Club, List = new Fetch("PlayersOutOnLoan", new[] { "Name", "UniqueId", "Regenerated", "LoanClub.Name", "LoanReport.LoanAppearances", "LoanReport.LoanGoals", "LoanReport.LoanAssists", "LoanReport.LoanAverageRating", "LoanContract.EndDate", "Age", "LoanReport.ActualPlayingTime" }, 60, With) },
            new Sheet { Key = "Results", Name = "지난 경기", Draw = Results, From = () => Roster.Team, List = new Fetch("FixtureList", new[] { "FixtureDate", "HomeTeam.Name", "AwayTeam.Name", "HomeScore", "AwayScore", "HomeExpectedGoals", "AwayExpectedGoals", "Attendance", "Competition.Name", "HomeEventInfos", "AwayEventInfos", "HomeTeam.UniqueId", "HasResult" }, 12, () => With().Concat(new[] { ("previousamount", TypedValue.Create(12)), ("futureamount", TypedValue.Create(0)), ("fixturepadding", TypedValue.Create(false)), ("yearindex", TypedValue.Create(0)) }).ToArray()) },
            new Sheet { Key = "Past", Name = "구단 순위", Draw = Past, From = () => Roster.Club, List = new Fetch("LeagueHistory", new[] { "Year", "LeaguePosition" }, 25, () => With().Concat(new[] { ("ComparisonClub", Roster.Club) }).ToArray(), true) },
            new Sheet { Key = "Career", Name = "내 시즌", Draw = Career, From = () => Roster.Me, List = new Fetch("JobHistory", new[] { "ManagerHistoryYear", "ManagerHistoryTeam.Name", "ManagerHistoryLeague.Name", "ManagerHistoryPosition", "ManagerHistoryTrophies", "ManagerHistoryAwards" }, 40, With), Also = new[] { games, marks } } };
        static readonly List<(Fetch.Row R, bool Home, Asking.Q Name, Asking.Q Time, Asking.Q Kind)> scorers = new List<(Fetch.Row, bool, Asking.Q, Asking.Q, Asking.Q)>(); static bool asked, whole; static readonly List<Person> faces = new List<Person>(); static Asking.Q place; static int seen;
        static List<Sheet> Sheets => more.Where(s => Core.Has(s.Key)).ToList(); static Sheet Now => at < Pages.Length || at - Pages.Length >= Sheets.Count ? null : Sheets[at - Pages.Length];

        // True when the page has to be drawn anew.
        static bool Going()
        {
            foreach (var f in faces) f.Tick(); var s = Now; if (s == null || !Roster.Ready) return false; if (s.Key == "Career") place ??= Asking.Ask(Roster.Team, "LeaguePositionString"); if (s.List == null) return false; bool was = Whole(s); if (!was && Roster.Me != null && Roster.Team != null && Roster.Club != null) { s.List.Tick(s.From()); foreach (var f in s.Also) f.Tick(Roster.Team); if (s.List.Ready && s.Key == "Results") Scorers(s.List); } return !whole && Whole(s);
        }
        static bool Whole(Sheet s) => s.List == null || s.Ready && (s.Key != "Results" || asked && (scorers.TrueForAll(x => x.Name.Come && x.Time.Come) || Time.realtimeSinceStartup > late)); static float late;
        static void Scorers(Fetch l)
        {
            if (asked) return; asked = true; late = Time.realtimeSinceStartup + 3f; foreach (var r in l.Rows) for (int k = 0; k < 2; k++) foreach (var v in Asking.Items(r.Q[9 + k])) scorers.Add((r, k == 0, Asking.Ask(v, "Player.Name"), Asking.Ask(v, "TimeString"), Asking.Ask(v, "EventType")));
        }
        static void Forget() { foreach (var s in more) { s.List?.Clear(); foreach (var f in s.Also) f.Clear(); } foreach (var x in scorers) { Asking.Drop(x.Name); Asking.Drop(x.Time); Asking.Drop(x.Kind); } scorers.Clear(); asked = false; Faceless(); Asking.Drop(place); place = null; }
        static void Faceless() { foreach (var f in faces) f.Clear(); faces.Clear(); }

        // ---- the shapes they share
        static Color Bad => Theme.Light ? new Color(0.72f, 0.16f, 0.16f) : new Color(1f, 0.52f, 0.50f); static Color Good => Theme.Light ? new Color(0.05f, 0.45f, 0.22f) : new Color(0.35f, 0.85f, 0.55f);
        static VisualElement Roll(VisualElement into) { roll = new Scrolled(into, from); return roll.Inner; }
        static VisualElement Line(VisualElement into, int i, float high) { var r = Box(true); r.style.minHeight = high; r.style.flexShrink = 0; r.style.borderBottomWidth = 1; r.style.borderBottomColor = Theme.Line; if (i % 2 == 1) r.style.backgroundColor = Plate; into.Add(r); return r; }
        static VisualElement Slot(VisualElement row, float part, bool right = false) { var c = Box(true); c.style.flexGrow = part; c.style.flexBasis = 0; c.style.overflow = Overflow.Hidden; c.style.paddingLeft = c.style.paddingRight = 8; if (right) c.style.justifyContent = Justify.FlexEnd; row.Add(c); return c; }
        static void Heads(params (string T, float Part, bool Right)[] h) { var r = Box(true); r.style.height = 30; r.style.flexShrink = 0; r.style.borderBottomWidth = 1; r.style.borderBottomColor = Theme.Line; r.style.paddingRight = 16; page.Add(r); foreach (var x in h) Say(Slot(r, x.Part, x.Right), x.T, 12.5f, Soft); }
        static Label Cut(VisualElement into, string t, float size, Color c, bool bold = false) { var l = Say(into, t, size, c, bold); l.style.flexShrink = 1; l.style.overflow = Overflow.Hidden; l.style.textOverflow = TextOverflow.Ellipsis; l.style.whiteSpace = WhiteSpace.NoWrap; return l; }
        static void Man(VisualElement cell, TypedValue who, string raw, string name, float size = 30f)
        {
            var p = new Person(size, 13f, 7f); p.From(Roster.Bar, who); faces.Add(p); p.Frame.style.marginRight = 9; cell.Add(p.Frame); Link(Cut(cell, name, 13.5f, Ink), raw, cell);
        }
        // A name that leads to its page, as everywhere in the game. It takes the colour of a link under the pointer.
        static readonly List<(Label L, VisualElement At, Color Was)> links = new List<(Label, VisualElement, Color)>(); static int lit = -1;
        static Label Link(Label l, string raw, VisualElement at = null) { if (string.IsNullOrEmpty(raw)) return l; at ??= l; at.pickingMode = PickingMode.Position; hits.Add((at, () => Finder.Open(raw, () => { }))); links.Add((l, at, l.style.color.value)); return l; }
        static void Links(Vector2 p, bool mine) { int k = mine ? links.FindIndex(x => x.At.panel != null && x.At.worldBound.Contains(p) && Scrolled.Seen(x.At, p)) : -1; if (k == lit) return; if (lit >= 0 && lit < links.Count) links[lit].L.style.color = links[lit].Was; lit = k; if (k >= 0) links[k].L.style.color = Theme.Light ? Attr.Deep(Theme.Accent) : new Color(0.55f, 0.78f, 1f); }
        static bool Wait(string what) { var s = Now; if (Whole(s)) return false; Say(page, what + " 읽는 중입니다.", 15, Soft); return true; }

        // ---- playing time: the game knows steps, not shares. The first goalkeeper stands as high as a key player.
        static float Step(string word, float n) => word.Contains("주전 골키퍼") ? 23f : n;
        static void Minutes()
        {
            var men = Roster.Men.Where(m => m.Id > 0 && !m.Out && m.AgreedN > 0f && m.RealN > 0f).ToList(); if (men.Count == 0) { Say(page, "약속한 출전 시간이 있는 선수가 없습니다.", 14, Soft); return; }
            Say(page, "세로선이 약속한 단계이고 막대가 실제로 뛰고 있는 단계입니다. 약속보다 적게 뛰는 선수가 위에 나옵니다. 이름을 누르면 그 선수의 화면이 열립니다.", 13, Soft).style.marginBottom = 8; Heads(("선수", 2.6f, false), ("약속", 1.5f, false), ("실제", 1.5f, false), ("", 2.6f, false), ("차이", 1.3f, true));
            float lo = men.Min(m => Mathf.Min(Step(m.Agreed, m.AgreedN), Step(m.Real, m.RealN))) - 1f, hi = men.Max(m => Mathf.Max(Step(m.Agreed, m.AgreedN), Step(m.Real, m.RealN))); var v = Roll(page); int i = 0;
            foreach (var x in men.Select(m => (M: m, A: Step(m.Agreed, m.AgreedN), R: Step(m.Real, m.RealN))).OrderBy(x => x.R - x.A).ThenByDescending(x => x.A))
            {
                var r = Line(v, i++, 42); Man(Slot(r, 2.6f), x.M.Who, x.M.Raw, x.M.Name); Cut(Slot(r, 1.5f), x.M.Agreed, 13, Ink); Cut(Slot(r, 1.5f), x.M.Real, 13, Ink); var c = Slot(r, 2.6f); var bar = Box(); bar.style.flexGrow = 1; bar.style.height = 8; Ui.Radius(bar, 4); bar.style.backgroundColor = Theme.C(new Color(0.5f, 0.72f, 1f, 0.16f)); c.Add(bar);
                float P(float n) => Mathf.Clamp01((n - lo) / Mathf.Max(1f, hi - lo)) * 100f; var f = Box(); f.style.position = Position.Absolute; f.style.left = f.style.top = f.style.bottom = 0; f.style.width = new Length(P(x.R), LengthUnit.Percent); Ui.Radius(f, 4); f.style.backgroundColor = Theme.Accent; bar.Add(f); var mark = Box(); mark.style.position = Position.Absolute; mark.style.top = -4; mark.style.bottom = -4; mark.style.width = 3; mark.style.marginLeft = -3; mark.style.left = new Length(P(x.A), LengthUnit.Percent); mark.style.backgroundColor = Ink; bar.Add(mark);
                float d = x.R - x.A; Say(Slot(r, 1.3f, true), d <= -5f ? "많이 부족" : d <= -2f ? "부족" : d <= -1f ? "조금 부족" : d >= 1f ? "약속보다 많음" : "지켜짐", 13, d <= -1f ? Bad : d >= 1f ? Good : Soft, d <= -1f);
            }
        }
        // ---- on loan
        static void Loans()
        {
            if (Wait("임대 보낸 선수를")) return; var l = Now.List.Rows.Where(r => r[0] != "").OrderByDescending(r => r.N(7)).ToList(); if (l.Count == 0) { Say(page, "임대 보낸 선수가 없습니다.", 14, Soft); return; }
            Say(page, l.Count + "명이 나가 있습니다. 거의 뛰지 못하는 선수는 경기 수가 빨갛게 나옵니다. 선수나 구단 이름을 누르면 그 화면이 열립니다.", 13, Soft).style.marginBottom = 8; Heads(("선수", 2.6f, false), ("나이", 0.7f, true), ("임대 간 구단", 2.2f, false), ("경기", 0.8f, true), ("골", 0.7f, true), ("도움", 0.7f, true), ("평점", 0.9f, true), ("출전 상황", 1.6f, false), ("돌아오는 날", 1.6f, true));
            var v = Roll(page); float typical = l.Max(r => r.N(4)); int i = 0; foreach (var r in l)
            {
                var row = Line(v, i++, 42); Man(Slot(row, 2.6f), r.Of, r.Raw(0), r[0]); Say(Slot(row, 0.7f, true), r[9], 13, Soft); Link(Cut(Slot(row, 2.2f), r[3], 13, Ink), r.Raw(3)); bool few = r.N(4) < typical * 0.2f; Say(Slot(row, 0.8f, true), r.N(4).ToString("0"), 13.5f, few ? Bad : Ink, few); Say(Slot(row, 0.7f, true), r.N(5).ToString("0"), 13, Ink); Say(Slot(row, 0.7f, true), r.N(6).ToString("0"), 13, Ink); Say(Slot(row, 0.9f, true), r.N(7) > 0f ? r.N(7).ToString("0.00") : "-", 13.5f, Ink, true); Cut(Slot(row, 1.6f), r[10], 13, Soft); var d = Asking.Day(r.Q[8]); Say(Slot(row, 1.6f, true), d == null ? "-" : d.Value.ToString("yyyy-MM-dd"), 13, Soft);
            }
        }
        // ---- the last matches
        static void Results()
        {
            if (Wait("지난 경기를")) return; var l = Now.List.Rows.Where(r => r[12] == "True").Reverse().ToList(); if (l.Count == 0) { Say(page, "이번 시즌에 치른 경기가 아직 없습니다.", 14, Soft); return; }
            Heads(("날짜", 1.1f, false), ("상대", 2.2f, false), ("결과", 1.2f, false), ("득점자", 4.6f, false), ("기대 득점", 1.4f, true), ("관중", 1.1f, true)); var v = Roll(page); int i = 0; foreach (var r in l)
            {
                bool home = r[11] == Roster.TeamId; float us = r.N(home ? 3 : 4), them = r.N(home ? 4 : 3); var row = Line(v, i++, 52); var d = Asking.Day(r.Q[0]); Say(Slot(row, 1.1f), d == null ? "" : d.Value.Month + "월 " + d.Value.Day + "일", 13, Soft);
                var a = Slot(row, 2.2f); var two = Box(); two.style.flexShrink = 1; a.Add(two); two.style.alignItems = Align.FlexStart; var rival = Box(true); two.Add(rival); Link(Cut(rival, r[home ? 2 : 1], 13.5f, Ink, true), r.Raw(home ? 2 : 1)); Say(rival, home ? "홈" : "원정", 12, Soft).style.marginLeft = 6; Link(Cut(two, r[8], 12, Soft), r.Raw(8)); Say(Slot(row, 1.2f), us + " - " + them, 15, us > them ? Good : us < them ? Bad : Ink, true);
                var col = Box(); col.style.flexShrink = 1; Slot(row, 4.6f).Add(col); int wrote = 0; void Who(bool h, string first, float size, Color c)
                {
                    var l = scorers.Where(x => x.R == r && x.Home == h && x.Name.Come && (x.Kind.Text == "0" || x.Kind.Text == "1")).GroupBy(x => x.Name.Text ?? "").ToList(); if (l.Count == 0) return; wrote++; var o = Box(true); col.Add(o); if (first != "") Say(o, first, size, Soft).style.marginRight = 5;
                    foreach (var g in l) { Link(Say(o, Finder.Plain(g.Key), size, c), g.Key); var t = Say(o, string.Join(", ", g.Select(x => Minute(Finder.Plain(x.Time.Text ?? "")))), size, Soft); t.style.marginLeft = 4; t.style.marginRight = 11; }
                }
                Who(home, "", 13, Ink); Who(!home, "상대", 12, Soft); if (wrote == 0) Say(col, "-", 13, Soft);
                Say(Slot(row, 1.4f, true), r.N(home ? 5 : 6).ToString("0.00") + " - " + r.N(home ? 6 : 5).ToString("0.00"), 13, Ink); Say(Slot(row, 1.1f, true), r.N(7) > 0f ? r.N(7).ToString("#,0") : "-", 13, Soft);
            }
        }
        // The game puts "own goal" or "penalty" before the minute; here it stands behind it, in brackets.
        static string Minute(string t) => string.Join(", ", t.Split(',').Select(x => { var m = System.Text.RegularExpressions.Regex.Match(x.Trim(), @"^(\D+?)\s*(\d.*)$"); return m.Success ? m.Groups[2].Value + " (" + m.Groups[1].Value.Trim() + ")" : x.Trim(); }));
        // ---- where the club finished
        static void Past()
        {
            if (Wait("구단의 지난 순위를")) return; var l = Now.List.Rows.Where(r => r.N(1) > 0f).Select(r => (Y: Year(r[0]), P: (int)r.N(1))).ToList(); if (l.Count < 2) { Say(page, "이 구단의 지난 순위가 게임에 없습니다.", 14, Soft); return; }
            Say(page, "리그가 끝났을 때의 순위입니다. 위로 갈수록 높고, 연도는 시즌이 끝난 해입니다.", 13, Soft).style.marginBottom = 14; int low = Mathf.Max(5, l.Max(x => x.P)) + 1; var plot = Box(); plot.style.flexGrow = 1; plot.style.marginLeft = 48; plot.style.marginRight = 24; plot.style.marginTop = 22; plot.style.marginBottom = 34; page.Add(plot); float X(int i) => l.Count == 1 ? 50f : i * 100f / (l.Count - 1); float Y(float p) => (p - 1f) / (low - 1f) * 100f;
            foreach (int p in new[] { 1, 5, 10, 15, 20 }.Where(p => p <= low)) { var g = Box(); g.style.position = Position.Absolute; g.style.left = g.style.right = 0; g.style.height = 1; g.style.top = new Length(Y(p), LengthUnit.Percent); g.style.backgroundColor = Theme.Line; plot.Add(g); var t = Say(plot, p + "위", 12, Soft); t.style.position = Position.Absolute; t.style.left = -44; t.style.top = new Length(Y(p), LengthUnit.Percent); t.style.marginTop = -8; }
            plot.generateVisualContent = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Il2CppSystem.Action<MeshGenerationContext>>(new Action<MeshGenerationContext>(c => { try { var r = plot.contentRect; var d = c.painter2D; d.lineWidth = 2f; d.strokeColor = Theme.Accent; d.lineJoin = LineJoin.Round; d.BeginPath(); for (int i = 0; i < l.Count; i++) { var q = new Vector2(X(i) / 100f * r.width, Y(l[i].P) / 100f * r.height); if (i == 0) d.MoveTo(q); else d.LineTo(q); } d.Stroke(); } catch { } }));
            int every = l.Count > 16 ? 2 : 1; for (int i = 0; i < l.Count; i++)
            {
                var d = Box(); d.style.position = Position.Absolute; d.style.width = d.style.height = 10; d.style.marginLeft = d.style.marginTop = -5; d.style.left = new Length(X(i), LengthUnit.Percent); d.style.top = new Length(Y(l[i].P), LengthUnit.Percent); Ui.Radius(d, 5); d.style.backgroundColor = Theme.Accent; plot.Add(d);
                bool under = l[i].P > 1 && (i == 0 || l[i - 1].P < l[i].P) && (i == l.Count - 1 || l[i + 1].P < l[i].P);  // in a dip the line runs above the dot
                void Tag(string t, float top, bool percent, Color c, bool bold) { var e = Say(plot, t, 12, c, bold); e.style.position = Position.Absolute; e.style.width = 64; e.style.marginLeft = -32; e.style.unityTextAlign = TextAnchor.MiddleCenter; e.style.left = new Length(X(i), LengthUnit.Percent); if (percent) { e.style.top = new Length(top, LengthUnit.Percent); e.style.marginTop = under ? 8 : -24; } else e.style.bottom = top; }
                Tag(l[i].P == 1 ? "우승" : l[i].P.ToString(), Y(l[i].P), true, l[i].P == 1 ? Ink : Soft, l[i].P == 1); if ((l.Count - 1 - i) % every == 0) Tag(l[i].Y, -26, false, Soft, false);
            }
        }
        static string Year(string t) { var m = System.Text.RegularExpressions.Regex.Match(t, @"\d{4}(/\d\d)?"); return m.Success ? m.Value.Length > 4 ? m.Value.Substring(2) : m.Value : t; }
        // ---- the seasons of the manager
        static int pretend;  // for looking at more seasons than there are (squad +5)
        class Done { public Roster.Man M; public float Best, Clean, Hoped, Runs, Pass, Yellow, Red, Let, Late; }
        static int sort = 1; static bool upward; static readonly (string Head, string Word, Func<Done, float> By, string How)[] Columns = { ("이름", "", null, ""), ("골", "골", d => d.M.Goals, "0"), ("도움", "개", d => d.M.Assists, "0"), ("경기", "경기", d => d.M.Games, "0"), ("평점", "", d => d.M.Rating, "0.00"), ("최우수", "번", d => d.Best, "0"), ("기대 득점", "", d => d.Hoped, "0.0"), ("드리블", "번", d => d.Runs, "0"), ("패스 성공", "%", d => d.Pass, "0"), ("무실점", "경기", d => d.Clean, "0"), ("경고", "장", d => d.Yellow, "0"), ("퇴장", "장", d => d.Red, "0") };
        static void Career()
        {
            if (Wait("시즌 기록을")) return; var l = Now.List.Rows.Where(r => r[1] != "").OrderByDescending(r => r[0]).ToList(); for (int i = 0; i < pretend && l.Count > 0; i++) l.Add(l[0]); var v = Roll(page); if (l.Count == 0) { Say(v, "아직 남은 기록이 없습니다.", 14, Soft); return; }
            var team = Roster.Men.Where(m => m.Id > 0 && !m.Out).Select(m => { var r = marks.Rows.Find(x => x[0] == m.Text[0]?.Trim()); return new Done { M = m, Best = r?.N(1) ?? 0f, Clean = r?.N(2) ?? 0f, Hoped = r?.N(3) ?? 0f, Runs = r?.N(4) ?? 0f, Pass = r?.N(5) ?? 0f, Yellow = r?.N(6) ?? 0f, Red = r?.N(7) ?? 0f, Let = r?.N(8) ?? 0f, Late = r?.N(9) ?? 0f }; }).ToList(); float some = team.Count == 0 ? 0f : team.Max(d => d.M.Games) * 0.25f;
            var top = Box(true); top.style.alignItems = Align.FlexStart; top.style.flexShrink = 0; v.Add(top); Season(top, l[0], true); var right = Box(); right.style.flexGrow = 1; right.style.flexShrink = 1; right.style.flexBasis = 0; top.Add(right); Record(right);
            var g = Box(true); g.style.flexWrap = Wrap.Wrap; g.style.alignItems = Align.Stretch; g.style.marginRight = -10; right.Add(g);
            void Lead(string title, Func<Done, float> by, Func<float, string> says, bool enough = false) { var o = team.Where(d => by(d) > 0f && (!enough || d.M.Games >= some)).OrderByDescending(by).ThenByDescending(d => d.M.Rating).Take(3).ToList(); if (o.Count > 0) Best(g, title, o.Select(d => (d.M, says(by(d)))).ToList()); }
            Lead("최다 득점", d => d.M.Goals, n => n + "골"); Lead("최다 도움", d => d.M.Assists, n => n + "개"); Lead("공격 포인트", d => d.M.Goals + d.M.Assists, n => n + "개"); Lead("최고 평점", d => d.M.Rating, n => n.ToString("0.00"), true); Lead("경기 최우수 선수", d => d.Best, n => n + "번"); Lead("최다 출전", d => d.M.Games, n => n + "경기"); Lead("무실점 경기", d => d.Clean, n => n + "경기"); Lead("기대보다 많은 득점", d => d.M.Goals - d.Hoped, n => "+" + n.ToString("0.0")); Lead("드리블 성공", d => d.Runs, n => n + "번"); Lead("패스 성공률", d => d.Pass, n => n.ToString("0") + "%", true); Lead("최다 경고", d => d.Yellow, n => n + "장"); Lead("퇴장", d => d.Red, n => n + "장");
            Title(v, "선수별 기록", "머리글을 누르면 그 기록으로 줄을 세웁니다."); Table(v, team);
            if (l.Count > 1) { Title(v, "지난 시즌", ""); var past = Box(true); past.style.flexWrap = Wrap.Wrap; past.style.alignItems = Align.FlexStart; v.Add(past); foreach (var r in l.Skip(1)) Season(past, r, false); }
        }
        static void Title(VisualElement into, string t, string note) { var r = Box(true); r.style.marginTop = 18; r.style.marginBottom = 8; r.style.flexShrink = 0; into.Add(r); Say(r, t, 15, Ink, true); if (note != "") Say(r, note, 12.5f, Soft).style.marginLeft = 12; }
        static void Season(VisualElement into, Fetch.Row r, bool now)
        {
            var c = Box(); c.style.width = 232; c.style.flexShrink = 0; c.style.marginRight = 14; c.style.marginBottom = 14; Ui.Pad(c, 18, 16); Ui.Radius(c, 10); Ui.Border(c, Theme.Line); c.style.backgroundColor = Plate; into.Add(c); c.style.alignItems = Align.Stretch; Say(c, r[0], 16, Ink, true); var a = Box(); a.style.alignItems = Align.FlexStart; c.Add(a); Link(Cut(a, r[1], 13.5f, Ink), r.Raw(1)).style.marginTop = 6; Link(Cut(a, r[2], 12.5f, Soft), r.Raw(2)).style.marginTop = 2;
            bool open = now && !r[3].Any(char.IsDigit); string p = open ? place != null && place.Come ? Finder.Plain(place.Text ?? "") : "" : r[3]; Say(c, p == "" ? "-" : p.Any(char.IsLetter) ? p : p + "위", 30, Ink, true).style.marginTop = 8; if (open) Say(c, "지금 순위", 12, Soft); Pair(c, "우승", "", r.N(4).ToString("0") + "번", null); Pair(c, "개인상", "", r.N(5).ToString("0") + "개", null);
        }
        // The season of the team in figures, from its matches without the friendlies.
        static void Record(VisualElement into)
        {
            var l = games.Rows.Where(r => r[0] == "True" && r[4] != "True").Select(r => { bool home = r[1] == Roster.TeamId; return (Us: r.N(home ? 2 : 3), Them: r.N(home ? 3 : 2), Home: home, Crowd: r.N(5), Rival: r[home ? 7 : 6], Raw: r.Raw(home ? 7 : 6), Hoped: r.N(home ? 8 : 9), Feared: r.N(home ? 9 : 8)); }).ToList(); if (l.Count == 0) return;
            int won = l.Count(x => x.Us > x.Them), even = l.Count(x => x.Us == x.Them), run = 0, most = 0; foreach (var x in l) { run = x.Us > x.Them ? run + 1 : 0; most = Mathf.Max(most, run); } var big = l.OrderByDescending(x => x.Us - x.Them).ThenByDescending(x => x.Us).First(); var at = l.Where(x => x.Home && x.Crowd > 0f).ToList();
            var w = Box(true); w.style.flexWrap = Wrap.Wrap; w.style.alignItems = Align.Stretch; w.style.marginRight = -10; w.style.marginBottom = 4; into.Add(w);
            Label Tile(string title, string value, string note) { var o = Box(); o.style.width = Length.Percent(25f); o.style.paddingRight = 10; o.style.paddingBottom = 10; w.Add(o); var c = Box(); c.style.flexGrow = 1; Ui.Pad(c, 14, 11); Ui.Radius(c, 10); Ui.Border(c, Theme.Line); c.style.backgroundColor = Plate; c.style.alignItems = Align.FlexStart; o.Add(c); Say(c, title, 12.5f, Soft); Say(c, value, 19, Ink, true).style.marginTop = 4; var n = Cut(c, note, 12, Soft); n.style.marginTop = 2; return n; }
            Tile("전적", won + "승 " + even + "무 " + (l.Count - won - even) + "패", l.Count + "경기, 승률 " + (won * 100f / l.Count).ToString("0") + "%"); Tile("득점", l.Sum(x => x.Us) + "골", "경기당 " + l.Average(x => x.Us).ToString("0.0") + "골, 기대 " + l.Average(x => x.Hoped).ToString("0.0")); Tile("실점", l.Sum(x => x.Them) + "골", "무실점 " + l.Count(x => x.Them == 0f) + "경기, 기대 " + l.Average(x => x.Feared).ToString("0.0")); Tile("최다 연승", most + "연승", run > 1 ? "지금 " + run + "연승 중" : "이번 시즌");
            if (big.Us > big.Them) Link(Tile("가장 큰 승리", big.Us + " - " + big.Them, big.Rival), big.Raw); var h = l.Where(x => x.Home).ToList(); var away = l.Where(x => !x.Home).ToList(); string Of(System.Collections.Generic.ICollection<(float Us, float Them, bool Home, float Crowd, string Rival, string Raw, float Hoped, float Feared)> x) => x.Count(y => y.Us > y.Them) + "승 " + x.Count(y => y.Us == y.Them) + "무 " + x.Count(y => y.Us < y.Them) + "패"; Tile("홈", Of(h), h.Sum(x => x.Us) + "골 넣고 " + h.Sum(x => x.Them) + "골 내줌"); Tile("원정과 중립", Of(away), away.Sum(x => x.Us) + "골 넣고 " + away.Sum(x => x.Them) + "골 내줌"); if (at.Count > 0) Tile("홈 평균 관중", at.Average(x => x.Crowd).ToString("#,0") + "명", "가장 많을 때 " + at.Max(x => x.Crowd).ToString("#,0") + "명");
        }
        static void Best(VisualElement into, string title, List<(Roster.Man M, string Says)> l)
        {
            var o = Box(); o.style.width = Length.Percent(33.33f); o.style.paddingRight = 10; o.style.paddingBottom = 10; into.Add(o); var c = Box(); c.style.flexGrow = 1; Ui.Pad(c, 14, 11); Ui.Radius(c, 10); Ui.Border(c, Theme.Line); c.style.backgroundColor = Plate; o.Add(c); Say(c, title, 12.5f, Soft).style.marginBottom = 7;
            for (int i = 0; i < l.Count; i++) { var r = Box(true); r.style.height = i == 0 ? 46 : 24; r.style.flexShrink = 0; c.Add(r); var who = Box(true); who.style.flexGrow = 1; who.style.flexShrink = 1; who.style.flexBasis = 0; who.style.overflow = Overflow.Hidden; r.Add(who); if (i == 0) Man(who, l[i].M.Who, l[i].M.Raw, l[i].M.Name, 42f); else Link(Cut(who, l[i].M.Name, 12.5f, Soft), l[i].M.Raw, who); Say(r, l[i].Says, i == 0 ? 18 : 12.5f, i == 0 ? Ink : Soft, i == 0).style.marginLeft = 8; }
        }
        static void Table(VisualElement into, List<Done> team)
        {
            var h = Box(true); h.style.height = 30; h.style.flexShrink = 0; h.style.borderBottomWidth = 1; h.style.borderBottomColor = Theme.Line; into.Add(h); for (int i = 0; i < Columns.Length; i++) { int k = i; var c = Slot(h, i == 0 ? 2.6f : 1f, i > 0); Say(c, Columns[i].Head + (sort == i ? upward ? " ▲" : " ▼" : ""), 12.5f, sort == i ? Ink : Soft, sort == i); c.pickingMode = PickingMode.Position; hits.Add((c, () => { if (sort == k) upward = !upward; else { sort = k; upward = k == 0; } Fill(); })); }
            var l = sort == 0 ? team.OrderBy(d => d.M.Name, StringComparer.CurrentCulture).ToList() : team.OrderByDescending(Columns[sort].By).ThenByDescending(d => d.M.Rating).ToList(); if (sort == 0 ? !upward : upward) l.Reverse(); int n = 0; foreach (var d in l) { if (d.M.Games <= 0f) continue; var r = Line(into, n++, 32); var who = Slot(r, 2.6f); Link(Cut(who, d.M.Name, 13, Ink), d.M.Raw, who); for (int i = 1; i < Columns.Length; i++) { float x = Columns[i].By(d); Say(Slot(r, 1f, true), x == 0f ? "-" : x.ToString(Columns[i].How) + (i == 8 ? "%" : ""), 13, sort == i ? Ink : Soft, sort == i); } }
        }
        public static string More() => string.Join("\n", more.Select(s => s.Key + " " + (s.List == null ? "" : "ready=" + s.List.Ready + " kind=" + s.List.Kind + " rows=" + s.List.Rows.Count + "+" + string.Join("+", s.Also.Select(f => f.Rows.Count + (f.Ready ? "" : "?"))) + " " + string.Join(" || ", s.List.Rows.Take(3).Select(r => string.Join(" | ", Enumerable.Range(0, r.Q.Count).Select(i => r[i])))))));
    }
}
