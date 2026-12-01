# 딸의 한마디 약 100줄 초안(2026-11-26, 01 규칙 12·감성 장치 ‘기억 콜백’).
#   python docs/drafts/bubble_script.py doc   → docs/12-content-list.md 의 한마디 절을 다시 씀
#   python docs/drafts/bubble_script.py data  → data/full/bubbles.json 을 이 목록으로 바꿈(확정 뒤에만)
# 고르는 법(지금 코드 그대로): 그 화면 한마디 중 조건이 맞고 최근 4턴 안에 안 쓴 것 가운데 priority 숫자가 가장 작은 것.
# priority·chance는 모두 [조정값]. 부모는 {parent}로만 부른다.
# bb_cat: 정식 공원 고양이 이벤트는 기억 태그를 남기지 않아(일상 확정판) 본 표시(flag)로 꺼낸다(2026-11-27)
import json, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
LATER = "(age:teen | age:young)"   # 유년기 기억은 사춘기부터 꺼낸다(‘몇 계절 뒤’)
CAP = "((age:child & stat:{s}>=200) | (age:teen & stat:{s}>=350) | stat:{s}>=500)"   # 그 단계 능력치 상한(stats.json caps)

# (묶음, id, 화면, 조건, 우선순위, 표정, 대사)
BUBBLES = [
    # ── 메인: 상태(피로·기분·유대·돈) ──
    ("상태", "bb_tired2", "main", "gauge:fatigue>=80", 9, "tired", "눈이 저절로 감겨… 오늘은 일찍 잘래."),
    ("상태", "bb_tired", "main", "gauge:fatigue>=60", 10, "tired", "조금만 쉬고 싶어…"),
    ("상태", "bb_low", "main", "mood:low", 12, "sad", "…아무것도 아니야. 그냥 좀."),
    ("상태", "bb_bond_low", "main", "gauge:bond<=20 & turn:5-36", 14, "worry", "{parent} 요즘 바빠? …아니, 그냥."),
    ("상태", "bb_good", "main", "mood:good & chance:50", 45, "joy", "오늘 기분 좋아! 이유는 비밀."),
    ("상태", "bb_bond_high", "main", "gauge:bond>=70 & chance:50", 46, "smile", "{parent}랑 있으면 가게가 제일 편해."),
    ("상태", "bb_energy", "main", "gauge:fatigue<=10 & chance:50", 47, "joy", "힘이 남아돌아! 뭐든 시켜 줘."),
    ("상태", "bb_money", "main", "money>=500 & chance:30", 48, "surprise", "금고가 무거워졌어. 우리 부자야?"),
    # ── 메인: 성장통 ──
    ("성장통", "bb_pain_sulky", "main", "pain:sulky", 15, "angry", "말 시키지 마. …조금만 있다가."),
    ("성장통", "bb_pain_gloomy", "main", "pain:gloomy", 15, "sad", "그냥… 오늘은 조용히 있을래."),
    ("성장통", "bb_pain_restless", "main", "pain:restless", 15, "worry", "어디든 멀리 가 보고 싶다. 그냥 그런 생각."),
    # ── 메인: 능력치 상한 안내(규칙 12) ──
    ("상한", "bb_cap_stamina", "main", CAP.format(s="stamina"), 20, "worry", "요즘 달려도 더 빨라지진 않네. 좀 더 크면 달라질까?"),
    ("상한", "bb_cap_intellect", "main", CAP.format(s="intellect"), 20, "worry", "공부해도 머리에 더 안 들어가는 것 같아."),
    ("상한", "bb_cap_social", "main", CAP.format(s="social"), 20, "worry", "사람들이랑 얘기하는 건… 지금은 여기까지인가 봐."),
    ("상한", "bb_cap_appraisal", "main", CAP.format(s="appraisal"), 20, "worry", "물건 보는 눈이 요즘 제자리야."),
    ("상한", "bb_cap_sensitivity", "main", CAP.format(s="sensitivity"), 20, "worry", "마음이 더 넓어지지 않는 느낌이야."),
    ("상한", "bb_cap_dexterity", "main", CAP.format(s="dexterity"), 20, "worry", "손이 더 빨라지진 않네. 지금이 최선인가 봐."),
    ("상한", "bb_cap_inspiration", "main", CAP.format(s="inspiration"), 20, "worry", "번뜩이는 생각이 요즘 잘 안 와."),
    # ── 메인: 기억 콜백(chance 40으로 다른 한마디와 섞음) ──
    ("기억", "bb_cat", "main", "flag:ev_park_cat_seen & chance:40", 30, "smile", "그때 공원에서 본 꼬리 두 개 고양이, 또 볼 수 있을까?"),
    ("기억", "bb_mem_tired", "main", "mem:ev_tired & chance:40", 30, "shy", "그때 계산대에서 잠들었을 때, {parent}가 담요 덮어 줬지?"),
    ("기억", "bb_mem_birthday", "main", f"mem:ev_birthday & {LATER} & chance:40", 30, "smile", "아홉 살 생일에 손님들이 준 선물, 아직 다 갖고 있어."),
    ("기억", "bb_mem_festival", "main", f"mem:ev_festival & {LATER} & chance:40", 30, "smile", "어릴 때 축제 좌판에서 거스름돈 틀렸던 거 기억나?"),
    ("기억", "bb_mem_counter", "main", f"mem:ev_role_counter & {LATER} & chance:40", 30, "shy", "처음 계산대 맡던 날, 손 엄청 떨렸었다."),
    ("기억", "bb_mem_parent_bday", "main", f"mem:ev_parent_birthday & {LATER} & chance:40", 30, "smile", "어릴 때 {parent} 생일에 그린 그림, 지금 보면 웃기지?"),
    ("기억", "bb_mem_seollal", "main", f"mem:ev_seollal & {LATER} & chance:40", 30, "smile", "색동 설빔 입고 세배 다니던 거, 사진 아직 있어?"),
    ("기억", "bb_mem_chuseok", "main", f"mem:ev_chuseok & {LATER} & season:autumn & chance:40", 30, "joy", "송편 이상하게 빚었던 거, 올해는 잘할 수 있어."),
    ("기억", "bb_mem_blossom", "main", f"mem:ev_cherry_blossom & {LATER} & season:spring & chance:40", 30, "smile", "‘잠시 꽃구경’ 팻말, 올봄에도 걸까?"),
    ("기억", "bb_mem_rain", "main", f"mem:ev_rainy_season & {LATER} & season:summer & chance:40", 30, "smile", "창문에 김 불어서 그림 그렸던 거, 비 오니까 생각나."),
    ("기억", "bb_mem_snow", "main", f"mem:ev_first_snow & {LATER} & season:winter & chance:40", 30, "joy", "첫눈 오던 날 골목에 눈사람 만들었던 거 기억나."),
    ("기억", "bb_mem_sports", "main", f"mem:ev_sports_day & {LATER} & chance:40", 30, "smile", "운동회 청팀 머리띠, 아직 서랍에 있어."),
    ("기억", "bb_mem_race", "main", f"mem:ev_lost_race & {LATER} & chance:40", 30, "shy", "꼴찌 해서 운동화 던졌던 날… 다시 뛰어서 다행이야."),
    ("기억", "bb_mem_unbelieved", "main", f"mem:ev_unbelieved & {LATER} & chance:40", 30, "smile", "거짓말쟁이라고 놀림받던 날, {parent}는 믿어 줬잖아."),
    ("기억", "bb_mem_kimjang", "main", f"mem:ev_kimjang & {LATER} & season:winter & chance:40", 30, "joy", "할머니네 김장 김치, 올해도 얻어먹을 수 있을까?"),
    ("기억", "bb_mem_bear", "main", "mem:ev_age_teen & age:young & chance:40", 30, "shy", "그 곰 인형 아직 있지? …그냥 물어본 거야."),
    ("기억", "bb_mem_sulky", "main", "mem:ev_sulky & age:young & chance:40", 30, "shy", "방문 쾅 닫던 시절도 있었지. 미안했어."),
    ("기억", "bb_mem_sea", "main", "mem:ev_summer_sea & age:young & chance:40", 30, "joy", "바다에서 {parent}가 모래에 발 빠졌던 거, 아직도 웃겨."),
    ("기억", "bb_mem_middle", "main", "mem:ev_middle_school & age:young & chance:40", 30, "smile", "중학교 교복 처음 입던 날, 넥타이 다섯 번 다시 맸어."),
    ("기억", "bb_mem_trip", "main", "mem:ev_school_trip & age:young & chance:40", 30, "smile", "수학여행 기념품 열쇠고리, {parent} 아직 쓰지?"),
    ("기억", "bb_mem_shopday", "main", "mem:ev_role_shopday & chance:40", 30, "smile", "그날 장부에 쓴 ‘세 분’, 또 오셨어."),
    ("기억", "bb_mem_halmeoni", "main", "mem:ev_halmeoni_5 & chance:40", 30, "worry", "복순 할머니한테 편지 쓸 거야. 바닷가는 춥지 않대?"),
    ("기억", "bb_mem_friend", "main", "mem:ev_friend_5 & chance:40", 30, "smile", "윤서 진짜 많이 컸더라. 나도 컸지만."),
    ("기억", "bb_mem_woodworker", "main", "mem:ev_woodworker_5 & chance:40", 30, "joy", "전시회에 온 사람들이 내 의자에 앉아 봤어. 신기해."),
    ("기억", "bb_mem_question", "main", "mem:ev_question_5 & chance:40", 30, "smile", "하람이 접은 종이학, 진열장에 아직 있어."),
    ("기억", "bb_mem_yeoro", "main", "mem:ev_yeoro_5 & chance:40", 30, "smile", "여로네 찻집 가 보자. 꼬리 숨기는 거 이제 잘한대."),
    ("기억", "bb_mem_kkamang", "main", "mem:ev_kkamang_5 & chance:40", 30, "smile", "까망이가 문턱에 앉아 있으면 손님이 더 오는 것 같아."),
    # ── 메인: 손님 ──
    ("손님", "bb_g_halmeoni", "main", "guest:halmeoni>=2 & !mem:ev_halmeoni_5", 40, "smile", "복순 할머니 오시면 내가 차 내릴게."),
    ("손님", "bb_g_friend", "main", "guest:friend>=2 & age:child", 40, "joy", "윤서가 다음에 또 같이 달리자고 했어."),
    ("손님", "bb_g_collector", "main", "guest:collector>=2", 41, "normal", "강 선생님 돋보기, 한 번만 빌려 보고 싶다."),
    ("손님", "bb_g_woodworker", "main", "guest:woodworker>=2", 41, "smile", "도윤 아저씨 공방 냄새 좋아. 나무 냄새."),
    ("손님", "bb_g_dokkaebi", "main", "guest:dokkaebi>=2", 40, "joy", "두두리가 놋그릇 두드리는 법 알려 줬어. 땡!"),
    ("손님", "bb_g_sori", "main", "guest:sori>=2", 41, "smile", "솔이가 숲에 새싹 났대. 보러 가자."),
    ("손님", "bb_g_question", "main", "guest:question>=2 & !flag:ev_question_3_seen", 42, "worry", "물음표는 오늘도 이름이 생각 안 난대."),
    ("손님", "bb_g_yeoro", "main", "guest:yeoro>=2", 41, "shy", "여로 꼬리 또 보였어. 쉿, 비밀이야."),
    ("손님", "bb_g_kkamang", "main", "guest:kkamang>=2", 41, "smile", "까망이가 고양이 회의 비밀 하나 알려 줬어."),
    # ── 메인: 계절 ──
    ("계절", "bb_s_spring1", "main", "season:spring", 50, "smile", "골목 끝 목련 폈어. 가게 문 열어 두자."),
    ("계절", "bb_s_spring2", "main", "season:spring & age:child", 52, "joy", "새 학년이야! 짝꿍이 고양이 수인이야."),
    ("계절", "bb_s_summer1", "main", "season:summer", 50, "tired", "더워… 아이스크림 냉장고 앞에 서 있어도 돼?"),
    ("계절", "bb_s_summer2", "main", "season:summer", 52, "smile", "저녁 손님들은 더위를 안 타나 봐. 부러워."),
    ("계절", "bb_s_autumn1", "main", "season:autumn", 50, "normal", "낙엽은 쓸어도 쓸어도 또 떨어져."),
    ("계절", "bb_s_autumn2", "main", "season:autumn", 52, "smile", "축제 준비 벌써 시작했대. 우리 가게도 나가지?"),
    ("계절", "bb_s_winter1", "main", "season:winter", 50, "smile", "난로 앞이 제일 좋은 자리야. 양보 안 해."),
    ("계절", "bb_s_winter2", "main", "season:winter", 52, "surprise", "창문에 손바닥 자국 있어. 내 거 아닌데… 누구지?"),
    # ── 메인: 성향 ──
    ("성향", "bb_tend_out", "main", "tend:extrovert>=5", 55, "joy", "오늘 시장에서 처음 본 사람이랑 한참 얘기했어!"),
    ("성향", "bb_tend_in", "main", "tend:extrovert<=-5", 55, "normal", "사람 많은 데보다 다락방이 좋아."),
    ("성향", "bb_tend_dream", "main", "tend:dreamer>=5", 55, "shy", "구름이 꼭 여우 꼬리 같았어. 진짜야."),
    ("성향", "bb_tend_real", "main", "tend:dreamer<=-5", 55, "normal", "꿈 얘기보다 오늘 할 일부터 하자."),
    # ── 메인: 나이대 평소 ──
    ("유년기", "bb_c_bell", "main", "age:child", 84, "surprise", "진열장에서 또 방울 소리 났어. {parent}는 못 들었어?"),
    ("유년기", "bb_c_height", "main", "age:child", 85, "joy", "기둥에 그은 줄, 나 벌써 넘은 것 같아!"),
    ("유년기", "bb_c_night", "main", "age:child", 86, "shy", "저녁 손님들은 왜 나한테만 보여? …비밀이지?"),
    ("유년기", "bb_c_dust", "main", "age:child", 87, "normal", "먼지떨이는 내가 할래. 높은 데는 {parent}가."),
    ("유년기", "bb_c_candy", "main", "age:child", 88, "smile", "계산대 사탕 하나만… 진짜 하나만."),
    ("유년기", "bb_hello", "main", "age:child", 90, "smile", "{parent}, 오늘은 가게 정리 도와줄까?"),
    ("사춘기", "bb_t_knock", "main", "age:teen", 84, "angry", "방 들어올 때 노크 좀."),
    ("사춘기", "bb_t_guests", "main", "age:teen", 85, "smile", "저녁 손님들은 내가 말 안 해도 다 알아서 좋아."),
    ("사춘기", "bb_t_fine", "main", "age:teen", 86, "normal", "…응. 괜찮아."),
    ("사춘기", "bb_t_tall", "main", "age:teen", 87, "smile", "이제 진열장 윗칸에 내 손이 더 잘 닿아."),
    ("사춘기", "bb_t_shop", "main", "age:teen", 88, "normal", "가게 일은 할게. 대신 저녁엔 내 시간."),
    ("사춘기", "bb_t_mirror", "main", "age:teen", 89, "shy", "머리 이상해? 아니, 그냥 물어본 거야."),
    ("청년기", "bb_y_thanks", "main", "age:young", 83, "shy", "…고마워. 그냥, 요즘 그런 생각이 들어서."),
    ("청년기", "bb_y_future", "main", "age:young", 84, "worry", "이 가게를 떠나도, 저녁 손님들은 날 기억할까?"),
    ("청년기", "bb_y_ledger", "main", "age:young", 85, "normal", "장부 정리 끝났어. 이번 달은 조금 남았네."),
    ("청년기", "bb_y_teach", "main", "age:young", 86, "smile", "옛날엔 {parent}가 다 해 줬는데, 이젠 내가 알려 줄게."),
    ("청년기", "bb_y_coffee", "main", "age:young", 87, "smile", "{parent} 마실 차 우려 놨어. 식기 전에."),
    ("청년기", "bb_y_height", "main", "age:young", 88, "smile", "기둥 줄이 이제 거의 안 올라가. 다 컸나 봐."),
    # ── 스케줄 화면 ──
    ("스케줄", "bb_plan_tired", "schedule", "gauge:fatigue>=60", 10, "tired", "이번엔 쉬는 시간 좀 넣어 줘…"),
    ("스케줄", "bb_plan_low", "schedule", "mood:low", 15, "sad", "이번 계절은 좀 조용히 지내고 싶어."),
    ("스케줄", "bb_plan_learn", "schedule", "count:learn>=10 & chance:50", 60, "tired", "배우는 것도 좋은데, 가끔 놀아도 되지?"),
    ("스케줄", "bb_plan_shop", "schedule", "count:shop>=10 & chance:50", 60, "smile", "가게 일 이제 손에 익었어. 더 맡겨도 돼."),
    ("스케줄", "bb_plan_outing", "schedule", "count:outing>=8 & chance:50", 60, "joy", "이번에도 밖에 나가자! 새 데 가 보고 싶어."),
    ("스케줄", "bb_plan_dream", "schedule", "tend:dreamer>=5", 55, "shy", "다락방 시간 꼭 넣어 줘. 생각할 게 많아."),
    ("스케줄", "bb_plan_summer", "schedule", "season:summer", 50, "smile", "여름엔 저녁 산책이 최고야."),
    ("스케줄", "bb_plan_child", "schedule", "age:child", 85, "joy", "공원도 가고 싶고 그림 교실도 가고 싶어!"),
    ("스케줄", "bb_plan_teen", "schedule", "age:teen", 85, "normal", "알아서 할게. …그래도 짜 주면 고맙고."),
    ("스케줄", "bb_plan_young", "schedule", "age:young", 85, "smile", "이번 계절 일정, 같이 짜 보자."),
    ("스케줄", "bb_plan", "schedule", "", 90, "normal", "이번 계절엔 뭐 할까?"),
    # ── 상태 화면 ──
    ("상태 화면", "bb_st_bond", "status", "gauge:bond>=80", 46, "smile", "숫자 안 봐도 알아. 우리 사이 좋은 거."),
    ("상태 화면", "bb_st_darling", "status", "trait:regular_darling", 60, "smile", "단골손님들이 나 귀염둥이래. 이제 그런 나이 아닌데."),
    ("상태 화면", "bb_st_dreamer", "status", "trait:daydreamer", 60, "shy", "몽상가래. 칭찬이지?"),
    ("상태 화면", "bb_st_rep", "status", "rep>=3", 65, "joy", "우리 가게 소문났대!"),
    ("상태 화면", "bb_st_stamina", "status", "top:stamina", 70, "joy", "달리기는 자신 있어!"),
    ("상태 화면", "bb_st_intellect", "status", "top:intellect", 70, "smile", "책 읽는 게 제일 재밌어."),
    ("상태 화면", "bb_st_social", "status", "top:social", 70, "smile", "손님들이랑 얘기하는 게 좋아."),
    ("상태 화면", "bb_st_appraisal", "status", "top:appraisal", 70, "normal", "물건을 보면 이야기가 들리는 것 같아."),
    ("상태 화면", "bb_st_sensitivity", "status", "top:sensitivity", 70, "shy", "저녁 손님들 마음이 조금 보여."),
    ("상태 화면", "bb_st_dexterity", "status", "top:dexterity", 70, "joy", "손으로 만드는 건 뭐든 할 수 있어."),
    ("상태 화면", "bb_st_inspiration", "status", "top:inspiration", 70, "surprise", "머릿속에 그림이 막 떠올라."),
    ("상태 화면", "bb_st_teen", "status", "age:teen", 85, "shy", "숫자로 보지 마. 부끄러워."),
    ("상태 화면", "bb_st_young", "status", "age:young", 85, "smile", "여기까지 왔네. {parent} 덕분이야."),
    ("상태 화면", "bb_status", "status", "", 90, "smile", "나 많이 컸지?"),
]


