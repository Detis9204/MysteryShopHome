# 03. 데이터 형식

새 콘텐츠는 코드를 고치지 않고 데이터만 추가해서 만든다. 저장 형식은 엔진과 무관한 JSON(UTF-8)이고, 조건·효과는 기획자가 표에 적기 쉬운 한 줄 문자열로 쓴다. 로더가 문자열을 객체로 바꾼다.

## 문법

- **조건**: `타입:대상 연산자 값`. `&` = 모두(All), `|` = 하나라도(Any), `!` = 부정(Not), 괄호로 묶음. 우선순위는 `!` > `&` > `|`.
- **효과**: `타입:대상±값`을 `;`로 이어 쓰고, 적힌 순서대로 적용.
- 빈 문자열 조건은 "항상 참", 빈 문자열 효과는 "아무것도 안 함".
- 능력치·게이지·성향 이름은 데이터의 `id`(영문) 또는 표시 이름(한글) 둘 다 허용한다. 로더가 id로 통일한다.

```
조건: stat:appraisal>=120 & (guest:dokkaebi>=3 | trait:regular_darling) & !flag:ev_dokkaebi_3_seen
효과: guest:dokkaebi+3; stat:appraisal+5; memory:ev_dokkaebi_3
```

## ICondition

| 타입 | 표기 | 뜻 | 힌트 문구 예 |
| --- | --- | --- | --- |
| StatAtLeast / StatAtMost | `stat:intellect>=200`, `stat:intellect<=100` | 능력치 이상·이하 | 지성이 조금만 더 있으면 돼요 / 꽤 더 필요해요 / 아직 한참 모자라요(지금÷필요, `hint.levels`) |
| StatHighest | `top:sensitivity` | 성장 능력치 중 최고 | 감성을 가장 잘 키워 주세요 |
| GaugeRange | `gauge:fatigue>=80` | 피로·기분·유대 | 더 많은 시간을 함께 보내요 |
| TendencyRange | `tend:extrovert>=5` | 성향 축 | 지금보다 조금 더 바깥을 좋아하는 아이라면 어울려요(남은 칸이 `hint.tendencyFar` 이상이면 ‘훨씬’) |
| GrowingPainIs | `pain:sulky` / `pain:any` | 성장통 상태(그 종류 / 무엇이든) | 요즘 토라져 있어요 |
| AgeStageIs | `age:teen` | 연령 단계(child·teen·young) | 사춘기가 되면 열려요 |
| TurnIn | `turn:17-28`, `season:autumn` | 턴 범위·계절 | 가을에 열려요 |
| FlagSet | `flag:ev_x_seen` | 플래그 있음 | (선행 이벤트)를 먼저 겪어요 |
| CounterAtLeast | `count:shop>=10` | 누적 횟수 | 가게 일을 더 해 봐요 |
| MasteryAtLeast | `mastery:craft>=2` | 활동 숙련 단계 | 공예에 더 익숙해져요 |
| IntimacyAtLeast | `guest:dokkaebi>=3` | 손님 친밀도 단계 | 도깨비와 더 친해져요 (지금 2단계 / 3단계) |
| ReputationAtLeast | `rep>=3` | 평판 단계 | 가게가 더 알려져야 해요 |
| HasTrait | `trait:night_walker` | 특성 보유 | ‘밤 산책꾼’이 되어야 해요 |
| MoodIs | `mood:good` | 기분 단계(good·normal·low) | 기분이 좋을 때 열려요 |
| MoneyAtLeast | `money>=50` | 보유 금액 | (힌트 없음) |
| MetaSet | `meta:end_appraiser`, `meta:daydreamer` | 다회차 기록(본 엔딩·다회차 해금·기록된 특성) | 다른 결말을 보면 열려요 |
| RunsAtLeast | `runs>=2` | 끝낸 회차 수(엔딩을 고른 횟수, 2026-11-20) | 이야기를 더 끝내 보면 열려요 |
| Chance | `chance:30` | 확률(%) | (힌트 없음) |
| BirthdaySeason | `birthday:parent`, `birthday:child` | 지금 계절이 부모·딸의 생일 계절(새 게임 설정) | 생일에 열려요 |
| MemoryHas | `mem:ev_park_cat` | 그 기억 태그가 남아 있음(기억 콜백 한마디) | 먼저 겪어야 할 일이 있어요 |

## IEffect

| 타입 | 표기 | 규칙 |
| --- | --- | --- |
| ModifyStat | `stat:sensitivity+5` | 고정값. 연령 상한에서 멈춤 |
| ModifyGauge | `gauge:fatigue+10` | 피로·유대 0~100, 기분 −2~+2 |
| StartGrowingPain / ClearGrowingPain | `pain:sulky` / `pain:clear` | 성장통 상태 시작(이미 있으면 무시) / 타이르기로 풀기(풀리면 그 종류의 `resolveEffects`, 규칙 3-1) |
| ShiftTendency | `tend:extrovert+2` | −10~+10. 축 이름 `center`는 ‘가장 치우친 축을 0 쪽으로’(예: 타이르기 `tend:center-1`) |
| AddMoney | `money-20` | 결과가 0 미만이면 적용하지 않고 경고(구매는 조건으로 먼저 막음) |
| AddItem | `item:gift_tea+1` | 음수면 소모. 의상 아이템(`category` outfit)을 얻으면 소지품 대신 옷장에 그 복장이 들어간다(이미 있으면 그대로, 2026-11-26) |
| AddIntimacy | `guest:dokkaebi+2` | 포인트. 단계가 오르면 해당 단계 에피소드를 자동 예약 |
| AddReputation | `rep+1` | 포인트. 단계 상승 시 새 손님 후보 추가 |
| SetFlag | `flag:ev_x_seen`, `!flag:ev_x` | 접두어 필수 |
| AddCount | `count:count_x+1` | 활동 실행 시 `count:<활동id>`와 `count:<분류>`(learn·shop·job·outing·relax·request)는 자동 +1. 활동 id와 분류 이름은 서로 겹치지 않게 짓는다(검사기가 오류로 알림) |
| GrantTrait | `trait:regular_darling` | 중복 무시 |
| UnlockLocation | `loc:forest` | 중복 무시 |
| ScheduleEvent | `queue:ev_x` | 다음 정산에 예약 |
| AddMemory | `memory:ev_x` | 엔딩 회고용 기억 태그. 그때의 연령 단계를 함께 기록 |
| LockSlot | `lock:rest` | 다음 턴 아침 시간대 전체를 그 활동으로 고정(앓아눕기) |

