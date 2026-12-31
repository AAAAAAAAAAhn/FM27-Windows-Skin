using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The list of offers in the transfer activity tells players who come from players who go only by a small sign. Here each card says it in a word, with a stripe in the same colour,
    // and the sum the offers would take from the transfer budget (red) or bring to it (green) has a colour as well. The sum of the wages has no sign of its own in the game, so it stays.
    public static class Moves
    {
        class Card { public VisualElement Box; public Label Word; public string Shown; }
        static readonly Dictionary<IntPtr, Card> cards = new Dictionary<IntPtr, Card>(); static VisualElement sum; static float next;

        public static void Tick(VisualElement root, bool on)
        {
            if (!Look.Turn(ref next, 0.2f)) return; var page = on ? Look.Up(root, "TransferActivityListSeparatedBlock") : null; if (page == null || page.panel == null) { if (cards.Count > 0 || sum != null) Clear(); return; }
            List<IntPtr> gone = null; foreach (var k in cards) if (k.Value.Box.panel == null) (gone ??= new List<IntPtr>()).Add(k.Key); if (gone != null) foreach (var k in gone) { Undo(cards[k]); cards.Remove(k); }
            Mark(page, "game-concepts-transfer-in_small", true); Mark(page, "game-concepts-transfer-out_small", false);
            var v = page.Q("transfer-value-text", (string)null); var t = v?.TryCast<TextElement>(); if (t == null) return; string w = t.text ?? ""; sum = v;
            bool any = false, less = w.StartsWith("-"); foreach (char c in w) any |= c >= '1' && c <= '9'; v.style.color = any ? Shade(!less) : StyleKeyword.Null;
        }
        static void Mark(VisualElement page, string sign, bool comes)
        {
            var l = UQueryExtensions.Query(page, (string)null, sign).ToList();
            for (int i = 0; i < l.Count; i++)
            {
                var b = l[i]; for (int n = 0; n < 12 && b != null && !b.ClassListContains("unity-radio-button"); n++) b = b.hierarchy.parent; if (b == null) continue;
                if (!cards.TryGetValue(b.Pointer, out var c))
                {
                    var t = Ui.Text("", 12); t.name = "FMWindowsMove"; t.pickingMode = PickingMode.Ignore; var s = t.style; s.position = Position.Absolute; s.right = 10; s.top = 8; s.width = 40; s.height = 21; s.unityTextAlign = TextAnchor.MiddleCenter; s.color = Color.white;
                    s.borderTopLeftRadius = 4; s.borderTopRightRadius = 4; s.borderBottomLeftRadius = 4; s.borderBottomRightRadius = 4; b.hierarchy.Add(t); cards[b.Pointer] = c = new Card { Box = b, Word = t };
                }
                string look = comes + Theme.Seal + Core.UseFont.Value + Core.FontChoice.Value; if (look == c.Shown) continue; c.Shown = look; var ground = comes ? new Color(0.10f, 0.50f, 0.29f) : new Color(0.72f, 0.17f, 0.19f);
                Ui.ApplyFont(c.Word); c.Word.text = comes ? "영입" : "방출"; c.Word.style.backgroundColor = ground; b.style.borderLeftWidth = 4; b.style.borderLeftColor = ground;
            }
        }
        static Color Shade(bool good) => Theme.Light ? good ? new Color(0.07f, 0.42f, 0.24f) : new Color(0.72f, 0.12f, 0.15f) : good ? new Color(0.37f, 0.86f, 0.56f) : new Color(1f, 0.48f, 0.48f);
        static void Undo(Card c) { try { c.Word.RemoveFromHierarchy(); c.Box.style.borderLeftWidth = StyleKeyword.Null; c.Box.style.borderLeftColor = StyleKeyword.Null; } catch { } }
        static void Clear() { foreach (var c in cards.Values) Undo(c); cards.Clear(); try { if (sum != null) sum.style.color = StyleKeyword.Null; } catch { } sum = null; }
    }
}
