using System.Collections.Generic;
using System.Linq;
using SI.Core;

namespace FM27Browser
{
    // Test mode only: a value of the game with what surrounds it told along, and of a list the first items with some of their own values.
    // deep <path from game> <paths of an item, with commas; - for none> [how many]; a second path after > goes on from the first item.  deeps: the answers.
    public static class Deep
    {
        static Asking.Q human, team, club, top, second; static string[] paths; static int count; static string on; static readonly List<List<Asking.Q>> rows = new List<List<Asking.Q>>();
        static (string, TypedValue)[] With => new[] { ("human", human?.Raw), ("team", team?.Raw), ("club", club?.Raw), ("ComparisonClub", club?.Raw), ("previousamount", TypedValue.Create(12)), ("futureamount", TypedValue.Create(0)), ("fixturepadding", TypedValue.Create(false)), ("yearindex", TypedValue.Create(0)) };
        public static string Ask(string a)
        {
            var g = Roster.Game; var bar = Roster.Bar; if (g == null) return "no career"; var q = a.Split(' '); if (human == null) { human = Asking.Ask(bar, g, "GameCurrentManager"); team = Asking.Ask(bar, g, "GameCurrentManager.Team"); club = Asking.Ask(bar, g, "GameCurrentManager.Team.Club"); return "again"; }
            foreach (var r in rows) Asking.Drop(r); rows.Clear(); Asking.Drop(top); Asking.Drop(second); second = null; var way = q[0].Split('>'); on = way.Length > 1 ? way[1] : null; paths = q.Length > 1 && q[1] != "-" ? q[1].Split(',') : new string[0]; count = q.Length > 2 ? int.Parse(q[2]) : 2;
            string p = way[0]; var from = p.StartsWith("human.") ? human.Raw : p.StartsWith("team.") ? team.Raw : p.StartsWith("club.") ? club.Raw : g; int cut = p.IndexOf('.'); if (from != g) p = p.Substring(cut + 1); top = Asking.Ask(from, p, With); return "asked";
        }
        public static string Dump()
        {
            var b = new System.Text.StringBuilder(); if (top == null) return "nothing"; b.AppendLine("top come=" + top.Come + " " + top.Raw?.DataType?.Name + " " + top.Text); var use = top; if (on != null) { if (second == null) { var f = Asking.Items(top).FirstOrDefault() ?? top.Raw; if (f != null) second = Asking.Ask(f, on, With); return b + "again"; } use = second; b.AppendLine("then come=" + use.Come + " " + use.Raw?.DataType?.Name + " " + use.Text); }
            var l = Asking.Items(use); b.AppendLine("items=" + l.Count); if (l.Count == 0 && use.Raw != null) l.Add(use.Raw); if (rows.Count == 0 && paths.Length > 0) { foreach (var v in l.Take(count)) rows.Add(paths.Select(p => Asking.Ask(v, p, With)).ToList()); return b + "again"; }
            foreach (var r in rows) b.AppendLine(string.Join(" | ", r.Select(x => x.Path + "=" + (x.Come ? (Asking.Items(x) is var i && i.Count > 0 ? "[" + i.Count + " " + i[0].DataType?.Name + "]" : Finder.Plain(x.Text ?? "null")) : "?")))); return b.ToString();
        }
    }
}