활동의 주 능력치는 효과가 아니라 성장 공식(규칙 1)으로 계산하고, 부 능력치는 활동표의 범위에서 무작위로 정한다. 다회차 기록(meta)은 EndingSystem만 쓴다(엔딩 갤러리, 손님 도감, 기록된 특성, 추억 포인트, 끝낸 회차 수, 지난 회차 기록). 지난 회차 기록에 남길 능력치 상위 개수는 `balance.json` `archive.topStats`. 시작 혜택의 시작 효과는 새 게임 직후 PerkSystem이 한 번 적용한다.

## 힌트 생성 규칙

- 아직 못 채운 조건 중 목표에 가장 가까운 것 하나만 보여준다. 단 엔딩 힌트(진로 상담의 닫힘 줄·‘가까워진 엔딩’)는 가장 먼 것부터 최대 `hint.maxLines`개(2026-12-09 기본안, `01` 규칙 9). 이때 능력치·성향·친밀도·관리 게이지 조건은 모자란 비율과 ‘지금 값 / 필요 값’ 숫자 설명을 따로 낸다.
- 숫자는 기본으로 보여주지 않는다. ‘숫자 자세히’를 켜면 숫자 설명을 쓴다.
- **설명 두 가지 (2026-11-24 확정)**: 조건과 효과는 각각 **말로 된 설명**과 **숫자 설명**을 낸다. 조건: 말 ‘지성이 조금 더 필요해요’ / 숫자 ‘지성 200 이상’. 효과: 말 ‘지성이 올라요’ / 숫자 ‘지성 +5’. 여러 개는 ‘ · ’로 잇는다. 플래그·누적 횟수·이벤트 예약·기억 태그처럼 화면에 보일 필요가 없는 것은 두 설명 모두 비운다. 화면은 ‘숫자 자세히’가 꺼져 있으면 말, 켜져 있으면 숫자를 쓴다(시장 물건 효과, 엔딩·시작 혜택의 잠긴 힌트).
- 표의 `hint` 열을 채우면 자동 문구보다 우선한다.
- Not, Chance, MoneyAtLeast는 힌트에서 제외한다.

## 데이터 묶음 (2026-11-26 사용자 확정)

| 폴더 | 내용 | 쓰는 곳 |
| --- | --- | --- |
| `data/prototype/` | 프로토타입 범위(1년 4턴, 손님 3명). 작고 고정된 묶음 | EditMode 테스트, 텍스트 실행, 검증(`tools/verify.ps1`) |
| `data/full/` | 정식 1차(36턴). 프로토타입을 복사해 시작하고 콘텐츠를 여기에 늘린다 | 게임(기본, 2026-11-28부터), 검증의 데이터 검사·36턴 완주 테스트·정식 텍스트 실행 |

- 두 묶음은 같은 표 형식·같은 검사 규칙을 쓴다. `balance.json`의 `prototype` 묶음 이름은 그대로 두고(`turns`·`intimacyMaxLevel`·`seasons`·`startAge`), 정식 묶음에서는 `turns` 36, `intimacyMaxLevel` 5.
- 게임이 읽는 묶음은 장면의 `GameScreen.DataSet`으로 고른다. 정식 1차 콘텐츠를 다 넣어 2026-11-28부터 기본이 `full`이다. 저장·갤러리는 묶음마다 따로 둔다(`saves_full`, 프로토타입은 예전 `saves`) — 엔딩·이벤트 id가 달라 섞이면 읽을 수 없기 때문. 빌드는 두 묶음을 모두 `StreamingAssets/<묶음>`에 복사한다.

## 능력치 id (2026-11-21 사용자 확정)

프로토타입 능력치표(`stats.json`)에는 stamina(체력)·intellect(지성)·social(사교)·appraisal(감정안)과 게이지 fatigue(피로)·bond(유대)가 있다. 정식 1차에 더할 능력치 id는 **sensitivity(감성)·dexterity(손재주)·inspiration(영감)**으로 정했다(감성은 처음 sensibility로 전해졌다가 이 문서의 예와 같게 sensitivity로 통일). 2026-11-26 `data/full/stats.json`에 넣었다(감성·손재주는 basic, 영감은 shop 묶음, 상한은 다른 능력치와 같은 200/350/500). 감성 200 재능 줄도 `data/full/balance.json`에 있다. 능력치 id를 쓰는 그림 이름(딸의 방 소품 `prop_room_<id>`)도 이 id를 따른다.

## 데이터 표 15종 (2026-11-11에 4종, 2026-11-20에 시작 혜택표 추가)

모든 표의 첫 열은 영문 소문자 `id`이고, 다른 표는 id로만 참조한다. [C] = 조건 문자열, [E] = 효과 문자열.