def rows():
    return [{"id": i, "screen": sc, "condition": c, "priority": p, "face": f, "text": t} for _, i, sc, c, p, f, t in BUBBLES]


def doc():
    from collections import Counter
    n = Counter(b[2] for b in BUBBLES)
    groups = list(dict.fromkeys(b[0] for b in BUBBLES))
    out = ["## 딸의 한마디 %d줄 (2026-11-27 사용자 확정, `04` 164~170)" % len(BUBBLES), "",
           f"규칙 12. 메인 {n['main']} · 스케줄 {n['schedule']} · 상태 화면 {n['status']}. 기억 콜백 {sum(1 for b in BUBBLES if b[0] == '기억')}줄. "
           "고르는 법은 지금 코드 그대로(조건이 맞고 최근 4턴 안에 안 쓴 것 중 우선순위 숫자가 가장 작은 것, 사춘기는 턴의 50%만). "
           "우선순위: 지침·기분 나쁨 9~15 → 능력치 상한 20 → 기억 30 → 손님 40 → 기분·유대 좋음 45~48 → 계절 50 → 성향 55 → 나이대 평소 83~90.", ""]
    for g in groups:
        out += [f"### {g}", "", "| id | 화면 | 조건 | 순 | 표정 | 한마디 |", "| --- | --- | --- | --- | --- | --- |"]
        for gg, i, sc, c, p, f, t in BUBBLES:
            if gg == g:
                out.append(f"| `{i}` | {sc} | `{c.replace('|', '¦')}` | {p} | {f} | {t} |")
        out.append("")
    return "\n".join(out)


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from outfit_script import write_section
        write_section("bubble", doc())
        print("doc ok", len(BUBBLES))
    elif mode == "data":
        p = os.path.join(ROOT, "data", "full", "bubbles.json")
        open(p, "w", encoding="utf-8").write(json.dumps(rows(), ensure_ascii=False, indent=2) + "\n")
        print("data ok", len(BUBBLES))
