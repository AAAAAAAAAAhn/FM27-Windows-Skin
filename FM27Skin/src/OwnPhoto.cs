using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Own photos: a right click on the photo of somebody puts a picture of the player's own in its place, wherever the game shows that person, or gives the game's back.
    // The game asks for a photo by a name like person_123; for names with a file here the picture of the file is handed over instead.
    public static class OwnPhoto
    {
        const int Size = 420; static readonly Dictionary<IntPtr, (SIImage E, string Name)> seen = new Dictionary<IntPtr, (SIImage, string)>(); static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>(); static HashSet<string> have; static bool on; static float next;
        public static string Folder => Path.Combine(Taste.Beside, "photos"); static string At(string name) => Path.Combine(Folder, name + ".png");
        public static void Hook(Harmony h) => h.Patch(AccessTools.Method(typeof(SIImage), "SetImage", new[] { typeof(string), typeof(Il2CppSystem.Object) }), prefix: new HarmonyMethod(typeof(OwnPhoto), nameof(Asked)));
        static bool IsPhoto(string s) => s != null && (s.StartsWith("person_") || s.StartsWith("newgen_")) && s.Length > 7 && s.Length < 24 && char.IsDigit(s[7]) && s.Substring(7).IndexOfAny(new[] { '/', '\\', '.', ':' }) < 0;
        // Before a match the game sometimes cannot make up its mind about the size of one photo in the line-ups: it goes back and forth by a pixel and cuts the picture anew each time,
        // four times a second, which other plugins that show the line-ups pass on as a flicker. A photo that does so is held at one size.
        class Sway { public int Wide, Before, Turns; public IntPtr Of; public bool Held; }
        static VisualElement lineup; static float look; static readonly Dictionary<IntPtr, Sway> sways = new Dictionary<IntPtr, Sway>();
        static void Steady()
        {
            if (Look.Turn(ref look, 0.3f)) { var root = UiFind.Main()?.rootVisualElement; lineup = root == null ? null : Look.Up(root, "TeamLineupPanel"); if (lineup == null && sways.Count > 0) sways.Clear(); }
            if (lineup == null || lineup.panel == null) return;
            foreach (var s in seen.Values)
            {
                var e = s.E; if (e.panel == null || e.image == null) continue; if (!sways.TryGetValue(e.Pointer, out var w)) sways[e.Pointer] = w = new Sway(); if (w.Held || w.Of == e.image.Pointer) continue; w.Of = e.image.Pointer; int n = e.image.width;
                if (n == w.Before && n != w.Wide && Mathf.Abs(n - w.Wide) <= 3) w.Turns++; else w.Turns = 0; w.Before = w.Wide; w.Wide = n; if (w.Turns < 2) continue;
                var r = e.layout; Core.L.LogInfo("steady " + s.Name + " " + w.Before + "/" + w.Wide + " layout=" + r + " world=" + e.worldBound); if (r.width < 8f || r.height < 8f) continue; w.Held = true; var q = e.style; q.width = q.minWidth = q.maxWidth = r.width; q.height = q.minHeight = q.maxHeight = r.height; q.flexGrow = 0; q.flexShrink = 0;
            }
        }
        static bool Asked(SIImage __instance, string __0)
        {
            try
            {
                if (__instance == null) return true; if (!IsPhoto(__0)) { if (seen.Count > 0) seen.Remove(__instance.Pointer); return true; } seen[__instance.Pointer] = (__instance, __0); if (!on || !Have(__0)) return true;
                var t = Load(__0); if (t == null) return true; __instance.ClearImage(); __instance.SetImage(t); seen[__instance.Pointer] = (__instance, __0); return false;
            }
            catch (Exception e) { Core.L.LogWarning("own photo: " + e.Message); return true; }
        }
        static bool Have(string name) { if (have == null) { have = new HashSet<string>(); try { if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder, "*.png")) have.Add(Path.GetFileNameWithoutExtension(f)); } catch { } } return have.Contains(name); }
        static Texture2D Load(string name)
        {
            if (made.TryGetValue(name, out var t) && t != null) return t; t = Square(At(name)); if (t != null) made[name] = t; return t;
        }
        // Square like the photos of the game: the middle from left to right, and rather the upper part, where a face is.
        static Texture2D Square(string file)
        {
            Texture2D from = null; RenderTexture to = null; var was = RenderTexture.active;
            try
            {
                from = new Texture2D(2, 2, TextureFormat.RGBA32, true); if (!ImageConversion.LoadImage(from, File.ReadAllBytes(file)) || from.width < 16 || from.height < 16) return null; from.filterMode = FilterMode.Trilinear;
                float shape = from.width / (float)from.height; var part = shape > 1f ? new Vector2(1f / shape, 1f) : new Vector2(1f, shape); int n = Mathf.Min(Size, Mathf.Min(from.width, from.height)); to = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32); Graphics.Blit(from, to, part, new Vector2((1f - part.x) / 2f, (1f - part.y) * 0.85f)); RenderTexture.active = to;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, n, n), 0, 0); t.Apply(true, false); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.hideFlags = HideFlags.HideAndDontSave; return t;
            }
            catch (Exception e) { Core.L.LogWarning("own photo: " + e.Message); return null; }
            finally { RenderTexture.active = was; if (to != null) RenderTexture.ReleaseTemporary(to); if (from != null) UnityEngine.Object.Destroy(from); }
        }
        public static void Tick(bool want)
        {
            Steady();
            if (want != on) { on = want; foreach (var s in new List<(SIImage E, string Name)>(seen.Values)) if (Have(s.Name)) Again(s.E, s.Name); }
            if (!Look.Turn(ref next, 5f)) return; List<IntPtr> gone = null; foreach (var s in seen) if (s.Value.E.panel == null) (gone ??= new List<IntPtr>()).Add(s.Key); if (gone != null) foreach (var g in gone) seen.Remove(g);
        }
        static void Again(SIImage e, string name) { try { if (e.panel == null) return; e.ClearImage(); e.SetImage(name, null); } catch { } }
        static void Everywhere(string name) { foreach (var s in new List<(SIImage E, string Name)>(seen.Values)) if (s.Name == name) Again(s.E, name); }
        // ---- the small menu
        public static bool Right(Vector2 screen)
        {
            if (!on) return false; var p = Ui.ToPanel(screen); string who = null; float best = 1e9f; foreach (var s in seen.Values) { var e = s.E; if (e.panel == null || !UiFind.Visible(e)) continue; var r = e.worldBound; if (r.width < 40f || r.height < 40f || !r.Contains(p) || r.width * r.height >= best || !Free(e, p)) continue; best = r.width * r.height; who = s.Name; }
            if (who == null) return false; string name = who; if (Have(name)) Desk.Small(("다른 사진 넣기", () => Ask(name)), ("게임 사진으로 되돌리기", () => Remove(name))); else Desk.Small(("내 사진 넣기", () => Ask(name))); return true;
        }
        // Not when something else lies over the photo.
        static bool Free(VisualElement e, Vector2 p) { var hit = e.panel.Pick(p); if (hit == null) return false; for (var u = hit; u != null; u = u.hierarchy.parent) if (u.Pointer == e.Pointer) return true; int up = 0; for (var u = e.hierarchy.parent; u != null && up < 14; u = u.hierarchy.parent, up++) if (u.Pointer == hit.Pointer) return true; for (var u = hit.hierarchy.parent; u != null; u = u.hierarchy.parent) for (var w = e.hierarchy.parent; w != null && w.worldBound.width < 520f; w = w.hierarchy.parent) if (w.Pointer == u.Pointer) return true; return false; }
        static void Ask(string name) => Taste.Pick("선수 사진 고르기", f => Put(name, f));
        public static string Put(string name, string file)
        {
            try
            {
                var t = Square(file); if (t == null) { Toast.Note("선수 사진", "이 파일은 사진으로 열 수 없습니다."); return "not a picture"; } Directory.CreateDirectory(Folder); if (!Path.GetFullPath(file).Equals(Path.GetFullPath(At(name)), StringComparison.OrdinalIgnoreCase)) File.Copy(file, At(name), true); Have(name); have.Add(name); made[name] = t; Everywhere(name);  /* the file as it is: writing a picture anew closes this game */ return "put " + name;
            }
            catch (Exception e) { Core.L.LogWarning("own photo: " + e.Message); return e.Message; }
        }
        // Only the copy made here goes; the file it came from stays where it is.
        public static string Remove(string name) { if (!IsPhoto(name)) return "no"; try { File.Delete(At(name)); } catch { } have?.Remove(name); Drop(name); Everywhere(name); return "removed " + name; }
        static void Drop(string name) { made.Remove(name); }
        // Whose photo lies in an element: the number in the name the game asked for.
        public static long IdIn(VisualElement card)
        {
            var l = UQueryExtensions.Query(card, (string)null, (string)null).ToList(); for (int i = 0; i < l.Count; i++) if (seen.TryGetValue(l[i].Pointer, out var s) && long.TryParse(s.Name.Substring(7), out long n)) return n; return -1;
        }
        public static string Dump() { var b = new System.Text.StringBuilder("on=" + on + " own=" + (have == null ? 0 : have.Count) + "\n"); foreach (var s in seen.Values) if (s.E.panel != null && UiFind.Visible(s.E)) b.AppendLine(s.Name + " " + s.E.worldBound); return b.ToString(); }
    }
}
