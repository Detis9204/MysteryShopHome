# 일상 이벤트 20개 + 성장통 15개 대본 초안(2026-11-26, 01 규칙 3-1·7·8).
#   python docs/drafts/daily_script.py doc   → docs/11-event-script.md 의 일상·성장통 절을 다시 씀
#   python docs/drafts/daily_script.py data  → data/full events·locations·balance(growingPains)에 반영(확정 뒤에만)
# 부모는 {parent}로만 부른다. 효과 수치는 모두 [조정값].
import json, sys, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))

# ── 일상(외출 중, 장소의 낮·저녁 무작위 이벤트) ──
# (id, 장소, 시간대 day|dusk, 제목, [대사], [(선택지, 조건, 효과, 표시)])
DAILY = [
("ev_park_cat", "park", "day", "꼬리 두 갈래 고양이",
 ["공원 벤치 밑에서 꼬리가 두 갈래인 고양이가 {child}를 빤히 쳐다본다."],
 [("살금살금 다가가 본다", "", "stat:social+2; gauge:mood+1", None), ("멀리서 지켜본다", "", "stat:intellect+1", None)]),
("ev_park_kite", "park", "day", "연날리기",
 ["바람 센 날, 공원 언덕에 연이 가득하다. 꼬마 하나가 엉킨 연줄을 붙들고 울상이다."],
 [("연줄을 같이 풀어 준다", "", "stat:dexterity+2; stat:social+2", None), ("내 연을 빌려주고 같이 날린다", "", "stat:stamina+2; gauge:mood+1", None)]),
("ev_park_janggi", "park", "day", "장기 두는 어르신들",
 ["정자 아래서 어르신들이 장기를 둔다. 한 분이 {child}를 보고 손짓했다. \"훈수 한번 둬 볼 테냐?\""],
 [("곰곰이 생각해 한 수 짚어 드린다", "stat:intellect>=60", "stat:intellect+3", "intellect"), ("어르신들 옛날이야기를 듣는다", "", "stat:social+2; gauge:mood+1", None)]),
("ev_park_firefly", "park", "dusk", "반딧불",
 ["해 질 녘 공원, 풀숲 위로 작은 불빛들이 둥실 떠다닌다. 그중 하나가 {child}의 손끝에 내려앉았다."],
 [("불빛을 따라 산책로를 걷는다", "", "stat:inspiration+2; gauge:mood+1", None), ("가만히 앉아 불빛을 센다", "", "stat:sensitivity+2", None)]),
("ev_park_shadow", "park", "dusk", "가로등 아래 그림자",
 ["가로등이 켜지자 {child}의 그림자 옆에 그림자가 하나 더 생겼다. 주인이 보이지 않는 그림자다."],
 [("그림자에게 손을 흔들어 본다", "", "stat:inspiration+3", None), ("얼른 집으로 돌아간다", "", "gauge:bond+1", None)]),
("ev_market_haggle", "market", "day", "흥정 구경",
 ["시장 과일 가게 앞에서 손님과 주인이 신나게 흥정 중이다. 듣다 보니 둘 다 웃고 있다."],
 [("값이 어떻게 정해지는지 눈여겨본다", "", "stat:appraisal+3", None), ("둘 사이에 끼어 맞장구를 친다", "", "stat:social+2; gauge:mood+1", None)]),
("ev_market_lost_child", "market", "day", "길 잃은 꼬마",
 ["시장 한복판에서 작은 너구리 수인 꼬마가 엄마를 찾으며 울고 있다."],
 [("손을 잡고 안내 방송실까지 데려다준다", "", "stat:social+3; rep+1", None), ("꼬마 옆에 앉아 함께 기다린다", "", "stat:sensitivity+2; gauge:mood+1", None)]),
("ev_market_tasting", "market", "day", "시식 코너",
 ["떡집 아주머니가 갓 나온 떡을 잘라 {child}에게 내밀었다. \"가게 집 딸이지? 맛 좀 봐 줘.\""],
 [("맛을 꼼꼼히 말해 드린다", "", "stat:sensitivity+2; stat:social+2", None), ("가게 손님들께 드릴 떡을 산다", "money>=10", "money-10; rep+1", None)]),
("ev_market_dokkaebi_stall", "market", "dusk", "해 질 녘 좌판",
 ["파장 무렵, 시장 끝에 못 보던 좌판이 섰다. 파는 사람도, 사는 사람도 {child}에게만 보인다."],
 [("좌판 물건을 하나하나 감정해 본다", "stat:appraisal>=60", "stat:appraisal+3; stat:inspiration+2", "appraisal"), ("구경만 하고 지나간다", "", "stat:inspiration+2", None)]),
("ev_market_closing", "market", "dusk", "떨이",
 ["\"떨이요, 떨이!\" 문 닫을 시간, 채소 가게 아저씨가 남은 배추를 쌓아 두었다."],
 [("짐 나르는 걸 돕고 배추 한 통을 얻는다", "", "stat:stamina+2; gauge:mood+1", None), ("아저씨께 오늘 장사 이야기를 듣는다", "", "stat:social+2", None)]),
("ev_library_old_book", "library", "day", "책 속 쪽지",
 ["오래된 동화책을 펼치자 누렇게 바랜 쪽지가 떨어졌다. \"이 책을 읽는 너에게. 오늘도 좋은 하루.\""],
 [("쪽지에 답장을 써서 다시 끼워 둔다", "", "stat:sensitivity+3", None), ("쪽지를 쓴 사람을 상상해 본다", "", "stat:inspiration+2", None)]),
("ev_library_librarian", "library", "day", "사서의 추천",
 ["사서 선생님이 {child}가 빌려 가는 책들을 보더니 한 권을 더 얹어 주었다. \"이것도 좋아할 거야.\""],
 [("추천받은 책을 끝까지 읽는다", "", "stat:intellect+3", None), ("다음엔 내가 추천해 드리겠다고 한다", "", "stat:social+2; gauge:mood+1", None)]),
("ev_library_nap", "library", "day", "창가 자리",
 ["햇살 드는 창가 자리에서 책을 읽다가 깜빡 졸았다. 눈을 뜨니 누군가 겉옷을 덮어 주고 갔다."],
 [("고마운 사람을 찾아본다", "", "stat:social+2", None), ("개운하게 기지개를 켠다", "", "gauge:fatigue-5; gauge:mood+1", None)]),
("ev_library_page_turner", "library", "dusk", "혼자 넘어가는 책장",
 ["폐관 직전 열람실, 아무도 없는 자리에서 책장이 한 장씩 넘어간다. 보이지 않는 손님이 책을 읽고 있다."],
 [("옆자리에 앉아 같이 읽는다", "", "stat:intellect+2; stat:inspiration+2", None), ("방해하지 않게 조용히 나온다", "", "stat:sensitivity+2", None)]),
("ev_library_closing_music", "library", "dusk", "폐관 음악",
 ["폐관을 알리는 오르골 음악이 흘러나온다. {child}는 그 선율이 가게 오르골과 닮았다고 생각했다."],
 [("선율을 흥얼거리며 집으로 간다", "", "stat:sensitivity+2; gauge:mood+1", None), ("빌린 책을 품에 안고 서둘러 나온다", "", "stat:intellect+2", None)]),
("ev_forest_squirrel", "forest", "day", "다람쥐의 도토리",
 ["숲길에서 다람쥐가 도토리를 떨어뜨리고 갔다. 돌아보니 나무 위에서 {child}를 내려다본다."],
 [("도토리를 나무 밑동에 돌려놓는다", "", "stat:sensitivity+2; stat:inspiration+1", None), ("다람쥐를 따라 숲 깊이 걸어간다", "", "stat:stamina+3", None)]),
("ev_forest_stream", "forest", "day", "개울",
 ["숲 안쪽 개울물이 맑다. 신발을 벗고 발을 담그자 차가운 물이 발가락 사이를 간질인다."],
 [("징검다리를 놓아 본다", "", "stat:stamina+2; stat:dexterity+2", None), ("물소리를 들으며 한참 앉아 있는다", "", "gauge:fatigue-5; stat:sensitivity+2", None)]),
("ev_forest_mushroom", "forest", "day", "버섯 고리",
 ["나무 그늘에 버섯이 동그랗게 고리를 그리고 나 있다. 그 안에 들어가면 안 될 것 같은 기분이 든다."],
 [("고리 밖에서 그림으로 남긴다", "", "stat:sensitivity+2; stat:inspiration+2", None), ("고리를 피해 돌아간다", "", "stat:intellect+2", None)]),
("ev_forest_will_o", "forest", "dusk", "불빛 길",
 ["어두워진 숲길에 푸른 불빛이 점점이 이어져 있다. 길을 잃지 말라는 듯 {child} 앞을 비춘다."],
 [("불빛을 따라 숲 끝까지 가 본다", "", "stat:inspiration+3; stat:stamina+1", None), ("불빛에게 고맙다고 인사한다", "", "stat:inspiration+2; gauge:mood+1", None)]),
("ev_forest_owl", "forest", "dusk", "부엉이 울음",
 ["숲 저편에서 부엉이가 운다. 우는 소리가 꼭 말을 거는 것 같다. \"늦었다, 늦었다.\""],
 [("서둘러 숲을 내려온다", "", "stat:stamina+2; gauge:bond+1", None), ("부엉이 쪽으로 대답해 본다", "", "stat:inspiration+2; stat:social+1", None)]),
]

