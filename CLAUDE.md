# FM27 Windows

Football Manager 27용 BepInEx 플러그인과 스킨. 작업을 시작하기 전에 [인수인계.md](인수인계.md)를 읽는다. 구조, 시험 방법, 겪었던 문제, 남은 일이 있다.

- 사용자와는 한국어로 이야기한다.
- 커리어를 저장하지 않는다. 켜져 있는 게임은 사용자에게 먼저 묻고 끈다.
- 게임 파일(화면 번들, DLL)은 고쳐도 된다. 단, 원본을 먼저 백업하고 되돌리는 길을 갖춘 뒤에 한다. 다른 스킨·플러그인의 파일은 고치지 않는다. 다른 스킨은 참고만 하고 베끼지 않는다.
- 고친 것은 `FM27Browser/tools`로 실제 게임에서 확인하고, 끝나면 `testmode.ps1 off`로 되돌린다.
- 색상은 `FM27Theme`, 탭과 창은 `FM27Browser`, 나머지 스킨 기능은 `FM27Skin`에 넣는다. 빌드는 `dotnet build FM27Skin -c Release -o FM27Browser/bin`.
- 한글이 든 `.ps1`은 UTF-8 BOM으로 저장한다.
