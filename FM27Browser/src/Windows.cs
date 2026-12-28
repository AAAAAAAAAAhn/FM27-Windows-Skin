using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;
using Panel = SI.Bindable.Panel;

namespace FM27Browser
{
    public class Win { public Panel P; public uint Ident; public string Title, Screen; public Tab Tab; public Rect R; public bool Min, Max, WasMax; public Vector2 Natural; public VisualElement Layer, Frame, Bar, BMin, BMax, BClose, Grip; public Label Text; public VisualElement Own; public Action Shut; public Func<float, VisualElement> Icon; public Il2CppSystem.Collections.Generic.List<Panel> OpenList; }

    // A window holds a live game screen. It is taken out of the game's list of open screens,
    // otherwise the next navigation in the main view would close it.
    public static class Windows
    {
        public const float TitleH = 30f;
        public static readonly List<Win> All = new List<Win>();
        public static Win Focus;
        static bool dropAll; static uint nextIdent = 0x40000000;

        static void ClearStyle(VisualElement e)
        {
            var s = e.style; var n = StyleKeyword.Null;
            s.position = n; s.left = n; s.top = n; s.right = n; s.bottom = n; s.width = n; s.height = n; s.transformOrigin = n; s.scale = n;
        }

        public static bool Settled(Panel p) { try { var b = p.worldBound; return b.width > 100 && b.x > -500 && b.x < 5000 && p.resolvedStyle.display != DisplayStyle.None; } catch { return false; } }

        public static Panel Find(uint ident)
        {
            var l = new Il2CppSystem.Collections.Generic.List<Panel>(); PanelManager.Instance.GetAllOpenPanels(l);
            for (int i = 0; i < l.Count; i++) if (l[i].Identifier == ident) return l[i];
            return null;
        }
        // The game may show a history entry in a panel it already had open for the same kind of screen; that panel keeps its old number.
        public static Panel FindByName(string name)
        {
            var l = new Il2CppSystem.Collections.Generic.List<Panel>(); PanelManager.Instance.GetAllOpenPanels(l);
            for (int i = l.Count - 1; i >= 0; i--) { var p = l[i]; if (p.name == name && !All.Exists(w => w.P != null && w.P.Pointer == p.Pointer) && Settled(p)) return p; }
            return null;
        }
        static Il2CppSystem.Collections.Generic.List<Panel> OpenListOf(Panel p)
        {
            var layers = new Il2CppSystem.Collections.Generic.List<PanelManager.LayerInfo>();
            layers = PanelManager.Instance.GetLayersForDocument(p.Document.Handle, layers);
            for (int i = 0; i < layers.Count; i++) { var o = layers[i].Open; if (o != null) for (int k = 0; k < o.Count; k++) if (o[k].Pointer == p.Pointer) return o; }
            return null;
        }

        // Taking an element out of its parent makes the game let go of its data, and not everything is taken up again: buttons in a group and the
        // position lists of the squad stay dead. So the screen never leaves the panel on its way: the "no panel" between the two parents is held back.
        static IntPtr moving; static bool patched;
        static bool KeepPanel(VisualElement __instance, BaseVisualElementPanel p) => moving == IntPtr.Zero || p != null || __instance.Pointer != moving;
        static void Move(VisualElement e, VisualElement to)
        {
            if (!patched) { patched = true; try { new HarmonyLib.Harmony(Plugin.Guid + ".move").Patch(HarmonyLib.AccessTools.Method(typeof(VisualElement), "SetPanel"), prefix: new HarmonyLib.HarmonyMethod(typeof(Windows), nameof(KeepPanel))); } catch (Exception x) { Core.L.LogWarning("window move: " + x.Message); } }
            moving = e.panel != null && to.panel != null && e.panel.Pointer == to.panel.Pointer ? e.Pointer : IntPtr.Zero;
            try { to.Add(e); } finally { moving = IntPtr.Zero; }
        }

