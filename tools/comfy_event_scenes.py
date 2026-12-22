"""이벤트 장면 그림(cg_ev_*) — 2026-12-04 PM 요청, 목록은 공유 노트 event-scene-plan.md.

딸이 차렷으로 서 있는 대신 그 이벤트의 동작을 하는 장면을 한 번에 그린다(장면+자세 한 번에, 나이대별 딸 학습 모델을 얹음).
  python tools/comfy_event_scenes.py draw <장면 id|all> [시드...]   → art-source/screens/cg_ev_<id>_<시드>.png (기본 시드 1 2)
  python tools/comfy_event_scenes.py finish <장면 id> <시드>        → pastel 손질 → art-source/export/cg_ev_<id>.png (1920×1080)
대화창이 덮는 아래 1/4에 얼굴이 오지 않게, 인물을 화면 위쪽 2/3에 두도록 구도 문구를 넣는다.
"""
import os
import sys
from pathlib import Path

_argv = sys.argv[:]
sys.argv = ["x", "noop"]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import comfy_screen_art as c  # noqa: E402
import comfy_misc_art as m  # noqa: E402
import comfy_lora_train as t  # noqa: E402
from PIL import Image  # noqa: E402
sys.argv = _argv

OUTPUT = t.COMFY / "output"
# [조정값] 장면 그림에서 딸 학습 모델 세기. 0.8은 색이 타고 선이 거칠었다(12-04 시험)
SCENE_STRENGTH = float(os.environ.get("SCENE_STR", "0.55"))
AGE = {"child": "haru_child", "teen": "haru_teen", "young": "haru_young"}
W = t.OUTFIT_WORDS
FRAME = "wide shot, cowboy shot, detailed background, figure centered, whole head in the upper half of the frame"   # [조정값] 12-04: "knees up"은 무릎 끌어안기 자세로 읽혀 뺐다

# 장면 id → (나이대, 옷, 동작, 장소, 더 뺄 것)
SCENES = {
    "parentgift_child": ("child", W["casual_spring"], "both hands hidden behind her back, leaning forward toward viewer with a playful grin", "inside a cozy antique shop in daytime, in front of the wooden counter, shelves of curios", "twins, playing cards, cards, from behind"),
    "shy_teen": ("teen", W["casual_autumn"], "sitting at a dinner table, pushing a small side dish plate forward, looking away with blushing cheeks, embarrassed", "evening home kitchen, warm lamp light, korean dinner table", ""),
    "letter_young": ("young", W["casual_spring"], "holding out a small gift box and a letter envelope with both hands, gentle smile", "inside a cozy antique shop in daytime, at the wooden counter", ""),
    "seollal_child": ("child", W["event_hanbok"], "kneeling and bowing deeply on the floor, new year bow sebae, smiling", "inside a traditional korean wooden floor room maru of a shop, new year decorations", ""),
    "snow_child": ("child", W["casual_winter"] + ", long pants, mittens", "wrapping a knitted scarf around a snowman, excited", "snowy alley in front of a small shop, falling snow", ""),
    "cherry_child": ("child", W["casual_spring"], "running along a park path, holding cherry blossom petals in cupped hands, big smile, full body", "cherry blossom park path, rows of blooming cherry trees, petals falling, eye level view", "from above, white background, simple background"),
    "rain_child": ("child", W["casual_summer"] + ", long sleeves, long skirt", "drawing on a fogged window with her finger, side view, absorbed", "rainy day by the shop window, raindrops on glass", ""),
    "chuseok_child": ("child", W["casual_autumn"], "kneeling at a low wooden table, shaping small rice cakes with her fingers, plate of songpyeon, proud smile", "korean traditional room with wooden floor and paper sliding doors, chuseok evening", "simple background, rice pile, bare knees"),
    "festival_teen": ("teen", W["event_festival"], "waiting backstage with both hands clasped tightly at her chest, nervous", "backstage of a small town festival stage, curtains, string lights", ""),
    "yearend_teen": ("teen", W["casual_winter"] + ", long pants", "wrapping twinkling string lights around a display shelf, cheerful", "evening inside a cozy antique shop, glass display cabinet", ""),
    "middleschool_teen": ("teen", W["uniform"] + ", long skirt", "fixing her school tie in front of a mirror, shy", "home hallway with a standing mirror, morning light", ""),
    "caretaker_young": ("young", W["work"] + ", long sleeves, long pants", "writing the day's sales in a ledger at the counter, serious", "evening inside a cozy antique shop, at the wooden counter, desk lamp", ""),
    "tired_child": ("child", W["casual_spring"], "asleep with her head on her arms on the counter, peaceful sleeping face", "evening inside a cozy antique shop, wooden counter, warm lamp", ""),
    "sulky_child": ("child", W["casual_spring"], "holding a door handle, looking back over her shoulder with puffed cheeks, sulking", "home hallway in front of a bedroom door", ""),
    "vase_child": ("child", W["casual_spring"], "holding a small box of broken vase pieces, looking up apologetically", "corner of a shop storeroom, shelves of boxes", ""),
    "race_child": ("child", W["casual_autumn"] + ", long pants", "sitting on the ground pulling off a sneaker, frustrated teary eyes", "school sports field, autumn", ""),
    "unbelieved_child": ("child", W["casual_autumn"], "sitting alone on a swing, head down, sad", "playground at sunset, long shadows", ""),
    "jealous_child": ("child", W["casual_spring"], "arms crossed, pouting with lips pushed out, jealous", "alley in front of a small shop, daytime", ""),
    "closeddoor_teen": ("teen", W["casual_autumn"], "sitting at a desk wearing headphones, glancing back over her shoulder, annoyed", "teenage girl's bedroom, desk, evening", ""),
    "oldshop_teen": ("teen", W["casual_spring"], "chin resting on her hand at the counter, looking around the old shop, bored", "daytime inside an old cluttered antique shop", ""),
    "latehome_teen": ("teen", W["outing_check"], "quietly opening the shop door at night, holding a dead phone, awkward", "night, shop entrance door, warm light inside", ""),
    "fadingsight_teen": ("teen", W["casual_autumn"], "standing and gazing at a corner of the shop for a long time, faint glowing spirit light, lonely", "evening inside an antique shop, dim corner, faint floating lights", ""),
    "badtest_teen": ("teen", W["uniform"] + ", long skirt", "climbing stairs holding her school bag tightly to her chest, head down, gloomy", "evening home staircase", ""),
    "jobargue_teen": ("teen", W["work"] + ", long sleeves, long pants", "arms crossed in front of the counter, arguing, dissatisfied", "daytime inside an antique shop", ""),
    "futurefear_young": ("young", W["casual_autumn"], "sitting at a desk with a career guidebook open, chin on hand, sighing, worried", "young woman's bedroom desk, evening lamp", ""),
    "farcity_young": ("young", W["casual_winter"] + ", long pants", "by a window looking at distant city lights, turning back, hesitant", "night, second floor window above a shop, city lights far away", ""),
    "shopweight_young": ("young", W["work"] + ", long sleeves, long pants", "running her hand along an empty display shelf, lost in thought", "evening inside a closed antique shop, dim light", ""),
    "advance_young": ("young", W["uniform"] + ", long skirt", "carefully holding out a school notice paper with both hands, cautious", "daytime inside an antique shop, at the wooden counter", ""),
}

