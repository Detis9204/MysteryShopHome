# 부모 대화 풀 24개 초안(2026-11-28, 01 규칙 3 — 나이대별 8개씩, 사용자 확정 수량).
#   python docs/drafts/talk_script.py doc         → docs/11-event-script.md 의 부모 대화 절을 다시 씀
#   python docs/drafts/talk_script.py data [루트]  → data/full/events.json 에 반영(확정 뒤에만. 루트를 주면 그 복사본에)
# 대화는 일정 짜기 단계에서 딸이 먼저 꺼내는 첫마디 한 줄이다(화면은 첫 줄만 보여 줌). 부모가 칭찬·타이르기·이야기 듣기로 답하면
# balance conversation.effects 와 이 대화의 effects 가 함께 적용된다. 부모는 {parent}로만 부른다. 효과는 모두 [조정값].
import json, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))

# (id, 나이대, 조건, 우선순위, 첫마디, 효과)
TALKS = [
    # 유년기 — 무릎에 앉아서
    ("talk_c_school", "child", "age:child & turn:2-8 & chance:50", 40, "학교에서 우리 가게 얘기했더니, 다들 놀러 오고 싶대!", "tend:extrovert+1"),
    ("talk_c_bell", "child", "age:child & turn:3-16 & chance:40", 45, "진열장 방울 소리, {parent}는 정말 하나도 안 들려?", "tend:dreamer+1"),
    ("talk_c_guest", "child", "age:child & guest:dokkaebi>=1", 25, "{parent}, 저녁에 오는 뿔 달린 손님 있잖아. 나한테 놋쇠 단추 줬어!", ""),
    ("talk_c_friend", "child", "age:child & guest:friend>=2", 28, "윤서랑 비밀 기지 만들었어. 어딘지는 {parent}한테도 비밀!", "tend:extrovert+1"),
    ("talk_c_shop", "child", "age:child & count:serve>=4", 32, "손님이 나보고 ‘꼬마 사장님’이래. 헤헤.", "stat:social+1"),
    ("talk_c_study", "child", "age:child & count:learn>=6", 30, "공부는 재밌는데… 가끔은 그냥 놀고 싶어.", ""),
    ("talk_c_height", "child", "age:child & season:spring & turn:5-16 & chance:50", 35, "{parent}, 기둥 줄 보니까 나 진짜 많이 컸다. 그치?", ""),
    ("talk_c_night", "child", "age:child & season:winter & turn:8-16", 38, "{parent}, 밤에 창문 밖에서 누가 노래해. 무서운 거 아니지?", "tend:dreamer+1"),
    # 사춘기 — 방문 너머로
    ("talk_t_door", "teen", "age:teen & turn:17-20", 25, "…방에 들어올 땐 노크해 줘. 그게 다야.", "tend:extrovert-1"),
    ("talk_t_fight", "teen", "age:teen & mood:low", 20, "친구랑 좀 싸웠어. 아니, 해결해 달라는 건 아니고.", ""),
    ("talk_t_secret", "teen", "age:teen & guest:yeoro>=2", 28, "여로가 사람 흉내 연습하는 거 알아? …나만 아는 비밀이 좀 많아.", ""),
    ("talk_t_rep", "teen", "age:teen & rep>=2", 30, "요즘 우리 가게 소문 좋대. 나도 좀 보탬이 된 거지?", ""),
    ("talk_t_exam", "teen", "age:teen & count:learn>=15 & chance:50", 33, "시험 기간이라 가게 일 좀 줄여도 돼? 끝나면 몰아서 할게.", ""),
    ("talk_t_dream", "teen", "age:teen & turn:22-28 & chance:50", 35, "{parent}는 어릴 때 뭐가 되고 싶었어?", "tend:dreamer+1"),
    ("talk_t_sight", "teen", "age:teen & turn:25-28", 36, "저녁 손님들… 어른이 되면 정말 안 보이게 될까?", ""),
    ("talk_t_music", "teen", "age:teen & season:summer & chance:50", 40, "요즘 듣는 노래 있는데, {parent}도 들어 볼래? 싫음 말고.", ""),
    # 청년기 — 차 한잔
    ("talk_y_ledger", "young", "age:young & turn:29-30", 25, "장부 보는 법, 이제 제대로 알려 줘. 진지하게.", "stat:appraisal+2"),
    ("talk_y_dream", "young", "age:young & flag:ev_age_young_seen & turn:30-33", 28, "하고 싶은 거, 아직 그대로야. {parent}는 어떻게 생각해?", ""),
    ("talk_y_job", "young", "age:young & count:parttime>=2", 30, "바깥 일 해 보니까 알겠어. {parent}가 얼마나 애썼는지.", ""),
    ("talk_y_guests", "young", "age:young & turn:31-36 & chance:50", 35, "내가 떠나도, 저녁 손님들 잘 부탁해.", ""),
    ("talk_y_album", "young", "age:young & season:summer & chance:50", 40, "앨범 봤어. 아홉 살 때 나 진짜 작았다.", ""),
    ("talk_y_cook", "young", "age:young & chance:50", 45, "오늘 저녁은 내가 할게. 맛없어도 다 먹기다?", ""),
    ("talk_y_promise", "young", "age:young & turn:34-36", 20, "{parent}, 나 없어도 밥 잘 챙겨 먹어. 약속해.", ""),
    ("talk_y_thanks", "young", "age:young & turn:36-36", 10, "…그동안 고마웠어. 그냥, 한 번은 말하고 싶었어.", "gauge:bond+2"),
]
# 지금 있는 대화 중 너무 자주 되풀이되는 것의 반복 간격(목표 18~24회에 맞추려고, [조정값])
EXISTING = {"talk_shop": "once", "talk_tired": "cooldown 6"}
STAGE = {"child": "유년기 — 무릎에 앉아서", "teen": "사춘기 — 방문 너머로", "young": "청년기 — 차 한잔"}


