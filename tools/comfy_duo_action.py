"""손님 돕기 실행 컷: 딸과 손님이 '같은 일을 함께 하는' 장면(2026-11-26, 사용자).
사용자: 가운데 두 사람이 서 있고 딸이 정면을 보는 그림은 돕는 느낌이 안 난다 → 손님과 같은 행위를 하는 모습으로.

1) 두 사람이 함께 일하는 장면을 한 문구로 그린다(딸은 왼쪽, 손님은 오른쪽). 구도·동작은 AI에 맡긴다
2) 왼쪽 절반은 딸 문구로, 오른쪽 절반은 손님 문구로 한 번 더 다듬어(FIX_DENOISE) 서로 옮겨붙은 특징(귀·뿔·꼬리·안경)을 지운다

사용법: python tools/comfy_duo_action.py <id> <시드>   (id = help_<손님>)
결과: art-source/screens/cut_<id>_act<시드>_raw.png, cut_<id>_act<시드>.png. 이후 comfy_misc_art.py pastel·finish cut
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_misc_art as m  # noqa: E402
import comfy_screen_art as c  # noqa: E402
from comfy_guided import OUTPUT, upload  # noqa: E402
sys.argv = _argv

# [조정값] 절반 다듬기 정도, 왼쪽·오른쪽 경계(그림 폭 비율)와 경계 흐림
FIX_DENOISE = 0.62
SPLIT, SPLIT_FEATHER = 0.5, 40

GIRL = ("little girl, (short bob light brown hair:1.2), hair clip, grey eyes, pastel yellow cardigan, light blue long skirt, "
        "(human girl, no animal ears, no horns, no glasses:1.2)")
GIRL_NEG = "animal ears, rabbit ears, cat ears, fox ears, horns, glasses, tail, grey hair, white hair, old, kemonomimi"
# id: (함께 하는 장면 — 딸 왼쪽·손님 오른쪽, 손님만 문구, 손님 제외)
SCENES = {
    "help_halmeoni": ("a little girl on the left and an old grandmother on the right sitting side by side at a knitting shop table, "
                      "(both winding balls of colorful yarn together:1.3), shelves of yarn, warm afternoon",
                      "old grandmother, grey hair in a bun, round glasses, knitted scarf, brown cardigan, winding yarn, smiling", "young, child"),
    "help_friend": ("a little girl on the left and her friend, a white rabbit girl, on the right, (both carrying flower pots in their arms:1.3), "
                    "walking side by side to deliver flowers, flower shop street, sunny",
                    "(anthro:1.4), (furry:1.4), white rabbit girl, (rabbit head:1.3), long rabbit ears, white fur, pale yellow hoodie, light blue pants, "
                    "carrying a flower pot, cheerful", "human face, human hair, human ears"),
    "help_collector": ("a little girl on the left and an owl gentleman on the right sitting side by side at a wooden desk, "
                       "(both writing in old notebooks:1.3), antique items and a magnifying glass on the desk, cozy study, warm light",
                       "(anthro:1.4), (furry:1.4), owl, eurasian eagle-owl head, feather ear tufts, large orange eyes, beak, beige plaid vest, bow tie, "
                       "writing in a notebook", "human face, human hair, human ears"),
    "help_woodworker": ("a little girl on the left and a kind man in a work apron on the right, (standing side by side at a workbench, both sanding small wooden blocks:1.3), "
                        "small woodworking workshop, wood shavings, tools on the wall, warm light",   # 1차 '상자에 쌓기'는 딸이 나무 더미에 엎드리거나 갇혔다
                        "(adult man in his thirties:1.3), short black hair, light stubble, grey shirt, white canvas work apron, stacking wood pieces",
                        "1girl, female, child"),
    "help_dokkaebi": ("a little girl on the left and a cheerful young man with small horns on the right, (both arranging brass bells and trinkets "
                      "on a night market stall:1.3), paper lanterns, floating blue will-o'-the-wisps, dusk",
                      "young man, (two small horns on his forehead:1.4), messy pale hair, men's hanbok vest, arranging brass bells, "
                      "(floating blue will-o'-the-wisps:1.2)", "1girl, female, child"),
    "help_sori": ("a little girl on the left and a small forest spirit girl on the right, (both kneeling and planting seedlings in the soil:1.3), "
                  "watering can, mossy forest clearing, glowing spores, evening",
                  "(forest spirit girl:1.3), green hair made of leaves and moss, leaf-shaped ears, long white dress, kneeling, planting a seedling",
                  "short dress"),
    "help_question": ("a little girl on the left and a gentle semi-transparent ghost on the right sitting side by side on a bench, "
                      "(both looking at an old photo album together:1.3), small town at dusk, street lamps",
                      "(semi-transparent ghost:1.3), pale blue hair, light blue long coat, pink scarf, faint glow, looking at a photo album",
                      "horror, nude"),
    "help_yeoro": ("a little girl on the left and a calm fox woman with nine white tails on the right, (both cooking together in a small kitchen, "
                   "stirring a pot and chopping vegetables:1.3), warm evening light",
                   "adult woman, kitsune, fox ears, (nine fluffy white fox tails:1.3), long silver-white hair, golden eyes, cream knit cardigan, "
                   "light blue long skirt, apron, cooking", "child, nude, cleavage"),
    "help_kkamang": ("(1girl, solo human:1.4), a little girl kneeling on the left and (a small black cat with two tails:1.3) on the right, "
                     "(both looking at a map spread on the ground together:1.3), a small parcel beside them, evening alley, street lamp",   # 1차는 고양이 귀 아이가 둘 나왔다
                     "black cat, nekomata, (two tails:1.3), bell collar, four legs, walking, carrying a letter in its mouth",
                     "human, humanoid, girl"),
}


def neg_base():
    return (c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "") + ", " + m.SAFE_NEG
            + ", (blue tint:1.3), crowd, extra people")


def half_fix(src, out, side, prompt, neg, seed):
    img = Image.open(src).convert("RGB")
    w, h = img.size
    mask = Image.new("L", img.size, 0)
    x = int(w * SPLIT)
    ImageDraw.Draw(mask).rectangle((0, 0, x, h) if side == "left" else (x, 0, w, h), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(SPLIT_FEATHER))
    tin, tmk = c.CAND / "_half_in.png", c.CAND / "_half_mask.png"
    img.save(tin); mask.convert("RGB").save(tmk)
    wf = c.base_wf("half", seed, f"(warm colors:1.2), {prompt}, soft cel shading, brown outlines", w, h, neg_base() + ", " + neg)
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
    scene, guest, guest_neg = SCENES[sid]
    # 사람이 크게 잘리거나 물건만 나오지 않게 '온몸·넓게·딱 두 명'을 앞에 둔다(2026-11-26, 1차에서 윤서·강 선생·도윤이 그랬음)
    wf = c.base_wf(f"act_{sid}", seed, f"(warm colors:1.2), (wide shot:1.3), (full body:1.3), (exactly two characters:1.3), {scene}, "
                   "soft cel shading, brown outlines, "
                   "visual novel event cg", 1344, 768, neg_base())
    raw = c.CAND / f"cut_{sid}_act{seed}_raw.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(raw)
    out = c.CAND / f"cut_{sid}_act{seed}.png"
    half_fix(raw, out, "left", GIRL, GIRL_NEG, seed + 1)
    half_fix(out, out, "right", guest, guest_neg, seed + 2)
    print(out)


if __name__ == "__main__":
    make(_argv[1], int(_argv[2]))
