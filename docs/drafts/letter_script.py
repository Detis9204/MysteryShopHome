# 딸의 편지 문장(이벤트표 letter 칸) 103개 초안(2026-12-09, 01 규칙 9, 04 215~218).
#   python docs/drafts/letter_script.py doc   → docs/11-event-script.md 의 편지 절을 다시 씀
#   python docs/drafts/letter_script.py data  → data/full·data/prototype events.json 의 letter 칸을 채움
# 18세 딸이 지난날을 돌아보는 한두 문장. 부모는 {parent}로만 부르고, 성별이 드러나는 말·연애 내용은 쓰지 않는다.
# 손님 에피소드는 어느 나이에나 나올 수 있어 나이를 가리지 않는 말로 쓴다(04 218).
# 다른 대본 파일(guest·seasonal·daily·age)의 data를 다시 돌리면 letter 칸이 지워지므로, 그 뒤에 이 파일의 data를 다시 돌린다.
import json, sys, os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))

# (묶음 제목, [(이벤트 id, 편지 문장)])
GROUPS = [
("복순 할머니", [
 ("ev_halmeoni_1", "복순 할머니가 떠 주신 목도리, 아직도 겨울마다 꺼내 둘러. 한 코 한 코가 다 칭찬 같았거든."),
 ("ev_halmeoni_2", "복순 할머니가 가게가 생길 때부터 다녔다고 해서, 나 그날 진열장을 한참 쓰다듬었어."),
 ("ev_halmeoni_3", "할머니가 보여 준 사진 속 두 소녀, 이제는 누군지 알 것 같아."),
 ("ev_halmeoni_4", "할머니 댁에 죽을 싸 들고 가던 길, {parent}랑 나란히 걸으면서 처음으로 누군가를 걱정하는 마음을 알았어."),
 ("ev_halmeoni_5", "할머니가 쥐여 주신 손님 장부, 지금도 내 책상 맨 위 칸에 있어."),
]),
("윤서", [
 ("ev_friend_1", "윤서 귀를 만졌다가 혼났던 첫날, 그날이 제일 친한 친구가 생긴 날이었어."),
 ("ev_friend_2", "윤서랑 크게 싸우고 꽃 배달 길을 같이 뛰던 날, 화해는 생각보다 숨이 찼어."),
 ("ev_friend_3", "윤서가 전학 갈지도 모른다던 날, 가게 계단이 그렇게 넓어 보인 적이 없었어."),
 ("ev_friend_4", "꽃잎이 든 윤서 편지가 우편함에 왔을 때, 몇 번이나 다시 읽었는지 몰라."),
 ("ev_friend_5", "키가 훌쩍 큰 윤서가 진열장 앞에 쪼그려 앉아 웃던 날, 우리 하나도 안 변했다고 생각했어."),
]),
("강 선생", [
 ("ev_collector_1", "강 선생님이 찻주전자를 오래 들여다보던 모습, 나도 모르게 따라 하게 되더라."),
 ("ev_collector_2", "똑같아 보이는 도자기 두 개를 앞에 두고 한참 고민하던 날, 그 떨림이 아직 기억나."),
 ("ev_collector_3", "강 선생님이 내 메모를 짚으면서 마음이 좋은 거라고 했을 때, 집에 오는 내내 웃었어."),
 ("ev_collector_4", "금 간 돋보기로만 보이는 것도 있다는 말, 힘든 날마다 꺼내 봐."),
 ("ev_collector_5", "강 선생님 앞에서 혼자 감정을 끝낸 날, 내 눈을 조금은 믿어도 되겠다고 생각했어."),
]),
("도윤", [
 ("ev_woodworker_1", "도윤이 흔들리는 의자를 들고 온 날, 나무 냄새가 그렇게 좋은 줄 처음 알았어."),
 ("ev_woodworker_2", "공방에서 처음 사포질하던 날, 손끝에 닿는 나뭇결이 신기해서 해 지는 줄도 몰랐어."),
 ("ev_woodworker_3", "처음 혼자 만든 나무 상자, 서툴렀는데도 진열해도 되겠다는 말에 하늘을 나는 기분이었어."),
 ("ev_woodworker_4", "공방이 문을 닫을지도 모른다던 때, 연장을 하나하나 닦으면서 꼭 지켜 주고 싶다고 생각했어."),
 ("ev_woodworker_5", "전시회에서 내 이름이 도윤 이름 옆에 있던 거 {parent}도 봤지? 그날 정말 자랑스러웠어."),
]),
("두두리", [
 ("ev_dokkaebi_1", "두두리가 처음 도깨비불을 건네던 밤, {parent}한테는 안 보였겠지만 손바닥이 정말 따뜻했어."),
 ("ev_dokkaebi_2", "놋그릇에 귀를 대 보던 날부터 오래된 물건이 조금 다르게 보이기 시작했어."),
 ("ev_dokkaebi_3", "두두리 방울을 찾아 동네를 헤매던 날, 골목마다 소리가 숨어 있는 줄 처음 알았어."),
 ("ev_dokkaebi_4", "보름달 밤에 다녀온 도깨비 장터 이야기, 언젠가 {parent}한테 처음부터 다 들려줄게."),
 ("ev_dokkaebi_5", "두두리랑 새끼손가락 걸고 약속했어. 어른이 돼도 계속 단짝이기로."),
]),
("솔이", [
 ("ev_sori_1", "솔이를 따라 처음 뒷산 숲에 들어간 날, 나뭇잎 소리가 말처럼 들렸어."),
 ("ev_sori_2", "숲도 계절마다 바쁘다는 솔이 말이 좋았어. 그 뒤로는 낙엽 하나도 그냥 안 보여."),
 ("ev_sori_3", "뒷산에 큰길이 난다던 때, 시든 새싹 앞에서 아무것도 못 할까 봐 무서웠어."),
 ("ev_sori_4", "숲 산책 모임을 열었던 날, 사람들이 숲길을 걸으며 웃는 걸 보고 나도 뭔가 할 수 있다는 걸 알았어."),
 ("ev_sori_5", "숲 전체가 반딧불처럼 빛나던 밤은 아마 평생 못 잊을 거야."),
]),
("물음표", [
 ("ev_question_1", "가게 구석에 웅크린 물음표를 처음 봤을 때, 그냥 지나치지 않아서 다행이야."),
 ("ev_question_2", "물음표랑 종이학을 접던 저녁들, 손끝이 아플 때까지 접어도 하나도 안 지겨웠어."),
 ("ev_question_3", "오래된 신문에서 하람이라는 이름을 찾던 순간, 가슴이 쿵 했어."),
 ("ev_question_4", "하람이 가족이 보고 싶다고 했을 때, 보고 싶은 사람이 있다는 게 얼마나 큰 건지 알았어."),
 ("ev_question_5", "종이학 천 마리가 다 접힌 날 하람이 웃으며 떠났어. 이름을 불러 주는 게 그렇게 큰 일인 줄 몰랐어."),
]),
("여로", [
 ("ev_yeoro_1", "여로의 꼬리 아홉 개를 처음 본 날 한 약속, 지금도 잘 지키고 있어."),
 ("ev_yeoro_2", "여로한테 버스 타는 법을 가르쳐 주던 날, 내가 누군가를 가르칠 수 있다는 게 신기했어."),
 ("ev_yeoro_3", "늙지 않는 여로가 사람 친구 이야기를 하던 밤, 곁에 있는 시간이 얼마나 소중한지 배웠어."),
 ("ev_yeoro_4", "축제 날 여로 꼬리 소문을 같이 넘긴 거, 지금 생각하면 우리 꽤 좋은 한 팀이었어."),
 ("ev_yeoro_5", "여로 찻집 간판 글씨를 내가 썼다는 게 아직도 좀 뿌듯해."),
]),
("까망이", [
 ("ev_kkamang_1", "문턱에 앉아 당분간 신세 좀 지겠다던 까망이, 그날부터 우리 집 식구가 하나 늘었지."),
 ("ev_kkamang_2", "공원 담장 뒤 고양이 회의에 다녀온 날, 동네가 갑자기 훨씬 넓어 보였어."),
 ("ev_kkamang_3", "비 오는 밤 배수로에서 새끼 고양이를 꺼낸 날, 젖은 운동화가 하나도 안 아까웠어."),
 ("ev_kkamang_4", "까망이가 두 번째 꼬리 이야기를 해 준 밤, 떠나보내는 것도 지키는 일이라는 걸 알았어."),
 ("ev_kkamang_5", "이 가게는 자기가 지킨다던 까망이, 오늘도 문턱에 앉아 있을 거야."),
]),
("첫눈 손님", [
 ("ev_firstsnow_1", "첫눈 손님이 맡긴 상자를 제일 좋은 선반에 올려 두던 날, 우리 가게가 뭔가를 지키는 곳이라는 걸 처음 느꼈어."),
 ("ev_firstsnow_2", "해마다 첫눈이 오면 그 손님을 기다렸어. 상자가 하나씩 늘어나는 게 좋았거든."),
 ("ev_firstsnow_3", "첫눈 손님이 할머니 이름을 불렀을 때, 이 가게가 오래전부터 이어져 왔다는 게 실감 났어."),
 ("ev_firstsnow_4", "상자 속 옛 골목의 겨울을 들여다본 날, 사라지는 것들이 쉬어 가는 곳이 우리 집이라 좋았어."),
 ("ev_firstsnow_5", "첫눈 손님이 건넨 열쇠, 두 손으로 받았어. 이제 내 차례래."),
]),
("정기 — 생일·부모 생일·어버이날", [
 ("ev_birthday", "어릴 적 생일마다 케이크에 초를 몇 개 꽂을지 손가락으로 세던 거, {parent}도 기억나?"),
 ("ev_birthday_teen", "친구들이랑 놀다가 슬그머니 돌아온 생일, 집에서 먹는 케이크가 제일 맛있다는 건 진짜야."),
 ("ev_birthday_young", "문틈마다 손님들 쪽지가 꽂혀 있던 생일 아침, 내가 이 동네에서 자랐다는 게 실감 났어."),
 ("ev_parent_birthday", "크레용으로 그린 가게 그림에서 {parent}를 일부러 제일 크게 그렸던 거, 알아?"),
 ("ev_parent_birthday_teen", "처음 만든 그 짠 반찬, 다 먹어 줘서 고마웠어. 사실 몰래 연습 많이 했어."),
 ("ev_parent_birthday_young", "아르바이트로 모은 돈으로 선물을 산 날, 처음으로 {parent}한테 뭔가를 돌려준 것 같았어."),
 ("ev_parents_day", "맞춤법 두 군데 틀린 그 카드, 아직 가지고 있는 거 알아. 이제 그만 버려도 돼."),
 ("ev_parents_day_teen", "계산대 서랍에 넣어 둔 한 줄짜리 쪽지, 그거 쓰는 데 한 시간 걸렸어."),
 ("ev_parents_day_young", "어릴 때 너무 짧게 쓴 카드가 마음에 걸려서 두툼한 편지를 썼던 봄, 그래도 다 못 썼더라."),
]),
("정기 — 축제·명절", [
 ("ev_festival", "솜사탕을 들고 축제 좌판과 무대 사이를 뛰어다니던 꼬마가 나라니, 지금 생각하면 웃겨."),
 ("ev_festival_teen", "축제 무대 뒤에서 떨던 날, 앞에서 보지 말라고 했지만 사실 {parent}를 찾고 있었어."),
 ("ev_festival_young", "축제 좌판을 처음부터 끝까지 내가 꾸린 날, 손님으로 와 준 {parent}가 제일 반가웠어."),
 ("ev_seollal", "한복 입고 손님들께 세배 다니던 설날, 할머니가 넣어 주신 사탕 맛이 아직 기억나."),
 ("ev_seollal_teen", "한복이 작아졌던 설날, 떡국 떡은 내가 다 썰었던 거 기억해?"),
 ("ev_seollal_young", "처음으로 내가 먼저 세배하고 새해 첫 장사를 맡은 날, 조금 어른이 된 기분이었어."),
 ("ev_chuseok", "별 모양 송편을 빚으며 손님마다 몫을 정하던 추석, 우리 가게다운 명절이었지."),
 ("ev_moon_tea", "보름달 밤 마당에서 보이지 않는 손님들께 송편을 나르던 날, {parent} 눈엔 접시만 떠다녔을 텐데 믿어 줘서 고마워."),
]),
("정기 — 계절", [
 ("ev_cherry_blossom", "벚꽃잎을 받아 들고 소원 빌라고 뛰어가던 날, 그때 빈 소원은 아직 비밀이야."),
 ("ev_rainy_season", "장맛비 내리던 날 창문에 김을 불어 그림을 그리던 거, 그날 가게 냄새가 아직도 좋아."),
 ("ev_summer_sea", "가게 문에 ‘여름휴가’ 팻말을 걸고 바다에 갔던 여름, 다음엔 손님들이랑 같이 가자던 말 아직 유효해."),
 ("ev_first_snow", "가게 앞 눈사람에 목도리를 둘러 문지기로 세운 첫눈 날, 그 뒤로 첫눈이 오면 가게를 지키는 기분이 들어."),
 ("ev_year_end", "진열장을 반짝이 전구로 꾸민 연말, 보이지 않는 손님들 카드까지 다 걸어 둔 게 좋았어."),
 ("ev_spring_cleaning", "대청소 날 다락에서 나온 상자, 우리 둘 다 먼지투성이였던 거 생각하면 아직도 웃겨."),
 ("ev_kimjang", "복순 할머니 손을 잡고 배춧잎마다 양념을 바르던 김장 날, 손끝이 맵고 따뜻했어."),
]),
("정기 — 학교·딸이 먼저", [
 ("ev_new_semester", "새 학년 첫날 친구 걱정을 하던 나한테 {parent}가 해 준 말 덕분에 교실 문을 열 수 있었어."),
 ("ev_sports_day", "운동회 날 응원석 끝에서 유난히 높이 흔들리던 토끼 귀, 지금 생각해도 힘이 나."),
 ("ev_middle_school", "교복 넥타이를 몇 번이나 다시 매던 입학식 날, 한 장만 찍자던 그 사진이 지금은 제일 좋아."),
 ("ev_school_trip", "수학여행에서 두두리 몫 기념품까지 챙겨 온 거, 그때도 가게 손님들이 다 가족 같았나 봐."),
 ("ev_high_school", "고등학교 입학식 날 첫 손님을 {parent}한테 맡기고 나가는 게 왠지 든든했어."),
 ("ev_parent_sick", "{parent}가 감기로 누워 있던 아침, 처음으로 혼자 가게 문을 열었지. 장부에 매상을 적을 때 손이 떨렸어."),
]),
("성장통", [
 ("ev_tired", "계산대에 엎드려 잠들었던 날, 누가 나를 방까지 데려다 눕혔는지 사실 다 알아."),
 ("ev_sulky", "공부하기 싫다고 방문을 쾅 닫았던 날, 미안했어. 그때는 말로 할 줄을 몰랐어."),
 ("ev_broken_vase", "진열장 꽃병을 깨고 조각을 숨겼던 날, 사실 {parent}가 먼저 알아봐 주길 기다리고 있었어."),
 ("ev_lost_race", "달리기에서 꼴찌하고 운동화를 던졌던 날, 다신 안 뛴다고 해 놓고 결국 또 뛰었지."),
 ("ev_unbelieved", "보이지 않는 손님 이야기로 놀림받던 날, 집에 오는 길 내내 {parent} 얼굴만 떠올렸어."),
 ("ev_jealous_friend", "윤서가 다른 친구들이랑 노는 게 서운해서 입이 삐죽 나왔던 날, 지금 생각하면 귀여운 질투였어."),
 ("ev_closed_door", "방문을 닫고 ‘왜.’ 한마디만 하던 때에도, 문 너머에 {parent}가 있다는 건 늘 알고 있었어."),
 ("ev_old_shop", "우리 가게는 왜 이렇게 낡았냐고 툭 내뱉었던 날, 미안해. 지금은 그 낡은 게 제일 좋아."),
 ("ev_late_home", "휴대폰을 꺼 두고 밤늦게 들어왔던 날, 걱정 많이 시켜서 미안해."),
 ("ev_fading_sight", "어른이 되면 손님들이 안 보일까 봐 무섭다고 했던 밤, 아직은 다 보여. 걱정 마."),
 ("ev_bad_test", "시험을 망치고 저녁도 안 먹고 방에 들어간 날, 다음 날 아침 {parent} 얼굴 보기가 제일 어려웠어."),
 ("ev_job_argument", "가게 일만 하는 게 지겹다고 투덜댔던 거, 이제는 그 가게 일이 제일 자랑스러워."),
 ("ev_future_fear", "다들 하고 싶은 게 있는데 나만 모르겠다고 한숨 쉬던 날, 같이 고민해 줘서 고마웠어."),
 ("ev_far_city", "큰 도시에 가 보고 싶다는 말을 꺼내던 날, 그 말을 할 수 있는 집이라서 다행이었어."),
 ("ev_shop_weight", "가게를 이어받는 게 내 꿈인지 모르겠다고 털어놓은 날, 솔직하게 대답해 줘서 좋았어."),
 ("ev_school_advance", "진학 안내문을 내밀던 날, 어느 쪽을 골라도 {parent}는 내 편일 거라는 걸 알고 있었어."),
]),
("연령 전환·새 역할", [
 ("ev_age_teen", "등굣길 같이 안 가도 된다고 뛰어가 버린 날, 사실 골목 끝에서 한 번 돌아봤어."),
 ("ev_age_young", "가게 문을 닫은 밤 하고 싶은 일이 생겼다고 말했을 때, 끝까지 들어 줘서 고마웠어."),
 ("ev_role_counter", "처음 계산대를 맡은 날, 거스름돈을 한 번도 안 틀렸다고 얼마나 으쓱했는지 몰라."),
 ("ev_role_appraise", "손님이 맡긴 회중시계를 처음 감정해 본 날, 돋보기를 쥔 손에 땀이 흥건했어."),
 ("ev_role_festival", "축제에 혼자 출품하겠다고 손대지 말라던 거, 사실 그 말 하고 엄청 떨렸어."),
 ("ev_role_shopday", "{parent} 대신 가게를 하루 통째로 맡은 날, 보이지 않는 손님 세 분이 다 웃으며 가셨어."),
 ("ev_role_career", "진로 체험 주간에 하루 일해 보고 알았어. 나는 그 일을 더 해 보고 싶어."),
]),
]