| 파일 | 열 |
| --- | --- |
| `stats.json` | id, name, group(basic·shop·mystic·gauge), min, max, cap{child,teen,young}, order, display(graph·bar: 상태 화면에서 칠각형 그래프에 넣을지 막대로 보일지) |
| `activities.json` | id, name, category(learn·shop·job·parttime·outing·relax·request, learn = 배움, relax = 쉼, job = 손님 돕기 아르바이트, parttime = 바깥 아르바이트(사춘기부터, 열림은 `unlock`), request = 의뢰 맡기기), ap, bands(morning·afternoon·dusk 중 넣을 수 있는 시간대), cost(1회 배치당 수업료), wage(1회 배치당 수당), primary{stat,amount}, secondary{stat,min,max}(없으면 null), decrease[{stat,amount}], fatigue, unlock[C], masteryThresholds, drawsGuest, location, cut, effects[E](1회마다 성장 계산 뒤에 적용, 예: 손님 돕기의 `guest:halmeoni+2`), targets(배치할 때 대상을 고르는 활동이면 그 종류: `request` = 의뢰함의 의뢰, 아니면 null), card(카드 그림 이름), summary(말로 된 짧은 설명, 예 ‘지성이 올라요’), tend(그 활동이 미는 성향, 예 `extrovert+1`, 여러 개는 쉼표, 없으면 빈칸. 턴 끝에 축마다 합의 부호로 1칸, 규칙 6). primary가 null이면 주 능력치 성장 없음 |
| `guests.json` | id, name, kind(human·beastfolk·yokai·special), visit[C], weight, likes, episodes[레벨별 이벤트 id], standing, gift(친밀도 3에서 주는 선물의 장식 id, `decor` 표), afterword(엔딩 회고의 손님 후일담 한 줄), meetAt(처음 만날 수 있는 외출 장소 id, 장소표. 없으면 외출로는 만나지 않음, 2026-12-09, 규칙 4) |
| `requests.json` | id, guest, appear[C], reward(보상 금액), deadline(접수 후 부모가 해결하기까지 턴 수), growth[E](딸이 해냈을 때의 기본 성장), lines, choices[{text, condition[C], effects[E], tag}] (선택지 = 딸이 해내는 방식, 기본 보너스 위에 더해짐. `tag`는 화면에 붙일 표시: 능력치 id 또는 null) |
| `events.json` | id, kind(seasonal·guest·growth·daily·age·role·talk, role = 새 역할, talk = 부모 대화 풀), timing(during·after·plan·opening·ending, plan = 계획 단계 시작의 부모 대화, opening = 새 게임 첫 턴 전 ‘이사 온 날’, ending = 회고의 ‘떠나는 날’. opening·ending은 선택지를 둘 수 없음), condition[C], forced(true면 턴당 개수에 세지 않고 정산 후 가장 먼저 재생), priority, repeat(once·cooldown n), carryOver, speaker(대사 창에 세울 손님 id. 없으면 null = 서술 문장이라 대사 창에 이름표를 달지 않음, 서술 안의 딸 말은 따옴표로 씀), speakerFace(그 장면에서 세운 손님의 표정. `presentation.guestFaces`의 이름, 비우면 normal. `speaker`가 있을 때만, 2026-11-20), crisis(손님 위기 에피소드면 true), lines, choices[{text, condition[C], effects[E], tag}](`tag`: 능력치 id면 ‘○○ 충족·부족’, `glad`면 반가운 대답 = 딸의 표정만 바뀜), effects[E], memory, cg, letter(기억을 남기는 이벤트의 편지 문장, 딸이 18세에 돌아보는 한두 문장. `{parent}`·`{child}` 변수 가능, 없으면 null 또는 칸 생략. 회고 ⑤ 딸의 편지가 쓴다, 2026-12-09), outfit(그 장면 동안만 딸에게 보여 줄 옷. 복장 id에서 연령 단계 앞머리를 뗀 이름(예 `event_hanbok`, `uniform`, `sleep`)이고 지금 단계의 `<단계>_<이름>` 복장을 쓴다. 그 단계에 없으면 입은 옷 그대로. 입은 옷 상태는 바뀌지 않음. null 가능, 2026-11-26) |
| `items.json` | id, name, category(outfit·gift·decor·service, outfit = 의상, decor = 가게 꾸미기(한 번만), service = 준비·서비스(사는 즉시 쓰고 소지품에 남지 않음, 여러 번 살 수 있음, 2026-11-24)), price, sell[C](시장에 나오는 조건. null이면 시장에 나오지 않고 효과 `item:`으로만 얻는다 — 손님 선물 옷, 2026-11-26), use[E](선물은 줄 때, 가게 꾸미기·서비스는 사는 즉시 적용), likedBy, outfit(의상이면 `outfits` id, 아니면 null) |
| `traits.json` | id, name, gain[C], modifier{type,target,value}, description. modifier.type은 `activity_bonus`(target = 활동 id 또는 분류, 주 능력치 상승량 × (1 + value)) 또는 `shop_income`(target 비움, 정산의 가게 고정 수입 × (1 + value), 반올림) |
| `perks.json`(새, 2026-11-20) | 시작 혜택(규칙 11): id, name, description, unlock[C](`meta:`·`runs>=`만, 비우면 처음부터 열림), hint(잠겼을 때 보일 말, 비우면 조건 Describe), cost(추억 포인트, 0 이상), start[E](새 게임 직후 한 번, 비워도 됨), modifier(특성과 같은 모양, 회차 내내, null 가능) |
| `locations.json` | id, name, unlock[C], randomEvents(활동 중 무작위 이벤트), duskEvents(저녁에 넣은 외출 = 저녁 산책 때만 굴리는 목록, 비우면 randomEvents를 씀) |
| `endings.json` | id, name, group(stat·guest·special·default), requires[C], childWish[C], order, hidden, hint, cg, epilogue, dream(청년기 진입 때 딸이 말하는 꿈 한 줄. 대사의 `{dream}`이 가장 가까운 엔딩의 이 줄로 바뀜, 비우면 후보에서 빠짐, 규칙 10), grade(등급, 없으면 언제나 1단계, 규칙 9-2: `{ "conditions": [2단계 조건[C], 3단계 조건[C]] }`(여러 조건 함께, 2026-12-09, 정식 데이터) 또는 예전 `{ "by": "stat:<id>" 또는 "gauge:<id>", "steps": [2단계 기준, 3단계 기준] }`. 둘을 같이 쓰지 않는다), epilogueByGrade(단계별 엔딩 한 줄 목록의 목록 `[[1단계], [2단계], [3단계]]`, 없으면 `epilogue`) |
| `flags.json` | prefix, meaning, usedBy |
| `decor.json`(새) | id, kind(season·gift·showcase·special·trophy·custom = 계절 상품·손님 선물·진열장·특별한 날·트로피·가게 꾸미기), slot(top·middle·showcase·wall = 선반 위칸·선반 가운데칸·진열장·벽), condition[C](보일 때), image, order(같은 칸 안의 표시 순서) — 25 안팎 |
| `outfits.json`(새) | id, name(옷장·시장에 보일 이름, 2026-11-26. 시장 옷은 아이템 이름과 같게), stage(child·teen·young), kind(casual·work·outing·event·sleep·uniform = 계절 평상복·가게 작업복·외출복·행사복·잠옷·교복), season(평상복이면 spring·summer·autumn·winter, 아니면 null), source(default 또는 아이템 id), modifier(외출복만, 입고 있는 동안 회차 내 배율. 특성표 `modifier`와 같은 모양, null 가능, 2026-11-24에 예전 `effects` 칸을 바꿈), image — 38 안팎 |
| `bubbles.json`(새) | id, screen(main·schedule·status), condition[C](기억 태그 조건 `mem:` 포함), priority, face(표정 id), text, once(true면 회차에 한 번만, 기억 콜백 한마디, 2026-12-09, 없으면 false) — 100 안팎 |
| `seasons.json`(새, 4종 모두 M7에 추가) | id(spring·summer·autumn·winter), name, tint{color, opacity}(화면 색 보정), particle(petal·light·leaf·snow), window{day, dusk}(창밖 그림), wrapUp{child, teen, young}(계절 마무리 그림), bgm — 4 |

