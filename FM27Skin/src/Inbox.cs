using System;
using System.Collections.Generic;
using SI.Bindable;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // Messages: who sent the open message stands above the list with a large picture, and the message itself starts higher.
    public static class Inbox
    {
        const float Pic = 168f, Room = 22f; const string Mark = "fmw-inbox";
        static VisualElement page, box, frame, stand, side; static SIImage photo; static Label name, role, title, time; static string look, shown; static float next, since; static long id = -1; static VisualElement sender; static readonly List<Asking.Q> asked = new List<Asking.Q>(); static bool waiting; static string job = ""; static int tries;

        public static void Tick(VisualElement root, bool on)
        {
            float now = Time.realtimeSinceStartup; if (now < next) return; next = now + 0.1f; var p = on ? Look.Up(root, "PortalMessagesTool") : null;
            if (page != null && (p == null || p.Pointer != page.Pointer || page.panel == null)) Undo(); if (p == null || p.panel == null) return;
            if (box == null || box.panel == null || look != Theme.Seal) { Undo(); var head = p.Q("MessagesList", (string)null)?.Q("Heading", (string)null) ?? p.Q("MessagesListSmall", (string)null)?.Q("Content", (string)null); if (head == null || head.hierarchy.parent == null) return; page = p; Make(head.hierarchy.parent); page.AddToClassList(Mark); }
            // On a narrow or low screen the picture leaves the names and the list their room.
            float broad = box.layout.width, tall = page.layout.height, size = broad > 50f && tall > 50f ? Mathf.Round(Mathf.Clamp(Mathf.Min(broad * 0.37f, tall * 0.2f), 96f, Pic)) : Pic; if (Mathf.Abs(frame.style.width.value.value - size) > 1.5f) { frame.style.width = size; frame.style.height = size; box.style.height = size + Room; }
            // While the pages turn there are two messages; the one in place counts.
            if (sender == null || sender.panel == null || !Here(sender)) { sender = null; var l = UQueryExtensions.Query(p, "SenderArea", (string)null).ToList(); for (int i = 0; i < l.Count; i++) if (Here(l[i])) sender = l[i]; }
            var see = sender != null ? DisplayStyle.Flex : DisplayStyle.None; if (box.style.display.keyword != StyleKeyword.Undefined || box.style.display.value != see) box.style.display = see; if (sender == null) { shown = null; return; }
            string from = Text(sender, "SenderName"), what = Text(sender, "MessageTitle"), key = from + "|" + what;
            if (key != shown) { shown = key; name.text = from == "" ? "메시지" : from; title.text = what; time.text = Clock(sender); role.text = job = ""; id = -1; tries = 0; waiting = true; since = now; Asking.Drop(asked); }
            // The person comes a moment after the text of the message.
            if (waiting && asked.Count == 0) { var at = sender.Q("SenderName", (string)null) ?? sender; var who = Asking.Source(at, "NPC") ?? Asking.Source(at, "Person"); if (who != null) { foreach (string w in new[] { "UniqueId", "JobString" }) asked.Add(Asking.Ask(at, who, w)); since = now; } else if (now - since > 2f) waiting = false; }
            else if (waiting && asked[0].Text == null && now - since > 0.8f && tries < 3) { tries++; Asking.Drop(asked); }
            else if (waiting && (asked[0].Text != null && asked[1].Text != null || now - since > 1.2f)) { waiting = false; id = double.TryParse(asked[0].Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f) ? (long)f : -1; job = Finder.Plain(asked[1].Text); role.text = job; Asking.Drop(asked); }
            role.style.display = role.text == "" ? DisplayStyle.None : DisplayStyle.Flex;
            // The game makes the pictures of its own people itself, in the size of the place they stand in. So its picture in the head of the message is
            // kept large there, unseen, and shown here. That holds for the badge of a club or a newspaper as well.
            var own = Own(); if (own != null) since = now; bool gone = own == null && now - since > 0.6f;
            if (own != null) { if (photo.image == null || photo.image.Pointer != own.Pointer) photo.image = own; } else if (gone || key != from + "|" + what) photo.image = null;
            photo.style.opacity = own != null ? 1f : 0f; stand.style.opacity = gone ? 1f : 0f;
        }
        static Texture Own()
        {
            var l = UQueryExtensions.Query(sender, "PersonPicture", (string)null).ToList(); Texture best = null; for (int i = 0; i < l.Count; i++) { var q = UQueryExtensions.Query<Image>(l[i], (string)null, (string)null).ToList(); for (int j = 0; j < q.Count; j++) { var p = q[j]; if (p.image == null || p.image.width < 9 || !(p.layout.width > 10f) || !Seen(p)) continue; if (best == null || p.image.width > best.width) best = p.image; } } return best;
        }
        static bool Seen(VisualElement e) { for (var u = e; u != null && u.Pointer != sender.Pointer; u = u.hierarchy.parent) if (u.resolvedStyle.display == DisplayStyle.None) return false; return true; }
        public static string Dump() => "sender=" + (sender != null) + " id " + id + " waiting " + waiting + " tries " + tries + " job " + job + " picture " + (photo != null && Asking.Drawn(photo)) + " " + (photo?.image == null ? 0 : photo.image.width) + "\n";
        static bool Here(VisualElement e) { var b = e.worldBound; var a = page.worldBound; return e.resolvedStyle.display != DisplayStyle.None && b.width > 50f && b.xMin >= a.xMin - 2f && b.xMax <= a.xMax + 2f && b.yMin >= a.yMin - 2f && b.yMax <= a.yMax + 2f; }
        static string Text(VisualElement at, string n) { var t = at.Q(n, (string)null)?.TryCast<TextElement>(); return t == null ? "" : Finder.Plain(t.text); }
        static string Clock(VisualElement at) { var t = at.Q((string)null, "messages-header-time-stamp")?.TryCast<TextElement>(); return t == null ? "" : Finder.Plain(t.text); }

        static void Make(VisualElement list)
        {
            look = Theme.Seal; shown = null; id = -1; waiting = false; var grey = Theme.C(new Color(0.66f, 0.74f, 0.86f, 1f));
            box = new VisualElement { name = "FMWindowsSender", pickingMode = PickingMode.Ignore }; var s = box.style; s.height = Pic + Room; s.flexShrink = 0; s.flexDirection = FlexDirection.Row; s.alignItems = Align.Center; s.paddingLeft = 12; s.paddingRight = 14; s.backgroundColor = new Color(0.30f, 0.60f, 1f, 0.10f); s.borderBottomWidth = 1; s.borderBottomColor = new Color(0.45f, 0.65f, 1f, 0.35f); s.borderTopLeftRadius = s.borderTopRightRadius = 11;
            frame = new VisualElement { pickingMode = PickingMode.Ignore }; frame.style.width = Pic; frame.style.height = Pic; frame.style.flexShrink = 0; frame.style.marginRight = 20; box.Add(frame);
            stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(stand); stand.style.backgroundImage = new StyleBackground(Ui.Raw("person.png")); stand.style.unityBackgroundImageTintColor = new Color(0.07f, 0.07f, 0.08f, 1f); stand.style.opacity = 0; frame.Add(stand);
            photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(photo); photo.scaleMode = ScaleMode.ScaleToFit; photo.style.opacity = 0; frame.Add(photo);
            side = new VisualElement { pickingMode = PickingMode.Ignore }; side.style.flexGrow = 1; side.style.flexBasis = 0; side.style.justifyContent = Justify.Center; box.Add(side);
            name = Line(18, true); role = Line(13, false); role.style.color = grey; role.style.marginTop = 3; var rule = new VisualElement { pickingMode = PickingMode.Ignore }; rule.style.height = 1; rule.style.marginTop = 9; rule.style.marginBottom = 8; rule.style.backgroundColor = new Color(0.45f, 0.65f, 1f, 0.35f); side.Add(rule);
            title = Line(14, false); title.style.whiteSpace = WhiteSpace.Normal; title.style.maxHeight = 40; title.style.overflow = Overflow.Hidden; time = Line(12, false); time.style.color = grey; time.style.marginTop = 5; list.hierarchy.Insert(0, box);
        }
        static Label Line(float size, bool bold) { var t = Ui.Text("", size); var s = t.style; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0; s.unityTextAlign = TextAnchor.UpperLeft; side.Add(t); Css.Apply(t, bold); return t; }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }
        static void Undo() { Asking.Drop(asked); try { if (page != null) page.RemoveFromClassList(Mark); if (box != null) box.RemoveFromHierarchy(); } catch { } page = box = sender = null; shown = null; }
    }
}
