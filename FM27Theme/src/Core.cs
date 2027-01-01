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
        public const string Version = "2.11.1";
        public static ManualLogSource L; public static ConfigFile File;
        public static ConfigEntry<bool> Enabled, LiveManOn, HomeNew, GameChart, Background, Debug, Clean, Told, SideBar, ShowNumbers, ShowClock, ShowDate, Updates, DeskEnabled, UseFont, ShowSplash, QuietMatch, Stood, WallAll;
        public static ConfigEntry<string> HomePage, SideKey, StartKey, Pins, ToggleKey, DeskKey, DeskStyle, DeskSide, KnownMarks, ThemeMode, AccentHex, Wallpaper, FontChoice, SkipVersion, ColourKey, NumberShape, NewFor, LiveManAt, WallTurns, WallLast;
        public static ConfigEntry<int> MailPhoto, PlayerPhoto, TextSize, PanelClear, WallLight, WallX, WallY;
        public static bool HasBrowser, HasSkin;  // set by those plugins when they load
        public static bool SkinOn => HasSkin && DeskEnabled.Value;
        public static bool InGame { get { var r = Ui.Root; return r != null && Look.Up(r, "OverviewTitleBar") != null; } }

        // What the plugin adds to the game's screens, each with its own switch (settings, 추가 기능).
        public static readonly (string Key, string Name, string Note)[] Extras = {
            ("Compare", "선수 비교 요약과 그래프", "비교 화면의 능력치 탭에 누가 앞서는지 요약과 두 선수를 겹친 그래프를 넣고, 숫자를 게임에서 고른 능력치 색으로 칠합니다."),
            ("ClubFaces", "구단 주요 인물 사진", "구단 프로필에서 감독, 주장, 핵심 선수, 유망주와 팀에서 가장 잘한 선수를 사진으로 보여 줍니다. 이름을 누르면 그 사람의 화면이 열립니다."),
            ("ClubCups", "구단 우승 트로피", "구단 프로필의 유니폼 옆에 우승한 대회와 횟수를 트로피로 보여 줍니다."),
            ("Today", "홈: 오늘 챙길 일", "다친 선수, 부상 위험, 불만, 추천 선수, 이적 마감, 운영진 평가를 홈 오른쪽 아래에 모읍니다. 누르면 그 화면이 열립니다."),
            ("Opponent", "홈: 다음 상대의 조심할 선수", "다음 상대 카드에 최다 득점과 최고 평점 선수를 사진으로 보여 줍니다."),
            ("Flow", "진행 중 화면: 다음 경기와 7일 일정", "계속을 눌러 날짜가 넘어가는 동안 다음 경기와 앞으로 7일의 경기를 보여 줍니다."),
            ("Squad", "시즌 리포트 창", "우리 선수를 나이나 출전과 평점으로 찍은 점 그래프, 팀 안의 순위, 계약으로 본 3년 계획입니다. 시작 메뉴에서 엽니다."),
            ("Minutes", "시즌 리포트: 출전 시간", "약속한 출전 시간과 실제 출전 시간을 견주고, 약속보다 적게 뛰는 선수를 위에 올립니다."),
            ("Loans", "시즌 리포트: 임대 보낸 선수", "임대 보낸 선수의 구단, 경기, 골, 도움, 평점과 돌아오는 날을 한 표로 보여 줍니다."),
            ("Results", "시즌 리포트: 지난 경기", "지난 열두 경기의 득점자, 기대 득점, 관중을 한 줄씩 보여 줍니다."),
            ("Past", "시즌 리포트: 구단 순위의 역사", "구단이 지난 시즌마다 몇 위로 끝났는지 선 하나로 보여 줍니다."),
            ("Career", "시즌 리포트: 내 시즌 카드", "시즌의 순위와 전적, 최다 득점과 도움 등 부문마다 앞선 세 선수, 모든 선수의 기록표를 한 화면에 모읍니다."),
            ("Pyramid", "세력 구도: 얼굴 피라미드", "문제가 없을 때 비는 칸에 선수의 영향력 단계를 얼굴로 쌓아 보여 줍니다. 최근 오른 선수에는 화살표가 붙습니다."),
            ("Ends", "계약이 끝나 가는 선수 색", "목록의 계약 만료일을 이번 시즌이면 빨강, 다음 시즌이면 노랑으로 보여 줍니다."),
            ("New", "새로 온 선수 표시", "선수단과 전술 목록에서 들어온 지 얼마 안 된 선수의 이름 옆에 표시를 붙입니다."),
            ("Scouted", "스카우트에게 맡긴 선수 표시", "선수 검색과 후보 목록에서 이미 스카우트가 보고 있는 선수의 이름 옆에 표시를 붙입니다."),
            ("Song", "작업 표시줄에서 음악 넘기기", "컴퓨터에서 재생 중인 음악의 제목을 작업 표시줄에 보여 주고, 멈추거나 앞뒤 곡으로 넘깁니다. 재생 중인 것이 없으면 나오지 않습니다."),
            ("OwnPhoto", "선수 사진 직접 넣기", "사진을 오른쪽 클릭하면 내 컴퓨터의 사진으로 바꾸거나 되돌립니다. 게임이 그 사람을 보여 주는 모든 곳에 나옵니다."),
            ("GoalFace", "골 알림에 득점자 사진", "골 알림 안에 넣은 선수의 사진을 함께 보여 줍니다. 대회마다 다른 알림의 색과 모양을 따릅니다."),
            ("Pens", "승부차기 한 줄", "승부차기에서 누가 넣고 놓쳤는지를 위아래 한 줄로 보여 주고, 마지막에 찬 선수의 사진을 옆에 띄웁니다."),
            ("LiveMan", "경기 중 선수를 누르면 오늘 기록", "아래 선수 줄이나 포메이션의 선수를 누르면 그 경기의 평점, 기록과 움직인 자리를 옆에 보여 줍니다."),
            ("Sheet", "경기가 끝나면 결과를 한 장으로", "경기가 끝나면 점수, 득점자, 최우수 선수와 주요 기록을 한 장에 모읍니다. 바깥을 누르거나 다음으로 넘어가면 사라집니다."),
            ("SheetBest", "결과 한 장: 경기 최우수 선수", "결과 한 장에 경기 최우수 선수의 사진과 평점을 보여 줍니다."),
            ("SheetGoals", "결과 한 장: 득점자", "두 팀 이름 아래에 골을 넣은 선수와 시간을 보여 줍니다."),
            ("SheetStats", "결과 한 장: 주요 기록", "점유율, 슈팅, 기대 득점 등 여섯 가지 기록을 막대로 견줍니다."),
            ("Rest", "게임을 안 볼 때 컴퓨터 덜 쓰기", "다른 창을 보는 동안 화면을 1초에 15장만 그립니다. 경기 중과 날짜가 넘어가는 동안에는 줄이지 않고, 돌아오면 바로 원래대로 돌아옵니다."),
            ("Staff", "스태프 화면을 선수 화면처럼", "스태프 화면 왼쪽에 큰 사진과 계약을 세우고 능력치를 오른쪽에 놓습니다. 끄면 게임의 원래 배치입니다. 처음에는 꺼져 있습니다."),
        };
        static readonly System.Collections.Generic.Dictionary<string, ConfigEntry<bool>> extra = new System.Collections.Generic.Dictionary<string, ConfigEntry<bool>>();
        public static bool Has(string key) => extra.TryGetValue(key, out var e) && e.Value; public static string Marks { get { string o = ""; foreach (var e in extra.Values) o += e.Value ? "1" : "0"; return o; } } public static bool Usual { get { foreach (var e in extra.Values) if (e.Value != (bool)e.DefaultValue) return false; return true; } } public static void ToUsual() { foreach (var e in extra.Values) e.Value = (bool)e.DefaultValue; } public static void Flip(string key) { if (extra.TryGetValue(key, out var e)) e.Value = !e.Value; }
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
            WallLight = c.Bind("Desktop", "WallpaperLight", 100, "직접 넣은 배경 사진의 밝기, 20~100 (100이 원래 밝기, 게임 안에서는 설정 > 배경화면)"); WallX = c.Bind("Desktop", "WallpaperX", 50, "사진 비율이 화면과 달라 잘릴 때 남길 자리, 0 왼쪽 ~ 100 오른쪽"); WallY = c.Bind("Desktop", "WallpaperY", 50, "사진 비율이 화면과 달라 잘릴 때 남길 자리, 0 위 ~ 100 아래");
            WallTurns = c.Bind("Desktop", "WallpaperTurns", "", "게임을 켤 때마다 돌려 볼 사진들, | 로 나눔 (비우면 쓰지 않음, 게임 안에서는 설정 > 배경화면 > 여러 장 돌려 보기)"); WallAll = c.Bind("Desktop", "WallpaperTurnsAll", false, "돌려 보는 사진을 게임 안 배경에도 쓰기 (false: 시작 화면에만)"); WallLast = c.Bind("Desktop", "WallpaperLast", "", "지난번에 나온 사진 (자동 저장)");
            ShowNumbers = c.Bind("Desktop", "Numbers", true, "선수 목록의 컨디션, 경기 감각, 사기 아이콘을 숫자로 표시 (끄면 게임 아이콘)"); LiveManOn = c.Bind("Extras", "LiveManOn", true, "경기 화면의 선수 기록 버튼: 켜짐이면 선수를 눌렀을 때 기록 상자가 열립니다"); LiveManAt = c.Bind("Extras", "LiveManAt", "", "경기 중 선수 기록 상자를 옮겨 둔 자리 (비우면 누른 선수 옆)"); NewFor = c.Bind("Extras", "NewFor", "6", "새로 온 선수로 볼 기간(달): 3, 6, 12 (게임 안에서는 설정 > 추가 기능)"); NumberShape = c.Bind("Desktop", "NumberShape", "Number", "선수 목록의 컨디션, 경기 감각, 피로도 모양: Number 숫자, Bar 막대, Ring 고리 (게임 안에서는 설정 > 화면)"); UseFont = c.Bind("Desktop", "Pretendard", true, "스킨 글꼴 사용 (끄면 게임 글꼴)");
            FontChoice = c.Bind("Desktop", "Font", "", "비우면 Pretendard, 아니면 고른 글꼴 (게임 안에서는 설정 > 글꼴)"); MailPhoto = c.Bind("Desktop", "MessagePhoto", 100, "메시지 화면의 보낸 사람 사진 크기, 60~160 (100이 기본, 게임 안에서는 설정 > 화면)"); PlayerPhoto = c.Bind("Desktop", "PlayerPhoto", 100, "선수 화면의 큰 사진 크기, 50~100 (100이 기본이자 카드에 들어가는 가장 큰 크기)"); PanelClear = c.Bind("Desktop", "PanelClear", 0, "패널 투명도, 0~80 (0이 기본, 클수록 배경이 비칩니다. 게임 안에서는 설정 > 배경화면)"); TextSize = c.Bind("Desktop", "TextSize", 100, "글자 크기, 80~130 (100이 기본, 게임 환경 설정의 글씨 크기에 곱해집니다. 게임 안에서는 설정 > 글꼴)");
            ShowClock = c.Bind("Desktop", "Clock", true, "작업 표시줄/Dock에 시계 표시"); ShowDate = c.Bind("Desktop", "Date", true, "작업 표시줄/Dock에 날짜 표시");
            ShowSplash = c.Bind("Desktop", "Splash", true, "게임을 켤 때 FM Windows 로고 화면 보이기");
            QuietMatch = c.Bind("Desktop", "QuietMatch", false, "경기 중에 다른 플러그인이 띄운 단추(톡, 단톡방, 스태프)를 숨기기 (게임 안에서는 설정 > 화면)");
            Stood = c.Bind("Desktop", "ResourceSkin", false, "지난번에 리소스 스킨을 썼는지 (자동 저장, 켤 때 테마를 두 번 입히지 않기 위함)");
            Told = c.Bind("Colours", "Told", false, "저사양 구성에서 색상 창 단축키를 이미 알려 주었는지 (자동 저장)");
            HomeNew = c.Bind("Home", "NewLayout", true, "홈 화면을 세 칸 배치로 보기 (false: 게임 원래 홈)"); GameChart = c.Bind("Player", "GameChart", false, "선수 화면의 능력 그래프를 게임 원래의 여덟 항목 그래프로 보기 (false: 스킨의 일곱 항목 그래프, 게임 안에서는 그래프 구석의 단추)"); HomePage = c.Bind("Home", "Blocks", "League,Fixtures,Team", "홈의 큰 칸 셋(왼쪽 위, 왼쪽 아래, 가운데): League, Fixtures, Team, Stats, News, Messages (게임 안에서 칸의 화살표로 바꿈)");
            Clean = c.Bind("Memory", "Clean", true, "플러그인들이 쓰고 버린 메모리가 1GB 넘게 쌓이면 뒤에서 비우기");
            foreach (var x in Extras) extra[x.Key] = c.Bind("Extras", x.Key, x.Key != "Staff", x.Note + " (게임 안에서는 설정 > 추가 기능)");
            Palette.Bind(c); ColourKey = c.Bind("Colours", "Key", "Ctrl+Shift+U", "색상 창 여닫기 단축키");
            Updates = c.Bind("Update", "Check", true, "새 버전이 나오면 게임 안에서 알리기 (GitHub에서 버전만 확인하며, 누르기 전에는 내려받지 않습니다)");
            SkipVersion = c.Bind("Update", "Skip", "", "건너뛴 버전 (자동 저장, 비우면 다시 알림)");
            Debug = c.Bind("Debug", "CommandFile", false, "개발용: BepInEx\\FM27Browser\\cmd.txt 의 명령을 실행"); Taste.Draw();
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
