# 정기 이벤트 30개 대본 초안(2026-11-26, 01 콘텐츠 단위 6·규칙 7, 딸이 먼저 다가옴).
#   python docs/drafts/seasonal_script.py doc   → docs/11-event-script.md 의 정기 절을 다시 씀
#   python docs/drafts/seasonal_script.py data  → data/full/events.json 에 반영(확정 뒤에만)
# 부모는 {parent}(엄마·아빠)로만 부르고, 부모 성별에 따라 뜻이 달라지는 내용은 쓰지 않는다(05 호칭 규칙).
# 효과 수치는 모두 [조정값].
import json, sys, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
STAGE = {"child": "유년기", "teen": "사춘기", "young": "청년기"}
SEASON = {"spring": "봄", "summer": "여름", "autumn": "가을", "winter": "겨울"}

# (id, 제목, 묶음, 조건, 반복, 강제, 우선순위, 기억, 그림, [대사], [(선택지, 조건, 효과, 표시)], 효과)
# 반복: "yearly" = 그 나이대 동안 해마다(cooldown 4), "once" = 한 번(본 플래그)
EVENTS = [
# ── 딸 생일(강제, 해마다) ──
("ev_birthday", "딸 생일", "생일", "birthday:child & age:child", "yearly", True, 2, True, "cg_birthday",
 ["오늘은 {child}의 생일이다. 가게 손님들이 계산대 위에 작은 선물을 하나씩 놓고 갔다.",
  "\"{parent}, 케이크에 초 몇 개 꽂아?\" {child}가 손가락을 꼽으며 웃는다."],
 [("가게 문을 일찍 닫고 둘이서 케이크를 먹는다", "", "gauge:bond+5; gauge:mood+1", None),
  ("손님들과 함께 조촐한 잔치를 연다", "", "stat:social+3; rep+1", None)], ""),
("ev_birthday_teen", "딸 생일(사춘기)", "생일", "birthday:child & age:teen", "yearly", True, 2, True, None,
 ["{child}의 생일. 친구들과 놀다 오겠다더니, 저녁 무렵 슬그머니 가게로 돌아왔다.",
  "\"…케이크는 집에서 먹는 게 제일 맛있더라.\""],
 [("모른 척 케이크에 불을 붙인다", "", "gauge:bond+5; gauge:mood+1", None),
  ("친구들도 가게로 불러 함께 먹는다", "", "stat:social+3; gauge:mood+1", None)], ""),
("ev_birthday_young", "딸 생일(청년기)", "생일", "birthday:child & age:young", "yearly", True, 2, True, None,
 ["{child}의 생일 아침, 가게 문을 열자 단골손님들의 쪽지가 문틈마다 꽂혀 있었다.",
  "\"이제 내가 받는 것보다 챙길 사람이 더 많아진 것 같아.\" {child}가 쪽지를 하나하나 펼쳐 본다."],
 [("쪽지마다 답장을 써서 붙여 둔다", "", "stat:social+3; rep+1", None),
  ("{parent}와 둘이서 옛날 사진을 꺼내 본다", "", "gauge:bond+5", None)], ""),
# ── 부모 생일(강제, 해마다) ──
("ev_parent_birthday", "부모 생일", "부모 생일", "birthday:parent & age:child", "yearly", True, 20, True, None,
 ["{child}가 등 뒤에 뭔가를 숨기고 다가왔다. \"{parent}, 생일 축하해!\"",
  "크레용으로 그린 가게 그림이었다. 그림 속 {parent}는 커다랗게 웃고 있다."], [], "gauge:bond+3"),
("ev_parent_birthday_teen", "부모 생일(사춘기)", "부모 생일", "birthday:parent & age:teen", "yearly", True, 20, True, None,
 ["저녁 밥상에 처음 보는 반찬이 하나 올라와 있었다. 조금 짜다.",
  "\"…생일이잖아. 맛없으면 먹지 마.\" {child}가 고개를 돌린 채 말했다."], [], "gauge:bond+3"),
("ev_parent_birthday_young", "부모 생일(청년기)", "부모 생일", "birthday:parent & age:young", "yearly", True, 20, True, None,
 ["{child}가 아르바이트로 모은 돈으로 산 작은 상자를 내밀었다.",
  "\"{parent}, 늘 가게 지켜 줘서 고마워. 오늘은 내가 가게 볼게. 푹 쉬어.\""], [], "gauge:bond+4"),
# ── 어버이날(봄, 해마다) ──
("ev_parents_day", "어버이날", "어버이날", "season:spring & age:child", "yearly", False, 2, True, None,
 ["{child}가 삐뚤빼뚤한 글씨의 카드를 내밀었다.",
  "\"{parent} 사랑해요. 가게 일 많이 도와줄게요.\" 맞춤법이 두 군데 틀렸다."], [], "gauge:bond+3"),
("ev_parents_day_teen", "어버이날(사춘기)", "어버이날", "season:spring & age:teen", "yearly", False, 2, True, None,
 ["계산대 서랍을 열자 쪽지 한 장이 들어 있었다.",
  "\"말로 하기 좀 그래서. 고마워. —{child}\" 딱 한 줄이었다."], [], "gauge:bond+3"),
("ev_parents_day_young", "어버이날(청년기)", "어버이날", "season:spring & age:young", "yearly", False, 2, True, None,
 ["{child}가 두툼한 편지 봉투를 건넸다. 몇 장을 빼곡히 채운 글씨.",
  "\"어릴 때 쓴 카드는 너무 짧았잖아. 그동안 못 한 말 다 적었어.\""], [], "gauge:bond+4"),
# ── 가을 축제(해마다, 출품 판정은 축제 규칙이 따로) ──
("ev_festival", "가을 축제", "축제", "season:autumn & age:child", "yearly", False, 2, True, "cg_festival",
 ["동네 가을 축제가 열렸다. 가게도 골목 어귀에 작은 좌판을 냈다.",
  "{child}는 솜사탕을 들고 좌판과 무대 사이를 쉴 새 없이 오간다."],
 [("{child}에게 좌판을 잠깐 맡겨 본다", "stat:appraisal>=25", "money+30; rep+2", "appraisal"),
  ("함께 축제를 구경한다", "", "gauge:bond+3; stat:social+2", None)], ""),
("ev_festival_teen", "가을 축제(사춘기)", "축제", "season:autumn & age:teen", "yearly", False, 2, True, None,
 ["올해 축제에는 {child}도 출품자다. 무대 뒤에서 손을 꼭 쥐고 차례를 기다린다.",
  "\"{parent}, 앞에서 보지 마. 떨린단 말이야.\""],
 [("멀리서 조용히 응원한다", "", "gauge:mood+1; gauge:bond+2", "glad"),
  ("맨 앞줄에서 손을 크게 흔든다", "", "gauge:bond+3; stat:social+2", None)], ""),
("ev_festival_young", "가을 축제(청년기)", "축제", "season:autumn & age:young", "yearly", False, 2, True, None,
 ["이번 축제 좌판은 처음부터 끝까지 {child}가 꾸렸다. 진열도, 흥정도, 손님 응대도.",
  "\"사장님, 오늘은 손님으로 오세요.\" {child}가 장난스럽게 고개를 숙였다."],
 [("손님인 척 물건 값을 깎아 본다", "stat:social>=200", "money+50; rep+2", "social"),
  ("좌판 옆에서 조용히 지켜본다", "", "gauge:bond+3; stat:appraisal+3", None)], ""),
# ── 설날(겨울, 해마다) ──
("ev_seollal", "설날", "설날", "season:winter & age:child", "yearly", False, 2, True, None,
 ["설빔 한복을 차려입은 {child}가 가게 손님들에게 세배를 다닌다.",
  "복순 할머니가 복주머니에 사탕을 가득 넣어 주었다."],
 [("떡국을 함께 끓인다", "", "gauge:bond+3; gauge:mood+1", None),
  ("손님들께 새해 인사 카드를 돌린다", "", "stat:social+3; rep+1", None)], ""),
("ev_seollal_teen", "설날(사춘기)", "설날", "season:winter & age:teen", "yearly", False, 2, True, None,
 ["\"한복 이제 작아.\" {child}가 소매를 걷어 보였다. 그래도 떡국 떡은 혼자 다 썰었다.",
  "떡국 그릇에서 김이 모락모락 올랐다."],
 [("한 살 더 먹었다며 떡국을 한 그릇 더 퍼 준다", "", "gauge:bond+3; stat:stamina+2", None),
  ("올해 목표를 하나씩 말해 본다", "", "stat:intellect+2; gauge:mood+1", None)], ""),
("ev_seollal_young", "설날(청년기)", "설날", "season:winter & age:young", "yearly", False, 2, True, None,
 ["올해는 {child}가 {parent}에게 먼저 세배를 했다.",
  "\"이제 세뱃돈 말고, 내가 가게 새해 첫 장사 해 볼게.\""],
 [("첫 손님 맞이를 맡긴다", "stat:appraisal>=200", "money+40; rep+1", "appraisal"),
  ("나란히 앉아 새해 첫 해를 본다", "", "gauge:bond+4", None)], ""),
# ── 한 번씩 오는 계절 행사 ──
("ev_chuseok", "추석 송편", "명절", "season:autumn & age:child", "once", False, 3, True, None,
 ["추석 전날, 가게 안쪽 마루에서 송편을 빚었다.",
  "{child}의 송편은 반달이 아니라 별 모양이다. \"이건 두두리 거, 이건 할머니 거.\""],
 [("모양 예쁜 송편을 손님들 몫으로 싼다", "", "stat:dexterity+3; rep+1", None),
  ("못생긴 송편부터 둘이서 먹는다", "", "gauge:bond+3; gauge:mood+1", None)], ""),
("ev_moon_tea", "보름달 다과회", "명절", "season:autumn & (age:teen | age:young) & guest:dokkaebi>=1", "once", False, 3, True, None,
 ["한가위 보름달 밤, 저녁 가게 마당에 보이지 않는 손님들이 모여들었다.",
  "두두리가 도깨비불로 등을 밝히고, {child}는 송편 접시를 날랐다. {parent}의 눈에는 빈 마당에 접시만 둥둥 떠다니는 것처럼 보인다."],
 [("손님들 사이를 오가며 다과를 대접한다", "stat:social>=150", "stat:inspiration+5; rep+1", "social"),
  ("{parent} 곁에 앉아 손님들 이야기를 대신 전해 준다", "", "gauge:bond+4; stat:inspiration+2", None)], ""),
("ev_cherry_blossom", "벚꽃 나들이", "봄", "season:spring & age:child & turn:5-16", "once", False, 4, True, None,
 ["공원 벚꽃이 한꺼번에 피었다. 가게 문에 ‘잠시 꽃구경’ 팻말을 걸었다.",
  "{child}가 꽃잎을 손바닥에 받아 들고 달려왔다. \"{parent}, 소원 빌어!\""],
 [("꽃잎에 소원을 빈다", "", "gauge:mood+1; stat:sensitivity+3", None),
  ("벤치에 앉아 도시락을 나눠 먹는다", "", "gauge:bond+3", None)], ""),
("ev_rainy_season", "장마철 가게", "여름", "season:summer & age:child & turn:6-16", "once", False, 4, True, None,
 ["며칠째 장맛비가 내린다. 손님이 뜸한 가게에서 {child}가 창문에 김을 불어 그림을 그린다.",
  "빗소리 사이로 처마 밑에서 누군가 비를 피하는 기척이 났다."],
 [("처마 밑 손님에게 우산을 빌려준다", "", "stat:inspiration+3; rep+1", None),
  ("함께 창고 물건을 닦으며 비를 구경한다", "", "stat:appraisal+3; gauge:bond+2", None)], ""),
("ev_summer_sea", "여름 바다", "여름", "season:summer & age:teen", "once", False, 4, True, None,
 ["가게 문에 ‘여름휴가’ 팻말을 걸고 바다에 왔다.",
  "\"다음엔 가게 손님들이랑도 오고 싶다.\" {child}가 파도를 보며 말했다."],
 [("바닷가를 끝까지 달려 본다", "", "stat:stamina+4; gauge:mood+1", None),
  ("조개껍데기를 주워 가게 장식을 만든다", "", "stat:dexterity+3; stat:sensitivity+2", None)], ""),
("ev_first_snow", "첫눈 오는 날", "겨울", "season:winter & age:child & turn:4-16", "once", False, 4, True, None,
 ["아침에 일어나니 골목이 하얗다. 올해 첫눈이다.",
  "{child}가 가게 앞에 눈사람을 세우더니, 목에 오래된 가게 목도리를 둘러 주었다. \"우리 가게 문지기야.\""],
 [("눈사람 옆에 작은 눈사람을 하나 더 세운다", "", "gauge:bond+3; gauge:mood+1", None),
  ("골목 눈을 함께 쓴다", "", "stat:stamina+3; rep+1", None)], ""),
("ev_year_end", "연말 가게 장식", "겨울", "season:winter & age:teen", "once", False, 4, True, None,
 ["한 해의 끝, {child}가 가게 진열장을 반짝이 전구로 꾸몄다.",
  "단골손님들이 하나둘 연말 카드를 놓고 간다. 보이지 않는 손님들의 카드도 섞여 있다."],
 [("카드를 진열장 한쪽에 모두 걸어 둔다", "", "rep+1; stat:sensitivity+3", None),
  ("{parent}와 올해 있었던 일을 하나씩 꼽아 본다", "", "gauge:bond+4", None)], ""),
("ev_spring_cleaning", "봄맞이 대청소", "봄", "season:spring & age:teen & turn:21-28", "once", False, 4, True, None,
 ["봄맞이 대청소 날. 다락 깊은 곳에서 먼지 쌓인 나무 상자가 나왔다.",
  "안에는 이 가게를 처음 연 날의 장부가 들어 있었다."],
 [("옛 장부의 물건들을 하나하나 찾아본다", "stat:appraisal>=120", "stat:appraisal+5; stat:intellect+2", "appraisal"),
  ("장부를 {parent}에게 보여 주며 이야기를 듣는다", "", "gauge:bond+4", None)], ""),
("ev_kimjang", "김장하는 날", "겨울", "season:winter & (age:child | age:teen) & guest:halmeoni>=1 & turn:8-28", "once", False, 4, True, None,
 ["복순 할머니네 김장하는 날. {child}가 고무장갑을 끼고 배추 앞에 앉았다.",
  "\"양념은 이렇게, 손끝으로 살살.\" 할머니가 웃으며 손을 잡아 주었다."],
 [("배춧잎 사이사이 양념을 꼼꼼히 바른다", "", "stat:dexterity+3; guest:halmeoni+1", None),
  ("김장 김치를 동네에 나르는 일을 맡는다", "", "stat:stamina+3; rep+1", None)], ""),
# ── 학교 행사(한 번씩) ──
("ev_new_semester", "새 학기", "학교", "turn:5-5", "once", False, 3, True, None,
 ["새 학년 첫날. {child}가 새 교과서에 이름을 쓰다 말고 물었다.",
  "\"{parent}, 새 반에서 친구 못 사귀면 어떡하지?\""],
 [("가게 손님 대하듯 먼저 인사해 보라고 말해 준다", "", "stat:social+3; gauge:mood+1", None),
  ("괜찮다고, 천천히 해도 된다고 안아 준다", "", "gauge:bond+3", None)], ""),
("ev_sports_day", "운동회", "학교", "season:autumn & age:child & turn:7-16", "once", False, 3, True, None,
 ["가을 운동회. {child}가 청팀 머리띠를 질끈 묶었다.",
  "가게 손님들까지 응원석에 나와 있다. 저 끝에 토끼 귀 하나가 유난히 높이 흔들린다."],
 [("이어달리기 마지막 주자로 나선다", "stat:stamina>=80", "stat:stamina+5; gauge:mood+1", "stamina"),
  ("응원단장을 맡아 목청껏 응원한다", "", "stat:social+3; gauge:mood+1", None)], ""),
("ev_middle_school", "중학교 입학식", "학교", "turn:17-17", "once", False, 3, True, None,
 ["교복이 아직 조금 크다. {child}가 거울 앞에서 넥타이를 몇 번이나 다시 맸다.",
  "\"사진은 한 장만이야. 진짜 한 장만.\""],
 [("가게 앞에서 기념사진을 한 장 찍는다", "", "gauge:bond+3; gauge:mood+1", None),
  ("교문 앞까지만 같이 걷는다", "", "gauge:bond+2; stat:social+2", None)], ""),
("ev_school_trip", "수학여행", "학교", "season:spring & age:teen & turn:21-28", "once", False, 3, True, None,
 ["수학여행에서 돌아온 {child}가 가방에서 기념품을 줄줄이 꺼냈다.",
  "\"이건 {parent} 거, 이건 할머니 거, 이건… 두두리 거.\" 보이지 않는 손님 몫까지 챙겼다."],
 [("기념품을 손님들에게 직접 나눠 주라고 한다", "", "rep+1; stat:social+3", None),
  ("여행 이야기를 밤늦도록 듣는다", "", "gauge:bond+4", None)], ""),
("ev_high_school", "고등학교 입학식", "학교", "turn:29-29", "once", False, 3, True, None,
 ["고등학교 입학식 날 아침, {child}가 먼저 가게 문을 열어 두고 나갔다.",
  "계산대 위에 쪽지가 있었다. \"다녀올게. 오늘 첫 손님은 {parent}가 맞아 줘.\""],
 [("쪽지를 장부 사이에 끼워 둔다", "", "gauge:bond+3", None),
  ("하굣길에 맞춰 좋아하는 간식을 준비한다", "", "gauge:mood+1; gauge:bond+2", None)], ""),
# ── 딸이 먼저 다가옴(청년기, 한 번) ──
("ev_parent_sick", "{parent}가 아픈 날", "딸이 먼저", "season:winter & age:young", "once", False, 3, True, None,
 ["{parent}가 감기로 일어나지 못한 아침. 가게 문이 열리는 소리가 들렸다.",
  "\"오늘은 내가 볼게. 장부도 다 알아. 누워 있어.\" {child}가 이불을 끝까지 덮어 주고 나갔다.",
  "그날 저녁, 장부에는 반듯한 글씨로 하루 매상이 적혀 있었다."],
 [("장부를 넘겨 보며 고맙다고 말한다", "", "gauge:bond+5", None),
  ("다음 날부터 가게 일 하나를 정식으로 맡긴다", "stat:appraisal>=250", "rep+2; stat:appraisal+5", "appraisal")], ""),
]


