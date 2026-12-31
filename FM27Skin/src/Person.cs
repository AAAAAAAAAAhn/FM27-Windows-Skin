using System;
using System.Collections.Generic;
using SI.Bindable;
using SI.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // A photo of somebody the game knows, with the name below as one of its own links: pressing it opens the page of that person as everywhere else.
    // Whoever makes one asks for the person (From) and calls Tick a few times a second until it says it is done.
    public sealed class Person
    {
        public readonly VisualElement Frame, Stand; public readonly SIImage Photo; public readonly SIText Name; Asking.Q id, made, name; long shown = -1; bool born, turned; public SIImage Other; float since; public string Says { get; private set; } = ""; public long Id => shown;
        public Person(float size, float letters, float round = 10f)
        {
            Frame = new VisualElement { name = "FMWindowsPerson", pickingMode = PickingMode.Ignore }; var s = Frame.style; s.width = size; s.height = size; s.flexShrink = 0; s.overflow = Overflow.Hidden; Ui.Radius(Frame, round); s.backgroundColor = Theme.C(new Color(0.50f, 0.72f, 1f, 0.10f));
            Stand = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(Stand); Stand.style.backgroundImage = new StyleBackground(Ui.Raw("person.png")); Stand.style.unityBackgroundImageTintColor = Theme.Light ? new Color(0.45f, 0.52f, 0.62f) : new Color(0.32f, 0.36f, 0.42f); Stand.style.opacity = 0; Frame.Add(Stand);
            Photo = new SIImage { pickingMode = PickingMode.Ignore }; Fill(Photo); Photo.scaleMode = ScaleMode.ScaleToFit; Photo.style.opacity = 0; Frame.Add(Photo);
            Name = Written(letters);
        }
        // A text of the game's own kind: what it is given may hold links.
        public static SIText Written(float letters)
        {
            var t = new SIText { EnableEmbeddedLinks = true }; var s = t.style; s.fontSize = letters; s.color = Theme.C(Color.white); s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 0; s.marginLeft = s.marginRight = s.marginTop = s.marginBottom = 0; s.whiteSpace = WhiteSpace.NoWrap; s.textOverflow = TextOverflow.Ellipsis; s.overflow = Overflow.Hidden; Css.Apply(t, true); return t;
        }
        static void Fill(VisualElement e) { var s = e.style; s.position = Position.Absolute; s.left = 0; s.top = 0; s.right = 0; s.bottom = 0; }
        public void From(VisualElement at, TypedValue src, string path = "")
        {
            Free(); born = turned = false; if (src == null) return; string p = path == "" ? "" : path + "."; id = Asking.Ask(at, src, p + "UniqueId"); made = Asking.Ask(at, src, p + "Regenerated"); name = Asking.Ask(at, src, p + "Name"); since = Time.realtimeSinceStartup;
        }
        // True when there is nothing more to wait for.
        public bool Tick()
        {
            float now = Time.realtimeSinceStartup; if (name != null && name.Come) { string raw = name.Text ?? ""; if (Finder.Plain(raw) != Says) { Says = Finder.Plain(raw); Name.SetText(raw); } Asking.Drop(name); name = null; }
            if (id != null && id.Come && (made.Come || now - since > 1.5f) && Photo.layout.width > 1f)
            {
                long n = float.IsNaN(id.N) || !double.TryParse(id.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double f) ? -1 : (long)f;
                if (n != shown) { shown = n; try { Photo.ClearImage(); } catch { } if (n > 0) Photo.SetImage(Newgen.Picture(n, born = Newgen.Yes(made.Text)), null); } Asking.Drop(id); Asking.Drop(made); id = made = null; since = now;
            }
            // A manager who is somebody at this computer has a picture of his own kind; the page has it already.
            if (born && !turned && now - since > 0.8f && !Asking.Drawn(Photo)) { turned = true; if (Other != null && Other.image != null && Other.image.width > 8) Photo.image = Other.image; else if (Other == null && shown > 0) Photo.SetImage(Newgen.Picture(shown, false), null); }
            bool has = shown > 0 && Asking.Drawn(Photo); float a = has ? 1f : 0f, b = has || now - since < 0.6f ? 0f : 1f; if (Photo.style.opacity.value != a) Photo.style.opacity = a; if (Stand.style.opacity.value != b) Stand.style.opacity = b;
            return id == null && name == null && (has || now - since > 3f);
        }
        public void Clear() { Free(); shown = -1; Says = ""; try { Photo.ClearImage(); Name.SetText(""); } catch { } }
        public void Free() { Asking.Drop(id); Asking.Drop(made); Asking.Drop(name); id = made = name = null; }
    }
}
