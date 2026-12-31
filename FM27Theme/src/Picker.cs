using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The page where the colours are chosen: the three themes, and six colours of one's own with a field, a hue strip and a box for #RRGGBB.
    // The settings window shows it as a page. Without the skin plugin (the light edition) it is a window of its own, opened by a key.
    public static class Picker
    {
        public static Func<bool> Host;  // the skin's settings window; true when it has opened the page itself
        public static Func<Vector2, bool> Free = p => true;  // is the page really on top at this point?
        public static void Flush() { if (saveAt > 0) Save(); }
        static VisualElement page, window, field, strip, ring, notch, sample; static TextField box; static Label warn; static readonly List<(VisualElement El, Action Do)> hits = new List<(VisualElement, Action)>(); static readonly List<(VisualElement Row, VisualElement Dot, Label Hex)> rows = new List<(VisualElement, VisualElement, Label)>();
        static int slot = 3, drag; static float h, s = 1f, v = 1f, shownHue = -1f, saveAt; static string typed; static Texture2D square, rainbow; static bool again, mine; static readonly Keys.Combo key = new Keys.Combo();
        public static bool Shown => page != null && page.panel != null; public static bool Open => window != null && window.panel != null;
        public static bool Typing => Shown && box != null && box.panel != null && box.panel.focusController != null && Inside(box.panel.focusController.focusedElement);
        static bool Inside(Focusable f) { var e = f == null ? null : f.TryCast<VisualElement>(); for (int i = 0; e != null && i < 4; i++, e = e.hierarchy.parent) if (e.Pointer == box.Pointer) return true; return false; }
        static readonly Color hot = new Color(0.45f, 0.60f, 0.85f, 0.22f); // This page stays readable whatever was chosen, so that a choice nobody can read can be taken back.
        static bool Faint => Theme.Own && Palette.Contrast(Palette.Font, Palette.Panel) < 4f; static Color Sure => Palette.Light(Palette.Panel) > 0.2f ? new Color(0.08f, 0.09f, 0.11f, 1f) : Color.white;
        public static Color Ink => Faint ? Sure : Theme.C(new Color(0.94f, 0.96f, 1f, 1f)); public static Color Soft => Faint ? Sure : Theme.C(new Color(0.68f, 0.76f, 0.88f, 1f));

        // ---- the page
        static VisualElement Box(bool row = false) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; if (row) { e.style.flexDirection = FlexDirection.Row; e.style.alignItems = Align.Center; } return e; }
        static Label Say(VisualElement into, string t, float size, Color c, bool bold = false) { var l = Ui.Text(t, size); l.style.color = c; l.style.flexShrink = 0; into.Add(l); Css.Apply(l, bold); return l; }
        static void Press(VisualElement e, Action act) { e.pickingMode = PickingMode.Position; hits.Add((e, act)); }
        public static bool Press(string text) { if (!Shown) return false; int k = hits.FindIndex(x => (UiFind.Text(x.El) ?? "").Contains(text)); if (k < 0) return false; hits[k].Do(); return true; }
        static VisualElement Button(VisualElement into, string text, Action act) { var e = Box(); var q = e.style; q.height = 32; q.justifyContent = Justify.Center; q.alignItems = Align.Center; q.flexShrink = 0; Ui.Pad(e, 14, 0); Ui.Radius(e, 8); Ui.Border(e, Theme.Line); Say(e, text, 13, Ink); Press(e, act); into.Add(e); return e; }

        public static VisualElement Build()
        {
            hits.Clear(); rows.Clear(); drag = 0; box = null; field = strip = null; shownHue = -1f; mine = Theme.Own; page = new VisualElement { name = "FMWindowsColours" }; page.style.width = 692; page.style.minHeight = 432;
            Say(page, "테마", 15, Ink, true).style.marginBottom = 8; var top = Box(true); page.Add(top);
            for (int i = 0; i < (Aside.Based ? 3 : 4); i++)
            {
                int k = i; bool on = i == 3 ? Theme.Own : Theme.Mode == Palette.Presets[i], none = i == 3 && !Palette.Made; var c = Box(true); c.style.height = 46; c.style.flexGrow = 1; c.style.flexBasis = 0; if (i < 3) c.style.marginRight = 8; Ui.Pad(c, 12, 0); Ui.Radius(c, 9); Ui.Border(c, on ? Theme.Accent : Theme.Line); if (on) { c.style.borderBottomWidth = 3; }
                foreach (int n in new[] { 0, 1, 3 }) { if (!Palette.Parse(none ? "#7A8290" : i == 3 ? Palette.Slots[n].Entry.Value : Palette.Seed(i, n), out var q)) q = Color.gray; var d = Box(); d.style.width = 14; d.style.height = 14; d.style.flexShrink = 0; d.style.backgroundColor = q; Ui.Radius(d, 7); Ui.Border(d, new Color(0.5f, 0.55f, 0.62f, 0.8f)); if (n > 0) d.style.marginLeft = -4; c.Add(d); }
                var t = Say(c, i == 3 ? "내 색상" : Palette.Titles[i], 13.5f, none ? Soft : Ink, on); t.style.marginLeft = 9; Press(c, () => { if (Aside.Based) Aside.Choose(Palette.Presets[k]); else if (k < 3) Core.ThemeMode.Value = Palette.Presets[k]; else if (Palette.Made) Core.ThemeMode.Value = "Custom"; else Begin(); }); top.Add(c);
            }
            if (Aside.Based)
            {
                var w = Say(page, "지금은 게임 환경 설정에서 고른 FM Windows 스킨이 화면을 꾸밉니다. 테마를 누르면 그 스킨이 바뀝니다. 내 색상은 환경 설정에서 게임 기본 스킨을 고르면 쓸 수 있습니다.", 13, Soft).style; w.whiteSpace = WhiteSpace.Normal; w.marginTop = 22;
            }
            else if (mine) Edit(); else
            {
                var b = Box(); b.style.marginTop = 26; page.Add(b); Say(b, "내 색상 만들기", 15, Ink, true).style.marginBottom = 6;
                var what = Say(b, "메인, 창·카드, 막대, 강조, 글자, 테두리와 중요, 선호, 훈련 능력치 색을 직접 고를 수 있습니다. #FF0000 처럼 색상 값을 적어도 됩니다.", 13, Soft).style; what.whiteSpace = WhiteSpace.Normal; what.marginBottom = 14;
                var r = Box(true); b.Add(r); Button(r, "지금 테마(" + Theme.Title + ")에서 시작하기", Begin); if (Palette.Made) Say(r, "이미 만든 내 색상은 새로 바뀝니다", 12, Soft).style.marginLeft = 12;
            }
            try { Ui.ApplyFont(page); } catch { }
            return page;
        }
        static void Begin() { if (Aside.Based) return; int k = Array.IndexOf(Palette.Presets, Theme.Mode); Palette.Start(k < 0 ? 2 : k); Core.ThemeMode.Value = "Custom"; }

        static void Edit()
        {
            Palette.Read(); var both = Box(true); both.style.marginTop = 18; both.style.alignItems = Align.FlexStart; page.Add(both); var left = Box(); left.style.width = 372; left.style.marginRight = 24; left.style.flexShrink = 0; both.Add(left);
            for (int i = 0; i < Palette.Slots.Length; i++)
            {
                int k = i; var x = Palette.Slots[i]; var r = Box(true); r.style.height = 44; Ui.Pad(r, 10, 0); Ui.Radius(r, 8); r.style.marginBottom = 3; left.Add(r); var d = Box(); d.style.width = 26; d.style.height = 26; d.style.flexShrink = 0; Ui.Radius(d, 7); Ui.Border(d, new Color(0.5f, 0.55f, 0.62f, 0.9f)); r.Add(d);
                var t = Say(r, x.Name, 14, Ink, true); t.style.marginLeft = 12; t.style.width = 62; var n = Say(r, x.Note, 12, Soft); n.style.flexGrow = 1; rows.Add((r, d, Say(r, "", 13, Ink))); Press(r, () => { if (saveAt > 0) Save(); Choose(k); });
            }
            var right = Box(); right.style.width = 296; both.Add(right);
            field = Box(); field.style.height = 168; Ui.Radius(field, 8); field.style.overflow = Overflow.Hidden; field.pickingMode = PickingMode.Position; right.Add(field); ring = Box(); ring.style.position = Position.Absolute; ring.style.width = 16; ring.style.height = 16; Ui.Radius(ring, 8); Ui.Border(ring, Color.white); ring.style.borderTopWidth = ring.style.borderBottomWidth = ring.style.borderLeftWidth = ring.style.borderRightWidth = 2; field.Add(ring);
            strip = Box(); strip.style.height = 18; strip.style.marginTop = 12; Ui.Radius(strip, 9); strip.style.overflow = Overflow.Hidden; strip.pickingMode = PickingMode.Position; strip.style.backgroundImage = new StyleBackground(Rainbow()); right.Add(strip); notch = Box(); notch.style.position = Position.Absolute; notch.style.top = 0; notch.style.bottom = 0; notch.style.width = 5; notch.style.backgroundColor = Color.white; Ui.Border(notch, new Color(0f, 0f, 0f, 0.55f)); strip.Add(notch);
            var line = Box(true); line.style.marginTop = 14; right.Add(line); sample = Box(); sample.style.width = 34; sample.style.height = 34; sample.style.flexShrink = 0; sample.style.marginRight = 10; Ui.Radius(sample, 8); Ui.Border(sample, new Color(0.5f, 0.55f, 0.62f, 0.9f)); line.Add(sample);
            box = new TextField { maxLength = 7 }; var f = box.style; f.flexGrow = 1; f.height = 34; f.marginLeft = f.marginRight = f.marginTop = f.marginBottom = 0; line.Add(box);
            var input = box.Q("unity-text-input", (string)null); if (input != null) { var q = input.style; q.backgroundImage = StyleKeyword.None; q.backgroundColor = Color.white; q.color = new Color(0.08f, 0.09f, 0.11f, 1f); q.fontSize = 15; q.unityTextAlign = TextAnchor.MiddleLeft; Ui.Pad(input, 10, 0); Ui.Radius(input, 8); Ui.Border(input, Theme.Line); } Css.Apply(box);
            var last = Box(true); last.style.marginTop = 12; right.Add(last); Button(last, "처음 값으로", () => { if (Palette.Parse(Palette.Seed(Palette.Pale ? 1 : 2, slot), out var c)) { Take(c); Put(); Save(); } });
            warn = Say(page, "", 12.5f, Ink, true); warn.style.marginTop = 8; warn.style.height = 20; Choose(slot);
        }

        static void Choose(int k) { slot = k; Take(Palette.Slots[k].Now); Draw(); }
        static void Take(Color c) { Color.RGBToHSV(c, out float a, out float b, out float d); if (b > 0.001f && d > 0.001f) h = a; s = b; v = d; }
        static Color Current { get { var c = Color.HSVToRGB(h, s, v); c.a = 1f; return c; } }
        // The colour goes into its row at once; the screen follows when the button is let go.
        static void Put() { Palette.Slots[slot].Now = Current; Draw(); }
        static void Save() { saveAt = 0; string t = Palette.Hex(Palette.Slots[slot].Now); if (Palette.Slots[slot].Entry.Value != t) Palette.Slots[slot].Entry.Value = t; }

        static void Draw()
        {
            if (field == null) return; if (Mathf.Abs(shownHue - h) > 0.0005f) { shownHue = h; field.style.backgroundImage = new StyleBackground(Square()); }
            ring.style.left = s * 296f - 8f; ring.style.top = (1f - v) * 168f - 8f; notch.style.left = h * 291f; sample.style.backgroundColor = Current;
            for (int i = 0; i < rows.Count; i++) { var r = rows[i]; var c = Palette.Slots[i].Now; r.Dot.style.backgroundColor = c; r.Hex.text = Palette.Hex(c); r.Row.style.borderLeftWidth = 3; r.Row.style.borderLeftColor = i == slot ? Theme.Accent : Color.clear; }
            if (!Typing || !Palette.Parse(box.text, out var now) || Palette.Hex(now) != Palette.Hex(Current)) { typed = Palette.Hex(Current); box.SetValueWithoutNotify(typed); }
            float k1 = Palette.Contrast(Palette.Font, Palette.Panel), k2 = Palette.Contrast(Palette.Font, Palette.Main); warn.text = Mathf.Min(k1, k2) < 3f ? "글자 색이 " + (k1 < k2 ? "창·카드" : "메인") + " 색과 비슷해서 글씨가 잘 보이지 않을 수 있습니다." : "";
        }
        static Texture2D Square()
        {
            const int n = 48; if (square == null) { square = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; }
            var p = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) p[y * n + x] = Color.HSVToRGB(h, x / (n - 1f), y / (n - 1f)); square.SetPixels32(p); square.Apply(false); return square;
        }
        static Texture2D Rainbow()
        {
            if (rainbow != null) return rainbow; const int n = 180; rainbow = new Texture2D(n, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var p = new Color32[n]; for (int x = 0; x < n; x++) p[x] = Color.HSVToRGB(x / (n - 1f), 1f, 1f); rainbow.SetPixels32(p); rainbow.Apply(false); return rainbow;
        }

        // ---- the window of its own
        public static void Toggle() { if (Open) Close(); else if (Host == null || !Host()) Show(); }
        public static void Show()
        {
            var root = Ui.Root; if (root == null || root.panel == null) return; Close(); var w = window = new VisualElement { name = "FMWindowsColourWindow" }; var q = w.style; q.position = Position.Absolute; q.width = 728; q.left = root.worldBound.width / 2 - 364; q.top = Mathf.Max(20f, root.worldBound.height / 2 - 330); q.backgroundColor = Theme.C(new Color(0.035f, 0.10f, 0.24f, 1f)); Ui.Radius(w, 12); Ui.Border(w, new Color(0.55f, 0.76f, 1f, 0.38f)); Ui.Pad(w, 18, 16);
            w.Add(Build()); var foot = Box(true); foot.style.justifyContent = Justify.SpaceBetween; foot.style.marginTop = 12; w.Add(foot); Say(foot, "여닫기: " + Core.ColourKey.Value, 12, Soft); Button(foot, "닫기", Close); root.Add(w); try { Ui.ApplyFont(w); } catch { } w.BringToFront(); KeyGuard.Block(true);
        }
        public static void Close() { if (window == null) return; if (saveAt > 0) Save(); if (box != null) try { box.Blur(); } catch { } window.RemoveFromHierarchy(); window = null; page = null; KeyGuard.Block(false); }
        static Picker() { Theme.Changed += () => { if (Open) again = true; }; }

        public static void Tick()
        {
            if (again) { again = false; Show(); } if (!Shown) return; if (!mine && Theme.Own || mine && !Theme.Own) return; if (box == null || drag > 0) return; string t = box.text ?? "";
            if (t != typed) { typed = t; if (Palette.Parse(t, out var c)) { Take(c); Palette.Slots[slot].Now = c; Draw(); saveAt = Time.realtimeSinceStartup + 0.7f; } else saveAt = 0; }
            if (saveAt > 0 && Time.realtimeSinceStartup > saveAt) Save();
        }
        public static void Key()
        {
            var kb = Keyboard.current; if (kb == null || !Core.DeskEnabled.Value) return; if (key.Hit(Core.ColourKey.Value, UnityEngine.InputSystem.Key.U)) Toggle(); if (Open && kb.escapeKey.wasPressedThisFrame) Close();
        }
        // True when the click belongs to the page, so nothing below it may use it.
        public static bool Pointer(Vector2 at, bool down, bool held, bool up)
        {
            if (!Shown) return false; var p = Ui.ToPanel(at);
            if (drag > 0)
            {
                if (drag == 1) { var b = field.worldBound; s = Mathf.Clamp01((p.x - b.x) / b.width); v = Mathf.Clamp01(1f - (p.y - b.y) / b.height); } else { var b = strip.worldBound; h = Mathf.Clamp01((p.x - b.x) / b.width); }
                Put(); if (up || !held) { drag = 0; Save(); } return true;
            }
            bool here = page.worldBound.Contains(p) && Scrolled.Seen(page, p); if (!Open && here && !Free(p)) return false; int k = -1; for (int i = 0; i < hits.Count; i++) { bool on = hits[i].El.panel != null && hits[i].El.worldBound.Contains(p); hits[i].El.style.backgroundColor = on ? hot : Color.clear; if (on) k = i; }
            if (down && here && field != null) { if (field.worldBound.Contains(p)) drag = 1; else if (strip.worldBound.Contains(p)) drag = 2; if (drag > 0) { if (box != null) box.Blur(); if (up) { held = false; } return Pointer(at, false, held, up); } }
            if (up && k >= 0) { hits[k].Do(); return true; }
            if (!Open) return here && (down || up || held); if (down && !window.worldBound.Contains(p)) { Close(); return true; } return window != null && window.worldBound.Contains(p);
        }
        // ---- development only
        public static string Debug(string a)
        {
            if (a == "open") { Toggle(); return "open " + Open + " page " + Shown; }
            if (a == "window") { Show(); return "open " + Open; }
            Vector2 At(string x, string y) { var i = System.Globalization.CultureInfo.InvariantCulture; return new Vector2(float.Parse(x, i) * Screen.width, (1f - float.Parse(y, i)) * Screen.height); }
            if (a.StartsWith("click ")) { var q = a.Split(' '); var p = At(q[1], q[2]); return "taken " + Pointer(p, true, true, false) + " " + Pointer(p, false, false, true); }
            if (a.StartsWith("drag ")) { var q = a.Split(' '); Pointer(At(q[1], q[2]), true, true, false); Pointer(At(q[3], q[4]), false, true, false); return "taken " + Pointer(At(q[3], q[4]), false, false, true); }
            if (a.StartsWith("type ") && box != null) { box.value = a.Substring(5); return "typed"; }
            if (a.StartsWith("set ")) { var q = a.Split(' '); for (int i = 1; i < q.Length; i++) { var kv = q[i].Split('='); foreach (var x in Palette.Slots) if (x.Key == kv[0]) x.Entry.Value = kv[1]; } }
            string t = "height " + (page == null ? 0 : page.layout.height) + " mode " + Theme.Mode + " pale " + Palette.Pale + " shown " + Shown + " typing " + Typing; foreach (var x in Palette.Slots) t += " " + x.Key + "=" + x.Entry.Value; if (Shown && field != null) { var r = Ui.Root.worldBound; string W(VisualElement e) { var b = e.worldBound; return " " + (b.x / r.width).ToString("0.0000") + "," + (b.y / r.height).ToString("0.0000") + "," + (b.width / r.width).ToString("0.0000") + "," + (b.height / r.height).ToString("0.0000"); } t += "\nfield" + W(field) + "\nstrip" + W(strip) + "\nbox" + W(box); foreach (var x in hits) t += "\n" + UiFind.Text(x.El) + W(x.El); } return t;
        }
    }
}
