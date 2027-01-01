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
        class Sign { public VisualElement Icon; public Label Text; public int Kind; public float Value = float.NaN; public string Shown; public Bindings.Key Key; public Bindings.ValueChangedCallback Call; public bool Bound; public bool Row; public string Player; public int Tries, Way; public float Since; public VisualElement Cell; public float Off = -1f; public List<TextElement> Names; public string Name; public float Again; public VisualElement From; }
        static readonly Dictionary<IntPtr, Sign> signs = new Dictionary<IntPtr, Sign>(); static float next, scan;
        static readonly string[] Classes = { "scaling-icons-condition-level-", "scaling-icons-sharpness-sharpness-", "scaling-icons-form-morale-", "game-concepts-fatigue-" }; static readonly int[] Top = { 5, 7, 20, 5 };
        // From worst to best, a set for each theme: always from red to the colour of the theme, so good and bad are told apart in all of them. A set for own colours, or for a preset with another accent,
        // ends in that accent, light enough to read on a dark ground; an accent that looks like a warning itself (red to yellow) gives way to green.
        static readonly string[][] Sets = { new[] { "#FF6F91", "#FF9E6D", "#FFD76A", "#5FE0C8", "#45C4FF" }, new[] { "#FF5C5C", "#FF8F3F", "#F0C23C", "#A6DB5A", "#4F9DFF" }, new[] { "#C62828", "#B8500A", "#8A6A00", "#1E7A4C", "#0B5BC4" } };
        static readonly Color[] Ramp = new Color[5]; static string ramped;
        static void Tune()
        {
            string ask = Theme.Seal + ColorUtility.ToHtmlStringRGB(Theme.Accent); if (ramped == ask) return; ramped = ask; bool light = Theme.Light; var set = Sets[light ? 2 : Theme.Gray || Theme.Own ? 1 : 0];
            for (int i = 0; i < 5; i++) ColorUtility.TryParseHtmlString(set[i], out Ramp[i]);
            if (!Theme.Own && ColorUtility.ToHtmlStringRGB(Theme.Accent) == "1E8BFF") return;
            var a = Theme.Accent; Theme.Hsl(a, out float h, out float s, out _); bool cool = s > 0.25f && h > 75f && h < 320f; var best = cool ? a : new Color(0.18f, 0.86f, 0.48f, 1f);
            if (!light) for (int i = 0; i < 20 && Palette.Light(best) < 0.32f; i++) best = Color.Lerp(best, Color.white, 0.08f); Ramp[4] = light ? Attr.Deep(best) : best; if (!light) Ramp[3] = cool ? Color.Lerp(new Color(0.42f, 0.84f, 0.62f, 1f), best, 0.25f) : new Color(0.70f, 0.86f, 0.30f, 1f);
        }
        static BindingSubsystem Net => SI.Core.GameSubsystems.Get<BindingSubsystem>();

        // tired: only the fatigue. The screens of the resource skin have the others as they are, but the fatigue only in steps of five.
        static bool just;
        public static void Tick(VisualElement root, bool on, bool tired = false)
        {
            if (tired != just) { just = tired; if (signs.Count > 0) Clear(); }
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
            if (signs.ContainsKey(e.Pointer) || Level(e, out int kind) < 0 || just && kind != 3) return; VisualElement box = null; bool cell = anywhere; var u = e; for (int i = 0; i < 14 && u != null && !cell; i++, u = u.hierarchy.parent) { cell = u.ClassListContains("streamed-table__cell"); if (cell) box = u; } if (!cell) return;
            var t = Ui.Text("", 13); t.name = "FMWindowsNumber"; t.pickingMode = PickingMode.Ignore; var s = t.style; s.position = Position.Absolute; s.left = -10; s.right = -10; s.top = -4; s.bottom = -4; s.paddingLeft = 0; s.paddingRight = 0; s.marginLeft = 0; s.marginRight = 0; s.unityTextAlign = TextAnchor.MiddleCenter; s.overflow = Overflow.Visible; s.textOverflow = TextOverflow.Clip; s.visibility = Visibility.Visible; e.Add(t); if (!anywhere) Css.Apply(t, !just);  // the other numbers of the resource skin are not bold; the bold font of the skin is not drawn in the row of players during a match
            signs[e.Pointer] = new Sign { Icon = e, Text = t, Kind = kind, Cell = box, Row = anywhere };
        }
        // The step of the sign (of 5, 7 or 20), or -1 when it is none of them.
        static int Level(VisualElement e, out int kind)
        {
            kind = 0; var l = e.GetClassesForIteration(); if (l == null) return -1;
            for (int i = 0; i < l.Count; i++) { string c = l[i]; if (c.StartsWith(Classes[3], StringComparison.Ordinal)) { kind = 3; string w = c.Substring(Classes[3].Length); return w.StartsWith("fresh") ? 5 : w.StartsWith("low") ? 4 : w.StartsWith("becoming") ? 3 : w.StartsWith("fatigued") ? 2 : 1; } if (!c.StartsWith("scaling-icons-", StringComparison.Ordinal)) continue; for (int k = 0; k < 3; k++) if (c.StartsWith(Classes[k], StringComparison.Ordinal)) { int n = 0, at = Classes[k].Length; if (at >= c.Length || !char.IsDigit(c[at])) continue; for (; at < c.Length && char.IsDigit(c[at]); at++) n = n * 10 + c[at] - '0'; kind = k; return n; } }
            return -1;
        }
        static void Show(Sign s)
        {
            if (s.Icon.panel == null) return; if (s.Cell != null) { float off = s.Icon.worldBound.x - s.Cell.worldBound.x; if (off >= 0f && off < 60f && Mathf.Abs(off - s.Off) > 0.6f) { s.Off = off; float l = Mathf.Min(10f, off); s.Text.style.left = -l; s.Text.style.right = l - 20f; } } int step = Level(s.Icon, out int kind);
            if (s.Row && s.Bound && Index(s.Icon) != s.Player) { Drop(s); s.Tries = s.Way = 0; s.Value = float.NaN; }  // the card shows another player now
            // A row that scrolled out comes back for another player, and the number may stay with the one before. So it is asked again when the names in the row change,
            // and once more a moment later, when the row has settled.
            if (s.Cell != null && kind != 2) { float now = Time.realtimeSinceStartup; string name = Named(s); if (name != s.Name) { if (s.Name != null) { Ask(s); s.Again = now + 0.8f; } s.Name = name; } else if (s.Again > 0f && now > s.Again) { s.Again = 0f; Ask(s); } }
            if (kind != 2 && !s.Bound && s.Tries < 20) { s.Tries++; Bind(s); } else if (kind != 2 && s.Bound && float.IsNaN(s.Value) && s.Tries < 20 && Time.realtimeSinceStartup - s.Since > (s.Kind == 3 ? 0.6f : 1.5f)) { s.Tries++; Drop(s); s.Way++; Bind(s); }
            string text = step < 0 ? "" : kind == 2 ? step.ToString() : float.IsNaN(s.Value) || kind < 2 && s.Value < 0f ? "" : Mathf.RoundToInt(kind == 3 ? Tired(s.Value) : s.Value).ToString(); string look = text + "/" + step + Theme.Seal; if (look == s.Shown) return; s.Shown = look;
            s.Text.text = text; s.Icon.style.visibility = text == "" ? StyleKeyword.Null : Visibility.Hidden; if (text == "") return;
            s.Text.style.color = Shade(Top[kind], step);
        }
        static void Ask(Sign s) { Drop(s); s.Tries = 0; s.Value = float.NaN; }
        static string Named(Sign s)
        {
            if (s.Names == null) { s.Names = NamesOf(s.Cell); if (s.Names.Count == 0) { s.Names = null; return s.Name; } }
            string all = ""; foreach (var t in s.Names) all += t.text + "|"; return all;
        }
        static void Bind(Sign s)
        {
            var ways = Ways(s); if (ways.Count == 0) return; string who = ways[s.Way % ways.Count]; int round = s.Way / ways.Count; s.Since = Time.realtimeSinceStartup;
            s.Call = DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { try { s.Value = t != null && !t.IsNull && float.TryParse(t.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f) ? f : float.NaN; } catch { s.Value = float.NaN; } }));
            var path = BindingPath.Create(s.Kind == 3 && s.Way == 0 && who == Own ? Own : who + (s.Kind == 0 ? ".Condition" : s.Kind == 3 ? (round % 2 == 1 ? ".Person.Fatigue" : ".Fatigue") : ".Sharpness")); if (s.Row) s.Player = Index(s.Icon); s.Key = BindingUtils.BindWithinScopeIfValid(s.From ?? s.Icon, ref path, s.From ?? s.Icon, s.Call); s.Bound = s.Key.IsValid();
        }
        // The cell of the fatigue sign does not name the player; another cell of the same row does.
        // In a table the cell has the figure itself, under the name every cell uses; that comes first.
        const string Own = "binding";
        static List<string> Ways(Sign s)
        {
            if (s.Kind == 3 && s.Cell != null && s.Way == 0) { s.From = null; return new List<string> { Own }; }
            s.From = null; bool inRow = s.Cell != null; var ways = Who(s.Icon, inRow); if (ways.Count > 0 || s.Cell == null) return ways; var row = Line(s.Cell); if (row == null) return ways;
            foreach (var o in signs.Values) if (o.Kind < 2 && o.Cell != null && o.Icon.panel != null) { var other = Line(o.Cell); if (other == null || other.Pointer != row.Pointer) continue; ways = Who(o.Icon, true); if (ways.Count > 0) { s.From = o.Icon; return ways; } }
            foreach (string n in new[] { "PlayerValid", "Shirt", "primary-text" }) { var e = row.Q(n, (string)null); if (e == null) continue; ways = Who(e, true); if (ways.Count > 0) { s.From = e; return ways; } } return ways;
        }
        static VisualElement Line(VisualElement cell) { var u = cell; for (int i = 0; i < 6 && u != null && !u.ClassListContains("streamed-table__row"); i++) u = u.hierarchy.parent; return u; }
        // Which player a row of a list shows: the names in it. In the tactics the name has no name of its own.
        public static List<TextElement> NamesOf(VisualElement cell)
        {
            var o = new List<TextElement>(); var u = Line(cell); if (u == null) return o; var l = UQueryExtensions.Query(u, "primary-text", (string)null).ToList(); for (int i = 0; i < l.Count && o.Count < 3; i++) { var t = l[i].TryCast<TextElement>(); if (t != null) o.Add(t); }
            var p = u.Q("PlayerValid", (string)null); if (p != null) for (int i = 0; i < p.hierarchy.childCount; i++) { var t = p.hierarchy[i].TryCast<TextElement>(); if (t != null) o.Add(t); } return o;
        }
        // The game counts fatigue from below nothing (rested) to about a thousand (worn out); here it is 0 to 100.
        public static float Tired(float raw) => Mathf.Clamp((raw + 500f) / 15f, 0f, 100f);
        public static Color Shade(int top, int step) { Tune(); float r = Mathf.Clamp01((step - 1f) / (top - 1f)) * (Ramp.Length - 1); int a = Mathf.Min((int)r, Ramp.Length - 2); return Color.Lerp(Ramp[a], Ramp[a + 1], r - a); }
        // Names, as seen from an element, under which the game keeps its player: during a match the player of the match, then the person.
        // In a row of a table nothing above the row is asked: a player found there is one of the page, the same for every row.
        public static List<string> Who(VisualElement e, bool inRow = false)
        {
            var match = new List<string>(); var person = new List<string>(); int up = 0;
            for (var q = Net.GetNode(ref Unsafe(BindingUtils.GetViewKey(e)))?.TryCast<Bindings.Node>(); q != null && up < 40 && person.Count == 0 && !(inRow && q.Name == "Items"); q = q.Parent, up++) for (var c = q.FirstChild; c != null; c = c.NextSibling) { string t = Kind(c); if (t == "MatchPlayerReference" && !match.Contains(c.Name)) match.Add(c.Name); else if (t == "PersonReference" && c.Name != "Human" && c.Name != "human" && !c.Name.StartsWith("_remap") && !c.Name.EndsWith("Manager") && !person.Contains(c.Name)) { if (c.Name == "binding" || c.Name == "Person" || c.Name == "Player") person.Insert(0, c.Name); else person.Add(c.Name); } }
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
        public static string Dump() { var b = new System.Text.StringBuilder(); foreach (var s in signs.Values) b.AppendLine(s.Kind + " way=" + s.Way + " of " + string.Join(",", Ways(s)) + " bound=" + s.Bound + " value=" + s.Value + " shown=" + s.Shown); return b.ToString(); }
    }
}
