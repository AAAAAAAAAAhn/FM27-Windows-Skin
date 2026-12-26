using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Lists of players: the number behind the condition, sharpness, fatigue and morale signs, in the colour of the sign. The number is bound to
    // the row the way the sign itself is, so it follows when the row is used for another player.
    public static class Numbers
    {
        class Sign { public VisualElement Icon; public Label Text; public int Kind; public float Value = float.NaN; public string Shown; public Bindings.Key Key; public Bindings.ValueChangedCallback Call; public bool Bound; public bool Row; public string Player; public int Tries, Way; public float Since; public VisualElement Cell; public float Off = -1f; }
        static readonly Dictionary<IntPtr, Sign> signs = new Dictionary<IntPtr, Sign>(); static float next, scan;
        static readonly string[] Classes = { "scaling-icons-condition-level-", "scaling-icons-sharpness-sharpness-", "scaling-icons-form-morale-", "game-concepts-fatigue-" }; static readonly int[] Top = { 5, 7, 20, 5 };
        static readonly Color[] Ramp = { new Color(1f, 0.36f, 0.36f, 1f), new Color(1f, 0.58f, 0.26f, 1f), new Color(1f, 0.79f, 0.30f, 1f), new Color(0.70f, 0.86f, 0.30f, 1f), new Color(0.18f, 0.86f, 0.48f, 1f) };
        static BindingSubsystem Net => SI.Core.GameSubsystems.Get<BindingSubsystem>();

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.25f;
            if (!on || root == null || root.panel == null) { if (signs.Count > 0) Clear(); return; }
            if (Look.Turn(ref scan, 0.75f)) Scan(root);
            foreach (var s in signs.Values) Show(s);
        }
        static void Scan(VisualElement root)
        {
            List<IntPtr> gone = null; foreach (var k in signs) if (k.Value.Icon.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Drop(signs[k]); try { signs[k].Text.RemoveFromHierarchy(); signs[k].Icon.style.visibility = StyleKeyword.Null; } catch { } signs.Remove(k); }
            var found = UQueryExtensions.Query(root, (string)null, "game-concepts-size-small").ToList(); for (int i = 0; i < found.Count; i++) Take(found[i]);
            found = UQueryExtensions.Query(root, "Morale", (string)null).ToList(); for (int i = 0; i < found.Count; i++) { var m = found[i].Q("Image", (string)null); if (m != null) Take(m); }
            found = UQueryExtensions.Query(root, "Fitness", (string)null).ToList(); for (int i = 0; i < found.Count; i++) { var m = found[i].Q("Image", (string)null); if (m != null) Take(m); }
            // Match day: the row of players below the pitch.
            var row = Look.Up(root, "OverviewPrototype")?.Q("PlayersList", (string)null); if (row != null) { found = UQueryExtensions.Query(row, "Conditionicon", (string)null).ToList(); for (int i = 0; i < found.Count; i++) Take(found[i], true); }
        }
        static void Take(VisualElement e, bool anywhere = false)
        {
            if (signs.ContainsKey(e.Pointer) || Level(e, out int kind) < 0) return; VisualElement box = null; bool cell = anywhere; var u = e; for (int i = 0; i < 14 && u != null && !cell; i++, u = u.hierarchy.parent) { cell = u.ClassListContains("streamed-table__cell"); if (cell) box = u; } if (!cell) return;
            var t = Ui.Text("", 13); t.name = "FMWindowsNumber"; t.pickingMode = PickingMode.Ignore; var s = t.style; s.position = Position.Absolute; s.left = -10; s.right = -10; s.top = -4; s.bottom = -4; s.paddingLeft = 0; s.paddingRight = 0; s.marginLeft = 0; s.marginRight = 0; s.unityTextAlign = TextAnchor.MiddleCenter; s.overflow = Overflow.Visible; s.textOverflow = TextOverflow.Clip; s.visibility = Visibility.Visible; e.Add(t); if (!anywhere) Css.Apply(t, true);  // the bold font of the skin is not drawn in the row of players during a match
            signs[e.Pointer] = new Sign { Icon = e, Text = t, Kind = kind, Cell = box, Row = anywhere };
        }
        // The step of the sign (of 5, 7 or 20), or -1 when it is none of them.
        static int Level(VisualElement e, out int kind)
        {
            kind = 0; var l = e.GetClassesForIteration(); if (l == null) return -1;
            for (int i = 0; i < l.Count; i++) { string c = l[i]; if (c.StartsWith(Classes[3], StringComparison.Ordinal)) { kind = 3; string w = c.Substring(Classes[3].Length); return w.StartsWith("fresh") ? 5 : w.StartsWith("low") ? 4 : w.StartsWith("med") || w.StartsWith("mod") ? 3 : w.StartsWith("high") ? 2 : 1; } if (!c.StartsWith("scaling-icons-", StringComparison.Ordinal)) continue; for (int k = 0; k < 3; k++) if (c.StartsWith(Classes[k], StringComparison.Ordinal)) { int n = 0, at = Classes[k].Length; if (at >= c.Length || !char.IsDigit(c[at])) continue; for (; at < c.Length && char.IsDigit(c[at]); at++) n = n * 10 + c[at] - '0'; kind = k; return n; } }
            return -1;
        }
        static void Show(Sign s)
        {
            if (s.Icon.panel == null) return; if (s.Cell != null) { float off = s.Icon.worldBound.x - s.Cell.worldBound.x; if (off >= 0f && off < 60f && Mathf.Abs(off - s.Off) > 0.6f) { s.Off = off; float l = Mathf.Min(10f, off); s.Text.style.left = -l; s.Text.style.right = l - 20f; } } int step = Level(s.Icon, out int kind);
            if (s.Row && s.Bound && Index(s.Icon) != s.Player) { Drop(s); s.Tries = s.Way = 0; s.Value = float.NaN; }  // the card shows another player now
            if (kind != 2 && !s.Bound && s.Tries < 20) { s.Tries++; Bind(s); } else if (kind != 2 && s.Bound && float.IsNaN(s.Value) && s.Tries < 20 && Time.realtimeSinceStartup - s.Since > 1.5f) { s.Tries++; Drop(s); s.Way++; Bind(s); }
            string text = step < 0 ? "" : kind == 2 ? step.ToString() : float.IsNaN(s.Value) ? "" : Mathf.RoundToInt(s.Value).ToString(); string look = text + "/" + step + Theme.Seal; if (look == s.Shown) return; s.Shown = look;
            s.Text.text = text; s.Icon.style.visibility = text == "" ? StyleKeyword.Null : Visibility.Hidden; if (text == "") return;
            float r = Mathf.Clamp01((step - 1f) / (Top[kind] - 1f)) * (Ramp.Length - 1); int a = Mathf.Min((int)r, Ramp.Length - 2); var c = Color.Lerp(Ramp[a], Ramp[a + 1], r - a); s.Text.style.color = Theme.Light ? Attr.Deep(c) : c;
        }
        static void Bind(Sign s)
        {
            var ways = Who(s.Icon); if (ways.Count == 0) return; string who = ways[s.Way % ways.Count]; s.Since = Time.realtimeSinceStartup;
            s.Call = DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { try { s.Value = t != null && !t.IsNull && float.TryParse(t.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : float.NaN; } catch { s.Value = float.NaN; } }));
            var path = BindingPath.Create(who + (s.Kind == 0 ? ".Condition" : s.Kind == 3 ? ".Fatigue" : ".Sharpness")); if (s.Row) s.Player = Index(s.Icon); s.Key = BindingUtils.BindWithinScopeIfValid(s.Icon, ref path, s.Icon, s.Call); s.Bound = s.Key.IsValid();
        }
        // Names, as seen from an element, under which the game keeps its player: during a match the player of the match, then the person.
        public static List<string> Who(VisualElement e)
        {
            var match = new List<string>(); var person = new List<string>(); int up = 0;
            for (var q = Net.GetNode(ref Unsafe(BindingUtils.GetViewKey(e)))?.TryCast<Bindings.Node>(); q != null && up < 40 && person.Count == 0; q = q.Parent, up++) for (var c = q.FirstChild; c != null; c = c.NextSibling) { string t = Kind(c); if (t == "MatchPlayerReference" && !match.Contains(c.Name)) match.Add(c.Name); else if (t == "PersonReference" && !c.Name.EndsWith("Manager") && !person.Contains(c.Name)) { if (c.Name == "binding" || c.Name == "Person" || c.Name == "Player") person.Insert(0, c.Name); else person.Add(c.Name); } }
            match.AddRange(person); return match;
        }
        // Match day: the number of the player a card of the row stands for. It changes when the game uses the card for another player.
        public static string Index(VisualElement e)
        {
            int up = 0; for (var q = Net.GetNode(ref Unsafe(BindingUtils.GetViewKey(e)))?.TryCast<Bindings.Node>(); q != null && up < 4; q = q.Parent, up++) for (var c = q.FirstChild; c != null; c = c.NextSibling) if (c.Name == "PlayerIndex") { try { var v = c.Value; return v == null || v.IsNull ? "" : v.AsString(); } catch { return ""; } }
            return "";
        }
        static Bindings.Key hold; static ref Bindings.Key Unsafe(Bindings.Key k) { hold = k; return ref hold; }
        static string Kind(Bindings.Node n) { try { var v = n.Value; return v == null || v.IsNull || v.DataType == null ? "" : v.DataType.Name; } catch { return ""; } }
        static void Drop(Sign s) { try { if (s.Bound) { var k = s.Key; BindingUtils.UnbindIfValid(ref k, s.Call); } } catch { } s.Bound = false; }
        static void Clear() { foreach (var s in signs.Values) try { Drop(s); s.Text.RemoveFromHierarchy(); s.Icon.style.visibility = StyleKeyword.Null; } catch { } signs.Clear(); }
        public static string Dump() { var b = new System.Text.StringBuilder(); foreach (var s in signs.Values) b.AppendLine(s.Kind + " way=" + s.Way + " of " + string.Join(",", Who(s.Icon)) + " bound=" + s.Bound + " value=" + s.Value + " shown=" + s.Shown); return b.ToString(); }
    }
}
