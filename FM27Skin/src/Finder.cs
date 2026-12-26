using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Players, clubs and staff for the start menu's search. The words go to the game's own search (game.Search.Name, as its search box does), and what it finds is
    // read back; nothing else changes. A found name is a link of the game: following it opens the page the way the game does.
    public static class Finder
    {
        public class Found { public string Name, Kind, Raw, Image, Type; }
        class Line { public SI.Core.TypedValue It; public readonly Dictionary<string, string> Said = new Dictionary<string, string>(); public readonly List<(Bindings.Key K, object F)> Asked = new List<(Bindings.Key, object)>(); public string More; public string this[string p] => Said.TryGetValue(p, out var v) ? v : null; }
        const string Name = "Name", Kind = "SearchRecordTypeShort", Id = "RowData.UniqueId", Sex = "RowData.Gender", Born = "RowData.Regenerated";
        const int Most = 8;
        static VisualElement owner; static Bindings.Key word, list, done; static Bindings.ValueChangedCallback onWord, onList, onDone; static readonly List<Line> lines = new List<Line>();
        static string want = "", sent = ""; static float sendAt, readAt, sentAt; static bool finished, fresh; static int turn; static SI.Core.TypedValue got;
        static SIText link; static float linkAt, linkEnd; static string linkText;
        public static readonly List<Found> Now = new List<Found>(); public static int Version; public static bool Busy => want != "" && (want != sent || readAt > 0 || lines.Count > 0 || !finished);
        static readonly Regex code = new Regex(@"<[^>]*>|[\p{Cc}\p{Co}\p{Cf}\uFFFD][A-Za-z0-9+/=_-]{16,}(?=[\p{Cc}\p{Co}\p{Cf}\uFFFD])|[\p{Cc}\p{Co}\p{Cf}\uFFFD]");
        public static string Plain(string s) => s == null ? "" : code.Replace(s, "").Trim();
        static BindingSubsystem Net => SI.Core.GameSubsystems.Get<BindingSubsystem>();

        public static void Ask(VisualElement at, string q)
        {
            if (q.Length < 2) q = ""; if (q == want) return; want = q; sendAt = Time.realtimeSinceStartup + 0.25f; Lines(); if (sent != "" && !q.StartsWith(sent) && Now.Count > 0) { Now.Clear(); Version++; } if (q == "") { if (Now.Count > 0) { Now.Clear(); Version++; } return; } if (owner == null || owner.panel == null || owner.Pointer != at.Pointer) { Close(); owner = at; want = q; }
        }
        public static void Close() { turn++; Lines(); Cut(list, onList); Cut(done, onDone); Cut(word, onWord); list = done = word = default; owner = null; want = sent = ""; got = null; echo = null; fresh = false; readAt = 0; if (Now.Count > 0) { Now.Clear(); Version++; } }
        static void Put(Bindings.Key k) { if (k.IsValid()) try { if (Net.Exists(ref k)) Net.Remove(ref k); } catch { } }
        static void Lines() { foreach (var l in lines) foreach (var a in l.Asked) Put(a.K); lines.Clear(); }

        // Every screen knows the game as "game". The bar on top stays when the page changes, so it is asked first.
        static bool Knows(VisualElement e)
        {
            try { var k = BindingUtils.GetViewKey(e); if (!k.IsValid() || !Net.Exists(ref k)) return false; for (var q = Net.GetNode(ref k)?.TryCast<Bindings.Node>(); q != null; q = q.Parent) for (var c = q.FirstChild; c != null; c = c.NextSibling) if (c.Name == "game" && c.Value != null && !c.Value.IsNull) return true; } catch { }
            return false;
        }
        static VisualElement Place()
        {
            VisualElement hit = null; int left = 3000; void Look(VisualElement e) { if (hit == null && left-- > 0 && Knows(e)) hit = e; }
            Ui.Each(Desk.Named("OverviewTitleBar"), Look, 0, 30); if (hit == null) Ui.Each(UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument")?.rootVisualElement, Look, 0, 40); return hit;
        }
        static Bindings.Key Live(VisualElement at, string path, Bindings.ValueChangedCallback f) { var p = BindingPath.Create(path); return BindingUtils.BindWithinScopeIfValid(at, ref p, at, f); }
        static void Cut(Bindings.Key k, Bindings.ValueChangedCallback f) { if (k.IsValid() && f != null) try { BindingUtils.UnbindIfValid(ref k, f); } catch { } }
        static Bindings.ValueChangedCallback Call(Action<SI.Core.TypedValue> a) { int t = turn; return DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, v) => { if (t == turn) try { a(v); } catch { } })); }

        public static void Tick()
        {
            float now = Time.realtimeSinceStartup; Follow(now); if (owner == null) return; if (owner.panel == null) { Close(); return; }
            if (want != sent && want != "" && now > sendAt)
            {
                if (!word.IsValid())
                {
                    var at = Place(); if (at == null) { Core.L.LogInfo("finder: no game yet"); sendAt = now + 1f; return; } place = at.name;
                    heard = false; boundAt = now; onWord = Call(v => { heard = true; echo = v == null || v.IsNull ? "" : v.AsString(); }); onDone = Call(v => { bool f = v != null && !v.IsNull && v.AsString() == "True"; if (f && !finished) fresh = true; finished = f; }); onList = Call(v => { got = v; fresh = true; calls++; });
                    word = Live(at, "game.Search.Name", onWord); done = Live(at, "game.Search.SearchIsFinished", onDone); list = Live(at, "game.Search.Results", onList); if (!word.IsValid()) { Core.L.LogInfo("finder: the search cannot be reached"); sendAt = now + 5f; return; } sendAt = now + 0.02f; return;
                }
                if (!heard && now < boundAt + 1.5f) return;  // words written before the game has answered once are lost
                tries = 0; sent = want; sentAt = now; if (echo == want && got != null) fresh = true; else finished = fresh = false;  // the same word again: the game has nothing new to say var k = word; Net.Set(ref k, SI.Core.TypedValue.Create(want), Bindings.SetFlags.Default); return;
            }
            if (sent == "" || want != sent) return;
            if (echo != sent && tries < 6 && now > sentAt + 0.15f * (tries + 1) * (tries + 1)) { tries++; var k = word; Net.Set(ref k, SI.Core.TypedValue.Create(sent), Bindings.SetFlags.Default); }
            if (fresh && now > sentAt + 0.1f) { fresh = false; readAt = now + 0.05f; }
            if (readAt > 0 && now > readAt) { readAt = 0; Read(); sentLines = now; return; }
            if (lines.Count == 0) return; bool all = true;
            foreach (var l in lines)
            {
                if (l.More == null && l[Kind] != null) { l.More = Club(l[Kind]) ? "RowData.DisplayNation.Name" : Person(l[Kind]) ? "RowData.Club.Name" : ""; if (l.More != "") Want(l, l.More); if (Person(l[Kind])) Want(l, Born); }
                if (l[Name] == null || l[Kind] == null || l[Id] == null || l[Sex] == null || (l.More != "" && l[l.More] == null) || (Person(l[Kind]) && l[Born] == null)) all = false;
            }
            if (!all && now < sentLines + 0.8f) return;
            Now.Clear();
            foreach (var l in lines)
            {
                string n = Plain(l[Name]), kind = Plain(l[Kind]), more = l.More == null || l.More == "" ? "" : Plain(l[l.More]); if (n == "") continue; bool club = Club(kind), person = Person(kind); string sex = l[Sex] ?? "";
                if (club && sex != "") kind = sex == "True" ? "여성팀" : "남성팀"; else if (kind == "남성" || kind == "여성") kind = (kind == "여성" ? "여자" : "남자") + " 대표팀"; else if (person && sex == "True") kind = "여자 " + kind; if (more != "" && more != "-") kind = more + " · " + kind;
                string id = double.TryParse(l[Id], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f) && f > 0 ? ((long)f).ToString() : null; Now.Add(new Found { Name = n, Kind = kind, Raw = l[Name], Type = Plain(l[Kind]), Image = id == null ? null : club ? "club_" + id : person ? Newgen.Picture((long)f, Newgen.Yes(l[Born])) : null });
            }
            Lines(); Version++;
        }
        public static bool Club(string kind) => kind == "구단"; public static bool Person(string kind) => kind == "선수" || kind == "스탭" || kind == "스태프" || kind == "감독";
        static void Want(Line l, string path) { var f = Call(v => l.Said[path] = v == null || v.IsNull ? "" : v.AsString() ?? ""); l.Asked.Add((BindingUtils.Request(Net, l.It, path, owner, f), f)); }
        static float sentLines; static int calls; static string echo, place; static bool heard; static float boundAt; static int tries;
        static void Read()
        {
            Lines(); var l = got == null || got.IsNull ? null : got.Get()?.TryCast<Il2CppSystem.Collections.Generic.List<SI.Core.TypedValue>>(); if (l == null || l.Count == 0) { if (Now.Count > 0) { Now.Clear(); } Version++; return; }
            for (int i = 0; i < l.Count && i < Most; i++)
            {
                var it = l[i]; if (it == null || it.IsNull) continue; var x = new Line { It = it }; lines.Add(x); foreach (string p in new[] { Name, Kind, Id, Sex }) Want(x, p);
            }
        }

        // The link is followed in a text of the game's own kind that nobody sees. The game looks up the page around the link while it opens a person, and gives up
        // altogether when there is none, so the text sits inside the page that is open, and nothing is followed from a place the game does not know.
        static Action onFail;
        public static void Open(string raw, Action fail) { Unlink(); linkText = raw; onFail = fail; linkAt = Time.realtimeSinceStartup + 0.05f; }
        static void Unlink() { if (link != null) link.RemoveFromHierarchy(); link = null; linkText = null; }
        static bool Placed(VisualElement e) { try { var k = BindingUtils.GetViewKey(e); return k.IsValid() && Net.Exists(ref k) && Net.GetNode(ref k) != null; } catch { return false; } }
        static VisualElement Page()
        {
            var top = Desk.Named("OverviewTitleBar"); VisualElement hit = null; var doc = UiFind.Docs().Find(x => x.gameObject.name == "MainUIDocument")?.rootVisualElement;
            void In(VisualElement e, int d) { if (hit != null || d > 60 || (top != null && e.Pointer == top.Pointer)) return; var t = e.TryCast<SIText>(); if (t != null && t.EnableEmbeddedLinks && t.EmbeddedLinkCount > 0 && UiFind.Visible(t) && t.hierarchy.parent != null && Placed(t)) { hit = t.hierarchy.parent; return; } for (int i = 0; i < e.hierarchy.childCount; i++) In(e.hierarchy[i], d + 1); }
            if (doc != null) In(doc, 0); return hit;
        }
        static void Fail(string why) { Core.L.LogWarning("finder: " + why); var f = onFail; Unlink(); f?.Invoke(); }
        static void Follow(float now)
        {
            if (linkText != null && now > linkAt)
            {
                string raw = linkText; linkText = null; var at = Page(); if (at == null) { Fail("no page to open the link from"); return; }
                link = new SIText { name = "FMWindowsLink", pickingMode = PickingMode.Ignore }; var s = link.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.width = 300; s.height = 20; s.opacity = 0; link.EnableEmbeddedLinks = true; at.hierarchy.Add(link); link.SetText(raw); linkAt = now + 0.1f; linkEnd = now + 2f; return;
            }
            if (link == null || now < linkAt) return; if (linkEnd < 0) { Unlink(); return; } if (now > linkEnd || link.panel == null) { Fail("the link did not open"); return; }
            if (link.EmbeddedLinkCount > 0) { if (!Placed(link)) { Fail("the link has no page"); return; } Core.L.LogInfo("finder: open from " + link.hierarchy.parent.name); link.InvokeLink(0); linkEnd = -1; linkAt = now + 5f; }
        }
        static readonly Dictionary<string, string> told = new Dictionary<string, string>(); static readonly List<object> held = new List<object>();
        public static string Try(string paths)
        {
            if (paths == "") { string w = ""; foreach (var k in told) w += k.Key + " -> " + k.Value + "\n"; return w; }
            told.Clear(); held.Clear(); var l = got?.Get()?.TryCast<Il2CppSystem.Collections.Generic.List<SI.Core.TypedValue>>(); if (l == null) return "no list\n";
            for (int i = 0; i < 2 && i < l.Count; i++) foreach (string p in paths.Split(',')) { string id = i + " " + p; told[id] = "no answer"; var f = Call(v => told[id] = v == null || v.IsNull ? "null" : v.DataType?.Name + " " + Plain(v.AsString())); held.Add(f); BindingUtils.Request(Net, l[i], p, owner, f); } return "";
        }
        public static string Dump() { string w = "want=" + want + " sent=" + sent + " finished=" + finished + " key=" + word.IsValid() + " lines=" + lines.Count + " at=" + place + " echo=" + echo + " heard=" + heard + " tries=" + tries + " calls=" + calls + " list=" + (got == null || got.IsNull ? "none" : got.DataType?.Name + " " + (got.Get()?.TryCast<Il2CppSystem.Collections.Generic.List<SI.Core.TypedValue>>()?.Count)) + "\n"; foreach (var f in Now) w += "* " + f.Kind + " | " + f.Name + " | " + f.Image + " | " + (f.Raw.Length > 60 ? f.Raw.Substring(0, 60) : f.Raw) + "\n"; return w; }
    }
}
