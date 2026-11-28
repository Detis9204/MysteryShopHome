---
name: structure-check
description: 신비한 가게의 집 코드가 CLAUDE.md '반드시 지킬 구조 규칙'(5개 계층, 콘텐츠는 데이터로, 시스템끼리 직접 호출 금지, 텍스트 실행 경로, 회차·메타 분리, 수치는 balance.json)과 작업 흐름(메시지 구독 두 곳, 검사기 두 개)을 지키는지 점검할 때 사용. 기능을 하나 끝낸 뒤, 커밋 전, 또는 "구조 점검해 줘" 요청에 쓴다. 읽기 전용.
---

# 구조 규칙 점검

이 프로젝트의 구조 규칙을 코드가 지키는지 본다. 버그 찾기는 `/code-review`, 코드 정리는 `/simplify`, 패턴 선택은 `game-programming-patterns` 스킬이 맡는다. 이 스킬은 **우리 규칙을 어겼는지**만 본다.

**파일을 고치지 않는다.** 결과를 보고하고, 고치는 일은 개발 세션이 문서 → 코드 → 검증 순서로 한다.

## 1단계: 기계 점검 (1분 안)

프로젝트 최상위에서 실행한다. Unity를 켜지 않아도 된다.

```
python -I .claude/skills/structure-check/check_structure.py
```

| 등급 | 뜻 | 할 일 |
| --- | --- | --- |
| `[위반]` | 규칙을 어긴 것이 확실함 | 반드시 보고. 끝 코드(exit) 1 |
| `[후보]` | 사람이 보고 판단해야 함 | 2단계에서 하나씩 판정 |
| `[통과]` | 문제 없음 | 요약에 한 줄 |

스크립트가 보는 것:

| 규칙 | 보는 것 | 기준 |
| --- | --- | --- |
| 1 계층 | 각 계층 asmdef의 참조, `noEngineReferences` / 정의·상태·공통·규칙 안의 `using UnityEngine`, 표현 계층 이름 | `docs/02-architecture.md` 'Unity 구성' 표 |
| 2 하드코딩 | `case "…"`, `== "…"`, `.Equals("…")`, `StartsWith("…")` 안의 글자가 데이터 id인지 | 콘텐츠 표(이벤트·엔딩·의뢰·손님·특성·혜택·복장·장식·물건·한마디·활동·표시) id면 위반, 능력치·계절·장소 같은 기본 id면 후보 |
| 3 직접 호출 | `Rules/`의 시스템(…System·…Resolver·…Scheduler·…Picker)이 다른 시스템을 부르는지 | `TurnController`만 허용. `DebugTextRunner`는 후보 |
| 3 메시지 | `Publish`되는 메시지마다 `GameSession`(표현)과 `DebugTextRunner` 둘 다 `Subscribe`하는지 | CLAUDE.md 작업 흐름 5 |
| 4 텍스트 실행 | `DebugTextRunner.cs`가 있고 `tools/verify.ps1`에 텍스트 실행 단계가 있는지 | |
| 5 회차·메타 | `GameState` 클래스 안에 `MetaProgress`가 들어 있지 않은지 | |
| 6 수치 | `Rules/`의 0·1·-1·2·100 밖 숫자 중 `const`도 `[조정값]` 표시도 없는 줄 | 수치는 `balance.json`(CLAUDE.md '밸런스보다 기능 우선') |
| 검사기 두 개 | `Common/DataValidator.cs`와 `tools/validate_data.py`의 한국어 문구 비교 | 작업 흐름 6 '같은 문구로' |

## 2단계: 후보 판정 (사람의 눈)

후보마다 해당 줄을 열어 보고 셋 중 하나로 적는다.

- **문제 아님**: 이유 한 줄. 예: `bond`·`fatigue`는 관리 게이지라 규칙이 이름으로 다루는 기본 칸이다. 계절 이름은 `seasons` 표 순서를 쓰는 것이 아니라 화면 표시용이다.
- **고칠 것**: 무엇을 어디로 옮기는지. 예: 숫자 0.5 → `balance.json`의 어느 묶음, 메시지 구독 추가.
- **기획 판단 필요**: 사용자에게 물을 것(CLAUDE.md: 기획 판단은 기본안을 제시하고 확인).

자주 나오는 후보와 보는 법:

| 후보 | 보는 법 |
| --- | --- |
| `DebugTextRunner`의 직접 호출 | 규칙을 다시 계산하는지(문제), 보여 줄 글을 얻으려고 읽기만 하는지(허용 가능)를 가른다. 다시 계산하면 `TurnController`나 `GameSession`이 쓰는 길로 바꿔야 한다 |
| 메시지 구독 빠짐 | 그 일이 화면 로그와 텍스트 실행에 보여야 하는지 본다. 다른 길(돌려주는 값)로 이미 보이면 문제 아님 |
| 검사기 문구 차이 | 한쪽에만 있는 검사인지(고칠 것), 같은 검사인데 글만 다른지(문구 맞추기)를 가른다 |
| 하드코딩 후보 | 콘텐츠가 바뀌면 이 코드도 바꿔야 하는지 묻는다. 그렇다면 데이터의 조건·효과(`03-data-format.md`)로 옮긴다 |