`lines`는 프로토타입용 인라인 대사다. 정식 버전에서는 대사 파일 id로 바꾼다.

플래그 접두어: `ev_`(이벤트 경험), `ch_`(손님), `trait_`(특성), `end_`(엔딩 판정), `count_`(누적), `meta_`(다회차).

## 로더 검사 (게임 시작 전)

- 오류: `ui`의 `shopName`·`defaultChildName`이 비었거나 `lines`에 빠진 칸이 있음, `ui.names`에 표가 쓰는 분류·종류의 이름이 없음, `ui.guestGroups`에 손님 종류가 없거나 두 번 들어 있음, `ui.particles`에 없는 날림 효과이거나 값이 범위 밖, `types`에 없는 물건·복장·장식 종류, `ui.decorSlots`에 없는 장식 칸, `ui.artNames`에 빠진 이름 틀, 알 수 없는 조건·효과 타입, 없는 id 참조, 접두어 없는 플래그, 문법 오류, 부 능력치의 최소가 최대보다 큼, 알 수 없는 시간대 이름, `bands`가 비어 있음, 활동의 `ap`가 넣을 수 있는 어느 시간대의 유년기 한도보다도 큼(열림 조건 `unlock`이 있는 활동은 어느 연령 한도에도 안 들어갈 때만 오류, 2026-12-23), 활동의 `targets`가 null·`request`가 아님, 활동 id가 분류 이름과 겹침, 활동의 `location`이 장소표에 없음, `balance.json` `stages`의 단계 id가 `apByStage`에 없거나 턴 수가 1 미만, 이벤트의 `speaker`가 손님표에 없음, `wardrobe.seasonVariant`의 계절이 `prototype.seasons`에 없음, `standing.daughter`의 나이대가 `stages`에 없거나 배율(`scale`)이 0 이하. (M7에서 더함) 손님의 `gift`가 장식표에 없음, 장식표의 `kind`·`slot`이 정한 이름이 아님, 복장의 `stage`가 `stages`에 없거나 `kind`가 정한 이름이 아님, 평상복인데 `season`이 비었거나 계절표에 없음, 복장의 `source`가 `default`도 아이템 id도 아님, 아이템의 `outfit`이 복장표에 없음, 한마디의 `screen`이 정한 이름이 아님, `prototype.seasons`의 계절이 계절표에 없거나 계절표에만 있음, 선택지 `tag`가 능력치 id도 `glad`도 아님, 이벤트 `timing`이 정한 이름이 아님, 부모 대화(`kind` talk)가 아닌데 `timing` plan이거나 그 반대, opening·ending 이벤트에 선택지가 있음, `mem:`의 대상이 이벤트표에 없음, `hint.nearEndingFrom`·`bubble.quietStages`의 단계가 `stages`에 없음, `skipYear.schedule`이 "시간대:활동" 형식이 아님, `presentation.faces`에 tired·bias·good·normal·low 중 빠진 것이 있음, `wardrobe.refuseStages`·`delegateFrom`의 단계가 `stages`에 없음, 아이템 `category`가 gift·outfit·decor가 아님, 의상인데 `outfit`이 비어 있음. (성향) `tend:` 조건·효과와 활동표 `tend`의 축이 `tendency.axes`에 없음(`center`는 효과에서만 허용), 특성 `modifier.type`이 `activity_bonus`가 아님, `activity_bonus`의 `target`이 활동 id도 분류도 아님. (성장통) `pain:` 조건·효과의 종류가 `growingPains`에 없음(`any`는 조건, `clear`는 효과에서만 허용), `growingPains`의 `maxTurns`가 1 미만. (저녁 산책) 장소의 `duskEvents`에 없는 이벤트, `randomEvents`·`duskEvents`의 이벤트 `timing`이 during이 아님. (돈 쓸 곳) 아이템 `category`가 gift·outfit·decor·service가 아님, 외출복이 아닌 복장에 `modifier`가 있음, `festival.prepFlag`에 플래그 접두어가 없음. (손님 표정) 이벤트의 `speakerFace`가 `presentation.guestFaces`에 없음, `speaker` 없이 `speakerFace`만 있음. (시작 혜택) 혜택의 `unlock`에 `meta:`·`runs>=` 말고 다른 조건이 있음(회차 시작 전이라 판정할 수 없음), `cost`가 0 미만, 보정 `shop_income`에 `target`이 있음, `perks.pointsPerEnding`이 1 미만. (축제) `festival.season`이 계절표에 없음, 부문의 `stat`이 능력치표에 없음, 부문의 `fromStage`·상의 `min` 단계가 `stages`에 없음, 마지막 상에 기준(`min`)이 있음, `cg`의 단계가 `stages`에 없음. (엔딩 등급) `grade.by`가 성장 능력치도 관리 게이지도 아님, `grade.steps`가 2개가 아니거나 오름차순이 아님, `grade`에 `conditions`와 `by`·`steps`를 같이 씀, `grade.conditions`가 2개가 아님(조건 문법은 다른 조건과 같이 검사), `epilogueByGrade`가 있는데 3개가 아님. (장면 옷) 이벤트 `outfit`·`wardrobe.sickOutfit`에 맞는 복장(`<단계>_<이름>`)이 어느 단계에도 없음, 복장의 `name`이 비어 있음. (소리) `sound`의 `music`·`ambience`·`hooks`·`eventCues`가 가리키는 소리가 `cues`에 없음, `music`의 화면 이름이 정한 것이 아님, `ambience`의 계절이 계절표에 없음, `eventCues`의 이벤트가 이벤트표에 없음. (튜토리얼) `tutorial.steps`의 `open`이 활동 분류도 `talk`도 아님, 같은 분류가 두 단계에 있음, `turn`이 1 미만, `guide`가 비어 있음. (화면) `ui.arrowSteps`가 1 이상의 오름차순이 아님, `ui.grade`의 saturation·contrast가 0~2 밖, warm·vignette·grain·uiWarm이 0~1 밖, liftLow·liftHigh가 0 ≤ low < high ≤ 255가 아님, warmColor·vignetteColor가 `#RRGGBB`가 아님. (타이틀 그림, 2026-12-14) `title.arts`에 빈 이름이 있음, 같은 이름이 겹침. (편지·힌트, 2026-12-09) `ending.letterOpeners`의 단계가 `stages`에 없음, `ending.letterClosings`가 비어 있음, `hint.levels`가 비었거나 기준이 큰 것부터가 아니거나 마지막 기준이 0이 아님, `hint.maxLines`가 1 미만. (반복 줄이기·손님 만남, 2026-12-09) `growth.repeatInTurn`이 비었거나 첫 값이 1이 아니거나 0~1 밖, 손님 `meetAt`이 장소표에 없음, `guest.greetYears`·`outingMeetChance`가 0 미만(확률은 100 초과도), `highlight.statLines`의 열쇠가 `<나이대>`·`<능력치 id>.<나이대>`가 아님. 경고: `mem:` 조건을 쓰는 한마디인데 `once`가 아님
- 경고: 어디서도 설정하지 않는 플래그를 조건에서 사용(영원히 열리지 않는 콘텐츠), 어떤 경로로도 큐에 들어가지 않는 이벤트. (편지, 2026-12-09) 기억을 남기는 이벤트(`memory` true)에 `letter`가 비어 있음. (M7에서 더함) 복장표에 나오는 연령 단계의 계절 평상복이 계절 수와 다름, 손님 선물(`gift`)이 정해지지 않은 손님
- 엔딩 중 조건이 비어 있는 기본 엔딩이 정확히 1개인지 확인

