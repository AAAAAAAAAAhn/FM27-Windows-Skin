using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // What a skin may add around the browser. Without the skin plugin these answers stand: no taskbar, no start menu.
    public class Shell
    {
        public static Shell Now = new Shell();
        public virtual bool Shown => false;          // the taskbar or dock is on the screen, the tabs lie in the title bar
        public virtual bool IsDock => false;         // windows get round buttons on the left
        public virtual float Height => 0f;           // room for the bar at the bottom
        public virtual float Top => 0f; public virtual float Left => 0f; public virtual float Right => 0f;  // ... or at another edge: at the top the whole game moves down, at a side the bar begins below the title
        public virtual float NavLeft => 0f; public virtual float NavRight => 1000f;  // room for the tabs in the title bar
        public virtual VisualElement Strip => null;  // the bar itself, which lies above the windows
        public virtual bool MenuOpen => false; public virtual bool Typing => false;
        public virtual void Check(bool turned) { }   // a few times a second: does the drawing area still fit?
        public virtual void Tick(VisualElement root, bool inGame) { }
        public virtual void Cleared() { }            // the game threw its history of screens away
        public virtual void ToggleMenu() { } public virtual void Escape() { }
        public virtual bool Pointer(Vector2 at, bool down, bool up, bool rightUp, bool middleUp, bool ctrl, bool shift) => false;
    }
}