        public static bool Adopt(uint ident, string title, Tab tab = null, Vector2? at = null)
        {
            var p = Find(ident) ?? (tab == null ? null : FindByName(Tabs.ScreenOf(tab))); if (p == null) { Core.L.LogWarning("window: panel " + ident + " not found"); return false; }
            var open = OpenListOf(p); if (open == null || Bar.Host == null) { Core.L.LogWarning("window: layer not found"); return false; }
            var b = p.worldBound; var host = Bar.Host.worldBound;
            var w = new Win { P = p, Ident = ident, Title = title, Layer = p.parent, OpenList = open, Natural = new Vector2(b.width > 600 ? b.width : host.width, b.height > 300 ? b.height : host.height * 0.88f) };
            float k = 28f * (All.Count % 6);
            w.R = new Rect(host.width * 0.18f + k, host.height * 0.16f + k, host.width * 0.62f, host.height * 0.66f);
            if (at.HasValue) { w.R.x = at.Value.x; w.R.y = at.Value.y; }
            w.Tab = tab; w.Screen = Tabs.ScreenOf(tab);
            open.Remove(p);
            // The main view reopens the same screen under the same number; a shared number would let closing one close the other.
            p._Identifier_k__BackingField = nextIdent; w.Ident = nextIdent++;
            PanelManager.Instance.RegisterElementThatRemainsAliveAfterDetach(p);
            Make(w); Move(p, w.Frame); Stand(w);
            Core.L.LogInfo("Window opened: " + title);
            return true;
        }
        // A window of the plugin's own (the settings): moved, sized, put away and shown on the taskbar like every other, but there is no screen of the game in it.
        public static bool Mine => All.Exists(w => w.Own != null);
        public static Win Open(string title, VisualElement body, Vector2 natural, Func<float, VisualElement> icon, Action shut)
        {
            if (Bar.Host == null) return null; Bar.Ready(); var h = Bar.Host.worldBound; var w = new Win { Own = body, Title = title, Natural = natural, Icon = icon, Shut = shut, Ident = nextIdent++ };
            float a = h.width > 400f ? h.width : Css.Area().x, b = h.height > 200f ? h.height : Css.Area().y - 110f, k = Mathf.Min(1f, Mathf.Min(a * 0.94f / natural.x, b * 0.94f / (natural.y + TitleH))); w.R = new Rect(0, 0, natural.x * k, natural.y * k + TitleH); w.R.x = (a - w.R.width) / 2; w.R.y = (b - w.R.height) / 2;
            Make(w); w.Frame.Add(body); Stand(w); return w;
        }
        // The game may build its document anew; a window of our own then moves over.
        public static void Keep(Win w) { if (w.Frame.panel == null && Bar.Host != null && Bar.Host.panel != null) { Bar.Host.Add(w.Frame); Apply(w); } }
        // The window under a click that somebody else has already used comes to the front all the same.
        public static void Touch(Vector2 p) { var w = All.FindLast(x => !x.Min && x.Frame.panel != null && x.Frame.worldBound.Contains(p)); if (w != null) { Front(w); Focus = w; } }
        static void Stand(Win w)
        {
            w.Grip = Ui.Box(new Color(0.24f, 0.63f, 1f, 0.9f)); w.Grip.style.position = Position.Absolute; w.Grip.style.right = 0; w.Grip.style.bottom = 0; w.Grip.style.width = 12; w.Grip.style.height = 12; w.Frame.Add(w.Grip);
            All.Add(w); Focus = w; Apply(w); Bar.Dirty(); Bar.Pop(w);
        }
        static void Make(Win w)
        {
            w.Frame = Ui.Box(Color.clear); Ui.Radius(w.Frame, 12); w.Frame.style.position = Position.Absolute; w.Frame.style.overflow = Overflow.Hidden;
            Ui.Border(w.Frame, new Color(0.49f, 0.72f, 1f, 0.75f));
            w.Bar = Ui.Box(Color.clear); w.Bar.style.height = TitleH; w.Bar.style.flexDirection = FlexDirection.Row; w.Bar.style.flexShrink = 0;
            w.Text = Ui.Text(w.Title, 12); w.Text.style.flexGrow = 1; w.Text.style.marginLeft = 8; w.Bar.Add(w.Text);
            w.BMin = Bar.Button("–"); w.BMax = Bar.Button("□"); w.BClose = Bar.Button("×"); Dress(w);
            try { Ui.ApplyFont(w.Bar); } catch { } w.Frame.Add(w.Bar); Bar.Host.Add(w.Frame);
        }

