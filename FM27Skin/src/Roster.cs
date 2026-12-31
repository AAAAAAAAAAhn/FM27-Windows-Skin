using System;
using System.Collections.Generic;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The players of the first team with what the pages of the skin tell about them, asked from the game at the bar at the top, which is there on every page of a career.
    // Asked for only while something wants it, a few players at a time, and kept until the day in the game changes.
    public static class Roster
    {
        public class Man { public TypedValue Who; public readonly string[] Text = new string[Paths.Length]; public long Id; public string Name = "", Raw = "", Place = ""; public bool Made; public float Age, Rating, Games, Goals, Assists, Days = -1f; public System.DateTime? Ends; public int Rank = -1; public bool Up, Down, Out; public string Agreed = "", Real = ""; public float AgreedN, RealN; public int Group = -1; }
        static readonly string[] Paths = { "UniqueId", "Name", "Regenerated", "Age", "AverageRating", "BestPositionShortString", "FullContract.EndDate", "HierarchyInfluenceCategory", "HierarchyInfluenceChangeString", "TimeAtClub", "Appearances", "Goals", "Assists", "SocialGroupCategory", "LoanContract.EndDate", "OnLoanFrom", "OnLoanFrom.UniqueId", "FullContract.AgreedPlayingTime.DisplayValue", "FullContract.AgreedPlayingTime.SortValue", "FullContract.ActualPlayingTime.DisplayValue", "FullContract.ActualPlayingTime.SortValue" };  // whoever is on loan nowhere never answers the last one
        public static readonly List<Man> Men = new List<Man>(); static readonly List<(Man M, List<Asking.Q> Q, float At)> open = new List<(Man, List<Asking.Q>, float)>(); static Asking.Q list, day, team, me, club; static float since, wanted; static int at; static string of; public static bool Ready { get; private set; } public static System.DateTime? Today { get; private set; } public static int Turn { get; private set; }
        public static VisualElement Bar => Desk.Named("OverviewTitleBar"); public static TypedValue Game => Bar == null ? null : Asking.Source(Bar, "game");
        public static TypedValue Me => me?.Raw; public static TypedValue Team => team?.Raw; public static TypedValue Club => club?.Raw; public static string TeamId => teamId?.Text ?? "";
        // Called again and again by whoever shows it.
        public static void Want(float time = 4f) => wanted = Time.realtimeSinceStartup + time;
        public static void Forget() { Ready = false; of = null; Drop(); }
        static void Drop() { Asking.Drop(list); Asking.Drop(day); Asking.Drop(team); Asking.Drop(me); Asking.Drop(club); Asking.Drop(ownId); Asking.Drop(teamId); teamId = null; list = day = team = me = club = ownId = null; foreach (var o in open) Asking.Drop(o.Q); open.Clear(); }
        public static void Tick()
        {
            float now = Time.realtimeSinceStartup; if (now > wanted) { if (list != null || day != null || open.Count > 0) { Drop(); if (!Ready) of = null; } return; } /* broken off half way: from the start the next time */ var bar = Bar; var game = Game; if (bar == null || game == null) return;
            if (day == null) { day = Asking.Ask(bar, game, "CurrentGameDate"); return; } if (!day.Come) return; if (day.Text != of) { of = day.Text; Today = Asking.Day(day); Ready = false; Men.Clear(); Asking.Drop(list); foreach (var o in open) Asking.Drop(o.Q); open.Clear(); list = Asking.Ask(bar, game, "GameCurrentManager.Team.Players"); Whose(bar, game); since = now; at = 0; return; } if (team == null) Whose(bar, game);  // let go while nobody looked, the players are still known
            if (Ready || list == null) return; if (Men.Count == 0) { var l = Asking.Items(list); if (l.Count == 0 || team.Raw == null || club.Raw == null || !ownId.Come) { if (now - since > 6f) { of = null; Asking.Drop(list); list = null; } return; } own = ownId.N; foreach (var v in l) Men.Add(new Man { Who = v }); }
            for (int i = open.Count - 1; i >= 0; i--) { var o = open[i]; if (!Told(o.Q) && now - o.At < 2.5f) continue; Fill(o.M, o.Q); Asking.Drop(o.Q); open.RemoveAt(i); }
            while (open.Count < 8 && at < Men.Count) { var m = Men[at++]; var q = new List<Asking.Q>(); foreach (string p in Paths) q.Add(Asking.Ask(m.Who, p, ("team", team?.Raw), ("human", me?.Raw), ("club", club?.Raw))); open.Add((m, q, now)); }
            if (at >= Men.Count && open.Count == 0) { Ready = true; Turn++; Asking.Drop(list); list = null; }
        }
        static void Whose(VisualElement bar, TypedValue game) { foreach (var q in new[] { team, me, club, ownId, teamId }) Asking.Drop(q); team = Asking.Ask(bar, game, "GameCurrentManager.Team"); me = Asking.Ask(bar, game, "GameCurrentManager"); club = Asking.Ask(bar, game, "GameCurrentManager.Club"); ownId = Asking.Ask(bar, game, "GameCurrentManager.Club.UniqueId"); teamId = Asking.Ask(bar, game, "GameCurrentManager.Team.UniqueId"); }
        static bool Lent(List<Asking.Q> q) => (q[15].Text ?? "").Contains("ClubReference"); static bool Told(List<Asking.Q> q) { for (int i = 0; i < q.Count; i++) if (i != 16 && !q[i].Come) return false; return !Lent(q) || q[16].Come; } static float own = -1f; static Asking.Q ownId, teamId;
        static float N(string t) => float.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : 0f;
        static void Fill(Man m, List<Asking.Q> q)
        {
            for (int i = 0; i < q.Count; i++) m.Text[i] = q[i].Text; m.Agreed = Finder.Plain(q[17].Text ?? "").Trim(); m.AgreedN = N(q[18].Text); m.Real = Finder.Plain(q[19].Text ?? "").Trim(); m.RealN = N(q[20].Text); double.TryParse(q[0].Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double id); m.Id = (long)id; m.Raw = q[1].Text ?? ""; m.Name = Finder.Plain(m.Raw).Trim(); m.Made = Newgen.Yes(q[2].Text); m.Age = N(q[3].Text); m.Rating = N(q[4].Text); m.Place = Finder.Plain(q[5].Text ?? "").Trim(); bool away = Lent(q); m.Out = away && club != null && N(q[16].Text) == own; bool here = away && !m.Out; m.Ends = here ? Asking.Day(q[14]) ?? Asking.Day(q[6]) : Asking.Day(q[6]); m.Rank = q[7].Text == null ? -1 : (int)N(q[7].Text); string c = q[8].Text ?? ""; m.Up = c.Contains("높아졌"); m.Down = c.Contains("낮아졌"); m.Days = q[9].Text == null ? -1f : N(q[9].Text); m.Games = N(q[10].Text); m.Goals = N(q[11].Text); m.Assists = N(q[12].Text); m.Group = q[13].Text == null ? 0 : (int)N(q[13].Text);
        }
        public static string Dump() { var b = new System.Text.StringBuilder("ready=" + Ready + " day=" + Today + " men=" + Men.Count + " open=" + open.Count + "\n"); foreach (var m in Men) { for (int i = 0; i < Paths.Length; i++) b.Append(i == 1 ? m.Name : (m.Text[i] ?? "-")).Append(" | "); b.AppendLine(); } return b.ToString(); }
    }
}
