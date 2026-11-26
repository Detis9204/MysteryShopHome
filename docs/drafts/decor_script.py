# 가게 장식 26개 초안(2026-11-27, 01 규칙 12 ‘가게 장식’·06 변화 리소스).
#   python docs/drafts/decor_script.py doc   → docs/12-content-list.md 의 장식 절을 다시 씀
#   python docs/drafts/decor_script.py data  → data/full 의 decor·items 에 반영(확정 뒤에만)
# 값·효과는 모두 [조정값]. 한 칸에 놓이는 개수: 화면이 한 줄에 140px씩 늘어놓으므로 벽은 5개, 진열장은 5개 안쪽으로 맞춘다.
import json, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
KIND = {"season": "계절 상품", "gift": "손님 선물", "showcase": "진열장", "special": "특별한 날", "trophy": "트로피", "custom": "가게 꾸미기"}
SLOT = {"top": "선반 위칸", "middle": "선반 가운데칸", "showcase": "진열장(계산대 옆)", "wall": "벽"}

# (id, kind, slot, 조건, 그림, order, 이름, 새 그림 설명(None = 그림 있음), 바뀜)
DECOR = [
    ("deco_spring_vase", "season", "top", "season:spring", "prop_season_spring_vase", 1, "봄 꽃병", None, ""),
    ("deco_summer_fan", "season", "top", "season:summer", "prop_season_summer_fan", 1, "여름 부채", None, ""),
    ("deco_autumn_persimmon", "season", "top", "season:autumn", "prop_season_autumn_persimmon", 1, "가을 곶감", None, ""),
    ("deco_winter_mittens", "season", "top", "season:winter", "prop_season_winter_mittens", 1, "겨울 벙어리장갑", None, ""),
] + [
    (f"gift_{g}", "gift", "middle", "", f"prop_gift_{g}", i + 1, f"{n}의 선물", None, "")
    for i, (g, n) in enumerate([("halmeoni", "복순 할머니"), ("friend", "윤서"), ("dokkaebi", "두두리"), ("collector", "강 선생"), ("woodworker", "도윤"),
                                ("sori", "솔이"), ("question", "물음표"), ("yeoro", "여로"), ("kkamang", "까망이"), ("firstsnow", "첫눈 손님")])
] + [
    ("showcase_1", "showcase", "showcase", "rep>=1 & !rep>=2", "prop_showcase_1", 1, "유리문 진열장", None, "조건: rep>=1 → 평판 2단계부터는 다음 진열장으로"),
    ("showcase_2", "showcase", "showcase", "rep>=2 & !rep>=3", "prop_showcase_2", 1, "조명 단 진열장", "유리문 진열장에 작은 노란 전구 줄과 놋쇠 손잡이를 더한 것", "새로"),
    ("showcase_3", "showcase", "showcase", "rep>=3", "prop_showcase_3", 1, "자개 진열장", "자개 무늬 나무 틀의 큰 진열장, 유리 선반 3단", "새로"),
    ("special_birthday", "special", "wall", "birthday:child", "prop_special_birthday", 1, "딸 생일 케이크", None, "조건: season:summer → 딸 생일 계절"),
    ("special_seollal", "special", "wall", "season:winter", "prop_special_seollal", 1, "설날 복주머니", "벽에 거는 빨강·금색 복주머니 세 개와 매듭", "새로"),
    ("special_festival", "special", "wall", "season:autumn", "prop_special_festival", 1, "가을 축제 깃발", "골목 축제 삼각 깃발 줄(주황·노랑·초록)", "새로"),
    ("trophy_festival", "trophy", "showcase", "flag:ev_festival_trophy_gold", "prop_trophy_festival", 2, "축제 금 트로피", None, ""),
    ("trophy_festival_silver", "trophy", "showcase", "flag:ev_festival_trophy_silver", "prop_trophy_festival_silver", 3, "축제 은 트로피", None, ""),
    ("custom_lamp", "custom", "wall", "count:count_lamp>=1", "prop_custom_lamp", 2, "처마 등불", None, ""),
    ("custom_extension", "custom", "wall", "flag:ev_shop_extension", "prop_custom_extension", 2, "가게 증축", None, ""),
    ("custom_windchime", "custom", "wall", "count:count_windchime>=1", "prop_custom_windchime", 3, "처마 풍경", "작은 놋쇠 풍경, 물고기 모양 추에 붉은 끈", "새로"),
    ("custom_clock", "custom", "showcase", "count:count_clock>=1", "prop_custom_clock", 4, "골동품 괘종시계", "나무 괘종시계, 진자가 보이는 유리문", "새로"),
]

# 새 가게 꾸미기 아이템(시장, 한 번만, 사는 즉시 use 효과)
ITEMS = [
    {"id": "item_windchime", "name": "처마 풍경", "category": "decor", "price": 40, "sell": "", "use": "count:count_windchime+1; gauge:mood+1", "likedBy": [], "outfit": None},
    {"id": "item_clock", "name": "골동품 괘종시계", "category": "decor", "price": 150, "sell": "age:teen | age:young", "use": "count:count_clock+1; rep+1", "likedBy": [], "outfit": None},
]


def rows():
    return [{"id": i, "kind": k, "slot": s, "condition": c, "image": img, "order": o} for i, k, s, c, img, o, *_ in DECOR]


def doc():
    from collections import Counter
    n = Counter(d[1] for d in DECOR)
    new = [d for d in DECOR if d[7]]
    out = ["## 가게 장식 %d개 (2026-11-27 사용자 확정, `04` 171~175)" % len(DECOR), "",
           "규칙 12 ‘가게 장식’. " + " · ".join(f"{KIND[k]} {n[k]}" for k in KIND) +
           f". 정산 끝에 조건을 채운 장식이 보이고(손님 선물은 선반 5칸 규칙), 키 재기 줄·간판 별은 지금처럼 코드로 그린다. 새로 그릴 그림 {len(new)}장.", ""]
    for k in KIND:
        out += [f"### {KIND[k]}", "", "| id | 이름 | 칸 | 보일 때 | 그림 |", "| --- | --- | --- | --- | --- |"]
        for i, kk, s, c, img, o, name, desc, note in DECOR:
            if kk != k: continue
            pic = f"새로: {desc}" if desc else "있음"
            out.append(f"| `{i}` | {name} | {SLOT[s]} | `{c or '받은 뒤'}`{' (' + note + ')' if note and note != '새로' else ''} | `{img}` ({pic}) |")
        out.append("")
    out += ["### 새 가게 꾸미기 아이템", ""]
    for it in ITEMS:
        out.append(f"- {it['name']} (`{it['id']}`): 값 {it['price']}, 파는 때 `{it['sell'] or '언제나'}`, 사면 `{it['use']}`")
    out.append("")
    return "\n".join(out)


def data(root=ROOT):
    full = os.path.join(root, "data", "full")
    open(os.path.join(full, "decor.json"), "w", encoding="utf-8").write(json.dumps(rows(), ensure_ascii=False, indent=2) + "\n")
    p = os.path.join(full, "items.json")
    items = json.load(open(p, encoding="utf-8"))
    ids = {it["id"] for it in ITEMS}
    items = [i for i in items if i["id"] not in ids] + ITEMS
    open(p, "w", encoding="utf-8").write(json.dumps(items, ensure_ascii=False, indent=2) + "\n")


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from outfit_script import write_section
        write_section("decor", doc())
        print("doc ok", len(DECOR))
    elif mode == "data":
        data(sys.argv[2] if len(sys.argv) > 2 else ROOT)
        print("data ok", len(DECOR))