# ── 성장통(정산 후) ──
# 새 성장통 상태 2가지(balance growingPains에 더함)
PAINS = [
    {"id": "gloomy", "name": "조금 시무룩해요", "perTurn": "gauge:mood-1", "maxTurns": 2, "resolveEffects": "gauge:bond+2; gauge:mood+1"},
    {"id": "restless", "name": "마음이 바깥에 가 있어요", "perTurn": "gauge:fatigue+5", "maxTurns": 3, "resolveEffects": "gauge:bond+2; gauge:fatigue-10"},
]
PAIN_NAME = {"sulky": "토라짐", "gloomy": "시무룩", "restless": "들뜸"}
# (id, 제목, 나이대 표시, 조건, [대사], [(선택지, 조건, 효과, 표시)])
GROWTH = [
("ev_tired", "계산대에서 잠든 날", "언제나", "gauge:fatigue>=80",
 ["{child}가 계산대에 엎드려 잠들어 있다. 요즘 너무 바빴던 걸까."],
 [("업어서 방에 눕힌다", "", "gauge:fatigue-15; gauge:bond+2", None), ("깨워서 일정 이야기를 한다", "", "gauge:fatigue-5; stat:intellect+1", None)]),
("ev_sulky", "공부만 하라는 말", "유년기", "count:study>=2 & age:child",
 ["{child}가 방문을 쾅 닫고 들어갔다. 공부만 하라고 하는 게 싫었던 걸까."],
 [("문 앞에 간식을 두고 기다린다", "", "gauge:bond+2", None), ("그래도 해야 할 건 해야 한다고 말한다", "", "stat:intellect+2; pain:sulky", None)]),
("ev_broken_vase", "깨진 꽃병", "유년기", "age:child & count:shop>=3",
 ["진열장 꽃병 하나가 사라졌다. 창고 구석에서 조각을 모아 둔 상자가 나왔다.",
  "{child}가 눈치를 보며 서 있다."],
 [("먼저 말해 줄 때까지 기다린다", "", "gauge:bond+3; tend:dreamer-1", None), ("왜 숨겼냐고 묻는다", "", "stat:appraisal+2; pain:sulky", None)]),
("ev_lost_race", "진 달리기", "유년기", "age:child & stat:stamina>=40",
 ["운동장 달리기에서 꼴찌를 했다며 {child}가 운동화를 벗어 던졌다. \"다신 안 뛰어.\""],
 [("내일 아침 같이 뛰자고 한다", "", "stat:stamina+3; gauge:bond+2", None), ("꼴찌도 괜찮다고만 말한다", "", "gauge:mood+1; pain:gloomy", None)]),
("ev_unbelieved", "아무도 믿지 않는 손님 이야기", "유년기", "age:child & stat:inspiration>=30",
 ["학교에서 가게의 보이지 않는 손님 이야기를 했다가 거짓말쟁이라고 놀림을 받았다고 한다."],
 [("{parent}는 믿는다고 말해 준다", "", "gauge:bond+3; stat:inspiration+2", None), ("밖에서는 말하지 않는 게 좋겠다고 한다", "", "stat:social+2; pain:gloomy", None)]),
("ev_jealous_friend", "서운한 친구", "유년기", "age:child & guest:friend>=1",
 ["윤서가 다른 친구들과 노는 걸 봤다며 {child}가 입을 삐죽 내밀었다."],
 [("서운한 마음을 윤서에게 직접 말해 보라고 한다", "", "stat:social+3; guest:friend+1", None), ("다른 친구도 사귀어 보라고 한다", "", "stat:social+1; pain:sulky", None)]),
("ev_closed_door", "닫힌 방문", "사춘기", "age:teen",
 ["요즘 {child}의 방문이 자주 닫혀 있다. 노크하면 \"왜.\" 한마디가 돌아온다."],
 [("노크만 하고 기다린다", "", "gauge:bond+2; tend:extrovert-1", None), ("문을 열고 들어가 이야기하자고 한다", "", "gauge:bond-1; pain:sulky", None)]),
("ev_old_shop", "낡은 우리 가게", "사춘기", "age:teen & stat:social>=80",
 ["\"친구들은 큰 카페 가는데, 우리 가게는 왜 이렇게 낡았어?\" {child}가 툭 내뱉었다."],
 [("가게에 쌓인 이야기를 들려준다", "", "stat:appraisal+3; gauge:bond+2", None), ("그럼 네가 바꿔 보라고 한다", "", "stat:dexterity+2; pain:restless", None)]),
("ev_late_home", "늦은 귀가", "사춘기", "age:teen & stat:social>=120",
 ["밤 열 시가 넘어서야 {child}가 들어왔다. 휴대폰은 꺼져 있었다."],
 [("걱정했다는 말부터 한다", "", "gauge:bond+3; tend:extrovert-1", None), ("규칙을 정하자고 단단히 말한다", "", "gauge:bond+1; pain:sulky", None)]),
("ev_fading_sight", "안 보이게 될까 봐", "사춘기", "age:teen & stat:inspiration>=80",
 ["\"{parent}, 어른이 되면 손님들이 안 보이게 될까?\" {child}가 저녁 가게 구석을 오래 바라봤다."],
 [("보이든 안 보이든 손님들은 너를 기억할 거라고 한다", "", "stat:inspiration+3; gauge:bond+2", None), ("그건 아무도 모른다고 솔직히 말한다", "", "stat:intellect+2; pain:gloomy", None)]),
("ev_bad_test", "망친 시험", "사춘기", "age:teen & count:study>=6",
 ["시험지를 가방 깊숙이 넣은 채 {child}가 저녁도 거르고 방에 들어갔다."],
 [("시험지 말고 오늘 하루를 물어본다", "", "gauge:bond+3; gauge:mood+1", None), ("틀린 문제를 같이 다시 풀자고 한다", "", "stat:intellect+3; pain:gloomy", None)]),
("ev_job_argument", "아르바이트 하겠다는 말", "사춘기", "age:teen & count:shop>=10",
 ["\"나도 바깥 아르바이트 해 볼래. 가게 일만 하는 거 지겨워.\""],
 [("해 보라고 응원한다", "", "stat:stamina+2; tend:extrovert+1", None), ("아직 이르다고 말린다", "", "gauge:bond+1; pain:restless", None)]),
("ev_future_fear", "진로 걱정", "청년기", "age:young",
 ["{child}가 진로 안내서를 펼쳐 놓고 한숨을 쉬었다. \"다들 하고 싶은 게 있는데, 나만 모르겠어.\""],
 [("지금까지 좋아했던 것들을 같이 꼽아 본다", "", "gauge:bond+3; gauge:mood+1", None), ("천천히 정해도 된다고만 한다", "", "gauge:mood+1; pain:gloomy", None)]),
("ev_far_city", "먼 도시", "청년기", "age:young & tend:extrovert>=3",
 ["\"졸업하면 큰 도시로 가 보고 싶어. …가게는 어떡하지?\" {child}가 {parent}의 눈치를 살핀다."],
 [("가게 걱정은 말고 가 보라고 한다", "", "gauge:bond+3; tend:extrovert+1", None), ("조금 더 생각해 보자고 한다", "", "gauge:bond+1; pain:restless", None)]),
("ev_shop_weight", "가게라는 무게", "청년기", "age:young & stat:appraisal>=200",
 ["\"손님들이 다 나보고 가게 이어받으라고 해. 근데 그게 꼭 내 꿈인지 모르겠어.\""],
 [("가게는 네 짐이 아니라고 말해 준다", "", "gauge:bond+4", None), ("이어받으면 좋겠다고 솔직히 말한다", "", "stat:appraisal+3; pain:gloomy", None)]),
]