# 얼굴·안전 규칙이 어긋난 활동 컷 다시 그리기(12-04 점검, 공유 노트 '활동 컷 점검'). 이름은 cut_<활동>
CUTS = {
    "cut_market_help": ("child", W["work"] + ", long sleeves, long skirt", "helping at a market fruit stall, carrying a small basket of red apples with both hands, cheerful", "outdoor town market, fruit stall with striped awning, crates of apples, autumn daylight", "ponytail, red eyes"),
    "cut_help_question": ("child", W["casual_autumn"], "sitting alone on a bench beside a small round white floating ghost spirit, talking to it kindly", "bus stop bench by a country road at sunset, utility poles", "2girls, twins, multiple girls"),
    "cut_help_collector": ("child", W["casual_autumn"] + ", long skirt covering legs", "sitting at a wooden desk with a thick knitted blanket covering her lap and legs down to her ankles, reading a big book together with a large brown owl wearing a bow tie perched on the desk beside her", "cozy antique study room, bookshelves, warm lamp", "bare knees, bare legs, knees, shins, legs apart, skirt slit"),
}


def draw(sid, seed):
    age, outfit, act, place, neg = SCENES[sid] if sid in SCENES else CUTS[sid]
    who = AGE[age]
    look = f"{t.TRIGGER[who]}, {t.LOOK[who]}, {outfit}"
    wf = c.base_wf(f"cg_ev_{sid}", seed,
                   f"(warm colors:1.1), {look}, {act}, {place}, {FRAME}, dynamic composition, soft cel shading, brown outlines, visual novel event cg",
                   1344, 768,
                   c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
                   + ", " + m.SAFE_NEG + ", multiple girls, 2girls, adult, man, woman, parent, crowd, standing still, looking at viewer, "
                   + "short skirt, miniskirt, shorts, bare legs, bare knees, thighs, bare shoulders, sleeveless, hugging own legs, knees up, knees to chest, fetal position" + (", " + neg if neg else ""))
    wf = t.with_lora(wf, who, SCENE_STRENGTH)
    out = c.CAND / (f"{sid}_{seed}.png" if sid in CUTS else f"cg_ev_{sid}_{seed}.png")
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


def finish(sid, seed):
    name = sid if sid in CUTS else f"cg_ev_{sid}"
    src = c.CAND / f"{name}_{seed}.png"
    p = c.CAND / f"{name}_{seed}p.png"
    m.pastel(src, p)
    m.finish("cut", p, name)


if __name__ == "__main__":
    a = _argv[1:]
    if a and a[0] == "draw":
        ids = list(SCENES) if a[1] == "all" else list(CUTS) if a[1] == "cuts" else [a[1]]
        seeds = [int(s) for s in a[2:]] or [1, 2]
        for sid in ids:
            for s in seeds:
                draw(sid, s)
    elif a and a[0] == "finish":
        finish(a[1], int(a[2]))
    else:
        print(__doc__)
