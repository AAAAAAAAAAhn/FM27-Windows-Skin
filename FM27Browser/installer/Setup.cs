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
// folder of skins under Documents, which need no plugin, or both. With the resource skins some screens of the game are changed too (Native.cs), with a copy kept to go back to.
// Other mods and the saves are not touched.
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
    static bool Ours(string id) { return Array.IndexOf(new[] { "FM Windows Blue", "FM Windows Light", "FM Windows Dark" }, id) >= 0; }
    static void AddSkins(string theme, bool update)
    {
        bool had = HasSkins();
        foreach (string n in SkinFiles()) { string p = Place(n); Directory.CreateDirectory(Path.GetDirectoryName(p)); using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n)) using (var o = File.Create(p + ".new")) s.CopyTo(o); if (File.Exists(p)) File.Delete(p); File.Move(p + ".new", p); }
        if (!update || !had) Choose("FM Windows " + (theme == "Custom" ? "Blue" : theme));
    }
    static void RemoveSkins()
    {
        var dirs = new List<string>(); foreach (string n in SkinFiles()) { string p = Place(n), d = Path.GetDirectoryName(p); if (File.Exists(p)) File.Delete(p); if (!dirs.Contains(d)) dirs.Add(d); }
        dirs.Sort((a, b) => b.Length - a.Length); foreach (string d in dirs) if (Directory.Exists(d) && Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d); if (Ours(Chosen)) Choose("");
    }
    public static bool Any(string game) { return Installed(game) || HasSkins() || Native.Present(game); }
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
    static bool CanWrite(string game, bool plugin, bool screens)
    {
        try
        {
            if (screens) foreach (string d in new[] { "", @"fm_Data\StreamingAssets\aa", @"fm_Data\StreamingAssets\aa\StandaloneWindows64" }) { string f = Path.Combine(game, d, "fmw-" + Guid.NewGuid().ToString("N") + ".tmp"); File.WriteAllText(f, ""); File.Delete(f); }
            if (plugin) foreach (string d in new[] { "plugins", "config" }) { string p = Path.Combine(game, "BepInEx", d); Directory.CreateDirectory(p); string f = Path.Combine(p, "fmw-" + Guid.NewGuid().ToString("N") + ".tmp"); File.WriteAllText(f, ""); File.Delete(f); }
            return true;
        }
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
    // Set when everything was done but the changes to the game's screens: after an update the game may have become another one than we know.
    public static bool Without; public static string Why = "";
    // Everything in the folder of the game. The skin works without the changed screens, so a game we do not know is no reason to stop; going back is.
    static void Side(bool install, string game, string parts, string edition, string theme, string style, bool update)
    {
        bool plugin = install && parts != "Resource", screens = install && parts != "Plugin"; Without = false;
        if (!screens && Native.Present(game)) Native.Restore(game);
        if (plugin) Install(game, edition, theme, style, update); else if (Installed(game)) Uninstall(game);
        if (screens) try { Native.Install(game); } catch (UnauthorizedAccessException) { throw; } catch (Exception e) { Without = true; Why = e.Message; }
    }
    // Returns null when done, otherwise the reason. Asks Windows for administrator rights only if the folder needs them.
    public static string Do(bool install, string game, string parts, string edition, string theme, string style, bool mayAsk, bool update, bool skins)
    {
        string bad = Check(game, install, parts); if (bad != null) return bad;
        try
        {
            if (parts == "Both" && theme == "Custom") theme = "Blue";  // colours of one's own are only in the plugin's look
            bool plugin = install && parts != "Resource" || Installed(game), screens = install && parts != "Plugin" || Native.Present(game);
            if (!CanWrite(game, plugin, screens))
            {
                if (!mayAsk) return "이 폴더에 쓸 권한이 없습니다.";
                var i = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, (install ? "/install /parts=" + parts : "/uninstall") + " /noskins \"/dir=" + game.TrimEnd('\\') + "\" /edition=" + edition + " /theme=" + theme + " /style=" + style + (update ? " /update" : "")) { Verb = "runas", UseShellExecute = true };
                using (var p = Process.Start(i)) { p.WaitForExit(); Without = p.ExitCode == 3; if (p.ExitCode != 0 && !Without) return "관리자 권한으로도 끝내지 못했습니다."; }
            }
            else Side(install, game, parts, edition, theme, style, update);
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
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; Font = new Font("Malgun Gothic", 9.75f); Text = "FM Windows " + Core.Version + (update ? " 업데이트" : " 설치"); ClientSize = new Size(1168, 542); BackColor = Back; ForeColor = Ink; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        var logo = new PictureBox { Image = Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png")), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(28, 24, 200, 58) }; Controls.Add(logo);
        Say("Football Manager 27 스킨", 250, 32, 290, Ink); Say("세 가지 구성 중에 골라 설치할 수 있습니다", 250, 56, 380, Soft);
        Say("게임 폴더", 28, 106, 200, Soft); path.SetBounds(28, 130, 480, 27); path.BackColor = Field; path.ForeColor = Ink; path.BorderStyle = BorderStyle.FixedSingle; path.TextChanged += delegate { Refresh2(false); }; Controls.Add(path);
        var look = Press("찾아보기", 518, 129, 94, 28, Field); look.Click += delegate { using (var f = new FolderBrowserDialog { Description = "fm.exe가 있는 Football Manager 27 폴더", SelectedPath = path.Text, ShowNewFolderButton = false }) if (f.ShowDialog(this) == DialogResult.OK) { path.Text = f.SelectedPath; Refresh2(true); } };
        Say(update ? "구성 (지금 쓰는 것이 골라져 있습니다)" : "구성", 28, 172, 504, Soft); Pick(parts, new[] { "플러그인", "리소스만", "플러그인 + 리소스" }, 196, 150); foreach (var r in parts) r.CheckedChanged += delegate { Fit(); };
        about.SetBounds(28, 226, 600, 22); about.ForeColor = Soft; Controls.Add(about);
        small.SetBounds(28, 252, 584, 26); small.ForeColor = Ink; small.Text = "저사양: 플러그인은 색상·글꼴·배경만 설치 (작업 표시줄·탭·창 없음)"; small.CheckedChanged += delegate { Fit(); }; Controls.Add(small);
        Say(update ? "테마 (지금 쓰는 것이 골라져 있습니다)" : "처음 적용될 테마", 28, 294, 504, Soft); Pick(themes, new[] { "블루", "라이트", "다크", "내 색상" }, 318, 126); themes[3].Visible = false;
        bars = Say(update ? "막대 모양 (지금 쓰는 것이 골라져 있습니다)" : "처음 적용될 막대 모양", 28, 356, 504, Soft); Pick(styles, new[] { "작업 표시줄", "Dock" }, 380, 126); foreach (var r in themes) r.CheckedChanged += delegate { Preview(); }; foreach (var r in styles) r.CheckedChanged += delegate { Preview(); };
        hint = Say("", 28, 414, 600, Soft);
        state.SetBounds(28, 446, 584, 40); state.ForeColor = Soft; Controls.Add(state);
        go = Press("설치", 492, 496, 120, 34, Blue); go.Click += delegate { Run(true); }; away = Press("제거", 384, 496, 98, 34, Field); away.Click += delegate { Run(false); }; AcceptButton = go;
        title.SetBounds(660, 28, 380, 24); title.ForeColor = Ink; title.Font = new Font(Font.FontFamily, 11.5f, FontStyle.Bold); Controls.Add(title);
        shot.SetBounds(660, 62, 480, 270); shot.SizeMode = PictureBoxSizeMode.Zoom; shot.BackColor = Field; shot.Cursor = Cursors.Hand; shot.Click += delegate { Large(); }; Controls.Add(shot);
        Press("◀", 1056, 24, 38, 30, Field).Click += delegate { Turn(-1); }; Press("▶", 1102, 24, 38, 30, Field).Click += delegate { Turn(1); };
        scene.SetBounds(660, 340, 480, 22); scene.ForeColor = Soft; Controls.Add(scene); tells.SetBounds(660, 372, 480, 150); tells.ForeColor = Ink; Controls.Add(tells);
        path.Text = update ? from : Core.FindGame(); Refresh2(true); ActiveControl = go;
        // It appears by itself, so it stays on top until it has been noticed: Windows may keep another program in front.
        if (update) { TopMost = true; Shown += delegate { Activate(); }; Activated += delegate { TopMost = false; }; }
    }
    // Pictures of what is chosen, out of the game: preview/<Part><Bar><Theme><number>.jpg, put in by build-installer.ps1. Bar: T taskbar, D dock, L light edition, N no plugin.
    readonly Label title = new Label(), scene = new Label(), tells = new Label(); readonly PictureBox shot = new PictureBox(); int page; string shown, what;
    static readonly string[] Scenes = { "홈", "선수 화면", "선수단", "전술", "시작 메뉴", "여러 창" };
    static string Called(string part) { return part == "Plugin" ? "플러그인 스킨" : part == "Resource" ? "리소스 스킨" : "리소스 + 플러그인"; }
    string Bar { get { return Part == "Resource" ? "N" : small.Checked ? "L" : styles[1].Checked ? "D" : "T"; } }
    int Count { get { return Bar == "T" || Bar == "D" ? Scenes.Length : 4; } }  // the start menu and windows only where they are
    void Turn(int by) { page = (page + by + Count) % Count; Preview(); }
    void Preview()
    {
        if (styles.Count == 0 || go == null) return; string part = Part, bar = Bar; int look = Math.Max(0, themes.FindIndex(r => r.Checked)); if (page >= Count) page = 0; bool mine = look == 3; if (mine) look = 0;  // own colours: nobody has the same, so blue stands for them
        string name = "preview/" + part + bar + Core.Themes[look] + (page + 1) + ".jpg", key = name + mine; if (shown == key) return; shown = key; title.Text = Called(part) + (bar == "L" ? " (저사양)" : "") + " 미리보기 " + (page + 1);
        what = Scenes[page] + " · " + themes[look].Text + (bar == "T" ? " · 작업 표시줄" : bar == "D" ? " · Dock" : ""); scene.Text = what + "  (" + (page + 1) + "/" + Count + (mine ? ", 내 색상 대신 블루로 보여 줍니다)" : ", 누르면 크게 보입니다)");
        var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name); var old = shot.Image; shot.Image = s == null ? null : Image.FromStream(s); if (old != null) old.Dispose();
        tells.Text = bar == "L" ? (part == "Plugin" ? "• 게임 원래 메뉴와 배치에 색상, 글꼴, 배경만 바꿉니다." : "• 리소스 스킨(왼쪽 사이드바)에 글꼴, 색상 창, 업데이트 알림만 더합니다.") + "\n• 작업 표시줄, 시작 메뉴, 탭, 창은 없습니다. 매 순간 하는 일이 가장 적습니다.\n• BepInEx가 필요합니다." + (part == "Plugin" ? " 게임 파일은 고치지 않습니다." : "\n• 게임 화면 파일 일부를 고칩니다. 원본은 백업해 두고 제거할 때 되돌립니다.\n• 게임이 업데이트되면 이 설치 파일을 다시 실행해 주세요.")
            : part == "Plugin" ? "• 윈도우처럼 작업 표시줄, 시작 메뉴, 탭, 창을 씁니다.\n• 내 색상을 만들 수 있고 Dock도 고를 수 있습니다.\n• BepInEx가 필요합니다. 게임 파일은 고치지 않습니다."
            : part == "Resource" ? "• 게임의 스킨 기능으로 동작해서 BepInEx가 필요 없습니다.\n• 왼쪽에 사이드바가 있고, 작업 표시줄·탭·창은 없습니다.\n• 게임 화면 파일 일부를 고칩니다. 원본은 백업해 두고 제거할 때 되돌립니다.\n• 게임이 업데이트되면 이 설치 파일을 다시 실행해 주세요."
            : "• 리소스 스킨의 모양에 작업 표시줄, 시작 메뉴, 탭, 창을 더합니다.\n• BepInEx가 필요합니다. 플러그인을 끄면 리소스 스킨만 남습니다.\n• 게임 화면 파일 일부를 고칩니다. 원본은 백업해 두고 제거할 때 되돌립니다.\n• 게임이 업데이트되면 이 설치 파일을 다시 실행해 주세요.";
    }
    void Large()
    {
        if (shot.Image == null) return; var area = Screen.FromControl(this).WorkingArea; int w = Math.Min(1600, area.Width * 9 / 10), h = w * 9 / 16; if (h > area.Height * 9 / 10 - 40) { h = area.Height * 9 / 10 - 40; w = h * 16 / 9; }
        using (var f = new Form { Text = title.Text + " - " + what, ClientSize = new Size(w, h), BackColor = Back, Icon = Icon, StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedSingle, MaximizeBox = false, MinimizeBox = false, KeyPreview = true })
        {
            var p = new PictureBox { Dock = DockStyle.Fill, Image = shot.Image, SizeMode = PictureBoxSizeMode.Zoom }; f.Controls.Add(p); p.Click += delegate { f.Close(); }; f.KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) f.Close(); }; f.ShowDialog(this); p.Image = null;
        }
    }
    Label Say(string t, int x, int y, int w, Color c) { var l = new Label { Text = t, Bounds = new Rectangle(x, y, w, 22), ForeColor = c }; Controls.Add(l); return l; }
    string Part { get { return Core.Parts[Math.Max(0, parts.FindIndex(r => r.Checked))]; } }
    // What the chosen way offers: colours of one's own only in the plugin's own look, a second kind of bar only with the whole plugin.
    void Fit()
    {
        if (styles.Count == 0 || go == null) return; bool plugin = Part != "Resource"; small.Visible = plugin;
        about.Text = Part == "Plugin" ? "작업 표시줄, 탭, 창, 사진과 숫자까지 모두 플러그인으로 씁니다." : Part == "Resource" ? "플러그인 없이 게임의 스킨 기능만으로 씁니다." : "리소스 스킨의 모양에 플러그인의 작업 표시줄, 탭, 창을 더합니다.";
        if (Part != "Plugin" && themes[3].Checked) themes[0].Checked = true; themes[3].Visible = own && Part == "Plugin"; Preview();
        bool bar = plugin && !small.Checked; bars.Visible = bar; foreach (var r in styles) r.Visible = bar;  // not read back: Visible is false until the window is shown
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
        state.Text = bad ?? (newer ? (old == "" ? "이전 버전" : old) + " → " + Core.Version + " 업데이트할 준비가 됐습니다. 다른 설정은 유지됩니다." : has && Part != "Plugin" && Core.HasSkins() && !Native.Whole(g) ? "게임이 업데이트되어 화면 파일이 원래대로 돌아갔습니다. 다시 설치하면 이어서 쓸 수 있습니다." : has ? "이미 설치되어 있습니다. 다시 설치해도 다른 설정은 유지됩니다." : "설치할 준비가 됐습니다.");
        bool drop = Core.Installed(g) && Part == "Resource", lose = Core.HasSkins() && Part == "Plugin";
        if (bad == null && (drop || lose)) state.Text = drop ? "플러그인은 제거되고 리소스 스킨만 남습니다. 플러그인 설정 파일은 그대로 둡니다." : "리소스 스킨은 제거되고 플러그인만 남습니다. 고친 게임 화면 파일도 원래대로 되돌립니다."; if (drop) newer = false;
        if (go != null) { go.Text = newer ? "업데이트" : has && !drop ? "다시 설치" : "설치"; away.Enabled = has; }
    }
    void Run(bool install)
    {
        string g = path.Text.Trim();
        if (!install && MessageBox.Show(this, "FM Windows를 제거할까요? 플러그인과 리소스 스킨이 함께 제거되고, 고친 게임 화면 파일은 원래대로 돌아갑니다.\n세이브와 설정 파일은 그대로 둡니다.", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor; state.ForeColor = Soft; state.Text = install ? "설치하는 중입니다..." : "제거하는 중입니다..."; Update(); string bad = Core.Do(install, g, Part, small.Checked ? "Light" : "Full", Core.Themes[themes.FindIndex(r => r.Checked)], Core.Styles[styles.FindIndex(r => r.Checked)], true, update, true); Cursor = Cursors.Default; Refresh2(false);
        if (bad != null) { state.ForeColor = Color.FromArgb(255, 190, 92); state.Text = bad; } else if (install && Core.Without) { state.ForeColor = Color.FromArgb(255, 190, 92); state.Text = "설치했습니다. 다만 게임 버전이 달라 사진 카드와 히든 능력치 화면은 넣지 못했습니다. 새 버전이 나오면 다시 설치해 주세요." + (Core.Why == "" ? "" : " (" + Core.Why + ")"); }
        else { state.ForeColor = Color.FromArgb(94, 214, 140); state.Text = install ? update ? Core.Version + " 버전으로 업데이트했습니다. 게임을 켜면 바로 적용됩니다." : "설치했습니다. 게임을 켜면 바로 적용됩니다." : "제거했습니다. 게임을 켜면 원래 화면으로 나옵니다."; }
    }
}

static class Program
{
    // Without a window: /install or /uninstall with /dir= /parts=Plugin|Resource|Both /edition= /theme= /style=, and /update to leave the skin on or off as it is.
    // /skins= puts the resource skins into another folder, for trying; /noskins leaves them alone. The exit code is 0 when it worked, 3 when all but the game's screens was done.
    [STAThread]
    static int Main(string[] args)
    {
        bool install = Array.IndexOf(args, "/install") >= 0, remove = Array.IndexOf(args, "/uninstall") >= 0;
        if (install || remove)
        {
            string dir = Value(args, "/dir=") ?? Core.FindGame(), edition = Value(args, "/edition=") ?? (Core.Installed(dir) ? Core.InstalledEdition(dir) : "Full"), theme = Value(args, "/theme=") ?? Core.Read(dir, "Theme") ?? "Blue", parts = Value(args, "/parts="), place = Value(args, "/skins="); if (place != null) { Core.Skins = place; Core.OwnPlace = false; } if (parts == null) parts = Core.Any(dir) ? Core.InstalledParts(dir) : "Plugin";
            string style = Value(args, "/style=") ?? Core.Read(dir, "Style") ?? "Taskbar";
            if (Array.IndexOf(Core.Parts, parts) < 0 || Array.IndexOf(Core.Editions, edition) < 0 || Array.IndexOf(Core.Themes, theme) < 0 || Array.IndexOf(Core.Styles, style) < 0) return 2; return Core.Do(install, dir, parts, edition, theme, style, false, Array.IndexOf(args, "/update") >= 0, Array.IndexOf(args, "/noskins") < 0) != null ? 1 : Core.Without ? 3 : 0;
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