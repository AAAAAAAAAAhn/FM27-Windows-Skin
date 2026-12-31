using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Formation: a card with the player's photo in place of the shirt. The photo comes through the game's own picture element, so packs
    // of faces work as everywhere else; without one (or for a player the game made up) a black head and shoulders is shown.
    public static class Faces
    {
        class Card { public VisualElement Head; public readonly Newgen.Flag Born = new Newgen.Flag(); public bool Made; public VisualElement Pin; public float Move, Since; public bool Small, Field, Tile; public int Way; public Rect At; public VisualElement Shirt, Holder, Box, Stand; public SIImage Photo; public Label No; public TextElement From; public float Asked; public long Exact = -1, Shown = -1; public Bindings.Key Key; public Bindings.ValueChangedCallback Call; public bool Bound, Had, Visible = true; public string Player; public int Tries; public string Look; public bool List; public VisualElement Cell; public List<TextElement> Names; public string Named; public float Again; }
        static readonly Dictionary<IntPtr, Card> cards = new Dictionary<IntPtr, Card>(); static float next, scan, firstMade, lastMade; const float High = 50f, Gap = 2f;

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.15f;
            if (!on || root == null || root.panel == null) { if (cards.Count > 0) Clear(); return; }
            if (Look.Turn(ref scan, 0.45f)) { made = 0; Scan(root); Row(root); Tile(root); Table(root); if (made > 0) { if (now - lastMade > 1f) firstMade = now; lastMade = now; } if (scan < now + 0.1f) next = now + 0.02f; }  // more to make: at once, or shirts are seen for a second after every highlight
            foreach (var c in cards.Values) Show(c, now);
            if ((UnityEngine.InputSystem.Mouse.current == null || !UnityEngine.InputSystem.Mouse.current.leftButton.isPressed)) Spread();
        }
        // The game sometimes sets the rows closer together than a card is high; cards on top of each other move apart.
        static readonly List<Card> row = new List<Card>();
        static void Spread()
        {
            row.Clear(); foreach (var c in cards.Values) { if (!c.Visible || c.Pin == null || c.Pin.panel == null) continue; var a = c.Box.worldBound; var p = c.Pin.worldBound; if (!(a.yMin > -9000f && a.yMin < 9000f && a.xMin > -9000f && a.width > 10f && Mathf.Abs(a.height - High) < 6f && p.height > 40f)) continue; c.At = new Rect(a.xMin, a.yMin - c.Move, a.width, a.height + 44f); row.Add(c); }
            var y = new float[row.Count]; for (int i = 0; i < y.Length; i++) y[i] = row[i].At.yMin;
            for (int n = 0; n < 24; n++)
            {
                bool any = false;
                for (int i = 0; i < y.Length; i++) for (int j = 0; j < y.Length; j++)
                {
                    if (i == j || row[i].At.yMin >= row[j].At.yMin - 6f || row[i].At.xMax <= row[j].At.xMin + 2f || row[j].At.xMax <= row[i].At.xMin + 2f) continue;
                    float over = y[i] + row[i].At.height + Gap - y[j]; if (over <= 0.4f) continue; any = true; bool last = row[j].Pin.name == "GK"; y[i] -= last ? over : over * 0.8f; if (!last) y[j] += over * 0.2f;
                }
                for (int i = 0; i < y.Length; i++) { float sum = 0f; int c = 0; for (int j = 0; j < y.Length; j++) if (Mathf.Abs(row[i].At.yMin - row[j].At.yMin) < 4f && Mathf.Abs(row[i].At.yMin - row[j].At.yMin) >= 0f && row[i].Pin.hierarchy.parent.Pointer == row[j].Pin.hierarchy.parent.Pointer) { sum += y[j] - row[j].At.yMin; c++; } if (c > 1) y[i] = row[i].At.yMin + sum / c; }
                if (!any) break;
            }
            for (int i = 0; i < y.Length; i++) { float m = Mathf.Round(y[i] - row[i].At.yMin); if (!(Mathf.Abs(m) <= 60f)) m = 0f; if (Mathf.Abs(m - row[i].Move) < 1.5f) continue; row[i].Move = m; row[i].Pin.style.translate = new Translate(new Length(0f), new Length(m)); }
        }
        static void Scan(VisualElement root)
        {
            List<IntPtr> gone = null; foreach (var k in cards) if (k.Value.Holder.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Drop(cards[k]); cards.Remove(k); }
            var found = UQueryExtensions.Query(root, (string)null, "tactics-position__shirt-and-icons").ToList();
            for (int i = 0; i < found.Count; i++)
            {
                var h = found[i]; if (cards.ContainsKey(h.Pointer)) continue; var no = h.Q("fm-tactics-shirt-number", (string)null); if (no == null) continue; string at = null; bool board = false;
                VisualElement pin = null; for (var u = h; u != null && !board; u = u.hierarchy.parent) { if (at == null && u.TryCast<FM.UI.FMPitchIndicator>() != null) { at = u.name; pin = u; } board = u.ClassListContains("tactics-collapsable-pitch-container"); }
                if (board && at != null) { var c = Make(h, no, at); c.Pin = pin; cards[h.Pointer] = c; }
            }
        }
        // Match day: the row of players below the pitch, a small round-cornered photo in place of the shirt.
        static void Row(VisualElement root)
        {
            var list = Look.Up(root, "OverviewPrototype")?.Q("PlayersList", (string)null); if (list != null) Shirts(list, false); var fields = UQueryExtensions.Query(root, (string)null, "pitch-lines-fm").ToList(); for (int i = 0; i < fields.Count; i++) Shirts(fields[i], true);
        }
        // The list beside the tactics board: the photo in place of the shirt.
        static void Table(VisualElement root)
        {
            var tool = Look.Up(root, "TacticalPlannerTool") ?? Look.Up(root, "MatchTactics") ?? Look.Up(root, "FullScreenTeamSelection"); if (tool == null) return; Rows(tool);
            // Torn off, the same screen stands in the tab once more; the one in the tab comes first in the tree.
            foreach (var w in Windows.All) if (w.P != null && w.P.panel != null && w.P.name == tool.name) { if (w.P.Pointer != tool.Pointer) Rows(w.P); else { var tab = root.Q(tool.name, (string)null); if (tab != null && tab.Pointer != tool.Pointer) Rows(tab); } }
        }
        static void Rows(VisualElement tool)
        {
            var rows = UQueryExtensions.Query(tool, (string)null, "streamed-table__row").ToList(); for (int i = 0; i < rows.Count; i++) { var h = rows[i].Q("Shirt", (string)null); if (h == null || cards.ContainsKey(h.Pointer)) continue; Shirts(rows[i], false); if (cards.TryGetValue(h.Pointer, out var c)) { c.List = true; c.No.style.display = DisplayStyle.None; c.Box.style.left = 0; c.Box.style.right = -6; c.Box.style.top = c.Box.style.bottom = -3;  /* the cell cuts off what stands out at its left */ c.Cell = h; for (int k = 0; k < 8 && c.Cell != null && !c.Cell.ClassListContains("streamed-table__cell"); k++) c.Cell = c.Cell.hierarchy.parent; } }
        }
        static bool Other(Card c, float now)
        {
            if (c.Names == null || c.Names.Count == 0) c.Names = Numbers.NamesOf(c.Cell); string n = ""; foreach (var t in c.Names) n += t.text + "|"; if (n != c.Named) { bool was = c.Named != null; c.Named = n; if (was) c.Again = now + 0.8f; return was; } if (c.Again > 0f && now > c.Again) { c.Again = 0f; return true; } return false;
        }
        // The match builds more than thirty small photos at once: a few at a time, so that no frame waits for all of them.
        static int made;
        // The small pitch of the tactics card on the squad page: its shirts have no name, the sign of the position under each has.
        static readonly List<VisualElement> tile = new List<VisualElement>();
        static void Tile(VisualElement root)
        {
            if (Live.Alone) return; tile.Clear(); var signs = UQueryExtensions.Query(root, "PlayerIndicatorBase", (string)null).ToList();
            for (int i = 0; i < signs.Count; i++) { var h = signs[i].hierarchy.parent?.hierarchy.parent; if (h == null || h.Q("Shirt", (string)null) != null) continue; for (int j = 0; j < h.hierarchy.childCount; j++) if (h.hierarchy[j].TryCast<FM.UI.FMTacticsShirt>() != null) { tile.Add(h); break; } }
            if (tile.Count > 0) Shirts(root, true, true);
        }
        static void Shirts(VisualElement list, bool field, bool small = false)
        {
            var named = small ? null : UQueryExtensions.Query(list, "Shirt", (string)null).ToList(); int many = small ? tile.Count : named.Count;
            for (int i = 0; i < many; i++)
            {
                var h = small ? tile[i] : named[i]; if (cards.ContainsKey(h.Pointer)) continue; var no = h.Q("fm-tactics-shirt-number", (string)null); if (no == null) continue; if (made >= 8 && !Look.Old) { scan = Time.realtimeSinceStartup + 0.03f; return; } made++;
                var c = new Card { Small = true, Field = field, Tile = small, Holder = h, From = no.TryCast<TextElement>() }; for (var u = no; u != null && u.Pointer != h.Pointer; u = u.hierarchy.parent) if (u.TryCast<FM.UI.FMTacticsShirt>() != null) c.Shirt = u;
                var b = new VisualElement { name = "FMWindowsCard", pickingMode = PickingMode.Ignore }; c.Box = b; var s = b.style; s.position = Position.Absolute; s.left = s.right = s.top = s.bottom = -4; if (field) { s.left = s.right = -2; s.top = -9; s.bottom = 5; } if (small) { s.left = s.right = s.top = -3; s.bottom = 1; } var hold = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(hold); s = hold.style; s.overflow = Overflow.Hidden; s.backgroundColor = new Color(0.30f, 0.42f, 0.62f); s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = small ? 5 : 8; if (small) s.backgroundColor = new Color(0.043f, 0.071f, 0.125f); b.Add(hold);
                c.Stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(c.Stand); var q = c.Stand.style; q.top = 3; q.backgroundImage = new StyleBackground(Ui.Raw("person.png")); q.unityBackgroundImageTintColor = new Color(0.10f, 0.09f, 0.08f, 1f); q.display = DisplayStyle.None; hold.Add(c.Stand);
                c.Photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(c.Photo); c.Photo.scaleMode = small ? ScaleMode.ScaleToFit : ScaleMode.ScaleAndCrop; hold.Add(c.Photo);  // wider than high there: cropped, it lost the top of the head
                // A photo this small has no room for a number on it: it goes into the coloured head of the card, and pitches and lists do without.
                c.No = Ui.Text("", 10); q = c.No.style; q.position = Position.Absolute; q.left = -26; q.top = -40; q.height = 16; q.fontSize = 12; q.unityFontStyleAndWeight = FontStyle.Bold; if (field) q.display = DisplayStyle.None; q.paddingLeft = q.paddingRight = q.paddingTop = q.paddingBottom = q.marginLeft = q.marginRight = q.marginTop = q.marginBottom = 0; q.unityTextAlign = TextAnchor.MiddleLeft; q.color = Color.white; VisualElement head = null; if (!field) for (var u = h; u != null && head == null; u = u.hierarchy.parent) { head = u.Q("title area frame", (string)null); if (u.ClassListContains("streamed-object-list-item")) break; }
                if (head != null) { q.left = 8; q.top = 0; q.bottom = 0; q.height = StyleKeyword.Auto; c.Head = head; head.Add(c.No); b.style.left = b.style.right = -1; } else b.Add(c.No);  // in the head itself: other mods move the shirt, and the number with it
                h.Insert(small && c.Shirt != null ? h.IndexOf(c.Shirt) : 0, b); cards[h.Pointer] = c;
            }
        }
        static Color Of(string at) => at == "GK" ? new Color(0.45f, 0.51f, 0.70f) : at.StartsWith("DM") ? new Color(0.13f, 0.68f, 0.41f) : at.StartsWith("D") || at.StartsWith("WB") ? new Color(0.06f, 0.62f, 0.73f) : at.StartsWith("AM") ? new Color(0.53f, 0.34f, 0.93f) : at.StartsWith("M") ? new Color(0.18f, 0.48f, 0.95f) : new Color(0.90f, 0.30f, 0.53f);
        static Card Make(VisualElement h, VisualElement no, string at)
        {
            var c = new Card { Holder = h, From = no.TryCast<TextElement>() }; for (var u = no; u != null && u.Pointer != h.Pointer; u = u.hierarchy.parent) if (u.TryCast<FM.UI.FMTacticsShirt>() != null) c.Shirt = u;
            var ink = Of(at); var b = new VisualElement { name = "FMWindowsCard", pickingMode = PickingMode.Ignore }; c.Box = b; var s = b.style; s.position = Position.Absolute; s.left = 0; s.right = 0; s.bottom = 0; s.height = High; s.overflow = Overflow.Hidden; s.backgroundColor = ink; s.borderTopLeftRadius = s.borderTopRightRadius = 9;
            // The lower part darkens towards the name, the photo stands on the right.
            var shade = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(shade); shade.style.backgroundImage = new StyleBackground(Ui.Raw("s_shade.png")); shade.style.opacity = 0.55f; b.Add(shade);
            var hold = new VisualElement { pickingMode = PickingMode.Ignore }; var q = hold.style; q.position = Position.Absolute; q.right = 0; q.top = 0; q.bottom = 0; q.width = 60; q.overflow = Overflow.Hidden; b.Add(hold);
            c.Stand = new VisualElement { pickingMode = PickingMode.Ignore }; q = c.Stand.style; q.position = Position.Absolute; q.left = 3; q.top = 3; q.width = 54; q.height = 54; q.backgroundImage = new StyleBackground(Ui.Raw("person.png")); q.unityBackgroundImageTintColor = new Color(0.10f, 0.09f, 0.08f, 1f); q.display = DisplayStyle.None; hold.Add(c.Stand);
            c.Photo = new SIImage { pickingMode = PickingMode.Ignore }; q = c.Photo.style; q.position = Position.Absolute; q.left = 0; q.top = 0; q.width = 60; q.height = 60; c.Photo.scaleMode = ScaleMode.ScaleAndCrop; hold.Add(c.Photo);
            c.No = Ui.Text("", 15.5f); q = c.No.style; q.position = Position.Absolute; q.left = 0; q.top = 1; q.width = 23; q.height = 24; q.paddingLeft = q.paddingRight = q.marginLeft = q.marginRight = 0; q.unityTextAlign = TextAnchor.MiddleCenter; q.color = Color.white; q.overflow = Overflow.Visible; b.Add(c.No); Css.Apply(c.No, true);
            h.Insert(0, b); return c;
        }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }
        static void Show(Card c, float now)
        {
            if (c.Holder.panel == null) return;
            // The game uses a card of the row again for another player (the switch to the substitutes); the address stays, so what was asked for before keeps the old player.
            if (c.List ? c.Cell != null && Other(c, now) : c.Small && !c.Field && c.Bound && Numbers.Index(c.Holder) != c.Player) { try { var k = c.Key; BindingUtils.UnbindIfValid(ref k, c.Call); } catch { } c.Bound = false; c.Tries = c.Way = 0; c.Exact = c.Shown = -1; }
            if (!c.Bound && c.Tries < 30) { c.Tries++; Bind(c); } else if (c.Small && c.Bound && c.Exact <= 0 && c.Tries < 30 && now - c.Since > 1.5f) { c.Tries++; try { var k = c.Key; BindingUtils.UnbindIfValid(ref k, c.Call); } catch { } c.Bound = false; c.Way++; Bind(c); }
            long id = c.Exact; bool on = id > 0;
            if (on != c.Visible || c.Look == null) { c.Look = "set"; c.Visible = on; c.Box.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (c.Head != null) c.No.style.display = c.Box.style.display; if (c.Shirt != null) c.Shirt.style.opacity = on ? 0f : StyleKeyword.Null; }
            if (!on) { c.Shown = -1; return; }
            if ((id != c.Shown || c.Born.Known && c.Born.Made != c.Made) && c.Photo.layout.width > 1f && (c.Born.Known || now - c.Since > 1f)) { c.Shown = id; c.Made = c.Born.Made; c.Asked = now; c.Had = false; try { c.Photo.ClearImage(); } catch { } c.Photo.SetImage(Newgen.Picture(id, c.Made), null); }
            string no = c.From == null ? "" : c.From.text ?? ""; if (c.No.text != no) c.No.text = no;
            var bg = c.Photo.resolvedStyle.backgroundImage; bool has = (c.Photo.image != null && c.Photo.image.width > 8) || c.Photo.sprite != null || c.Photo.vectorImage != null || bg.texture != null || bg.sprite != null; if (has) c.Had = true; else if (c.Had) { c.Had = false; c.Shown = -1; }  // taken off the screen for a moment, the picture is gone: ask again
            c.Photo.style.opacity = has ? 1f : 0f; c.Stand.style.display = !has && now - c.Asked > 0.4f ? DisplayStyle.Flex : DisplayStyle.None;
        }
        static void Bind(Card c)
        {
            c.Call = DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { try { c.Exact = t != null && !t.IsNull && double.TryParse(t.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f) ? (long)f : -1; } catch { c.Exact = -1; } }));
            string at = "Position.Player"; if (c.Tile) at = "player"; else if (c.Field) at = "Position.MatchPlayer"; else if (c.Small) { var ways = Numbers.Who(c.Holder); if (ways.Count == 0) return; at = ways[c.Way % ways.Count]; } c.Since = Time.realtimeSinceStartup; var path = BindingPath.Create(at + ".UniqueId"); if (c.Small && !c.Field && !c.List) c.Player = Numbers.Index(c.Holder); c.Key = BindingUtils.BindWithinScopeIfValid(c.Holder, ref path, c.Holder, c.Call); c.Bound = c.Key.IsValid(); c.Born.Bind(c.Holder, at);
        }
        static void Drop(Card c) { c.Born.Free(); try { if (c.Bound) { var k = c.Key; BindingUtils.UnbindIfValid(ref k, c.Call); } } catch { } c.Bound = false; try { c.Photo.ClearImage(); } catch { } try { if (c.Head != null) c.No.RemoveFromHierarchy(); c.Box.RemoveFromHierarchy(); if (c.Pin != null) c.Pin.style.translate = StyleKeyword.Null; if (c.Shirt != null) c.Shirt.style.opacity = StyleKeyword.Null; } catch { } }
        static void Clear() { foreach (var c in cards.Values) Drop(c); cards.Clear(); }
        public static string About(VisualElement e) { var p = e.TryCast<SIImage>(); if (p == null) return "not SIImage"; var bg = p.resolvedStyle.backgroundImage; return (p.image == null ? "-" : p.image.name + " " + p.image.width + "x" + p.image.height + " " + p.image.GetIl2CppType().Name) + " style=" + p.m_imageStyleName + " kind=" + p.ImageKind + " tint=" + p.tintColor + " mode=" + p.scaleMode + " bg=" + (bg.texture == null ? "-" : bg.texture.name) + " mat=" + (p.style.unityMaterial.value.material == null ? "-" : p.style.unityMaterial.value.material.name) + " " + p.worldBound.ToString(); }
        // For development: addresses the game itself asks for.
        public static readonly System.Text.StringBuilder Heard = new System.Text.StringBuilder();
        public static void Hear(string __0, Il2CppSystem.Object __1) { if (Heard.Length < 60000 && __0 != null && __0.Contains("person")) Heard.AppendLine(__0 + " | " + (__1 == null ? "null" : __1.GetIl2CppType().FullName + " " + __1.ToString())); }
        public static void Fake(string no, long id) { foreach (var c in cards.Values) if (c.From != null && c.From.text == no) c.Exact = id; }
        public static string Pick() { var b = new System.Text.StringBuilder(); foreach (var c in cards.Values) { var r = c.Box.worldBound; b.Append(c.From?.text + ":"); foreach (float x in new[] { 0.15f, 0.7f }) { var e = c.Box.panel.Pick(new Vector2(r.xMin + r.width * x, r.center.y)); string at = "none"; for (var u = e; u != null; u = u.hierarchy.parent) { if (u.TryCast<FM.UI.FMDraggableObject>() != null) { at = "drag"; break; } if (u.TryCast<FM.UI.FMPitchIndicator>() != null) { at = "pitch:" + e.name; break; } } b.Append(" " + (c.Pin != null && e != null ? at : "none")); } b.AppendLine(); } return b.ToString(); }
        public static string Dump() { var b = new System.Text.StringBuilder(); b.AppendLine("last made in " + (lastMade - firstMade).ToString("0.00") + " s"); foreach (var c in cards.Values) b.AppendLine(c.From?.text + " id=" + c.Exact + (c.Made ? " new" : "") + " born=" + c.Born + " bound=" + c.Bound + " image=" + (c.Photo.image != null) + " sprite=" + (c.Photo.sprite != null) + " stand=" + c.Stand.style.display.value + " move=" + c.Move + " at=" + c.At.ToString() + " pin=" + (c.Pin == null ? "-" : c.Pin.name + c.Pin.resolvedStyle.translate.ToString() + c.Pin.worldBound.ToString()) + " " + About(c.Photo)); return b.ToString(); }
    }
}
