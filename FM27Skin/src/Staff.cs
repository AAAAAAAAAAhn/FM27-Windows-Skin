using System.Collections.Generic;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The page of a member of staff as that of a player, for who wants it so: the looks are in the style sheets under .fmw-staff, here the page only gets the class.
    public static class Staff
    {
        const string Mark = "fmw-staff"; static readonly List<VisualElement> marked = new List<VisualElement>(); static float next;
        public static void Tick(VisualElement root, bool on)
        {
            if (!on) { if (marked.Count > 0) { foreach (var e in marked) if (e.panel != null) e.RemoveFromClassList(Mark); marked.Clear(); } return; }
            if (!Look.Turn(ref next, 0.1f)) return; marked.RemoveAll(e => e.panel == null); var body = root == null ? null : Look.Up(root, "ReportBody"); if (body != null) for (int i = 0; i < body.hierarchy.childCount; i++) Give(body.hierarchy[i]); foreach (var w in Windows.All) if (w.P != null) Give(w.P);
        }
        static void Give(VisualElement p) { if (p.name != "NonPlayerReport" || p.ClassListContains(Mark)) return; p.AddToClassList(Mark); marked.Add(p); }
    }
}
