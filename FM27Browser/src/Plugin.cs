using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using FM.UI;
using UnityEngine;

namespace FM27Browser
{
    [BepInPlugin(Guid, "FM Browser Plugin", Version)]
    public class Plugin : BasePlugin
    {
        public const string Guid = "local.fm27.browser";
        public const string Version = "2.7.0";
        public static ManualLogSource L;
        public static ConfigEntry<bool> Enabled, Background, Debug, SideBar, ShowNumbers, Updates;
        public static ConfigEntry<string> SideKey, StartKey, Pins, ToggleKey, DeskKey, DeskStyle, KnownMarks, ThemeMode, AccentHex, Wallpaper, SkipVersion;
        public static ConfigEntry<bool> DeskEnabled, UseFont, ShowSplash;

        public override void Load()
        {
            L = Log;
            Enabled = Config.Bind("General", "Enabled", true, "브라우저 기능 켜기/끄기 (게임 안에서는 ToggleKey)");
            ToggleKey = Config.Bind("General", "ToggleKey", "Ctrl+Shift+B", "브라우저 기능 온오프 단축키");
            Background = Config.Bind("Tabs", "CtrlClickInBackground", false, "true: Ctrl+클릭한 새 탭을 뒤에서 열기 / false: 새 탭으로 바로 이동");
            SideBar = Config.Bind("NoSkin", "KeepSideBar", true, "데스크톱 스킨을 끄고 쓸 때, 최대화한 창이 다른 스킨의 사이드바를 가리지 않게 하기 (false: 사이드바까지 덮어 화면 폭 전체로 최대화)");
            SideKey = Config.Bind("NoSkin", "SideBarKey", "Ctrl+Shift+E", "사이드바 표시 온오프 단축키 (데스크톱 스킨이 꺼져 있을 때만)");
            DeskEnabled = Config.Bind("Desktop", "Enabled", true, "데스크톱 스킨(작업 표시줄, 테마, 배경) 켜기/끄기");
            DeskKey = Config.Bind("Desktop", "ToggleKey", "Ctrl+Shift+D", "데스크톱 스킨 온오프 단축키");
            KnownMarks = Config.Bind("Desktop", "KnownBookmarks", "", "북마크 이름 기억 (자동 저장, 고칠 필요 없음)");
            StartKey = Config.Bind("Desktop", "StartKey", "Ctrl+Shift+A", "시작 메뉴 여닫기 단축키");
            Pins = Config.Bind("Desktop", "Pinned", "", "작업 표시줄/Dock에 고정한 앱과 순서 (게임 안에서 끌거나 오른쪽 클릭으로 바꿈, 비우면 처음 배치)");
            DeskStyle = Config.Bind("Desktop", "Style", "Taskbar", "Taskbar: 윈도우식 작업 표시줄 / Dock: 맥식 Dock");
            ThemeMode = Config.Bind("Desktop", "Theme", "Light", "Blue: 블루 테마 (원본) / Light: 라이트 테마 (밝은 하늘색) / Dark: 다크 테마 (검정·짙은 회색)");
            AccentHex = Config.Bind("Desktop", "Accent", "#1E8BFF", "강조 색 (#RRGGBB)");
            Wallpaper = Config.Bind("Desktop", "Wallpaper", "", "비우면 기본 배경, 그림 파일 경로를 쓰면 그 그림, Game 이면 게임 배경 그대로");
            ShowNumbers = Config.Bind("Desktop", "Numbers", true, "선수 목록의 컨디션, 경기 감각, 사기 아이콘을 숫자로 표시 (끄면 게임 아이콘)"); UseFont = Config.Bind("Desktop", "Pretendard", true, "Pretendard 글꼴 사용 (끄면 게임 글꼴)");
            ShowSplash = Config.Bind("Desktop", "Splash", true, "게임을 켤 때 FM Windows 로고 화면 보이기");
            Updates = Config.Bind("Update", "Check", true, "새 버전이 나오면 게임 안에서 알리기 (GitHub에서 버전만 확인하며, 누르기 전에는 내려받지 않습니다)");
            SkipVersion = Config.Bind("Update", "Skip", "", "건너뛴 버전 (자동 저장, 비우면 다시 알림)");
            Debug = Config.Bind("Debug", "CommandFile", false, "개발용: BepInEx\\FM27Browser\\cmd.txt 의 명령을 실행");
            try { new Harmony(Guid).Patch(AccessTools.Method(typeof(PanelHistoryManager), "Clear", Type.EmptyTypes), postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterClear))); }
            catch (Exception e) { L.LogWarning("Clear patch: " + e.Message); }
            try { if (Debug.Value) try { new Harmony(Guid + ".hear").Patch(HarmonyLib.AccessTools.Method(typeof(SI.Bindable.SIImage), "SetImage", new[] { typeof(string), typeof(Il2CppSystem.Object) }), prefix: new HarmonyLib.HarmonyMethod(typeof(Faces), nameof(Faces.Hear))); } catch (System.Exception e) { L.LogWarning(e); } Theme.Hook(new Harmony(Guid + ".theme")); } catch (Exception e) { L.LogWarning("text patch: " + e.Message); }
            AddComponent<Runner>();
            L.LogInfo("FM Browser Plugin " + Version + " loaded (" + ToggleKey.Value + ")");
        }

        public static void AfterClear() { try { Tabs.Reset("game cleared history"); Desk.ForgetPerson(); } catch (Exception e) { L.LogWarning(e); } }
    }

    public class Runner : MonoBehaviour
    {
        public Runner(IntPtr p) : base(p) { }
        int errors; bool splashOff;
        public void OnGUI() { if (splashOff) return; try { Splash.Draw(); } catch (Exception e) { splashOff = true; Plugin.L.LogWarning("splash: " + e); } }
        public void Update()
        {
            if (errors > 20) return;
            try { Theme.Tick(Plugin.DeskEnabled.Value); Tabs.Tick(); Bar.Tick(); Toast.Tick(Bar.Root); Updater.Tick(Bar.Root); Windows.Tick(); Input.Tick(); if (Plugin.Debug.Value) DebugCommands.Tick(); }
            catch (Exception e) { errors++; Plugin.L.LogError(e); if (errors > 20) Plugin.L.LogError("오류가 반복되어 멈춥니다"); }
        }
    }
}
