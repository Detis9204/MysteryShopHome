# 연령 전환 4개 + 새 역할 5개 대본 초안(2026-11-26, 01 규칙 8-1).
#   python docs/drafts/age_script.py doc   → docs/11-event-script.md 의 연령·역할 절을 다시 씀
#   python docs/drafts/age_script.py data  → data/full/events.json 에 반영(확정 뒤에만)
# 부모는 {parent}로만 부른다. 효과 수치는 모두 [조정값]. 판정 방식(강제·턴·조건)은 지금 데이터와 같다.
import json, sys, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))

# (id, 묶음 age|role, 제목, timing, 조건, 강제, 우선순위, 그림, [대사], [(선택지, 조건, 효과, 표시)], 효과)
EVENTS = [
("ev_age_moving", "age", "이사 온 날", "opening", "", False, 50, None,
 ["골목 끝, 오래된 가게 ‘해거름 상회’. 오늘부터 {child}와 {parent}의 집이다.",
  "짐을 다 풀고 나서 가게 기둥에 {child}의 키를 처음 표시했다.",
  "\"{parent}, 이 줄 매년 그어 줄 거지?\" 그때, 아무도 없는 진열장 쪽에서 작은 방울 소리가 났다."],
 [], "flag:ev_age_moving_seen"),
("ev_age_teen", "age", "사춘기 진입", "after", "age:teen & !flag:ev_age_teen_seen", True, 1, "cg_age_teen",
 ["열세 살 봄, 등굣길 골목 어귀에서 {child}가 걸음을 멈췄다.",
  "\"{parent}, 이제 등굣길 같이 안 가도 돼.\" 그러고는 뒤돌아보지 않고 뛰어갔다.",
  "그날 저녁 방을 정리하던 {child}가 낡은 곰 인형을 안고 한참 서 있었다."],
 [("곰 인형을 방 선반 맨 위에 앉혀 둔다", "", "gauge:bond+3; flag:ev_teen_bear_room", None),
  ("곰 인형을 가게 진열장에 맡긴다", "", "gauge:mood+1; stat:appraisal+2; flag:ev_teen_bear_shop", None)],
 "flag:ev_age_teen_seen; memory:ev_age_teen"),
("ev_age_young", "age", "청년기 진입", "after", "age:young & !flag:ev_age_young_seen", True, 1, "cg_age_young",
 ["가게 문을 닫은 밤, {child}가 계산대에 턱을 괴고 앉았다.",
  "\"{parent}, 나 하고 싶은 일이 생긴 것 같아.\"",
  "\"{dream}\""],
 [("끝까지 이야기를 들어 준다", "", "gauge:bond+3", None),
  ("\"{child}라면 뭐든 잘할 거야.\"", "", "gauge:mood+1; gauge:bond+2", None)],
 "flag:ev_age_young_seen; memory:ev_age_young"),
("ev_age_leave", "age", "떠나는 날", "ending", "", False, 50, None,
 ["떠나는 날 아침, 가게 기둥에 마지막 줄을 그었다. 아홉 살의 첫 줄이 까마득히 아래에 있었다.",
  "\"{parent}, 이 줄들 지우지 마. 가끔 와서 볼 거야.\"",
  "진열장 쪽에서, 처음 이사 온 날과 같은 작은 방울 소리가 났다."],
 [], ""),
("ev_role_counter", "role", "열 살, 계산대 맡기", "after", "turn:5-5", True, 10, None,
 ["오늘부터 {child}가 계산대를 맡기로 했다. 거스름돈을 세는 손이 진지하다.",
  "첫 손님이 나가자 {child}가 작게 주먹을 쥐었다. \"한 번도 안 틀렸어!\""],
 [], "stat:appraisal+3; flag:ev_role_counter_seen; memory:ev_role_counter"),
("ev_role_appraise", "role", "열두 살, 의뢰 물건 직접 감정", "after", "turn:13-13", True, 10, None,
 ["손님이 맡긴 낡은 회중시계를 {child}가 먼저 들여다보았다.",
  "\"{parent}, 이거 내가 감정해 봐도 돼?\" 돋보기를 쥔 손에 힘이 들어가 있다."],
 [("감정을 끝까지 맡겨 본다", "stat:appraisal>=60", "stat:appraisal+5; rep+1", "appraisal"),
  ("옆에서 하나씩 같이 짚어 준다", "", "stat:appraisal+3; gauge:bond+2", None)],
 "flag:ev_role_appraise_seen; memory:ev_role_appraise"),
("ev_role_festival", "role", "열네 살, 혼자 축제 출품", "after", "turn:21-21", True, 10, None,
 ["\"올해 가을 축제, 나 혼자 출품해 볼래. {parent}는 손대지 마.\"",
  "{child}가 출품 신청서에 또박또박 이름을 적었다."],
 [("필요하면 말하라고만 하고 지켜본다", "", "gauge:mood+1; tend:extrovert+1", None),
  ("준비할 재료값을 조금 보태 준다", "money>=20", "money-20; gauge:bond+2", None)],
 "flag:ev_role_festival_seen; memory:ev_role_festival"),
("ev_role_shopday", "role", "열여섯 살, 가게 하루 맡기", "after", "turn:29-29", True, 10, None,
 ["{parent}가 동네 상인 모임에 가는 날, 가게 하루를 {child}에게 통째로 맡겼다.",
  "저녁에 돌아오니 장부 맨 아래에 한 줄이 적혀 있었다. \"오늘 보이지 않는 손님 세 분. 모두 웃으며 가심.\""],
 [], "stat:appraisal+3; stat:social+3; rep+1; flag:ev_role_shopday_seen; memory:ev_role_shopday"),
("ev_role_career", "role", "열일곱 살, 진로 체험", "after", "turn:33-33", True, 10, None,
 ["학교 진로 체험 주간. {child}가 하고 싶은 일을 하루 해 보고 돌아왔다.",
  "\"생각보다 힘들었어. 근데… 더 해 보고 싶어.\" {child}의 눈이 반짝였다."],
 [("어떤 하루였는지 처음부터 들려 달라고 한다", "", "gauge:bond+3", None),
  ("다음 체험도 응원하겠다고 한다", "", "gauge:mood+1; tend:dreamer+1", None)],
 "flag:ev_role_career_seen; memory:ev_role_career"),
]


