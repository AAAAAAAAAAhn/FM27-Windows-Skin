using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // A window with the own team at a glance: every player as a dot by age or matches and rating, who leads in what, and who stays in the next three seasons by contract.
    public static partial class SquadBoard
    {
        static readonly string[] Pages = { "한눈에", "3년 계획" }, Axes = { "나이와 평점", "출전 경기와 평점" }, Lines = { "골키퍼", "수비수", "미드필더", "공격수" };
        // Rows of the plan: the name and which best positions belong to it.
        static readonly string[] Places = { "골키퍼", "오른쪽 수비", "중앙 수비", "왼쪽 수비", "수비형 미드필더", "중앙 미드필더", "오른쪽 측면", "공격형 미드필더", "왼쪽 측면", "스트라이커" };
        static Scrolled roll; static int last = -1; static float from; static Win win; static VisualElement body, page, plot, over; static Label tip; static int at, axis, turn = -1; static string look; static float next; static readonly List<(VisualElement E, Action Do)> hits = new List<(VisualElement, Action)>(); static VisualElement down; static readonly List<(VisualElement E, Roster.Man M)> dots = new List<(VisualElement, Roster.Man)>();
        public static bool Shown => win != null && !win.Min;
        static Color Ink => Theme.C(Color.white); static Color Soft => Theme.C(new Color(0.68f, 0.76f, 0.87f, 1f)); static Color Plate => Theme.Light ? new Color(1f, 1f, 1f, 0.72f) : new Color(1f, 1f, 1f, 0.055f);
        // Keepers, defence, midfield, attack. Told apart by eyes of every kind, on dark and on light.
        static Color Tone(int line) => Theme.Light ? new[] { new Color(0.55f, 0.36f, 0f), new Color(0.05f, 0.42f, 0.80f), new Color(0.03f, 0.50f, 0.36f), new Color(0.80f, 0.20f, 0.33f) }[line] : new[] { new Color(0.95f, 0.76f, 0.26f), new Color(0.35f, 0.65f, 1f), new Color(0.26f, 0.78f, 0.58f), new Color(1f, 0.47f, 0.52f) }[line];

        // An app of its own in the start menu. The title of its window says which page is open.
        public const string Called = "시즌 리포트";
        static void Head() { string t = Called + " - " + (at < Pages.Length ? Pages[at] : Now?.Name ?? ""); if (win == null || win.Title == t) return; win.Title = win.Text.text = t; }
        public static void Open()
        {
            if (win == null) { body = new VisualElement { name = "FMWindowsSquad" }; body.style.flexGrow = 1; win = Windows.Open(Called, body, new Vector2(1180f, 700f), s => Ui.Img("b_season.png", s), () => { win = null; body = page = plot = over = null; hits.Clear(); dots.Clear(); roll = null; Forget(); }); if (win == null) return; turn = -1; }
            win.Min = false; Windows.Front(win); Windows.Focus = win; Windows.Apply(win); Bar.Dirty();
        }
        public static void Close() { if (win != null) Windows.Close(win); }
        public static void Tick(bool on)
        {
            if (win == null) return; if (!on) { Close(); return; } Windows.Keep(win); if (win.Min) return; Roster.Want(); Hover(); if (roll != null && Mouse.current != null) { var p = Ui.ToPanel(Mouse.current.position.ReadValue()); roll.Tick(Mine(p), p); } if (Mouse.current != null) { var p = Ui.ToPanel(Mouse.current.position.ReadValue()); Links(p, Mine(p)); } float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.2f;
            int marks = Sheets.Count; if (turn != Roster.Turn && Roster.Ready) Forget(); if (Going() | turn != Roster.Turn | look != Theme.Seal | page == null | seen != marks) { if (seen != marks && at >= Pages.Length + marks) at = 0; seen = marks; look = Theme.Seal; turn = Roster.Ready ? Roster.Turn : -1; Fill(); }
        }
        // ---- pressed
        static bool Mine(Vector2 p) { if (!Shown || win.Frame.panel == null || Desk.MenuOpen || !win.Frame.worldBound.Contains(p)) return false; for (var e = win.Frame.panel.Pick(p); e != null; e = e.hierarchy.parent) if (e.Pointer == win.Frame.Pointer) return !win.Grip.worldBound.Contains(p); return false; }
        public static void Pointer(Vector2 screen, bool pressed, bool released)
        {
            if (win == null || !pressed && !released) return; var p = Ui.ToPanel(screen); if (pressed && roll != null && Mine(p) && roll.Press(p)) { down = null; return; } var hit = Mine(p) ? hits.FindLast(h => h.E.worldBound.Contains(p) && Scrolled.Seen(h.E, p)) : default; if (pressed) down = hit.E; if (!released) return; var was = down; down = null; if (hit.E != null && was != null && hit.E.Pointer == was.Pointer) hit.Do();
        }
        public static string Press(string text) { if (text.StartsWith("+")) { pretend = int.Parse(text.Substring(1)); Fill(); return "seasons +" + pretend; } if (int.TryParse(text, out int to)) { roll?.To(to); return "at " + to; } if (text == "x") { Close(); return "closed"; } var h = hits.Find(x => (UiFind.Text(x.E) ?? "").Contains(text)); if (h.E == null) return "not there"; h.Do(); return "done"; }
        static void Hover()
        {
            if (at != 0 || tip == null || dots.Count == 0) return; var m = Mouse.current; if (m == null) return; var s = m.position.ReadValue(); var p = Ui.ToPanel(s); Roster.Man best = null; VisualElement el = null; float near = 18f;
            if (Mine(p)) foreach (var d in dots) { float far = Vector2.Distance(d.E.worldBound.center, p); if (far < near) { near = far; best = d.M; el = d.E; } } if (el?.Pointer == over?.Pointer) return; if (over != null) over.style.scale = new StyleScale(new Scale(Vector3.one)); over = el; if (el != null) { el.style.scale = new StyleScale(new Scale(new Vector3(1.45f, 1.45f, 1f))); el.BringToFront(); }
            tip.text = best == null ? "점에 마우스를 올리면 자세히 나옵니다. 누르면 그 선수의 화면이 열립니다." : best.Name + ", " + best.Age + "세, " + best.Place + ", 평점 " + best.Rating.ToString("0.00") + ", " + best.Games + "경기 " + best.Goals + "골 " + best.Assists + "도움";
        }
        // ---- drawn
        static VisualElement Box(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static Label Say(VisualElement into, string t, float size, Color c, bool bold = false) { var l = Ui.Text(t, size); var s = l.style; s.color = c; s.flexShrink = 0; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0; into.Add(l); Css.Apply(l, bold); return l; }
        static VisualElement Button(VisualElement into, string t, bool on, Action act) { var e = Box(); e.pickingMode = PickingMode.Position; var q = e.style; q.height = 32; q.justifyContent = Justify.Center; q.alignItems = Align.Center; q.marginRight = 8; q.flexShrink = 0; Ui.Pad(e, 14, 0); Ui.Radius(e, 8); Ui.Border(e, on ? Theme.Accent : Theme.Line); q.backgroundColor = Plate; if (on) q.borderBottomWidth = 3; Say(e, t, 13, on ? Ink : Soft, on); into.Add(e); hits.Add((e, act)); return e; }
        static void Fill()
        {
            Head(); whole = Now == null || Whole(Now); hits.Clear(); links.Clear(); lit = -1; dots.Clear(); over = null; tip = null; Faceless(); float kept = roll != null && last == at ? roll.At : 0f; last = at; from = kept; roll = null; body.Clear(); page = Box(); page.style.flexGrow = 1; Ui.Pad(page, 26, 18); body.Add(page);
            var top = Box(true); top.style.marginBottom = 16; top.style.flexShrink = 0; top.style.flexWrap = Wrap.Wrap; page.Add(top); for (int i = 0; i < Pages.Length; i++) { int k = i; Button(top, Pages[i], at == i, () => { at = k; Fill(); }); } var extra = Sheets; for (int i = 0; i < extra.Count; i++) { int k = i + Pages.Length; Button(top, extra[i].Name, at == k, () => { at = k; Fill(); }); }
            if (!Roster.Ready) { Say(page, "선수단을 읽는 중입니다.", 15, Soft); return; } if (at == 0) { var gap = Box(); gap.style.flexGrow = 1; top.Add(gap); for (int i = 0; i < Axes.Length; i++) { int k = i; Button(top, Axes[i], axis == i, () => { axis = k; Fill(); }); } Glance(); } else if (at == 1) Plan(); else Now?.Draw();
        }
        static int Line(Roster.Man m) { string p = m.Place; return p.StartsWith("GK") ? 0 : p.StartsWith("D ") || p.StartsWith("D/") || p.StartsWith("WB") ? 1 : p.StartsWith("DM") || p.StartsWith("M ") || p.StartsWith("M(") ? 2 : 3; }
        static void Glance()
        {
            var row = Box(true); row.style.flexGrow = 1; row.style.alignItems = Align.Stretch; page.Add(row); var left = Box(); left.style.flexGrow = 1; left.style.flexBasis = 0; left.style.marginRight = 22; row.Add(left);
            var key = Box(true); key.style.marginBottom = 8; key.style.flexShrink = 0; left.Add(key); for (int i = 0; i < 4; i++) { var d = Box(); d.style.width = d.style.height = 11; Ui.Radius(d, 5.5f); d.style.backgroundColor = Tone(i); d.style.marginRight = 6; key.Add(d); Say(key, Lines[i], 12.5f, Soft).style.marginRight = 16; }
            plot = Box(); plot.style.flexGrow = 1; plot.style.marginLeft = 42; plot.style.marginBottom = 30; left.Add(plot); tip = Say(left, "", 13.5f, Ink); tip.style.height = 22; over = null; Dots(); tip.text = "점에 마우스를 올리면 자세히 나옵니다. 누르면 그 선수의 화면이 열립니다.";
            var card = Box(); card.style.width = 330; card.style.flexShrink = 0; Ui.Pad(card, 20, 16); Ui.Radius(card, 10); Ui.Border(card, Theme.Line); card.style.backgroundColor = Plate; row.Add(card); Say(card, "팀 안의 순위", 16, Ink, true).style.marginBottom = 10;
            var men = Roster.Men; void Lead(string what, Func<Roster.Man, float> by, Func<Roster.Man, string> says, bool least = false) { var l = men.Where(m => by(m) > 0f).ToList(); if (l.Count == 0) return; var b = least ? l.OrderBy(by).First() : l.OrderByDescending(by).First(); Pair(card, what, b.Name, says(b), b); }
            var all = men; men = all.Where(m => !m.Out).ToList();  // a player on loan has his games for the other club
            float played = men.Count == 0 ? 0f : men.Max(m => m.Games) * 0.25f; Lead("최고 평점", m => m.Games >= played ? m.Rating : 0f, m => m.Rating.ToString("0.00")); Lead("최다 득점", m => m.Goals, m => m.Goals + "골"); Lead("최다 도움", m => m.Assists, m => m.Assists + "개"); Lead("가장 많이 출전", m => m.Games, m => m.Games + "경기"); men = all; Lead("가장 어린 선수", m => m.Age, m => m.Age + "세", true); Lead("가장 나이 많은 선수", m => m.Age, m => m.Age + "세");
            var aged = men.Where(m => m.Age > 0f).ToList(); if (aged.Count > 0) Pair(card, "평균 나이", "", aged.Average(m => m.Age).ToString("0.0") + "세", null); Pair(card, "선수", "", men.Count(m => m.Id > 0) + "명", null);
        }
        static void Pair(VisualElement into, string a, string b, string c, Roster.Man m)
        {
            var r = Box(true); r.style.height = 40; r.style.borderBottomWidth = 1; r.style.borderBottomColor = Theme.Line; into.Add(r); Say(r, a, 13, Soft).style.flexGrow = 1; if (b != "") { var n = Say(r, b, 13, Ink); if (m != null) links.Add((n, r, Ink)); n.style.flexShrink = 1; n.style.overflow = Overflow.Hidden; n.style.textOverflow = TextOverflow.Ellipsis; n.style.whiteSpace = WhiteSpace.NoWrap; } var v = Say(r, c, 14, Theme.Light ? Attr.Deep(Theme.Accent) : new Color(0.55f, 0.78f, 1f), true); v.style.marginLeft = 10; if (m != null) { r.pickingMode = PickingMode.Position; hits.Add((r, () => Go(m))); }
        }
        static void Go(Roster.Man m) => Finder.Open(m.Raw, () => { });
        static void Dots()
        {
            var men = Roster.Men.Where(m => m.Rating > 1f && m.Id > 0 && !m.Out).ToList(); if (men.Count == 0) { Say(plot, "이번 시즌 평점이 있는 선수가 아직 없습니다.", 14, Soft); return; } Func<Roster.Man, float> x = m => axis == 0 ? m.Age : m.Games;
            float lo = Mathf.Floor(men.Min(m => m.Rating) * 5f - 0.2f) / 5f, hi = Mathf.Ceil(men.Max(m => m.Rating) * 5f + 0.2f) / 5f, l = axis == 0 ? men.Min(x) - 1f : 0f, r = men.Max(x) + 1f; float X(float v) => (v - l) / (r - l) * 100f; float Y(float v) => 100f - (v - lo) / (hi - lo) * 100f;
            VisualElement Rule(float left, float top, bool flat, float strong) { var e = Box(); var s = e.style; s.position = Position.Absolute; if (flat) { s.left = 0; s.right = 0; s.height = 1; s.top = new Length(top, LengthUnit.Percent); } else { s.top = 0; s.bottom = 0; s.width = 1; s.left = new Length(left, LengthUnit.Percent); } var c = Soft; c.a = strong; s.backgroundColor = c; plot.Add(e); return e; }
            for (float v = lo; v < hi + 0.01f; v += 0.2f) { Rule(0, Y(v), true, v < lo + 0.01f ? 0.5f : 0.13f); var t = Say(plot, v.ToString("0.0"), 12, Soft); t.style.position = Position.Absolute; t.style.left = -36; t.style.top = new Length(Y(v), LengthUnit.Percent); t.style.marginTop = -8; }
            int step = axis == 0 ? 2 : r > 40f ? 10 : 5; for (int v = Mathf.CeilToInt(l / step) * step; v <= r; v += step) { var t = Say(plot, v.ToString(), 12, Soft); t.style.position = Position.Absolute; t.style.left = new Length(X(v), LengthUnit.Percent); t.style.bottom = -20; t.style.width = 40; t.style.marginLeft = -20; t.style.unityTextAlign = TextAnchor.MiddleCenter; }
            var unit = Say(plot, axis == 0 ? "나이" : "출전 경기", 12, Soft); unit.style.position = Position.Absolute; unit.style.right = 0; unit.style.bottom = 6; float mean = men.Average(m => m.Rating); var mid = Rule(0, Y(mean), true, 0f); mid.style.backgroundColor = new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.65f); var ml = Say(plot, "평균 " + mean.ToString("0.00"), 12, Soft); ml.style.position = Position.Absolute; if (men.Exists(m => X(x(m)) > 88f && Mathf.Abs(Y(m.Rating) - Y(mean) + 1.6f) < 4f)) ml.style.left = 6; else ml.style.right = 0; ml.style.top = new Length(Y(mean), LengthUnit.Percent); ml.style.marginTop = -17;
            var named = new HashSet<long>(men.OrderByDescending(m => m.Rating).Take(4).Select(m => m.Id)); var edge = Theme.Light ? new Color(0.96f, 0.98f, 1f) : new Color(0.08f, 0.10f, 0.15f); var used = new List<Vector3>();
            foreach (var m in men.OrderBy(m => m.Rating))
            {
                var d = Box(); d.pickingMode = PickingMode.Position; var s = d.style; s.position = Position.Absolute; s.width = s.height = 16; s.marginLeft = s.marginTop = -8; s.left = new Length(X(x(m)), LengthUnit.Percent); s.top = new Length(Y(m.Rating), LengthUnit.Percent); Ui.Radius(d, 8); s.backgroundColor = Tone(Line(m)); s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 2; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = edge; plot.Add(d); dots.Add((d, m)); hits.Add((d, () => Go(m)));
            }
            // A name stands right or left of its dot, where it covers no other dot and no other name; with no such place it is left out. All in percent of the picture.
            bool Free(float a, float b, float y, Roster.Man own) => a >= 0f && b <= 100f && !men.Exists(o => o != own && X(x(o)) > a - 1.3f && X(x(o)) < b + 1.3f && Mathf.Abs(Y(o.Rating) - y) < 3.4f) && !used.Exists(u => u.x < b && u.y > a && Mathf.Abs(u.z - y) < 3.4f);
            foreach (var m in men.Where(o => named.Contains(o.Id)).OrderByDescending(o => o.Rating))
            {
                float at = X(x(m)), y = Y(m.Rating), wide = m.Name.Length * 1.75f + 2f; bool right = Free(at + 1.3f, at + wide, y, m); if (!right && !Free(at - wide, at - 1.3f, y, m)) continue; used.Add(right ? new Vector3(at, at + wide, y) : new Vector3(at - wide, at, y));
                var t = Say(plot, m.Name, 12, Ink); t.style.position = Position.Absolute; t.style.top = new Length(y, LengthUnit.Percent); t.style.marginTop = -8; if (right) { t.style.left = new Length(at, LengthUnit.Percent); t.style.marginLeft = 13; } else { t.style.right = new Length(100f - at, LengthUnit.Percent); t.style.marginRight = 13; }
            }
        }
        // ---- three seasons
        static int Place(Roster.Man m)
        {
            string p = m.Place; if (p.StartsWith("GK")) return 0; int o = p.IndexOf('('); string part = (o < 0 ? p : p.Substring(0, o)).Trim(), side = o < 0 ? "C" : p.Substring(o + 1); bool r = side.StartsWith("R"), l = side.StartsWith("L"); if (part.StartsWith("ST")) return 9; if (part.StartsWith("DM")) return 4;
            if (part.StartsWith("D") || part.StartsWith("WB")) return r ? 1 : l ? 3 : 2; if (part.StartsWith("AM") || part.EndsWith("AM")) return r ? 6 : l ? 8 : 7; return r ? 6 : l ? 8 : 5;
        }
        static void Plan()
        {
            var day = Roster.Today ?? System.DateTime.Now; int first = day.Month >= 7 ? day.Year + 1 : day.Year; var men = Roster.Men.Where(m => m.Id > 0).ToList(); var ends = new System.DateTime[3]; for (int k = 0; k < 3; k++) ends[k] = new System.DateTime(first + k, 7, 1);  // where the contract reaches beyond this day, the player is there in that season
            Say(page, "계약만 보고 채웁니다. 임대 나간 선수도 돌아오는 것으로 봅니다. 줄이 그어진 선수는 그 시즌이 오기 전에 계약이 끝납니다. 이름을 누르면 그 선수의 화면이 열립니다.", 13, Soft).style.marginBottom = 12;
            var grid = Box(); grid.style.flexGrow = 1; page.Add(grid); var head = Box(true); head.style.height = 30; head.style.flexShrink = 0; head.style.borderBottomWidth = 1; head.style.borderBottomColor = Theme.Line; grid.Add(head); Cell(head, "", true); var gaps = new int[3];
            var heads = new Label[3]; for (int k = 0; k < 3; k++) { var c = Cell(head, null, false); c.style.flexDirection = FlexDirection.Row; Say(c, (first + k) + "/" + ((first + k + 1) % 100).ToString("00") + " 시즌", 14, Ink, true); heads[k] = Say(c, "", 12.5f, Soft); heads[k].style.marginLeft = 10; }
            for (int i = 0; i < Places.Length; i++)
            {
                var here = men.Where(m => Place(m) == i).OrderByDescending(m => m.Games).ToList(); var r = Box(true); r.style.flexGrow = 1; r.style.flexBasis = 0; r.style.minHeight = 34; r.style.borderBottomWidth = 1; r.style.borderBottomColor = Theme.Line; if (i % 2 == 1) r.style.backgroundColor = Plate; grid.Add(r); Cell(r, Places[i], true);
                for (int k = 0; k < 3; k++)
                {
                    var c = Cell(r, null, false); c.style.flexDirection = FlexDirection.Row; c.style.flexWrap = Wrap.Wrap; c.style.alignContent = Align.Center; int stay = 0; foreach (var m in here)
                    {
                        bool there = m.Ends == null || m.Ends.Value > ends[k], before = k == 0 || m.Ends == null || m.Ends.Value > ends[k - 1]; if (!there && !before) continue; if (there) stay++; var t = Say(c, there ? m.Name : "<s>" + m.Name + "</s>", 12.5f, there ? Ink : Theme.Light ? new Color(0.72f, 0.16f, 0.16f) : new Color(1f, 0.52f, 0.50f)); t.enableRichText = true; t.pickingMode = PickingMode.Position; t.style.marginRight = 12; hits.Add((t, () => Go(m))); links.Add((t, t, t.style.color.value));
                    }
                    if (stay > 0) continue; gaps[k]++; var no = Say(c, "빈자리", 12, Theme.Light ? new Color(0.62f, 0.32f, 0f) : new Color(1f, 0.74f, 0.36f), true); Ui.Pad(no, 7, 1); Ui.Radius(no, 5); Ui.Border(no, no.style.color.value);
                }
            }
            for (int k = 0; k < 3; k++) heads[k].text = men.Count(m => m.Ends == null || m.Ends.Value > ends[k]) + "명 남음, " + (gaps[k] == 0 ? "빈자리 없음" : "빈자리 " + gaps[k] + "곳");
        }
        static VisualElement Cell(VisualElement row, string t, bool name) { var c = Box(); if (name) { c.style.width = 130; c.style.flexShrink = 0; } else { c.style.flexGrow = 1; c.style.flexBasis = 0; } c.style.justifyContent = name ? Justify.Center : Justify.FlexStart; c.style.paddingLeft = 8; c.style.alignItems = name ? Align.FlexStart : Align.Center; if (t != null) Say(c, t, 13, Soft); row.Add(c); return c; }
    }
}
