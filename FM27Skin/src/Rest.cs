using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // While another window is in front the game draws fewer pictures a second. Not during a match, and not while days go by or anything loads. Whatever was set comes back at once.
    public static class Rest
    {
        const int Few = 15; static bool on; static int rate, sync; static float next, away = -1f;
        public static void Tick(VisualElement root, bool want)
        {
            bool here = Front(); if (here || !want) { away = -1f; if (on) Back(); return; } float now = Time.realtimeSinceStartup; if (away < 0f) away = now; if (now < next) return; next = now + 0.3f;
            bool busy = root == null || Flow.Going(root) || Look.Up(root, "LoadGameLoadingScreen") != null || Look.Up(root, "OverviewPrototype") != null || Look.Up(root, "TeamNewsPanel") != null || Look.Up(root, "OverviewTitleBar") == null && Look.Up(root, "MainMenu") == null;
            if (busy) { if (on) Back(); away = now; return; } if (now - away < 2f) return;
            if (!on) { rate = Application.targetFrameRate; sync = QualitySettings.vSyncCount; on = true; } if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0; if (Application.targetFrameRate != Few) Application.targetFrameRate = Few;
        }
        // Asked of Windows: the game itself may go on saying that it is in front.
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern System.IntPtr GetForegroundWindow(); [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(System.IntPtr window, out uint process);
        static readonly uint own = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        static bool Front() { var w = GetForegroundWindow(); if (w == System.IntPtr.Zero) return Application.isFocused; GetWindowThreadProcessId(w, out uint p); return p == own; }
        static void Back() { on = false; Application.targetFrameRate = rate; QualitySettings.vSyncCount = sync; }
        public static string Dump() => "resting=" + on + " focused=" + Front() + "/" + Application.isFocused + " rate=" + Application.targetFrameRate + " sync=" + QualitySettings.vSyncCount + " fps=" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0") + " was " + rate + "/" + sync;
    }
}
