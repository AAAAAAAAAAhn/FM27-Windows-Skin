using System;
using System.IO;
using System.Text;
using BepInEx;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Development only: runs commands from BepInEx\FM27Browser\cmd.txt and writes out.txt.
    public static class DebugCommands
    {
        static readonly string Dir = Path.Combine(Paths.BepInExRootPath, "FM27Browser");
        static float watchUntil; static string watched;
        // Everything with a picture or a colour that covers most of the screen, and the cameras and canvases; written when it changes.
        static void Watch()
        {
            var o = new StringBuilder(); o.AppendLine(Desk.State);
            foreach (var d in UiFind.Docs()) { o.AppendLine("doc " + d.gameObject.name + " order=" + d.sortingOrder + " panel=" + (d.panelSettings == null ? "-" : d.panelSettings.name + "/" + d.panelSettings.sortingOrder + " clear=" + d.panelSettings.clearColor)); Big(d.rootVisualElement, 0, 1f, o); }
            foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Camera>())) { var c = x.TryCast<Camera>(); if (c != null && c.isActiveAndEnabled) o.AppendLine("camera " + c.gameObject.name + " depth=" + c.depth + " flags=" + c.clearFlags + " mask=" + c.cullingMask + " scene=" + c.gameObject.scene.name + " target=" + (c.targetTexture == null ? "screen" : c.targetTexture.name)); }
            string s = o.ToString(); if (s == watched) return; watched = s; File.AppendAllText(Path.Combine(Dir, "watch.txt"), "==== " + DateTime.Now.ToString("HH:mm:ss.f") + "\n" + s);
        }
        static void Big(VisualElement e, int k, float op, StringBuilder o)
        {
            if (e == null || k > 60) return; var r = e.resolvedStyle; if (r.display == DisplayStyle.None) return; op *= r.opacity; var w = e.worldBound; var bg = r.backgroundImage;
            string pic = bg.texture != null ? bg.texture.name : bg.sprite != null ? bg.sprite.name : bg.renderTexture != null ? "rt:" + bg.renderTexture.name : bg.vectorImage != null ? "vector" : null; var im = e.TryCast<Image>(); if (im != null && im.image != null) pic = "image:" + im.image.name;
            if (w.width > 400 && w.height > 60 && (pic != null || r.backgroundColor.a > 0.02f)) o.AppendLine("  " + k + " #" + e.name + " " + w.ToString() + " op=" + op.ToString("0.00") + " bg=" + ColorUtility.ToHtmlStringRGBA(r.backgroundColor) + " pic=" + pic + " cls=" + Commands.Cls(e));
            for (int i = 0; i < e.hierarchy.childCount; i++) Big(e.hierarchy[i], k + 1, op, o);
        }
        public static bool Run(string c, string a, StringBuilder o)
        {
            if (c == "watch.") { if (Time.realtimeSinceStartup < watchUntil) try { Watch(); } catch (Exception e) { File.AppendAllText(Path.Combine(Dir, "watch.txt"), e.Message + "\n"); } return true; }
            switch (c)
            {
                case "versus": o.AppendLine(Versus.Dump()); break; case "sign": o.AppendLine(SignTry.Run(a)); break; case "deep": o.AppendLine(Deep.Ask(a)); break; case "deeps": o.AppendLine(Deep.Dump()); break; case "pens": o.AppendLine(a == "?" ? Shootout.Dump() : Shootout.Try(a)); break; case "scouted": o.AppendLine(Scouted.Dump()); break; case "song": if (a == "next") Song.Next(); else if (a == "back") Song.Back(); else if (a == "stop") Song.Toggle(); o.AppendLine(Song.Known + " " + Song.Playing + " " + Song.Title + " | " + Song.Artist + " " + Song.Trouble); break; case "more": o.AppendLine(SquadBoard.More()); break; case "roster": Roster.Want(a == "" ? 1.5f : float.Parse(a)); o.Append(Roster.Dump()); break; case "flow": if (a == "show") Flow.Show(UiFind.Main().rootVisualElement); o.Append(Flow.Dump()); break; case "squad": if (a == "") SquadBoard.Open(); else o.AppendLine(SquadBoard.Press(a)); break; case "lines": o.AppendLine(Lines.Dump()); break; case "rest": o.AppendLine(Rest.Dump()); break; case "photo": { var w = a.Split(new[] { (char)32 }, 2); o.AppendLine(a == "" ? OwnPhoto.Dump() : w.Length > 1 ? OwnPhoto.Put(w[0], w[1]) : OwnPhoto.Remove(a)); break; } case "live": o.AppendLine("page=" + Live.Page?.name + " at=" + Live.At?.name + " match=" + (Live.Match != null) + "\n" + GoalFace.Dump() + "\n" + LiveMan.Dump() + "\nsheet=" + FinalSheet.Shown); break; case "man": if (a == "next" || a == "back" || a == "flip") { o.AppendLine(LiveMan.Do(a)); break; } { var q = a.Split((char)32); o.AppendLine(LiveMan.Hit(new UnityEngine.Vector2(float.Parse(q[0]), float.Parse(q[1])))); break; } case "final": if (a == "x") FinalSheet.Shut(); else FinalSheet.Again(); break; case "today": Today.Go(int.Parse(a)); break; case "extra": Core.Flip(a); o.AppendLine(a + " " + Core.Has(a)); break;
                case "check": { var cb = UiFind.Main().rootVisualElement.Q(a, (string)null)?.TryCast<BaseBoolField>(); if (cb == null) o.AppendLine("no such box"); else { cb.value = !cb.value; o.AppendLine(cb.value.ToString()); } } break; case "excl": o.Append(Contract.Dump()); break; case "ident": o.Append(Ident.Dump(a == "copy")); break; case "wall": { if (a != "") { var q = a.Split(' '); Taste.SetLight(int.Parse(q[0])); Taste.SetPlace(int.Parse(q[1]), int.Parse(q[2])); } o.AppendLine("light " + Taste.Light + " at " + Taste.WallX + "," + Taste.WallY + " spare " + Taste.Spare); } break;
                case "hist": o.Append(Tabs.Dump()); break;
                case "switch": o.AppendLine(Tabs.Switch(int.Parse(a)).ToString()); o.Append(Tabs.Dump()); break;
                case "close": Tabs.Close(Tabs.Active); o.Append(Tabs.Dump()); break;
                case "reopen": Tabs.Reopen(); o.Append(Tabs.Dump()); break;
                case "shot": ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "shot.png")); break;
                case "props": Probe.Props(a, o); break;
                case "nodes": { var q = a.Split((char)32); var at = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement.Q(q[0], (string)null); if (at == null) o.AppendLine("no element"); else Probe.Nodes(at, int.Parse(q[1]), int.Parse(q[2]), o); } break;
                case "ask": { var q = a.Split((char)32); UnityEngine.UIElements.VisualElement at = null; foreach (var d in UiFind.Docs()) if (at == null && d.rootVisualElement != null) at = d.rootVisualElement.Q(q[0], (string)null); if (at == null) o.AppendLine("no element"); else Probe.Ask(at, q[1], q[2].Split((char)44), o); } break;
                case "portal": o.AppendLine(Portal.Try(a)); break;
                case "columns": o.Append(Columns.Dump()); break;
                case "menu": o.Append(Menu.Dump()); break;
                case "sender": o.Append(Inbox.Dump()); break;
                case "listed": o.Append(Listed.Dump()); break; case "sub": o.AppendLine(Marks.OpenSub(a)); break;
                case "deal": o.Append(Player.DealDump()); break; case "chart": if (a != "") Core.GameChart.Value = a == "1"; o.Append(Player.WebDump()); break;
                case "report": o.Append(Player.Reveal(int.Parse(a))); break;
                case "knows": Probe.Knows(a, o); break; case "corners": { var sc = UiFind.Main().rootVisualElement.Q("SpiderChart", (string)null)?.TryCast<FM.UI.FMSpiderChart>(); if (sc == null) o.AppendLine("no chart"); else Probe.Inside(sc, 0, 4, o); } break;
                case "paths": { var at = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement.Q(a, (string)null); if (at == null) o.AppendLine("no element"); else Probe.Paths(at, o); } break;
                case "got": Probe.Got(o); break; case "shape": if (a != "") Core.NumberShape.Value = a; o.AppendLine(Gauges.Dump()); break; case "nums": o.Append(Numbers.Dump()); break; case "tags": o.Append(Tags.Dump()); break; case "rivals": o.AppendLine(Rivals.Dump()); break; case "faces": o.Append(Faces.Dump()); break; case "imgs": { var rr = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement; var li = UQueryExtensions.Query(rr, a == "" ? "PersonImage" : a, (string)null).ToList(); for (int i = 0; i < li.Count && i < 14; i++) o.AppendLine(Faces.About(li[i])); break; } case "heard": foreach (var h in Faces.Heard.ToString().Split((char)10)) if (h.Contains(a) && !h.EndsWith("| null") || a == "all") o.AppendLine(h.TrimEnd()); break; case "fake": { var q = a.Split((char)32); Faces.Fake(q[0], long.Parse(q[1])); break; } case "roll": { var li = UQueryExtensions.Query(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, (string)null, "unity-scroll-view").ToList(); for (int i = 0; i < li.Count; i++) { var v = li[i].TryCast<ScrollView>(); if (v == null || v.layout.height < 200f || !UiFind.Visible(v)) continue; v.scrollOffset = new Vector2(0f, float.Parse(a)); o.AppendLine(v.name + " " + v.scrollOffset.y + " of " + v.verticalScroller.highValue); } break; } case "labels": { int k = 0; Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, e => { var q = e.TryCast<Label>(); if (q == null || k >= 12 || !(e.name == "FMWindowsNumber" || e.hierarchy.parent?.name == "FMWindowsCard")) return; k++; var r = q.resolvedStyle; var fd = r.unityFontDefinition; var fa = fd.fontAsset; o.AppendLine(q.text + " font=" + (fa == null ? "-" : fa.name + " atlas=" + (fa.atlasTexture == null ? "GONE" : fa.atlasTexture.width + "") + " mat=" + (fa.material == null ? "GONE" : fa.material.name)) + " size=" + r.fontSize + " col=" + r.color + " op=" + r.opacity + " vis=" + r.visibility + " gen=" + r.unityTextGenerator); if (a == "1") q.style.unityFontDefinition = StyleKeyword.Null; if (a == "2") q.style.unityTextGenerator = TextGeneratorType.Standard; if (a == "3") q.style.unityTextGenerator = TextGeneratorType.Advanced; if (a == "4") Css.Apply(q, false); q.MarkDirtyRepaint(); }, 0, 140); break; } case "cardpick": o.Append(Faces.Pick()); break; case "asked": o.Append(Faces.Heard); break; case "hidden": Player.Tab(a == "1"); break;
                case "fields": Probe.Fields(a, o); break;
                case "secret": { if (a == "on" || a == "off") Secret.Always = a == "on"; else { var g = Secret.Get(uint.Parse(a), UnityEngine.Time.realtimeSinceStartup); o.AppendLine(Secret.Said + (Secret.Busy ? " (looking)" : "")); if (g != null) { o.Append(g.Now + "/" + g.Most); foreach (var x in g.Of) o.Append(" " + x.Key + "=" + x.Value); o.AppendLine(); } } } break;
                case "see": { var seen = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement.Q(a, (string)null)?.TryCast<SIVisible>(); if (seen == null) o.AppendLine("no such SIVisible"); else Probe.Inside(seen, 0, 5, o); } break;
                case "quiet": if (a != "") Core.QuietMatch.Value = a == "1"; o.AppendLine(Quiet.Dump()); break;
                case "docs": foreach (var d in UiFind.Docs()) o.AppendLine(d.gameObject.name + " order=" + d.sortingOrder + " ps=" + d.panelSettings?.name + "/" + d.panelSettings?.sortingOrder + " " + d.rootVisualElement.worldBound.ToString()); break;
                case "buttons":
                    foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) => { var b = e.TryCast<SIButton>(); if (b != null) o.AppendLine(d.gameObject.name + " | " + b.name + " | " + UiFind.Text(b) + " | " + b.worldBound.ToString()); });
                    break;
                case "guard": KeyGuard.Set(a == "1"); o.AppendLine(KeyGuard.Dump()); break;
                case "push": foreach (var d in UiFind.Docs()) if (d.gameObject.name == "MainUIDocument") { d.rootVisualElement.style.top = float.Parse(a); d.rootVisualElement.style.height = 1050 - float.Parse(a); } break;
                case "wins": foreach (var w in Windows.All) if (w.P == null) o.AppendLine(w.Title + " own " + w.Frame.worldBound + " min=" + w.Min + " max=" + w.Max + " focus=" + (Windows.Focus == w)); else o.AppendLine(w.Title + " ident=" + w.Ident + " " + w.P.worldBound.ToString() + " parent=" + w.P.parent.name + " " + w.P.parent.worldBound.ToString()); break;
                case "hit": { var xy = a.Split(' '); var at = new Vector2(float.Parse(xy[0]), float.Parse(xy[1])); var rr = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement; var t = rr.panel.Pick(at); if (t == null) { o.AppendLine("nothing there"); break; } o.AppendLine(t.GetIl2CppType().Name + " #" + t.name + " " + UiFind.Text(t)); void Send(EventType k) { var u = new Event { type = k, mousePosition = at, button = 0, clickCount = 1 }; EventBase ev = k == EventType.MouseDown ? PointerDownEvent.GetPooled(u) : k == EventType.MouseUp ? PointerUpEvent.GetPooled(u) : PointerMoveEvent.GetPooled(u); ev.target = t.Cast<IEventHandler>(); t.SendEvent(ev); } Send(EventType.MouseMove); Send(EventType.MouseDown); Send(EventType.MouseUp); break; }
                case "tag": { var q = a.Split(' '); int n = 0; foreach (var d in UiFind.Docs()) { var li = UQueryExtensions.Query(d.rootVisualElement, (string)null, q[0]).ToList(); for (int i = 0; i < li.Count; i++) { var g = li[i]; bool page = false; for (var z = g; z != null; z = z.hierarchy.parent) if (z.name == q[1]) page = true; if (!page) continue; g.AddToClassList(q[2]); n++; o.AppendLine(g.worldBound + " " + g.resolvedStyle.display + " " + g.resolvedStyle.visibility + " op=" + g.resolvedStyle.opacity); } } o.AppendLine(n + " tagged"); break; }
                case "winmin": { var w = Windows.All[0]; w.Min = !w.Min; Windows.Apply(w); } break;
                case "winmax": { var w = Windows.All[0]; w.Max = !w.Max; Windows.Apply(w); } break;
                case "desk": o.Append(Desk.Dump()); break;
                case "ptr": { var q = a.Split(' '); var at = new Vector2(float.Parse(q[0]) * Screen.width, (1f - float.Parse(q[1])) * Screen.height); bool d = Bar.Pointer(at, true, true, false, false), u = Bar.Pointer(at, false, false, true, false); o.AppendLine("taken " + d + " " + u + " room=" + Room.Left + "," + Room.Top + "," + Room.Right); break; } case "right": { var q = a.Split(' '); o.AppendLine("taken " + Shell.Now.Pointer(new Vector2(float.Parse(q[0]) / Css.Area().x * Screen.width, (1f - float.Parse(q[1]) / Css.Area().y) * Screen.height), false, false, true, false, false, false)); break; } case "rptr": { var q = a.Split(' '); var at = new Vector2(float.Parse(q[0]) * Screen.width, (1f - float.Parse(q[1])) * Screen.height); o.AppendLine("taken " + Desk.Pointer(at, false, false, true, false, false, false)); break; } case "drag": { var q = a.Split(' '); o.AppendLine(Desk.DragPath(new Vector2(float.Parse(q[0]) * Screen.width, (1f - float.Parse(q[1])) * Screen.height), new Vector2(float.Parse(q[2]) * Screen.width, (1f - float.Parse(q[3])) * Screen.height), q.Length > 4)); break; } case "fakeside":
                    var fo = Bar.Root.Q("FakeSide", (string)null); if (fo != null) fo.RemoveFromHierarchy(); if (a == "0") break;
                    if (a.StartsWith("body")) { Bar.Root.Q("MenuBody", (string)null).style.left = float.Parse(a.Substring(5)); break; }
                    { var q = a.Split(' '); var fb = Ui.Box(new Color(0.35f, 0.12f, 0.45f, 1f)); fb.name = "FakeSide"; var fs = fb.style; fs.position = Position.Absolute; fs.top = 0; fs.bottom = 0; fs.width = float.Parse(q[1]); if (q[0] == "left") fs.left = 0; else fs.right = 0; for (int fi = 0; fi < 9; fi++) { var fx = Ui.Box(new Color(1f, 1f, 1f, 0.15f)); fx.name = "SomeButton" + fi; fx.style.height = 40; fx.style.marginTop = 24; fx.style.marginLeft = 10; fx.style.marginRight = 10; fb.Add(fx); } Bar.Root.Insert(Bar.Root.hierarchy.IndexOf(Bar.Host), fb); } break;
                case "sideset": Features.SetSide(a == "1"); break; case "prefs": { SIDropdown dd = null; foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) => { if (dd == null && e.ClassListContains("nd-settings")) for (var u = e; u != null; u = u.hierarchy.parent) { var x = u.TryCast<SIDropdown>(); if (x != null) { dd = x; break; } } }); if (dd == null) o.AppendLine("no dropdown"); else dd.ShowDropdown(); break; } case "row": { VisualElement tx = null; foreach (var d in UiFind.Docs()) { var fl = d.rootVisualElement.Q("FloatingElement", (string)null); if (fl != null) UiFind.Walk(fl, (e, _) => { var l = e.TryCast<TextElement>(); if (tx == null && l != null && l.text == a) tx = e; }); } if (tx == null) { o.AppendLine("no row"); break; } VisualElement rw = tx; while (rw != null && rw.TryCast<DropdownRow>() == null) rw = rw.hierarchy.parent; if (rw == null) { o.AppendLine("no parent"); break; } var ce = EventBase<ClickEvent>.GetPooled(); ce.target = tx.Cast<IEventHandler>(); tx.SendEvent(ce); o.AppendLine("sent"); break; } case "startkey": Desk.ToggleStart(); break; case "marks": o.AppendLine(Marks.Dump()); break; case "apps": foreach (var ap in Desk.Apps) o.AppendLine(ap.Id + " [" + ap.Title + "] " + ap.Screen + " first=" + ap.First + " extra=" + ap.Extra); break; case "open": { var ap = Desk.Apps.Find(x => x.Title == a); if (ap == null) o.AppendLine("not found"); else Desk.Launch(ap, 0); break; } case "pin": { var ap = Desk.Apps.Find(x => x.Title == a); if (ap != null) Desk.Pin(ap); break; } case "unpin": { var ap = Desk.Apps.Find(x => x.Title == a); if (ap != null) Desk.Unpin(ap); break; } case "pinreset": Desk.ResetPins(); break; case "tabset": Features.SetTabs(a == "1"); break; case "hot": o.AppendLine(Desk.PressHot(a) ? "ok" : "not found"); break; case "deskset": Core.DeskEnabled.Value = a == "1"; break;
                case "style": Core.DeskStyle.Value = a; break; case "real": // x y [x2 y2]: a click, or a drag, in the order a real one takes
                    {
                        var q = a.Split(' '); Vector2 P(int i) => new Vector2(float.Parse(q[i]) / Css.Area().x * Screen.width, (1f - float.Parse(q[i + 1]) / Css.Area().y) * Screen.height); var one = P(0); var two = q.Length > 3 ? P(2) : one;
                        string Send(Vector2 at, bool d, bool held, bool u) { if (Picker.Pointer(at, d, held, u)) { if (d) Windows.Touch(Ui.ToPanel(at)); return "colours"; } if (Shell.Now.Pointer(at, d, u, false, false, false, false)) return "bar"; return Bar.Pointer(at, d, held, u, false) ? "window" : "game"; }
                        o.Append(Send(one, true, true, false)); if (two != one) o.Append(" " + Send(two, false, true, false)); o.AppendLine(" " + Send(two, false, false, true)); break;
                    }
                case "side": Desk.SetSide(int.Parse(a)); break; case "settings": Settings.Open(a); break; case "textsize": Taste.SetText(int.Parse(a)); break; case "clear": Taste.SetClear(int.Parse(a)); break; case "mailphoto": Taste.SetMail(int.Parse(a)); break; case "playerphoto": Taste.SetPlayer(int.Parse(a)); break; case "sizes": o.AppendLine(Sizes.Say()); break; case "addfont": case "addpic": Taste.Take(a, c == "addfont"); o.AppendLine(Taste.Note); break; case "setdo": o.AppendLine(Settings.Press(a)); break; case "presshot": o.AppendLine("" + Desk.PressHot(a)); break;
                case "home": o.AppendLine(Home.Press(int.Parse(a))); break;
                case "node": { var nm = Tabs.Mgr; var nd = nm.m_history[nm.m_current.Value]; var rf = nd.m_panelIDReference; o.AppendLine(nd.Name + " guid=" + (rf == null ? "null" : rf.AssetGUID) + " args=" + (nd.m_arguments == null ? 0 : nd.m_arguments.Count)); if (nd.m_arguments != null) foreach (var ar in nd.m_arguments) o.AppendLine("  " + ar.Name + " | " + ar.TypeIdentifier + " | " + ar.RelativeAlias + " | parent=" + ar.Parent + " | " + ar.AbsoluteAlias.ToString() + " | " + ar.Value.ToString()); } break;
                case "pid": foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<PanelID>())) if (x.name.Contains(a)) o.AppendLine(x.name); break;
                case "sheet": { var ss = Theme.Sheet; o.AppendLine("rules=" + ss.m_Rules.Length + " mask=" + ss.nonEmptyTablesMask + " tables=" + (ss.m_Tables == null ? -1 : ss.m_Tables.Length) + " rebuild=" + ss.m_RequiresRebuild + " colors=" + (ss.colors == null ? -1 : ss.colors.Length)); if (ss.m_Tables != null) foreach (var tb in ss.m_Tables) o.AppendLine(" table " + (tb == null ? -1 : tb.Count)); var r0 = ss.m_Rules[0]; o.AppendLine("rule0 props=" + r0.m_Properties.Length + " sel=" + r0.m_ComplexSelectors.Length); var c0 = r0.m_ComplexSelectors[0]; o.AppendLine(c0.ToString() + " spec=" + c0.specificity + " order=" + c0.orderInStyleSheet + " parts=" + c0.selectors.Length + " rule=" + (c0.rule != null)); foreach (var sl in c0.selectors) o.AppendLine("  " + sl.ToString() + " rel=" + sl.previousRelationship + " mask=" + sl.pseudoStateMask + "/" + sl.negatedPseudoStateMask); foreach (var p0 in r0.m_Properties) o.AppendLine("  " + p0.name + " id=" + p0.id + " vals=" + (p0.m_Values == null ? -1 : p0.m_Values.Length)); var rt = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement; o.AppendLine("root sheets=" + rt.styleSheets.count + " contains=" + rt.styleSheets.Contains(ss)); } break;
                case "step": Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement.Q("OverviewTitleBar", (string)null), e => { var q = e.TryCast<FM.UI.Widgets.SecondaryNavigationBarShortcutElement>(); if (q != null) { q.OpenStep(int.Parse(a)); o.AppendLine("step"); } }, 0, 60); break;
                case "openguid": PanelManager.Instance.Open(new UnityEngine.AddressableAssets.AssetReferenceT<PanelID>(a), null); break;
                case "openname": { var row = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement; SIButton pb = null; Ui.Each(row, e => { if (pb == null && UiFind.Visible(e)) { var q = e.TryCast<SIButton>(); if (q != null && (UiFind.Text(q) ?? "").Contains(a)) pb = q; } }, 0, 120); o.AppendLine(pb == null ? "none" : pb.name + " " + pb.worldBound.ToString()); if (pb != null) pb.SimulateButtonClick(false); } break;
                case "texts": { int k = 0; Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, e => { var q = e.TryCast<TextElement>(); if (q != null && k < 12 && (q.text ?? "").Contains(a) && UiFind.Visible(e)) { k++; string up = ""; var z = e; for (int m = 0; m < 9 && z != null; m++, z = z.hierarchy.parent) up += " < " + z.GetIl2CppType().Name + "#" + z.name; o.AppendLine(q.text + up); } }, 0, 120); } break;
                case "hover": o.AppendLine(UiFind.Hover(a)); break;
                case "press": { bool did = false; Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, e => { var q = e.TryCast<TextElement>(); if (did || q == null || !(q.text ?? "").Contains(a) || !UiFind.Visible(e)) return; for (var z = e; z != null; z = z.hierarchy.parent) { var b = z.TryCast<SIButton>(); if (b != null) { b.SimulateButtonClick(false); o.AppendLine("pressed " + b.name); did = true; break; } } }, 0, 120); } break;
                case "pick": { var xy = a.Split(' '); var rr = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement; for (var z = rr.panel.Pick(new Vector2(float.Parse(xy[0]), float.Parse(xy[1]))); z != null; z = z.hierarchy.parent) o.AppendLine(z.GetIl2CppType().Name + " #" + z.name + " " + z.worldBound.ToString() + " bg=" + ColorUtility.ToHtmlStringRGBA(z.resolvedStyle.backgroundColor)); } break;
                case "start": Desk.OpenStart(); break; case "setres": { if (a != "") { var q = a.Split((char)32); Screen.SetResolution(int.Parse(q[0]), int.Parse(q[1]), (FullScreenMode)int.Parse(q[2])); } var z = Css.Area(); o.AppendLine("screen " + Screen.width + "x" + Screen.height + " mode " + (int)Screen.fullScreenMode + " display " + Display.main.systemWidth + "x" + Display.main.systemHeight + " area " + z.x + "x" + z.y); } break; case "zoom": foreach (var d in UiFind.Docs()) if (d.gameObject.name == "MainUIDocument") { d.panelSettings.scale = float.Parse(a, System.Globalization.CultureInfo.InvariantCulture); var z = Css.Area(); o.AppendLine("mode " + d.panelSettings.scaleMode + " scale " + d.panelSettings.scale + " ref " + d.panelSettings.referenceResolution + " area " + z.x + "x" + z.y); } break; case "homestart": Home.OpenList(); break; 
                case "res": foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Texture2D>())) if (System.Text.RegularExpressions.Regex.IsMatch(x.name, a, System.Text.RegularExpressions.RegexOptions.IgnoreCase)) o.AppendLine("tex " + x.name); foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Sprite>())) if (System.Text.RegularExpressions.Regex.IsMatch(x.name, a, System.Text.RegularExpressions.RegexOptions.IgnoreCase)) o.AppendLine("spr " + x.name); break;
                case "last": { SIButton lastOne = null; Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, e => { var lb = e.TryCast<SIButton>(); if (lb != null && UiFind.Visible(e) && (lb.name == a || UiFind.Text(lb) == a)) lastOne = lb; }); if (lastOne == null) o.AppendLine("not found"); else { lastOne.SimulateButtonClick(false); o.AppendLine("pressed"); } } break;
                case "header": { bool hit2 = false; var heads = UQueryExtensions.Query(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement, (string)null, "streamed-table__header").ToList(); for (int i = 0; i < heads.Count && !hit2; i++) { var ht = heads[i].Q("text", (string)null)?.TryCast<TextElement>(); if (ht == null || ht.text != a || !UiFind.Visible(heads[i])) continue; Button hb = null; UiFind.Walk(heads[i], (e, _) => { if (hb == null) hb = e.TryCast<Button>(); }); if (hb == null) continue; hit2 = true; { var ev = NavigationSubmitEvent.GetPooled(); ev.target = hb.Cast<IEventHandler>(); hb.SendEvent(ev); } o.AppendLine("submitted " + (hb.clickable != null)); } if (!hit2) o.AppendLine("not found"); } break;
                case "watch": watchUntil = UnityEngine.Time.realtimeSinceStartup + 40f; File.WriteAllText(Path.Combine(Dir, "watch.txt"), ""); break;
                case "panels": { var pl = new Il2CppSystem.Collections.Generic.List<SI.Bindable.Panel>(); PanelManager.Instance.GetAllOpenPanels(pl); for (int i = 0; i < pl.Count; i++) o.AppendLine(pl[i].name + " ident=" + pl[i].Identifier + " settled=" + Windows.Settled(pl[i])); } break;
                case "find": Search.Type(a); break;
                case "found": o.Append(Search.Dump()); o.Append(Finder.Dump()); o.AppendLine("pictures " + Search.Pictures()); break; case "seek": o.Append(Finder.Try(a)); break; case "go": Search.Go(int.Parse(a)); break;
                case "ctx": Desk.Context(Desk.ByTitle(a)); break;
                case "esc": Desk.Escape(); break;
                case "launch": Desk.Launch(Desk.ByTitle(a.Substring(2)), int.Parse(a.Substring(0, 1))); break;
                case "detach": Tabs.Detach(int.Parse(a), new Vector2(300, 200)); break;
                case "attach": Tabs.Attach(Windows.All[0], int.Parse(a)); break;
                case "docdump": foreach (var d in UiFind.Docs()) { if (d.gameObject.name == "MainUIDocument" || d.gameObject.name.Contains("Navigation")) continue; o.AppendLine("=== " + d.gameObject.name); Commands.Dump(d.rootVisualElement, 0, 40, o); } break;
                case "poke":  // the mouse at a place of the main screen (1680 wide): poke 1520 188 ; poke 1520 188 over  only moves there
                    {
                        var xy = a.Split(' '); var at = new Vector2(float.Parse(xy[0]), float.Parse(xy[1])); var t = UiFind.Main().rootVisualElement.panel.Pick(at); if (t == null) { o.AppendLine("nothing there"); break; } var m = new Event { mousePosition = at, button = 0, clickCount = 1 };
                        void Send(EventBase e) { e.target = t.Cast<IEventHandler>(); t.SendEvent(e); }
                        m.type = EventType.MouseMove; Send(PointerOverEvent.GetPooled(m)); Send(PointerEnterEvent.GetPooled(m)); Send(PointerMoveEvent.GetPooled(m)); if (xy.Length < 3) { m.type = EventType.MouseDown; Send(PointerDownEvent.GetPooled(m)); m.type = EventType.MouseUp; Send(PointerUpEvent.GetPooled(m)); } o.AppendLine("poked " + t.name); break;
                    }
                case "drop":  // opens the list of a dropdown by the name of what holds it: drop SquadButton
                    { SIDropdown dl = null; var dh = UiFind.Main().rootVisualElement.Q(a, (string)null); if (dh != null) UiFind.Walk(dh, (e, _) => { if (dl == null) dl = e.TryCast<SIDropdown>(); }); if (dl == null) o.AppendLine("no dropdown"); else dl.ShowDropdown(); break; }
                case "fits":  // the cards of a player's page: which lie over each other or end outside the window
                    {
                        var pg = Look.Up(UiFind.Main().rootVisualElement, "PlayerReport"); if (pg == null) { o.AppendLine("no page"); break; } var at = new System.Collections.Generic.List<(string N, Rect R)>(); var on = pg.worldBound;
                        bool Vis(VisualElement e) { for (var u = e; u != null && u.Pointer != pg.Pointer; u = u.hierarchy.parent) if (u.resolvedStyle.display == DisplayStyle.None || u.resolvedStyle.visibility == Visibility.Hidden || u.resolvedStyle.opacity < 0.05f) return false; return true; }
                        void See(string n, VisualElement e) { if (e == null || !Vis(e)) return; var r = e.worldBound; if (r.width > 20f && r.height > 20f) at.Add((n, r)); }
                        var bl = pg.Q("PlayerAttributesBlock", (string)null); if (bl == null) { o.AppendLine("no block"); break; }
                        See("attributes", bl.Q((string)null, "player-attributes-block-min-width") ?? bl.Q("frames-player-attributes-standard-and-min", (string)null)); See("facts", bl.Q("InfoBlockFrame", (string)null)); See("standing", bl.Q("FMWMore", (string)null)); See("standing", pg.Q("FMWindowsStanding", (string)null));
                        var ch = bl.Q("AttributeSpiderChartExpanded", (string)null); for (int i = 0; ch != null && i < ch.hierarchy.childCount; i++) if (ch.hierarchy[i].ClassListContains("flex-grow-class")) See("chart", ch.hierarchy[i]); var ro = bl.Q("player-pos-selection-pitch-frame", (string)null); for (; ro != null && ro.Pointer != bl.Pointer; ro = ro.hierarchy.parent) if (ro.resolvedStyle.backgroundImage.texture != null || ro.resolvedStyle.borderTopWidth > 0.5f) { See("roles", ro); break; }
                        var gr = bl.hierarchy.parent; int nt = 0; for (int i = 0; i < gr.hierarchy.childCount; i++) { var t = gr.hierarchy[i]; if (!t.ClassListContains("si-tile") || t.Pointer == bl.Pointer) continue; nt++; var l = UQueryExtensions.Query(t, "layout-tile-base-container", (string)null).ToList(); bool any = false; for (int j = 0; j < l.Count && !any; j++) { int k0 = at.Count; See(t.name, l[j]); any = at.Count > k0; } if (!any) o.AppendLine("UNSEEN " + t.name); }
                        int bad = 0; for (int i = 0; i < at.Count; i++) { var r = at[i].R; if (r.xMax > on.xMax + 2f || r.xMin < on.xMin - 2f || r.yMax > on.yMax + 2f) { bad++; o.AppendLine("OUTSIDE " + at[i].N + " " + r); } for (int j = i + 1; j < at.Count; j++) { var q = at[j].R; float w = Mathf.Min(r.xMax, q.xMax) - Mathf.Max(r.xMin, q.xMin), h = Mathf.Min(r.yMax, q.yMax) - Mathf.Max(r.yMin, q.yMin); if (w > 2f && h > 2f) { bad++; o.AppendLine("OVER " + at[i].N + " / " + at[j].N + " " + w.ToString("0") + "x" + h.ToString("0")); } } }
                        o.AppendLine((bad == 0 ? "fits" : "BAD " + bad) + " tiles=" + nt + " cards=" + at.Count + " page " + on.width.ToString("0") + "x" + on.height.ToString("0")); if (a == "all") foreach (var x in at) o.AppendLine("  " + x.N + " " + x.R.x.ToString("0") + "," + x.R.y.ToString("0") + " " + x.R.width.ToString("0") + "x" + x.R.height.ToString("0")); break;
                    }
                case "words":  // letters on a page that lie over each other, or end outside a card that cuts them: words PlayerReport
                    {
                        var pg = Look.Up(UiFind.Main().rootVisualElement, a == "" ? "PlayerReport" : a); if (pg == null) { o.AppendLine("no page"); break; } var at = new System.Collections.Generic.List<(string N, Rect R)>(); var on = pg.worldBound; var l = UQueryExtensions.Query<TextElement>(pg, (string)null, (string)null).ToList(); int cut = 0;
                        for (int i = 0; i < l.Count; i++)
                        {
                            var t = l[i]; string w = Finder.Plain(t.text ?? "").Trim(); if (w == "" || t.hierarchy.childCount > 0) continue; var r = t.contentRect; var m = t.MeasureTextSize(t.text, r.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined); if (!(r.width > 0) || !(m.x > 0)) continue;
                            float x = t.resolvedStyle.unityTextAlign.ToString().EndsWith("Right") ? r.xMax - m.x : t.resolvedStyle.unityTextAlign.ToString().EndsWith("Center") ? r.x + (r.width - m.x) / 2 : r.x, y = t.resolvedStyle.unityTextAlign.ToString().StartsWith("Upper") ? r.y : r.y + (r.height - m.y) / 2;
                            var p0 = t.LocalToWorld(new Vector2(x, y)); var p1 = t.LocalToWorld(new Vector2(x + m.x, y + m.y)); var q = Rect.MinMaxRect(p0.x, p0.y, p1.x, p1.y); bool ok = true; float all = q.height;
                            for (var u = (VisualElement)t; u != null && ok; u = u.hierarchy.parent) { if (u.resolvedStyle.display == DisplayStyle.None || u.resolvedStyle.visibility == Visibility.Hidden || u.resolvedStyle.opacity < 0.05f) ok = false; if (u.ShouldClip()) { var z = u.worldBound; q = Rect.MinMaxRect(Mathf.Max(q.xMin, z.xMin), Mathf.Max(q.yMin, z.yMin), Mathf.Min(q.xMax, z.xMax), Mathf.Min(q.yMax, z.yMax)); } if (u.Pointer == pg.Pointer) break; }
                            if (!ok || !(q.width > 3f) || !(q.height > 3f)) continue; if (q.height < all * 0.7f) { cut++; if (cut < 9) o.AppendLine("CUT " + w + " " + (q.height / all).ToString("0.0")); } at.Add((w.Length > 22 ? w.Substring(0, 22) : w, q));
                        }
                        int bad = 0; for (int i = 0; i < at.Count; i++) for (int j = i + 1; j < at.Count; j++) { var r = at[i].R; var q = at[j].R; float w = Mathf.Min(r.xMax, q.xMax) - Mathf.Max(r.xMin, q.xMin), h = Mathf.Min(r.yMax, q.yMax) - Mathf.Max(r.yMin, q.yMin); if (w > 2f && h > 0.35f * Mathf.Min(r.height, q.height)) { bad++; if (bad < 13) o.AppendLine("OVER " + at[i].N + " / " + at[j].N + " " + w.ToString("0") + "x" + h.ToString("0") + " at " + r.x.ToString("0") + "," + r.y.ToString("0")); } }
                        o.AppendLine("texts " + at.Count + " over " + bad + " cut " + cut); break;
                    }
                case "retile":  // puts another tile in the place of this one, as the arrow in its corner does: retile PlayerForm 3 (without a number: what there is)
                    { var q = a.Split(' '); var sd = UiFind.Main().rootVisualElement.Q(q[0], (string)null)?.Q("swap-tile-dropdown", (string)null)?.TryCast<SIDropdown>(); if (sd == null) { o.AppendLine("no arrow"); break; } o.AppendLine(sd.ChoicesCount + " choices, now " + sd.SelectedIndex + " " + sd.worldBound.ToString()); if (q.Length > 1) sd.OnSelectionChangedInternal(int.Parse(q[1])); break; }
                case "inline":
                    {
                        // The sizes the game has written into an element itself, for it, what holds it and what stands beside it.
                        string L(StyleLength l) => l.keyword != StyleKeyword.Undefined ? l.keyword.ToString() : l.value.value.ToString("0.#") + (l.value.unit == LengthUnit.Percent ? "%" : "px");
                        void Say(string head, VisualElement e) { var s = e.style; var r = e.layout; o.AppendLine(head + e.name + " layout " + r.x.ToString("0") + "," + r.y.ToString("0") + " " + r.width.ToString("0") + "x" + r.height.ToString("0") + " | top " + L(s.top) + " bottom " + L(s.bottom) + " height " + L(s.height) + " width " + L(s.width) + " min " + L(s.minHeight) + " max " + L(s.maxHeight) + " | left " + L(s.left) + " right " + L(s.right) + " min " + L(s.minWidth) + " max " + L(s.maxWidth) + " | in use: left " + e.resolvedStyle.left.ToString("0") + " right " + e.resolvedStyle.right.ToString("0") + " width " + e.resolvedStyle.width.ToString("0") + " min " + e.resolvedStyle.minWidth.value.ToString("0") + " max " + e.resolvedStyle.maxWidth.value.ToString("0") + " grow " + e.resolvedStyle.flexGrow + " | position " + s.position.keyword + "/" + s.position.value); }
                        var ie = UiFind.Main().rootVisualElement.Q(a, (string)null); if (ie == null) { o.AppendLine("none"); break; }
                        for (var u = ie.hierarchy.parent; u != null; u = u.hierarchy.parent) Say("above ", u);
                        var ip = ie.hierarchy.parent; for (int i = 0; i < ip.hierarchy.childCount; i++) Say("beside ", ip.hierarchy[i]); break;
                    }
                case "dump":
                    var de = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument").rootVisualElement; if (a != "") de = de.Q(a, (string)null);
                    Commands.Dump(de, 0, a == "" ? 2 : 100, o); break;
                case "new": Tabs.New(); break;
                case "popout": Tabs.PopOut(); break;
                case "enable": Core.Enabled.Value = a == "1"; if (a != "1") Windows.CloseAll(); break;
                case "winclose": Windows.Close(Windows.All[0]); break;
                case "click": case "newtab": case "newwin":
                    SIButton hit = null;
                    foreach (var d in UiFind.Docs()) UiFind.Walk(d.rootVisualElement, (e, _) => { if (hit != null) return; var b = e.TryCast<SIButton>(); if (b != null && (b.name == a || UiFind.Text(b) == a)) hit = b; });
                    if (hit == null) { o.AppendLine("not found"); break; }
                    if (c == "newtab") Tabs.Arm(3f, false);
                    if (c == "newwin") Tabs.ArmWindow(3f);
                    hit.SimulateButtonClick(false); o.AppendLine("pressed"); break;
                case "tree":
                    int max = a == "" ? 6 : int.Parse(a);
                    foreach (var d in UiFind.Docs()) { o.AppendLine("## " + d.gameObject.name); UiFind.Walk(d.rootVisualElement, (e, k) => o.AppendLine(new string(' ', k * 2) + e.GetIl2CppType().Name + " #" + e.name + " " + e.worldBound.ToString()), 0, max); }
                    break;
                case "rules":  // all selectors with this word, and what they set
                    foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<StyleSheet>()))
                    {
                        var ss = x.Cast<StyleSheet>(); if (ss.rules == null || ss.colors == null) continue;
                        foreach (var r in ss.rules) { string sel = ""; try { foreach (var cx in r.complexSelectors) { foreach (var q in cx.selectors) { foreach (var pt in q.parts) sel += "." + pt.value; sel += " "; } sel += ", "; } } catch { } if (!sel.Contains(a)) continue; o.Append(ss.name + " | " + sel + "|"); foreach (var pr in r.properties) { o.Append(" " + pr.name + "="); foreach (var h in pr.values) o.Append(h.valueType == StyleValueType.Color ? "#" + ColorUtility.ToHtmlStringRGBA(ss.colors[h.valueIndex]) : h.valueType == StyleValueType.Variable ? ss.strings[h.valueIndex] : h.valueType.ToString()); } o.AppendLine(); }
                    }
                    break;
                case "sheets":  // the game's style sheets as they are now, for FM27Resource/build.py (turn the skin off first: skin 0)
                {
                    var t = new System.Text.StringBuilder(); int count = 0;
                    foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<StyleSheet>()))
                    {
                        var ss = x.Cast<StyleSheet>(); if (ss.rules == null || ss.name == "inlineStyle" || ss.name == "FMWindows") continue; t.Append("S\t" + ss.name + "\t" + ss.GetInstanceID() + "\n"); count++;
                        foreach (var r in ss.rules)
                        {
                            string sel = ""; try { foreach (var cx in r.complexSelectors) { if (sel != "") sel += ", "; foreach (var q in cx.selectors) { if (q.previousRelationship == StyleSelectorRelationship.Child) sel += " > "; else if (q.previousRelationship == StyleSelectorRelationship.Descendent) sel += " "; foreach (var pt in q.parts) sel += pt.type == StyleSelectorType.Class ? "." + pt.value : pt.type == StyleSelectorType.ID ? "#" + pt.value : pt.type == StyleSelectorType.PseudoClass || pt.type == StyleSelectorType.RecursivePseudoClass ? ":" + pt.value : pt.type == StyleSelectorType.Wildcard ? "*" : pt.value; } } } catch { }
                            t.Append("R\t" + sel + "\n");
                            foreach (var pr in r.properties)
                            {
                                t.Append("P\t" + pr.name); foreach (var h in pr.values) { t.Append("\t" + h.valueType + "|"); try { t.Append(h.valueType == StyleValueType.Color ? "#" + ColorUtility.ToHtmlStringRGBA(ss.colors[h.valueIndex]) : h.valueType == StyleValueType.AssetReference ? (ss.assets[h.valueIndex] == null ? "null" : ss.assets[h.valueIndex].name) : h.valueType == StyleValueType.Dimension ? ss.dimensions[h.valueIndex].ToString() : h.valueType == StyleValueType.Float ? ss.floats[h.valueIndex].ToString(System.Globalization.CultureInfo.InvariantCulture) : h.valueType == StyleValueType.Keyword ? ((StyleValueKeyword)h.valueIndex).ToString() : h.valueType == StyleValueType.Function ? ((StyleValueFunction)h.valueIndex).ToString() : h.valueType == StyleValueType.CommaSeparator ? "," : ss.strings[h.valueIndex]); } catch { t.Append("?"); } } t.Append("\n");
                            }
                        }
                    }
                    File.WriteAllText(Path.Combine(Dir, "sheets.txt"), t.ToString()); o.AppendLine(count + " sheets");
                    foreach (var d in UiFind.Docs()) { for (var e = d.rootVisualElement; e != null; e = e.hierarchy.parent) { if (e.styleSheets.count == 0) continue; o.Append(d.gameObject.name + " #" + e.name + ":"); for (int i = 0; i < e.styleSheets.count; i++) o.Append(" " + e.styleSheets[i].name); o.AppendLine(); } }
                    break;
                }
                case "attached":  // the style sheets of the main document, from its root outwards
                    for (VisualElement u = UiFind.Main().rootVisualElement; u != null; u = u.hierarchy.parent) for (int i = 0; i < u.styleSheets.count; i++) o.AppendLine(u.name + " " + i + " " + u.styleSheets[i].name + " rules=" + u.styleSheets[i].rules.Length); break;
                case "cssdump":
                    foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<StyleSheet>()))
                    {
                        var ss = x.Cast<StyleSheet>(); var rules = ss.rules; var cols = ss.colors; if (rules == null || cols == null) continue;
                        o.AppendLine("## " + ss.name + " rules=" + rules.Length + " colors=" + cols.Length);
                        foreach (var r in rules)
                        {
                            string sel = ""; try { var cs = r.complexSelectors; if (cs != null && cs.Length > 0) sel = cs[0].ToString() + (cs.Length > 1 ? " +" + (cs.Length - 1) : ""); } catch { }
                            foreach (var pr in r.properties) foreach (var h in pr.values)
                            {
                                if (h.valueType == StyleValueType.Color) o.AppendLine("C " + pr.name + " = #" + ColorUtility.ToHtmlStringRGBA(cols[h.valueIndex]) + " @" + h.valueIndex + " | " + sel);
                            }
                        }
                    }
                    break;
                case "keys":
                    foreach (var x in Resources.FindObjectsOfTypeAll(Il2CppType.Of<InputActionAsset>()))
                    {
                        var asset = x.Cast<InputActionAsset>();
                        foreach (var map in asset.actionMaps) foreach (var b in map.bindings) if (b.effectivePath != null && b.effectivePath.Contains("Keyboard")) o.AppendLine(map.name + "/" + b.action + " " + b.name + " " + b.effectivePath);
                    }
                    break;
                default: return false;
            }
            return true;
        }
    }
}
