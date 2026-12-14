# 02. 시스템 구조

규칙 계층은 화면을 모르고, 이벤트·엔딩·해금·힌트 같은 모든 판정은 공통 계층의 조건·효과 객체로 표현한다. 패턴 이름은 Robert Nystrom의 『Game Programming Patterns』(https://gameprogrammingpatterns.com)를 따른다.

## 5개 계층

```
[표현]  화면 · AppearanceResolver · DialoguePlayer · GameEventBus ← 신호를 구독만 함 (Observer)
   ↑ 신호
[규칙]  TurnController(State) · 시스템 14종        ← 상태를 바꾸는 유일한 곳
   ↓ 사용
[공통]  ICondition(IsMet, Describe 말·숫자) · IEffect(Apply, Describe 말·숫자, Command)
   ↓ 읽고 씀
[상태]  GameState(한 회차) · MetaProgress(전 회차) ← 세이브 대상, 로직 없음
   ↓ id로 참조
[정의]  *Def 14종 (Type Object)                   ← 데이터 표 그대로, 실행 중 불변
```

| 계층 | 구성 요소 |
| --- | --- |
| 정의 | StatDef, ActivityDef, GuestDef, RequestDef, EventDef, ItemDef, TraitDef, LocationDef, EndingDef, DecorDef, OutfitDef, BubbleDef, SeasonDef, 플래그 규약 |
| 상태 | GameState: Calendar(턴·계절·나이·연령 단계), Child(능력치·피로·기분·유대·성향·특성·숙련도·의상), Wallet, Inventory, Shop(평판), GuestRelations, Flags, Counters, MemoryLog, World(해금 장소·예약 이벤트 큐), **TurnReport**(이번 턴 능력치·돈 변화, 만난 손님, 열린 엔딩, 한 활동. 최근 4턴 보관), **Album**(생일 사진 9장: 옷·계절·장식 id 묶음), **Diary**(계절별 일기 문장), **ShopDecor**(진열된 장식, 키 재기 표시), **Wardrobe**(가진 옷·입은 옷·작아진 옷), 한마디 최근 사용 기록, Profile(부모 생일 계절 포함) / MetaProgress: 엔딩 갤러리, **엔딩별 가장 높은 등급**, 손님 도감, 다회차 해금, **기록된 특성**(엔딩 때 딸의 특성), **추억 포인트·끝낸 회차 수**(시작 혜택), **지난 회차 기록**(회차마다 앨범·일기·요약 한 권), 설정(‘숫자 자세히’, 본 이벤트 자동 넘김) |
| 공통 | ICondition 18종 + All/Any/Not/Chance, IEffect 14종 (`03-data-format.md`). 이벤트를 지금 재생할 수 있는지(반복 규칙·조건)는 `EventRules`가 판단해 이벤트 처리와 대화 풀이 같이 쓴다. 지금 입은 옷은 `OutfitRules`가 정해 옷장·가족 앨범·딸 그림 조합이 같이 쓴다. `Describe`는 **말로 된 설명**(‘지성이 올라요’)과 **숫자 설명**(‘지성 +3~5’) 두 가지를 낸다. 화면은 ‘숫자 자세히’ 설정에 따라 고른다 |
| 규칙 | TurnController, 아래 시스템 14종 |
| 표현 | 화면(`08-ui.md`), AppearanceResolver(딸 그림 조합), DialoguePlayer, SoundPlayer(소리 자리, 파일이 없으면 조용히, `08` 5-3), RetroLook(옛 게임 색감: 그림 층은 색감 입힌 사본, UI 층은 화면 전체 약한 색, `08` 5-0-1), GameEventBus |

## 턴 흐름 (TurnController 상태)

0. **오프닝**(새 게임 첫 턴 전 한 번): 연령 전환 ‘이사 온 날’ → 키 재기 첫 줄. 2회차 ‘이사 후 1년 건너뛰기’를 골랐으면 첫 4턴을 기본 일정으로 자동 진행
1. **계획**: BubbleSystem(메인 한마디) → 딸이 할 말이 있으면 부모 대화 → 턴 시작 자동 저장 → 시간대별 활동 배치(AP 한도 안에서, ‘지난 계절과 같게’ 가능). 한마디와 꺼낼 이야기는 턴마다 한 번만 고르므로 불러와도 같다
2. **실행**: 이번 턴 활동 횟수(`World.RunsThisTurn`)를 비우고, 아침 → 낮 → 저녁 순서로 활동마다 성장 계산(같은 활동 두 번째부터 체감, 규칙 1), 장소가 있는 외출은 그 장소의 손님을 처음 만날 수 있음(규칙 4, 2026-12-09), 가게 일은 시간대에 따라 손님 추첨·의뢰(새 의뢰는 응대 장면, 나머지 방문은 알림, 턴당 장면 2회), 활동 중 무작위 이벤트 최대 1개(저녁에 넣은 외출은 장소의 `duskEvents`, 없으면 `randomEvents`). 이번 턴의 일은 TurnReport에 모은다. 활동을 다 하면 TendencySystem이 이번 턴 활동의 `tend`를 더해 성향을 축마다 최대 1칸 움직인다
3. **정산**: 남긴 AP의 피로 회복 → 가게 고정 수입 → 생활비 → 피로 100 판정(앓아눕기) → 단골 방문 → 인사 방문(처음 `guest.greetYears`년, 규칙 4, 2026-12-09) → 기한 된 의뢰 해결, 평판, 친밀도 단계 상승 시 에피소드 예약
3-1. **축제**(축제 계절만): FestivalSystem이 출품 부문을 고르고 상을 정해 효과를 적용한다(규칙 7)
4. **이벤트**: 큐에서 우선순위대로 최대 2개 재생, 선택 결과를 효과로 적용
5. **정산 마무리**: ShopDecorSystem(가게 장식 갱신, 선물 진열) → HighlightPicker(정산 3줄 → Diary) → 딸 생일이면 Album에 사진 1장
6. **턴 넘김**: 피로 −10, 기분 복귀, 성장통 상태가 있으면 그 효과와 남은 턴(다 되면 저절로 풀림) → 달력 넘김(나이·계절)
7. **연령 확인**: 연령 단계 전환(바뀌었으면 연령 전환 이벤트를 바로 재생, 작아진 옷 정리) → 장소 해금 → 특성 부여 (규칙 8-1)
8. **다음 턴** 또는 마지막 턴 종료 시 **엔딩**: 선택 직전 저장 → 열린 엔딩 목록(CG 미리보기, ‘처음’ 표시, 등급 별) → 선택 → 갤러리 등록 → 회고 6단계(규칙 9)

자동 저장(1·8단계)은 메인 화면 썸네일을 함께 남긴다. 하루 진행(2단계) 중에는 저장할 수 없다.

## 시스템 15종 (규칙 14 + 표현 1, 2026-11-11 확정)

| 시스템 | 담당 | 읽는 정의 | 바꾸는 상태 | 기획 규칙 |
| --- | --- | --- | --- | --- |
| ScheduleSystem | 시간대별 활동 배치, AP·시간대 한도·해금(튜토리얼로 아직 닫힌 분류 포함, 공통 `TutorialRules`)·수업료 확인. ‘지난 계절과 같게’(넣을 수 없는 칸은 빈칸으로 복사). 편성이 바뀔 때마다 예상 돈·피로를 다시 계산해 표정 미리보기로 넘김 | ActivityDef | 이번 턴 일정, 이번 턴 AP | 0·12 |
| ConversationSystem | 발생 조건이 있는 대화 풀에서 그 턴의 대화를 고름(36턴 중 18~24회, 튜토리얼 중에는 대화가 열리는 턴부터). 대화 3종, 반가운 대답은 표정으로만. 첫 연출은 나이마다 다름 | 대화 풀(이벤트표 `kind` = `talk`) | 기분, 유대, 성향 | 3 |
| ActivityResolver + GrowthCalculator | 성장 공식, 한 턴 안 같은 활동 체감(`growth.repeatInTurn`), 숙련 승급 | ActivityDef, StatDef | 능력치, 숙련도, 누적 횟수, 이번 턴 활동 횟수 | 1 |
| ConditionSystem | 피로·앓아눕기, 남긴 AP 회복, 다음 턴 AP 감소, 기분 복귀. 기분은 칩 없이 표정·한마디로만 보이게 신호를 낸다, 성장통 상태(턴마다 효과·저절로 풀림, 규칙 3-1) | — | 피로, 기분, 다음 턴 AP | 0·2 |
| GuestSystem | 방문 추첨, 인사 방문(처음 몇 년, 못 만난 손님 한 명씩)·외출 장소에서 처음 만나기(손님표 `meetAt`), 의뢰, 친밀도(0~5 = 하트 5칸). 친밀도 3에서 선물. 응대 장면은 새 의뢰·에피소드가 있을 때만(턴당 2), 나머지는 ‘단골 ○○가 다녀갔어요’ 알림 | GuestDef, RequestDef | 손님 관계, 평판, 받은 선물 | 4 |
| EconomySystem | 수입·지출, 시장 구매(파는 조건, 의상은 옷장으로, 가게 꾸미기는 사는 즉시 효과), 후반의 돈 쓸 곳(가게 꾸미기·증축, 청년기 진학 비용, 축제 출품 준비). ‘입혀 보기’는 상태를 바꾸지 않아 화면이 AppearanceResolver로 그린다 준비·서비스(`service`) 물건은 사는 즉시 쓰고 소지품에 남기지 않음(2026-11-24) | ItemDef, OutfitDef | 돈, 인벤토리, 옷장 | 5 |
| EventScheduler | 조건 판정, 우선순위, 턴당 개수, 이월. 손님 위기 에피소드 배분(턴당 1, 연속 금지, 같은 손님 화 사이 3턴, 마지막 5화는 청년기) | EventDef | 이벤트 큐, 플래그, 기억 로그 | 7 |
| TendencySystem | 턴마다 활동의 성향 이동(축마다 최대 1칸), 새 게임의 시작 성향 | `balance.json` `tendency`, 활동표 `tend` | 성향 | 6·11 |
| FestivalSystem | 매년 축제 계절의 능력치 판정: 부문 고르기, 점수와 상, 상 효과, 관객 손님, 작년과 비교 출품 준비 플래그(`festival.prepFlag`)가 있으면 점수 + `prepBonus`, 판정 뒤 플래그를 지움(2026-11-24) | `balance.json` `festival` | 축제 결과 | 7 |
| ProgressionSystem | 연령 단계, 장소 해금, 특성, 해마다 새 역할(10·12·14·16·17세), 옷장(작아진 옷 정리, 옷 고르기·사춘기 거절·딸에게 맡기기) | `balance.json` `stages`·`wardrobe`, LocationDef, TraitDef, OutfitDef | 달력(연령 단계), 월드(해금 장소), 특성, 옷장·입은 옷 | 5·6·8·8-1 |
| EndingSystem | 자격 판정, 열린 목록, **등급 판정(규칙 9-2: 엔딩표 `grade`로 1~3단계 — `conditions`(여러 조건 함께, 2026-12-09) 또는 예전 `by`·`steps`, 고를 때 다회차 기록에 가장 높은 등급)**, 선택, 등록, 회고 6단계(엔딩 CG → 앨범 몽타주 → 손님 후일담 → 키 재기 마지막 줄 → 딸의 편지(이벤트표 `letter` + `ending.letterOpeners`·`letterClosings`, 2026-12-09) → 부모의 마지막 대사), 못 연 엔딩의 힌트(가장 먼 조건부터 `hint.maxLines`개, 숫자 자세히면 지금 값 / 필요 값), ‘처음 보는 엔딩’ 표시, 고를 때 딸의 특성 기록·추억 포인트·끝낸 회차 수·그 회차의 앨범·일기·요약을 다회차 기록에 더함 | EndingDef | MetaProgress | 9 |
| **PerkSystem**(새, 2026-11-20) | 시작 혜택: 열린 혜택 목록(다회차 기록으로 판정), 고른 혜택의 비용 합 검사, 새 게임 직후 시작 효과 적용, 켠 혜택 기록. 회차 내 배율은 활동 성장(ActivityResolver)과 가게 수입(EconomySystem)이 공통 보정 목록(특성 + 켠 혜택)에서 읽는다 | PerkDef, `balance.json` `perks` | GameState.Perks, 효과가 바꾸는 상태 | 11 |
| HintSystem | 조건 Describe()로 힌트. ‘가까워진 엔딩’(열린 엔딩 + 조건 충족 비율 높은 2개)은 청년기부터 | EndingDef, GuestDef | — | 10 |
| SaveSystem | 자동·수동 저장(10칸), 엔딩 직전 저장. 칸마다 썸네일·메모, 하루 진행 중 저장 불가 | — | 저장 파일 | 11 |
| **ShopDecorSystem**(새) | 정산 때 가게 장식 갱신: 계절 상품 교체, 친밀도 3 손님의 선물 진열(선반 5칸, 넘치면 친밀도 높은 순), 해마다 키 재기 표시(오프닝 9세 첫 줄, 엔딩 18세 마지막 줄), 평판 단계별 간판 별·진열장 3단계, 축제 트로피, 가게 꾸미기 | DecorDef, 손님 관계, 가게, 달력 | ShopDecor | 12 |
| **BubbleSystem**(새) | 메인·스케줄·상태의 딸 한마디: 조건이 맞는 대사 중 우선순위 높고 최근 `bubble.cooldown`(8)턴 안에 쓰지 않은 것. `once` 한마디(기억 콜백)는 회차에 한 번. 기억 콜백·능력치 상한 안내 포함, 사춘기엔 빈도 감소 | BubbleDef | 한마디 최근 사용 기록 | 12 |
| **HighlightPicker**(새) | 이번 턴의 TurnReport를 만들고(최근 몇 턴 보관), 정산 3줄: 엔딩 열림 > 평판 단계 상승 > 새 손님 > 처음 오른 숙련 단계 > 처음 넘은 능력치 100 단위 > 가장 많이 오른 능력치(나이대별 변형, 직전 턴과 다른 문장) > 돈 변화(평소와 다를 때만) 순 상위 3개를 부모의 일기 문장으로 만들어 Diary에 저장. 계절 마무리 그림도 고름. 딸 생일 계절이면 Album에 사진 한 장 | TurnReport, SeasonDef, `balance.json` `highlight` | TurnReport, Diary, Album | 12 |
| **AppearanceResolver**(새, 표현 계층) | 딸 그림 조합: 연령 베이스 + 입은 옷(기본은 계절 평상복, 옷장·행사에 따라 바뀜) + 표정(장면 지정 → 피로 80 이상 ‘지침’ → 기분). 딸의 방 소품(가장 높은 능력치), 생일 앨범 스냅샷 | OutfitDef, 딸 상태, 달력 | — (레이어 id 목록을 돌려줌) | 5·12 |
| TurnController(바뀜) | 위 순서대로 부름. 다회차 ‘이사 후 1년 건너뛰기’(첫 4턴을 기본 일정으로 자동 진행), 본 이벤트 자동 넘김 설정 | — | — | 11 |

실행 연출(표현 계층)은 활동마다 처음 3회와 숙련이 오르는 회차만 컷을 보여 주고, 그 뒤엔 ‘결과만 보기’가 기본이다. 몇 번 봤는지는 `Child.ActivityRuns`를 읽는다.

난수는 시드를 받는 하나의 난수 생성기를 GameState에 두고 모든 시스템이 그것만 쓴다(테스트 재현과 세이브 일관성).

## Unity 구성

저장소 최상위 폴더가 Unity 프로젝트다. 데이터 원본은 `data/`에 그대로 두고, 게임 빌드 때 함께 넣는다(빌드 단계는 M5에서 만든다).

렌더 파이프라인은 **URP**(Universal Render Pipeline, 2D 렌더러)를 쓴다(2026-11-04, Unity 6에서 Built-in이 지원 중단되어 바꿈). 패키지는 에디터에 들어 있는 `com.unity.render-pipelines.universal` 17.6.0이다. 설정 파일 `Assets/Settings/URP-2D.asset`(파이프라인)과 `Assets/Settings/URP-2D-Renderer.asset`(2D 렌더러)은 장면 만들기 도구가 없으면 만들고 프로젝트 기본값으로 연결한다. 저녁 등불·요괴 손님의 빛 같은 효과는 이후 2D 조명으로 붙인다.

계층마다 어셈블리 정의(asmdef)를 두어 계층 규칙을 컴파일러가 강제한다. 표현 계층을 뺀 나머지는 UnityEngine을 참조하지 못하게 막는다(`noEngineReferences`).

| 폴더 (`Assets/Scripts/`) | 어셈블리 | 계층 | 참조 가능 |
| --- | --- | --- | --- |
| `Definitions/` | MysteryShop.Definitions | 정의 | Newtonsoft.Json |
| `State/` | MysteryShop.State | 상태 | 없음 |
| `Common/` | MysteryShop.Common | 공통 | 정의, 상태 |
| `Rules/` | MysteryShop.Rules | 규칙(TurnController, 시스템, 텍스트 실행 경로 `DebugTextRunner`) | 정의, 상태, 공통 |
| `Presentation/` | MysteryShop.Presentation | 표현(화면 진행 `GameSession`, 게임을 켜는 곳 `GameScreen`, UI Toolkit 화면 `UI/`) | 정의, 상태, 공통, 규칙, UnityEngine |
| `Editor/` | MysteryShop.Editor | 개발 도구(메뉴, 명령줄 실행, 장면 만들기) | 전부 |

테스트는 `Assets/Tests/`에 둔다.

표현 계층은 두 부분으로 나눈다. `GameSession`은 Unity를 모르는 화면 진행 담당(새 게임, 배치, 턴 진행, 선택지 대기, 저장·불러오기, 엔딩)이라 EditMode 테스트로 1회차 완주를 확인한다. 화면은 `GameSession`의 상태를 그리고 버튼 입력만 넘긴다.

정식 화면은 **UI Toolkit**으로 만든다(2026-11-04 결정, 화면 구성은 `08-ui.md`). 모든 화면은 UI Toolkit(`UI/MainView`)이 그린다. 예전 임시 IMGUI 화면은 M8에서 다 옮긴 뒤 쓰이지 않아 2026-12-14 코드 정리 때 지웠고, `GameScreen`은 데이터 묶음을 읽어 `GameSession`을 만드는 일과 데이터 읽기 실패 안내만 맡는다.

| 파일 | 내용 |
| --- | --- |
| `Assets/UI/GameTheme.tss` | 테마. Unity 기본 런타임 테마를 불러온다 |
| `Assets/UI/Game.uss` | 색·글자 크기·여백 같은 공통 모양(웹의 CSS와 같은 역할). 색을 바꾸려면 이 파일 맨 위의 색 이름표를 고친다 |
| `Assets/UI/GamePanel.asset` | 화면 크기 설정. 기준 1920 × 1080, 창 크기가 달라도 비율을 지킨다. 장면 만들기 도구가 만든다 |
| `Presentation/UI/MainView.cs` | 메인(일정 짜기) 화면 |
| `Presentation/UI/Ui.cs` | 화면 조각을 만드는 작은 도우미(라벨, 버튼, 막대) |
| `Presentation/CharacterArt.cs`, `Assets/Art/CharacterArt.asset` | 캐릭터 스탠딩 그림 목록과 고르기(딸: 나이대·의상·계절 옷, 손님: id). 장면 만들기 도구가 `Assets/Art/Characters/`의 그림을 모아 채운다(`06-art.md`) |

글꼴은 `Assets/Fonts/`의 파일을 쓴다(2026-11-14, `08-ui.md` 5-2). 장면 만들기 도구가 쓰임별 글꼴 묶음(영어 주 글꼴 + 한글 대체 글꼴)을 `Assets/Fonts/UiFont_<쓰임>.asset`으로 만들고, 공통 모양 파일(`Game.uss`)이 모양 이름(`font-bold`·`font-title`·`font-read`)으로 고른다. 턴 진행 중 선택지는 규칙 계층이 `IDecisionMaker.Choose`를 동기로 부르므로, 화면에서는 턴을 작업 스레드에서 돌리고 선택지가 나오면 그 스레드가 플레이어의 클릭을 기다린다.

저장(`SaveStore`)은 규칙 계층에 있고 GameState를 JSON으로 통째로 쓴다. 저장 칸은 `auto`(턴 시작), `ending`(엔딩 선택 직전), `manual1`~`manual10`이고, MetaProgress는 `meta.json`에 따로 쓴다. 불러온 GameState의 턴이 마지막 턴을 넘었으면 TurnController가 엔딩 선택 단계로 시작한다. 부모 대화를 한 턴은 `World.TalkedTurn`, 새 게임 설정(부모·아이 이름)은 `GameState.Profile`에 둔다. 저장 파일에는 형식 버전(`Version`, 지금 1)이 있다: 상태에 칸만 더한 것은 버전을 올리지 않고(없는 칸은 기본값), 칸 이름·뜻이 바뀌면 1 올리고 예전 버전을 고치는 단계를 `SaveStore.Migrations`에 더한다. 이 게임보다 새 버전이 쓴 칸은 불러오지 않는다(2026-11-28). 파일은 임시 파일(`*.tmp`)에 먼저 다 쓴 뒤 바꿔 끼워서, 쓰는 중에 게임이 꺼져도 앞선 저장이 남는다. `meta.json`이 깨져 읽을 수 없으면 `meta.json.bad`로 옮겨 두고 빈 기록으로 시작한다(2026-12-14, `04` 253).

규칙 계층의 시스템은 서로 부르지 않는다. TurnController가 턴 흐름 순서대로 각 시스템을 부르고, 각 시스템은 결과를 이벤트 버스로 알린다(`Rules/RuleMessages.cs`). 계획 단계의 일정(`SchedulePlan`)은 세이브하지 않고, 다음 턴에 넘어가는 앓아눕기 고정과 AP 감소만 GameState(`World.LockedSlot`, `World.PendingApPenalty`)에 둔다. 숙련 승급용 실행 횟수는 `Child.ActivityRuns`에 따로 센다.

이벤트·의뢰의 선택지는 `IDecisionMaker`(규칙 계층의 인터페이스)가 고른다. 화면(M5)·텍스트 실행·테스트가 각자 구현을 TurnController에 넘기므로 규칙 계층은 누가 고르는지 모른다. 텍스트 실행과 테스트의 기본값은 "고를 수 있는 첫 선택지"다. 이벤트의 반복 판정용 마지막 재생 턴은 `World.EventLastTurn`에 둔다. 의뢰함은 `World.OpenRequests`(의뢰 id, 손님, 접수 턴)이고, 딸에게 맡기는 활동은 일정 칸(`Placement.Target`)에 대상 의뢰 id를 담는다.

확인 명령과 사용 방법은 `README.md`에 적는다.