## 표 밖의 수치: `balance.json`

성장 배율, 경제 상수, 친밀도·평판 단계 기준, 이벤트 처리 개수 같은 밸런스 수치는 `balance.json` 한 곳에 둔다. 코드에 숫자를 직접 쓰지 않는다.

의뢰 수치는 `request` 묶음에 둔다: 의뢰함 최대 건수(`maxOpen`), 부모가 해결할 때 친밀도(`parentIntimacy`), 딸이 해결할 때 친밀도·평판 보너스(`daughterIntimacy`, `daughterReputation`).

스케줄 수치는 `schedule` 묶음에 둔다: 연령 단계별 시간대 AP 한도(`apByStage`), 남긴 AP 1당 피로 변화(`unusedApFatigue`), 피로가 높을 때 다음 턴 AP 감소(`highFatigueApPenalty`, 기준은 `growth.fatigueThreshold`), 시간대별 손님 종류 가중치(`bands`).

성장 수치는 `growth` 묶음에 둔다(규칙 1): 숙련 배율(`masteryMultipliers`), 기분 배율(`mood`), 피로 기준과 벌점(`fatigueThreshold`·`fatiguePenalty`), 무작위 폭(`randomRange`), 재능표(`talent`), **한 턴 안 같은 활동 배율(`repeatInTurn`, 2026-12-09: [첫 번째, 두 번째, 세 번째부터] = [1.0, 0.7, 0.5], 목록보다 많이 하면 마지막 값)**.

딸의 옷은 `wardrobe` 묶음에 둔다(M9에서 고침): 기본 의상 이름(`defaultOutfit`), 그 계절 평상복 그림이 없을 때 대신 찾을 계절(`seasonVariant`, 동복·하복 두 장 시절의 그림을 쓰기 위함), 골라 준 외출복을 거절할 확률(`refuseStages`: 연령 단계 → %), ‘딸에게 맡기기’가 열리는 단계(`delegateFrom`), 앓아누운 동안 보여 줄 옷(`sickOutfit`, 이벤트표 `outfit`과 같은 이름 규칙, 예 `sleep`, 2026-11-26). 아래는 M8까지의 설명이다: 옷장이 생기기 전 기본 의상(`defaultOutfit`, 예 `casual`)과 계절마다 입는 계절 옷(`seasonVariant`, 예 `{ "summer": "summer", "winter": "winter" }`). 화면은 `daughter_<나이대>_stand_<의상>_<계절 옷>` 그림을 찾고, 없으면 계절 옷을 뺀 이름으로 찾는다(`06-art.md`). **2026-11-11 결정으로 계절 평상복이 4벌이 되므로**, M9에서 `seasonVariant`를 계절마다 자기 계절(`spring`→`spring` …)로 바꾸고, 복장표(`outfits`)가 생기면 이 묶음은 사춘기 거절 확률(`refuseChance`) 같은 옷장 수치만 남긴다. 그 전까지는 지금 그림(동복·하복)으로 돌아간다.