### 이미 판정한 후보 (2026-11-28, 커밋 44bb6eb 기준)

다음 점검에서 같은 후보가 나오면 아래 판정을 그대로 쓴다. 코드가 바뀌었으면 다시 본다.

| 후보 | 판정 | 이유 |
| --- | --- | --- |
| `Common/Conditions.cs` `GaugeAccess`의 `"bond"` | 고칠 것(가벼움) | 관리 게이지라 이름으로 다루는 것은 맞지만, 피로·기분은 `GameDefinitions` 상수를 쓰고 유대만 글자 그대로다. `BondId` 상수로 맞춘다 |
| `Common/ContentText.cs` `GaugeWords`의 `"fatigue"`·`"mood"`·`"bond"` | 문제 아님 | 관리 게이지 3개의 설명 말(‘조금 피곤해져요’). 콘텐츠가 아니라 기본 칸. 위와 함께 상수로 바꾸면 더 좋다 |
| `Presentation/GameScreen.cs` `SeasonName`의 계절 4개 | 문제 아님 | 계절 표에 한글 이름 칸이 없고 4계절은 고정 체계다. 다만 임시 IMGUI 화면 안에 있어서 UI Toolkit 화면이 이것을 빌려 쓴다. IMGUI를 걷어낼 때 공통 도우미(`Hangul`)로 옮긴다 |
| `Presentation/UI/MainView.Market.cs` `marketTab == "market"` | 문제 아님(오탐) | 장소 id가 아니라 시장 화면의 탭 이름 |
| `TurnEnded` 구독 없음 | 문제 아님 | 화면과 텍스트 실행 모두 턴 끝을 `TurnController.Phase`로 안다. 지금 듣는 곳이 없는 메시지 |
| `EventDropped` 화면 구독 없음 | 문제 아님 | 넘어간 이벤트는 개발용 정보. 텍스트 실행에만 보이면 된다 |
| `ItemBought`·`GiftGiven` 구독 없음 | 문제 아님 | 화면은 `GameSession.Buy/GiveGift`가 돌려주는 결과를 알림으로 보인다. 텍스트 실행은 사고 선물하지 않는다 |
| `EndingReached`·`EndingChosen` 화면 구독 없음 | 문제 아님 | 화면은 `Phase == Ending`과 `ChooseEnding`의 결과로 진로 상담·회고를 연다 |
| `GameSaved` 텍스트 실행 구독 없음 | 문제 아님 | 텍스트 실행은 저장하지 않는다 |
| `OutfitsOutgrown` 화면 구독 없음 | 고칠 것(2026-11-28 사용자 결정 ‘알림 넣기’) | 텍스트 실행에는 ‘작아진 옷’이 찍히지만 화면에는 아무 알림이 없다. 화면에서 구독해 2초 알림 ‘옷이 작아졌어요. 옷장에 남겨 둘게요’를 띄운다(08 5장 알림 목록에도 추가) |
| `DebugTextRunner`의 `ScheduleSystem.Place/AssignPenalty` | 문제 아님 | 플레이어 입력 자리. 화면 쪽 `GameSession`도 같은 함수를 부른다 |
| `DebugTextRunner`의 `BandName`·`Describe`·`Names` | 문제 아님 | 보여 줄 글만 얻는 읽기 전용 호출. 규칙을 다시 계산하지 않는다 |
| 검사기: C#에만 있는 `없는 act id`(balance `fatigue.collapseLock`) | 고칠 것 | Python 검사기(`tools/validate_data.py`)에 같은 검사가 없다. 같은 문구로 더한다(작업 흐름 6) |

## 3단계: 스크립트가 못 보는 것 (읽어서 확인)

바뀐 파일(`git diff --stat`)만 대상으로 본다.

1. **화면이 규칙을 판단하지 않는가**: `Presentation/`에서 배치 가능 여부, 선택지 열림, 한마디 고르기를 직접 계산하지 않고 `GameSession`이 주는 값을 쓰는가(`docs/08-ui.md` 1장 '화면은 규칙을 모른다').
2. **상태에 로직이 없는가**: `State/`에 칸만 있고 계산 메서드가 없는가.
3. **새 상태 칸이 예전 세이브에서도 도는가**: 기본값이 있거나 불러올 때 채우는가.
4. **능력치 효과 규칙 6**: 활동의 주 능력치는 성장 공식, 부 능력치는 활동표 범위 무작위, 이벤트·의뢰 효과는 고정값인가.
5. **글은 데이터에서**: 화면 코드에 대사·이벤트 문구가 없고 버튼 이름·안내 문구만 있는가.

## 보고 형식

```
구조 점검 (커밋 abc1234 기준)
- 위반 n건: 파일:줄 — 무엇이 어떤 규칙을 어김
- 고칠 것 n건: …
- 기획 판단 필요 n건: …(기본안 포함)
- 문제 아님 n건: 한 줄씩 이유
- 3단계 확인: 1~5 각각 통과/문제
```

사용자에게는 쉬운 말로, 규칙 번호와 "왜 문제인지"를 함께 적는다.
