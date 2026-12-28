using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Digits = FM27Browser.Numbers;

namespace FM27Browser
{
    // Two signs of the lists in the look of the skin: the status of a player (a quiet tag with a bright edge) and the grade a scout gives (a tinted tile).
    // Shape and lines stand in skin.css. The colours are set here: the game paints a loan and the interest of other clubs alike, so those are told
    // apart by what the tag says, and the grades take the same steps from good to bad as the figures for condition.
    public static class Tags
    {
        class Tag { public VisualElement Box; public TextElement Word; public string Look, Said; public bool Grade, Wide, Bound; public int Tries; public List<TextElement> Names; public string Of; public float Again; public SI.Bindable.Bindings.Key Key; public SI.Bindable.Bindings.ValueChangedCallback Call; }
        static readonly Dictionary<IntPtr, Tag> tags = new Dictionary<IntPtr, Tag>(); static float next, scan;
        static readonly Color Orange = new Color(0.94f, 0.48f, 0.12f, 1f), Fuchsia = new Color(0.93f, 0.32f, 1f, 1f), Ink = new Color(0.10f, 0.13f, 0.24f, 1f), Amber = new Color(1f, 0.60f, 0.24f, 1f), Yellow = new Color(0.98f, 0.88f, 0.30f, 1f), Aqua = new Color(0.36f, 0.86f, 0.90f, 1f), Slate = new Color(0.70f, 0.76f, 0.85f, 1f), Clay = new Color(0.82f, 0.62f, 0.55f, 1f), Lime = new Color(0.68f, 0.88f, 0.34f, 1f), Red = new Color(1f, 0.42f, 0.42f, 1f), Violet = new Color(0.72f, 0.58f, 1f, 1f), Green = new Color(0.27f, 0.85f, 0.62f, 1f), Pink = new Color(0.98f, 0.56f, 0.78f, 1f);
        static readonly Dictionary<string, Color> words = new Dictionary<string, Color> { ["임대"] = Violet, ["정착"] = Green, ["언어"] = Pink, ["불만"] = Yellow, ["이적"] = Lime, ["휴식"] = Aqua, ["체력"] = Fuchsia, ["경고"] = Yellow, ["퇴장"] = Red };
        // Pink made dark for the light theme came out next to the red of an injury.
        static readonly Color Orchid = new Color(0.74f, 0.18f, 0.74f, 1f);
        // Back from an injury and short of stamina: a colour no other status has, apart from the light theme, where the orchid above is close to it.
        // The game knows two kinds of injury: with one the player can still be picked (shouldnt-play, a quiet amber tag), with the other not (cannot-play, a tag filled with red). Red is for those who cannot play; who is only not registered or not allowed (cannot-play-low) has a tone of its own.

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.15f; if (!on || root == null || root.panel == null) { if (tags.Count > 0) Clear(); return; }
            if (Look.Turn(ref scan, 0.6f)) Scan(root);
            foreach (var t in tags.Values) if (t.Box.panel != null) Show(t);
        }
        static void Scan(VisualElement root)
        {
            List<IntPtr> gone = null; foreach (var k in tags) if (k.Value.Box.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Unname(tags[k]); Bare(tags[k]); tags.Remove(k); }
            foreach (string c in new[] { "player-status", "player-status-preview" }) { var l = UQueryExtensions.Query(root, (string)null, c).ToList(); for (int i = 0; i < l.Count; i++) if (!tags.ContainsKey(l[i].Pointer)) tags[l[i].Pointer] = new Tag { Box = l[i], Word = l[i].Q((string)null, "item-text")?.TryCast<TextElement>() }; }
            var g = UQueryExtensions.Query(root, "circle", (string)null).ToList();
            for (int i = 0; i < g.Count; i++) { if (tags.ContainsKey(g[i].Pointer)) continue; bool mine = false; var l = g[i].GetClassesForIteration(); for (int k = 0; k < l.Count && !mine; k++) mine = l[k].StartsWith("scaling-icon-grades-circle-outline"); if (!mine) continue; TextElement word = null; var up = g[i].hierarchy.parent; for (int k = 0; up != null && k < up.hierarchy.childCount && word == null; k++) word = up.hierarchy[k].TryCast<TextElement>(); tags[g[i].Pointer] = new Tag { Box = g[i], Word = word, Grade = true }; }
        }
        static void Show(Tag t)
        {
            bool sliver = !t.Grade && t.Word == null; if (sliver) Follow(t); if (sliver && !t.Bound && t.Tries < 12) Name(t); string kind = Kind(t), word = (sliver ? t.Said : t.Word?.text) ?? "";
            bool wait = sliver && t.Said == null && t.Tries < 12; if (wait && t.Bound) t.Tries++; string look = kind + "/" + word + "/" + wait + Theme.Seal; if (look == t.Look) return; t.Look = look; Color tone;
            if (t.Grade)
            {
                char g = kind.Length > 0 && kind[kind.Length - 2] == '-' ? kind[kind.Length - 1] : ' '; int step = g == 'a' ? 5 : g == 'b' ? 4 : g == 'c' ? 3 : g == 'd' ? 2 : g >= 'e' && g <= 'g' ? 1 : 0; if (step == 0) { Bare(t); return; } tone = Digits.Shade(5, step);
            }
            else { if (kind == "" && word == "") { Bare(t); return; } bool low = kind == "cannot-play-low"; tone = Hurt(kind, word) ? Orange : low && words.TryGetValue(word, out var known) ? known : low && word == "관심" ? Digits.Shade(5, 5) : low && word != "부상" ? Clay : kind.StartsWith("cannot") || kind.StartsWith("unavailable") || Off(kind) ? Red : kind == "warning" ? Yellow : words.TryGetValue(word, out var own) ? own : kind.StartsWith("shouldnt") ? Amber : kind == "advisory-high" ? Yellow : word == "관심" || kind == "can-play" ? Digits.Shade(5, 5) : Slate; if (Theme.Light && word == "언어") tone = Orchid; else if (Theme.Light && word == "체력") tone = Ink; else if (Theme.Light) { Theme.Hsl(tone, out float h, out float v, out _); tone = Theme.Rgb(h, Mathf.Min(v, 0.75f), h > 40f && h < 190f ? 0.27f : 0.38f); } }
            var s = t.Box.style; bool out_ = !t.Grade && (Hurt(kind, word) || Off(kind)); s.borderLeftWidth = out_ ? 1f : StyleKeyword.Null; var ground = tone; ground.a = wait ? 0f : sliver ? 1f : out_ ? (Off(kind) ? 0.85f : 1f) : t.Grade ? 0.16f : 0.18f; var line = tone; line.a = t.Grade ? 0.75f : 0.45f;
            s.backgroundColor = ground; if (sliver) { Apart(t.Box, 3f); return; } s.borderTopColor = s.borderRightColor = s.borderBottomColor = line; s.borderLeftColor = t.Grade ? line : tone; if (t.Word != null) { t.Word.style.color = out_ ? Color.white : tone; t.Word.style.translate = out_ ? new StyleTranslate(new Translate(0f, 0f)) : new StyleTranslate(StyleKeyword.Null); }
            // The tag has a set width that holds two letters; with the bright edge a third one was cut.
            bool wide = !t.Grade && word.Length > 2 && word[0] > 0x1100; if (wide == t.Wide) return; t.Wide = wide; if (wide) { s.width = StyleKeyword.Auto; s.maxWidth = StyleKeyword.None; s.paddingLeft = s.paddingRight = 2; t.Word.style.flexShrink = 0f; t.Word.style.minWidth = Mathf.Ceil(t.Word.MeasureTextSize(word, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x) + 2f; } else { s.width = s.maxWidth = s.paddingLeft = s.paddingRight = StyleKeyword.Null; t.Word.style.flexShrink = StyleKeyword.Null; t.Word.style.minWidth = StyleKeyword.Null; }
        }
        // The second and further signs are bars without a word, and their class is the same for most of them. The game knows their word as well; it is bound to the
        // bar, so each has its own colour from the start and follows when the row is used for another player. Until the word is there the bar is not drawn.
        static void Name(Tag t)
        {
            t.Tries++; t.Call = Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<SI.Bindable.Bindings.ValueChangedCallback>(new Action<SI.Bindable.Bindings.Key, SI.Core.TypedValue>((_, v) => { try { t.Said = v == null || v.IsNull ? null : v.AsString(); } catch { t.Said = null; } }));
            try { var path = SI.Bindable.BindingPath.Create("StatusFlag.StatusTitleShort"); t.Key = SI.Bindable.BindingUtils.BindWithinScopeIfValid(t.Box, ref path, t.Box, t.Call); t.Bound = t.Key.IsValid(); } catch { }
        }
        // A row that scrolled out comes back for another player and may keep the word of the one before. So it is asked for again when the names in the row change,
        // and once more a moment later, when the row has settled.
        static void Follow(Tag t)
        {
            float now = Time.realtimeSinceStartup;
            if (t.Names == null) { var u = t.Box; for (int i = 0; i < 16 && u != null && !u.ClassListContains("streamed-table__cell"); i++) u = u.hierarchy.parent; t.Names = u == null ? new List<TextElement>() : Digits.NamesOf(u); }
            string of = Kind(t); foreach (var n in t.Names) of += "|" + n.text; if (of != t.Of) { if (t.Of != null) { Unname(t); t.Tries = 0; t.Again = now + 0.8f; } t.Of = of; }
            else if (t.Again > 0f && now > t.Again) { t.Again = 0f; string said = t.Said; Unname(t); t.Tries = 0; t.Said = said; }
        }
        // Injured: orange, apart from the red of a player sent off or taken off.
        static bool Hurt(string kind, string word) => word == "부상" && kind.StartsWith("cannot");
        // During a match: sent off.
        static bool Off(string kind) => kind == "two-yellows" || kind == "red-card";
        static string Kind(Tag t) { var l = t.Box.GetClassesForIteration(); for (int i = 0; i < l.Count; i++) { string c = l[i]; if (t.Grade ? c.StartsWith("scaling-icon-grades-circle") : c.StartsWith("advisory") || c.EndsWith("-play") || c.Contains("-play-") || c.StartsWith("unavailable") || c == "warning" || Off(c)) return c; } return ""; }
        static void Unname(Tag t) { try { if (t.Bound) { var k = t.Key; SI.Bindable.BindingUtils.UnbindIfValid(ref k, t.Call); } } catch { } t.Bound = false; t.Said = null; }
        // They stood right against the first sign, and each over the end of the one before.
        static void Apart(VisualElement bar, float gap) { var p = bar; for (int k = 0; k < 6 && p.hierarchy.parent != null && p.hierarchy.parent.hierarchy.childCount == 1; k++) p = p.hierarchy.parent; var up = p.hierarchy.parent; int at = up == null ? 0 : up.hierarchy.IndexOf(p); bool Bar(int i) => i >= 0 && i < up.hierarchy.childCount && up.hierarchy[i].resolvedStyle.display != DisplayStyle.None && up.hierarchy[i].Q((string)null, "player-status-preview") != null; if (gap > 0f && up != null) { if (Bar(at - 1)) { gap = 6f; if (!Bar(at - 2)) up.hierarchy[at - 1].style.marginLeft = 1.5f; } else if (Bar(at + 1)) gap = 1.5f; } /* two bars just fit into the cell */ p.style.marginLeft = gap > 0f ? gap : StyleKeyword.Null; }
        static void Bare(Tag t) { try { var s = t.Box.style; if (!t.Grade && t.Word == null) Apart(t.Box, 0f); s.backgroundColor = s.borderTopColor = s.borderRightColor = s.borderBottomColor = s.borderLeftColor = StyleKeyword.Null; s.borderLeftWidth = StyleKeyword.Null; if (t.Wide) { t.Wide = false; s.width = s.maxWidth = s.paddingLeft = s.paddingRight = StyleKeyword.Null; t.Word.style.flexShrink = StyleKeyword.Null; t.Word.style.minWidth = StyleKeyword.Null; } if (t.Word != null) { t.Word.style.color = StyleKeyword.Null; t.Word.style.translate = new StyleTranslate(StyleKeyword.Null); } } catch { } }
        public static string Dump() { string w = ""; foreach (var t in tags.Values) if (!t.Grade) w += (t.Word == null ? "  bar " : "") + (t.Word == null ? t.Said : t.Word.text) + " " + Kind(t) + " " + (t.Word == null ? t.Of : "") + "\n"; return w; }
        static void Clear() { foreach (var t in tags.Values) { Unname(t); Bare(t); } tags.Clear(); }
    }
}
