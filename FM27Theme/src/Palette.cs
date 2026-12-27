using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace FM27Browser
{
    // The player's own colours. Everything in the skin is designed on the dark blue theme; Map turns one of those colours into its partner here:
    // grounds take the main, panel or bar colour, letters the font colour, lively blues the accent. Colours that carry a meaning stay.
    public static class Palette
    {
        public class Slot { public string Key, Name, Note; public ConfigEntry<string> Entry; public Color Now; }
        public static readonly Slot[] Slots =
        {
            new Slot { Key = "Main", Name = "메인", Note = "화면 바탕" }, new Slot { Key = "Panel", Name = "창·카드", Note = "목록과 정보가 놓이는 곳" }, new Slot { Key = "Bar", Name = "막대", Note = "작업 표시줄과 위쪽 제목" },
            new Slot { Key = "Accent", Name = "강조", Note = "단추와 고른 항목" }, new Slot { Key = "Font", Name = "글자", Note = "제목과 본문" }, new Slot { Key = "Line", Name = "테두리", Note = "칸을 나누는 선" },
            new Slot { Key = "Vital", Name = "중요", Note = "역할에 중요한 능력치" }, new Slot { Key = "Prefer", Name = "선호", Note = "역할이 선호하는 능력치" }, new Slot { Key = "Training", Name = "훈련", Note = "집중 훈련 중인 능력치" },
        };
        public static readonly string[] Presets = { "Blue", "Light", "Dark" }; public static readonly string[] Titles = { "블루", "라이트", "다크" };
        static readonly string[][] seeds = { new[] { "#0A1A3C", "#15336A", "#0C2350", "", "#F4F8FF", "#5FA4FF", "#25D07C", "#3D94FF", "#F5A207" }, new[] { "#E4EEFA", "#F1F7FE", "#D6E6F8", "", "#10294D", "#7FAEE6", "#25D07C", "#3D94FF", "#F5A207" }, new[] { "#15171B", "#24272D", "#1B1D22", "", "#F2F4F7", "#5A616D", "#25D07C", "#3D94FF", "#F5A207" } };

        public static void Bind(ConfigFile c) { for (int i = 0; i < Slots.Length; i++) Slots[i].Entry = c.Bind("Colours", Slots[i].Key, "", "내 색상: " + Slots[i].Name + " (" + Slots[i].Note + ", #RRGGBB)"); }
        public static string Seed(int preset, int slot) => slot == 3 ? Core.AccentHex.Value : seeds[preset][slot];
        // Do the player's own colours exist? Until then there is nothing to switch to.
        public static bool Made { get { foreach (var s in Slots) if (s.Entry.Value != "") return true; return false; } }
        public static string Stamp { get { string t = ""; foreach (var s in Slots) t += s.Entry.Value; return t; } }
        public static bool Parse(string t, out Color c) { t = (t ?? "").Trim().TrimStart('#'); c = default; return System.Text.RegularExpressions.Regex.IsMatch(t, "^([0-9A-Fa-f]{6}|[0-9A-Fa-f]{3})$") && ColorUtility.TryParseHtmlString("#" + t, out c); }
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        // Reads the settings; what is missing or cannot be read is taken from the dark theme.
        public static void Read() { for (int i = 0; i < Slots.Length; i++) if (!Parse(Slots[i].Entry.Value, out Slots[i].Now)) Parse(Seed(2, i), out Slots[i].Now); Pale = Light(Main) > 0.30f; }
        public static void Start(int preset) { for (int i = 0; i < Slots.Length; i++) Slots[i].Entry.Value = Parse(Seed(preset, i), out var c) ? Hex(c) : "#1E8BFF"; }

        public static Color Main => Slots[0].Now; public static Color Panel => Slots[1].Now; public static Color Bar => Slots[2].Now; public static Color Accent => Slots[3].Now; public static Color Font => Slots[4].Now; public static Color Line => Slots[5].Now;
        // The marked attributes: colours with a meaning, so they do not follow the accent. In the style sheet they are the green, the blue and the orange that end in *.
        public static Color Vital => Slots[6].Now; public static Color Prefer => Slots[7].Now; public static Color Training => Slots[8].Now;
        public static Color Marked(Color c) { Theme.Hsl(c, out float h, out _, out _); var r = h < 80f ? Training : h < 185f ? Vital : Prefer; r.a = c.a; return r; }
        public static bool Pale;  // a bright main colour: the pictures and rules of the light theme are the starting point
        public static float Light(Color c) { var q = c.linear; return 0.2126f * q.r + 0.7152f * q.g + 0.0722f * q.b; }
        public static float Contrast(Color a, Color b) { float x = Light(a), y = Light(b); return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f); }
        public static Color OnAccent => Light(Accent) > 0.36f ? new Color(0.06f, 0.07f, 0.09f, 1f) : Color.white;

        public enum Kind { Any, Letter, Ground, Line }
        public static Color Map(Color c, Kind kind)
        {
            if (c.a <= 0f) return c; Theme.Hsl(c, out float h, out float s, out float l); Color r; bool blue = s >= 0.08f && h >= 185f && h <= 285f, plain = s < 0.25f || blue && (l > 0.72f || l < 0.38f) || l > 0.97f || l < 0.03f;
            if (c.a < 0.3f && l > 0.9f) { r = Pale ? Font : c; r.a = c.a; return r; }
            if (blue && !plain && s > 0.45f) { r = kind == Kind.Line ? Line : Shift(Accent, (l - 0.56f) * 0.8f); r.a = c.a; return r; }
            if (!plain && !blue) return Pale ? kind == Kind.Letter ? Theme.Letter(c) : Theme.Flip(c) : c;
            if (kind == Kind.Line) r = l < 0.35f ? Ground(l) : Line;
            else if (kind == Kind.Letter && l < 0.30f) return Pale ? Theme.Flip(c) : c;  // dark letters on a bright sign
            else if (kind == Kind.Letter || kind == Kind.Any && l > 0.62f) r = Color.Lerp(Font, Panel, Mathf.Clamp((0.93f - l) * 0.75f, 0f, 0.34f));
            else r = Ground(l);
            r.a = c.a; return r;
        }
        static Color Ground(float l) => l <= 0.24f ? Color.Lerp(Main, Panel, Mathf.InverseLerp(0.10f, 0.24f, l)) : Color.Lerp(Panel, Font, Mathf.Clamp01((l - 0.24f) * 0.8f));
        static Color Shift(Color c, float by) { Theme.Hsl(c, out float h, out float s, out float l); return Theme.Rgb(h, s, Mathf.Clamp01(l + by)); }
        // A colour of the light style sheet that was written for its pale ground.
        public static Color FromLight(Color c, Kind kind)
        {
            Theme.Hsl(c, out _, out float s, out float l); Color r = l > 0.80f && kind != Kind.Letter ? Panel : s > 0.7f && l > 0.33f ? Accent : kind == Kind.Letter ? Font : kind == Kind.Line ? Line : Color.Lerp(Panel, Accent, 0.45f); r.a = c.a; return r;
        }

        // The drawn grounds: the light and shade of the picture stay, its colour becomes one of ours.
        public static void Paint(string name, Color32[] p)
        {
            string n = name.Substring(name.IndexOf('_') + 1); var to = name.EndsWith("wallpaper.jpg") ? Main : n.StartsWith("pref") ? Prefer : n.StartsWith("key") ? Vital : n.StartsWith("focus") ? Training : n.StartsWith("btn") || n.StartsWith("choice") ? Accent : n.StartsWith("bar") || n.StartsWith("nav") || n.StartsWith("frost") ? Bar : Panel;
            Theme.Hsl(to, out float h, out float s, out float l); long sum = 0, count = 0; for (int i = 0; i < p.Length; i += 7) if (p[i].a > 20) { sum += Tone(p[i]); count++; } float mean = count == 0 ? 0.5f : sum / (510f * count);
            var table = new Color32[511]; for (int i = 0; i < 511; i++) table[i] = Theme.Rgb(h, s, Mathf.Clamp01(l + (i / 510f - mean) * 0.75f));
            for (int i = 0; i < p.Length; i++) { var c = p[i]; if (c.a == 0) continue; var t = table[Tone(c)]; t.a = c.a; p[i] = t; }
        }
        static int Tone(Color32 c) => Math.Max(c.r, Math.Max(c.g, c.b)) + Math.Min(c.r, Math.Min(c.g, c.b));
    }
}
