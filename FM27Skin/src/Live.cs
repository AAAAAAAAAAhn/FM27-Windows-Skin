using System;
using System.Collections.Generic;
using System.Linq;
using SI.Bindable;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The match that is being played, as the page around the players knows it.
    public static class Live
    {
        public static readonly string[] Pages = { "OverviewPrototype", "FullTimeTeamReport", "HalfTimeTeamReport" }; static readonly string[] Inside = { "PlayersList", "Pitch", "MatchEvents", "RootElement" }; static float next; static VisualElement at; public static VisualElement Page { get; private set; }
        public static VisualElement At => at != null && at.panel != null ? at : null;
        public static TypedValue Match => At == null ? null : Asking.Source(at, "Match") ?? Asking.Source(at, "match");
        static readonly string[] over = { "MenuBody", "Menu", "ReportBody", "Report", "CardBody", "Card", "ProcessingCard" };
        // The match is played and no page lies over it.
        public static bool Alone { get; private set; }
        static bool Bare(VisualElement root) { if (Page == null || Page.name != Pages[0]) return false; foreach (string l in over) { var e = Look.Up(root, l); if (e == null || !UiFind.Visible(e)) continue; for (int i = 0; i < e.hierarchy.childCount; i++) { var c = e.hierarchy[i]; if (c.Pointer != Page.Pointer && UiFind.Visible(c) && c.layout.width > 1f) return false; } } return true; }  // the layer itself may be there and empty
        public static void Tick(VisualElement root)
        {
            if (!Look.Turn(ref next, 0.3f)) return; Look_(root); Alone = Bare(root);
        }
        static void Look_(VisualElement root)
        {
            Page = null; if (root != null) foreach (string p in Pages) { var e = Look.Up(root, p); if (e != null && e.panel != null && UiFind.Visible(e)) { Page = e; break; } } if (Page == null) { at = null; return; }
            if (at != null && at.panel != null && Match != null) return; at = null; if (Asking.Source(Page, "Match") != null || Asking.Source(Page, "match") != null) { at = Page; return; } foreach (string n in Inside) { var e = Page.Q(n, (string)null); if (e != null && (Asking.Source(e, "Match") ?? Asking.Source(e, "match")) != null) { at = e; return; } }
        }
        public static VisualElement Plate(string name, float round = 12f) { var b = new VisualElement { name = name, pickingMode = PickingMode.Position }; var s = b.style; s.position = Position.Absolute; s.backgroundColor = Theme.Light ? new Color(0.95f, 0.97f, 1f, 0.97f) : Theme.C(new Color(0.055f, 0.085f, 0.145f, 0.97f)); Ui.Radius(b, round); Ui.Border(b, Theme.Line); return b; }
        public static VisualElement Box(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } e.style.flexShrink = 0; return e; }
        public static Label Say(VisualElement into, string t, float size, Color c, bool bold = false) { var l = Ui.Text(t, size); var s = l.style; s.color = c; s.flexShrink = 0; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0; s.whiteSpace = WhiteSpace.NoWrap; into.Add(l); Css.Apply(l, bold); return l; }
        public static Color Ink => Theme.C(Color.white); public static Color Soft => Theme.C(new Color(0.68f, 0.76f, 0.87f, 1f));
        public static bool Bool(string t) => Newgen.Yes(t); public static string N(float n, string how = "0") => float.IsNaN(n) ? "-" : n.ToString(how);
        public static VisualElement Bar(float part, Color c, float high = 6f, bool fromRight = false) { var b = Box(); b.style.height = high; Ui.Radius(b, high / 2f); b.style.backgroundColor = Theme.C(new Color(0.5f, 0.72f, 1f, 0.14f)); b.style.overflow = Overflow.Hidden; b.style.flexDirection = fromRight ? FlexDirection.RowReverse : FlexDirection.Row; var i = Box(); i.style.height = high; i.style.width = new Length(Mathf.Clamp01(part) * 100f, LengthUnit.Percent); i.style.backgroundColor = c; Ui.Radius(i, high / 2f); b.Add(i); return b; }
    }

    // The photo of the scorer as a part of the sign of a goal: a field of its own between the club and the names, in the colour of the club, so that it moves, comes and goes with the sign.
    public static class GoalFace
    {
        // The signs of a goal the game has, one for each kind of competition; the one of the Bundesliga shows the player already.
        static readonly Dictionary<string, string> kinds = new Dictionary<string, string> { { "6b546152947941449aed100ccf9434d3", "EPL" }, { "e3dc6a8d290dd4f4db8b266ee33c3716", "Any" }, { "01f56168e56813548941e004ad4641a8", "EFL" }, { "420e8e58ec3d14d408f9811ead219753", "UCL" }, { "4f6954b8ac801fa478b785fa7fc86fe9", "UEL" }, { "eae3a363aaebcfb4f932df6f662e2abc", "UECL" }, { "eaca055f4063acd4ab703e2eea2b2a52", "USC" }, { "ddd78f1669bf40545aec0e14020437a9", "UWCL" }, { "2f5011d6d1137be4b812aeee3c9e8bac", "WC" } };
        static VisualElement place, sign, row, beside; static Person who; static string kind = ""; static float next; public static VisualElement Tried;  // where a sign is tried out, for checking
        public static void Tick(VisualElement root, bool on)
        {
            var m = on ? Live.Match : null; if (m == null || root == null) { if (sign != null) Undo(); place = null; return; }
            if (Tried != null) place = Tried; if (place == null || place.panel == null) { place = null; if (!Look.Turn(ref next, 0.1f)) return; place = Live.Page?.Q("LowerThirdSelector", (string)null); if (place == null) { if (sign != null) Undo(); return; } }
            var g = Find(place, 7, out string k); if (g == null) { if (sign != null) Undo(); return; } if (sign == null || sign.Pointer != g.Pointer) { Undo(); sign = g; kind = k; }
            if (who == null && !Make(m)) return; who.Tick(); Fit();
        }
        static VisualElement Find(VisualElement e, int deep, out string kind) { kind = null; for (int i = 0; i < e.hierarchy.childCount; i++) { var c = e.hierarchy[i]; string n = c.name; if (n != null && n.Length == 32 && kinds.TryGetValue(n, out kind)) return c; if (deep > 0) { var f = Find(c, deep - 1, out kind); if (f != null) return f; } } return null; }
        static bool Make(TypedValue m)
        {
            strap = straps.TryGetValue(kind, out look); if (strap) { row = beside = null; if (!UiFind.Visible(sign) || !Bar(out var r)) return false; New(r.height, m); who.Frame.style.position = Position.Absolute; if (look.Line.a > 0f) { var l = Live.Box(); l.style.position = Position.Absolute; l.style.left = l.style.right = l.style.bottom = 0; l.style.height = 2.5f; l.style.backgroundColor = look.Line; who.Frame.Add(l); } who.Frame.style.backgroundColor = look.Ground; sign.hierarchy.Add(who.Frame); return true; }
            row = sign.Q("RootElement", (string)null); if (row == null || row.hierarchy.childCount < 2 || !UiFind.Visible(sign) || row.layout.height < 20f || float.IsNaN(row.layout.height)) return false;
            beside = row.hierarchy[1]; New(row.layout.height, m); who.Frame.style.height = StyleKeyword.Auto; who.Frame.style.alignSelf = Align.Stretch; row.hierarchy.Insert(1, who.Frame); return true;
        }
        static void New(float size, TypedValue m) { who = new Person(size, 12f, 0f); who.Frame.name = "FMWindowsGoal"; who.Photo.scaleMode = ScaleMode.ScaleAndCrop; var p = who.Photo.style; p.left = p.top = p.right = p.bottom = -size * 0.04f;  /* many photos have round corners of their own */ who.From(Live.At, m, "MatchLowerThirdPlayer1.Person"); }
        // The signs of UEFA and FIFA are one strap with the badge of the club over its left end: the photo is the right end of the strap, in the colours of the competition.
        static readonly Dictionary<string, (Color Ground, Color Line)> straps = new Dictionary<string, (Color, Color)> { { "UCL", (new Color(0.03f, 0.06f, 0.32f), default) }, { "UEL", (new Color(0.05f, 0.05f, 0.05f), new Color(1f, 0.41f, 0f)) }, { "UECL", (new Color(0.05f, 0.05f, 0.05f), new Color(0f, 0.75f, 0.08f)) }, { "USC", (new Color(0.02f, 0.09f, 0.22f), default) }, { "UWCL", (new Color(0.18f, 0.31f, 0.62f), default) }, { "WC", (new Color(0.09f, 0.08f, 0.05f), new Color(0.79f, 0.64f, 0.29f)) } };
        static bool strap; static (Color Ground, Color Line) look;
        // The strap itself, without the badge that hangs over it.
        static bool Bar(out Rect all) { all = default; Painted(sign, 7, ref all); return all.width > 60f && all.height > 20f && all.height < 160f; }
        static void Painted(VisualElement e, int deep, ref Rect all)
        {
            for (int i = 0; i < e.hierarchy.childCount; i++)
            {
                var c = e.hierarchy[i]; if (who != null && c.Pointer == who.Frame.Pointer || c.name == "ClubIcon" || c.name == "ClubRatioFitter") continue; var s = c.resolvedStyle; if (s.display == DisplayStyle.None) continue; var r = c.worldBound;
                if (r.width > 60f && r.height > 8f && (s.backgroundColor.a > 0.2f || s.backgroundImage.texture != null || s.backgroundImage.sprite != null || c.TryCast<SIGradient>() != null)) all = all.width == 0f ? r : Rect.MinMaxRect(Mathf.Min(all.xMin, r.xMin), Mathf.Min(all.yMin, r.yMin), Mathf.Max(all.xMax, r.xMax), Mathf.Max(all.yMax, r.yMax)); if (deep > 0) Painted(c, deep - 1, ref all);
            }
        }
        // As high as the names beside it, a square, on the colour of the club.
        static void Fit()
        {
            if (strap) { if (!Bar(out var r)) return; float tuck = kind == "USC" ? 2f : 0.5f;  /* the picture of that strap fades out at its end */ var w = who.Frame.style; var o = sign.worldBound; if (Mathf.Abs(w.width.value.value - r.height) > 0.5f || Mathf.Abs(w.left.value.value - (r.xMax - o.xMin - tuck)) > 0.5f || Mathf.Abs(w.top.value.value - (r.yMin - o.yMin)) > 0.5f) { w.width = w.height = r.height; w.left = r.xMax - o.xMin - tuck; w.top = r.yMin - o.yMin; sign.style.left = -r.height / 2f; } return; }
            var n = beside.resolvedStyle; var f = who.Frame; float h = beside.layout.height; if (h > 10f && Mathf.Abs(f.style.width.value.value - h) > 0.5f) f.style.width = h; if (f.resolvedStyle.marginLeft != n.marginLeft) f.style.marginLeft = n.marginLeft; if (f.resolvedStyle.marginTop != n.marginTop) f.style.marginTop = n.marginTop;
            var c = Ground(row.hierarchy[0], 3); if (c.a > 0.5f && f.resolvedStyle.backgroundColor != c) f.style.backgroundColor = c;
        }
        static Color Ground(VisualElement e, int deep) { var c = e.resolvedStyle.backgroundColor; if (c.a > 0.5f) return c; if (deep > 0) for (int i = 0; i < e.hierarchy.childCount; i++) { c = Ground(e.hierarchy[i], deep - 1); if (c.a > 0.5f) return c; } return default; }
        static void Undo() { if (who != null) { who.Clear(); who.Frame.RemoveFromHierarchy(); if (strap) sign.style.left = StyleKeyword.Null; } who = null; sign = row = beside = null; kind = ""; }
        public static string Named(string kind) { foreach (var k in kinds) if (k.Value == kind) return k.Key; return kind == "BUN" ? "a0aaf0fefd2fcc84a90451a9d66b68b5" : null; }
        public static Rect At => sign == null || !UiFind.Visible(sign) ? default : row != null ? row.worldBound : sign.worldBound;
        public static string Dump() => sign == null ? "no sign" : "sign " + kind + " " + sign.worldBound + " who=" + who?.Says + " " + who?.Id;
    }

    // Pressing a player during the match: what he has done today, beside the card or the shirt that was pressed.
    public static class LiveMan
    {
        static readonly (string Name, string Path, string Of, string How)[] Rows = { ("골", "Goals", null, "0"), ("도움", "Assists", null, "0"), ("슈팅 (유효)", "Stats.TotalShots", "Stats.ShotsOnTarget", "0"), ("기대 득점", "Stats.ExpectedGoals", null, "0.00"), ("패스 (성공률)", "Stats.PassCompleted", "Stats.PassCompletionPercentage", "0"), ("키 패스", "Stats.KeyPasses", null, "0"), ("드리블", "Stats.DribblesMade", null, "0"), ("태클 (시도)", "Stats.TackleCompleted", "Stats.TackleAttempts", "0"), ("가로채기", "Stats.Interceptions", null, "0"), ("공중볼 (시도)", "Stats.AerialDuelsCompleted", "Stats.AerialDuelsAttempted", "0"), ("뛴 거리", "Stats.DistanceRan", null, "0.0"), ("체력", "Condition", null, "0") };
        static float next, fresh; static VisualElement box, stats, anchor, field; static Person who; static Label rate; static long id, want; static readonly List<(Asking.Q A, Asking.Q B)> values = new List<(Asking.Q, Asking.Q)>(); static readonly List<Label> cells = new List<Label>(); static Asking.Q rating, heat, along, across; static FM.UI.FMHeatMap map; static bool mapped; static Vector2 downAt;
        public static void Tick(VisualElement root, bool on)
        {
            Move(root); if (!Look.Turn(ref next, 0.15f)) return; Button(root, on && Live.Match != null); on &= Core.LiveManOn.Value; var m = on ? Live.Match : null; float now = Time.realtimeSinceStartup; if (m == null) { if (box != null) Close(); want = 0; return; }
            if (want != 0) { long w = want; want = 0; if (anchor != null && Find(anchor)) Show(root, m, w); } if (box == null) return;
            who.Tick(); if (now > fresh) { fresh = now + 4f; Ask(); } Fill(); var goal = GoalFace.At; box.style.visibility = goal.width > 10f && goal.Overlaps(box.worldBound) ? Visibility.Hidden : Visibility.Visible;  /* never over the sign of a goal */  // the figures of a match are told once each, so they are asked for again; until then the old ones stand
        }
        // The card or the shirt knows its player: under a name of its own, or as the player of a position.
        static VisualElement at; static TypedValue man; static string pre = "";
        static bool Find(VisualElement card)
        {
            at = null; man = null; pre = ""; var l = UQueryExtensions.Query(card, (string)null, (string)null).ToList(); bool pin = card.TryCast<FM.UI.FMPitchIndicator>() != null;
            for (int i = 0; i < l.Count && i < 80; i++)
            {
                var e = l[i]; if (pin) { var p = Asking.Source(e, "Position"); if (p != null && p.DataType?.Name != "DynamicNumber") { at = e; man = p; pre = "MatchPlayer."; return true; } }
                foreach (string n in Numbers.Who(e)) { var v = Asking.Source(e, n); if (v?.DataType?.Name == "MatchPlayerReference") { at = e; man = v; return true; } }
            }
            return false;
        }
        static void Show(VisualElement root, TypedValue m, long w)
        {
            id = last = w; mapped = false; fresh = Time.realtimeSinceStartup + 4f; box = Live.Plate("FMWindowsLiveMan"); box.style.width = 486; box.style.flexDirection = FlexDirection.Row; Ui.Pad(box, 14, 12); box.pickingMode = PickingMode.Position;
            var left = Live.Box(); left.style.width = 292; box.Add(left); var top = Live.Box(true); top.style.marginBottom = 8; left.Add(top); who = new Person(58f, 15f, 12f); who.From(at, man, pre + "Person"); top.Add(who.Frame); who.Name.style.marginLeft = 12; who.Name.style.flexGrow = 1; who.Name.style.flexShrink = 1; who.Name.pickingMode = PickingMode.Ignore; top.Add(who.Name); rate = Live.Say(top, "", 19, Live.Ink, true); rate.style.marginLeft = 8; Ui.Pad(rate, 9, 3); Ui.Radius(rate, 7);
            stats = Live.Box(); stats.style.flexDirection = FlexDirection.Row; stats.style.flexWrap = Wrap.Wrap; stats.style.justifyContent = Justify.SpaceBetween; left.Add(stats); cells.Clear(); foreach (var r in Rows) { var l = Live.Box(true); l.style.width = 138; l.style.height = 27; l.style.borderBottomWidth = 1; l.style.borderBottomColor = Theme.Line; stats.Add(l); Live.Say(l, r.Name, 12, Live.Soft).style.flexGrow = 1; cells.Add(Live.Say(l, "", 13, Live.Ink, true)); }
            var right = Live.Box(); right.style.width = 148; right.style.marginLeft = 16; box.Add(right); Live.Say(right, "움직인 자리", 12, Live.Soft).style.marginBottom = 6; field = Live.Box(); field.style.width = 148; field.style.height = 210; field.style.overflow = Overflow.Hidden; Ui.Radius(field, 8); field.style.backgroundImage = new StyleBackground(Ui.Raw("pitch.png")); right.Add(field);
            cross = new VisualElement { pickingMode = PickingMode.Position }; var c = cross.style; c.position = Position.Absolute; c.right = 6; c.top = 5; c.width = c.height = 26; c.alignItems = Align.Center; c.justifyContent = Justify.Center; Live.Say(cross, "×", 20, Live.Soft); box.Add(cross); root.Add(box);
            back = Step("<", 58); ahead = Step(">", 32); Ask(); Place(root);
        }
        // The box goes where it is dragged and opens there from then on, for every player.
        static VisualElement Step(string t, float right) { var e = new VisualElement { pickingMode = PickingMode.Position }; var c = e.style; c.position = Position.Absolute; c.right = right; c.top = 5; c.width = c.height = 26; c.alignItems = Align.Center; c.justifyContent = Justify.Center; Live.Say(e, t, 15, Live.Soft, true); box.Add(e); return e; }
        // The next one of the row below the match; for somebody who is not in it (the other team), the next shirt of the same team.
        static void Turn(int by)
        {
            var page = Live.Page; if (page == null || box == null) return; var l = UQueryExtensions.Query(page, (string)null, (string)null).ToList(); var row = new List<(long Id, VisualElement E, Vector2 P)>(); var pins = new List<(long Id, VisualElement E, Vector2 P)>(); var o = page.worldBound;
            for (int i = 0; i < l.Count; i++) { var e = l[i]; bool pin = e.TryCast<FM.UI.FMPitchIndicator>() != null; if (!pin && !(e.ClassListContains("streamed-object-list-item") && Under(e, "PlayersList"))) continue; if (pin && !UiFind.Visible(e)) continue; long n = OwnPhoto.IdIn(e); if (n > 0) (pin ? pins : row).Add((n, e, e.worldBound.center)); }
            long now = id; var all = row.Exists(x => x.Id == now) ? row : pins.Exists(x => x.Id == now) ? pins : row; if (all.Count == 0) return; if (all == pins) { var me = pins.Find(x => x.Id == now); bool left = me.P.x < o.center.x; all = pins.Where(x => x.P.x < o.center.x == left).OrderByDescending(x => Mathf.Round(x.P.y / 24f)).ThenBy(x => x.P.x).ToList(); } else all = all.OrderBy(x => x.P.x).ToList();
            int at = all.FindIndex(x => x.Id == now); at = at < 0 ? 0 : ((at + by) % all.Count + all.Count) % all.Count; var kept = box.layout.position; Close(); anchor = all[at].E; want = all[at].Id; stay = kept; next = 0f;
        }
        static Vector2? stay; static long last;
        // On and off without leaving the match: a button behind the ones of the game at the top left.
        static VisualElement button; static Label word; static string drawn; static float seek;
        static void Button(VisualElement root, bool on)
        {
            var head = on ? Look.Up(root, "OverviewHeader") : null; if (head == null || !UiFind.Visible(head)) { button?.RemoveFromHierarchy(); button = null; return; }
            if (button == null || button.panel == null) { button = new VisualElement { name = "FMWindowsLiveButton", pickingMode = PickingMode.Position }; var s = button.style; s.position = Position.Absolute; s.height = 30; s.justifyContent = Justify.Center; s.opacity = 0; Ui.Pad(button, 13, 0); Ui.Radius(button, 4); word = Live.Say(button, "", 12.5f, Color.white, true); root.Add(button); drawn = null; seek = 0f; }
            string now = Core.LiveManOn.Value + Theme.Seal; if (drawn != now) { drawn = now; bool yes = Core.LiveManOn.Value; word.text = yes ? "선수 기록 켜짐" : "선수 기록 꺼짐"; button.style.backgroundColor = yes ? Theme.Accent : new Color(0.08f, 0.10f, 0.15f, 0.85f); Ui.Border(button, yes ? Theme.Accent : new Color(1f, 1f, 1f, 0.28f)); }
            if (!Look.Turn(ref seek, 0.6f)) return; var o = root.worldBound; float end = 0f, top = 0f, high = 0f; var l = UQueryExtensions.Query(head, (string)null, (string)null).ToList(); for (int i = 0; i < l.Count; i++) { var e = l[i]; if (!UiFind.Visible(e)) continue; var q = e.worldBound; if (q.width < 30f || q.width > 260f || q.height < 22f || q.height > 44f || q.yMin > o.yMin + 60f || q.xMax > o.xMin + o.width * 0.38f || q.xMax <= end) continue; end = q.xMax; top = q.yMin; high = q.height; }
            if (end <= 0f) { button.style.opacity = 0; return; } button.style.left = end + 12f - o.xMin; button.style.top = top - o.yMin; button.style.height = high; button.style.opacity = 1; button.BringToFront();
        }
        static void Flip()
        {
            Core.LiveManOn.Value = !Core.LiveManOn.Value; next = 0f; if (!Core.LiveManOn.Value) { Close(); return; } var list = Live.Page?.Q("PlayersList", (string)null); if (list == null) return; var l = UQueryExtensions.Query(list, (string)null, "streamed-object-list-item").ToList(); VisualElement first = null; long who = 0;
            for (int i = 0; i < l.Count; i++) { long n = OwnPhoto.IdIn(l[i]); if (n <= 0) continue; if (first == null || n == last) { first = l[i]; who = n; } } if (first != null) { anchor = first; want = who; }
        }
        static VisualElement back, ahead;
        static VisualElement cross; static bool held_, moved; static Vector2 grab, from;
        static void Move(VisualElement root)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current; if (box == null || mouse == null || root == null) { held_ = false; return; } var p = Ui.ToPanel(mouse.position.ReadValue()); var r = box.worldBound;
            if (mouse.leftButton.wasPressedThisFrame && r.Contains(p) && !cross.worldBound.Contains(p) && !back.worldBound.Contains(p) && !ahead.worldBound.Contains(p)) { held_ = true; moved = false; grab = p; from = r.position; } if (!held_) return;
            if (!moved && Vector2.Distance(p, grab) > 5f) moved = true; var o = root.worldBound; float x = Mathf.Clamp(from.x + p.x - grab.x, o.xMin, Mathf.Max(o.xMin, o.xMax - r.width)) - o.xMin, y = Mathf.Clamp(from.y + p.y - grab.y, o.yMin, Mathf.Max(o.yMin, o.yMax - r.height)) - o.yMin;
            if (moved) { box.style.left = x; box.style.top = y; } if (!mouse.leftButton.isPressed) { held_ = false; if (moved) Core.LiveManAt.Value = Mathf.RoundToInt(x) + "," + Mathf.RoundToInt(y); }
        }
        static Asking.Q One(string path) => Asking.Ask(at, man, pre + path);
        static void Ask()
        {
            foreach (var x in values) { Asking.Drop(x.A); Asking.Drop(x.B); } values.Clear(); Asking.Drop(rating); rating = One("MatchRating"); foreach (var r in Rows) values.Add((One(r.Path), r.Of == null ? null : One(r.Of)));
            Asking.Drop(heat); Asking.Drop(along); Asking.Drop(across); heat = along = across = null; done = false;
        }
        static float sideAt;
        static void Fill()
        {
            if (rating != null && rating.Come) { float n = rating.N; rate.text = float.IsNaN(n) || n <= 0f ? "-" : n.ToString("0.0"); rate.style.backgroundColor = n >= 7.5f ? new Color(0.11f, 0.52f, 0.29f) : n >= 6.5f ? new Color(0.33f, 0.44f, 0.14f) : n >= 6f ? new Color(0.62f, 0.42f, 0.06f) : n > 0f ? new Color(0.70f, 0.20f, 0.20f) : Color.clear; rate.style.color = Color.white; }
            for (int i = 0; i < values.Count; i++) { var (a, b) = values[i]; if (!a.Come || b != null && !b.Come) continue; string t = Live.N(a.N, Rows[i].How); if (b != null && !float.IsNaN(b.N)) t += " (" + b.N.ToString("0") + (Rows[i].Of.EndsWith("Percentage") ? "%" : "") + ")"; if (Rows[i].Path.EndsWith("Ran")) t += "km"; if (Rows[i].Path == "Condition") t += "%"; if (cells[i].text != t) cells[i].text = t; }
            Heat();
        }
        // The map comes from the game's own element; it is asked for on the side of the home team first, then on the other.
        // The map wants the player as an entry of a list of its own, one for each team; the lists are kept while the box is open, their entries answer only as long.
        static readonly List<(TypedValue V, Asking.Q Id, bool Home)> known = new List<(TypedValue, Asking.Q, bool)>(); static readonly Asking.Q[] teams = new Asking.Q[2]; static readonly bool[] read = new bool[2];
        static void Heat()
        {
            var m = Live.Match; if (m == null) return; float now = Time.realtimeSinceStartup;
            if (heat == null)
            {
                for (int i = 0; i < 2; i++) { teams[i] ??= Asking.Ask(m, i == 0 ? "HeatMapHomeTeamPlayerList" : "HeatMapAwayTeamPlayerList"); if (!teams[i].Come || read[i]) continue; var l = Asking.Items(teams[i]); if (l.Count == 0) continue; read[i] = true; foreach (var v in l) known.Add((v, Asking.Ask(v, "Player.UniqueId"), i == 0)); }
                int at = known.FindIndex(k => k.Id.Come && double.TryParse(k.Id.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double n) && (long)n == id); if (at < 0) return;
                string p = known[at].Home ? "HomeHeatMap" : "AwayHeatMap"; var with = new[] { ("Person", known[at].V), ("PossessionMode", TypedValue.Create(0)) };
                heat = Asking.Ask(m, p + ".SubjectTeamPlayerData", with); along = Asking.Ask(m, p + ".HeatMapXResolution", with); across = Asking.Ask(m, p + ".HeatMapYResolution", with); sideAt = now; return;
            }
            if (!(heat.Come && along.Come && across.Come) && now - sideAt < 0.8f || done) return; int n = Asking.Items(heat).Count;
            if (heat.Raw == null || float.IsNaN(along.N) || along.N < 1f) { done = true; return; }
            if (map == null) { map = new FM.UI.FMHeatMap { pickingMode = PickingMode.Ignore }; map.AddToClassList("colours-heat-maps-key"); var s = map.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = 0; field.Add(map); }
            try { map.OnGridCellsAlongLengthValueChanged(default, along.Raw); map.OnGridCellsAcrossWidthValueChanged(default, across.Raw); map.OnBindingDataValueChanged(default, heat.Raw); map.MarkDirtyRepaint(); } catch (Exception e) { Core.L.LogWarning("heat: " + e.Message); } mapped = true; done = true;
        }
        static bool done;
        static void Place(VisualElement root)
        {
            var r = anchor.worldBound; var o = root.worldBound; const float w = 486f, h = 262f; if (stay != null) { box.style.left = stay.Value.x; box.style.top = stay.Value.y; stay = null; box.BringToFront(); return; } var kept = Core.LiveManAt.Value.Split(','); if (kept.Length == 2 && int.TryParse(kept[0], out int kx) && int.TryParse(kept[1], out int ky)) { box.style.left = Mathf.Clamp(kx, 0f, Mathf.Max(0f, o.width - w)); box.style.top = Mathf.Clamp(ky, 0f, Mathf.Max(0f, o.height - h)); box.BringToFront(); return; } float x = o.xMax - w - 20f, y = o.yMin + 250f;  /* below the small pitches: over the middle it would cover the sign of a goal */ if (anchor.TryCast<FM.UI.FMPitchIndicator>() != null) { y = r.center.y - h / 2f; x = r.center.x < o.center.x ? r.xMax + 12f : r.xMin - w - 12f; } box.style.left = Mathf.Clamp(x, o.xMin + 8f, o.xMax - w - 8f) - o.xMin; box.style.top = Mathf.Clamp(y, o.yMin + 60f, o.yMax - h - 8f) - o.yMin; box.BringToFront();
        }
        public static void Close() { foreach (var x in values) { Asking.Drop(x.A); Asking.Drop(x.B); } values.Clear(); foreach (var q in new[] { rating, heat, along, across }) Asking.Drop(q); rating = heat = along = across = null; done = mapped = false; foreach (var k in known) Asking.Drop(k.Id); known.Clear(); for (int i = 0; i < 2; i++) { Asking.Drop(teams[i]); teams[i] = null; read[i] = false; } who?.Clear(); who = null; if (box != null) box.RemoveFromHierarchy(); box = stats = field = anchor = cross = back = ahead = null; stay = null; map = null; id = 0; }
        // A press on the photo of a player on a card or a shirt; what the game does with that press goes on as before.
        public static void Pointer(Vector2 screen, bool down, bool up)
        {
            if (!down && !up || !Core.Has("LiveMan") || Live.At == null) return; var p = Ui.ToPanel(screen); if (down) { downAt = p; return; } if (Vector2.Distance(downAt, p) > 8f) return; if (button != null && button.worldBound.Contains(p)) { Flip(); return; } if (!Core.LiveManOn.Value) return; if (box != null) { if (cross.worldBound.Contains(p)) { Close(); return; } if (back.worldBound.Contains(p)) { Turn(-1); return; } if (ahead.worldBound.Contains(p)) { Turn(1); return; } } Hit(p);
        }
        public static string Hit(Vector2 p)
        {
            if (box != null && box.worldBound.Contains(p)) return "on it"; var hit = Live.Page?.panel?.Pick(p); VisualElement card = null; for (var u = hit; u != null; u = u.hierarchy.parent) { if (u.TryCast<FM.UI.FMPitchIndicator>() != null || u.ClassListContains("streamed-object-list-item") && Under(u, "PlayersList")) { card = u; break; } }
            if (card == null) { return "no player there"; } long n = OwnPhoto.IdIn(card); if (n <= 0) return "nobody known"; if (box != null && n == id) { Close(); return "closed"; } anchor = card; want = n; if (box != null) { var a = card; long w = n; Close(); anchor = a; want = w; } return "asked for " + n;
        }
        public static string Do(string what) { if (what == "next") Turn(1); else if (what == "back") Turn(-1); else Flip(); return "ok"; }
        static bool Under(VisualElement e, string name) { for (var u = e.hierarchy.parent; u != null; u = u.hierarchy.parent) if (u.name == name) return true; return false; }
        public static string Dump() => "from=" + at?.name + " " + pre + man?.DataType?.Name + " id=" + id + " want=" + want + " box=" + (box != null) + " map=" + mapped + " on=" + Core.LiveManOn.Value + " button=" + button?.worldBound + " values=" + string.Join(" ", cells.Select(c => c.text));
    }

    // The match on one sheet when it is over: the score, who scored when, the best player and six figures. It lies over the report of the game and goes with a press beside it, on the cross or on going on.
    public static class FinalSheet
    {
        static readonly (string Name, string Path, string How, string Unit)[] Rows = { ("점유율", "TotalPossession", "0", "%"), ("슈팅", "TotalShots", "0", ""), ("유효 슈팅", "ShotsOnTarget", "0", ""), ("기대 득점", "ExpectedGoals", "0.00", ""), ("패스 성공", "PassCompletionPercentage", "0", "%"), ("코너킥", "Corners", "0", "") };
        class Event { public Asking.Q Kind, Time, Name; public bool Home; } class Team { public Asking.Q Name, Club, Score; public Label Says, Goals; public SIImage Logo; public VisualElement List; public bool Drawn; }
        static VisualElement veil, box, bars; static readonly Team[] teams = { new Team(), new Team() }; static readonly List<Event> events = new List<Event>(); static readonly List<(Asking.Q H, Asking.Q A, VisualElement Row, bool[] Done)> figures = new List<(Asking.Q, Asking.Q, VisualElement, bool[])>(); static Asking.Q homeList, awayList, bestNo, info; static Person best; static Label bestNo_, below; static float next, since; static bool shut; static VisualElement cross; static VisualElement page; static bool pressed; static string made;
        public static bool Shown => box != null;
        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.12f)) return; var p = on && Live.Page != null && Live.Page.name == "FullTimeTeamReport" ? Live.Page : null; if (p == null) { if (box != null) Undo(); shut = false; page = null; return; }
            if (page == null || page.Pointer != p.Pointer) { page = p; since = Time.realtimeSinceStartup; } var m = Live.Match; if (m == null || shut) return; if (box != null && made != Core.Marks) Undo(); if (box == null) { if (Time.realtimeSinceStartup - since < 0.6f) return; Make(root, m); } Fill();
        }
        static void Make(VisualElement root, TypedValue m)
        {
            Undo(); made = Core.Marks; bool who = Core.Has("SheetBest"), goals = Core.Has("SheetGoals"), stats = Core.Has("SheetStats"); since = Time.realtimeSinceStartup; veil = new VisualElement { name = "FMWindowsSheetVeil", pickingMode = PickingMode.Position }; var v = veil.style; v.position = Position.Absolute; v.left = 0; v.right = 0; v.top = 64; v.bottom = 0; v.backgroundColor = new Color(0f, 0f, 0f, 0.55f); v.alignItems = Align.Center; v.justifyContent = Justify.Center; root.Add(veil);
            box = Live.Plate("FMWindowsSheet", 16f); box.style.position = Position.Relative; box.style.width = stats ? 860 : 620; box.style.flexShrink = 0; Ui.Pad(box, 34, 24); veil.Add(box); below = Live.Say(box, "", 13, Live.Soft); below.style.alignSelf = Align.Center; below.style.marginBottom = 12; info = Asking.Ask(m, "Competition.Name");
            cross = new VisualElement { pickingMode = PickingMode.Position }; cross.style.position = Position.Absolute; cross.style.right = 12; cross.style.top = 12; cross.style.width = cross.style.height = 32; cross.style.alignItems = Align.Center; cross.style.justifyContent = Justify.Center; Live.Say(cross, "×", 22, Live.Soft); box.Add(cross);
            var top = Live.Box(true); top.style.alignItems = Align.FlexStart; box.Add(top); for (int i = 0; i < 2; i++)
            {
                bool home = i == 0; var t = teams[i]; string side = home ? "Home" : "Away"; var col = Live.Box(); col.style.flexGrow = 1; col.style.flexBasis = 0; col.style.alignItems = Align.Center; if (!home) { var mid = Live.Box(true); mid.style.height = 84; Ui.Pad(mid, 16, 0); teams[0].Goals = Live.Say(mid, "", 56, Live.Ink, true); Live.Say(mid, ":", 40, Live.Soft).style.marginLeft = 16; teams[1].Goals = Live.Say(mid, "", 56, Live.Ink, true); teams[1].Goals.style.marginLeft = 16; top.Add(mid); } top.Add(col);
                t.Logo = new SIImage { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit }; t.Logo.style.width = t.Logo.style.height = 72; col.Add(t.Logo); t.Says = Live.Say(col, "", 19, Live.Ink, true); t.Says.style.marginTop = 8; t.List = Live.Box(); t.List.style.alignItems = Align.Center; t.List.style.marginTop = 6; t.List.style.minHeight = goals ? 40 : 0; col.Add(t.List); t.Drawn = !goals;
                t.Name = Asking.Ask(m, side + "Team.Name"); t.Club = Asking.Ask(m, side + "Team.Club.UniqueId"); t.Score = Asking.Ask(m, "Match" + side + "Score");
            }
            var all = ("ShowAllEventTypes", TypedValue.Create(false)); if (goals) { homeList = Asking.Ask(m, "IncidentsHomeTeam", all); awayList = Asking.Ask(m, "IncidentsAwayTeam", all); } if (!who && !stats) return;
            var low = Live.Box(true); low.style.marginTop = 16; low.style.alignItems = Align.Stretch; low.style.justifyContent = Justify.Center; box.Add(low); if (who) { var card = Live.Box(); card.style.width = 210; card.style.alignItems = Align.Center; Ui.Pad(card, 14, 14); Ui.Radius(card, 12); Ui.Border(card, Theme.Line); card.style.marginRight = stats ? 28 : 0; low.Add(card); Live.Say(card, "경기 최우수 선수", 12.5f, Live.Soft).style.marginBottom = 10; best = new Person(110f, 15f, 14f); best.From(Live.At, m, "PlayerOfTheMatch"); card.Add(best.Frame); best.Name.style.marginTop = 9; best.Name.pickingMode = PickingMode.Ignore; best.Name.style.maxWidth = 180; card.Add(best.Name); bestNo_ = Live.Say(card, "", 14, Live.Soft); bestNo_.style.marginTop = 3; bestNo = Asking.Ask(m, "PlayerOfTheMatchRating"); } if (!stats) return;
            bars = Live.Box(); bars.style.flexGrow = 1; bars.style.justifyContent = Justify.SpaceBetween; low.Add(bars); var yes = ("isHomeTeam", TypedValue.Create(true)); var no = ("isHomeTeam", TypedValue.Create(false)); foreach (var r in Rows) { var row = Live.Box(); bars.Add(row); figures.Add((Asking.Ask(m, "Stats." + r.Path, yes), Asking.Ask(m, "Stats." + r.Path, no), row, new bool[1])); }
        }
        static void Fill()
        {
            float now = Time.realtimeSinceStartup; if (info != null && info.Come) { below.text = Finder.Plain(info.Text ?? ""); Asking.Drop(info); info = null; }
            foreach (var t in teams) { if (t.Name != null && t.Name.Come) { t.Says.text = Finder.Plain(t.Name.Text ?? ""); Asking.Drop(t.Name); t.Name = null; } if (t.Score != null && t.Score.Come) { t.Goals.text = Live.N(t.Score.N); Asking.Drop(t.Score); t.Score = null; } if (t.Club != null && t.Club.Come && t.Logo.layout.width > 1f) { if (!float.IsNaN(t.Club.N)) t.Logo.SetImage("club_" + (long)t.Club.N, null); Asking.Drop(t.Club); t.Club = null; } }
            if (homeList != null && homeList.Come) { Events(homeList, true); homeList = null; } if (awayList != null && awayList.Come) { Events(awayList, false); awayList = null; }
            for (int i = 0; i < 2; i++)
            {
                var t = teams[i]; if (t.Drawn || t.Score != null) continue; var mine = events.Where(e => e.Home == (i == 0)).ToList(); if (mine.Count == 0 || mine.Any(e => !e.Kind.Come || !e.Time.Come || !e.Name.Come)) continue; t.Drawn = true; int score = int.TryParse(t.Goals.text, out int g) ? g : 0;
                // 1 is a goal and 38 a yellow card. Of the other numbers only this is known: when they are just as many as the score still lacks, they are goals too (from the spot, or by the other side).
                var plain = mine.Where(e => e.Kind.Text == "1").ToList(); var rest = mine.Where(e => e.Kind.Text != "1" && e.Kind.Text != "38").ToList(); foreach (var e in rest) Core.L.LogInfo("incident " + e.Kind.Text + " " + Finder.Plain(e.Time.Text ?? "") + " " + Finder.Plain(e.Name.Text ?? "")); bool more = rest.Count > 0 && plain.Count + rest.Count == score;
                foreach (var e in mine) if (plain.Contains(e) || more && rest.Contains(e)) Live.Say(t.List, Finder.Plain(e.Name.Text ?? "") + "  " + Finder.Plain(e.Time.Text ?? ""), 13, Live.Soft);
            }
            best?.Tick(); if (bestNo != null && bestNo.Come) { if (!float.IsNaN(bestNo.N)) bestNo_.text = "평점 " + bestNo.N.ToString("0.0"); Asking.Drop(bestNo); bestNo = null; }
            for (int i = 0; i < figures.Count; i++)
            {
                var f = figures[i]; if (f.Done[0] || !f.H.Come || !f.A.Come) continue; f.Done[0] = true; float h = float.IsNaN(f.H.N) ? 0f : f.H.N, a = float.IsNaN(f.A.N) ? 0f : f.A.N, sum = h + a; var r = Rows[i]; var line = Live.Box(true); line.style.justifyContent = Justify.SpaceBetween; f.Row.Add(line); var x = Live.Say(line, h.ToString(r.How) + r.Unit, 14, h >= a ? Live.Ink : Live.Soft, h >= a); x.style.width = 70; Live.Say(line, r.Name, 12.5f, Live.Soft); var y = Live.Say(line, a.ToString(r.How) + r.Unit, 14, a >= h ? Live.Ink : Live.Soft, a >= h); y.style.width = 70; y.style.unityTextAlign = TextAnchor.MiddleRight;
                var both = Live.Box(true); both.style.marginTop = 4; both.style.marginBottom = 6; f.Row.Add(both); var l = Live.Bar(sum <= 0f ? 0f : h / sum, Theme.Accent, 7f, true); l.style.flexGrow = 1; l.style.flexBasis = 0; l.style.marginRight = 3; both.Add(l); var q = Live.Bar(sum <= 0f ? 0f : a / sum, Theme.Light ? new Color(0.80f, 0.42f, 0.10f) : new Color(1f, 0.66f, 0.30f), 7f); q.style.flexGrow = 1; q.style.flexBasis = 0; q.style.marginLeft = 3; both.Add(q);
            }
        }
        static void Events(Asking.Q list, bool home) { lists.Add(list); foreach (var v in Asking.Items(list)) events.Add(new Event { Home = home, Kind = Asking.Ask(v, "IncidentType"), Time = Asking.Ask(v, "TimeString"), Name = Asking.Ask(v, "Player.Name") }); } static readonly List<Asking.Q> lists = new List<Asking.Q>();
        static void Undo() { foreach (var t in teams) { Asking.Drop(t.Name); Asking.Drop(t.Club); Asking.Drop(t.Score); t.Name = t.Club = t.Score = null; } foreach (var e in events) { Asking.Drop(e.Kind); Asking.Drop(e.Time); Asking.Drop(e.Name); } events.Clear(); Asking.Drop(lists); foreach (var f in figures) { Asking.Drop(f.H); Asking.Drop(f.A); } figures.Clear(); foreach (var q in new[] { homeList, awayList, bestNo, info }) Asking.Drop(q); homeList = awayList = bestNo = info = null; best?.Clear(); best = null; if (veil != null) veil.RemoveFromHierarchy(); veil = box = bars = cross = null; }
        public static void Shut() { Undo(); shut = true; }
        public static bool Pointer(Vector2 screen, bool down, bool up)
        {
            if (box == null) { pressed = false; return false; } var p = Ui.ToPanel(screen); if (!veil.worldBound.Contains(p)) return false; if (down) pressed = true; if (up && pressed) { pressed = false; if (cross.worldBound.Contains(p) || !box.worldBound.Contains(p)) Shut(); } return down || up;
        }
        public static void Again() { shut = false; }
    }
}
