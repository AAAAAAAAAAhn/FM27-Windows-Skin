using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine.InputSystem;
using UnityEngine;

namespace FM27Browser
{
    // The game binds 1-6, N, W ... without modifiers, so Ctrl+1 would also open the Portal.
    // While Ctrl is held those single-key actions are switched off, and only those we switched off come back.
    public static class KeyGuard
    {
        static readonly HashSet<string> Ours = new HashSet<string> { "w", "t", "n", "d", "a", "u", "1", "2", "3", "4", "5", "6", "7", "8", "9", "tab" };
        static readonly List<InputAction> off = new List<InputAction>();
        static List<InputAction> found;

        static List<InputAction> Find()
        {
            var r = new List<InputAction>();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<InputActionAsset>()))
            {
                var maps = o.Cast<InputActionAsset>().m_ActionMaps; if (maps == null) continue;
                foreach (var map in maps)
                {
                    var bs = map.m_Bindings; var acts = map.m_Actions; if (bs == null || acts == null) continue;
                    foreach (var b in bs)
                    {
                        string path = b.effectivePath;
                        if (b.isPartOfComposite || path == null || !path.StartsWith("<Keyboard>/") || !Ours.Contains(path.Substring(11).ToLowerInvariant())) continue;
                        foreach (var a in acts) if (a.name == b.action || a.id.ToString() == b.action) { r.Add(a); break; }
                    }
                }
            }
            Core.L.LogInfo("Key guard: " + string.Join(", ", r.ConvertAll(a => a.name)));
            return r;
        }
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        static bool hooked; public static Func<bool> Wanted = () => false;  // set by the browser plugin
        static readonly Key[] keys = { Key.W, Key.T, Key.N, Key.D, Key.A, Key.U, Key.Tab, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };

        // Ctrl and the letter can arrive in the same frame, and then the game would act on the letter before our Update.
        // So the real Ctrl state is also read just before the game handles its input.
        public static void Prepare()
        {
            if (found == null || found.Count == 0) found = Find();
            if (hooked) return; hooked = true;
            InputSystem.add_onBeforeUpdate(DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(new Action(BeforeInput)));
        }
        static void BeforeInput()
        {
            try { if ((Wanted()) && Application.isFocused && GetAsyncKeyState(0x11) != 0 && (GetAsyncKeyState(0x12) & 0x8000) == 0) Set(true); } catch { }
        }
        static bool KeyDown() { var kb = Keyboard.current; if (kb != null) foreach (var k in keys) if (kb[k].isPressed) return true; return false; }

        public static void Set(bool block)
        {
            if (!block && off.Count > 0 && (KeyDown() || Blocked)) return;
            if (block && off.Count == 0)
            {
                if (found == null || found.Count == 0) found = Find();
                foreach (var a in found) if (a.enabled) { a.Disable(); off.Add(a); }
            }
            else if (!block && off.Count > 0) { foreach (var a in off) a.Enable(); off.Clear(); }
        }
        // While somebody types in our search field, no key may act on the game (space would press Continue).
        static readonly List<InputAction> muted = new List<InputAction>(); static List<InputAction> letters; public static bool Blocked;
        public static void Block(bool on)
        {
            if (on == Blocked) return; Blocked = on;
            if (!on) { foreach (var a in muted) a.Enable(); muted.Clear(); return; }
            if (letters == null || letters.Count == 0)
            {
                letters = new List<InputAction>(); var plain = new HashSet<string> { "space", "enter", "numpadenter", "backspace", "delete", "tab", "uparrow", "downarrow", "leftarrow", "rightarrow", "anykey", "comma", "period", "slash", "minus", "equals", "semicolon", "quote", "backquote", "leftbracket", "rightbracket", "backslash" };
                foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<InputActionAsset>()))
                {
                    var maps = o.Cast<InputActionAsset>().m_ActionMaps; if (maps == null) continue;
                    foreach (var map in maps)
                    {
                        var bs = map.m_Bindings; var acts = map.m_Actions; if (bs == null || acts == null || map.name == "UI") continue;
                        foreach (var b in bs)
                        {
                            string path = b.effectivePath; if (path == null || !path.StartsWith("<Keyboard>/")) continue; string k = path.Substring(11).ToLowerInvariant(); if (k.Length > 1 && !plain.Contains(k)) continue;
                            foreach (var a in acts) if (a.name == b.action || a.id.ToString() == b.action) { if (!letters.Exists(x => x.Pointer == a.Pointer)) letters.Add(a); break; }
                        }
                    }
                }
                Core.L.LogInfo("Typing guard: " + letters.Count + " actions");
            }
            foreach (var a in letters) if (a.enabled && !off.Exists(x => x.Pointer == a.Pointer)) { a.Disable(); muted.Add(a); }
        }
        public static string Dump() => "found=" + (found == null ? -1 : found.Count) + " off=" + off.Count;
    }
}
