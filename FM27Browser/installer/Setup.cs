using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("FM Windows 설치")]
[assembly: AssemblyProduct("FM Windows")]
// build-installer.ps1 fills in the version from FM27Theme\src\Core.cs.
[assembly: AssemblyVersion("@VERSION@.0")]
[assembly: AssemblyFileVersion("@VERSION@.0")]

// Installs FM Windows in one of three ways: the plugins in the game folder (all three, or for the light edition the theme alone), the resource skins in the
// folder of skins under Documents, which need no plugin, or both. Only their own files are ever written or removed; saves and game files are not touched.
static class Core
{
    public const string Version = "@VERSION@";
    static readonly string[] Files = { "FM27Theme.dll", "FM27Browser.dll", "FM27Skin.dll", "Pretendard-Medium.ttf", "Pretendard-Bold.ttf", "LICENSE.txt" }, More = { "FM27Browser.dll", "FM27Skin.dll" };  // More: not in the light edition
    public static readonly string[] Themes = { "Blue", "Light", "Dark", "Custom" }, Styles = { "Taskbar", "Dock" }, Editions = { "Full", "Light" }, Parts = { "Plugin", "Resource", "Both" };
    // ---- The resource skins. They lie in the user's own folder, so they are never written with administrator rights.
    public static string Skins = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"Sports Interactive\Football Manager 27\skins"); public static bool OwnPlace = true;
    const string Choice = "SelectedSkin_h2828083379"; const string Prefs = @"Software\Sports Interactive\Football Manager 27";  // where the game keeps the chosen skin
    static List<string> SkinFiles() { var l = new List<string>(); foreach (string n in Assembly.GetExecutingAssembly().GetManifestResourceNames()) if (n.StartsWith("skin/")) l.Add(n); return l; }
    static string Place(string name) { return Path.Combine(Skins, name.Substring(5).Replace('/', '\\')); }
    public static bool HasSkins() { foreach (string n in SkinFiles()) if (n.EndsWith("skin.json") && File.Exists(Place(n))) return true; return false; }
    static string Chosen { get { try { using (var k = Registry.CurrentUser.OpenSubKey(Prefs)) { var b = k == null ? null : k.GetValue(Choice) as byte[]; return b == null ? "" : Encoding.UTF8.GetString(b).TrimEnd('\0'); } } catch { return ""; } } }
    static void Choose(string id) { if (OwnPlace) try { using (var k = Registry.CurrentUser.CreateSubKey(Prefs)) k.SetValue(Choice, Encoding.UTF8.GetBytes(id + "\0"), RegistryValueKind.Binary); } catch { } }
    static bool Ours(string id) { return id == "FM Windows Blue" || id == "FM Windows Dark"; }
    static void AddSkins(string theme, bool update)
    {
        bool had = HasSkins();
        foreach (string n in SkinFiles()) { string p = Place(n); Directory.CreateDirectory(Path.GetDirectoryName(p)); using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n)) using (var o = File.Create(p + ".new")) s.CopyTo(o); if (File.Exists(p)) File.Delete(p); File.Move(p + ".new", p); }
        if (!update || !had) Choose(theme == "Dark" ? "FM Windows Dark" : "FM Windows Blue");
    }
    static void RemoveSkins()
    {
        var dirs = new List<string>(); foreach (string n in SkinFiles()) { string p = Place(n), d = Path.GetDirectoryName(p); if (File.Exists(p)) File.Delete(p); if (!dirs.Contains(d)) dirs.Add(d); }
        dirs.Sort((a, b) => b.Length - a.Length); foreach (string d in dirs) if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); if (Ours(Chosen)) Choose("");
    }
    public static bool Any(string game) { return Installed(game) || HasSkins(); }
    public static string InstalledParts(string game) { return !HasSkins() ? "Plugin" : Installed(game) ? "Both" : "Resource"; }

    static string Target(string game) { return Path.Combine(game, @"BepInEx\plugins\FM27Browser"); }
    static string Config(string game) { return Path.Combine(game, @"BepInEx\config\local.fm27.browser.cfg"); }

    public static string FindGame()
    {
        var steam = new List<string>();
        foreach (var k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam|SteamPath", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam|InstallPath" })
            try { var p = Registry.GetValue(k.Split('|')[0], k.Split('|')[1], null) as string; if (!string.IsNullOrEmpty(p)) steam.Add(p.Replace('/', '\\')); } catch { }
        foreach (string s in steam.ToArray())
            try { string f = Path.Combine(s, @"steamapps\libraryfolders.vdf"); if (File.Exists(f)) foreach (Match m in Regex.Matches(File.ReadAllText(f), "\"path\"\\s+\"([^\"]+)\"")) steam.Add(m.Groups[1].Value.Replace(@"\\", @"\")); } catch { }
        foreach (string s in steam) try { string g = Path.Combine(s, @"steamapps\common\Football Manager 27"); if (File.Exists(Path.Combine(g, "fm.exe"))) return Path.GetFullPath(g); } catch { }
        return "";
    }
    // Null when the folder is usable, otherwise what is wrong with it.
    public static string Check(string game, bool install, string parts)
    {
        if (string.IsNullOrWhiteSpace(game)) return "게임 폴더를 찾지 못했습니다. ‘찾아보기’로 fm.exe가 있는 폴더를 골라 주세요.";
        if (!File.Exists(Path.Combine(game, "fm.exe"))) return "이 폴더에는 fm.exe가 없습니다. Football Manager 27이 설치된 폴더를 골라 주세요.";
        if (install && parts != "Resource" && !File.Exists(Path.Combine(game, @"BepInEx\core\BepInEx.Unity.IL2CPP.dll"))) return "BepInEx 6 (IL2CPP)이 없습니다. 플러그인은 BepInEx 위에서 동작합니다. 먼저 설치하거나 ‘리소스만’을 골라 주세요.";
        if (!install && !Any(game)) return "설치된 FM Windows가 없습니다.";
        if (Running(game)) return "게임이 실행 중입니다. 저장하고 게임을 끈 뒤 다시 눌러 주세요.";
        return null;
    }
    static bool Has(string game, string file) { try { return File.Exists(Path.Combine(Target(game), file)); } catch { return false; } }
    // Before 2.7.0 everything was in FM27Browser.dll.
    static string Main(string game) { return Path.Combine(Target(game), Has(game, Files[0]) ? Files[0] : More[0]); }
    public static bool Installed(string game) { return Has(game, Files[0]) || Has(game, More[0]) || Has(game, More[1]); }
    public static string InstalledEdition(string game) { return Has(game, Files[0]) && !Has(game, More[0]) && !Has(game, More[1]) ? "Light" : "Full"; }
    // Empty for versions before 2.6.0, which did not carry their number.
    public static string InstalledVersion(string game) { try { var v = FileVersionInfo.GetVersionInfo(Main(game)); return v.FileMajorPart < 2 ? "" : v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart; } catch { return ""; } }
    // The library is held open while the game runs, which also tells a game in another folder apart.
    static bool Running(string game)
    {
        foreach (string f in new[] { Path.Combine(game, "GameAssembly.dll"), Main(game) })
            if (File.Exists(f)) try { using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) { } } catch (UnauthorizedAccessException) { } catch (IOException) { return true; }
        return false;
    }
    public static bool CanWrite(string game)
    {
        try { foreach (string d in new[] { "plugins", "config" }) { string p = Path.Combine(game, "BepInEx", d); Directory.CreateDirectory(p); string f = Path.Combine(p, "fmw-" + Guid.NewGuid().ToString("N") + ".tmp"); File.WriteAllText(f, ""); File.Delete(f); } return true; }
        catch (UnauthorizedAccessException) { return false; }
    }
    // An update leaves a skin that was switched off switched off.
    public static void Install(string game, string edition, string theme, string style, bool update)
    {
        var files = new List<string>(Files); if (edition == "Light") files.RemoveAll(f => Array.IndexOf(More, f) >= 0);
        string to = Target(game); Directory.CreateDirectory(to);
        // Everything is written beside the old files first, so a full disk never leaves half a plugin.
        try
        {
            foreach (string f in files) using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(f)) using (var o = File.Create(Path.Combine(to, f + ".new"))) s.CopyTo(o);
            foreach (string f in files) { string p = Path.Combine(to, f); if (File.Exists(p)) File.Delete(p); File.Move(p + ".new", p); }
            foreach (string f in Files) if (!files.Contains(f)) { string p = Path.Combine(to, f); if (File.Exists(p)) File.Delete(p); }
        }
        finally { foreach (string f in Files) try { File.Delete(Path.Combine(to, f + ".new")); } catch { } }
        string c = Config(game); string t = File.Exists(c) ? File.ReadAllText(c) : ""; t = Put(Put(t, "Theme", theme), "Style", style); if (!update) t = Put(t, "Enabled", "true"); File.WriteAllText(c, t, new UTF8Encoding(false));
    }
    public static void Uninstall(string game)
    {
        string to = Target(game); foreach (string f in Files) { string p = Path.Combine(to, f); if (File.Exists(p)) File.Delete(p); }
        if (Directory.GetFileSystemEntries(to).Length == 0) Directory.Delete(to);
    }
    static Match Section(string t) { return Regex.Match(t, @"(?m)^\[Desktop\][ \t]*\r?\n(?:(?!\[).*(?:\r?\n|\z))*?(?=^\[|\z)"); }
    public static string Read(string game, string key)
    {
        try { var s = Section(File.ReadAllText(Config(game))); var m = Regex.Match(s.Value, "(?m)^" + key + @"[ \t]*=[ \t]*([^\r\n]*)"); return m.Success ? m.Groups[1].Value.Trim() : null; } catch { return null; }
    }
    // Changes one value in [Desktop] and leaves every other line as it is.
    static string Put(string t, string key, string value)
    {
        var s = Section(t); if (!s.Success) return (t.Length == 0 || t.EndsWith("\n") ? t : t + "\r\n") + "[Desktop]\r\n" + key + " = " + value + "\r\n";
        var line = new Regex("(?m)^" + key + @"[ \t]*=[^\r\n]*"); string now = line.IsMatch(s.Value) ? line.Replace(s.Value, key + " = " + value, 1) : Regex.Replace(s.Value, @"\A(\[Desktop\][ \t]*\r?\n)", "$1" + key + " = " + value + "\r\n");
        return t.Substring(0, s.Index) + now + t.Substring(s.Index + s.Length);
    }
    // Returns null when done, otherwise the reason. Asks Windows for administrator rights only if the folder needs them.
    public static string Do(bool install, string game, string parts, string edition, string theme, string style, bool mayAsk, bool update, bool skins)
    {
        string bad = Check(game, install, parts); if (bad != null) return bad;
        try
        {
            bool plugin = install && parts != "Resource", away = !plugin && Installed(game);
            if ((plugin || away) && !CanWrite(game))
            {
                if (!mayAsk) return "이 폴더에 쓸 권한이 없습니다.";
                var i = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, (plugin ? "/install /parts=Plugin" : "/uninstall") + " /noskins \"/dir=" + game.TrimEnd('\\') + "\" /edition=" + edition + " /theme=" + theme + " /style=" + style + (update ? " /update" : "")) { Verb = "runas", UseShellExecute = true };
                using (var p = Process.Start(i)) { p.WaitForExit(); if (p.ExitCode != 0) return "관리자 권한으로도 끝내지 못했습니다."; }
            }
            else if (plugin) Install(game, edition, theme, style, update); else if (away) Uninstall(game);
            if (skins) { if (install && parts != "Plugin") AddSkins(theme, update); else RemoveSkins(); } return null;
        }
        catch (System.ComponentModel.Win32Exception) { return "관리자 권한이 허용되지 않아 그만두었습니다. 바뀐 파일은 없습니다."; }
        catch (Exception e) { return "끝내지 못했습니다: " + e.Message; }
    }
}

