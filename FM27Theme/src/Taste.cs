using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // What the player chooses for himself: the font, the wallpaper and the size of the picture above the messages. Each can be changed as often as one likes while the
    // game runs, and "" (or 100) is what the skin comes with. Files that are added are copied into BepInEx\FM27Browser, so the original may be moved away.
    public static class Taste
    {
        // With a resource skin the photos lie beside the skins, in one folder for all three colours. It has no skin.json, so the game does not take it for a skin, and the installer never touches it.
        public static readonly string Beside = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Sports Interactive", "Football Manager 27", "skins", "FM Windows");
        static readonly string beside = Path.Combine(Beside, "wallpaper"), inside = Path.Combine(BepInEx.Paths.BepInExRootPath, "FM27Browser", "Wallpapers");
        // Among the skins this folder looks like one more skin, so a note in it says what it is for.
        static readonly string[] note = {
            "이 폴더는 스킨이 아니라 FM Windows의 설정용 폴더입니다.", "직접 넣은 배경화면과 글꼴을 보관하며, 블루, 라이트, 다크 스킨이 함께 씁니다.", "",
            "wallpaper  배경화면 사진 (JPG, PNG). 2560x1440(16:9)을 추천합니다.", "           16:9가 아니면 가운데만 남고 위아래나 양옆이 잘립니다.", "fonts      글꼴 파일 (TTF, OTF, TTC). 굵은 글꼴 파일도 함께 넣으면 굵은 글자에 쓰입니다.", "",
            "파일을 넣은 뒤 게임의 FM Windows 설정 창에서 배경화면 또는 글꼴을 열어 고르세요.", "리소스 스킨과 플러그인을 함께 쓸 때만 쓰이는 폴더입니다.", "이 폴더를 지우면 넣어 둔 사진과 글꼴도 함께 지워집니다." };
        static void Make(string dir)
        {
            Directory.CreateDirectory(dir); if (!dir.StartsWith(Beside, StringComparison.OrdinalIgnoreCase)) return;
            string f = Path.Combine(Beside, "README.txt"); if (!File.Exists(f)) File.WriteAllLines(f, note, new UTF8Encoding(true));
        }
        public static string Pictures => Aside.Based ? beside : inside;
        public static string Note = ""; public static int Turn { get; private set; }  // the settings page draws itself again when this changes

        // ---- the font: "title|plain file|number in it|bold file|number"
        static string[] font; static string fontText;
        static string[] Chosen { get { if (fontText != Core.FontChoice.Value) { fontText = Core.FontChoice.Value; var p = fontText.Split('|'); font = p.Length == 5 && File.Exists(p[1]) && File.Exists(p[3]) ? p : null; } return font; } }
        public static string FontTitle => !Core.UseFont.Value ? null : Chosen == null ? "" : Chosen[0];
        public static bool Uses(Fonts.Family f) => Core.UseFont.Value && Chosen != null && Core.FontChoice.Value == f.Text;
        public static bool File_(string asked, out string path, out int index) { var c = Chosen; bool b = asked.Contains("Bold"); path = c?[b ? 3 : 1]; index = 0; return c != null && int.TryParse(c[b ? 4 : 2], out index); }
        // null: the font of the game, "": Pretendard
        public static void SetFont(string text) { Core.UseFont.Value = text != null; if (text != null) Core.FontChoice.Value = text; Note = ""; Theme.Redress(); after = text == null ? Time.realtimeSinceStartup + 0.8f : 0f; }
        static float after;  // the plugins borrow the font of the game from its own words, which have it back only a moment later

        // ---- the size of all letters, on top of what the preferences of the game say
        public const int LeastText = 80, MostText = 130; public static int Letters => Mathf.Clamp(Core.TextSize.Value, LeastText, MostText); public static void SetText(int v) { Core.TextSize.Value = Mathf.Clamp(v, LeastText, MostText); Sizes.Again(); }

        // ---- the wallpaper
        public static bool PicFile(string f) { string e = Path.GetExtension(f).ToLowerInvariant(); return e == ".jpg" || e == ".jpeg" || e == ".png"; }
        public static List<string> Files()
        {
            var l = new List<string>(); try { if (Directory.Exists(Pictures)) l = Directory.GetFiles(Pictures).Where(PicFile).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase).ToList(); } catch { }
            string w = Core.Wallpaper.Value; if (w != "" && File.Exists(w) && !l.Exists(x => x.Equals(w, StringComparison.OrdinalIgnoreCase))) l.Insert(0, w); return l;
        }
        // While the page of wallpapers is open the folder is looked at once a second: what was put in, taken out or replaced shows by itself.
        static string held; static float look; static readonly Dictionary<string, string> marks = new Dictionary<string, string>();
        static string Mark(string f) { try { var i = new FileInfo(f); return i.Exists ? i.Length + "/" + i.LastWriteTimeUtc.Ticks : ""; } catch { return ""; } }
        public static void Watch()
        {
            float now = Time.realtimeSinceStartup; if (now < look) return; look = now + 1f; try { Make(Pictures); } catch { }
            string w = Core.Wallpaper.Value; var l = Files(); if (w != "" && w != "Game" && !l.Contains(w)) l.Add(w); string all = Pictures; bool again = false;
            foreach (string f in l)
            {
                string m = Mark(f); all += "|" + f + m; bool known = marks.TryGetValue(f, out string was); marks[f] = m; if (!known || was == m) continue;
                if (small.TryGetValue(f, out var t)) { if (t != null) gone.Add((t, now + 5f)); small.Remove(f); } if (f == w) { wallOf = null; Cuts++; again = true; }
            }
            if (held != null && held != all) { Turn++; if (again) Theme.Redress(); } held = all;
        }
        // The same for the page of fonts.
        static string heldFonts; static float lookFonts; static readonly Dictionary<string, string> fontMarks = new Dictionary<string, string>();
        public static void WatchFonts()
        {
            float now = Time.realtimeSinceStartup; if (now < lookFonts) return; lookFonts = now + 1f; string dir = Fonts.Folder, all = dir; var l = new List<string>();
            try { Make(dir); l.AddRange(Directory.GetFiles(dir)); } catch { } var c = Core.FontChoice.Value.Split('|'); foreach (int i in new[] { 1, 3 }) if (c.Length == 5 && !l.Contains(c[i])) l.Add(c[i]); bool again = false;
            foreach (string f in l.OrderBy(x => x, StringComparer.Ordinal)) { string m = Mark(f); all += "|" + f + m; if (fontMarks.TryGetValue(f, out string was) && was != m) { Css.Forget(f); if (c.Contains(f)) again = true; } fontMarks[f] = m; }
            if (heldFonts != all) { if (heldFonts != null) Fonts.Look(true); heldFonts = all; } if (again) { fontText = null; Theme.Redress(); }
        }
        // Brightness and the part that is kept belong to the picture in use; another picture starts anew.
        public const int LeastLight = 20; public static int Light => Mathf.Clamp(Core.WallLight.Value, LeastLight, 100); public static int WallX => Mathf.Clamp(Core.WallX.Value, 0, 100); public static int WallY => Mathf.Clamp(Core.WallY.Value, 0, 100);
        static float redo; static void Later() { redo = Time.realtimeSinceStartup + 0.35f; }  // several presses in a row cut the picture once
        public static void SetLight(int v) { Core.WallLight.Value = Mathf.Clamp(v, LeastLight, 100); Later(); }
        public static void SetPlace(int x, int y) { Core.WallX.Value = Mathf.Clamp(x, 0, 100); Core.WallY.Value = Mathf.Clamp(y, 0, 100); Later(); }
        // Which way the picture is larger than 16:9: 1 to the sides, -1 up and down, 0 it fits.
        public static int Spare { get { if (Wall() == null) return 0; return Mathf.Abs(wallShape - 1f) < 0.01f ? 0 : wallShape > 1f ? 1 : -1; } }
        static float wallShape = 1f;
        public static void SetWall(string file) { if (file != Core.Wallpaper.Value) { Core.WallLight.Value = 100; Core.WallX.Value = Core.WallY.Value = 50; } Core.Wallpaper.Value = file; Note = ""; Theme.Redress(); }
        public static int Cuts { get; private set; } static Texture2D wall; static string wallOf; static readonly List<(Texture2D T, float At)> gone = new List<(Texture2D, float)>();
        // Cut to 16:9, the shape every rule of the skin expects, and never larger than a screen shows.
        public static Texture2D Wall()
        {
            string w = Core.Wallpaper.Value; if (string.IsNullOrEmpty(w) || !File.Exists(w)) return null; if (wallOf == w) return wall;
            if (wall != null) gone.Add((wall, Time.realtimeSinceStartup + 20f)); wallOf = w; wall = Cut(w, 2560, 1440, true); if (wall == null) Core.L.LogWarning("wallpaper not readable: " + Path.GetFileName(w)); return wall;
        }
        static Texture2D Cut(string file, int w, int h, bool own = false)
        {
            Texture2D from = null; RenderTexture to = null; var was = RenderTexture.active;
            try
            {
                from = new Texture2D(2, 2, TextureFormat.RGBA32, true); if (!ImageConversion.LoadImage(from, File.ReadAllBytes(file)) || from.width < 9 || from.height < 9) return null; from.filterMode = FilterMode.Trilinear;
                float shape = from.width * 9f / (from.height * 16f); var part = shape > 1f ? new Vector2(1f / shape, 1f) : new Vector2(1f, shape); float k = Mathf.Min(1f, from.width * part.x / w); if (k < 1f) { w = Mathf.Max(16, Mathf.RoundToInt(w * k)); h = Mathf.Max(9, Mathf.RoundToInt(h * k)); }
                to = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32); var spare = Vector2.one - part; if (own) wallShape = shape; Graphics.Blit(from, to, part, own ? new Vector2(spare.x * WallX / 100f, spare.y * (100 - WallY) / 100f) : spare / 2f); RenderTexture.active = to;
                var t = new Texture2D(w, h, TextureFormat.RGB24, true); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); if (own && Light < 100) Darken(t, Light); t.Apply(true, true); t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.hideFlags = HideFlags.HideAndDontSave; return t;
            }
            catch (Exception e) { Core.L.LogWarning("picture: " + e.Message); return null; }
            finally { RenderTexture.active = was; if (to != null) RenderTexture.ReleaseTemporary(to); if (from != null) UnityEngine.Object.Destroy(from); }
        }
        static void Darken(Texture2D t, int light) { IntPtr p = t.GetWritableImageData(0); int n = t.width * t.height * 3; unsafe { byte* b = (byte*)p; for (int i = 0; i < n; i++) b[i] = (byte)(b[i] * light / 100); } }
        // Several pictures that take turns: each start of the game shows another one than the last, on the start screen alone or behind the whole game.
        static string drawn = ""; public static List<string> Turns() => Core.WallTurns.Value.Split('|').Where(x => x != "" && File.Exists(x)).ToList();
        public static string First { get { if (Core.WallTurns.Value == "") return null; var l = Turns(); return l.Count == 0 ? null : l.Contains(drawn) ? drawn : l[0]; } }  // what the start screen shows, or null for the picture of the skin
        public static void Draw()
        {
            try { var l = Turns(); if (l.Count == 0) return; string last = Core.WallLast.Value; var rest = l.Count > 1 ? l.Where(x => x != last).ToList() : l; drawn = rest[new System.Random().Next(rest.Count)]; Core.WallLast.Value = drawn; if (Core.WallAll.Value) Core.Wallpaper.Value = drawn; }
            catch (Exception e) { Core.L.LogWarning("turns: " + e.Message); }
        }
        public static void Turn_(string f) { var l = Turns(); if (!l.Remove(f)) l.Add(f); Core.WallTurns.Value = string.Join("|", l); Along(); }
        public static void SetAll(bool on) { Core.WallAll.Value = on; Along(); }
        static void Along() { string f = First; if (Core.WallAll.Value && f != null && !Turns().Contains(Core.Wallpaper.Value)) { Core.Wallpaper.Value = f; Theme.Redress(); } }
        static Texture2D front; static string frontOf;
        public static Texture2D Front()
        {
            string f = First; if (f == null) return null; if (f == Core.Wallpaper.Value) return Wall(); if (frontOf == f) return front;
            if (front != null) gone.Add((front, Time.realtimeSinceStartup + 20f)); frontOf = f; return front = Cut(f, 2560, 1440);
        }
        // The small pictures of the settings page, one for each frame, so that a folder full of photos does not hold up the game.
        static readonly Dictionary<string, Texture2D> small = new Dictionary<string, Texture2D>(); static readonly List<(string File, VisualElement On)> asked = new List<(string, VisualElement)>();
        public static void Small(string file, VisualElement on) { if (small.TryGetValue(file, out var t)) { if (t != null) on.style.backgroundImage = new StyleBackground(t); } else asked.Add((file, on)); }

        // ---- files from elsewhere: the window of Windows for opening a file runs beside the game
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Ask { public int Size; public IntPtr Owner, Instance; public string Filter; public IntPtr Custom; public int MaxCustom, Index; public IntPtr File; public int MaxFile; public IntPtr FileTitle; public int MaxTitle; public string Dir, Title; public int Flags; public short Offset, Extension; public string Def; public IntPtr Data, Hook, Template, Reserved; public int Reserved2, FlagsEx; }
        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode)] static extern bool GetOpenFileNameW(ref Ask a);
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        static Action<string> then; public static void Pick(string title, Action<string> act) { if (asking) return; Add(false, title); then = act; } static volatile string picked; static volatile bool asking, forFont;
        public static void Add(bool font, string title = null)
        {
            if (asking) return; then = null; asking = true; forFont = font; var game = GetActiveWindow(); string dir = Environment.GetFolderPath(font ? Environment.SpecialFolder.UserProfile : Environment.SpecialFolder.MyPictures);
            var t = new Thread(() =>
            {
                const int max = 2048; IntPtr b = Marshal.AllocHGlobal(max * 2);
                try
                {
                    Marshal.WriteInt16(b, 0); var a = new Ask { Owner = game, File = b, MaxFile = max, Dir = dir, Title = title ?? (font ? "글꼴 파일 고르기" : "배경 사진 고르기"), Filter = font ? "글꼴 (*.ttf, *.otf, *.ttc)\0*.ttf;*.otf;*.ttc\0\0" : "사진 (*.jpg, *.png)\0*.jpg;*.jpeg;*.png\0\0", Flags = 0x00080000 | 0x1000 | 0x800 | 0x8 | 0x4 };
                    a.Size = Marshal.SizeOf<Ask>(); if (GetOpenFileNameW(ref a)) picked = Marshal.PtrToStringUni(b);
                }
                catch { } finally { Marshal.FreeHGlobal(b); asking = false; }
            }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        public static void Take(string file, bool font)
        {
            try
            {
                Note = ""; string to = Path.Combine(font ? Fonts.Folder : Pictures, Path.GetFileName(file)); List<Fonts.Face> faces = null;
                if (font) { faces = Fonts.Read(file); if (faces.Count == 0) { Say("쓸 수 없는 글꼴 파일입니다: " + Path.GetFileName(file)); return; } }
                else { var t = PicFile(file) ? Cut(file, 320, 180) : null; if (t == null) { Say("열 수 없는 사진입니다: " + Path.GetFileName(file)); return; } UnityEngine.Object.Destroy(t); }
                if (!Path.GetFullPath(file).Equals(Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
                {
                    Make(Path.GetDirectoryName(to)); string name = Path.GetFileNameWithoutExtension(to), end = Path.GetExtension(to); long size = new FileInfo(file).Length;
                    for (int i = 2; File.Exists(to) && new FileInfo(to).Length != size; i++) to = Path.Combine(Path.GetDirectoryName(to), name + " " + i + end); if (!File.Exists(to)) File.Copy(file, to);
                }
                if (font) { want = to; Fonts.Look(true); } else { SetWall(to); Turn++; }
            }
            catch (Exception e) { Core.L.LogWarning("add: " + e.Message); Say("파일을 가져오지 못했습니다"); }
        }
        static string want; static int seen; static void Say(string t) { Note = t; Turn++; }
        public static void Open(string folder) { try { Make(folder); System.Diagnostics.Process.Start("explorer.exe", "\"" + folder + "\""); } catch (Exception e) { Core.L.LogWarning("folder: " + e.Message); } }

        // ---- the size of the picture above the messages
        public const int Least = 60, Most = 160; public static int Mail => Mathf.Clamp(Core.MailPhoto.Value, Least, Most); public static void SetMail(int v) => Core.MailPhoto.Value = Mathf.Clamp(v, Least, Most);

        // ---- the large photo on the page of a player. It fills his card already, so it can only become smaller.
        public const int LeastPlayer = 50, MostPlayer = 100; public static int Player => Mathf.Clamp(Core.PlayerPhoto.Value, LeastPlayer, MostPlayer); public static void SetPlayer(int v) => Core.PlayerPhoto.Value = Mathf.Clamp(v, LeastPlayer, MostPlayer);

        // ---- how much of the wallpaper shows through the panels of a page. Menus, dialogs and our own windows lie on top of others and stay as they are.
        public const int MostClear = 80; public static int Clear => Mathf.Clamp(Core.PanelClear.Value, 0, MostClear); public static void SetClear(int v) => Core.PanelClear.Value = Mathf.Clamp(v, 0, MostClear);
        static readonly Regex plate = new Regex(@"img\(s_(block|panel|card|board|head)\.png\)"), above = new Regex("floating|tooltip|Loading|GameCreation|startnewcareer|control_bar|load-game|MainMenu|FMWSubject|tile-pending|sink_containment|Menu");
        static void Panels(StringBuilder b)
        {
            string k = Mathf.RoundToInt(255f * (100 - Clear) / 100f).ToString("X2");
            foreach (Match r in Regex.Matches(Regex.Replace(Ui.TextFile("skin.css") + (Aside.Based ? "\n" + Ui.TextFile("extra.css") : ""), @"/\*.*?\*/", "", RegexOptions.Singleline), @"([^{}]+)\{([^{}]*)\}"))
            {
                bool drawn = plate.IsMatch(r.Groups[2].Value); if (!drawn && !r.Groups[1].Value.Contains("midnight-background-colour")) continue;
                string to = string.Join(", ", (Aside.Based ? r.Groups[1].Value.Replace(".fmw-player", "#PlayerReport.panel") : r.Groups[1].Value).Split(',').Where(x => !above.IsMatch(x) && !x.Contains(":hover") && !(Aside.Based && x.Contains("fmw-"))).Select(x => x.Trim())); if (to == "") continue;
                // What lies below the picture was never seen, so it goes altogether.
                b.Append(to + (drawn ? " { -unity-background-image-tint-color: #FFFFFF" + k + "!; background-color: #00000000!; }\n" : " { background-color: #07163A" + Mathf.RoundToInt(2.3f * (100 - Clear)).ToString("X2") + "; }\n"));
            }
        }

        // ---- the style sheet for all that the sheets of the skin draw. It has to come after them.
        static StyleSheet sheet; static VisualElement on; static string made = "";
        static string Text()
        {
            var b = new StringBuilder(); int m = Mail; if (Clear > 0) Panels(b);
            if (!Aside.Based) { if (m > 100) { string n = Mathf.RoundToInt(260 * m / 100f) + "px", at = ".fmw-inbox #SenderArea #PersonPicture"; b.Append(at + ", " + at + " #hasImage, " + at + " #PersonRatioFitter, " + at + " #PersonImage { " + Square(n) + " }\n"); } return b.ToString(); }
            if (Wall() != null) foreach (Match r in Regex.Matches(Regex.Replace(Ui.TextFile("skin.css") + "\n" + Ui.TextFile("extra.css"), @"/\*.*?\*/", "", RegexOptions.Singleline), @"([^{}]+)\{([^{}]*)\}"))
                if (r.Groups[2].Value.Contains("img(wallpaper")) { string to = string.Join(", ", r.Groups[1].Value.Replace(".fmw-player", "#PlayerReport.panel").Split(',').Where(x => !x.Contains("fmw-") && !x.Contains("fm27-personal")).Select(x => x.Trim())); if (to != "") b.Append(to + " { background-image: img(wallpaper.jpg); }\n"); }
            if (First != null) b.Append("#MainMenu { background-image: img(front); }\n");
            if (m != 100)
            {
                int n = Mathf.RoundToInt(190 * m / 100f), d = n - 190; const string p = "#PortalMessagesTool #MessagesListSwitch > #Grid "; string at = p + "#SenderArea #PersonPicture";
                b.Append(p + "#SenderArea { height: " + (294 + d) + "px; }\n" + p + "#MessagesList { margin-top: " + (306 + d) + "px; }\n" + p + "#SenderArea > .margin-right-global-gap-regular { min-width: " + n + "px; min-height: " + n + "px; }\n");
                b.Append(at + ", " + at + " #hasImage, " + at + " #PersonRatioFitter, " + at + " #PersonImage { " + Square(n + "px") + " }\n");
            }
            if (Player != 100)
            {
                const string p = "#PlayerReport.panel ", f = "#PersonPictureFrame"; string[] low = { p + ".report-player-full-header-min-type-player " + f, p + ".report-player-full-header-mid-type-player " + f }; string N(float v) => Mathf.RoundToInt(v * Player / 100f) + "px";
                b.Append(p + f + " { height: " + N(318) + "; }\n" + p + f + " #PersonPicture { width: " + N(336) + "; margin-left: " + N(-168) + "; }\n");
                b.Append(string.Join(", ", low) + " { height: " + N(266) + "; }\n" + string.Join(", ", low.Select(x => x + " #PersonPicture")) + " { width: " + N(281) + "; margin-left: " + N(-140) + "; }\n");
            }
            return b.ToString();
        }
        static string Square(string n) => "width: " + n + "; height: " + n + "; min-width: " + n + "; min-height: " + n + "; max-width: " + n + "; max-height: " + n + ";";

        static float next;
        public static void Tick(bool skin)
        {
            float now = Time.realtimeSinceStartup;
            if (picked != null) { string f = picked; picked = null; var to = then; then = null; if (to != null) to(f); else Take(f, forFont); }
            if (seen != Fonts.Turn) { seen = Fonts.Turn; if (want != null) { var f = Fonts.All?.Find(x => x.Added && (x.Plain.Path == want || x.Bold.Path == want)); want = null; if (f != null) SetFont(f.Text); }
                // A bold file that came later joins the font in use.
                var c = Core.UseFont.Value ? Chosen : null; var g = c == null ? null : Fonts.All?.Find(x => x.Added && x.Plain.Path == c[1] && x.Plain.Index.ToString() == c[2]); if (g != null && g.Text != Core.FontChoice.Value) SetFont(g.Text); Turn++;
            }
            if (asked.Count > 0) { var a = asked[0]; asked.RemoveAt(0); if (a.On.panel != null) { if (!small.ContainsKey(a.File)) small[a.File] = Cut(a.File, 320, 180); Small(a.File, a.On); } }
            if (gone.Count > 0 && now > gone[0].At) { if (gone[0].T != null) UnityEngine.Object.Destroy(gone[0].T); gone.RemoveAt(0); }
            if (after > 0f && now > after) { after = 0f; Ui.NoFont(); Theme.Redress(); }
            if (redo > 0f && now > redo) { redo = 0f; wallOf = null; Cuts++; Theme.Redress(); }
            if (now < next) return; next = now + 0.2f; var d = UiFind.Main(); var root = d == null ? null : d.rootVisualElement; if (root == null) return;
            string key = skin ? Aside.Based + "/" + Mail + "/" + Player + "/" + Clear + "/" + Theme.Seal + "/" + Core.Wallpaper.Value + "/" + First : "";
            if (key == made && (sheet == null || on != null && on.Pointer == root.Pointer && Last(root))) return;
            if (sheet != null && on != null) try { on.styleSheets.Remove(sheet); } catch { }
            if (key != made || on == null || on.Pointer != root.Pointer) { sheet = null; string t = skin ? Text() : ""; if (t != "") sheet = Css.Build(t); }
            made = key; on = root; if (sheet != null) root.styleSheets.Add(sheet); Theme.Again();
        }
        // Only the sheets of the skins matter; whatever else came later is left in its place.
        static bool Last(VisualElement root) { bool found = false; for (int i = 0; i < root.styleSheets.count; i++) { var s = root.styleSheets[i]; if (s == null) continue; if (s.Pointer == sheet.Pointer) found = true; else if (found && (Aside.Main_(s) || Theme.Sheet != null && s.Pointer == Theme.Sheet.Pointer)) return false; } return found; }
    }
}
