using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FM27Browser
{
    // The settings and the log of all three plugins (theme, browser, skin). They share one file, so nobody loses a setting
    // by an update or by leaving one of the plugins out.
    public static class Core
    {
        public const string Version = "2.10.0";
        public static ManualLogSource L; public static ConfigFile File;
        public static ConfigEntry<bool> Enabled, HomeNew, GameChart, Background, Debug, Clean, Told, SideBar, ShowNumbers, ShowClock, ShowDate, Updates, DeskEnabled, UseFont, ShowSplash, QuietMatch, Stood;
        public static ConfigEntry<string> HomePage, SideKey, StartKey, Pins, ToggleKey, DeskKey, DeskStyle, DeskSide, KnownMarks, ThemeMode, AccentHex, Wallpaper, FontChoice, SkipVersion, ColourKey;
        public static ConfigEntry<int> MailPhoto, PlayerPhoto, TextSize, PanelClear;
        public static bool HasBrowser, HasSkin;  // set by those plugins when they load
        public static bool SkinOn => HasSkin && DeskEnabled.Value;
        public static bool InGame { get { var r = Ui.Root; return r != null && Look.Up(r, "OverviewTitleBar") != null; } }

        public static void Load(ManualLogSource log)
        {
            L = log; var c = File = new ConfigFile(System.IO.Path.Combine(Paths.ConfigPath, "local.fm27.browser.cfg"), true);
            Enabled = c.Bind("General", "Enabled", true, "브라우저 기능 켜기/끄기 (게임 안에서는 ToggleKey)");
            ToggleKey = c.Bind("General", "ToggleKey", "Ctrl+Shift+B", "브라우저 기능 온오프 단축키");
            Background = c.Bind("Tabs", "CtrlClickInBackground", false, "true: Ctrl+클릭한 새 탭을 뒤에서 열기 / false: 새 탭으로 바로 이동");
            SideBar = c.Bind("NoSkin", "KeepSideBar", true, "데스크톱 스킨을 끄고 쓸 때, 최대화한 창이 다른 스킨의 사이드바를 가리지 않게 하기 (false: 사이드바까지 덮어 화면 폭 전체로 최대화)");
            SideKey = c.Bind("NoSkin", "SideBarKey", "Ctrl+Shift+E", "사이드바 표시 온오프 단축키 (데스크톱 스킨이 꺼져 있을 때만)");
            DeskEnabled = c.Bind("Desktop", "Enabled", true, "데스크톱 스킨(작업 표시줄, 테마, 배경) 켜기/끄기");
            DeskKey = c.Bind("Desktop", "ToggleKey", "Ctrl+Shift+D", "데스크톱 스킨 온오프 단축키");
            KnownMarks = c.Bind("Desktop", "KnownBookmarks", "", "북마크 이름 기억 (자동 저장, 고칠 필요 없음)");
            StartKey = c.Bind("Desktop", "StartKey", "Ctrl+Shift+A", "시작 메뉴 여닫기 단축키");
            Pins = c.Bind("Desktop", "Pinned", "", "작업 표시줄/Dock에 고정한 앱과 순서 (게임 안에서 끌거나 오른쪽 클릭으로 바꿈, 비우면 처음 배치)");
            DeskStyle = c.Bind("Desktop", "Style", "Taskbar", "Taskbar: 윈도우식 작업 표시줄 / Dock: 맥식 Dock");
            DeskSide = c.Bind("Desktop", "Position", "Bottom", "작업 표시줄/Dock의 자리: Bottom, Top, Left, Right (게임 안에서는 설정 > 작업 표시줄)");
            ThemeMode = c.Bind("Desktop", "Theme", "Light", "Blue: 블루 테마 (원본) / Light: 라이트 테마 (밝은 하늘색) / Dark: 다크 테마 (검정·짙은 회색) / Custom: 내 색상 (아래 [Colours])");
            AccentHex = c.Bind("Desktop", "Accent", "#1E8BFF", "블루·라이트·다크 테마의 강조 색 (#RRGGBB)");
            Wallpaper = c.Bind("Desktop", "Wallpaper", "", "비우면 기본 배경, 그림 파일 경로를 쓰면 그 그림, Game 이면 게임 배경 그대로");
            ShowNumbers = c.Bind("Desktop", "Numbers", true, "선수 목록의 컨디션, 경기 감각, 사기 아이콘을 숫자로 표시 (끄면 게임 아이콘)"); UseFont = c.Bind("Desktop", "Pretendard", true, "스킨 글꼴 사용 (끄면 게임 글꼴)");
            FontChoice = c.Bind("Desktop", "Font", "", "비우면 Pretendard, 아니면 고른 글꼴 (게임 안에서는 설정 > 글꼴)"); MailPhoto = c.Bind("Desktop", "MessagePhoto", 100, "메시지 화면의 보낸 사람 사진 크기, 60~160 (100이 기본, 게임 안에서는 설정 > 화면)"); PlayerPhoto = c.Bind("Desktop", "PlayerPhoto", 100, "선수 화면의 큰 사진 크기, 50~100 (100이 기본이자 카드에 들어가는 가장 큰 크기)"); PanelClear = c.Bind("Desktop", "PanelClear", 0, "패널 투명도, 0~80 (0이 기본, 클수록 배경이 비칩니다. 게임 안에서는 설정 > 배경화면)"); TextSize = c.Bind("Desktop", "TextSize", 100, "글자 크기, 80~130 (100이 기본, 게임 환경 설정의 글씨 크기에 곱해집니다. 게임 안에서는 설정 > 글꼴)");
            ShowClock = c.Bind("Desktop", "Clock", true, "작업 표시줄/Dock에 시계 표시"); ShowDate = c.Bind("Desktop", "Date", true, "작업 표시줄/Dock에 날짜 표시");
            ShowSplash = c.Bind("Desktop", "Splash", true, "게임을 켤 때 FM Windows 로고 화면 보이기");
            QuietMatch = c.Bind("Desktop", "QuietMatch", false, "경기 중에 다른 플러그인이 띄운 단추(톡, 단톡방, 스태프)를 숨기기 (게임 안에서는 설정 > 화면)");
            Stood = c.Bind("Desktop", "ResourceSkin", false, "지난번에 리소스 스킨을 썼는지 (자동 저장, 켤 때 테마를 두 번 입히지 않기 위함)");
            Told = c.Bind("Colours", "Told", false, "저사양 구성에서 색상 창 단축키를 이미 알려 주었는지 (자동 저장)");
            HomeNew = c.Bind("Home", "NewLayout", true, "홈 화면을 세 칸 배치로 보기 (false: 게임 원래 홈)"); GameChart = c.Bind("Player", "GameChart", false, "선수 화면의 능력 그래프를 게임 원래의 여덟 항목 그래프로 보기 (false: 스킨의 일곱 항목 그래프, 게임 안에서는 그래프 구석의 단추)"); HomePage = c.Bind("Home", "Blocks", "League,Fixtures,Team", "홈의 큰 칸 셋(왼쪽 위, 왼쪽 아래, 가운데): League, Fixtures, Team, Stats, News, Messages (게임 안에서 칸의 화살표로 바꿈)");
            Clean = c.Bind("Memory", "Clean", true, "플러그인들이 쓰고 버린 메모리가 1GB 넘게 쌓이면 뒤에서 비우기");
            Palette.Bind(c); ColourKey = c.Bind("Colours", "Key", "Ctrl+Shift+U", "색상 창 여닫기 단축키");
            Updates = c.Bind("Update", "Check", true, "새 버전이 나오면 게임 안에서 알리기 (GitHub에서 버전만 확인하며, 누르기 전에는 내려받지 않습니다)");
            SkipVersion = c.Bind("Update", "Skip", "", "건너뛴 버전 (자동 저장, 비우면 다시 알림)");
            Debug = c.Bind("Debug", "CommandFile", false, "개발용: BepInEx\\FM27Browser\\cmd.txt 의 명령을 실행");
        }

        // One step of what this plugin does by itself. With the browser plugin that one calls it, so the order of the parts is always the same.
        public static void Step()
        {
            long t = Cost.Start; Cost.Frame(); Theme.Tick(DeskEnabled.Value); Sizes.Tick(); Taste.Tick(DeskEnabled.Value); Cost.Lap("Theme", t); var r = Ui.Root; Toast.Tick(r); Updater.Tick(r); Picker.Tick(); Strip.Tick(); Strip.Sheets(DeskEnabled.Value); Guests.Tick(DeskEnabled.Value); bool pages = DeskEnabled.Value && !Aside.Based; Pale.Tick(pages || DeskEnabled.Value && Aside.Look == "Light"); Photos.Tick(pages); Tidy.Tick(Clean.Value); if (Debug.Value) Commands.Tick();
        }
    }

    [BepInPlugin(Guid, "FM Windows Theme", Core.Version)]
    public class ThemePlugin : BasePlugin
    {
        public const string Guid = "local.fm27.theme";
        public override void Load()
        {
            Core.Load(Log); try { Sizes.Hook(new Harmony(Guid + ".sizes")); } catch (Exception e) { Log.LogWarning("size of text: " + e.Message); } try { Aside.Hook(new Harmony(Guid + ".aside")); } catch (Exception e) { Log.LogWarning("skin of the game: " + e.Message); } try { Theme.Hook(new Harmony(Guid)); } catch (Exception e) { Log.LogWarning("text patch: " + e.Message); }
            AddComponent<ThemeRunner>(); Log.LogInfo("FM Windows Theme " + Core.Version + " loaded");
        }
    }

    // Works only when the theme is installed alone (the light edition): keys and clicks included.
    public class ThemeRunner : MonoBehaviour
    {
        public ThemeRunner(IntPtr p) : base(p) { }
        int errors; static readonly Keys.Combo skin = new Keys.Combo();
        public void Update()
        {
            if (Core.HasBrowser) { enabled = false; return; } if (errors > 20) return;
            try
            {
                Core.Step(); Keys.Tick(); if (Keyboard.current == null) return;
                if (skin.Hit(Core.DeskKey.Value, Key.D)) Features.SetSkin(!Core.DeskEnabled.Value); Picker.Key();
                var m = Mouse.current; if (m == null) return; var at = m.position.ReadValue(); var b = m.leftButton;
                if (!Updater.Pointer(at, b.wasPressedThisFrame, b.wasReleasedThisFrame)) Picker.Pointer(at, b.wasPressedThisFrame, b.isPressed, b.wasReleasedThisFrame);
            }
            catch (Exception e) { errors++; Core.L.LogError(e); if (errors > 20) Core.L.LogError("오류가 반복되어 멈춥니다"); }
        }
    }
}
