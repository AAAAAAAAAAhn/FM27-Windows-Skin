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
            Core.HasSkin = true; Ui.Sources.Add(typeof(SkinPlugin).Assembly); Shell.Now = new Desktop(); Theme.Changed += Desk.Repaint; Theme.Changed += Home.Repaint; Theme.Changed += Settings.Repaint; Picker.Host = Settings.Colours; Picker.Free = Settings.Free; Commands.More = DebugCommands.Run;
            if (Core.Debug.Value) try { new Harmony(Guid + ".hear").Patch(AccessTools.Method(typeof(SI.Bindable.SIImage), "SetImage", new[] { typeof(string), typeof(Il2CppSystem.Object) }), prefix: new HarmonyMethod(typeof(Faces), nameof(Faces.Hear))); } catch (Exception e) { Log.LogWarning(e); }
            try { OwnPhoto.Hook(new Harmony(Guid + ".photos")); } catch (Exception e) { Log.LogWarning("own photos: " + e.Message); } AddComponent<SkinRunner>(); Log.LogInfo("FM Windows " + Core.Version + " loaded");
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
        public override bool Shown => Desk.Shown; public override bool IsDock => Desk.IsDock; public override float Height => Home.Shown ? Home.BarH : Desk.Height; public override float Top => Desk.EdgeTop; public override float Left => Desk.EdgeLeft; public override float Right => Desk.EdgeRight; public override float NavLeft => Desk.NavLeft; public override float NavRight => Desk.NavRight; public override VisualElement Strip => Desk.Strip;
        public override bool MenuOpen => Desk.MenuOpen; public override bool Typing => Search.Active;
        public override void Check(bool turned) { if (turned) Fit.Tick(Core.DeskEnabled.Value); else Fit.Check(Core.DeskEnabled.Value); }
        public override void Cleared() => Desk.ForgetPerson(); public override void ToggleMenu() => Desk.ToggleStart(); public override void Escape() => Desk.Escape();
        public override bool Pointer(Vector2 at, bool down, bool up, bool rightUp, bool middleUp, bool ctrl, bool shift) { if (Desk.Pointer(at, down, up, rightUp, middleUp, ctrl, shift)) return true; if (rightUp && OwnPhoto.Right(at)) return true; Settings.Pointer(at, down, up); SquadBoard.Pointer(at, down, up); if (FinalSheet.Pointer(at, down, up)) return true; LiveMan.Pointer(at, down, up); return false; }

        // Each part runs by itself: one that fails is named once in the log and does not stop the others.
        static readonly System.Collections.Generic.HashSet<string> failed = new System.Collections.Generic.HashSet<string>(); static long t;
        // What only pages of the career have is not looked for while the match alone is on the screen.
        static readonly System.Collections.Generic.HashSet<string> pagesOnly = new System.Collections.Generic.HashSet<string> { "Versus", "Staff", "ClubPage", "Contract", "Moves", "Injury", "Flow", "Squad", "Pyramid", "Lines", "Scouted", "Today", "Portal", "Wide", "Inbox", "Money", "Columns", "Boards" };
        static void Part(string name, Action act) { if (Live.Alone && pagesOnly.Contains(name)) return; try { act(); } catch (Exception e) { if (failed.Add(name)) Core.L.LogWarning(name + ": " + e); } t = Cost.Lap(name, t); }
        public override void Tick(VisualElement root, bool inGame)
        {
            t = Cost.Start; bool menu = root != null && Look.Up(root, "MainMenu") != null, on = Core.DeskEnabled.Value, career = Tabs.Mgr != null && root != null && !menu && on, both = Core.Enabled.Value && on, pages = career && !Aside.Based && Aside.Settled;  // pages: what the resource skin does by itself when it is chosen
            if (inGame || menu) Splash.Ready(); Home.Tick(root, inGame); t = Cost.Lap("Home", t); Desk.Tick(root, inGame); t = Cost.Lap("Desk", t); Part("Settings", Settings.Tick);
            Part("Attr", () => Attr.Tick(root, pages)); Part("Numbers", () => Numbers.Tick(root, (pages || career && Aside.Based) && Core.ShowNumbers.Value, Aside.Based)); Part("Gauges", () => Gauges.Tick(root, career)); Part("Faces", () => Faces.Tick(root, pages)); Part("Player", () => Player.Tick(root, pages)); Part("Tiles", () => Tiles.Tick(root, career && Aside.Based)); Part("Wide", () => Wide.Tick(root, career && Aside.Based)); Part("Versus", () => Versus.Tick(root, career && Core.Has("Compare"))); Part("Staff", () => Staff.Tick(root, career && Core.Has("Staff"))); Part("ClubPage", () => ClubPage.Tick(root, career && Core.Has("ClubFaces"), career && Core.Has("ClubCups"))); Part("Contract", () => Contract.Tick(root, career)); Part("Moves", () => Moves.Tick(root, career)); Part("Ident", () => Ident.Tick(root, career)); Part("Injury", () => Injury.Tick(root, career)); Part("Roster", () => { if (career) Roster.Tick(); }); Part("Flow", () => Flow.Tick(root, career && Core.Has("Flow"))); Part("Squad", () => SquadBoard.Tick(career && Core.Has("Squad"))); Part("Pyramid", () => Pyramid.Tick(root, career && Core.Has("Pyramid"))); Part("Lines", () => Lines.Tick(root, career && Core.Has("Ends"), career && Core.Has("New"))); Part("Scouted", () => Scouted.Tick(root, career && Core.Has("Scouted"))); Part("Rest", () => Rest.Tick(root, on && Core.Has("Rest"))); Part("OwnPhoto", () => OwnPhoto.Tick(on && Core.Has("OwnPhoto"))); Part("Live", () => Live.Tick(root)); Part("GoalFace", () => GoalFace.Tick(root, on && Core.Has("GoalFace"))); Part("Shootout", () => Shootout.Tick(root, on && Core.Has("Pens"))); Part("LiveMan", () => LiveMan.Tick(root, on && Core.Has("LiveMan"))); Part("Sheet", () => FinalSheet.Tick(root, on && Core.Has("Sheet"))); Part("Today", () => Today.Tick(root, career && Core.Has("Today"), career && Core.Has("Opponent"))); Part("Portal", () => Portal.Tick(root, pages)); Part("Inbox", () => Inbox.Tick(root, pages)); Part("Money", () => Money.Tick(root, pages)); Part("Listed", () => Listed.Tick(root, pages)); Part("Columns", () => Columns.Tick(root, career)); Part("Menu", () => Menu.Tick(root, pages));
            Part("Tags", () => Tags.Tick(root, career)); Part("Veil", () => Menu.Clear(on)); Part("Cards", () => Cards.Tick(root, on)); Part("Boards", () => Boards.Tick(root, career)); Part("TeamNews", () => TeamNews.Tick(root, both)); Part("Rivals", () => Rivals.Tick(Look.Up(root, "TeamNewsPanel"), both)); Part("MatchDay", () => MatchDay.Tick(root, both)); Part("Quiet", () => Quiet.Tick(root, on && Core.QuietMatch.Value));
        }
    }
}
