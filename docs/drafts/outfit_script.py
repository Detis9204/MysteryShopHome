# 복장 38벌 목록 초안(2026-11-26, 01 규칙 5·06 복장 목록).
#   python docs/drafts/outfit_script.py doc   → docs/12-content-list.md 의 복장 절을 다시 씀
#   python docs/drafts/outfit_script.py data  → data/full 의 outfits·items·events·balance 에 반영(2026-11-26 확정)
# 효과·값은 모두 [조정값]. 잠옷·한복 등 모든 옷은 긴소매·긴바지/긴치마 기준(06 그림 안전 규칙).
import os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
PATH = os.path.join(ROOT, "docs", "12-content-list.md")
HEAD = ("# 콘텐츠 목록 (복장·한마디·장식)\n\n이벤트 밖의 남은 콘텐츠 목록 초안을 묶음별로 모은다(2026-11-26 시작). "
        "만드는 파일은 `docs/drafts/*.py`이고, 확인을 받으면 `data/full`에 넣고 절 제목의 ‘확인 필요’를 지운다.\n")
ORDER = ["outfit", "bubble", "decor"]

STAGES = {"child": "유년기(9~12세)", "teen": "사춘기(13~15세)", "young": "청년기(16~17세)"}
SEASON = {"spring": "봄", "summer": "여름", "autumn": "가을", "winter": "겨울"}

# 계절 평상복 4벌 × 3단계 = 12벌은 그림이 이미 있다(Assets/Art/Characters/daughter/*_stand_casual_*). 목록에는 이름만 둔다

# (id, stage, kind, 이름, 얻는 법, 값, 효과(modifier 요약), 그림 설명)
OUTFITS = [
    # 유년기 — 12벌(평상복 4 + 아래 8)
    ("child_work", "child", "work", "작은 앞치마", "기본", None, None, "어린이용 짧은 앞치마, 주머니에 돋보기"),
    ("child_outing_onepiece", "child", "outing", "꽃 원피스", "시장 40", 40, "외출 +5%", "작은 꽃무늬 긴소매 원피스(지금 데이터 그대로)"),
    ("child_outing_overall", "child", "outing", "멜빵바지와 줄무늬 티", "시장 35", 35, "배움 +5%", "청 멜빵바지 + 줄무늬 긴소매 티"),
    ("child_outing_vest", "child", "outing", "할머니표 털조끼", "복순 할머니 선물", None, "가게 수입 +5%", "손뜨개 털조끼 + 흰 블라우스 + 긴 치마"),
    ("child_event_hanbok", "child", "event", "색동 설빔", "기본(설날)", None, None, "색동저고리 + 다홍 치마"),
    ("child_event_festival", "child", "event", "축제 리본 차림", "기본(가을 축제)", None, None, "큰 리본 머리띠 + 반짝이 조끼 + 긴 치마"),
    ("child_event_birthday", "child", "event", "생일 레이스 원피스", "기본(딸 생일)", None, None, "레이스 깃 긴소매 원피스"),
    ("child_sleep", "child", "sleep", "별무늬 잠옷", "기본", None, None, "긴소매·긴바지 별무늬 면 잠옷"),
    # 사춘기 — 13벌
    ("teen_work", "teen", "work", "가게 앞치마", "기본", None, None, "허리 앞치마 + 소매 걷은 셔츠"),
    ("teen_uniform", "teen", "uniform", "중학교 교복", "기본(사춘기 시작 = 중학교 입학)", None, None, "남색 재킷 + 무릎 아래 주름치마 + 리본"),
    ("teen_outing_check", "teen", "outing", "체크 셔츠와 청바지", "시장 60", 60, "외출 +5%", "빨간 체크 셔츠 + 청바지 + 운동화"),
    ("teen_outing_cardigan", "teen", "outing", "단정한 카디건 차림", "시장 60", 60, "배움 +5%", "크림색 카디건 + 셔츠 깃 + 긴 치마"),
    ("teen_outing_track", "teen", "outing", "윤서와 맞춘 운동복", "윤서 선물", None, "운동 +10%", "윤서와 같은 색 긴 운동복 세트"),
    ("teen_event_hanbok", "teen", "event", "분홍 설빔", "기본(설날)", None, None, "연분홍 저고리 + 남색 치마"),
    ("teen_event_festival", "teen", "event", "축제 무대 티셔츠", "기본(가을 축제)", None, None, "축제 이름이 찍힌 반팔 티 위에 긴소매 셔츠 + 청바지"),
    ("teen_event_birthday", "teen", "event", "생일 니트와 주름치마", "기본(딸 생일)", None, None, "민트 터틀넥 니트 + 연보라 긴 주름치마(2026-12-01 그림대로)"),
    ("teen_sleep", "teen", "sleep", "체크 잠옷", "기본", None, None, "긴소매·긴바지 체크 잠옷"),
    # 청년기 — 13벌
    ("young_work", "young", "work", "이름 새긴 앞치마", "기본", None, None, "가슴에 이름을 수놓은 긴 앞치마"),
    ("young_uniform", "young", "uniform", "고등학교 교복", "기본(청년기 시작 = 고등학교 입학)", None, None, "회색 재킷 + 넥타이 + 무릎 아래 치마"),
    ("young_outing_trench", "young", "outing", "트렌치코트", "시장 90", 90, "외출 +5%", "베이지 트렌치코트 + 긴 치마"),
    ("young_outing_formal", "young", "outing", "블라우스와 정장 치마", "시장 90", 90, "가게 수입 +5%", "단추 끝까지 채운 블라우스 + 긴 정장 치마"),
    ("young_outing_yeoro", "young", "outing", "여로의 여우 매듭 원피스", "여로 선물", None, "쉼 +5%", "여우 매듭 장식 긴소매 원피스, 붉은 끈"),
    ("young_event_hanbok", "young", "event", "단아한 설빔", "기본(설날)", None, None, "옥색 저고리 + 감색 긴 치마"),
    ("young_event_festival", "young", "event", "축제 진행 조끼", "기본(가을 축제)", None, None, "‘진행’ 완장 + 조끼 + 긴소매 셔츠 + 면바지"),
    ("young_event_birthday", "young", "event", "생일 원피스와 카디건", "기본(딸 생일)", None, None, "긴 원피스 + 짧은 카디건"),
    ("young_sleep", "young", "sleep", "면 잠옷 세트", "기본", None, None, "긴소매·긴바지 무지 면 잠옷"),
]

