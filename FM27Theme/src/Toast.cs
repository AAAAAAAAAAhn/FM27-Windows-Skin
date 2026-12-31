using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The two things that can be switched, whoever does it: a key, the start menu or the settings file.
    public static class Features
    {
        public const string Tabs = "탭과 창", Skin = "스킨", Side = "사이드바 표시", Update = "업데이트 알림";
        public static event Action<string, bool> Changed;
        public static void SetSide(bool on) { Core.SideBar.Value = on; Changed?.Invoke(Side, on); Core.L.LogInfo("SideBar=" + on); }
        public static void SetTabs(bool on) { Core.Enabled.Value = on; Core.L.LogInfo("Enabled=" + on); Changed?.Invoke(Tabs, on); }
        public static void SetSkin(bool on) { Core.DeskEnabled.Value = on; Core.L.LogInfo("Desktop=" + on); }

        // Everything at once; both keys bring it back.
        public static void AllOff() { SetTabs(false); SetSkin(false); }

        // A row for the menus: name, "켜져 있음" or "꺼져 있음", the key and a switch.
        public static VisualElement Row(string name, bool on, string key)
        {
            var r = new VisualElement(); r.style.height = 40; r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; Ui.Pad(r, 12, 0); Ui.Radius(r, 8);
            var t = Ui.Text(name, 13.5f); r.Add(t); var s = Ui.Text(on ? "켜져 있음" : "꺼져 있음", 12f); s.style.marginLeft = 10; s.style.flexGrow = 1; s.style.color = on ? Theme.Light ? new Color(0.05f, 0.45f, 0.24f) : new Color(0.37f, 0.86f, 0.56f) : Theme.C(new Color(0.68f, 0.74f, 0.84f)); r.Add(s);
            var k = Ui.Text(key, 11.5f); k.style.marginRight = 12; k.style.color = Theme.C(new Color(0.68f, 0.74f, 0.84f)); r.Add(k); r.Add(Switch(on)); return r;
        }
        public static VisualElement Switch(bool on)
        {
            var b = new VisualElement { pickingMode = PickingMode.Ignore }; var s = b.style; s.width = 38; s.height = 20; s.flexShrink = 0; Ui.Radius(b, 10); s.backgroundColor = on ? new Color(0.14f, 0.50f, 0.96f) : new Color(0.50f, 0.54f, 0.60f, 0.75f);
            var d = new VisualElement { pickingMode = PickingMode.Ignore }; var q = d.style; q.position = Position.Absolute; q.width = 14; q.height = 14; q.top = 3; q.left = on ? 21 : 3; q.backgroundColor = Color.white; Ui.Radius(d, 7); b.Add(d); return b;
        }
    }

    // A small note in the lower right corner whenever one of them was switched. It takes no clicks and works without the skin.
    public static class Toast
    {
        public static float Aside;  // room for a bar at the right edge
        static float stay = 3.2f; const float Move = 0.18f; static VisualElement box; static float born; static bool? tabs, skin, side, fresh;

        public static void Tick(VisualElement root)
        {
            bool t = Core.Enabled.Value, s = Core.DeskEnabled.Value, d = Core.SideBar.Value, u = Core.Updates.Value;
            if (root != null && root.panel != null)
            {
                if (skin == true && tabs == true && !s && !t) Say(root, "플러그인 꺼짐", Core.DeskKey.Value + " 스킨, " + Core.ToggleKey.Value + " 탭과 창 다시 켜기", false, 5f); else if (skin != null && skin != s) Show(root, Features.Skin, s, Core.DeskKey.Value); else if (tabs != null && tabs != t) Show(root, Features.Tabs, t, Core.ToggleKey.Value); else if (side != null && side != d && !s) Show(root, Features.Side, d, Core.SideKey.Value); else if (fresh != null && fresh != u) Show(root, Features.Update, u, null);
                tabs = t; skin = s; side = d; fresh = u;
            }
            if (box == null) Hint(root); if (box == null) return; float age = Time.realtimeSinceStartup - born; if (box.panel == null || age > stay) { box.RemoveFromHierarchy(); box = null; return; }
            float k = Mathf.Clamp01(Mathf.Min(age, stay - age) / Move); k = k * k * (3f - 2f * k); box.style.opacity = k; box.style.translate = new StyleTranslate(new Translate(new Length((1f - k) * 40f), new Length(0f)));
        }
        static void Show(VisualElement root, string name, bool on, string key) => Say(root, name + (on ? " 켜짐" : " 꺼짐"), key == null ? (on ? "새 버전이 나오면 알려 드립니다" : "새 버전을 확인하지 않습니다") : key + (on ? "로 끄기" : "로 다시 켜기"), on, 3.2f);
        // The light edition has no start menu, so it says once where the colours are.
        static float hint; static void Hint(VisualElement root)
        {
            if (Core.HasSkin || Core.Told.Value || root == null || root.panel == null || !Core.DeskEnabled.Value || Look.Up(root, "PortalScreen") == null) return; float now = Time.realtimeSinceStartup; if (hint == 0) { hint = now + 6f; return; } if (now < hint) return;
            Core.Told.Value = true; Say(root, "FM Windows 저사양 구성", Core.ColourKey.Value + "로 색상 창 열기", true, 9f);
        }
        // For the other plugins: something was done that shows nowhere else.
        public static void Note(string title, string text) { var r = Ui.Root; if (r != null && r.panel != null) Say(r, title, text, true, 2.4f); }
        static void Say(VisualElement root, string title, string text, bool on, float time)
        {
            stay = time;
            if (box != null) box.RemoveFromHierarchy(); born = Time.realtimeSinceStartup; bool light = Core.DeskEnabled.Value && Theme.Light; Color ink = light ? new Color(0.09f, 0.16f, 0.27f) : Color.white, soft = light ? new Color(0.33f, 0.41f, 0.52f) : new Color(0.72f, 0.76f, 0.82f);
            box = new VisualElement { name = "FMWindowsToast", pickingMode = PickingMode.Ignore }; var s = box.style; s.position = Position.Absolute; s.right = 18 + Aside; s.bottom = Updater.Room; s.width = 320; s.height = 72; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.opacity = 0; s.backgroundColor = light ? new Color(0.98f, 0.99f, 1f, 0.98f) : new Color(0.11f, 0.12f, 0.14f, 0.97f); Ui.Radius(box, 12); Ui.Border(box, light ? new Color(0.30f, 0.50f, 0.80f, 0.45f) : new Color(1f, 1f, 1f, 0.20f)); Ui.Pad(box, 14, 0);
            var i = Ui.Img("start.png", 38); i.pickingMode = PickingMode.Ignore; i.style.flexShrink = 0; box.Add(i); var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.marginLeft = 12; c.style.flexGrow = 1; box.Add(c);
            var a = Ui.Text(title, 15); a.style.color = ink; c.Add(a); var b = Ui.Text(text, 12); b.style.color = soft; b.style.marginTop = 3; c.Add(b);
            var dot = new VisualElement { pickingMode = PickingMode.Ignore }; dot.style.width = 9; dot.style.height = 9; dot.style.flexShrink = 0; dot.style.backgroundColor = on ? new Color(0.24f, 0.78f, 0.45f) : new Color(0.60f, 0.63f, 0.68f); Ui.Radius(dot, 4.5f); box.Add(dot);
            root.Add(box); try { Ui.ApplyFont(box); } catch { }
        }
    }
}