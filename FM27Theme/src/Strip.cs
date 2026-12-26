using System.Collections.Generic;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The bars at the top lie on a strip in the colours of the club, and for a club in white or yellow the game writes them in dark letters.
    // The skin leaves that strip out, and dark letters on its dark ground could not be seen (the instant result, the search, the date).
    // So while the strip is hidden the bar keeps the letters for a dark ground, which every theme turns into its own.
    public static class Strip
    {
        const string Pale = "nav-on-light", Deep = "nav-on-dark"; static readonly string[] Bars = { "OverviewTitleBar", "TeamSelectionTitleBar" };
        static readonly List<VisualElement> turned = new List<VisualElement>(); static float next;
        public static void Tick()
        {
            if (!Look.Turn(ref next, 0.3f)) return; var root = Ui.Root; if (root == null) return; turned.RemoveAll(e => e.panel == null);
            foreach (string n in Bars)
            {
                var bar = Look.Up(root, n); var strip = bar?.Q("Gradients", (string)null); if (strip == null) continue; var s = strip.resolvedStyle;
                if (s.display == DisplayStyle.None || s.visibility == Visibility.Hidden)
                {
                    var l = UQueryExtensions.Query(bar, (string)null, Pale).ToList();
                    for (int i = 0; i < l.Count; i++) { var e = l[i]; e.RemoveFromClassList(Pale); e.AddToClassList(Deep); if (!turned.Exists(x => x.Pointer == e.Pointer)) turned.Add(e); }
                }
                else for (int i = turned.Count - 1; i >= 0; i--) { var e = turned[i]; if (!bar.Contains(e)) continue; turned.RemoveAt(i); if (e.ClassListContains(Deep)) { e.RemoveFromClassList(Deep); e.AddToClassList(Pale); } }
            }
        }
    }
}