# 손님 옷 선물 이벤트(한 번, 그 연령 단계일 때만). 손님 에피소드(kind guest)는 손님표로만 큐에 들어가므로, 조건으로 나오는 일상(daily, 정산 후)으로 둔다
GIFTS = [
    ("ev_gift_outfit_halmeoni", "child_outing_vest", "guest:halmeoni>=4 & age:child",
     ["복순 할머니가 보자기를 풀었다. 털실 냄새가 났다.", "\"겨울 내내 떴단다. {child} 품에 맞으려나.\"", "{child}가 조끼를 입고 빙그르 돌았다. 꼭 맞았다."]),
    ("ev_gift_outfit_friend", "teen_outing_track", "guest:friend>=4 & age:teen",
     ["윤서에게서 택배가 왔다. 상자 안에 같은 색 운동복이 들어 있었다.", "쪽지: \"나도 똑같은 거 샀어. 다음에 만나면 같이 뛰자!\""]),
    ("ev_gift_outfit_yeoro", "young_outing_yeoro", "guest:yeoro>=4 & age:young",
     ["여로가 붉은 끈으로 묶은 꾸러미를 계산대에 올려놓았다.", "\"여우들은 고마운 사람에게 매듭을 지어 준대. 어울릴 거야.\"", "원피스 자락에 작은 여우 매듭이 달려 있었다."]),
]


def doc():
    out = ["## 복장 38벌 (2026-11-26 사용자 확정, `04` 156~163)", "",
           "규칙 5. 단계마다 계절 평상복 4 · 가게 작업복 1 · 외출복 3 · 행사복 3 · 잠옷 1, 사춘기·청년기는 교복 1을 더한다(유년기 12, 사춘기 13, 청년기 13, 합계 38). "
           "외출복만 입고 있는 동안 작은 효과가 있다. 계절 평상복 12벌은 그림이 이미 있고, 새로 그릴 옷은 26벌이다. 모든 옷은 목·어깨를 덮고 긴소매 또는 무릎 아래 길이로 그린다(그림 안전 규칙).", ""]
    for st, label in STAGES.items():
        rows = [o for o in OUTFITS if o[1] == st]
        out += [f"### {label} — {4 + len(rows)}벌", "", "| 이름 | 종류 | 얻는 법 | 효과 | 그림 |", "| --- | --- | --- | --- | --- |"]
        for se in SEASON:
            out.append(f"| {SEASON[se]} 평상복 (`{st}_casual_{se}`) | 평상복 | 기본 | — | 지금 그림 그대로 |")
        kinds = {"work": "작업복", "outing": "외출복", "event": "행사복", "sleep": "잠옷", "uniform": "교복"}
        for oid, _, kind, name, src, price, eff, desc in rows:
            out.append(f"| {name} (`{oid}`) | {kinds[kind]} | {src} | {eff or '—'} | {desc} |")
        out.append("")
    out += ["### 손님 옷 선물 (한 번, 그 연령 단계일 때만)", ""]
    for eid, outfit, cond, lines in GIFTS:
        name = next(o[3] for o in OUTFITS if o[0] == outfit)
        out.append(f"**{name}** (`{eid}`, 조건 `{cond}`)")
        out.append("")
        for l in lines: out.append(f"> {l}")
        out.append("")
    return "\n".join(out)


