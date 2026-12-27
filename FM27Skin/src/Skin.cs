using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // FM Windows: the taskbar and the start menu, and everything that changes the game's own screens.
    [BepInPlugin(Guid, "FM Windows", Core.Version)]
    [BepInDependency("local.fm27.theme")]
    [BepInDependency("local.fm27.browser")]
    public class SkinPlugin : BasePlugin
    {
        public const string Guid = "local.fm27.skin";
        public override void Load()
        {
            Core.HasSkin = true; Ui.Sources.Add(typeof(SkinPlugin).Assembly); Shell.Now = new Desktop(); Theme.Changed += Desk.Repaint; Theme.Changed += Home.Repaint; Picker.Host = Desk.Colours; Commands.More = DebugCommands.Run;
            if (Core.Debug.Value) foreach (var n in new[] { "RegisterSkins", "ApplySelectedSkin" }) try { new Harmony(Guid + ".skins").Patch(AccessTools.Method(typeof(FM.Lattice.LatticeSubsystem), n), postfix: new HarmonyMethod(typeof(DebugCommands), nameof(DebugCommands.Seen))); } catch (Exception e) { Core.L.LogWarning("skins: " + e.Message); }
            if (Core.Debug.Value) try { new Harmony(Guid + ".hear").Patch(AccessTools.Method(typeof(SI.Bindable.SIImage), "SetImage", new[] { typeof(string), typeof(Il2CppSystem.Object) }), prefix: new HarmonyMethod(typeof(Faces), nameof(Faces.Hear))); } catch (Exception e) { Log.LogWarning(e); }
            AddComponent<SkinRunner>(); Log.LogInfo("FM Windows " + Core.Version + " loaded");
        }
    }
    public class SkinRunner : MonoBehaviour
    {
        public SkinRunner(IntPtr p) : base(p) { }
        public void OnGUI() { try { if (Splash.Done) enabled = false; else Splash.Draw(); } catch (Exception e) { enabled = false; Core.L.LogWarning("splash: " + e); } }
    }

    // Called by the browser plugin.
    class Desktop : Shell
    {
        public override bool Shown => Desk.Shown; public override bool IsDock => Desk.IsDock; public override float Height => Desk.Height; public override float NavLeft => Desk.NavLeft; public override float NavRight => Desk.NavRight; public override VisualElement Strip => Desk.Strip;
        public override bool MenuOpen => Desk.MenuOpen; public override bool Typing => Search.Active;
        public override void Check(bool turned) { if (turned) Fit.Tick(Core.DeskEnabled.Value); else Fit.Check(Core.DeskEnabled.Value); }
        public override void Cleared() => Desk.ForgetPerson(); public override void ToggleMenu() => Desk.ToggleStart(); public override void Escape() => Desk.Escape();
        public override bool Pointer(Vector2 at, bool down, bool up, bool rightUp, bool middleUp, bool ctrl, bool shift) => Desk.Pointer(at, down, up, rightUp, middleUp, ctrl, shift);

        // Each part runs by itself: one that fails is named once in the log and does not stop the others.
        static readonly System.Collections.Generic.HashSet<string> failed = new System.Collections.Generic.HashSet<string>(); static long t;
        static void Part(string name, Action act) { try { act(); } catch (Exception e) { if (failed.Add(name)) Core.L.LogWarning(name + ": " + e); } t = Cost.Lap(name, t); }
        public override void Tick(VisualElement root, bool inGame)
        {
            t = Cost.Start; bool menu = root != null && Look.Up(root, "MainMenu") != null, on = Core.DeskEnabled.Value, career = Tabs.Mgr != null && root != null && !menu && on, both = Core.Enabled.Value && on;
            if (inGame || menu) Splash.Ready(); Home.Tick(root, inGame); t = Cost.Lap("Home", t); Desk.Tick(root, inGame); t = Cost.Lap("Desk", t);
            Part("Attr", () => Attr.Tick(root, career)); Part("Numbers", () => Numbers.Tick(root, career && Core.ShowNumbers.Value)); Part("Faces", () => Faces.Tick(root, career)); Part("Player", () => Player.Tick(root, career)); Part("Contract", () => Contract.Tick(root, career)); Part("Portal", () => Portal.Tick(root, career)); Part("Inbox", () => Inbox.Tick(root, career)); Part("Listed", () => Listed.Tick(root, career)); Part("Columns", () => Columns.Tick(root, career)); Part("Menu", () => Menu.Tick(root, career));
            Part("Tags", () => Tags.Tick(root, career)); Part("Veil", () => Menu.Clear(on)); Part("Cards", () => Cards.Tick(root, on)); Part("Boards", () => Boards.Tick(root, career)); Part("TeamNews", () => TeamNews.Tick(root, both)); Part("Rivals", () => Rivals.Tick(Look.Up(root, "TeamNewsPanel"), both)); Part("MatchDay", () => MatchDay.Tick(root, both));
        }
    }
}