딸 스탠딩을 가게 장면에 놓는 자리는 `standing` 묶음에 둔다: 공통 캔버스의 바닥선 높이(`canvasFloor`, 2300)와 나이대별 자리(`daughter.<나이대>` = `scale` 배율, `centerX` 몸 가운데의 가로 위치, `floorY` 가게 장면 위에서 바닥선까지의 px, `figureTop` 캔버스 높이 대비 머리 위 끝 0~1 — 옷장 카드·새 게임 미리 보기처럼 작은 칸에서 위 빈 곳을 잘라 사람을 크게 보일 때, 2026-12-09). 그림 크기는 캔버스 × `scale`이고, 캔버스 바닥선이 `floorY`에 온다. `floorY`가 장면 높이(992)보다 크면 그만큼 다리가 잘린다. 나이대가 빠져 있으면 예전처럼 300 × 600 자리에 전신을 맞춰 넣는다. 그림 중심 메인 화면(M8, 2026-11-12)부터 `centerX`·`floorY`는 화면 전체(1920 × 1080) 기준이다. 예전 왼쪽 장면 기준 값에 위쪽 막대 높이(88)를 더해 머리 위치·잘리는 높이는 그대로 두고, 가운데를 시안처럼 930으로 옮겼다.

연령 단계는 `stages` 목록에 순서대로 둔다: `{ "id": "child", "turns": 16 }`처럼 단계 id(child·teen·young)와 그 단계의 턴 수. 앞에서부터 턴 수를 더해 지금 턴이 어느 단계인지 정한다. 목록을 넘는 턴은 마지막 단계로 본다. 회차 길이는 `prototype.turns`(프로토타입 4, 본편 36)이고 나이는 `prototype.startAge`에서 계절 수(`prototype.seasons`)만큼 턴이 지날 때마다 1 오른다.

저장 수치는 `save` 묶음에 둔다: 수동 저장 칸 수(`manualSlots`, 10).

2026-11-11 결정으로 더하는 묶음(모두 `[조정값]`, 들어가는 마일스톤에서 만든다):

