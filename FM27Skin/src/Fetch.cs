using System;
using System.Collections.Generic;
using System.Linq;
using SI.Core;
using UnityEngine;

namespace FM27Browser
{
    // A list of the game with some values of each of its items, a few items at a time. An item is good for asking only while its list is held, so everything is kept until Clear.
    public sealed class Fetch
    {
        public class Row { public TypedValue Of; public List<Asking.Q> Q; public string this[int i] => Q[i].Come ? Finder.Plain(Q[i].Text ?? "").Trim() : ""; public string Raw(int i) => Q[i].Text ?? ""; public float N(int i) => Q[i].Come && !float.IsNaN(Q[i].N) ? Q[i].N : 0f; public float At; public bool Done; }
        readonly string path; readonly string[] paths; readonly int most; readonly Func<(string, TypedValue)[]> with; readonly bool nested; Asking.Q list; readonly List<TypedValue> items = new List<TypedValue>(); float since; bool told; int at;
        public readonly List<Row> Rows = new List<Row>(); public bool Ready { get; private set; }
        // nested: the items lie in the first of several lists (the lines of a chart).
        public Fetch(string path, string[] paths, int most, Func<(string, TypedValue)[]> with, bool nested = false) { this.path = path; this.paths = paths; this.most = most; this.with = with; this.nested = nested; }
        public void Tick(TypedValue from)
        {
            if (Ready || from == null) return; float now = Time.realtimeSinceStartup; if (list == null) { list = Asking.Ask(from, path, with()); since = now; return; }
            if (!told)
            {
                if (!list.Come) { if (now - since > 5f) Ready = true; return; } told = true; items.AddRange(Asking.Items(list)); if (nested && items.Count > 0) { var inner = Asking.Items(new Asking.Q { Raw = items[0] }); if (inner.Count > 0) { items.Clear(); items.AddRange(inner); } } if (items.Count > most) items.RemoveRange(0, items.Count - most);
            }
            int open = 0; foreach (var r in Rows) if (!r.Done) { if (Asking.All(r.Q) || now - r.At > 2.5f) r.Done = true; else open++; }
            while (open < 8 && at < items.Count) { var w = with(); var v = items[at++]; Rows.Add(new Row { Of = v, At = now, Q = paths.Select(p => Asking.Ask(v, p, w)).ToList() }); open++; }
            if (at >= items.Count && open == 0) Ready = true;
        }
        public string Kind => items.Count == 0 ? "-" : items[0].DataType?.Name; 
        public void Clear() { foreach (var r in Rows) Asking.Drop(r.Q); Rows.Clear(); items.Clear(); Asking.Drop(list); list = null; Ready = told = false; at = 0; }
    }
}