def events():
    return [{"id": i, "kind": "talk", "timing": "plan", "condition": c, "forced": False, "priority": p, "repeat": "once", "carryOver": 0,
             "speaker": None, "speakerFace": None, "crisis": False, "lines": [line], "choices": [], "effects": eff, "memory": False,
             "cg": None, "outfit": None} for i, st, c, p, line, eff in TALKS]


def doc():
    out = ["## 부모 대화 %d개 (기본안, 확인 필요, 2026-11-28 — `04` 176~180, 데이터에는 확인 뒤 넣음)" % len(TALKS), "",
           "규칙 3. 나이대별 8개씩, 모두 한 번만 나오고 딸이 먼저 꺼내는 첫마디 한 줄이다. 지금 있는 5개(첫날·피곤·가게·일상·성장통)는 그대로 두고 함께 쓴다. "
           "효과는 부모의 대답(칭찬·타이르기·이야기 듣기) 효과에 더해지는 작은 것만.", ""]
    for st, label in STAGE.items():
        out += [f"### {label}", "", "| id | 나올 때 | 순 | 첫마디 | 효과 |", "| --- | --- | --- | --- | --- |"]
        for i, s, c, p, line, eff in TALKS:
            if s == st:
                out.append(f"| `{i}` | `{c.replace('|', '¦')}` | {p} | {line} | {eff or '—'} |")
        out.append("")
    return "\n".join(out)


def data(root=ROOT):
    p = os.path.join(root, "data", "full", "events.json")
    evs = json.load(open(p, encoding="utf-8"))
    new = {e["id"]: e for e in events()}
    evs = [new.pop(e["id"]) if e["id"] in new else e for e in evs] + list(new.values())
    for e in evs:
        if e["id"] in EXISTING: e["repeat"] = EXISTING[e["id"]]
    open(p, "w", encoding="utf-8").write(json.dumps(evs, ensure_ascii=False, indent=2) + "\n")


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        import script_doc
        if "talk" not in script_doc.ORDER: script_doc.ORDER.append("talk")
        script_doc.write_section("talk", doc())
        print("doc ok", len(TALKS))
    elif mode == "data":
        data(sys.argv[2] if len(sys.argv) > 2 else ROOT)
        print("data ok", len(TALKS))