LETTERS = {eid: text for _, rows in GROUPS for eid, text in rows}

# 프로토타입에만 기억 태그가 있는 이벤트(정식 데이터에서는 기억이 아님, 대본 문서에는 넣지 않음)
PROTOTYPE_ONLY = {
    "ev_park_firefly": "해 질 녘 공원에서 나한테만 보이던 작은 불빛들, 지금도 가끔 생각나.",
}


def check(events):
    memory_ids = [e["id"] for e in events if e.get("memory")]
    missing = [i for i in memory_ids if i not in LETTERS]
    extra = [i for i in LETTERS if i not in memory_ids]
    assert not missing and not extra, (missing, extra)
    assert len(LETTERS) == sum(len(r) for _, r in GROUPS), "같은 id가 두 번 있음"
    for text in LETTERS.values():
        for bad in ("엄마", "아빠", "아버지", "어머니"):
            assert bad not in text, f"부모는 {{parent}}로만: {text}"


def doc(events):
    first = {e["id"]: (e["lines"][0] if e["lines"] else "") for e in events}
    out = ["## 딸의 편지 문장 103개 (2026-12-09, 확인 필요, `04` 215~218)", "",
           "회고 ⑤ 딸의 편지(규칙 9)에 쓰는 이벤트표 `letter` 칸이다. 18세 딸이 지난날을 돌아보는 한두 문장이고, 부모는 `{parent}`로만 부른다. "
           "손님 에피소드는 어느 나이에나 나올 수 있어 나이를 가리지 않는 말로 썼다. 편지 머리말·여는 말·맺음말은 `balance.json` `ending`의 "
           "`letterHead`·`letterOpeners`·`letterClosings`다.", ""]
    for title, rows in GROUPS:
        out.append(f"### {title}")
        out.append("")
        out.append("| 이벤트 | 장면(첫 줄) | 편지 문장 |")
        out.append("| --- | --- | --- |")
        for eid, text in rows:
            out.append(f"| `{eid}` | {first.get(eid, '')} | {text} |")
        out.append("")
    return "\n".join(out)


def load(path):
    return json.load(open(path, encoding="utf-8"))


if __name__ == "__main__":
    mode = sys.argv[1] if len(sys.argv) > 1 else "doc"
    full_path = os.path.join(ROOT, "data", "full", "events.json")
    full = load(full_path)
    check(full)
    if mode == "doc":
        sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
        from script_doc import write_section
        write_section("letter", doc(full))
        print("doc ok", len(LETTERS))
    elif mode == "data":
        for path in (full_path, os.path.join(ROOT, "data", "prototype", "events.json")):
            evs = load(path)
            for e in evs:
                text = LETTERS.get(e["id"]) or (PROTOTYPE_ONLY.get(e["id"]) if "prototype" in path else None)
                if text and e.get("memory"): e["letter"] = text
            open(path, "w", encoding="utf-8").write(json.dumps(evs, ensure_ascii=False, indent=2) + "\n")
        print("data ok", len(LETTERS))
