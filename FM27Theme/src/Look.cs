using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Finding a part of the screen by its name goes through thousands of elements. What was found is remembered as long as it is on the screen,
    // and what is not there is looked for only twice a second, however many parts of the plugin ask for it.
    public static class Look
    {
        public static bool Old;  // test mode: as it was, to compare
        static readonly Dictionary<string, (VisualElement E, float At)> known = new Dictionary<string, (VisualElement, float)>(); static VisualElement top;
        public static VisualElement Up(VisualElement root, string name)
        {
            if (root == null) return null; if (Old) return root.Q(name, (string)null); if (top == null || top.Pointer != root.Pointer) { known.Clear(); top = root; }
            float now = Time.realtimeSinceStartup; if (known.TryGetValue(name, out var k)) { if (k.E != null) { if (k.E.panel != null) return k.E; } else if (now < k.At) return null; }
            var e = root.Q(name, (string)null); known[name] = (e, now + 0.5f); return e;
        }

        // Heavy looks around the screen take turns: one per frame, unless one has waited for long.
        static int taken = -1;
        public static bool Turn(ref float next, float every)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return false; if (!Old && taken == Time.frameCount && now < next + 0.4f) return false; taken = Time.frameCount; next = now + every; return true;
        }
    }
}
