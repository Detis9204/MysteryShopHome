"""두 사람이 함께 무언가를 하는 실행 컷(자세 뼈대 방식, 2026-11-24).
사용자: 붙여 넣는 방식(comfy_duo_cut.py)은 두 사람이 서로 떨어져 차렷 자세라 '상호작용하는 느낌이 하나도 안 난다'.
1) 코드로 그린 두 사람 OpenPose 뼈대(손 맞잡기·건네기·손뼉)로 장면 전체를 그린다
2) 딸 자리·손님 자리를 각자의 문구로 한 번 더 다듬어(FIX_DENOISE) 서로 옮겨붙은 특징(토끼 귀·뿔·안경)을 지운다

사용법: python tools/comfy_duo_pose.py <id> <시드>     (id: serve, help_halmeoni, help_friend, help_dokkaebi)
        python tools/comfy_duo_pose.py poses             (뼈대 그림만 → art-source/screens/_pose_<id>.png)
결과: art-source/screens/cut_<id>_pose<시드>_raw.png(1단계), cut_<id>_pose<시드>.png(다듬은 것). 이후 comfy_misc_art.py pastel·finish cut
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_misc_art as m  # noqa: E402
import comfy_screen_art as c  # noqa: E402
from comfy_guided import CONTROLNET, OUTPUT, upload  # noqa: E402
sys.argv = _argv

LIMBS = [(1, 2), (1, 5), (2, 3), (3, 4), (5, 6), (6, 7), (1, 8), (8, 9), (9, 10), (1, 11), (11, 12), (12, 13), (1, 0), (0, 14), (14, 16), (0, 15), (15, 17)]
POSE_COLORS = [(255, 0, 0), (255, 85, 0), (255, 170, 0), (255, 255, 0), (170, 255, 0), (85, 255, 0), (0, 255, 0), (0, 255, 85), (0, 255, 170),
               (0, 255, 255), (0, 170, 255), (0, 85, 255), (0, 0, 255), (85, 0, 255), (170, 0, 255), (255, 0, 255), (255, 0, 170), (255, 0, 85)]
# [조정값] 뼈대 ControlNet 강도·적용 구간, 사람별 다듬기 정도
POSE_STRENGTH, POSE_END = 0.9, 0.75
FIX_DENOISE = 0.55
# [조정값] 바닥선, 딸 키(px, 1344×768)
FLOOR, GIRL_H = 720, 400
# 장면별 자세: (딸 가운데 x, (오른손목, 왼손목), 튼 정도), (손님 가운데 x, 키, (오른손목, 왼손목), 튼 정도)
POSES = {   # 손목 튜플은 (그림 왼쪽 팔, 그림 오른쪽 팔). 딸은 오른쪽 팔, 손님은 왼쪽 팔을 서로에게 뻗는다
    "serve": ((600, (None, (705, 470)), 0.5), (830, 560, ((725, 465), None), -0.5)),           # 딸이 소포를 건네고 할머니가 받음
    "help_halmeoni": ((620, (None, (690, 500)), 0.3), (780, 540, ((700, 505), None), -0.2)),   # 손을 잡고 나란히 걷기
    "help_friend": ((610, (None, (690, 380)), 0.4), (800, 430, ((708, 378), None), -0.4)),     # 손바닥 마주치기
    "help_dokkaebi": ((600, (None, (700, 440)), 0.5), (830, 600, ((715, 430), None), -0.5)),    # 두두리가 방울을 건넴
    # 2026-11-26 정식 활동 목록의 새 손님 돕기
    "help_collector": ((600, (None, (690, 470)), 0.5), (820, 560, ((710, 465), None), -0.5)),   # 노트를 건네받으며 옮겨 적기
    "help_woodworker": ((600, (None, (695, 480)), 0.5), (830, 600, ((715, 478), None), -0.5)),  # 나뭇조각을 함께 들기
    "help_sori": ((610, (None, (690, 400)), 0.4), (790, 400, ((706, 398), None), -0.4)),        # 손을 맞잡고 숲 가꾸기
    "help_question": ((600, (None, (690, 460)), 0.4), (810, 540, ((708, 455), None), -0.4)),    # 기억 조각을 건네기
    "help_yeoro": ((600, (None, (692, 470)), 0.5), (820, 580, ((712, 468), None), -0.5)),       # 마주 보고 이야기하기(손짓)
}
SCENES = {
    "serve": "interior of a cozy curio shop, wooden counter, shelves of antiques, warm afternoon light",
    "help_halmeoni": "small town street with shops and flower pots, warm afternoon",
    "help_friend": "school yard with trees and a fence, sunny afternoon",
    "help_dokkaebi": "night market street with paper lanterns and stalls, dusk",
    "help_collector": "cozy study room of an antique appraiser, bookshelves, desk with old notebooks and a magnifying glass, warm afternoon",
    "help_woodworker": "small woodworking workshop, workbench, wood shavings, hanging tools, warm afternoon light",
    "help_sori": "quiet forest clearing with moss and small flowers, evening, soft glowing spores",
    "help_question": "quiet small town street at dusk, street lamps, soft blue evening",
    "help_yeoro": "cozy shop corner at evening, warm lamp light, tea table",
}
TOGETHER = {
    "serve": "a little girl handing a wrapped parcel to an old grandmother, both smiling at each other",
    "help_halmeoni": "a little girl holding hands with an old grandmother while walking together, smiling at each other",
    "help_friend": "a little girl giving a high five to her friend, a white rabbit girl, both laughing",
    "help_dokkaebi": "a young dokkaebi man with small horns handing brass bells to a little girl, both smiling",
    "help_collector": "an owl gentleman in a vest handing an old notebook to a little girl who copies notes, both smiling",
    "help_woodworker": "a little girl and a kind craftsman sorting wood pieces together, smiling",
    "help_sori": "a little girl holding hands with a small forest spirit girl, tending the forest together",
    "help_question": "a little girl handing a small glowing memory fragment to a gentle ghost, both smiling softly",
    "help_yeoro": "a little girl chatting with a calm fox woman with nine tails, friendly conversation",
}
GIRL_ONLY = ("little girl, (short bob light brown hair:1.2), hair clip, grey eyes, yellow cardigan, light blue long skirt, white socks, sneakers, smiling")
GIRL_ONLY_NEG = "animal ears, rabbit ears, horns, glasses, grey hair, white hair, old"
GUEST_ONLY = {
    "serve": ("old grandmother, grey hair in a bun, round glasses, knitted scarf, brown cardigan, purple long skirt, smiling", "young, child"),
    "help_halmeoni": ("old grandmother, grey hair in a bun, round glasses, knitted scarf, brown cardigan, purple long skirt, smiling", "young, child"),
    "help_friend": ("(anthro:1.4), (furry:1.4), white rabbit girl, (rabbit head:1.3), long rabbit ears, white fur, pale yellow hoodie, light blue pants, laughing",
                    "human face, human hair, human ears"),
    "help_dokkaebi": ("young man, (two small horns on his forehead:1.4), messy pale hair, men's hanbok vest, holding a bundle of brass bells, "
                      "(floating blue will-o'-the-wisps:1.2), smiling", "1girl, female, child"),
    "help_collector": ("(anthro:1.4), (furry:1.4), owl, (eurasian eagle-owl head:1.3), feather ear tufts, large orange eyes, beak, "
                       "beige plaid vest, bow tie, white shirt, holding an old notebook", "human face, human hair, human ears"),
    "help_woodworker": ("adult man in his thirties, short black hair, light stubble, grey shirt, white canvas work apron, holding wood pieces", "1girl, female, child"),
    "help_sori": ("(forest spirit girl:1.3), green hair made of leaves and moss, leaf-shaped ears, long white dress, barefoot, glowing spores",
                  "short dress, shoes"),
    "help_question": ("(semi-transparent ghost:1.3), pale blue hair, light blue long coat, pink scarf, faint glow, floating, gentle", "horror, nude"),
    "help_yeoro": ("adult woman, kitsune, fox ears, (nine fluffy white fox tails:1.3), long silver-white hair, golden eyes, cream knit cardigan, "
                   "light blue long skirt, calm smile", "child, nude, cleavage"),
}


def skeleton(cx, floor, h, left_wrist=None, right_wrist=None, turn=0.0):
    """앞을 보고 선 사람의 18개 관절(OpenPose 순서). h = 키(px). left_wrist·right_wrist = 그림에서 왼쪽·오른쪽 팔의 손목 위치(없으면 차렷). turn = 몸을 튼 정도(-1~1)."""
    u = h / 7.0
    sw = u * 0.9 * (1 - 0.35 * abs(turn))
    head_y, neck_y = floor - h + u * 0.55, floor - h + u * 1.25
    hip_y, knee_y = neck_y + u * 2.6, floor - u * 1.7
    k = {0: (cx + turn * u * 0.35, head_y), 1: (cx, neck_y),
         2: (cx - sw, neck_y + u * 0.15), 5: (cx + sw, neck_y + u * 0.15),
         8: (cx - sw * 0.55, hip_y), 11: (cx + sw * 0.55, hip_y),
         9: (cx - sw * 0.55, knee_y), 12: (cx + sw * 0.55, knee_y),
         10: (cx - sw * 0.55, floor), 13: (cx + sw * 0.55, floor),
         14: (cx - u * 0.22 + turn * u * 0.35, head_y - u * 0.1), 15: (cx + u * 0.22 + turn * u * 0.35, head_y - u * 0.1),
         16: (cx - u * 0.42 + turn * u * 0.3, head_y), 17: (cx + u * 0.42 + turn * u * 0.3, head_y)}
    for sh, el, wr, target, side in ((2, 3, 4, left_wrist, -1), (5, 6, 7, right_wrist, 1)):
        sx, sy = k[sh]
        tx, ty = target if target else (sx + side * u * 0.15, sy + u * 2.3)
        k[wr] = (tx, ty)
        k[el] = ((sx + tx) / 2 + side * u * 0.12, (sy + ty) / 2 + u * 0.25)
    return k


def draw_pose(people, size=(1344, 768)):
    img = Image.new("RGB", size, (0, 0, 0))
    d = ImageDraw.Draw(img)
    for k in people:
        for i, (a, b) in enumerate(LIMBS):
            d.line([k[a], k[b]], fill=POSE_COLORS[i], width=7)
        for i, p in k.items():
            d.ellipse((p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5), fill=POSE_COLORS[i])
    return img


def people(sid):
    (gx, gw, gt), (hx, hh, hw, ht) = POSES[sid]
    return skeleton(gx, FLOOR, GIRL_H, gw[0], gw[1], gt), skeleton(hx, FLOOR, hh, hw[0], hw[1], ht)


def person_box(k, pad=40):
    xs, ys = [p[0] for p in k.values()], [p[1] for p in k.values()]
    return (int(min(xs) - pad), int(min(ys) - pad * 2.2), int(max(xs) + pad), int(max(ys) + pad * 0.5))


def neg_base():
    return (c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "") + ", " + m.SAFE_NEG
            + ", (blue tint:1.3)")


def fix(src, out, box, prompt, neg, seed):
    img = Image.open(src).convert("RGB")
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).ellipse(box, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(12))
    tin, tmk = c.CAND / "_fix_in.png", c.CAND / "_fix_mask.png"
    img.save(tin); mask.convert("RGB").save(tmk)
    wf = c.base_wf("fix", seed, f"(warm colors:1.2), {prompt}, soft cel shading, brown outlines", img.width, img.height, neg_base() + ", " + neg)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tin)}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmk)}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = FIX_DENOISE
    gen = Image.open(OUTPUT / c.run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(out)


def make(sid, seed):
    girl, guest = people(sid)
    pose = c.CAND / f"_pose_{sid}.png"
    draw_pose([girl, guest]).save(pose)
    wf = c.base_wf(f"pose_{sid}", seed, f"(warm colors:1.2), (2 people:1.2), {TOGETHER[sid]}, {SCENES[sid]}, full body, wide shot, "
                   "soft cel shading, brown outlines, visual novel event cg", 1344, 768, neg_base() + ", crowd, extra people")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(pose)}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "openpose"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["5", 0],
        "strength": POSE_STRENGTH, "start_percent": 0.0, "end_percent": POSE_END, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    raw = c.CAND / f"cut_{sid}_pose{seed}_raw.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(raw)
    out = c.CAND / f"cut_{sid}_pose{seed}.png"
    gq, gn = GUEST_ONLY[sid]
    fix(raw, out, person_box(girl), GIRL_ONLY, GIRL_ONLY_NEG, seed)
    fix(out, out, person_box(guest), gq, gn, seed + 1)
    print(out)


if __name__ == "__main__":
    if _argv[1] == "poses":
        for sid in POSES:
            draw_pose(list(people(sid))).save(c.CAND / f"_pose_{sid}.png")
            print(c.CAND / f"_pose_{sid}.png")
    else:
        make(_argv[1], int(_argv[2]))
