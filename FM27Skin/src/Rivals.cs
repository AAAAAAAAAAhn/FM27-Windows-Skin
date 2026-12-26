using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The formation expected of the opponents, in the news before a match: the photo and the name of the player behind each shirt number.
    // The little pitch only knows numbers. Who wears them is read from the line-up beside it; a number that is not in it stays a shirt.
    public static class Rivals
    {
        class Man { public readonly Newgen.Flag Born = new Newgen.Flag(); public float Since; public VisualElement Row; public string Name = ""; public long Id = -1; public Bindings.Key Key; public Bindings.ValueChangedCallback Call; public bool Bound; }
        class Shirt { public bool Made; public VisualElement Pin, Old, Box; public TextElement From; public SIImage Photo; public VisualElement Stand; public Label No, Name; public string Look = ""; public long Id = -1; public float Asked; public bool Fresh; }
        static readonly Dictionary<IntPtr, Man> men = new Dictionary<IntPtr, Man>(); static readonly List<Shirt> shirts = new List<Shirt>(); static VisualElement field; static float next; const float Size = 34f;

        public static void Tick(VisualElement panel, bool on)
        {
            if (panel == null || !on) { if (shirts.Count > 0 || men.Count > 0) Clear(); return; }
            if (!Look.Turn(ref next, 0.4f)) return; var f = panel.Q("tactics-pitch", (string)null); if (f == null) { if (shirts.Count > 0) Clear(); return; }
            if (field == null || field.Pointer != f.Pointer) { Clear(); field = f; }
            Find(f); if (shirts.Count == 0) return; var side = Side(panel); foreach (var s in shirts) try { Show(s, side); } catch (Exception e) { Core.L.LogWarning("rivals: " + e.Message); }
        }
        static void Find(VisualElement f)
        {
            shirts.RemoveAll(s => { bool gone = s.Pin.panel == null || s.From.panel == null || !Seen(s.From); if (gone) Drop(s); return gone; });
            for (int i = 0; i < f.hierarchy.childCount; i++)
            {
                var pin = f.hierarchy[i]; if (pin.TryCast<FM.UI.FMPitchIndicator>() == null || shirts.Exists(s => s.Pin.Pointer == pin.Pointer)) continue; TextElement no = null; Ui.Each(pin, e => { var t = e.TryCast<TextElement>(); if (no == null && t != null && Regex.IsMatch(t.text ?? "", "^\\d{1,2}$") && Seen(t)) no = t; }, 0, 16);
                if (no != null && pin.hierarchy.childCount > 0) shirts.Add(Make(pin, no));
            }
        }
        static bool Seen(VisualElement e) { for (int i = 0; e != null && i < 14; i++, e = e.hierarchy.parent) { if (e.TryCast<FM.UI.FMPitchIndicator>() != null) return true; if (e.resolvedStyle.display == DisplayStyle.None) return false; } return true; }

        // The players of the side whose numbers are on the pitch. Both sides use the same numbers, so the one that explains more of them is it.
        static Dictionary<string, Man> Side(VisualElement panel)
        {
            Dictionary<string, Man> best = null; int most = 0; var here = new HashSet<IntPtr>();
            foreach (string which in new[] { "Home", "Away" })
            {
                var all = new Dictionary<string, Man>(); foreach (string part in new[] { "Starters", "Subs" }) { var l = panel.Q(which + part, (string)null); if (l != null) Read(l, all, here); }
                int hit = 0; foreach (var s in shirts) if (all.TryGetValue(s.From.text, out _)) hit++; if (hit > most) { most = hit; best = all; } else if (hit == most) best = null;
            }
            List<IntPtr> old = null; foreach (var k in men) if (!here.Contains(k.Key)) (old ??= new List<IntPtr>()).Add(k.Key); if (old != null) foreach (var k in old) { Free(men[k]); men.Remove(k); }
            return best != null && most * 2 > shirts.Count ? best : null;
        }
        static void Read(VisualElement list, Dictionary<string, Man> into, HashSet<IntPtr> here)
        {
            var nos = UQueryExtensions.Query(list, "person_number", (string)null).ToList();
            for (int i = 0; i < nos.Count; i++)
            {
                var no = nos[i].TryCast<TextElement>(); var row = nos[i].hierarchy.parent?.hierarchy.parent; var name = row?.Q("person_name", (string)null)?.TryCast<TextElement>(); if (no == null || name == null || string.IsNullOrEmpty(no.text)) continue;
                here.Add(row.Pointer); if (!men.TryGetValue(row.Pointer, out var m)) men[row.Pointer] = m = new Man { Row = row }; m.Name = Regex.Replace(name.text ?? "", "<[^>]*>", "").Trim(); if (!m.Bound) Bind(m); into[no.text] = m;
            }
        }
        static void Bind(Man m)
        {
            m.Call = DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { try { m.Id = t != null && !t.IsNull && double.TryParse(t.AsString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f) ? (long)f : -1; } catch { m.Id = -1; } }));
            var path = BindingPath.Create("Player.Player.UniqueId"); m.Key = BindingUtils.BindWithinScopeIfValid(m.Row, ref path, m.Row, m.Call); m.Bound = m.Key.IsValid(); m.Since = Time.realtimeSinceStartup; m.Born.Bind(m.Row, "Player.Player");
        }
        static void Free(Man m) { m.Born.Free(); try { if (m.Bound) { var k = m.Key; BindingUtils.UnbindIfValid(ref k, m.Call); } } catch { } m.Bound = false; }

        // The family name, as on a shirt. Short names stay whole.
        static readonly HashSet<string> small = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "반", "판", "더", "데", "델", "디", "맥", "엘", "알", "르", "라", "산", "폰", "다", "두", "도스", "두스", "벤", "세인트", "van", "von", "der", "den", "de", "del", "di", "da", "do", "dos", "el", "al", "le", "la", "mac", "mc", "ben", "st.", "ten", "ter" };
        public static string Short(string full)
        {
            if (full.Length <= 6) return full; var w = full.Split(' '); int i = w.Length - 1; string last = w[i].TrimEnd('.').ToLowerInvariant(); if (i > 0 && (last == "jr" || last == "주니오르" || last == "주니어")) i--; int to = w.Length; while (i > 1 && small.Contains(w[i - 1])) i--; return string.Join(" ", w, i, to - i);
        }

        static Shirt Make(VisualElement pin, TextElement no)
        {
            var c = new Shirt { Pin = pin, From = no, Old = pin.hierarchy[0] }; var b = c.Box = new VisualElement { name = "FMWindowsRival", pickingMode = PickingMode.Ignore }; var s = b.style; s.position = Position.Absolute; s.left = new Length(50f, LengthUnit.Percent); s.marginLeft = -40; s.width = 80; s.top = pin.name == "GK" ? -4 : 0; s.height = 48; s.alignItems = Align.Center; s.overflow = Overflow.Visible; s.display = DisplayStyle.None;
            var ring = new VisualElement { pickingMode = PickingMode.Ignore }; var q = ring.style; q.width = q.height = Size; q.flexShrink = 0; q.overflow = Overflow.Hidden; q.backgroundColor = new Color(0.62f, 0.72f, 0.88f, 1f); Ui.Radius(ring, Size / 2); Ui.Border(ring, new Color(1f, 1f, 1f, 0.85f)); b.Add(ring);
            c.Stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(c.Stand); c.Stand.style.top = 3; c.Stand.style.backgroundImage = new StyleBackground(Ui.Raw("person.png")); c.Stand.style.unityBackgroundImageTintColor = new Color(0.10f, 0.09f, 0.08f, 1f); c.Stand.style.display = DisplayStyle.None; ring.Add(c.Stand);
            c.Photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(c.Photo); c.Photo.scaleMode = ScaleMode.ScaleAndCrop; ring.Add(c.Photo);
            c.No = Word(b, 9.5f); q = c.No.style; q.position = Position.Absolute; q.left = 50; q.top = 21; q.height = 14; q.minWidth = 16; q.paddingLeft = q.paddingRight = 3; q.backgroundColor = new Color(0.03f, 0.07f, 0.17f, 0.95f); Ui.Radius(c.No, 7);
            c.Name = Word(b, 10.5f); q = c.Name.style; q.marginTop = 0; q.height = 14; q.maxWidth = 80; q.paddingLeft = q.paddingRight = 3; q.backgroundColor = new Color(0.03f, 0.07f, 0.17f, 0.62f); Ui.Radius(c.Name, 4); pin.hierarchy.Add(b); return c;
        }
        static Label Word(VisualElement into, float size) { var l = Ui.Text("", size); into.Add(l); Css.Apply(l, true); var q = l.style; q.color = Color.white; q.fontSize = size; q.unityTextAlign = TextAnchor.MiddleCenter; q.whiteSpace = WhiteSpace.NoWrap; q.flexShrink = 0; q.marginLeft = q.marginRight = q.marginTop = q.marginBottom = 0; q.paddingTop = q.paddingBottom = 0; return l; }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }
        static void Show(Shirt c, Dictionary<string, Man> side)
        {
            // A number of two digits broke into two lines on its shirt.
            if (!c.Fresh) { c.Fresh = true; c.From.style.whiteSpace = WhiteSpace.NoWrap; c.From.style.flexShrink = 0; }
            Man m = null; bool on = side != null && side.TryGetValue(c.From.text, out m) && m.Name != ""; string look = on ? c.From.text + m.Name : "-"; if (look != c.Look) { c.Look = look; c.Box.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; c.Old.style.opacity = on ? 0f : StyleKeyword.Null; if (on) { c.No.text = c.From.text; c.Name.text = Short(m.Name); } }
            if (!on) return; float now = Time.realtimeSinceStartup; if (m.Id > 0 && (m.Id != c.Id || m.Born.Known && m.Born.Made != c.Made) && c.Photo.layout.width > 1f && (m.Born.Known || now - m.Since > 1f)) { c.Id = m.Id; c.Made = m.Born.Made; c.Asked = now; try { c.Photo.ClearImage(); } catch { } c.Photo.SetImage(Newgen.Picture(m.Id, c.Made), null); next = now + 0.1f; }
            var bg = c.Photo.resolvedStyle.backgroundImage; bool has = c.Photo.image != null && c.Photo.image.width > 8 || c.Photo.sprite != null || c.Photo.vectorImage != null || bg.texture != null || bg.sprite != null; c.Photo.style.opacity = has ? 1f : 0f; c.Stand.style.display = !has && now - c.Asked > 0.4f ? DisplayStyle.Flex : DisplayStyle.None;
        }
        static void Drop(Shirt c) { try { c.Photo.ClearImage(); } catch { } try { c.Box.RemoveFromHierarchy(); c.Old.style.opacity = StyleKeyword.Null; c.From.style.whiteSpace = StyleKeyword.Null; c.From.style.flexShrink = StyleKeyword.Null; } catch { } }
        static void Clear() { foreach (var s in shirts) Drop(s); shirts.Clear(); foreach (var m in men.Values) Free(m); men.Clear(); field = null; }
        public static string Dump() { string t = "men " + men.Count; foreach (var s in shirts) t += "\n" + s.Pin.name + " " + s.From.text + " " + s.Look + " id=" + s.Id + (s.Made ? " new" : "") + " photo=" + (s.Photo.image != null || s.Photo.sprite != null) + " " + s.Pin.worldBound.ToString(); return t; }
    }
}