class Window : Form
{
    static readonly Color Back = Color.FromArgb(22, 24, 28), Field = Color.FromArgb(38, 41, 47), Ink = Color.FromArgb(238, 241, 246), Soft = Color.FromArgb(168, 176, 189), Blue = Color.FromArgb(36, 116, 240);
    readonly TextBox path = new TextBox(); readonly Label state = new Label(); readonly Label about = new Label(); readonly CheckBox small = new CheckBox(); readonly Button go, away; readonly List<RadioButton> parts = new List<RadioButton>(), themes = new List<RadioButton>(), styles = new List<RadioButton>();

    readonly bool update; readonly Label hint, bars; bool filling, own;  // own: colours of the player are in use
    // With a game folder it is the window that opens after the game, for a download made inside it.
    public Window(string from)
    {
        update = from != null;
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Malgun Gothic", 9.75f); Text = "FM Windows " + Core.Version + (update ? " 업데이트" : " 설치"); ClientSize = new Size(640, 542); BackColor = Back; ForeColor = Ink; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        var logo = new PictureBox { Image = Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png")), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(28, 24, 200, 58) }; Controls.Add(logo);
        Say("Football Manager 27 스킨", 250, 32, 290, Ink); Say("세 가지 구성 중에 골라 설치할 수 있습니다", 250, 56, 340, Soft);
        Say("게임 폴더", 28, 106, 200, Soft); path.SetBounds(28, 130, 480, 27); path.BackColor = Field; path.ForeColor = Ink; path.BorderStyle = BorderStyle.FixedSingle; path.TextChanged += delegate { Refresh2(false); }; Controls.Add(path);
        var look = Press("찾아보기", 518, 129, 94, 28, Field); look.Click += delegate { using (var f = new FolderBrowserDialog { Description = "fm.exe가 있는 Football Manager 27 폴더", SelectedPath = path.Text, ShowNewFolderButton = false }) if (f.ShowDialog(this) == DialogResult.OK) { path.Text = f.SelectedPath; Refresh2(true); } };
        Say(update ? "구성 (지금 쓰는 것이 골라져 있습니다)" : "구성", 28, 172, 504, Soft); Pick(parts, new[] { "플러그인", "리소스만", "플러그인 + 리소스" }, 196, 150); foreach (var r in parts) r.CheckedChanged += delegate { Fit(); };
        about.SetBounds(28, 226, 600, 22); about.ForeColor = Soft; Controls.Add(about);
        small.SetBounds(28, 252, 584, 26); small.ForeColor = Ink; small.Text = "저사양: 플러그인 기능 중 색상·글꼴·배경만 설치"; small.CheckedChanged += delegate { Fit(); }; Controls.Add(small);
        Say(update ? "테마 (지금 쓰는 것이 골라져 있습니다)" : "처음 적용될 테마", 28, 294, 504, Soft); Pick(themes, new[] { "블루", "라이트", "다크", "내 색상" }, 318, 126); themes[3].Visible = false;
        bars = Say(update ? "막대 모양 (지금 쓰는 것이 골라져 있습니다)" : "처음 적용될 막대 모양", 28, 356, 504, Soft); Pick(styles, new[] { "작업 표시줄", "Dock" }, 380, 126);
        hint = Say("", 28, 414, 600, Soft);
        state.SetBounds(28, 446, 584, 40); state.ForeColor = Soft; Controls.Add(state);
        go = Press("설치", 492, 496, 120, 34, Blue); go.Click += delegate { Run(true); }; away = Press("제거", 384, 496, 98, 34, Field); away.Click += delegate { Run(false); }; AcceptButton = go;
        path.Text = update ? from : Core.FindGame(); Refresh2(true); ActiveControl = go;
        // It appears by itself, so it stays on top until it has been noticed: Windows may keep another program in front.
        if (update) { TopMost = true; Shown += delegate { Activate(); }; Activated += delegate { TopMost = false; }; }
    }
    Label Say(string t, int x, int y, int w, Color c) { var l = new Label { Text = t, Bounds = new Rectangle(x, y, w, 22), ForeColor = c }; Controls.Add(l); return l; }
    string Part { get { return Core.Parts[Math.Max(0, parts.FindIndex(r => r.Checked))]; } }
    // What the chosen way offers: without the plugin there is neither a light theme nor a second kind of bar.
    void Fit()
    {
        if (styles.Count == 0 || go == null) return; bool plugin = Part != "Resource"; small.Visible = plugin;
        about.Text = Part == "Plugin" ? "작업 표시줄, 탭, 창, 사진과 숫자까지 모두 씁니다. BepInEx가 필요합니다." : Part == "Resource" ? "게임의 스킨 기능만 씁니다. BepInEx 없이 동작하고, 탭·창·라이트 테마는 없습니다." : "플러그인 화면으로 나오고, 플러그인을 끄면 리소스 스킨으로 바뀝니다.";
        foreach (int i in new[] { 1, 3 }) { if (!plugin && themes[i].Checked) themes[0].Checked = true; themes[i].Visible = plugin && (i == 1 || own); } bool bar = plugin && !small.Checked; bars.Visible = bar; foreach (var r in styles) r.Visible = bar;  // not read back: Visible is false until the window is shown
        hint.Text = !plugin ? "테마는 게임의 환경 설정 → 스킨에서 바꿀 수 있습니다." : "테마와 색상은 게임 안에서도 바꿀 수 있습니다." + (small.Checked ? " (Ctrl+Shift+U)" : ""); if (!filling) Refresh2(false);
    }
    Button Press(string t, int x, int y, int w, int h, Color c) { var b = new Button { Text = t, Bounds = new Rectangle(x, y, w, h), BackColor = c, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; b.FlatAppearance.BorderSize = 0; Controls.Add(b); return b; }
    void Pick(List<RadioButton> into, string[] names, int y, int w)
    {
        var p = new Panel { Bounds = new Rectangle(28, y, 584, 28) }; Controls.Add(p); int x = 0;
        foreach (string n in names) { var r = new RadioButton { Text = n, Bounds = new Rectangle(x, 0, w - 6, 26), ForeColor = Ink, Checked = into.Count == 0 }; into.Add(r); p.Controls.Add(r); x += w; }
    }
    void Refresh2(bool choices)
    {
        string g = path.Text.Trim(); bool has = Core.Any(g);
        if (choices) { filling = true; int t = Array.IndexOf(Core.Themes, Core.Read(g, "Theme")), s = Array.IndexOf(Core.Styles, Core.Read(g, "Style")); own = t == 3; themes[3].Visible = own; themes[t < 0 ? 0 : t].Checked = true; if (has) parts[Array.IndexOf(Core.Parts, Core.InstalledParts(g))].Checked = true; small.Checked = Core.Installed(g) && Core.InstalledEdition(g) == "Light"; if (s >= 0) styles[s].Checked = true; Fit(); filling = false; }
        string bad = Core.Check(g, true, Part);
        state.ForeColor = bad == null ? Soft : Color.FromArgb(255, 190, 92); string old = Core.InstalledVersion(g); bool newer = Core.Installed(g) && old != Core.Version;
        state.Text = bad ?? (newer ? (old == "" ? "이전 버전" : old) + " → " + Core.Version + " 업데이트할 준비가 됐습니다. 다른 설정은 유지됩니다." : has ? "이미 설치되어 있습니다. 다시 설치해도 다른 설정은 유지됩니다." : "설치할 준비가 됐습니다.");
        bool drop = Core.Installed(g) && Part == "Resource", lose = Core.HasSkins() && Part == "Plugin";
        if (bad == null && (drop || lose)) state.Text = drop ? "플러그인은 제거되고 리소스 스킨만 남습니다. 플러그인 설정 파일은 그대로 둡니다." : "리소스 스킨은 제거되고 플러그인만 남습니다."; if (drop) newer = false;
        if (go != null) { go.Text = newer ? "업데이트" : has && !drop ? "다시 설치" : "설치"; away.Enabled = has; }
    }
    void Run(bool install)
    {
        string g = path.Text.Trim();
        if (!install && MessageBox.Show(this, "FM Windows를 제거할까요? 플러그인과 리소스 스킨이 함께 제거됩니다.\n세이브와 설정 파일은 그대로 둡니다.", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor; string bad = Core.Do(install, g, Part, small.Checked ? "Light" : "Full", Core.Themes[themes.FindIndex(r => r.Checked)], Core.Styles[styles.FindIndex(r => r.Checked)], true, update, true); Cursor = Cursors.Default; Refresh2(false);
        if (bad != null) { state.ForeColor = Color.FromArgb(255, 190, 92); state.Text = bad; } else { state.ForeColor = Color.FromArgb(94, 214, 140); state.Text = install ? update ? Core.Version + " 버전으로 업데이트했습니다. 게임을 켜면 바로 적용됩니다." : "설치했습니다. 게임을 켜면 바로 적용됩니다." : "제거했습니다. 게임을 켜면 원래 화면으로 나옵니다."; }
    }
}

static class Program
{
    // Without a window: /install or /uninstall with /dir= /parts=Plugin|Resource|Both /edition= /theme= /style=, and /update to leave the skin on or off as it is.
    // /skins= puts the resource skins into another folder, for trying; /noskins leaves them alone. The exit code is 0 when it worked.
    [STAThread]
    static int Main(string[] args)
    {
        bool install = Array.IndexOf(args, "/install") >= 0, remove = Array.IndexOf(args, "/uninstall") >= 0;
        if (install || remove)
        {
            string dir = Value(args, "/dir=") ?? Core.FindGame(), edition = Value(args, "/edition=") ?? (Core.Installed(dir) ? Core.InstalledEdition(dir) : "Full"), theme = Value(args, "/theme=") ?? Core.Read(dir, "Theme") ?? "Blue", parts = Value(args, "/parts="), place = Value(args, "/skins="); if (place != null) { Core.Skins = place; Core.OwnPlace = false; } if (parts == null) parts = Core.Any(dir) ? Core.InstalledParts(dir) : "Plugin";
            string style = Value(args, "/style=") ?? Core.Read(dir, "Style") ?? "Taskbar";
            if (Array.IndexOf(Core.Parts, parts) < 0 || Array.IndexOf(Core.Editions, edition) < 0 || Array.IndexOf(Core.Themes, theme) < 0 || Array.IndexOf(Core.Styles, style) < 0) return 2; return Core.Do(install, dir, parts, edition, theme, style, false, Array.IndexOf(args, "/update") >= 0, Array.IndexOf(args, "/noskins") < 0) == null ? 0 : 1;
        }
        using (var one = new System.Threading.Mutex(false, "FMWindowsSetupWait"))
        {
            string note = Assembly.GetExecutingAssembly().Location + ".wait", game = null;
            if (File.Exists(note))
            {
                bool only; try { only = one.WaitOne(0); } catch (System.Threading.AbandonedMutexException) { only = true; }
                if (!only) return 0; game = WaitForGame(note); one.ReleaseMutex();
            }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Window(game)); return 0;
        }
    }
    // The plugin leaves the number of the running game and its folder in a note beside a download. Returns the folder once the game has ended.
    static string WaitForGame(string note)
    {
        try
        {
            var l = File.ReadAllLines(note); File.Delete(note); int id; if (l.Length < 2 || !int.TryParse(l[0], out id) || !File.Exists(Path.Combine(l[1], "fm.exe"))) return null;
            try { using (var p = Process.GetProcessById(id)) if (p.ProcessName.Equals("fm", StringComparison.OrdinalIgnoreCase)) p.WaitForExit(); } catch (ArgumentException) { } catch (InvalidOperationException) { }
            for (int i = 0; i < 20 && Core.Check(l[1], true, "Resource") != null; i++) System.Threading.Thread.Sleep(500); return l[1];
        }
        catch { return null; }
    }
    static string Value(string[] a, string k) { foreach (string x in a) if (x.StartsWith(k)) return x.Substring(k.Length); return null; }
}