| 묶음 | 값 | 기본안 |
| --- | --- | --- |
| `guest` | 응대 장면 턴당 최대(`scenesPerTurn`), 선물을 주는 친밀도 단계(`giftLevel`), 가게 선반 칸 수(`giftShelf`), 같은 손님에게 한 턴에 줄 수 있는 선물 개수(`giftPerTurn`, 0이면 제한 없음, 2026-12-22), 인사 방문이 오는 햇수(`greetYears`, 0이면 없음, 2026-12-09), 외출 장소에서 처음 만날 확률 %(`outingMeetChance`, 2026-12-09) | 2, 3, 5, 2, 30 |
| `conversation` | 대화 3종의 효과(`effects`: praise·scold·listen → 효과 문자열, 예전에는 묶음 바로 아래에 있었음), 대화 발생 목표(`targetMin`·`targetMax`, 데이터를 쓸 때의 기준), 대화 없이 기다리는 최대 턴(`maxGap`) | 18, 24, 2 |
| `sound` | 소리 자리(2026-11-28, `08` 5-3): 기본 음량(`musicVolume`·`effectsVolume`, 0~100), 파일 폴더(`folder`, Resources 아래), 소리 이름 → 파일 이름(`cues`), 화면 → 음악 소리(`music`: title·planning·running·report·ending·retrospective·gallery·slots·event·festival), 계절 → 환경음(`ambience`), 화면 동작 → 효과음(`hooks`: button·gift), 이벤트 id → 효과음(`eventCues`). 없으면(null) 소리 없이 | 70, 80, Audio |
| `title` | 타이틀 그림 돌려쓰기(2026-12-14, `04` 236): 돌려쓸 그림 이름 목록(`arts`, `Assets/Art/Screens`의 파일 이름). 켤 때마다 하나를 무작위로 고르되 바로 전 그림(meta.json `LastTitleArt`)은 빼고, 한 장이면 그 그림, null·빈 목록이면 `cg_title` | cg_title_front, cg_title_counter, cg_title_night, cg_title_snow |
| `presentation` | 메인 화면 딸의 작은 움직임(`motion`: 숨 크기 `breathAmount`·길이 `breathSeconds`, 기울기 `swayDegrees`·`swaySeconds`, 깜빡임 간격 `blinkMinSeconds`~`blinkMaxSeconds`·길이 `blinkSeconds`, 묶음이 없으면 움직이지 않음, 2026-12-22), 활동 컷을 보여 주는 횟수(`cutTimes`), 결과 알림이 떠 있는 초(`toastSeconds`), 스케줄 카드가 ‘많이 피곤해요’라고 적는 피로 경계(`tiredFatigue`, 1 이상, 2026-12-14), 대사가 한 자씩 나오는 빠르기(`textSpeed`, 초당 글자 수, 0이면 한꺼번에, 2026-11-28), 스케줄 표정의 편중 기준(`biasShare`: 한 분류가 AP의 이 비율 이상), 스케줄 표정(`faces`: tired·bias·good·normal·low → 표정 id, 다섯 개 모두 있어야 함), 상태 화면 피로·유대의 말(`gaugeWords`: 게이지 id → [{min, word}] 낮은 값부터, 2026-12-01) | 3, 2, 40, 0.66, 지침·고민·웃음·기본·슬픔 가족 앨범 사진 한 장에 놓는 가게 장식 개수 `photoDecorMax`(0 이상, `04` 272, 고르는 순서는 `types.decorKinds`의 `seasonal`을 맨 뒤로). |
| `bubble` | 같은 한마디를 다시 쓰기까지 턴(`cooldown`), 말수가 줄어드는 단계의 한마디 확률(`quietStages`: 단계 → %, 없는 단계는 100) | 8(2026-12-09에 4에서 늘림), `{ "teen": 50 }` |
| `crisis` | 턴당 위기 에피소드(`perTurn`), 같은 손님 화 사이 최소 턴(`gap`), 청년기에만 나오는 화(`youngOnlyFrom`) | 1, 3, 5 |
| `highlight` | 정산 요약 줄 수(`lines`), 보관할 최근 턴 보고 수(`keepReports`), 일기 문장 틀(`templates`: ending·reputation·newGuest·stat·moneyUp·moneyDown, `{child}`·`{name}`·`{level}`·`{before}`·`{after}`, 조사가 붙은 `{subject}`(지성이)·`{with}`(할머니와)를 바꿔 넣음. 2026-12-09에 더함: `masteryUp`(`{activity}`·`{level}`), `statMilestone`(`{name}`·`{subject}`·`{value}`)), 능력치 줄 변형(`statLines`: 열쇠 `<나이대>` 또는 `<능력치 id>.<나이대>` → 문장 목록, 같은 변수), 돈 줄을 쓰는 기준(`moneyUnusual`: 지난 보고 평균 변화와의 차이) | 3, 4, 나이대마다 4줄, 30 |
| `hint` | ‘가까워진 엔딩’이 보이기 시작하는 단계(`nearEndingFrom`), 보여 줄 개수(`nearEndingCount`). (2026-12-09) 능력치 힌트 단계(`levels`: `{ "atLeast": 지금÷필요, "text": 문구 }`를 큰 기준부터, 마지막은 0), 닫힘 줄에 보일 조건 수(`maxLines`), 성향 힌트가 ‘훨씬’이 되는 남은 칸(`tendencyFar`) | young, 2, 0.8·0.5·0, 2, 5 |
| `ui` | 화면 표시 수치(2026-12-04, `08` 4-3): 스케줄 효과 화살표 개수 경계(`arrowSteps`, 변화량이 값 이상이면 화살표 하나씩 더, 1 이상 오름차순), 예상 피로 한마디(`fatigueNotes`: [{min, text}]), 옛 게임 색감(`grade`, 2026-12-05, `08` 5-0-1: saturation 채도, warmColor·warm 따뜻한 색과 세기, liftLow·liftHigh 검정·흰색 들어올림(0~255), contrast 대비, vignette·vignetteColor 가장자리 어둡게, grain 종이 결, uiWarm UI 층 따뜻한 색 세기. null이면 색감 없음) | [1, 6, 15], 0·40·60·80, 0.82·`#FFE8C4` 0.55·22~246·0.95·0.35 `#281C14`·0.10·0.15 화면 글(2026-12-21, 코드 정리 5): 가게 이름 `shopName`(간판·타이틀·새 게임 화면), 화면 대사 `lines`{newGamePreview(새 게임 미리 보기의 딸 한마디), consultWish(진로 상담에서 아이의 바람인 엔딩을 볼 때), consultOther(그 밖의 엔딩)} — 대사에는 `{parent}`·`{child}`를 쓸 수 있다. 계절 이름은 `seasons.json`의 `name`을 쓴다. **이름표 `names`(2026-12-21, 확장 정리)**: 데이터에 적는 분류·종류 id의 화면 이름을 묶음별로 둔다 — `mood`(기분 단계)·`moodWhen`(조건 설명용 ‘좋을’ 꼴)·`stage`(나이대)·`parent`(mom·dad → 엄마·아빠)·`activityCategory`(활동 분류)·`itemCategory`(물건 종류)·`itemLead`(물건 설명 앞말, 없어도 됨)·`itemEffectLead`(효과가 있을 때만 붙는 앞말, 없어도 됨)·`outfitKind`(복장 종류)·`eventKind`(이벤트 종류)·`guestKind`(손님 종류)·`talkKind`·`talkLine`(부모 대화 종류의 이름과 한마디)·`talkStaging`(나이대별 대화 연출 메모). 표에 새 분류·종류를 쓰면 여기에 이름만 더하면 되고, 이름이 없으면 검사에서 오류다. 딸 기본 이름 `defaultChildName`. 손님 도감 묶음 `guestGroups`: [{id, tab(탭 이름), name(묶음 제목), when(잘 오는 때), kinds[손님 종류]}] — 손님 종류는 꼭 한 묶음에만 들어간다. 날리는 효과 `particles`: 계절표 `particle` 이름 → {color(#RRGGBB), alpha(0~1), flat(세로 비율 0~1), pointed(한쪽 모서리를 뾰족하게)} — 계절표가 쓰는 이름은 모두 여기 있어야 한다. 게이지 말 `names.gaugeUp`·`gaugeDown`(오를 때·내릴 때 한마디, 게이지마다 필요)과 `names.gauge`(능력치표에 없는 게이지 이름: mood → 기분). 가게 장식 칸 `decorSlots`(2026-12-21, `04` 271): [{id, y(선반 윗면), x(첫 물건), step(간격), plainY·plainStep(바탕 그림이 없을 때, 없으면 y·step), hanging(끈으로 매닮), emptyNote(비었을 때 안내 글, 바탕 그림이 없을 때만)}] — 적힌 순서가 장식 정렬 순서이고 장식표의 `slot`은 모두 여기 있어야 한다. 그림 이름 규칙 `artNames`: 열쇠 → `{stage}` 같은 자리를 채우는 이름 틀(daughter, daughterStand, room, roomProp, shop, shopBlur, place, itemProp, object, icon, statIcon, gaugeIcon). 저녁 시간대 표시는 `schedule.bands.<id>.dusk`(true면 저녁 그림·저녁 이벤트·저녁 칸 모양). 손님 도감 카드에서 따로 맞추는 그림 `dexFigures`(그림 이름 → `height`·`bottom` px, 몸이 작아 투명 여백이 큰 손님용, 2026-12-22). |
| `types` | 종류의 동작 표(2026-12-21, `04` 270). 코드는 종류 id가 아니라 여기 적힌 표시를 본다. `itemCategories`: [{id, wardrobe(사면 옷장에 들어감, `outfit` 칸 필요), once(한 번만 삼), useOnBuy(사자마자 `use` 효과), keep(소지품에 남김), giftable(손님에게 줄 수 있음), decorArt(그림은 이 물건이 켜는 가게 장식의 그림)}]. `outfitKinds`: [{id, seasonal(계절마다 한 벌인 기본 옷: `season` 칸 필요, 옷장 목록에 안 나옴), outing(외출 때 고르는 옷: `modifier`를 쓸 수 있고 딸이 다른 옷을 고집할 수 있음)}]. `decorKinds`: [{id, shelf(손님 선물: 선반 칸 수만큼만 보임), prize(축제 상: 시상 장면에 그림), seasonal(철마다 바뀌는 계절 상품: 앨범 사진에서는 맨 뒤 순위, `04` 272)}]. 표가 쓰는 종류는 모두 여기 있어야 한다. |
| `tutorial` | 튜토리얼(규칙 11, 2026-12-04): 켤 조건(`when`[C], 새 게임 때 한 번 판정, 예 `!runs>=1`), 단계(`steps`: [{turn, open(그 턴에 열리는 활동 분류 이름들, 부모 대화는 `talk`), guide(그 턴 메인 화면의 안내 문구)}]). 어느 단계에도 없는 분류는 튜토리얼과 상관없다. 없으면(null) 튜토리얼 없이 | `!runs>=1`, 1턴 learn·relax → 2턴 shop·job·request → 3턴 outing → 4턴 talk |
| `skipYear` | 이사 후 1년 건너뛰기의 기본 일정(`schedule`: "시간대:활동" 목록), 건너뛰는 턴(`turns`) | 아침 공부 + 낮 진열 + 저녁 접객·쉬기, 4 |
| `ending`(더함) | 회고의 손님 후일담에 나오는 친밀도 단계(`afterwordLevel`) | 3 |
| `ending`(편지, 2026-12-09) | 편지 머리말(`letterHead`), 단계별 여는 말(`letterOpeners`: `{ "stage": 단계 id, "text": 문구 }`), 유대에 따른 맺음말(`letterClosings`: `bondLines`와 같은 `{ "minBond", "text" }`) | `{parent}에게.`, 3줄, 3줄 |
| `tendency.axes`(더함, 2026-12-09) | 축마다 엔딩 힌트에 쓰는 방향 말(`lowLike`·`highLike`, 예 외향 ‘바깥을 좋아하는’) | 축마다 2개 |
| `events.priorityOrder`(더함) | 종류 우선순위에 새 역할 `role`을 연령 전환 다음에 넣음 | age > role > seasonal > guest > growth > daily |

화면 색 보정 값은 계절표(`seasons`)의 `tint`에 둔다(봄 #F4B6C6 6% · 여름 #FFE9A8 6% · 가을 #E0A04A 8% · 겨울 #8FA4C9 7%).

엔딩 회고는 `ending` 묶음에 둔다: 회고에서 연령 단계마다 다시 보여 줄 기억 수(`memoryCount`), 유대에 따른 부모의 마지막 대사(`bondLines`: `{ "minBond": 숫자, "text": "대사" }` 목록. 유대가 `minBond` 이상인 것 중 기준이 가장 높은 줄을 쓴다. 대사 안의 `{child}`는 아이 이름으로 바뀐다).

기분(mood)은 능력치표에 넣지 않고 `balance.json`의 범위(−2~+2)를 따르는 게이지로 취급한다. 조건·효과에서는 `gauge:mood`로 쓴다. 성향 축의 범위(−10~+10)도 `balance.json`의 `tendency`에 둔다. `tendency`: min, max, axes[{id, low, high}](low·high = 양 끝 한글 이름), perTurn(활동으로 한 턴에 움직이는 최대 칸), startShift(새 게임 시작 성향 칸 수). `growingPains`: [{id, name(화면에 보일 말, 예 ‘조금 토라져 있어요’), perTurn[E], maxTurns, resolveEffects[E]}](규칙 3-1). `festival`(규칙 7): season(축제 계절), luck(점수에 더하는 운 0~luck), audienceLevel(관객으로 오는 친밀도 단계), entries[{id, name, stat, fromStage}](출품 부문, fromStage부터 열림), grades[{id, name, min{연령 단계: 기준 점수}, effects[E]}](위에서부터 높은 상, 마지막은 기준 없는 참가상), cg{연령 단계: 그림 이름}(축제 결과 장면에 깔 그림, 단계마다 다름. 없는 단계는 그림 없이, 2026-11-28, 단계별은 2026-12-09: 유년기 `cg_ev_festival_child`, 사춘기 `cg_ev_festival_teen`, 청년기 `cg_festival`).

재능표(`growth.talent`, 규칙 1)는 줄마다 if[C], category(활동 분류, null이면 모든 활동), multiplier(그 분류 주 능력치 배율, 1이면 없음), masteryStep(숙련 승급 기준을 몇 회 앞당길지, 0이면 없음, 2026-11-24)을 둔다. 검사: category가 활동 분류에 없음, multiplier가 0 이하, masteryStep이 0 미만이면 오류.

축제 출품 준비(2026-11-24, 규칙 5·7)는 `festival` 묶음의 `prepFlag`(준비를 사면 켜지는 플래그, 판정 뒤 꺼짐)와 `prepBonus`(점수에 더하는 값)에 둔다.

시작 혜택 수치는 `perks` 묶음에 둔다(2026-11-20, 규칙 11): 엔딩을 고를 때 받는 추억 포인트(`pointsPerEnding`), 처음 보는 엔딩이면 더 받는 포인트(`newEndingBonus`).

## 참고 구현: `tools/validate_data.py`

이 문서의 문법과 검사 규칙을 그대로 구현한 Python 검사기다. `python tools/validate_data.py data/prototype`으로 실행한다. Unity 쪽 검사기(`Assets/Scripts/Common/DataValidator.cs`)는 이 검사기와 같은 순서·문구로 보고한다. 다만 Unity 쪽이 다음을 더 잡아낸다.

- 표의 열이 빠졌거나 이름에 오타가 있으면 로드 오류
- 조건 끝의 연산자(`a &`), 연산자 없이 이어진 괄호(`a (b)`), 빈 괄호(`()`)
- `balance.json` 안의 조건·효과 문자열과 `collapseLock`의 활동 id
- 한글 표시 이름을 id로 바꾼 뒤 참조를 확인(`stat:지성>=10`)