# 이벤트 자체 효과가 있는 것: 공원 고양이는 까망이 방문 조건 플래그(05 정식 1차 손님표)
EXTRA = {"ev_park_cat": "flag:ev_park_cat_seen"}


def daily_events():
    return [{"id": eid, "kind": "daily", "timing": "during", "condition": "chance:40", "forced": False, "priority": 5,
             "repeat": "cooldown 4", "carryOver": 0, "speaker": None, "speakerFace": None, "crisis": False,
             "lines": lines, "choices": [{"text": t, "condition": c, "effects": e, "tag": tg} for t, c, e, tg in ch],
             "effects": EXTRA.get(eid, ""), "memory": False, "cg": None, "_title": title, "_loc": loc, "_band": band}
            for eid, loc, band, title, lines, ch in DAILY]


def growth_events():
    return [{"id": eid, "kind": "growth", "timing": "after", "condition": f"{cond} & !flag:{eid}_seen", "forced": False,
             "priority": 4, "repeat": "once", "carryOver": 0, "speaker": None, "speakerFace": None, "crisis": False,
             "lines": lines, "choices": [{"text": t, "condition": c, "effects": e, "tag": tg} for t, c, e, tg in ch],
             "effects": f"flag:{eid}_seen; memory:{eid}", "memory": True, "cg": None, "_title": title, "_stage": stage}
            for eid, title, stage, cond, lines, ch in GROWTH]


