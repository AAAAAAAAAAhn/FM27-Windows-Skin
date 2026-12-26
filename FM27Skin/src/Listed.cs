using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Messages: lists of players inside a message (a recruitment focus, a scout's report) show a small photo before each name.
    public static class Listed
    {
        const float Size = 32f;
        class Row { public VisualElement Cell, Frame, Stand; public TextElement Name; public SIImage Photo; public string For; public Asking.Q Q; public long Id = -1, Shown = -1; public float Since, Again; public int Tries; }
        static readonly Dictionary<IntPtr, Row> rows = new Dictionary<IntPtr, Row>(); static float next, scan;

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.12f; var page = on ? Look.Up(root, "PortalMessagesTool") : null; if (page == null) { if (rows.Count > 0) Clear(); return; }
            if (now > scan) { scan = now + 0.4f; Scan(page); } int asks = 0; foreach (var r in rows.Values) if (r.Cell.panel != null) Show(r, now, ref asks);
        }
        static void Scan(VisualElement page)
        {
            List<IntPtr> gone = null; foreach (var k in rows) if (k.Value.Cell.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Drop(rows[k]); rows.Remove(k); }
            var l = UQueryExtensions.Query(page, "player-name-button-template", (string)null).ToList(); int made = 0;
            for (int i = 0; i < l.Count && made < 8; i++)
            {
                var cell = l[i]; if (rows.ContainsKey(cell.Pointer) || cell.hierarchy.childCount == 0) continue; var line = cell; while (line != null && !line.ClassListContains("streamed-table__row")) line = line.hierarchy.parent; if (line == null || line.Q("PersonImage", (string)null) != null) continue;
                var name = cell.Q("primary-text", (string)null)?.TryCast<TextElement>(); if (name == null) continue; made++; var r = new Row { Cell = cell, Name = name };
                r.Frame = new VisualElement { name = "FMWindowsListed", pickingMode = PickingMode.Ignore }; var s = r.Frame.style; s.width = Size; s.height = Size; s.flexShrink = 0; s.marginRight = 6; s.marginTop = s.marginBottom = 0;
                r.Stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(r.Stand); r.Stand.style.backgroundImage = new StyleBackground(Ui.Raw("person.png")); r.Stand.style.unityBackgroundImageTintColor = new Color(0.07f, 0.07f, 0.08f, 1f); r.Stand.style.opacity = 0; r.Frame.Add(r.Stand);
                r.Photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(r.Photo); r.Photo.scaleMode = ScaleMode.ScaleToFit; r.Photo.style.opacity = 0; r.Frame.Add(r.Photo); cell.hierarchy[0].hierarchy.Insert(0, r.Frame); rows[cell.Pointer] = r;
            }
        }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }
        static void Show(Row r, float now, ref int asks)
        {
            // The list uses a line again for another player when it is scrolled.
            string n = r.Name.text ?? ""; if (n != r.For) { r.For = n; Asking.Drop(r.Q); r.Q = null; r.Id = r.Shown = -1; r.Tries = 0; r.Since = now; r.Again = now + 0.1f; try { r.Photo.ClearImage(); } catch { } r.Photo.style.opacity = 0; r.Stand.style.opacity = 0; }
            if (r.Q != null && (r.Q.Text != null || now - r.Since > 1.5f)) { if (double.TryParse(r.Q.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f)) r.Id = (long)f; Asking.Drop(r.Q); r.Q = null; r.Again = now + 1f; }
            if (r.Q == null && r.Id <= 0 && r.Tries < 5 && now > r.Again && n != "" && asks < 5) { asks++; r.Tries++; r.Since = now; var who = Own(r); if (who != null) r.Q = Asking.Ask(r.Name, who, "UniqueId"); else r.Again = now + 0.5f; }
            if (r.Id > 0 && r.Id != r.Shown && r.Photo.layout.width > 1f) { r.Shown = r.Id; r.Since = now; r.Photo.SetImage("person_" + r.Id, null); }
            bool has = r.Id > 0 && Asking.Drawn(r.Photo); float a = has ? 1f : 0f, b = !has && n != "" && now - r.Since > 0.8f ? 1f : 0f; if (r.Photo.style.opacity.value != a) r.Photo.style.opacity = a; if (r.Stand.style.opacity.value != b) r.Stand.style.opacity = b;
        }
        // The player of this line, not the sender of the message, who is known further out.
        static SI.Core.TypedValue Own(Row r) { foreach (string w in Numbers.Who(r.Name)) if (w != "NPC") return Asking.Source(r.Name, w); return null; }
        static void Drop(Row r) { Asking.Drop(r.Q); try { r.Photo.ClearImage(); r.Frame.RemoveFromHierarchy(); } catch { } }
        static void Clear() { foreach (var r in rows.Values) Drop(r); rows.Clear(); }
        public static string Dump() { string w = ""; foreach (var r in rows.Values) w += Finder.Plain(r.For ?? "") + " id " + r.Id + " picture " + Asking.Drawn(r.Photo) + " of " + string.Join(",", Numbers.Who(r.Name)) + "\n"; return w; }
    }
}
