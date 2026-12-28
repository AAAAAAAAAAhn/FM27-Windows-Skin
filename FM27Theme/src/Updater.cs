using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Asks GitHub for a newer release, shows a card, downloads the setup program when the player says so
    // and hands it to Windows. The setup program waits for the game to end and only then opens its window.
    // Everything on the network runs on other threads, which touch nothing but the fields marked volatile.
    public static class Updater
    {
        const string Repo = "AAAAAAAAAAhn/FM27-Windows-Skin"; const long Most = 200L * 1024 * 1024;
        enum Stage { None, Found, Loading, Ready, Failed }
        class Release { public string Version, Name, Url, Hash; public long Size; }

        static volatile Stage stage = Stage.None; static volatile Release found; static volatile int percent; static volatile string why, note; static volatile bool busy;
        static CancellationTokenSource stop; static bool hidden, armed; static float nextCheck = 8f;
        static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FM Windows", "Update");
        static readonly Lazy<HttpClient> web = new Lazy<HttpClient>(() => { var c = new HttpClient { Timeout = TimeSpan.FromSeconds(20) }; c.DefaultRequestHeaders.UserAgent.ParseAdd("FM-Windows/" + Core.Version); return c; });

        // ---- the network
        static string test; // development only, set by a debug command: another address to ask
        static string Feed => test ?? "https://api.github.com/repos/" + Repo + "/releases/latest";
        static bool Trusted(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u)) return false; if (test != null && u.IsLoopback) return true;
            return u.Scheme == "https" && u.Host == "github.com" && u.AbsolutePath.StartsWith("/" + Repo + "/releases/download/", StringComparison.Ordinal);
        }
        static bool Newer(string a, string b) => System.Version.TryParse(a, out var x) && System.Version.TryParse(b, out var y) && x > y;

        static void Check()
        {
            if (busy || armed) return; busy = true;
            Task.Run(async () =>
            {
                try
                {
                    Release r = null;
                    using (var d = JsonDocument.Parse(await web.Value.GetStringAsync(Feed).ConfigureAwait(false)))
                    {
                        string v = (d.RootElement.GetProperty("tag_name").GetString() ?? "").TrimStart('v', 'V');
                        if (Regex.IsMatch(v, @"^\d{1,4}\.\d{1,4}\.\d{1,4}$") && Newer(v, Core.Version))
                            foreach (var a in d.RootElement.GetProperty("assets").EnumerateArray())
                            {
                                if (a.GetProperty("name").GetString() != "FM-Windows-Setup-" + v + ".exe") continue;
                                string hash = a.TryGetProperty("digest", out var g) ? g.GetString() ?? "" : ""; string url = a.GetProperty("browser_download_url").GetString(); long size = a.GetProperty("size").GetInt64();
                                if (!Regex.IsMatch(hash, "^sha256:[0-9a-fA-F]{64}$") || !Trusted(url) || size <= 0 || size > Most) { note = "update " + v + " is there, but its file cannot be trusted"; break; }
                                r = new Release { Version = v, Name = "FM-Windows-Setup-" + v + ".exe", Url = url, Hash = hash.Substring(7).ToUpperInvariant(), Size = size };
                            }
                    }
                    Tidy(r); if (r == null) { note = note ?? "no newer version"; return; }
                    found = r; note = "version " + r.Version + " is out"; stage = Stage.Found;
                }
                catch (Exception e) { note = "update check: " + e.GetBaseException().Message; }
                finally { busy = false; }
            });
        }
        // Setup files of other versions are of no use any more.
        static void Tidy(Release keep)
        {
            try { if (Directory.Exists(Folder)) foreach (string f in Directory.GetFiles(Folder, "FM-Windows-Setup-*")) if (keep == null || Path.GetFileName(f) != keep.Name) try { File.Delete(f); } catch { } } catch { }
        }
        static bool Whole(string file, Release r)
        {
            if (!File.Exists(file) || new FileInfo(file).Length != r.Size) return false;
            using (var s = File.OpenRead(file)) using (var h = SHA256.Create()) return Convert.ToHexString(h.ComputeHash(s)) == r.Hash;
        }

        static void Download()
        {
            var r = found; if (r == null || busy) return; busy = true; percent = 0; stage = Stage.Loading; var c = stop = new CancellationTokenSource();
            Task.Run(async () =>
            {
                string file = Path.Combine(Folder, r.Name), part = file + ".part";
                try
                {
                    Directory.CreateDirectory(Folder);
                    if (!Whole(file, r))
                    {
                        using (var a = await web.Value.GetAsync(r.Url, HttpCompletionOption.ResponseHeadersRead, c.Token).ConfigureAwait(false))
                        {
                            a.EnsureSuccessStatusCode(); long got = 0; var buf = new byte[81920];
                            using (var from = await a.Content.ReadAsStreamAsync(c.Token).ConfigureAwait(false)) using (var to = File.Create(part))
                                while (true)
                                {
                                    // A connection that has gone quiet for half a minute counts as lost.
                                    int n; using (var quiet = CancellationTokenSource.CreateLinkedTokenSource(c.Token)) { quiet.CancelAfter(30000); n = await from.ReadAsync(buf.AsMemory(), quiet.Token).ConfigureAwait(false); }
                                    if (n == 0) break; got += n; if (got > r.Size) throw new InvalidDataException(); await to.WriteAsync(buf.AsMemory(0, n), c.Token).ConfigureAwait(false); percent = (int)(got * 100 / r.Size);
                                }
                        }
                        if (!Whole(part, r)) throw new InvalidDataException(); File.Move(part, file, true);
                    }
                    c.Token.ThrowIfCancellationRequested(); percent = 100; stage = Stage.Ready;
                }
                catch (Exception e)
                {
                    try { File.Delete(part); } catch { }
                    if (c.IsCancellationRequested) stage = Stage.Found;
                    else { note = "download: " + e.GetBaseException().Message; why = e is InvalidDataException ? "받은 파일이 원본과 달라 지웠습니다" : e is UnauthorizedAccessException || e is IOException && !(e is HttpRequestException) && e.InnerException == null ? "파일을 저장하지 못했습니다" : "인터넷 연결을 확인해 주세요"; stage = Stage.Failed; }
                }
                finally { busy = false; }
            });
        }

        // The setup program finds the game to wait for in a note beside it. Explorer starts it, not the game:
        // otherwise Steam takes the game for running until the setup window is closed.
        static void Arm()
        {
            var r = found; string file = Path.Combine(Folder, r.Name); armed = true;
            try
            {
                using (var me = Process.GetCurrentProcess()) File.WriteAllLines(file + ".wait", new[] { me.Id.ToString(), BepInEx.Paths.GameRootPath });
                using (Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + file + "\"") { UseShellExecute = false })) { }
                Core.L.LogInfo("setup " + r.Version + " waits for the game to end");
            }
            catch (Exception e) { armed = false; Core.L.LogWarning("setup: " + e.Message); why = "설치 창을 준비하지 못했습니다"; stage = Stage.Failed; }
        }

        // What is new stands on the page of the release. The address is made here from the number alone; Explorer hands it to the player's own browser.
        static void Web(Release r)
        {
            string url = "https://github.com/" + Repo + "/releases/tag/v" + r.Version;
            try { using (Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + url + "\"") { UseShellExecute = false })) { } Core.L.LogInfo("opened " + url); }
            catch (Exception e) { Core.L.LogWarning("web page: " + e.Message); }
        }

        // ---- the switch in the start menu
        public static void Set(bool on)
        {
            Core.Updates.Value = on; Core.L.LogInfo("Updates=" + on);
            if (on) { Core.SkipVersion.Value = ""; hidden = false; nextCheck = 0; } else if (stage == Stage.Found) { stage = Stage.None; found = null; }
        }

        // ---- the card
        static VisualElement box, fill; static Label head; static string built; static float nextLook, born; static bool calm;
        static readonly List<(VisualElement El, Action Do, bool Main)> keys = new List<(VisualElement, Action, bool)>(); static int over = -1, downKey = -1; static bool downHere;
        public static float Room => box != null && box.panel != null ? 84 + Tall + 10 : 84; const float Tall = 138;

        public static void Tick(VisualElement root)
        {
            float now = Time.realtimeSinceStartup;
            if (Core.Updates.Value && now > nextCheck && (stage == Stage.None || stage == Stage.Found && hidden)) { nextCheck = now + 6 * 3600f; Check(); }
            if (note != null) { Core.L.LogInfo(note); note = null; }
            if (stage == Stage.Ready && !armed) { Arm(); hidden = false; }
            if (root == null || root.panel == null) return;
            // Never over a match: only the start screen and the screens of a career.
            if (now > nextLook) { nextLook = now + 0.5f; var m = root.Q("MainMenu", (string)null); calm = Core.InGame || m != null && UiFind.Visible(m); if (box != null && root.childCount > 0 && root[root.childCount - 1].Pointer != box.Pointer) box.BringToFront(); }
            var r = found; var s = stage; bool want = calm && r != null && s != Stage.None && !hidden && !(s == Stage.Found && Core.SkipVersion.Value == r.Version);
            if (!want) { if (box != null) { box.RemoveFromHierarchy(); box = null; built = null; keys.Clear(); downKey = -1; } return; }
            string key = s + r.Version + (Core.DeskEnabled.Value ? Theme.Seal : "-"); if (key != built || box == null || box.panel == null) { if (box == null) born = now; Build(root, r, s); built = key; }
            if (s == Stage.Loading && fill != null) { int p = percent; fill.style.width = new StyleLength(new Length(p, LengthUnit.Percent)); string t = "내려받는 중  " + p + "%"; if (head.text != t) head.text = t; }
            float k = Mathf.Clamp01((now - born) / 0.22f); k = k * k * (3f - 2f * k); box.style.opacity = k; box.style.translate = new StyleTranslate(new Translate(new Length((1f - k) * 40f), new Length(0f)));
        }

        static void Build(VisualElement root, Release r, Stage s)
        {
            if (box != null) box.RemoveFromHierarchy(); keys.Clear(); over = downKey = -1; fill = null;
            bool light = Core.DeskEnabled.Value && Theme.Light; Color ink = light ? new Color(0.09f, 0.16f, 0.27f) : Color.white, soft = light ? new Color(0.33f, 0.41f, 0.52f) : new Color(0.72f, 0.76f, 0.82f);
            box = new VisualElement { name = "FMWindowsUpdate" }; var b = box.style; b.position = Position.Absolute; b.right = 18 + Toast.Aside; b.bottom = 84; b.width = 490; b.height = Tall; b.justifyContent = Justify.SpaceBetween; b.backgroundColor = light ? new Color(0.98f, 0.99f, 1f, 0.99f) : new Color(0.11f, 0.12f, 0.14f, 0.99f); Ui.Radius(box, 12); Ui.Border(box, light ? new Color(0.30f, 0.50f, 0.80f, 0.45f) : new Color(1f, 1f, 1f, 0.20f)); Ui.Pad(box, 16, 14);
            var top = new VisualElement { pickingMode = PickingMode.Ignore }; top.style.flexDirection = FlexDirection.Row; top.style.alignItems = Align.Center; box.Add(top);
            var i = Ui.Img("start.png", 42); i.pickingMode = PickingMode.Ignore; i.style.flexShrink = 0; top.Add(i); var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.style.marginLeft = 13; c.style.flexGrow = 1; top.Add(c);
            string size = (r.Size / 1048576f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "MB";
            head = Ui.Text(s == Stage.Found ? "새 버전이 나왔습니다" : s == Stage.Loading ? "내려받는 중  " + percent + "%" : s == Stage.Ready ? "업데이트를 내려받았습니다" : "내려받지 못했습니다", 15.5f); head.style.color = ink; c.Add(head);
            var t = Ui.Text(s == Stage.Ready ? "게임을 끄면 설치 창이 열립니다. 저장은 직접 해 주세요." : s == Stage.Failed ? why : "FM Windows " + r.Version + "  ·  " + size + "  ·  지금 " + Core.Version, 12.5f); t.style.color = soft; t.style.marginTop = 4; c.Add(t);
            if (s == Stage.Loading) { var rail = new VisualElement { pickingMode = PickingMode.Ignore }; rail.style.height = 6; rail.style.backgroundColor = light ? new Color(0.80f, 0.85f, 0.92f) : new Color(1f, 1f, 1f, 0.14f); Ui.Radius(rail, 3); rail.style.overflow = Overflow.Hidden; fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.style.height = 6; fill.style.width = 0; fill.style.backgroundColor = Main; Ui.Radius(fill, 3); rail.Add(fill); box.Add(rail); }
            var row = new VisualElement { pickingMode = PickingMode.Ignore }; row.style.flexDirection = FlexDirection.Row; row.style.justifyContent = Justify.FlexEnd; box.Add(row);
            Press(row, "웹사이트에서 보기", ink, false, () => Web(r)); keys[0].El.style.marginLeft = 0; keys[0].El.style.marginRight = StyleKeyword.Auto;
            if (s == Stage.Found) { Press(row, "이 버전 건너뛰기", ink, false, () => { Core.SkipVersion.Value = r.Version; }); Press(row, "나중에", ink, false, () => hidden = true); Press(row, "업데이트", ink, true, Download); }
            else if (s == Stage.Loading) Press(row, "취소", ink, false, () => { try { stop.Cancel(); } catch { } });
            else if (s == Stage.Ready) Press(row, "확인", ink, true, () => hidden = true);
            else { Press(row, "닫기", ink, false, () => { hidden = true; stage = Stage.Found; }); Press(row, "다시 시도", ink, true, Download); }
            root.Add(box); try { Ui.ApplyFont(box); } catch { }
        }
        static readonly Color Main = new Color(0.14f, 0.45f, 0.94f), MainOver = new Color(0.24f, 0.55f, 1f); static Color Plain(bool on) => new Color(0.50f, 0.58f, 0.70f, on ? 0.38f : 0.20f);
        static void Press(VisualElement into, string text, Color ink, bool main, Action act)
        {
            var e = new VisualElement(); var s = e.style; s.height = 32; s.marginLeft = 8; s.justifyContent = Justify.Center; Ui.Pad(e, 15, 0); Ui.Radius(e, 8); s.backgroundColor = main ? Main : Plain(false);
            var t = Ui.Text(text, 13); t.style.color = main ? Color.white : ink; t.style.unityTextAlign = TextAnchor.MiddleCenter; e.Add(t); into.Add(e); keys.Add((e, act, main));
        }

        // True when the click belongs to the card, so nothing below it may use it.
        public static bool Pointer(Vector2 screen, bool down, bool up)
        {
            if (box == null || box.panel == null) return false; var p = Ui.ToPanel(screen); bool here = box.worldBound.Contains(p); int k = here ? keys.FindIndex(x => x.El.worldBound.Contains(p)) : -1;
            if (k != over) { over = k; for (int i = 0; i < keys.Count; i++) keys[i].El.style.backgroundColor = keys[i].Main ? (i == k ? MainOver : Main) : Plain(i == k); }
            if (down) { downKey = k; downHere = here; }
            if (up) { bool mine = downHere; int d = downKey; downKey = -1; downHere = false; if (d >= 0 && d == k) keys[k].Do(); return mine; }
            return here && down || downHere;
        }

        // ---- development only
        public static string Debug(string a)
        {
            if (a.StartsWith("feed ")) { test = a.Substring(5).Trim(); if (!Uri.TryCreate(test, UriKind.Absolute, out var u) || !u.IsLoopback) { test = null; return "only this PC"; } armed = false; hidden = false; stage = Stage.None; found = null; Check(); return "asked"; }
            if (a.StartsWith("tap ")) { var k = keys.Find(x => UiFind.Text(x.El) == a.Substring(4)); if (k.El == null) return "no such button"; var c = k.El.worldBound.center; var q = Ui.ToPanel(Vector2.zero); var z = Ui.ToPanel(new Vector2(100, 100)); var at = new Vector2((c.x - q.x) * 100f / (z.x - q.x), (c.y - q.y) * 100f / (z.y - q.y)); return "down " + Pointer(at, true, false) + " up " + Pointer(at, false, true); }
            return "stage=" + stage + " found=" + (found == null ? "-" : found.Version) + " percent=" + percent + " hidden=" + hidden + " armed=" + armed + " calm=" + calm + " card=" + (box != null) + " why=" + why + (box == null ? "" : " at " + box.worldBound.ToString());
        }
    }
}
