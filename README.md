# 신비한 가게의 집

부모가 운영하는 기묘한 가게에서 아이를 9년간 키우는 힐링 + 현대판타지 육성 시뮬레이션. Unity 6(C#)으로 만든다.

- 작업 규칙과 확정 사항: `CLAUDE.md`
- 기획: `docs/01-game-design.md`
- 구조: `docs/02-architecture.md`
- 데이터 형식: `docs/03-data-format.md`
- 일정: `docs/04-roadmap.md`
- 등장인물: `docs/05-characters.md`
- 그림: `docs/06-art.md`
- 구현 현황과 남은 작업: `docs/07-implementation.md`
- 화면 구성: `docs/08-ui.md`
- 이벤트 대본: `docs/11-event-script.md`, 복장·한마디·장식 목록: `docs/12-content-list.md`
- 게임 데이터: `data/full/`(정식 1차 36턴, 게임이 읽는 것) · `data/prototype/`(4턴, 테스트용)

## Unity에서 열기

Unity Hub → Add → 이 폴더(`D:\Project\MysteryShopHome`) 선택. 에디터 버전은 6000.6.3f1이다. 렌더 파이프라인은 URP(2D)이고, 처음 열 때 패키지를 불러오느라 시간이 조금 걸린다.

## 플레이하기 (정식 1차, 36턴)

2026-11-28부터 게임은 정식 묶음(`data/full/`, 9세~18세 36턴, 손님 10명, 엔딩 15개)을 읽는다.

1. Project 창에서 `Assets/Scenes/Main.unity`를 더블클릭해 연다. 장면이 없거나 망가졌으면 상단 메뉴 `신비한 가게 → 플레이 장면 다시 만들기`.
2. 위쪽 가운데 ▶(Play) 버튼을 누른다.
3. 타이틀에서 `새로 시작` → 엄마·아빠, 딸 이름, 생일 계절, 시작 성향을 고른다. 이후는 마우스만으로 진행한다.
   - 메인 화면: 딸의 한마디가 뜨고, 딸이 할 말이 있는 계절에는 아래 `이야기` 아이콘으로 대화한다. `○○ 스케줄 짜기`로 아침·낮·저녁에 활동 카드를 누르기로 넣고 `이대로 보내기`.
   - 하루 진행: 활동 컷과 2초 알림. `2배속`·`결과만 보기`로 빨리 넘길 수 있다. 이벤트 대사는 한 자씩 나오고, 대화창을 누르면 다 보인다.
   - 선택지의 회색은 조건이 모자란 것이다. 상태·도감·시장(옷장·소지품)·기록실·저장·설정은 아래 아이콘 줄에 있다.
   - 36턴이 끝나면 진로 상담에서 열린 엔딩 하나를 고른다. 고른 엔딩만 갤러리에 남는다. 다른 엔딩은 불러오기 → `엔딩 직전` 칸.
4. 복장 38벌·가게 장식 26개 그림이 모두 들어 있다(2026-11-28). 그림이 없는 옷은 그 계절 평상복 그림으로, 그림이 없는 장식은 이름 상자로 보인다.
5. 4턴 프로토타입으로 해 보려면 Hierarchy의 `GameScreen`을 누르고 Inspector의 `Data Set`을 `prototype`으로 바꾼다(장면을 다시 만들면 `full`로 돌아감).
6. 에디터 없이 실행 파일로 해 보려면 상단 메뉴 `신비한 가게 → 윈도우용 실행 파일 만들기` → `Builds/Windows/MysteryShopHome.exe`.
7. 저장 파일 위치: `%USERPROFILE%\AppData\LocalLow\<회사 이름>\<제품 이름>\saves_full`(프로토타입은 `saves`). 지우면 그 묶음의 갤러리도 초기화된다.

## 확인 방법

**에디터에서**

- 데이터 검사: 상단 메뉴 `신비한 가게 → 데이터 검사` → Console 창에 결과 표시
- 텍스트 실행: 상단 메뉴 `신비한 가게 → 텍스트로 4턴 실행` → Console 창에 턴별 활동·능력치·돈·피로, 손님 방문·의뢰·이벤트 기록 표시(시드 42, 기본 일정, 선택지는 고를 수 있는 첫 번째). 마지막에 진로 상담(엔딩 목록, 고른 엔딩, 회고)까지 나온다
- 자동 시뮬레이션: 상단 메뉴 `신비한 가게 → 정식 묶음 36턴 시뮬레이션` → `Logs/sim/report.md`에 일정 전략 5가지 × 시드 10개의 열린 엔딩 수·부모 대화 횟수·돈·능력치·손님 5단계 도달 턴 표
- 테스트: 상단 메뉴 `Window → General → Test Runner` → EditMode 또는 PlayMode → `Run All`

**명령줄에서** (에디터를 닫은 상태로, 이 폴더에서 실행)

데이터 검사:

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.DataCheckTool.RunFromCommandLine -reportFile data-check.txt -logFile -
```

텍스트 실행(결과는 `text-run.txt`). `-seed`로 난수 시드를, `-plan`으로 일정을, `-dataFolder data/full`로 정식 묶음(36턴)을 고를 수 있다. 일정 문법은 `Assets/Scripts/Rules/DebugTextRunner.cs` 맨 위 설명 참고:

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.TextRunTool.RunFromCommandLine -seed 42 -plan "morning:study afternoon:display afternoon:serve dusk:rest" -reportFile text-run.txt -logFile -
```

테스트(결과는 `test-results.xml`):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults test-results.xml -logFile -
```

자동 시뮬레이션(결과는 `Logs/sim/report.md`, `-seeds`로 전략마다 시드 수):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.SimulationTool.RunFromCommandLine -seeds 10 -logFile -
```

한 번에 전부(데이터 검사 → 플레이 장면 → 테스트 → 텍스트 실행 4턴 → 정식 36턴 텍스트 실행, 결과는 `Logs\verify\`, 마지막 줄이 `RESULT: OK`면 통과):

```bash
powershell -ExecutionPolicy Bypass -File tools/verify.ps1
```

Python 검사기(Unity 없이 빠르게 확인):

```bash
python tools/validate_data.py data/full
python tools/validate_data.py data/prototype
```