def events():
    return [{"id": eid, "kind": kind, "timing": timing, "condition": cond, "forced": forced, "priority": prio,
             "repeat": "once", "carryOver": 0, "speaker": None, "speakerFace": None, "crisis": False, "lines": lines,
             "choices": [{"text": t, "condition": c, "effects": e, "tag": tg} for t, c, e, tg in ch],
             "effects": eff, "memory": "memory:" in eff, "cg": cg, "_title": title}
            for eid, kind, title, timing, cond, forced, prio, cg, lines, ch, eff in EVENTS]


def doc():
    out = ["## 연령 전환 4개·새 역할 5개 (기본안, 확인 필요, 2026-11-26 — `04` 151~155, 데이터에는 확인 뒤 넣음)", "",
           "규칙 8-1. 연령 전환은 이사 온 날(오프닝)·사춘기 진입·청년기 진입·떠나는 날(회고 4단계). 새 역할은 그 나이가 된 첫 봄 정산 뒤 강제 이벤트(10세 5턴·12세 13턴·14세 21턴·16세 29턴·17세 33턴). "
           "판정 방식은 지금 데이터 그대로이고 대사와 선택지만 정식으로 채웠다. 첫 줄과 마지막 줄의 ‘작은 방울 소리’로 처음과 끝을 잇는다(수미상관).", ""]
    for e in events():
        out.append(f"**{e['_title']}** (`{e['id']}`)")
        out.append("")
        for l in e["lines"]: out.append(f"> {l}")
        out.append("")
        if e["choices"]:
            out.append("- 선택: " + " / ".join(c["text"] + (f" ({c['condition']})" if c["condition"] else "") for c in e["choices"]))
            out.append("")
    return "\n".join(out)


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from script_doc import write_section
        write_section("age", doc())
        print("doc ok", len(EVENTS))
    elif mode == "data":
        p = os.path.join(ROOT, "data", "full", "events.json")
        evs = json.load(open(p, encoding="utf-8"))
        new = {e["id"]: {k: v for k, v in e.items() if not k.startswith("_")} for e in events()}
        evs = [new.pop(e["id"]) if e["id"] in new else e for e in evs]
        evs += list(new.values())
        open(p, "w", encoding="utf-8").write(json.dumps(evs, ensure_ascii=False, indent=2) + "\n")
        print("data ok")
