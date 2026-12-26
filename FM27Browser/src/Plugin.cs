using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using FM.UI;
using UnityEngine;

namespace FM27Browser
{
    // Tabs and windows, nothing else. Settings, colours and pictures come from the theme plugin; a skin adds itself through Shell.
    [BepInPlugin(Guid, "FM Browser Plugin", Core.Version)]
    [BepInDependency("local.fm27.theme")]
    public class Plugin : BasePlugin
    {
        public const string Guid = "local.fm27.browser";
        public override void Load()
        {
            Core.HasBrowser = true; Theme.Changed += Bar.Dirty; KeyGuard.Wanted = () => Bar.Shown || Shell.Now.Shown;
            Features.Changed += (name, on) => { if (name == Features.Tabs && !on) Windows.CloseAll(); if (name == Features.Side) Room.Again(); };
            try { new Harmony(Guid).Patch(AccessTools.Method(typeof(PanelHistoryManager), "Clear", Type.EmptyTypes), postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterClear))); }
            catch (Exception e) { Core.L.LogWarning("Clear patch: " + e.Message); }
            AddComponent<Runner>(); Log.LogInfo("FM Browser Plugin " + Core.Version + " loaded (" + Core.ToggleKey.Value + ")");
        }
        public static void AfterClear() { try { Tabs.Reset("game cleared history"); Shell.Now.Cleared(); } catch (Exception e) { Core.L.LogWarning(e); } }
    }

    public class Runner : MonoBehaviour
    {
        public Runner(IntPtr p) : base(p) { }
        int errors;
        public void Update()
        {
            if (errors > 20) return;
            try { long t = Cost.Start, all = t; Core.Step(); t = Cost.Lap("Theme (all)", t); Tabs.Tick(); t = Cost.Lap("Tabs", t); Bar.Tick(); t = Cost.Lap("Bar (all)", t); Windows.Tick(); t = Cost.Lap("Windows", t); Input.Tick(); Cost.Lap("Input", t); Cost.Lap("ALL", all); }
            catch (Exception e) { errors++; Core.L.LogError(e); if (errors > 20) Core.L.LogError("오류가 반복되어 멈춥니다"); }
        }
    }
}