        // Windows style: wide buttons on the right. Dock style: three lights on the left and the title in the middle.
        public static void Dress(Win w)
        {
            // The title bar is blue in the dark theme and pale in the light one; the letters and signs follow.
            w.Frame.style.backgroundColor = Theme.C(new Color(0.03f, 0.08f, 0.19f, 1f)); w.Bar.style.backgroundImage = new StyleBackground(Ui.Tex(Theme.Light || Theme.Gray ? "s_nav.png" : "s_btn.png")); w.Text.style.color = Theme.C(new Color(0.92f, 0.93f, 0.96f, 1f));
            bool mac = Shell.Now.IsDock; foreach (var b in new[] { w.BMin, w.BMax, w.BClose }) b.RemoveFromHierarchy(); w.BMin = Bar.Button("–"); w.BMax = Bar.Button("□"); w.BClose = Bar.Button("×"); w.Text.RemoveFromHierarchy();
            w.Text.style.unityTextAlign = mac ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft; w.Text.style.marginLeft = mac ? 0 : 12; w.Text.style.marginRight = mac ? 76 : 0; w.Bar.style.alignItems = mac ? Align.Center : Align.Stretch; w.Bar.style.paddingLeft = mac ? 10 : 0; Ui.Radius(w.Frame, mac ? 16 : 10);
            void Light(VisualElement b, Color c) { var s = b.style; s.width = mac ? 14 : 44; s.height = mac ? 14 : StyleKeyword.Auto; s.marginRight = mac ? 8 : 0; Ui.Radius(b, mac ? 7 : 0); s.backgroundImage = mac ? new StyleBackground(Ui.Tex("dot.png")) : StyleKeyword.Null; s.unityBackgroundImageTintColor = mac ? c : StyleKeyword.Null; for (int i = 0; i < b.hierarchy.childCount; i++) b.hierarchy[i].style.display = mac ? DisplayStyle.None : DisplayStyle.Flex; }
            Light(w.BClose, new Color(1f, 0.37f, 0.34f, 1f)); Light(w.BMin, new Color(1f, 0.74f, 0.18f, 1f)); Light(w.BMax, new Color(0.16f, 0.79f, 0.25f, 1f));
            if (mac) { w.Bar.Add(w.BClose); w.Bar.Add(w.BMin); w.Bar.Add(w.BMax); w.Bar.Add(w.Text); } else { w.Bar.Add(w.Text); w.Bar.Add(w.BMin); w.Bar.Add(w.BMax); w.Bar.Add(w.BClose); }
        }

