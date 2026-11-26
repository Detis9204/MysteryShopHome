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
- 프로토타입 데이터: `data/prototype/`

## Unity에서 열기

Unity Hub → Add → 이 폴더(`D:\Project\MysteryShopHome`) 선택. 에디터 버전은 6000.6.3f1이다. 렌더 파이프라인은 URP(2D)이고, 처음 열 때 패키지를 불러오느라 시간이 조금 걸린다.

## 플레이하기 (프로토타입)

1. Project 창에서 `Assets/Scenes/Main.unity`를 더블클릭해 연다. 장면이 없거나 망가졌으면 상단 메뉴 `신비한 가게 → 플레이 장면 다시 만들기`.
2. 위쪽 가운데 ▶(Play) 버튼을 누른다.
3. 타이틀에서 엄마·아빠와 딸 이름을 고르고 `새로 시작`. 이후는 마우스만으로 진행한다.
   - 일정 짜기(정식 화면으로 바뀐 첫 화면): 오른쪽 일정표에서 빈칸(+)을 누르면 아래에 그 시간대에 넣을 수 있는 활동이 나온다. 활동을 누르면 들어가고, 넣은 칸을 누르면 뺀다. 아래에서 딸과 이야기하기(턴마다 1번)를 고르고 `이번 턴 진행`. 위쪽 `장부`는 손님 친밀도를 보여 준다. 색·글자 크기는 `Assets/UI/Game.uss` 맨 위 색 이름표에서 바꿀 수 있다.
   - 캐릭터 그림: 메인 화면 왼쪽에 딸 스탠딩(여름 턴은 하복, 나머지는 동복), 손님 의뢰·에피소드 선택지 창 왼쪽에 그 손님 스탠딩이 나온다. 그림을 새로 넣으려면 `python tools/export_character_art.py`로 내보낸 뒤 `신비한 가게 → 플레이 장면 다시 만들기`.
   - 선택지가 나오면 하나를 누른다. 회색 선택지는 조건이 모자란 것이고 괄호 안이 힌트다.
   - 4턴이 끝나면 진로 상담에서 열린 엔딩 하나를 고른다. 고른 엔딩만 갤러리에 남는다.
   - 다른 엔딩을 보려면 타이틀 → 불러오기 → `자동(엔딩 직전)` 칸.
4. 에디터 없이 실행 파일로 해 보려면 상단 메뉴 `신비한 가게 → 윈도우용 실행 파일 만들기` → `Builds/Windows/MysteryShopHome.exe`.
5. 연령 전환(유년기 16턴 → 사춘기 → 청년기)을 직접 보려면 `data/prototype/balance.json`의 `"turns": 4`를 `36`으로 바꾸고 새로 시작한다. 프로토타입 데이터는 1년치라 4턴 뒤로는 같은 활동·손님이 반복되지만, 17턴(13세 봄)에 사춘기 진입 장면, 29턴(16세 봄)에 청년기 진입 장면이 나오고 AP가 6 → 8 → 9로 늘어난다. 확인한 뒤에는 `4`로 되돌린다.
6. 저장 파일 위치: `%USERPROFILE%\AppData\LocalLow\<회사 이름>\<제품 이름>\saves` (Unity의 `Application.persistentDataPath`). 지우면 갤러리도 초기화된다.

## 확인 방법

**에디터에서**

- 데이터 검사: 상단 메뉴 `신비한 가게 → 데이터 검사` → Console 창에 결과 표시
- 텍스트 실행: 상단 메뉴 `신비한 가게 → 텍스트로 4턴 실행` → Console 창에 턴별 활동·능력치·돈·피로, 손님 방문·의뢰·이벤트 기록 표시(시드 42, 기본 일정, 선택지는 고를 수 있는 첫 번째). 마지막에 진로 상담(엔딩 목록, 고른 엔딩, 회고)까지 나온다
- 테스트: 상단 메뉴 `Window → General → Test Runner` → EditMode 또는 PlayMode → `Run All`

**명령줄에서** (에디터를 닫은 상태로, 이 폴더에서 실행)

데이터 검사:

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.DataCheckTool.RunFromCommandLine -reportFile data-check.txt -logFile -
```

텍스트 실행(결과는 `text-run.txt`). `-seed`로 난수 시드를, `-plan`으로 일정을 바꿀 수 있다. 일정 문법은 `Assets/Scripts/Rules/DebugTextRunner.cs` 맨 위 설명 참고:

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.TextRunTool.RunFromCommandLine -seed 42 -plan "morning:study afternoon:display afternoon:serve dusk:rest" -reportFile text-run.txt -logFile -
```

테스트(결과는 `test-results.xml`):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.6.3f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults test-results.xml -logFile -
```

한 번에 전부(데이터 검사 → 플레이 장면 → 테스트 → 텍스트 실행, 결과는 `Logs\verify\`, 마지막 줄이 `RESULT: OK`면 통과):

```bash
powershell -ExecutionPolicy Bypass -File tools/verify.ps1
```

Python 검사기(Unity 없이 빠르게 확인):

```bash
python tools/validate_data.py data/prototype
```
