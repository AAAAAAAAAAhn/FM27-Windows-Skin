using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The large photo of a player gets a ground from the skin. A picture that brings its own background must not have it: its corners are rounded
    // in the file, and the ground would show in them as a black edge. Which kind it is, is read once from a small copy of the picture.
    public static class Photos
    {
        const string Frame = "thumbnails-alt-person-picture-player-report", Whole = "fmw-whole";
        static readonly Dictionary<IntPtr, bool> seen = new Dictionary<IntPtr, bool>(); static float next;
        public static void Tick(bool on)
        {
            if (!Look.Turn(ref next, 0.2f)) return; var root = Ui.Root; if (root == null || root.panel == null) return;
            var l = UQueryExtensions.Query(root, (string)null, Frame).ToList(); if (l.Count > 0) Names(root, on);
            for (int i = 0; i < l.Count; i++)
            {
                Tile(l[i], on && !Placed(l[i])); var p = l[i].Q("PersonImage", (string)null)?.TryCast<Image>(); if (p == null) continue; Texture t = p.image; if (t == null || t.width < 9) { if (on) continue; t = null; }
                bool whole = on && t != null && Fills(t); if (whole == l[i].ClassListContains(Whole)) continue; if (whole) l[i].AddToClassList(Whole); else l[i].RemoveFromClassList(Whole);
            }
        }
        // In the preview the frame is higher than wide, which no picture is. Cut-outs and photos get the same square: in the middle of the height and as
        // far from the left edge as from the upper one.
        // Not on the player screen: FM27Skin gives the photo its place there. While that screen opens the frame can be high for a moment, and the margins
        // from then stayed and pushed the photo to the right.
        static bool Placed(VisualElement e) { for (; e != null; e = e.hierarchy.parent) if (e.ClassListContains("fmw-player")) return true; return false; }
        const string Square = "fmw-square";
        static void Tile(VisualElement frame, bool on)
        {
            var s = frame.style; bool square = frame.ClassListContains(Square); float w = frame.layout.width, h = frame.layout.height;
            if (!on) { if (square) { frame.RemoveFromClassList(Square); s.height = StyleKeyword.Null; s.alignSelf = StyleKeyword.Null; s.marginLeft = s.marginTop = s.marginBottom = StyleKeyword.Null; } return; }
            if (square || !(w > 20f) || !(h > w * 1.05f)) return; frame.AddToClassList(Square); s.height = w; s.alignSelf = Align.Center; s.marginLeft = s.marginTop = s.marginBottom = (h - w) / 2f;
        }
        // Name, shirt number and "(ID: ...)" stand in one line, all at its upper edge although the last is written smaller.
        static void Names(VisualElement root, bool on)
        {
            var l = UQueryExtensions.Query(root, (string)null, "data_display-player-report-header-squad-number-type-standard").ToList();
            for (int i = 0; i < l.Count; i++)
            {
                Plain(l[i], on); int up = 0; var p = l[i].hierarchy.parent; while (p != null && up < 8 && !p.ClassListContains("flex-no-shrink-class")) { p = p.hierarchy.parent; up++; } var row = p == null || up == 8 ? null : p.hierarchy.parent; if (row == null) continue;
                if (on) row.style.alignItems = Align.Center; else if (row.style.alignItems.keyword == StyleKeyword.Undefined) row.style.alignItems = StyleKeyword.Null;
            }
        }
        // In the small profile the number has no plate. The game gives it the colours of the kit in the element itself, where the sheet does not reach.
        static void Plain(VisualElement plate, bool on)
        {
            if (!on || plate.ClassListContains("fmw-plain") && plate.resolvedStyle.backgroundColor.a < 0.01f) return; var p = plate; while (p != null && p.name != "PlayerReportHeaderTooltip") p = p.hierarchy.parent; if (p == null) return; var t = plate.Q("text", (string)null); if (t == null) return;
            plate.style.backgroundColor = Color.clear; Ui.Each(plate, e => { e.style.backgroundColor = Color.clear; }); t.style.color = Theme.C(Color.white); t.style.unityTextOutlineWidth = 0f; plate.AddToClassList("fmw-plain");
        }
        // Beside the head: a cut-out is empty there, a photo is not.
        static bool Fills(Texture t)
        {
            if (seen.TryGetValue(t.Pointer, out bool w)) return w; if (seen.Count > 2000) seen.Clear();
            const int n = 16; var rt = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32); var was = RenderTexture.active; var copy = new Texture2D(n, n, TextureFormat.RGBA32, false);
            try
            {
                Graphics.Blit(t, rt); RenderTexture.active = rt; copy.ReadPixels(new Rect(0, 0, n, n), 0, 0); copy.Apply(); int full = 0;
                for (int y = 8; y < 13; y++) { if (copy.GetPixel(1, y).a > 0.6f) full++; if (copy.GetPixel(n - 2, y).a > 0.6f) full++; } w = full >= 8;
            }
            catch { w = false; }
            finally { RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.Destroy(copy); }
            // Repeated, the lowest line of a cut-out showed as a thin line above the head.
            try { t.wrapMode = TextureWrapMode.Clamp; } catch { }
            seen[t.Pointer] = w; return w;
        }
    }
}
