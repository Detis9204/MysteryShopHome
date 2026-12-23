"""데이터 검사기 (기획 단계용 참고 구현).

사용법: python tools/validate_data.py data/prototype
docs/03-data-format.md 의 문법과 검사 규칙을 그대로 따른다.
엔진 쪽 로더(M1)를 만들 때 이 파일의 규칙을 기준으로 삼는다.
"""
import json, re, sys
from pathlib import Path

SOUND_SCREENS = ("title", "slots", "gallery", "planning", "running", "report", "event", "festival", "ending", "retrospective")

FLAG_PREFIXES = ("ev_", "ch_", "trait_", "end_", "count_", "meta_")
TIMINGS = ("during", "after", "plan", "opening", "ending")
ART_NAME_KEYS = ("daughter", "room", "roomProp", "shop", "shopBlur", "place", "itemProp", "object", "icon", "statIcon", "gaugeIcon")
BUBBLE_SCREENS = ("main", "schedule", "status")
NUM = r"-?\d+"
COND_PATTERNS = {
    "stat":    re.compile(rf"^stat:(\w+)(>=|<=)({NUM})$"),
    "top":     re.compile(r"^top:(\w+)$"),
    "gauge":   re.compile(rf"^gauge:(\w+)(>=|<=)({NUM})$"),
    "tend":    re.compile(rf"^tend:(\w+)(>=|<=)({NUM})$"),
    "pain":    re.compile(r"^pain:(\w+)$"),
    "age":     re.compile(r"^age:(child|teen|young)$"),
    "turn":    re.compile(r"^turn:(\d+)-(\d+)$"),
    "season":  re.compile(r"^season:(spring|summer|autumn|winter)$"),
    "flag":    re.compile(r"^flag:(\w+)$"),
    "count":   re.compile(rf"^count:(\w+)>=({NUM})$"),
    "mastery": re.compile(rf"^mastery:(\w+)>=({NUM})$"),
    "guest":   re.compile(rf"^guest:(\w+)>=({NUM})$"),
    "rep":     re.compile(rf"^rep>=({NUM})$"),
    "trait":   re.compile(r"^trait:(\w+)$"),
    "mood":    re.compile(r"^mood:(good|normal|low)$"),
    "money":   re.compile(rf"^money>=({NUM})$"),
    "meta":    re.compile(r"^meta:(\w+)$"),
    "runs":    re.compile(rf"^runs>=({NUM})$"),
    "chance":  re.compile(r"^chance:(\d+)$"),
    "birthday": re.compile(r"^birthday:(parent|child)$"),
    "mem":     re.compile(r"^mem:(\w+)$"),
}
EFF_PATTERNS = {
    "stat":   re.compile(r"^stat:(\w+)([+-]\d+)$"),
    "gauge":  re.compile(r"^gauge:(\w+)([+-]\d+)$"),
    "tend":   re.compile(r"^tend:(\w+)([+-]\d+)$"),
    "pain":   re.compile(r"^pain:(\w+)$"),
    "money":  re.compile(r"^money([+-]\d+)$"),
    "item":   re.compile(r"^item:(\w+)([+-]\d+)$"),
    "guest":  re.compile(r"^guest:(\w+)([+-]\d+)$"),
    "rep":    re.compile(r"^rep([+-]\d+)$"),
    "flag":   re.compile(r"^!?flag:(\w+)$"),
    "count":  re.compile(r"^count:(\w+)([+-]\d+)$"),
    "trait":  re.compile(r"^trait:(\w+)$"),
    "loc":    re.compile(r"^loc:(\w+)$"),
    "queue":  re.compile(r"^queue:(\w+)$"),
    "memory": re.compile(r"^memory:(\w+)$"),
    "lock":   re.compile(r"^lock:(\w+)$"),
}

class Report:
    def __init__(self): self.errors, self.warnings = [], []
    def err(self, where, msg): self.errors.append(f"[오류] {where}: {msg}")
    def warn(self, where, msg): self.warnings.append(f"[경고] {where}: {msg}")

def tokenize_condition(text):
    return [t for t in re.split(r"\s*([&|!()])\s*", text.strip()) if t]

def parse_condition(text, where, rep):
    """문법을 확인하고 원자 조건 목록을 돌려준다."""
    if not text.strip():
        return []
    tokens, atoms, depth, expect_operand = tokenize_condition(text), [], 0, True
    for t in tokens:
        if t == "(":
            depth += 1
        elif t == ")":
            depth -= 1
            if depth < 0: rep.err(where, f"괄호가 맞지 않음: {text}")
        elif t in "&|":
            if expect_operand: rep.err(where, f"연산자 위치 오류: {text}")
            expect_operand = True
        elif t == "!":
            pass
        else:
            kind = next((k for k, p in COND_PATTERNS.items() if p.match(t)), None)
            if not kind: rep.err(where, f"알 수 없는 조건 '{t}'")
            else: atoms.append((kind, COND_PATTERNS[kind].match(t).groups()))
            expect_operand = False
    if depth != 0: rep.err(where, f"괄호가 맞지 않음: {text}")
    return atoms