# 시장 옷 아이템 id(복장 id → 아이템 id). 손님 선물 옷은 sell null(시장에 안 나옴)
ITEM_IDS = {"child_outing_onepiece": "item_onepiece", "child_outing_overall": "item_overall", "child_outing_vest": "item_gift_vest",
            "teen_outing_check": "item_check_shirt", "teen_outing_cardigan": "item_cardigan", "teen_outing_track": "item_gift_track",
            "young_outing_trench": "item_trench", "young_outing_formal": "item_formal", "young_outing_yeoro": "item_gift_fox_dress"}
MODIFIERS = {"외출 +5%": ("activity_bonus", "outing", 0.05), "배움 +5%": ("activity_bonus", "learn", 0.05),
             "가게 수입 +5%": ("shop_income", None, 0.05), "운동 +10%": ("activity_bonus", "exercise", 0.10),
             "쉼 +5%": ("activity_bonus", "relax", 0.05)}   # [조정값] 외출복 효과
SCENE = {"event_birthday": ["ev_birthday", "ev_birthday_teen", "ev_birthday_young"],
         "event_festival": ["ev_festival", "ev_festival_teen", "ev_festival_young"],
         "event_hanbok": ["ev_seollal", "ev_seollal_teen", "ev_seollal_young"],
         "uniform": ["ev_middle_school", "ev_high_school", "ev_school_advance"]}
GIFT_GUEST = {"ev_gift_outfit_halmeoni": "halmeoni", "ev_gift_outfit_friend": "friend", "ev_gift_outfit_yeoro": "yeoro"}


def outfit_rows():
    rows = []
    for st in STAGES:
        for se, label in SEASON.items():
            rows.append({"id": f"{st}_casual_{se}", "name": f"{label} 평상복", "stage": st, "kind": "casual", "season": se,
                         "source": "default", "modifier": None, "image": f"daughter_{st}_outfit_casual_{se}"})
        for oid, ost, kind, name, src, price, eff, desc in OUTFITS:
            if ost != st: continue
            mod = None
            if eff:
                t, target, v = MODIFIERS[eff]
                mod = {"type": t, "target": target, "value": v}
            rows.append({"id": oid, "name": name, "stage": st, "kind": kind, "season": None,
                         "source": ITEM_IDS.get(oid, "default"), "modifier": mod, "image": f"daughter_{st}_outfit_{oid[len(st) + 1:]}"})
    return rows


def data():
    import json
    full = os.path.join(ROOT, "data", "full")
    load = lambda n: json.load(open(os.path.join(full, n + ".json"), encoding="utf-8"))
    save = lambda n, v: open(os.path.join(full, n + ".json"), "w", encoding="utf-8").write(json.dumps(v, ensure_ascii=False, indent=2) + "\n")
    save("outfits", outfit_rows())
    items = [i for i in load("items") if i["category"] != "outfit"]
    for oid, ost, kind, name, src, price, eff, desc in OUTFITS:
        if oid not in ITEM_IDS: continue
        gift = price is None
        items.append({"id": ITEM_IDS[oid], "name": name, "category": "outfit", "price": 0 if gift else price,
                      "sell": None if gift else f"age:{ost}", "use": "", "likedBy": [], "outfit": oid})
    save("items", items)
    evs = load("events")
    scene = {eid: name for name, ids in SCENE.items() for eid in ids}
    for e in evs: e["outfit"] = scene.get(e["id"])
    evs = [e for e in evs if e["id"] not in GIFT_GUEST]
    for eid, outfit, cond, lines in GIFTS:
        evs.append({"id": eid, "kind": "daily", "timing": "after", "condition": f"{cond} & !flag:{eid}_seen", "forced": False,
                    "priority": 3, "repeat": "once", "carryOver": 2, "speaker": GIFT_GUEST[eid], "speakerFace": None, "crisis": False,
                    "lines": lines, "choices": [], "effects": f"item:{ITEM_IDS[outfit]}+1; flag:{eid}_seen", "memory": False, "cg": None, "outfit": None})
    save("events", evs)
    # balance.json 은 손으로 줄 맞춘 파일이라 다시 쓰지 않는다: wardrobe.sickOutfit = "sleep" 한 줄을 직접 넣었다(2026-11-26)


def write_section(name, text):
    s = open(PATH, encoding="utf-8").read() if os.path.exists(PATH) else HEAD
    begin, end = f"<!-- {name}:begin -->", f"<!-- {name}:end -->"
    block = f"{begin}\n{text}\n{end}"
    if begin in s:
        s = s[:s.index(begin)] + block + s[s.index(end) + len(end):]
    else:
        later = [f"<!-- {n}:begin -->" for n in ORDER[ORDER.index(name) + 1:]]
        pos = min([s.index(m) for m in later if m in s], default=None)
        s = (s.rstrip("\n") + "\n\n" + block + "\n") if pos is None else (s[:pos] + block + "\n\n" + s[pos:])
    open(PATH, "w", encoding="utf-8").write(s)


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        write_section("outfit", doc())
        print("doc ok", len(OUTFITS) + 12, "gifts", len(GIFTS))
    elif mode == "data":
        data()
        print("data ok", len(outfit_rows()))
