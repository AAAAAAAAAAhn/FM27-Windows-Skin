using System;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    public static class Input
    {
        static SIButton wait; static int waitFrames;
        public static bool Ctrl, Shift, Alt;

        public static bool Typing() { try { return FM.UI.FMNavigationManager.IsEditingText(); } catch { return false; } }
        static bool Hit(Key k) => Keyboard.current[k].wasPressedThisFrame;

        // Also true for a modifier that went down and up again within one frame.
        static bool Down(UnityEngine.InputSystem.Controls.ButtonControl k) => k.isPressed || k.wasPressedThisFrame || k.wasReleasedThisFrame;
        static bool pCtrl, pShift, pAlt;

        class Combo { public string Text; public Key Key; public bool C, S, A; }
        static readonly Combo browserKey = new Combo(), deskKey = new Combo(), sideKey = new Combo(), startKey = new Combo();
        static bool ComboHit(Combo k, string text, Key fallback)
        {
            if (k.Text != text)
            {
                k.Text = text; k.C = k.S = k.A = false; k.Key = Key.None;
                foreach (var raw in text.Split('+'))
                {
                    var s = raw.Trim();
                    if (s.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) k.C = true;
                    else if (s.Equals("Shift", StringComparison.OrdinalIgnoreCase)) k.S = true;
                    else if (s.Equals("Alt", StringComparison.OrdinalIgnoreCase)) k.A = true;
                    else if (!Enum.TryParse(s, true, out k.Key)) k.Key = Key.None;
                }
                if (k.Key == Key.None) { Plugin.L.LogWarning("단축키 \"" + text + "\" 를 읽을 수 없어 Ctrl+Shift+" + fallback + " 를 씁니다"); k.Key = fallback; k.C = k.S = true; k.A = false; }
            }
            return Ctrl == k.C && Shift == k.S && Alt == k.A && Hit(k.Key);
        }
        // Ctrl/Shift+click in a table means multi-select there; a button that takes Ctrl itself has already acted.
        static bool MayPress(SIButton b, bool middle)
        {
            if (middle) return true;
            if (UiFind.Up<StreamedTable>(b) != null) return false;
            try { var c = b.clickable; if (c != null) foreach (var f in c.activators) if (f.button == UnityEngine.UIElements.MouseButton.LeftMouse && (f.modifiers & (EventModifiers.Control | EventModifiers.Shift)) != 0) return false; } catch { }
            return true;
        }

        public static void Tick()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb == null) return;
            Ctrl = Down(kb.ctrlKey); Shift = Down(kb.shiftKey); Alt = Down(kb.altKey);
            if (ComboHit(deskKey, Plugin.DeskKey.Value, Key.D)) Features.SetSkin(!Plugin.DeskEnabled.Value);
            if (Desk.Shown && ComboHit(startKey, Plugin.StartKey.Value, Key.A)) Desk.ToggleStart();
            if (!Plugin.DeskEnabled.Value && ComboHit(sideKey, Plugin.SideKey.Value, Key.E)) Features.SetSide(!Plugin.SideBar.Value);
            if (ComboHit(browserKey, Plugin.ToggleKey.Value, Key.B)) Features.SetTabs(!Plugin.Enabled.Value);
            if (Bar.Shown || Desk.Shown) KeyGuard.Prepare();
            KeyGuard.Set((Bar.Shown || Desk.Shown) && Ctrl && !Alt);
            if (Desk.MenuOpen && Hit(Key.Escape)) Desk.Escape();
            if (mouse != null && !Bar.Busy)
            {
                if (mouse.leftButton.wasPressedThisFrame) { pCtrl = Ctrl; pShift = Shift; pAlt = Alt; }
                if (Updater.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame)) return;
                if (Desk.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame, mouse.rightButton.wasReleasedThisFrame, mouse.middleButton.wasReleasedThisFrame, pCtrl, pShift)) return;
            }
            if (!Plugin.Enabled.Value || !Bar.Shown) { wait = null; return; }

            if (Ctrl && !Alt && !Typing() && !Search.Active)
            {
                if (Hit(Key.Tab)) Tabs.Cycle(Shift ? -1 : 1);
                else if (Hit(Key.W) && !Shift) { if (Windows.Focus != null) Windows.Close(Windows.Focus); else Tabs.Close(Tabs.Active); }
                else if (Hit(Key.T)) { if (Shift) Tabs.Reopen(); else Tabs.New(); }
                else if (Hit(Key.N) && !Shift) Tabs.PopOut();
                else if (!Shift) for (int i = 0; i < 9; i++) if (Hit(Key.Digit1 + i)) Tabs.Switch(i == 8 ? Tabs.All.Count - 1 : i);
            }
            if (wait != null && --waitFrames <= 0)
            {
                var b = wait; wait = null;
                if (Tabs.Armed) { Plugin.L.LogInfo("Click ignored by the game, pressing the button"); b.SimulateButtonClick(false); }
            }
            if (mouse == null) return;
            var pos = mouse.position.ReadValue(); var lb = mouse.leftButton;
            if (Bar.Pointer(pos, lb.wasPressedThisFrame, lb.isPressed, lb.wasReleasedThisFrame, mouse.middleButton.wasReleasedThisFrame)) return;
            // Like a browser, the modifiers count from the moment the button goes down.
            if (lb.wasPressedThisFrame) { pCtrl = Ctrl; pShift = Shift; pAlt = Alt; if (!pCtrl && !pShift) { Tabs.Cancel(); wait = null; } }
            bool shiftLeft = pShift && !pCtrl && !pAlt && lb.wasReleasedThisFrame;
            bool middle = mouse.middleButton.wasReleasedThisFrame, ctrlLeft = pCtrl && !pAlt && mouse.leftButton.wasReleasedThisFrame;
            if (middle || ctrlLeft || shiftLeft)
            {
                var el = UiFind.At(pos);
                var b = UiFind.Up<SIButton>(el);
                if (shiftLeft) Tabs.ArmWindow(1.5f); else Tabs.Arm(1.5f, Plugin.Background.Value && !pShift);
                if (b != null && MayPress(b, middle)) { wait = b; waitFrames = middle ? 1 : 4; }
            }
        }
    }
}
