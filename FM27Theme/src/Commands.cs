using System;
using System.IO;
using System.Text;
using BepInEx;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Development only: runs commands from BepInEx\FM27Browser\cmd.txt and writes out.txt. The skin plugin adds its own (More);
    // the ones here work with the theme alone as well.
    public static class Commands
    {
        public static Func<string, string, StringBuilder, bool> More;
        static readonly string Dir = Path.Combine(Paths.BepInExRootPath, "FM27Browser"); static float next;
        static void Run(string l, StringBuilder o)
        {
            int sp = l.IndexOf(' '); string c = sp < 0 ? l : l.Substring(0, sp), a = sp < 0 ? "" : l.Substring(sp + 1); if (Own(c, a, o) || More != null && More(c, a, o)) return;
            var root = Ui.Root;
            switch (c)
            {
                case "shot": ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "shot.png")); break;
                case "hist": o.AppendLine(root != null && root.Q("MainMenu", (string)null) != null ? "MainMenu layer" : "no history"); break;
                case "panels": { var pl = new Il2CppSystem.Collections.Generic.List<SI.Bindable.Panel>(); PanelManager.Instance.GetAllOpenPanels(pl); for (int i = 0; i < pl.Count; i++) o.AppendLine(pl[i].name + " ident=" + pl[i].Identifier); } break;
                case "dump": Dump(a == "" ? root : root.Q(a, (string)null), 0, a == "" ? 2 : 100, o); break;
                case "click": { SIButton hit = null; foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) => { if (hit != null) return; var b = e.TryCast<SIButton>(); if (b != null && (b.name == a || UiFind.Text(b) == a)) hit = b; }); if (hit == null) o.AppendLine("not found"); else { hit.SimulateButtonClick(false); o.AppendLine("pressed"); } } break;
                case "hover": o.AppendLine(UiFind.Hover(a)); break;
                case "press": { bool did = false; Ui.Each(root, e => { var q = e.TryCast<TextElement>(); if (did || q == null || !(q.text ?? "").Contains(a) || !UiFind.Visible(e)) return; for (var z = e; z != null; z = z.hierarchy.parent) { var b = z.TryCast<SIButton>(); if (b != null) { b.SimulateButtonClick(false); o.AppendLine("pressed " + b.name); did = true; break; } } }, 0, 120); } break;
                case "buttons": foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) => { var b = e.TryCast<SIButton>(); if (b != null) o.AppendLine(d.gameObject.name + " | " + b.name + " | " + UiFind.Text(b) + " | " + b.worldBound.ToString()); }); break;
                case "setres": if (a != "") { var q = a.Split((char)32); Screen.SetResolution(int.Parse(q[0]), int.Parse(q[1]), (FullScreenMode)int.Parse(q[2])); } o.AppendLine("screen " + Screen.width + "x" + Screen.height); break;
                // tap <word>: a real press on a text. link <name>: the same on a player, a club and so on
                case "tap": case "link": { VisualElement n = null; if (c == "tap") Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, e => { var q = e.TryCast<TextElement>(); if (n == null && q != null && (q.text ?? "").Contains(a) && e.name != "PlayerNameText" && UiFind.Visible(e)) n = e; }, 0, 120); foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) => { var q = e.TryCast<SI.Bindable.NavigableLink>(); if (n == null && q != null && (UiFind.Text(e) ?? "").Contains(a)) n = q; }, 0, 200); if (n == null) o.AppendLine("not found"); else { VisualElement t = n; UiFind.Walk(n, (e, _) => { if (e.TryCast<TextElement>() != null) t = e; }); Vector2 at = t.worldBound.center; void Send(EventType k) { var u = new Event { type = k, mousePosition = at, button = 0, clickCount = 1 }; EventBase ev = k == EventType.MouseDown ? PointerDownEvent.GetPooled(u) : k == EventType.MouseUp ? PointerUpEvent.GetPooled(u) : PointerMoveEvent.GetPooled(u); ev.target = t.Cast<IEventHandler>(); t.SendEvent(ev); } Send(EventType.MouseMove); Send(EventType.MouseDown); Send(EventType.MouseUp); } } break;
                case "gameskin":  // the skins the game reads from its own folder: list, choose by id (- is the game's look), or r to read the files again
                {
                    var lat = Aside.Game; if (lat == null) { o.AppendLine("no lattice"); break; }
                    if (a == "r") lat.ReloadSkins(); else if (a != "") lat.SelectSkin(a == "-" ? "" : a);
                    o.AppendLine("now " + (lat.AppliedSkin == null ? "-" : lat.AppliedSkin.Id)); foreach (var s in lat.Skins.m_skins) o.AppendLine(s.Id + " = " + s.DisplayName); break;
                }
                default: o.AppendLine("?"); break;
            }
        }
        // What belongs to this plugin.
        static bool Own(string c, string a, StringBuilder o)
        {
            switch (c)
            {
                case "upd": o.AppendLine(Updater.Debug(a)); break; case "mem": Memory(o); break; case "old": Look.Old = a == "1"; break; case "cost": o.Append(Cost.Run(a)); break; case "letters": Letters(o); break;
                case "css": Theme.Reload(); break; case "theme": if (Aside.Based) Aside.Choose(a); else Core.ThemeMode.Value = a; break; case "signs": File.WriteAllText(Path.Combine(Dir, "signs.txt"), Theme.SignNames()); break; case "colors": File.WriteAllText(Path.Combine(Dir, "colors.txt"), Theme.Usage()); break; case "skin": Features.SetSkin(a == "1"); break;
                case "pale": Pale.Dump(o); break; case "swap": { var w = a.Split((char)32); int n = 0; Ui.Each(Ui.Root, e => { if (!e.ClassListContains(w[0])) return; e.RemoveFromClassList(w[0]); e.AddToClassList(w[1]); n++; }, 0, 140); o.AppendLine(n + " changed"); break; } case "tidy": Tidy.Clean(GC.GetTotalMemory(false) / 1048576); break; case "gc": GC.Collect(); GC.WaitForPendingFinalizers(); Resources.UnloadUnusedAssets(); break; case "pal": o.AppendLine(Picker.Debug(a)); break;
                default: return false;
            }
            return true;
        }
        // Where the memory goes: the parts Unity knows, the pictures of the skin, the largest kinds of objects.
        public static void Memory(StringBuilder o)
        {
            const long M = 1048576; o.AppendLine("unity allocated " + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / M + " reserved " + UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / M + " | game scripts " + UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / M + " | graphics " + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / M + " | plugins (all) used " + GC.GetTotalMemory(false) / M + " held " + GC.GetGCMemoryInfo().TotalCommittedBytes / M + " MB");
            o.AppendLine("skin " + Ui.Weight()); o.AppendLine("cleaned " + Tidy.Times + " times, last " + Tidy.Last);
            var sums = new System.Collections.Generic.Dictionary<string, (long N, int C)>(); foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Texture>())) { string k = x.GetIl2CppType().Name; sums.TryGetValue(k, out var v); sums[k] = (v.N + UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x), v.C + 1); }
            foreach (var k in sums) o.AppendLine("  " + k.Key + " " + k.Value.C + " = " + k.Value.N / M + " MB");
        }
        // Every visible text with its place on the picture, for the contrast check (tools\contrast.py).
        public static void Letters(StringBuilder o)
        {
            foreach (var d in UiFind.Docs()) { var top = d.rootVisualElement.panel.visualTree.layout; if (!(top.width > 1f)) continue; UiFind.Walk(d.rootVisualElement, (e, _) => { var t = e.TryCast<TextElement>(); if (t == null || string.IsNullOrWhiteSpace(t.text)) return; var r = t.worldBound; string up = ""; int k = 0; for (var p = t.hierarchy.parent; p != null && k < 5; p = p.hierarchy.parent) if (!string.IsNullOrEmpty(p.name)) { up = p.name + "/" + up; k++; } var c = t.resolvedStyle.color; o.AppendLine(string.Join("\t", new[] { (r.x / top.width).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture), (r.y / top.height).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture), (r.width / top.width).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture), (r.height / top.height).ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture), ColorUtility.ToHtmlStringRGBA(c), t.name ?? "", up, t.text.Replace("\n", " ").Replace("\t", " ") })); }, 0, 200); }
        }
        public static void Tick()
        {
            if (Time.realtimeSinceStartup < next) return; next = Time.realtimeSinceStartup + 0.2f;
            More?.Invoke("watch.", "", null);
            string f = Path.Combine(Dir, "cmd.txt"); if (!File.Exists(f)) return;
            string[] lines; try { lines = File.ReadAllLines(f); File.Delete(f); } catch { return; }
            var sb = new StringBuilder();
            foreach (var l in lines) { try { sb.AppendLine("> " + l); Run(l.Trim(), sb); } catch (Exception e) { sb.AppendLine(e.ToString()); } }
            File.WriteAllText(Path.Combine(Dir, "out.txt"), sb.ToString());
        }
        public static string Cls(VisualElement e) { var sb = new StringBuilder(); var en = e.GetClassesForIteration(); if (en != null) for (int i = 0; i < en.Count; i++) sb.Append(en[i]).Append('.'); return sb.ToString(); }
        public static void Dump(VisualElement e, int k, int max, StringBuilder o)
        {
            if (e == null || k > max) return; var r = e.resolvedStyle; var t = e.TryCast<TextElement>(); var bg = r.backgroundImage;
            o.AppendLine(new string(' ', k * 2) + e.GetIl2CppType().Name + " #" + e.name + " " + e.worldBound.ToString() + " " + r.display + "/" + r.position + " op=" + r.opacity + " bg=#" + ColorUtility.ToHtmlStringRGBA(r.backgroundColor) + " bd=" + r.borderTopWidth + "/#" + ColorUtility.ToHtmlStringRGBA(r.borderTopColor) + " rad=" + r.borderTopLeftRadius + " cls=" + Cls(e) + (t != null ? " \"" + t.text + "\"" : "") + (bg.texture != null ? " tex=" + bg.texture.name : bg.sprite != null ? " spr=" + bg.sprite.name : ""));
            for (int i = 0; i < e.hierarchy.childCount; i++) Dump(e.hierarchy[i], k + 1, max, o);
        }
    }
}
