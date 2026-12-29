using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Team and player instructions as picture cards: the scene fills the top in the colour of its subject, the choice stands large below.
    // Everything else about the cards is in art/skin.css.
    public static class Cards
    {
        class Card { public VisualElement El, Head, Scene, Base; public TextElement Title; public string Was; }
        static readonly List<Card> cards = new List<Card>(); static float next, scan; static IntPtr first; static bool painted;
        static readonly string[] Hosts = { "TacticalPlannerTool", "PlayerInstructionsCard", "MatchTactics", "FullScreenTeamSelection" };
        static readonly Color[] Top = { C(0x2F7FE0), C(0x258A9C), C(0x6A5BD6), C(0x9A4FB0), C(0x54709A) }, Line = { C(0x4B9BFF), C(0x35B7C9), C(0x8E7FF5), C(0xC673DC), C(0x7F9CC8) };
        static Color C(int v) => new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);

        // 0 passing, 1 running and space, 2 tempo and freedom, 3 shots, box and set pieces, 4 defending and goalkeeper
        static int Subject(string t)
        {
            bool Has(params string[] w) { foreach (var x in w) if (t.Contains(x)) return true; return false; }
            if (Has("골킥", "골키퍼", "수비", "압박", "태클", "마크", "라인", "트랩", "차단", "역습 저지")) return 4;
            if (Has("슛", "슈팅", "박스", "세트피스", "크로스")) return 3;
            if (Has("템포", "시간", "창조", "참을성", "자유", "위험")) return 2;
            if (Has("패스", "빌드업", "배급", "홀드")) return 0;
            return 1;
        }

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (!Look.Turn(ref next, 0.25f)) return;
            if (!on || root == null || root.panel == null) { if (painted) { foreach (var c in cards) Clear(c); cards.Clear(); painted = false; first = IntPtr.Zero; } return; }
            var one = root.Q("tile-pending-state", (string)null); if (one == null) { cards.Clear(); first = IntPtr.Zero; return; }
            // The changed screen files bring the colours themselves when the resource skin is chosen.
            if (Aside.Based && one.Q("FMWSubject", (string)null) != null) { foreach (var c in cards) Clear(c); cards.Clear(); painted = false; first = IntPtr.Zero; return; }
            if (one.Pointer != first || now > scan || cards.Exists(c => c.El.panel == null))
            {
                first = one.Pointer; scan = now + 3f; cards.Clear();
                foreach (var h in Hosts) { var host = root.Q(h, (string)null); if (host != null) Find(host, 0); }
            }
            painted = cards.Count > 0;
            foreach (var c in cards)
            {
                string t = c.Title.text ?? ""; if (t == c.Was) continue; c.Was = t; int k = Subject(t);
                c.Head.style.backgroundColor = Top[k]; c.Title.style.color = Color.white; if (c.Scene != null) c.Scene.style.backgroundImage = new StyleBackground(Ui.Tex("c_" + k + ".png"));
                if (c.Base != null) { c.Base.style.borderTopWidth = 3; c.Base.style.borderTopColor = Line[k]; }
            }
        }
        static void Find(VisualElement e, int depth)
        {
            if (depth > 110) return;  // before a match they lie 75 deep
            if (e.name == "tile-pending-state")
            {
                var h = e.Q("title area frame", (string)null); var t = e.Q("title-text", (string)null); var x = t == null ? null : t.TryCast<TextElement>();
                if (h != null && x != null) cards.Add(new Card { El = e, Head = h, Title = x, Scene = e.Q("IconArea", (string)null), Base = e.Q("ControlsArea", (string)null) }); return;
            }
            for (int i = 0; i < e.hierarchy.childCount; i++) Find(e.hierarchy[i], depth + 1);
        }
        static void Clear(Card c)
        {
            try { c.Head.style.backgroundColor = StyleKeyword.Null; c.Title.style.color = StyleKeyword.Null; if (c.Scene != null) c.Scene.style.backgroundImage = StyleKeyword.Null; if (c.Base != null) { c.Base.style.borderTopWidth = StyleKeyword.Null; c.Base.style.borderTopColor = StyleKeyword.Null; } } catch { }
        }
    }
}