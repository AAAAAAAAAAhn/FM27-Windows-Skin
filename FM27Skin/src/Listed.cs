using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Lists of players and staff that show only names (recruitment, transfers, shortlists, reports in messages) get a small photo before each name.
    // Lists in which the game draws a photo itself are left alone.
    public static class Listed
    {
        const float Size = 32f, Least = 22f;
        class Row { public VisualElement Cell, Frame, Stand; public TextElement Name; public SIImage Photo; public string For; public Asking.Q Q, Made; public long Id = -1, Shown = -1; public float Since, Again; public int Tries; public float Born; public VisualElement Line, Sign, Column; public bool New; public float K = 1f, Room, Size; public string Fit; }
        static readonly Dictionary<IntPtr, Row> rows = new Dictionary<IntPtr, Row>(); static readonly HashSet<IntPtr> theirs = new HashSet<IntPtr>(), seen = new HashSet<IntPtr>(); static float next, scan, busy, forget; static IntPtr front;

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; var m = UnityEngine.InputSystem.Mouse.current; if (m != null && (m.leftButton.isPressed || m.scroll.ReadValue().y != 0f)) busy = now + 2.5f; if (now < next) return; next = now + 0.12f; var page = on ? root : null; if (page == null || page.panel == null) { if (rows.Count > 0) Clear(); return; }
            // Looking through the whole page takes a few milliseconds, so it is done often only for a moment after the page or the player has done something.
            var body = Look.Up(root, "ReportBody"); var top = body == null || body.hierarchy.childCount == 0 ? IntPtr.Zero : body.hierarchy[body.hierarchy.childCount - 1].Pointer; if (top != front) { front = top; busy = now + 5f; }
            if (now > scan) { scan = now + (now < busy ? 0.4f : 2f); if (now > forget) { forget = now + 15f; seen.Clear(); } if (Scan(page)) busy = Mathf.Max(busy, now + 1f); } int asks = 0; foreach (var r in rows.Values) if (r.Cell.panel != null) Show(r, now, ref asks);
        }
        static bool Scan(VisualElement page)
        {
            List<IntPtr> gone = null; foreach (var k in rows) if (k.Value.Cell.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Drop(rows[k]); rows.Remove(k); }
            // In some lists the game's own photo comes a moment after the name; then ours goes again.
            float now = Time.realtimeSinceStartup; gone = null; foreach (var k in rows) if (now - k.Value.Born < 8f && Theirs(k.Value.Line)) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Drop(rows[k]); rows.Remove(k); if (theirs.Count > 2000) theirs.Clear(); theirs.Add(k); }
            // Every name of a person has the same small sign before it, whatever the list is made of.
            var l = UQueryExtensions.Query(page, (string)null, "ui-concepts-object-preview_small").ToList(); int made = 0;
            for (int i = 0; i < l.Count && made < 8; i++)
            {
                if (seen.Contains(l[i].Pointer)) continue; VisualElement sign = l[i], cell = sign.hierarchy.parent; for (int up = 0; up < 9 && cell != null && cell.Q("primary-text", (string)null) == null; up++) { if (cell.ClassListContains("streamed-table__cell")) cell = null; else { sign = cell; cell = cell.hierarchy.parent; } } if (cell == null) { if (Up(sign, "streamed-table__row") == null) seen.Add(l[i].Pointer); continue; } if (rows.ContainsKey(cell.Pointer) || theirs.Contains(cell.Pointer)) { seen.Add(l[i].Pointer); continue; } var line = Up(cell, "streamed-table__row"); if (line == null || Theirs(line)) continue;
                // One photo in a line: that of the first person. The same place can hold a player or somebody else, so there may be two in it.
                var other = line.Q("FMWindowsListed", (string)null); if (other != null && Up(other, "streamed-table__cell")?.Pointer != Up(cell, "streamed-table__cell")?.Pointer) continue;
                var name = cell.Q("primary-text", (string)null)?.TryCast<TextElement>(); if (name == null) continue; made++; Add(cell, cell.hierarchy.IndexOf(sign), name, line, now); seen.Add(l[i].Pointer);
            }
            // The scouts and what they are assigned to: the name stands above the job, without that sign.
            var scouts = page.Q("RecruitmentScoutAssignmentsCard", (string)null); if (scouts == null) return made > 0;
            l = UQueryExtensions.Query(scouts, "data_display-cell-combo_cell-default-type-ico-icon-size-large-orientation-vertical-combo-1-cell-1-string", (string)null).ToList();
            for (int i = 0; i < l.Count && made < 8; i++)
            {
                var cell = l[i]; if (rows.ContainsKey(cell.Pointer)) continue; var line = Up(cell, "streamed-table__row"); var name = cell.Q("primary-text", (string)null)?.TryCast<TextElement>(); if (line == null || name == null || Theirs(line)) continue;
                made++; Add(cell, 0, name, line, now); cell.style.flexDirection = FlexDirection.Row;
            }
            return made > 0;
        }
        static void Add(VisualElement cell, int at, TextElement name, VisualElement line, float now)
        {
            var r = new Row { Cell = cell, Name = name, Line = line, Born = now };
            r.Frame = new VisualElement { name = "FMWindowsListed", pickingMode = PickingMode.Ignore }; // The photo keeps to the height the line has, so that no list grows longer.
            float high = line.layout.height, side = high > 20f ? Mathf.Clamp(Mathf.Floor(high - 4f), Least, Size) : Least; var s = r.Frame.style; var room = Up(cell, "streamed-table__cell"); bool tight = room != null && room.layout.width > 1f && room.layout.width < 165f; if (tight) side = Least; s.width = side; s.height = side; s.flexShrink = 0; s.marginRight = tight ? 2 : 6; s.marginTop = s.marginBottom = 0;
            r.Stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(r.Stand); r.Stand.style.backgroundImage = new StyleBackground(Ui.Raw("person.png")); r.Stand.style.unityBackgroundImageTintColor = new Color(0.07f, 0.07f, 0.08f, 1f); r.Stand.style.opacity = 0; r.Frame.Add(r.Stand);
            r.Photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(r.Photo); r.Photo.scaleMode = ScaleMode.ScaleToFit; r.Photo.style.opacity = 0; r.Frame.Add(r.Photo); cell.hierarchy.Insert(at, r.Frame); cell.style.alignItems = Align.Center; r.Column = room; if (tight && at + 1 < cell.hierarchy.childCount - 1) { r.Sign = cell.hierarchy[at + 1]; r.Sign.style.marginLeft = -2; r.Sign.style.marginRight = 0; } rows[cell.Pointer] = r;
        }
        static bool Theirs(VisualElement line) => line.Q("PersonImage", (string)null) != null || line.Q("FMWindowsCard", (string)null) != null;
        static VisualElement Up(VisualElement e, string kind) { while (e != null && !e.ClassListContains(kind)) e = e.hierarchy.parent; return e; }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }
        static void Show(Row r, float now, ref int asks)
        {
            // The list uses a line again for another player when it is scrolled.
            string n = r.Name.text ?? ""; Fit(r, n); if (n != r.For) { r.For = n; Asking.Drop(r.Q); Asking.Drop(r.Made); r.Q = r.Made = null; r.Id = r.Shown = -1; r.Tries = 0; r.Since = now; r.Again = now + 0.1f; try { r.Photo.ClearImage(); } catch { } r.Photo.style.opacity = 0; r.Stand.style.opacity = 0; }
            if (r.Q != null && (r.Q.Text != null || now - r.Since > 1.5f)) { if (double.TryParse(r.Q.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f)) r.Id = (long)f; Asking.Drop(r.Q); r.Q = null; r.Again = now + 1f; }
            if (r.Q == null && r.Id <= 0 && r.Tries < 5 && now > r.Again && n != "" && asks < 5) { asks++; r.Tries++; r.Since = now; var who = Own(r); if (who != null) { r.Q = Asking.Ask(r.Name, who, "UniqueId"); Asking.Drop(r.Made); r.Made = Asking.Ask(r.Name, who, "Regenerated"); } else r.Again = now + 0.5f; }
            // People the game has made up itself (young players, staff) have their pictures under another name.
            if (r.Id > 0 && r.Id != r.Shown && r.Photo.layout.width > 1f && (r.Made?.Text != null || now - r.Since > 1.5f)) { r.Shown = r.Id; r.Since = now; r.New = Newgen.Yes(r.Made?.Text); Asking.Drop(r.Made); r.Made = null; r.Photo.SetImage(Newgen.Picture(r.Id, r.New), null); }
            bool has = r.Id > 0 && Asking.Drawn(r.Photo); float a = has ? 1f : 0f, b = !has && n != "" && now - r.Since > 0.8f ? 1f : 0f; if (r.Photo.style.opacity.value != a) r.Photo.style.opacity = a; if (r.Stand.style.opacity.value != b) r.Stand.style.opacity = b;
        }
        // The photo takes room from the name: one that no longer fits is written a little smaller instead of being cut.
        static float Wide(Row r) => r.Name.MeasureTextSize(r.Name.text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
        static void Fit(Row r, string n)
        {
            if (r.Column == null || n == "" || !(r.Name.contentRect.width > 4f)) return; float room = r.Column.worldBound.xMax - r.Name.worldBound.xMin; if (!(room > 20f)) return;
            if (n == r.Fit && Mathf.Abs(room - r.Room) < 1f) { if (r.K < 1f && r.K > 0.865f && Wide(r) > r.Name.contentRect.width + 0.3f) { r.K = Mathf.Max(0.86f, r.K - 0.03f); r.Name.style.fontSize = r.Size * r.K; } return; }   // letters grow in steps, so one step may not have been enough
            // Measured at the size the game gives it: a line used again for another name goes back to that first.
            if (r.K < 1f) { r.K = 1f; r.Name.style.fontSize = StyleKeyword.Null; r.Fit = null; return; }
            float need = Wide(r), size = r.Name.resolvedStyle.fontSize, has = r.Name.contentRect.width; if (!(need > 4f) || !(size > 4f)) return;
            r.Fit = n; r.Room = room; if (need < has + 0.8f) return; r.K = Mathf.Max(0.86f, (has - 0.5f) / need); r.Size = size; r.Name.style.fontSize = size * r.K;
        }
        // The player of this line, not the sender of the message, who is known further out.
        static SI.Core.TypedValue Own(Row r) { foreach (string w in Numbers.Who(r.Name)) if (w != "NPC") return Asking.Source(r.Name, w); return null; }
        static void Drop(Row r) { Asking.Drop(r.Q); Asking.Drop(r.Made); try { r.Photo.ClearImage(); r.Frame.RemoveFromHierarchy(); r.Cell.style.alignItems = StyleKeyword.Null; if (r.K < 1f) r.Name.style.fontSize = StyleKeyword.Null; if (r.Sign != null) r.Sign.style.marginLeft = r.Sign.style.marginRight = StyleKeyword.Null; r.Cell.style.flexDirection = StyleKeyword.Null; } catch { } }
        static void Clear() { foreach (var r in rows.Values) Drop(r); rows.Clear(); theirs.Clear(); seen.Clear(); }
        static string Drew(SIImage p) { var bg = p.resolvedStyle.backgroundImage; string n = p.image != null ? p.image.name : p.sprite != null ? p.sprite.name : bg.texture != null ? bg.texture.name : bg.sprite != null ? bg.sprite.name : "-"; return n.Replace(' ', '_'); }
        public static string Dump() { string w = ""; foreach (var r in rows.Values) w += Finder.Plain(r.For ?? "") + " id " + r.Id + (r.New ? " new" : "") + " name x" + r.K.ToString("0.00") + " in " + r.Room.ToString("0") + (r.Name.panel == null ? "" : " has " + r.Name.contentRect.width.ToString("0") + " wants " + Wide(r).ToString("0")) + " picture " + Asking.Drawn(r.Photo) + " shows " + Drew(r.Photo) + " of " + string.Join(",", Numbers.Who(r.Name)) + "\n"; return w; }
    }
}