def parse_effects(text, where, rep):
    out = []
    for part in [p.strip() for p in text.split(";") if p.strip()]:
        kind = next((k for k, p in EFF_PATTERNS.items() if p.match(part)), None)
        if not kind: rep.err(where, f"알 수 없는 효과 '{part}'")
        else: out.append((kind, EFF_PATTERNS[kind].match(part).groups()))
    return out

def main(folder):
    d = Path(folder)
    load = lambda n: json.loads((d / f"{n}.json").read_text(encoding="utf-8"))
    stats, acts, guests, reqs, events = load("stats"), load("activities"), load("guests"), load("requests"), load("events")
    items, traits, locs, endings, balance = load("items"), load("traits"), load("locations"), load("endings"), load("balance")
    decor, outfits, bubbles, seasons = load("decor"), load("outfits"), load("bubbles"), load("seasons")
    perks = load("perks")
    rep = Report()

    ids = {
        "stat": {s["id"] for s in stats if s["group"] != "gauge"},
        "gauge": {s["id"] for s in stats if s["group"] == "gauge"} | {"mood"},
        "act": {a["id"] for a in acts}, "cat": {a["category"] for a in acts},
        "guest": {g["id"] for g in guests}, "event": {e["id"] for e in events},
        "item": {i["id"] for i in items}, "trait": {t["id"] for t in traits},
        "loc": {l["id"] for l in locs}, "ending": {e["id"] for e in endings},
        "decor": {x["id"] for x in decor}, "outfit": {o["id"] for o in outfits},
    }
    for name, table in [("activities", acts), ("guests", guests), ("requests", reqs), ("events", events),
                        ("items", items), ("traits", traits), ("locations", locs), ("endings", endings),
                        ("decor", decor), ("outfits", outfits), ("bubbles", bubbles), ("seasons", seasons), ("perks", perks)]:
        seen = set()
        for row in table:
            if row["id"] in seen: rep.err(name, f"id 중복 '{row['id']}'")
            seen.add(row["id"])

    flags_read, flags_set = {}, set()
    tend_axes = {a["id"] for a in (balance.get("tendency") or {}).get("axes", [])}   # 성향 축(규칙 6)
    pain_ids = {p["id"] for p in balance.get("growingPains") or []}                  # 성장통 종류(규칙 3-1)
    queued_events = set()

    def check_cond(text, where):
        for kind, g in parse_condition(text, where, rep):
            ref = {"stat": ("stat", g[0]), "top": ("stat", g[0]), "gauge": ("gauge", g[0]),
                   "guest": ("guest", g[0]), "trait": ("trait", g[0]), "mastery": ("act", g[0]), "mem": ("event", g[0])}.get(kind)
            if ref and g[0] not in ids[ref[0]]: rep.err(where, f"없는 {ref[0]} id '{g[0]}'")
            if kind == "tend" and g[0] not in tend_axes: rep.err(where, f"없는 성향 축 '{g[0]}'")
            if kind == "pain" and g[0] != "any" and g[0] not in pain_ids: rep.err(where, f"없는 성장통 '{g[0]}'")
            if kind == "count" and g[0] not in ids["act"] | ids["cat"] and not g[0].startswith("count_"):
                rep.warn(where, f"자동 기록되지 않는 누적 키 '{g[0]}'(직접 count 효과로 올려야 함)")
            if kind == "flag":
                if not g[0].startswith(FLAG_PREFIXES): rep.err(where, f"플래그 접두어 없음 '{g[0]}'")
                flags_read.setdefault(g[0], where)
            if kind == "meta" and g[0] not in ids["ending"] | ids["trait"]: rep.warn(where, f"meta 대상 '{g[0]}'이 엔딩 id도 특성 id도 아님")

    def check_eff(text, where):
        for kind, g in parse_effects(text, where, rep):
            ref = {"stat": "stat", "gauge": "gauge", "item": "item", "guest": "guest",
                   "trait": "trait", "loc": "loc", "queue": "event", "memory": "event", "lock": "act"}.get(kind)
            if ref and g[0] not in ids[ref]: rep.err(where, f"없는 {ref} id '{g[0]}'")
            if kind == "flag":
                if not g[0].startswith(FLAG_PREFIXES): rep.err(where, f"플래그 접두어 없음 '{g[0]}'")
                flags_set.add(g[0])
            if kind == "queue": queued_events.add(g[0])
            if kind == "tend" and g[0] != "center" and g[0] not in tend_axes: rep.err(where, f"없는 성향 축 '{g[0]}'")
            if kind == "pain" and g[0] != "clear" and g[0] not in pain_ids: rep.err(where, f"없는 성장통 '{g[0]}'")

    for a in acts:
        w = f"activities/{a['id']}"
        check_cond(a["unlock"], w)
        check_eff(a["effects"], w)
        if a["id"] in ids["cat"]: rep.err(w, f"활동 id '{a['id']}'가 분류 이름과 겹침")
        for part in [p.strip() for p in re.split(r"[,;]", a.get("tend") or "") if p.strip()]:   # 활동이 미는 성향(규칙 6)
            m = re.match(r"^(\w+)([+-]\d+)$", part)
            if not m: rep.err(w, f"성향 문법 오류 '{part}'(예: extrovert+1)")
            elif m.group(1) not in tend_axes: rep.err(w, f"없는 성향 축 '{m.group(1)}'")
        if a["targets"] not in (None, "request"): rep.err(w, f"알 수 없는 targets '{a['targets']}'")
        for part in [a["primary"], a.get("secondary")] + a["decrease"]:
            if part and part["stat"] not in ids["stat"] | ids["gauge"]: rep.err(w, f"없는 능력치 '{part['stat']}'")
        if a["location"] and a["location"] not in ids["loc"]: rep.err(w, f"없는 장소 '{a['location']}'")
        sub = a.get("secondary")
        if sub and sub["min"] > sub["max"]: rep.err(w, f"부 능력치 범위가 잘못됨(최소 {sub['min']}, 최대 {sub['max']})")
        sched = balance["schedule"]
        if not a["bands"]:
            rep.err(w, "넣을 수 있는 시간대(bands)가 비어 있음")
        else:
            for b in a["bands"]:
                if b not in sched["bands"]: rep.err(w, f"알 수 없는 시간대 '{b}'")
            fits = lambda limits: any(b in limits and a["ap"] <= limits[b] for b in a["bands"])
            if not a.get("unlock"):
                if not fits(sched["apByStage"]["child"]):
                    rep.err(w, f"AP {a['ap']}가 넣을 수 있는 시간대의 유년기 한도보다 큼")
            elif not any(fits(l) for l in sched["apByStage"].values()):
                rep.err(w, f"AP {a['ap']}가 넣을 수 있는 시간대의 어느 연령 한도보다도 큼")
    for g in guests:
        w = f"guests/{g['id']}"
        check_cond(g["visit"], w)
        if g["likes"] not in ids["item"]: rep.err(w, f"없는 선물 '{g['likes']}'")
        for lv, ev in g["episodes"].items():
            if ev not in ids["event"]: rep.err(w, f"없는 에피소드 이벤트 '{ev}'")
            queued_events.add(ev)
        if not any(r["guest"] == g["id"] for r in reqs): rep.warn(w, "의뢰가 하나도 없음(친밀도를 올릴 경로 확인 필요)")
        if not g["gift"]: rep.warn(w, "선물 장식(gift)이 정해지지 않음")
        elif g["gift"] not in ids["decor"]: rep.err(w, f"없는 장식 '{g['gift']}'(gift)")
        if g.get("meetAt") and g["meetAt"] not in ids["loc"]: rep.err(w, f"없는 장소 '{g['meetAt']}'(meetAt)")
    def check_choices(choices, w):
        for i, c in enumerate(choices):
            cw = f"{w}/선택지{i+1}"
            check_cond(c["condition"], cw); check_eff(c["effects"], cw)
            if c["tag"] is not None and c["tag"] != "glad" and c["tag"] not in ids["stat"]:
                rep.err(cw, f"알 수 없는 표시 '{c['tag']}'(tag)")

    for r in reqs:
        w = f"requests/{r['id']}"
        if r["guest"] not in ids["guest"]: rep.err(w, f"없는 손님 '{r['guest']}'")
        check_cond(r["appear"], w)
        check_eff(r["growth"], w)
        check_choices(r["choices"], w)
        if all(c["condition"] for c in r["choices"]): rep.warn(w, "조건 없는 선택지가 없음(막다른 화면 위험)")
    def scene_outfit_exists(name):
        return any(f"{st['id']}_{name}" in ids["outfit"] for st in balance["stages"])

    for e in events:
        w = f"events/{e['id']}"
        check_cond(e["condition"], w); check_eff(e["effects"], w)
        if e.get("speaker") and e["speaker"] not in ids["guest"]: rep.err(w, f"없는 손님 '{e['speaker']}'(speaker)")
        if e.get("speakerFace"):   # 손님 표정(2026-11-20): speaker가 있을 때만, presentation.guestFaces 안의 이름
            if not e.get("speaker"): rep.err(w, "speaker 없이 speakerFace만 있음")
            elif e["speakerFace"] not in ((balance.get("presentation") or {}).get("guestFaces") or []): rep.err(w, f"없는 손님 표정 '{e['speakerFace']}'")
        # 장면 옷(2026-11-26): 어느 단계에든 <단계>_<이름> 복장이 있어야 함
        if e.get("outfit") and not scene_outfit_exists(e["outfit"]): rep.err(w, f"장면 옷 '{e['outfit']}'에 맞는 복장이 어느 단계에도 없음")
        check_choices(e["choices"], w)
        if e["choices"] and all(c["condition"] for c in e["choices"]): rep.warn(w, "조건 없는 선택지가 없음(막다른 화면 위험)")
        if e["timing"] not in TIMINGS: rep.err(w, f"알 수 없는 timing '{e['timing']}'")
        if (e["kind"] == "talk") != (e["timing"] == "plan"): rep.err(w, "부모 대화(kind talk)는 timing plan으로만 씀")
        if e["timing"] in ("opening", "ending") and e["choices"]: rep.err(w, "오프닝·떠나는 날 이벤트에는 선택지를 둘 수 없음")
        # 딸의 편지(2026-12-09): 기억을 남기는 이벤트는 편지 문장이 있어야 회고 편지에 나온다
        if e.get("memory") and not (e.get("letter") or "").strip(): rep.warn(w, "기억을 남기는 이벤트인데 편지 문장(letter)이 비어 있음")
    for i in items:
        check_cond(i["sell"] or "", f"items/{i['id']}"); check_eff(i["use"], f"items/{i['id']}")
        for gid in i["likedBy"]:
            if gid not in ids["guest"]: rep.err(f"items/{i['id']}", f"없는 손님 '{gid}'")
        if i["outfit"] is not None and i["outfit"] not in ids["outfit"]: rep.err(f"items/{i['id']}", f"없는 복장 '{i['outfit']}'")
    # 특성·시작 혜택 보정(규칙 6·11): activity_bonus(target = 활동 id 또는 분류), shop_income(target 없음)
    def check_mod(mod, where):
        if not mod: return
        if mod.get("type") == "activity_bonus":
            if mod.get("target") not in ids["act"] | ids["cat"]: rep.err(where, f"보정 대상 '{mod.get('target')}'이 활동 id도 분류도 아님")
        elif mod.get("type") == "shop_income":
            if mod.get("target"): rep.err(where, "shop_income 보정에는 대상(target)을 두지 않음")
        else: rep.err(where, f"알 수 없는 보정 종류 '{mod.get('type')}'")

    for t in traits:
        check_cond(t["gain"], f"traits/{t['id']}")
        check_mod(t.get("modifier"), f"traits/{t['id']}")

    # 시작 혜택(규칙 11): 열림 조건은 다회차 조건만, 비용 0 이상, 시작 효과, 보정
    for p in perks:
        where = f"perks/{p['id']}"
        check_cond(p["unlock"], where)
        for kind, _ in parse_condition(p["unlock"], where, Report()):
            if kind not in ("meta", "runs"): rep.err(where, f"열림 조건에는 meta:·runs>=만 쓸 수 있음('{kind}')")
        if p["cost"] < 0: rep.err(where, "비용(cost)은 0 이상")
        check_eff(p["start"], where)
        check_mod(p.get("modifier"), where)
    if perks and ((balance.get("perks") or {}).get("pointsPerEnding") or 0) < 1:
        rep.err("balance/perks", "pointsPerEnding은 1 이상")
    for l in locs:
        check_cond(l["unlock"], f"locations/{l['id']}")
        for ev in l["randomEvents"] + (l.get("duskEvents") or []):
            if ev not in ids["event"]: rep.err(f"locations/{l['id']}", f"없는 이벤트 '{ev}'")
            elif next(e for e in events if e["id"] == ev)["timing"] != "during":
                rep.err(f"locations/{l['id']}", f"활동 중 이벤트가 아님 '{ev}'")
            queued_events.add(ev)
    stage_ids = [s["id"] for s in balance["stages"]]
    season_ids = {x["id"] for x in seasons}
    # 종류의 동작 표: 표가 쓰는 종류는 모두 여기 있어야 한다
    types = balance.get("types") or {}
    item_cats = {c["id"]: c for c in types.get("itemCategories") or []}
    outfit_kinds = {k["id"]: k for k in types.get("outfitKinds") or []}
    decor_kinds = {k["id"]: k for k in types.get("decorKinds") or []}
    decor_slots = [x["id"] for x in (balance.get("ui") or {}).get("decorSlots") or []]
    def kind_is(table, key, flag): return bool((table.get(key) or {}).get(flag))
    for x in decor:
        w = f"decor/{x['id']}"
        check_cond(x["condition"], w)
        if x["kind"] not in decor_kinds: rep.err(w, f"알 수 없는 종류 '{x['kind']}'")
        if x["slot"] not in decor_slots: rep.err(w, f"알 수 없는 칸 '{x['slot']}'")
    for o in outfits:
        w = f"outfits/{o['id']}"
        if not o.get("name"): rep.err(w, "복장의 name이 비어 있음")
        if o.get("modifier") and not kind_is(outfit_kinds, o["kind"], "outing"): rep.err(w, "외출복이 아닌 복장에 modifier가 있음")
        else: check_mod(o.get("modifier"), w)
        if o["stage"] not in stage_ids: rep.err(w, f"없는 나이대 '{o['stage']}'")
        if o["kind"] not in outfit_kinds: rep.err(w, f"알 수 없는 종류 '{o['kind']}'")
        if kind_is(outfit_kinds, o["kind"], "seasonal") and (o["season"] is None or o["season"] not in season_ids):
            rep.err(w, f"평상복의 계절이 계절표에 없음 '{o['season']}'")
        if o["source"] != "default" and o["source"] not in ids["item"]:
            rep.err(w, f"얻는 방법(source)이 default도 아이템 id도 아님 '{o['source']}'")
    for stage in dict.fromkeys(o["stage"] for o in outfits):
        casual = sum(1 for o in outfits if o["stage"] == stage and kind_is(outfit_kinds, o["kind"], "seasonal"))
        if casual != len(seasons): rep.warn("outfits", f"나이대 '{stage}'의 계절 평상복이 {casual}벌(계절마다 1벌)")
    for x in bubbles:
        w = f"bubbles/{x['id']}"
        check_cond(x["condition"], w)
        if x["screen"] not in BUBBLE_SCREENS: rep.err(w, f"알 수 없는 화면 '{x['screen']}'")
        if not x.get("once") and re.search(r"(?<!!)mem:", x["condition"] or ""):
            rep.warn(w, "기억 조건(mem:)을 쓰는 한마디인데 once가 아님")
    for season in balance["prototype"]["seasons"]:
        if season not in season_ids: rep.err("seasons", f"계절 '{season}'이 계절표에 없음")
    for season in [x["id"] for x in seasons]:
        if season not in balance["prototype"]["seasons"]: rep.err("seasons", f"prototype.seasons에 없는 계절 '{season}'")
    for key, eff in balance["conversation"]["effects"].items(): check_eff(eff, f"balance/conversation.{key}")
    for pain in balance.get("growingPains") or []:   # 성장통 종류(규칙 3-1)
        w = f"balance/growingPains.{pain['id']}"
        check_eff(pain.get("perTurn", ""), w)
        check_eff(pain.get("resolveEffects", ""), w)
        if pain.get("maxTurns", 0) < 1: rep.err(w, "maxTurns는 1 이상")
    for t in balance["growth"].get("talent") or []:   # 재능표(규칙 1): 분류·배율·숙련 승급
        w = "balance/growth.talent"
        check_cond(t["if"], w)
        if t.get("category") is not None and t["category"] not in ids["cat"]: rep.err(w, f"없는 활동 분류 '{t['category']}'")
        if (t.get("multiplier") or 0) <= 0: rep.err(w, "multiplier는 0보다 커야 함")
        if (t.get("masteryStep") or 0) < 0: rep.err(w, "masteryStep은 0 이상")
    festival = balance.get("festival")   # 축제 판정(규칙 7)
    if festival:
        w = "balance/festival"
        if festival["season"] not in season_ids: rep.err(w, f"없는 계절 '{festival['season']}'")
        if festival.get("prepFlag") and not festival["prepFlag"].startswith(FLAG_PREFIXES): rep.err(w, f"플래그 접두어 없음 '{festival['prepFlag']}'")
        for entry in festival.get("entries") or []:
            if entry["stat"] not in ids["stat"]: rep.err(w, f"없는 능력치 '{entry['stat']}'")
            if entry["fromStage"] not in stage_ids: rep.err(w, f"없는 나이대 '{entry['fromStage']}'")
        grades = festival.get("grades") or []
        for i, grade in enumerate(grades):
            check_eff(grade.get("effects", ""), f"{w}.{grade['id']}")
            for stage in (grade.get("min") or {}):
                if stage not in stage_ids: rep.err(w, f"없는 나이대 '{stage}'")
            if i == len(grades) - 1 and grade.get("min"):
                rep.err(w, "마지막 상(참가상)에는 기준(min)을 두지 않음")
    if balance["hint"]["nearEndingFrom"] not in stage_ids:
        rep.err("balance/hint", f"없는 나이대 '{balance['hint']['nearEndingFrom']}'")
    for stage in (balance["festival"].get("cg") or {}):
        if stage not in stage_ids: rep.err("balance/festival", f"없는 나이대 '{stage}'(cg)")
    # 타이틀 그림 돌려쓰기(04 236)
    title_arts = (balance.get("title") or {}).get("arts") or []
    if any(not (a or "").strip() for a in title_arts): rep.err("balance/title", "빈 그림 이름")
    for a in sorted({a for a in title_arts if (a or "").strip() and title_arts.count(a) > 1}):
        rep.err("balance/title", f"겹친 그림 '{a}'")
    # 엔딩 힌트·딸의 편지(2026-12-09)
    levels = balance["hint"].get("levels") or []
    if not levels or levels[-1]["atLeast"] != 0 or any(a["atLeast"] <= b["atLeast"] for a, b in zip(levels, levels[1:])):
        rep.err("balance/hint", "levels는 기준이 큰 것부터, 마지막 기준은 0")
    if (balance["hint"].get("maxLines") or 0) < 1: rep.err("balance/hint", "maxLines는 1 이상")
    for opener in balance["ending"].get("letterOpeners") or []:
        if opener["stage"] not in stage_ids: rep.err("balance/ending", f"없는 나이대 '{opener['stage']}'(letterOpeners)")
    if not balance["ending"].get("letterClosings"): rep.err("balance/ending", "letterClosings가 비어 있음")
    for stage in balance["bubble"]["quietStages"]:
        if stage not in stage_ids: rep.err("balance/bubble", f"없는 나이대 '{stage}'")
    for stage in balance["wardrobe"]["refuseStages"]:
        if stage not in stage_ids: rep.err("balance/wardrobe", f"없는 나이대 '{stage}'(refuseStages)")
    if balance["wardrobe"]["delegateFrom"] not in stage_ids:
        rep.err("balance/wardrobe", f"없는 나이대 '{balance['wardrobe']['delegateFrom']}'(delegateFrom)")
    sick = balance["wardrobe"].get("sickOutfit")
    if sick and not scene_outfit_exists(sick): rep.err("balance/wardrobe", f"장면 옷 '{sick}'에 맞는 복장이 어느 단계에도 없음(sickOutfit)")
    for i in items:
        if i["category"] not in item_cats: rep.err(f"items/{i['id']}", f"알 수 없는 종류 '{i['category']}'")
        elif kind_is(item_cats, i["category"], "wardrobe") and i["outfit"] is None: rep.err(f"items/{i['id']}", "의상인데 outfit이 비어 있음")
    for key in ("tired", "bias", "good", "normal", "low"):
        if key not in balance["presentation"]["faces"]: rep.err("balance/presentation", f"표정 '{key}'가 faces에 없음")
    if (balance["presentation"].get("photoDecorMax") or 0) < 0: rep.err("balance/presentation", "photoDecorMax는 0 이상이어야 함")
    if (balance["guest"].get("giftPerTurn") or 0) < 0: rep.err("balance/guest", "giftPerTurn는 0 이상이어야 함")
    if (balance["presentation"].get("tiredFatigue") or 0) < 1: rep.err("balance/presentation", "tiredFatigue는 1 이상이어야 함")
    for slot in balance["skipYear"]["schedule"]:
        pair = slot.split(":")
        if len(pair) != 2 or pair[0] not in balance["schedule"]["bands"] or pair[1] not in ids["act"]:
            rep.err("balance/skipYear", f"일정 형식이 잘못됨 '{slot}'(시간대:활동)")
    if balance["fatigue"]["collapseLock"] not in ids["act"]:
        rep.err("balance/fatigue.collapseLock", f"없는 act id '{balance['fatigue']['collapseLock']}'")
    sound = balance.get("sound")
    if sound:
        cues = sound.get("cues") or {}
        for part in ("music", "ambience", "hooks", "eventCues"):
            for cue in (sound.get(part) or {}).values():
                if cue not in cues: rep.err("balance/sound", f"없는 소리 '{cue}'({part})")
        for key in (sound.get("music") or {}):
            if key not in SOUND_SCREENS: rep.err("balance/sound", f"알 수 없는 화면 '{key}'(music)")
        for key in (sound.get("ambience") or {}):
            if key not in season_ids: rep.err("balance/sound", f"없는 계절 '{key}'(ambience)")
        for key in (sound.get("eventCues") or {}):
            if key not in ids["event"]: rep.err("balance/sound", f"없는 이벤트 '{key}'(eventCues)")
    # 반복 줄이기·손님 만남(2026-12-09)
    repeat = balance["growth"].get("repeatInTurn")
    if not repeat or repeat[0] != 1.0 or any(v < 0 or v > 1 for v in repeat):
        rep.err("balance/growth", "repeatInTurn이 비었거나 첫 값이 1이 아니거나 0~1 밖")
    gb = balance["guest"]
    if gb.get("greetYears", 0) < 0 or gb.get("outingMeetChance", 0) < 0 or gb.get("outingMeetChance", 0) > 100:
        rep.err("balance/guest", "greetYears·outingMeetChance가 0 미만이거나 확률이 100 초과")
    stage_list = [x["id"] for x in balance["stages"]]
    for key in (balance["highlight"].get("statLines") or {}):
        stat, dot, stage = key.partition(".")
        ok = (stat in stage_list) if not dot else (stat in ids["stat"] and stage in stage_list)
        if not ok: rep.err("balance/highlight", f"statLines의 열쇠 '{key}'가 <나이대>·<능력치 id>.<나이대>가 아님")
    steps = (balance.get("ui") or {}).get("arrowSteps")
    if steps is not None and (not steps or steps[0] < 1 or any(b <= a for a, b in zip(steps, steps[1:]))):
        rep.err("balance/ui", "arrowSteps가 1 이상의 오름차순이 아님")
    ui = balance.get("ui")
    if ui is not None:
        def blank(v): return not isinstance(v, str) or not v.strip()
        lines = ui.get("lines") or {}
        if (blank(ui.get("shopName")) or blank(ui.get("defaultChildName"))
                or any(blank(lines.get(k)) for k in ("newGamePreview", "consultWish", "consultOther"))):
            rep.err("balance/ui", "shopName·defaultChildName이 비었거나 lines(newGamePreview·consultWish·consultOther)에 빠진 칸이 있음")
        # 이름표: 표가 쓰는 분류·종류 id는 모두 화면 이름이 있어야 한다(새 분류는 이름만 더하면 됨)
        names = ui.get("names") or {}
        moods3 = ("good", "normal", "low")
        stage_ids3 = [x["id"] for x in balance["stages"]]
        talk_kinds = list(balance["conversation"]["effects"])
        gauge_ids = [x["id"] for x in stats if x["group"] == "gauge"] + ["mood"]
        needed = [
            ("mood", moods3), ("moodWhen", moods3), ("stage", stage_ids3), ("talkStaging", stage_ids3),
            ("parent", ("mom", "dad")),
            ("activityCategory", [a["category"] for a in acts]), ("itemCategory", [i["category"] for i in items]),
            ("outfitKind", [o["kind"] for o in outfits]), ("eventKind", [e["kind"] for e in events]),
            ("guestKind", [g["kind"] for g in guests]), ("talkKind", talk_kinds), ("talkLine", talk_kinds),
            ("gauge", ("mood",)), ("gaugeUp", gauge_ids), ("gaugeDown", gauge_ids),
        ]
        for group, used in needed:
            for key in dict.fromkeys(x for x in used if x is not None):
                if blank((names.get(group) or {}).get(key)):
                    rep.err("balance/ui", f"names.{group}에 '{key}'의 이름이 없음")
        for kind in dict.fromkeys(g["kind"] for g in guests):
            if sum(1 for x in ui.get("guestGroups") or [] if kind in (x.get("kinds") or [])) != 1:
                rep.err("balance/ui", f"guestGroups에 손님 종류 '{kind}'가 없거나 두 번 들어 있음")
        for key in ART_NAME_KEYS:
            if blank((ui.get("artNames") or {}).get(key)):
                rep.err("balance/ui", f"artNames에 '{key}' 이름 틀이 없음")
        if blank(balance["wardrobe"].get("standName")): rep.err("balance/wardrobe", "standName(딸 그림 이름 틀)이 비어 있음")
        looks = ui.get("particles") or {}
        for x in seasons:
            if x.get("particle") and x["particle"] not in looks:
                rep.err(f"seasons/{x['id']}", f"ui.particles에 없는 날림 효과 '{x['particle']}'")
        for key, look in looks.items():
            look = look or {}
            color, alpha, flat = look.get("color"), look.get("alpha", -1), look.get("flat", -1)
            if (not isinstance(color, str) or re.fullmatch(r"#[0-9A-Fa-f]{6}", color) is None
                    or alpha < 0 or alpha > 1 or flat <= 0 or flat > 1):
                rep.err("balance/ui", f"particles.{key}의 color가 #RRGGBB가 아니거나 alpha가 0~1 밖이거나 flat이 0 초과 1 이하가 아님")
    grade = (balance.get("ui") or {}).get("grade")
    if grade:
        def out(v, top): return v is None or v < 0 or v > top
        def not_color(c): return not isinstance(c, str) or re.fullmatch(r"#[0-9A-Fa-f]{6}", c) is None
        if out(grade.get("saturation"), 2) or out(grade.get("contrast"), 2):
            rep.err("balance/ui", "grade.saturation·contrast가 0~2 밖")
        if any(out(grade.get(k), 1) for k in ("warm", "vignette", "grain", "uiWarm")):
            rep.err("balance/ui", "grade.warm·vignette·grain·uiWarm이 0~1 밖")
        lo, hi = grade.get("liftLow", -1), grade.get("liftHigh", -1)
        if not (0 <= lo < hi <= 255):
            rep.err("balance/ui", "grade.liftLow·liftHigh가 0 ≤ low < high ≤ 255가 아님")
        if not_color(grade.get("warmColor")) or not_color(grade.get("vignetteColor")):
            rep.err("balance/ui", "grade.warmColor·vignetteColor가 #RRGGBB가 아님")
    tutorial = balance.get("tutorial")
    if tutorial:
        check_cond(tutorial.get("when") or "", "balance/tutorial")
        categories = {a["category"] for a in acts}
        seen = set()
        for step in tutorial.get("steps") or []:
            if step.get("turn", 0) < 1: rep.err("balance/tutorial", f"턴이 1보다 작음 '{step.get('turn')}'")
            if not (step.get("guide") or "").strip(): rep.err("balance/tutorial", f"{step.get('turn')}턴 안내 문구가 비어 있음")
            for key in step.get("open") or []:
                if key != "talk" and key not in categories: rep.err("balance/tutorial", f"알 수 없는 분류 '{key}'(open)")
                if key in seen: rep.err("balance/tutorial", f"같은 분류가 두 단계에 있음 '{key}'")
                seen.add(key)
    if not balance.get("stages"): rep.err("balance/stages", "연령 단계가 비어 있음")
    for s in balance.get("stages", []):
        if s["id"] not in balance["schedule"]["apByStage"]:
            rep.err("balance/stages", f"'{s['id']}'의 AP 한도가 schedule.apByStage에 없음")
        if s["turns"] < 1: rep.err("balance/stages", f"'{s['id']}'의 턴 수가 1보다 작음")
    for season in balance["wardrobe"]["seasonVariant"]:
        if season not in balance["prototype"]["seasons"]: rep.err("balance/wardrobe", f"없는 계절 '{season}'")
    for stage, place in balance["standing"]["daughter"].items():
        if stage not in [s["id"] for s in balance["stages"]]: rep.err("balance/standing", f"없는 나이대 '{stage}'")
        if place["scale"] <= 0: rep.err("balance/standing", f"'{stage}'의 배율이 0 이하")
    defaults = [e for e in endings if not e["requires"].strip()]
    if len(defaults) != 1: rep.err("endings", f"조건 없는 기본 엔딩이 {len(defaults)}개(정확히 1개여야 함)")
    for e in endings:
        check_cond(e["requires"], f"endings/{e['id']}"); check_cond(e["childWish"], f"endings/{e['id']}")
        w = f"endings/{e['id']}"
        g = e.get("grade")   # 엔딩 등급(규칙 9-2)
        if g is not None and g.get("conditions") is not None:   # 여러 조건 등급(2026-12-09)
            if g.get("by") is not None or g.get("steps") is not None: rep.err(w, "grade에 conditions와 by·steps를 같이 씀")
            if len(g["conditions"]) != 2: rep.err(w, "grade.conditions는 2개여야 함(2단계·3단계)")
            for cond in g["conditions"]: check_cond(cond, w)
        elif g is not None:
            kind, _, sid = (g.get("by") or "").partition(":")
            if not ((kind == "stat" and sid in ids["stat"]) or (kind == "gauge" and sid in ids["gauge"])):
                rep.err(w, f"grade.by '{g.get('by')}'가 성장 능력치도 관리 게이지도 아님")
            steps = g.get("steps") or []
            if len(steps) != 2 or steps[0] >= steps[1]: rep.err(w, "grade.steps는 오름차순 2개여야 함")
        if e.get("epilogueByGrade") is not None and len(e["epilogueByGrade"]) != 3: rep.err(w, "epilogueByGrade는 3단계여야 함")

    for f, where in flags_read.items():
        if f not in flags_set: rep.warn(where, f"플래그 '{f}'를 설정하는 곳이 없음(영원히 열리지 않을 수 있음)")
    for e in events:
        if e["timing"] == "during" and e["id"] not in queued_events:
            rep.warn(f"events/{e['id']}", "활동 중 이벤트인데 어느 장소에도 연결되지 않음")
        if e["kind"] == "guest" and e["id"] not in queued_events:
            rep.warn(f"events/{e['id']}", "손님 에피소드인데 손님표에 연결되지 않음")

    for line in rep.errors + rep.warnings: print(line)
    print(f"\n검사 완료: 오류 {len(rep.errors)}건, 경고 {len(rep.warnings)}건 "
          f"(활동 {len(acts)}, 손님 {len(guests)}, 의뢰 {len(reqs)}, 이벤트 {len(events)}, 엔딩 {len(endings)})")
    return 1 if rep.errors else 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1] if len(sys.argv) > 1 else "data/prototype"))
