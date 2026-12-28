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

        public static bool Typing() { try { return FM.UI.FMNavigationManager.IsEditingText(); } catch { return false; } }
        static bool Hit(Key k) => Keyboard.current[k].wasPressedThisFrame;

        static bool pCtrl, pShift, pAlt; static readonly Keys.Combo browserKey = new Keys.Combo(), deskKey = new Keys.Combo(), sideKey = new Keys.Combo(), startKey = new Keys.Combo();
        static bool Ctrl => Keys.Ctrl; static bool Shift => Keys.Shift; static bool Alt => Keys.Alt;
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
            Keys.Tick(); Picker.Key();
            if (deskKey.Hit(Core.DeskKey.Value, Key.D)) Features.SetSkin(!Core.DeskEnabled.Value);
            if (Shell.Now.Shown && startKey.Hit(Core.StartKey.Value, Key.A)) Shell.Now.ToggleMenu();
            if (!Core.SkinOn && sideKey.Hit(Core.SideKey.Value, Key.E)) Features.SetSide(!Core.SideBar.Value);
            if (browserKey.Hit(Core.ToggleKey.Value, Key.B)) Features.SetTabs(!Core.Enabled.Value);
            if (Bar.Shown || Shell.Now.Shown) KeyGuard.Prepare();
            KeyGuard.Set((Bar.Shown || Shell.Now.Shown) && Ctrl && !Alt);
            if (Shell.Now.MenuOpen && Hit(Key.Escape)) Shell.Now.Escape();
            if (mouse != null && !Bar.Busy)
            {
                if (mouse.leftButton.wasPressedThisFrame) { pCtrl = Ctrl; pShift = Shift; pAlt = Alt; }
                if (Updater.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame)) return;
                if (Picker.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame)) { if (mouse.leftButton.wasPressedThisFrame) Windows.Touch(Ui.ToPanel(mouse.position.ReadValue())); return; }
                if (Shell.Now.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame, mouse.rightButton.wasReleasedThisFrame, mouse.middleButton.wasReleasedThisFrame, pCtrl, pShift)) return;
            }
            if (!Core.Enabled.Value || !Bar.Shown)
            {
                // Without tabs there can still be a window of our own.
                wait = null; if (mouse != null && Windows.Mine) Bar.Pointer(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame, false); return;
            }

            if (Ctrl && !Alt && !Typing() && !Shell.Now.Typing && !Picker.Typing)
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
                if (Tabs.Armed) { Core.L.LogInfo("Click ignored by the game, pressing the button"); b.SimulateButtonClick(false); }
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
                if (shiftLeft) Tabs.ArmWindow(1.5f); else Tabs.Arm(1.5f, Core.Background.Value && !pShift);
                if (b != null && MayPress(b, middle)) { wait = b; waitFrames = middle ? 1 : 4; }
            }
        }
    }
}
