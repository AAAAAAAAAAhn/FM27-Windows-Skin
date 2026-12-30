using System;
using System.Collections.Generic;
using FM.UI;
using HarmonyLib;
using UnityEngine.TextCore.Text;

namespace FM27Browser
{
    // The game has four sizes of text in its preferences (90 to 120%) and gives them to its own fonts only: with the font of the skin nothing happened.
    // So the fonts of the skin take that size over, and the player's own percentage goes on top of it, for the game's fonts as well.
    public static class Sizes
    {
        static FontManager game; static readonly Dictionary<IntPtr, FontAsset> ours = new Dictionary<IntPtr, FontAsset>(); static bool again;
        static float Own => Core.DeskEnabled.Value ? Taste.Letters / 100f : 1f;
        static float Game { get { try { int n = game == null ? 100 : game.FontScaling; return n < 50 || n > 200 ? 1f : n / 100f; } catch { return 1f; } } }
        // For letters in a place of fixed size: they grow to 110% and no further.
        public static float Fit(float size) => size * Math.Min(1f, 1.1f / Math.Max(0.5f, Game * Own));
        public static string Say() => "game " + Game + " own " + Own + " fonts " + string.Join(", ", System.Linq.Enumerable.Select(ours.Values, f => f == null ? "gone" : f.name + " " + f.faceInfo.scale));

        public static void Hook(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(FontManager), "RefreshTextScaling"), prefix: new HarmonyMethod(typeof(Sizes), nameof(Before)));
            h.Patch(AccessTools.Method(typeof(FontManager), "ApplyTextScaling"), postfix: new HarmonyMethod(typeof(Sizes), nameof(After)));
        }
        // What is handed over is the size the font has at 100%, never the last one.
        public static void Before(FontManager __instance, ref float __1) { game = __instance; __1 *= Own; }
        public static void After(FontManager __instance) { game = __instance; again = true; }

        public static FontAsset Keep(FontAsset f) { ours[f.Pointer] = f; Set(f); return f; }
        // The game's own way: setting the number alone changes nothing on the screen.
        static void Set(FontAsset f)
        {
            if (game != null) { game.RefreshTextScaling(f, 1f); return; }
            float k = Own; if (Math.Abs(k - 1f) < 0.001f) return; var i = f.faceInfo; i.scale = k; f.faceInfo = i;
        }
        static bool was = true;
        public static void Tick()
        {
            if (was != Core.DeskEnabled.Value) { was = !was; if (Taste.Letters != 100) Again(); }
            if (!again) return; again = false; foreach (var f in ours.Values) if (f != null) Set(f); Theme.Redress();
        }
        public static void Again() { try { if (game != null) game.ApplyTextScaling(game.FontScaling); } catch (Exception e) { Core.L.LogWarning("size of text: " + e.Message); } again = true; }
    }
}
