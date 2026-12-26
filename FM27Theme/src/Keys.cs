using System;
using UnityEngine.InputSystem;

namespace FM27Browser
{
    // Shortcuts as they are written in the settings: "Ctrl+Shift+B".
    public static class Keys
    {
        public static bool Ctrl, Shift, Alt;
        // Also true for a modifier that went down and up again within one frame.
        static bool Down(UnityEngine.InputSystem.Controls.ButtonControl k) => k.isPressed || k.wasPressedThisFrame || k.wasReleasedThisFrame;
        public static void Tick() { var kb = Keyboard.current; if (kb == null) return; Ctrl = Down(kb.ctrlKey); Shift = Down(kb.shiftKey); Alt = Down(kb.altKey); }

        public class Combo
        {
            string text; Key key; bool c, s, a;
            public bool Hit(string wanted, Key fallback)
            {
                if (text != wanted)
                {
                    text = wanted; c = s = a = false; key = Key.None;
                    foreach (var raw in wanted.Split('+'))
                    {
                        var x = raw.Trim();
                        if (x.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) c = true;
                        else if (x.Equals("Shift", StringComparison.OrdinalIgnoreCase)) s = true;
                        else if (x.Equals("Alt", StringComparison.OrdinalIgnoreCase)) a = true;
                        else if (!Enum.TryParse(x, true, out key)) key = Key.None;
                    }
                    if (key == Key.None) { Core.L.LogWarning("단축키 \"" + wanted + "\" 를 읽을 수 없어 Ctrl+Shift+" + fallback + " 를 씁니다"); key = fallback; c = s = true; a = false; }
                }
                return Ctrl == c && Shift == s && Alt == a && Keyboard.current[key].wasPressedThisFrame;
            }
        }
    }
}