        public static void Apply(Win w)
        {
            var f = w.Frame.style; var h = Bar.Host.worldBound;
            if (w.Max && !w.Min) Bar.MeasureRoom(!w.WasMax); w.WasMax = w.Max;
            f.display = w.Min ? DisplayStyle.None : DisplayStyle.Flex;
            // Without a layout yet (skin switched on or off) there is nothing to fit into; Tick comes back once there is.
            if (!(h.width > 400f && h.height > 200f)) { fit = Vector2.zero; return; }
            w.R.width = Mathf.Clamp(w.R.width, 360f, h.width); w.R.height = Mathf.Clamp(w.R.height, 200f, h.height);
            w.R.x = Mathf.Clamp(w.R.x, 80f - w.R.width, h.width - 80f); w.R.y = Mathf.Clamp(w.R.y, 0f, h.height - TitleH);
            var r = w.Max ? new Rect(Room.Left, Room.Top, h.width - Room.Left - Room.Right, h.height - Room.Top) : w.R;
            f.left = r.x; f.top = r.y; f.width = r.width; f.height = r.height;
            w.Grip.style.display = w.Max ? DisplayStyle.None : DisplayStyle.Flex;
            float scale = Mathf.Clamp(w.Own != null ? Mathf.Min(r.width / w.Natural.x, (r.height - TitleH) / w.Natural.y) : r.width / w.Natural.x, 0.35f, 1f);
            var s = (w.Own ?? w.P).style;
            s.position = Position.Absolute; s.left = 0; s.top = TitleH; s.right = StyleKeyword.Auto; s.bottom = StyleKeyword.Auto;
            s.width = r.width / scale; s.height = (r.height - TitleH) / scale;
            s.transformOrigin = new StyleTransformOrigin(new TransformOrigin(new Length(0f), new Length(0f), 0f));
            s.scale = new StyleScale(new Scale(new Vector3(scale, scale, 1f)));
        }
        public static void Front(Win w) { if (All.Count > 0 && All[All.Count - 1] == w) return; w.Frame.BringToFront(); All.Remove(w); All.Add(w); }

        public static void Close(Win w)
        {
            All.Remove(w); if (Focus == w) Focus = null; Bar.Dirty();
            if (w.Own != null) { w.Frame.RemoveFromHierarchy(); w.Shut?.Invoke(); return; }
            try
            {
                ClearStyle(w.P);
                w.OpenList.Add(w.P); w.Layer.Add(w.P);
                PanelManager.Instance.UnregisterElementThatRemainsAliveAfterDetach(w.P);
                Tabs.Quiet(() => PanelManager.Instance.Close(w.P, PanelCloseOptions.SkipTransition));
            }
            catch (Exception e) { Core.L.LogWarning("window close: " + e.Message); }
            try { w.Frame.RemoveFromHierarchy(); } catch { }
        }
        public static void CloseAll() { foreach (var w in All.ToArray()) if (w.Own == null) Close(w); }
        public static void Forget() => dropAll = true;
        static Vector2 fit;
        // The menu opens its screen in the main view. If a maximised window hides that view, the window steps aside once the new screen is there.
        static float lookUntil; static int lookCount; static (int, int, int) look;
        static (int, int, int) Where() { var m = Tabs.Mgr; return m == null || m.m_history == null ? (-1, -1, -1) : (Tabs.Active, m.m_current.Value, m.m_history.Count); }
        public static void Look()
        {
            if (Bar.InNav || !All.Exists(w => w.Max && !w.Min)) return;
            look = Where(); lookCount = All.Count; lookUntil = Time.realtimeSinceStartup + 3f;
        }
        static void Aside()
        {
            if (lookUntil <= 0) return;
            if (Time.realtimeSinceStartup > lookUntil || All.Count != lookCount) { lookUntil = 0; return; }
            if (Tabs.Armed || Where() == look) return;
            lookUntil = 0; foreach (var w in All) if (w.Max && !w.Min) { w.Min = true; if (Focus == w) Focus = null; Apply(w); } Bar.Dirty();
        }
        public static void Tick()
        {
            if (dropAll) { dropAll = false; CloseAll(); }
            Aside();
            if (All.Count == 0 || Bar.Host == null || Bar.Host.panel == null) return;
            var b = Bar.Host.worldBound; if (!(b.width > 400f && b.height > 200f) || (Mathf.Abs(b.width - fit.x) < 0.5f && Mathf.Abs(b.height - fit.y) < 0.5f)) return;
            fit = new Vector2(b.width, b.height); foreach (var w in All) Apply(w);
        }
    }
}