def events():
    out = []
    for (eid, title, group, cond, repeat, forced, prio, memory, cg, lines, choices, effects) in EVENTS:
        once = repeat == "once"
        condition = cond + (f" & !flag:{eid}_seen" if once else "")
        eff = [e for e in [effects, f"flag:{eid}_seen" if once else "", f"memory:{eid}" if memory else ""] if e]
        out.append({"id": eid, "kind": "seasonal", "timing": "after", "condition": condition, "forced": forced,
                    "priority": prio, "repeat": "once" if once else "cooldown 4", "carryOver": 0,
                    "speaker": None, "speakerFace": None, "crisis": False, "lines": lines,
                    "choices": [{"text": t, "condition": c, "effects": e, "tag": tg} for t, c, e, tg in choices],
                    "effects": "; ".join(eff), "memory": memory, "cg": cg, "_title": title, "_group": group})
    return out


def doc():
    out = ["## 정기 이벤트 30개 (2026-11-26 사용자 확정, `data/full`에 넣음)", "",
           "정산 후에 나오는 정기 이벤트(규칙 7, 우선순위는 연령 전환 다음). 해마다 오는 행사는 나이대마다 다른 판을 두고(`반복: 해마다` = 그 나이대 동안 같은 계절마다), 계절 행사·학교 행사는 한 번씩 나온다. "
           "생일 두 가지는 강제 이벤트(턴당 개수에 세지 않음). 부모는 `{parent}`로만 부르고, 부모 성별에 따라 뜻이 달라지는 내용은 넣지 않았다. 효과 수치는 모두 조정값.", "",
           "| id | 이름 | 조건 | 반복 | 선택지 |", "| --- | --- | --- | --- | --- |"]
    for e in events():
        ch = " / ".join(c["text"] + (f" ({c['condition']})" if c["condition"] else "") for c in e["choices"]) or "(선택지 없음, 효과: " + e["effects"].split("; ")[0] + ")"
        out.append(f"| {e['id']} | {e['_title']} | `{e['condition']}` | {'한 번' if e['repeat'] == 'once' else '해마다'}{' · 강제' if e['forced'] else ''} | {ch} |")
    out.append("")
    group = None
    for e in events():
        if e["_group"] != group:
            group = e["_group"]
            out += [f"### {group}", ""]
        out.append(f"**{e['_title']}** (`{e['id']}`)")
        out.append("")
        for l in e["lines"]: out.append(f"> {l}")
        out.append("")
    return "\n".join(out)


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from script_doc import write_section
        write_section("seasonal", doc())
        print("doc ok", len(EVENTS))
    elif mode == "data":
        p = os.path.join(ROOT, "data", "full", "events.json")
        evs = json.load(open(p, encoding="utf-8"))
        new = {e["id"]: {k: v for k, v in e.items() if not k.startswith("_")} for e in events()}
        evs = [new.pop(e["id"]) if e["id"] in new else e for e in evs]
        evs += list(new.values())
        open(p, "w", encoding="utf-8").write(json.dumps(evs, ensure_ascii=False, indent=2) + "\n")
        print("data ok")