LOC = {"park": "공원", "market": "시장", "library": "도서관", "forest": "뒷산 숲"}


def doc():
    out = ["## 일상 이벤트 20개 (2026-11-26 사용자 확정, `data/full`에 넣음)", "",
           "외출(그리고 시장 일손) 중에 장소에서 나오는 무작위 이벤트(규칙 7·8). 장소마다 5개: 낮 3·저녁 2(저녁에 외출하면 저녁 목록, 규칙 0 저녁 산책). 모두 확률 40%, 같은 이벤트는 4턴 뒤에 다시. 효과는 능력치 +1~3·기분 +1 정도(조정값). 공원 고양이·반딧불은 지금 있는 것.", "",
           "| 장소 | 시간 | 이름 | 대사 | 선택지 |", "| --- | --- | --- | --- | --- |"]
    for e in daily_events():
        ch = " / ".join(c["text"] + (f" ({c['condition']})" if c["condition"] else "") for c in e["choices"])
        out.append(f"| {LOC[e['_loc']]} | {'낮' if e['_band'] == 'day' else '저녁'} | {e['_title']} | {' '.join(e['lines'])} | {ch} |")
    out += ["", "## 성장통 15개 (2026-11-26 사용자 확정, `data/full`에 넣음)", "",
            "정산 후에 나오는 성장통(규칙 3-1·7). 한 번씩만 나온다. 선택지 하나는 다정하게 받아 주는 쪽, 다른 하나는 성장통 상태(토라짐·시무룩·들뜸)가 생기는 쪽이다. 성장통 상태는 부모의 ‘타이르기’로 풀린다. "
            "새 성장통 상태 2가지: ‘조금 시무룩해요’(턴마다 기분 −1, 2턴), ‘마음이 바깥에 가 있어요’(턴마다 피로 +5, 3턴). 계산대에서 잠든 날·공부만 하라는 말은 지금 있는 것.", "",
            "| 나이대 | 이름 | 나오는 조건 | 대사 | 받아 주기 / 성장통 쪽 |", "| --- | --- | --- | --- | --- |"]
    for e in growth_events():
        ch = []
        for c in e["choices"]:
            p = next((PAIN_NAME[k] for k in PAIN_NAME if f"pain:{k}" in c["effects"]), None)
            ch.append(c["text"] + (f" → {p}" if p else ""))
        out.append(f"| {e['_stage']} | {e['_title']} | `{e['condition'].split(' & !flag')[0]}` | {' '.join(e['lines'])} | {' / '.join(ch)} |")
    return "\n".join(out)


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from script_doc import write_section
        write_section("daily", doc())
        print("doc ok", len(DAILY), len(GROWTH))
    elif mode == "data":
        D = os.path.join(ROOT, "data", "full")
        p = os.path.join(D, "events.json")
        evs = json.load(open(p, encoding="utf-8"))
        new = {e["id"]: {k: v for k, v in e.items() if not k.startswith("_")} for e in daily_events() + growth_events()}
        evs = [new.pop(e["id"]) if e["id"] in new else e for e in evs]
        evs += list(new.values())
        open(p, "w", encoding="utf-8").write(json.dumps(evs, ensure_ascii=False, indent=2) + "\n")
        p = os.path.join(D, "locations.json")
        locs = json.load(open(p, encoding="utf-8"))
        for l in locs:
            l["randomEvents"] = [e["id"] for e in daily_events() if e["_loc"] == l["id"] and e["_band"] == "day"]
            l["duskEvents"] = [e["id"] for e in daily_events() if e["_loc"] == l["id"] and e["_band"] == "dusk"]
        open(p, "w", encoding="utf-8").write(json.dumps(locs, ensure_ascii=False, indent=2) + "\n")
        p = os.path.join(D, "balance.json")
        s = open(p, encoding="utf-8").read()
        bal = json.loads(s)
        have = {g["id"] for g in bal["growingPains"]}
        add = [g for g in PAINS if g["id"] not in have]
        if add:
            anchor = '    { "id": "sulky"'
            i = s.index(anchor); j = s.index("\n", i)
            line = s[i:j]
            if not line.rstrip().endswith(","): s = s[:j] + "," + s[j:]; j += 1
            extra = ",\n".join("    " + json.dumps(g, ensure_ascii=False).replace('{"', '{ "').replace('}', ' }').replace('", "', '", "') for g in add)
            s = s[:j] + "\n" + extra + s[j:]
            json.loads(s)
            open(p, "w", encoding="utf-8").write(s)
        print("data ok")
