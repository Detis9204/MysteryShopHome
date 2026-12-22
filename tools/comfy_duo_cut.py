"""두 사람이 나오는 실행 컷: 사람 없는 배경을 그리고, 확정된 딸·손님 스탠딩 그림을 왼쪽·오른쪽에 붙인 뒤 살짝만 다시 그려 어우러지게 한다.
- 두 사람을 한 문구로 그리면 손님 특징(토끼 귀·뿔·안경)이 딸에게도 붙었다(2026-11-24)
- 딸만 그린 뒤 오른쪽에 손님을 그려 넣으면 '빈 자리' 문구를 우주로 읽고 딸이 가운데에 크게 나왔다
딸 그림은 유년기 봄 평상복 스탠딩(옷 입은 그림)을 그대로 쓰고, 다시 그리는 정도는 낮게(DUO_DENOISE) 둔다.

사용법: python tools/comfy_duo_cut.py <id> <시드>   (id: serve, help_halmeoni, help_friend, help_dokkaebi)
결과: art-source/screens/cut_<id>_bg<시드>.png(배경), cut_<id>_duo<시드>.png(1344×768). 이후 comfy_misc_art.py pastel·finish cut
"""
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_misc_art as m  # noqa: E402
import comfy_screen_art as c  # noqa: E402
from comfy_guided import OUTPUT, upload  # noqa: E402
sys.argv = _argv

ROOT = Path(__file__).resolve().parent.parent
DAUGHTER = ROOT / "Assets" / "Art" / "Characters" / "daughter" / "daughter_child_stand_casual_spring.png"
GUESTS = ROOT / "art-source" / "export" / "guests"
# [조정값] 붙일 자리: 바닥선 높이(1344×768), 딸·손님의 가운데 x, 키 배율(공통 캔버스 1200×2400 → 이 높이 px), 다시 그리는 정도
FLOOR_Y = 740
GIRL_X, GUEST_X = 470, 880
# 장면별로 더 가까이(여로: 자세 뼈대 방식에선 여우 무리가 나와 붙이는 방식으로, 2026-11-26)
CLOSE_X = {"help_yeoro": (560, 760), "help_kkamang": (600, 760)}
CANVAS_TO_PX = 0.30
DUO_DENOISE = float(__import__("os").environ.get("DUO_DN", "0.42"))   # 할머니와 함께면 0.42에서 딸 머리가 하얗게 바뀌어 0.32
SCENES = {   # id: (배경 문구, 손님 id, 어울리게 할 때 문구)
    "serve": ("interior of a cozy curio shop, wooden counter, shelves of antiques, warm afternoon light", "halmeoni",
              "a little girl and an old grandmother customer in a cozy curio shop, smiling at each other"),
    "help_halmeoni": ("small town street with shops, flower pots, warm afternoon", "halmeoni",
                      "a little girl and an old grandmother walking together on a small town street"),
    "help_friend": ("school yard with trees and a fence, sunny afternoon", "friend",
                    "a little girl and her friend, a white rabbit girl, in a school yard, cheerful"),
    "help_yeoro": ("cozy shop corner at evening, small tea table with two cups, warm lamp light", "yeoro",
                   "a little girl chatting with a calm fox woman with nine white tails, friendly conversation, smiling at each other"),
    "help_kkamang": ("quiet evening alley with a street lamp and potted plants, warm dusk light", "kkamang",
                     "a little girl smiling at a black cat with two tails and a bell collar sitting beside her, evening errand"),
    "help_dokkaebi": ("night market street with paper lanterns and stalls, dusk", "dokkaebi",
                      "a little girl and a young dokkaebi man with small horns at a lantern-lit night market, blue will-o'-the-wisps"),
}


def paste(canvas, stand, cx):
    a = stand.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    box = a.getbbox()
    fig = stand.crop((box[0], box[1], box[2], 2300))   # 바닥선(2300)까지
    s = CANVAS_TO_PX
    fig = fig.resize((round(fig.width * s), round(fig.height * s)), Image.LANCZOS)
    canvas.alpha_composite(fig, (round(cx - fig.width / 2), FLOOR_Y - fig.height))


def make(sid, seed):
    bg_prompt, gid, harmony = SCENES[sid]
    m.gen("cut", f"cut_{sid}_bg", seed, f"no humans, scenery, {bg_prompt}")
    bg = Image.open(c.CAND / f"cut_{sid}_bg_{seed}.png").convert("RGBA")
    gxp, hxp = CLOSE_X.get(sid, (GIRL_X, GUEST_X))
    paste(bg, Image.open(GUESTS / f"{gid}_base.png").convert("RGBA"), hxp)   # 손님(꼬리 등)을 먼저, 딸을 앞에
    paste(bg, Image.open(DAUGHTER).convert("RGBA"), gxp)
    tmp = c.CAND / f"_duo_{sid}.png"
    bg.convert("RGB").save(tmp)
    wf = c.base_wf(f"duo_{sid}", seed, f"(warm colors:1.2), (little girl with light brown bob hair:1.2), {harmony}, {bg_prompt}, soft cel shading, brown outlines, visual novel event cg",
                   1344, 768, c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
                   + ", " + m.SAFE_NEG + ", (blue tint:1.3)")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmp)}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = DUO_DENOISE
    out = c.CAND / f"cut_{sid}_duo{seed}.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__" and _argv[1] in SCENES:
    make(sys.argv[1], int(sys.argv[2]))


def solo_cg(name, seed, bg_prompt, stand_path, harmony, cx=560, height=700, denoise=0.25):   # 0.35는 딸 머리가 회색으로 바뀜
    """사람 없는 배경 + 확정 딸 스탠딩을 붙이고 살짝만 다시 그린다(학습 모델 없이 딸 얼굴을 그대로 지키려고, 2026-12-01 축제 CG)."""
    m.gen("cut", f"{name}_bg", seed, f"no humans, scenery, {bg_prompt}")
    bg = Image.open(c.CAND / f"{name}_bg_{seed}.png").convert("RGBA")
    stand = Image.open(stand_path).convert("RGBA")
    box = stand.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()
    fig = stand.crop((box[0], box[1], box[2], 2300))
    fig = fig.resize((round(fig.width * height / fig.height), height), Image.LANCZOS)
    bg.alpha_composite(fig, (round(cx - fig.width / 2), FLOOR_Y - height))
    tmp = c.CAND / f"_solo_{name}.png"
    bg.convert("RGB").save(tmp)
    wf = c.base_wf(f"solo_{name}", seed, f"(warm colors:1.2), {harmony}, {bg_prompt}, soft cel shading, brown outlines, visual novel event cg",
                   1344, 768, c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
                   + ", " + m.SAFE_NEG + ", trophy, cup, medal")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmp)}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = denoise
    out = c.CAND / f"{name}_solo{seed}.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__" and _argv[1] == "festival":
    solo_cg("cg_festival", int(_argv[2]),
            "autumn small-town street festival, (festival food stalls with striped awnings on both sides of the street:1.3), (wide empty cobblestone walkway in the center:1.4), paper lanterns, maple leaves, warm afternoon light",   # 1차는 좌판 없이 단풍길만
            Path(__file__).resolve().parent.parent / "art-source" / "export" / "daughter_teen_stand_casual_autumn.png",
            "a teenage girl with (light ash brown hair in a high ponytail:1.3), green eyes, standing in front of a festival stall, smiling happily, enjoying the autumn festival",
            cx=int(_argv[3]) if len(_argv) > 3 else 560, height=int(_argv[4]) if len(_argv) > 4 else 700)


# ── 어우러지게 붙이기(2026-12-04 사용자 지적: 배경과 캐릭터가 따로 논다) ──
# 원인: ① 흰 바탕 고른 빛으로 그린 캐릭터 색이 배경 빛과 다름 ② 발밑 그림자 없음 ③ 다시 그리는 정도가 낮아 붙인 자국이 남음
# 고침: 테두리 깎기 → 캐릭터 색을 배경 쪽으로 당김 → 발밑 그림자 → 윤곽선(Canny)을 붙잡은 채 빛·그늘을 더 세게 다시 그림
# [조정값] 색 당김 비율, 테두리 깎는 폭(px), 그림자 불투명도·크기, 다시 그리는 정도, 윤곽선 붙잡는 강도·구간
MATCH_RATIO = float(__import__("os").environ.get("INT_MATCH", "0.3"))
EDGE_ERODE = 3
SHADOW_A, SHADOW_W, SHADOW_H = 110, 0.9, 26
INT_DENOISE = float(__import__("os").environ.get("INT_DN", "0.5"))
INT_CN_STRENGTH = float(__import__("os").environ.get("INT_CN", "0.55"))
INT_CN_END = 0.7


def integrate_paste(bg, stand, cx, height, floor_y=FLOOR_Y):
    """확정 스탠딩을 배경 빛에 맞춰 붙인다(그림만 만들고, 다시 그리기는 integrate_redraw)."""
    import numpy as np
    from PIL import ImageDraw, ImageFilter
    box = stand.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()
    fig = stand.crop((box[0], box[1], box[2], 2300))
    fig = fig.resize((round(fig.width * height / fig.height), height), Image.LANCZOS)
    # ① 흰 테두리 깎기 + 가장자리 살짝 흐리게
    a = fig.getchannel("A").filter(ImageFilter.MinFilter(EDGE_ERODE * 2 + 1)).filter(ImageFilter.GaussianBlur(1.2))
    x0, y0 = round(cx - fig.width / 2), floor_y - height
    # ② 색을 캐릭터 둘레 배경 평균 쪽으로 당김(밝기는 절반만)
    arr = np.asarray(fig.convert("RGB")).astype(np.float32)
    m = np.asarray(a) > 128
    around = np.asarray(bg.convert("RGB").crop((max(0, x0 - 150), max(0, y0), min(bg.width, x0 + fig.width + 150), floor_y))).astype(np.float32)
    shift = around.reshape(-1, 3).mean(0) - arr[m].mean(0)
    shift = shift - shift.mean() * 0.5
    arr = np.clip(arr + shift * MATCH_RATIO, 0, 255)
    fig = Image.fromarray(arr.astype(np.uint8)).convert("RGBA")
    fig.putalpha(a)
    # ③ 발밑 그림자(타원, 흐리게)
    sh = Image.new("RGBA", bg.size, (0, 0, 0, 0))
    w = fig.width * SHADOW_W
    ImageDraw.Draw(sh).ellipse([cx - w / 2, floor_y - SHADOW_H / 2, cx + w / 2, floor_y + SHADOW_H / 2], fill=(60, 40, 30, SHADOW_A))
    bg.alpha_composite(sh.filter(ImageFilter.GaussianBlur(8)))
    bg.alpha_composite(fig, (x0, y0))
    return bg


def integrate_redraw(src, out, seed, prompt, extra_neg=""):
    """붙인 그림 전체를 윤곽선은 붙잡고(얼굴·옷 모양 유지) 빛·그늘은 새로 그리게 다시 그린다."""
    from comfy_guided import CONTROLNET
    im = Image.open(src).convert("RGB")
    w, h = im.size
    wf = c.base_wf("int_" + Path(out).stem, seed, f"(warm colors:1.1), {prompt}, consistent lighting, soft cel shading, brown outlines, visual novel event cg",
                   w, h, c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
                   + ", " + m.SAFE_NEG + ", flat lighting, pasted, sticker, white outline" + (", " + extra_neg if extra_neg else ""))
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(src)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.15, "high_threshold": 0.4}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": INT_CN_STRENGTH, "start_percent": 0.0, "end_percent": INT_CN_END, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = INT_DENOISE
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__" and _argv[1] == "festival-int":
    # 사용법: festival-int <배경 시드> <시드> [cx] [키]
    bgseed, seed = int(_argv[2]), int(_argv[3])
    bg = Image.open(c.CAND / f"cg_festival_bg_{bgseed}.png").convert("RGBA")
    integrate_paste(bg, Image.open(ROOT / "art-source" / "export" / "daughter_teen_stand_casual_autumn.png").convert("RGBA"),
                    int(_argv[4]) if len(_argv) > 4 else 640, int(_argv[5]) if len(_argv) > 5 else 700)
    tmp = c.CAND / f"_int_festival_{bgseed}.png"
    bg.convert("RGB").save(tmp)
    integrate_redraw(tmp, c.CAND / f"cg_festival_int{bgseed}_{seed}.png", seed,
                     "a teenage girl with (light ash brown hair in a high ponytail:1.3), green eyes, (cream knit cardigan:1.2), (olive green plaid long skirt:1.3), white socks, brown loafers, standing on an autumn festival street, smiling happily, "
                     "autumn small-town street festival, festival food stalls with striped awnings, paper lanterns, maple leaves, warm afternoon light",
                     "trophy, cup, medal, brown skirt")


# ── 장면 포즈째 한 번에 그리기(2026-12-04 사용자 지적: 붙이면 상황에 맞는 포즈가 없다) ──
# 한 사람만 나오는 그림은 섞일 손님이 없으니, 딸 모습·옷을 문구로 적고 배경과 동작을 함께 그린다.
TEEN_AUTUMN = ("1girl, solo, teenage girl, (light ash brown hair in a high ponytail:1.3), bangs, green eyes, "
               "(cream knit cardigan:1.2) over a white blouse, (olive green plaid long skirt below the knees:1.3), white socks, brown loafers")
FESTIVAL_ACTS = {
    "apple": "(buying a candy apple at a festival food stall:1.3), reaching out to take it from the stall, leaning forward, side view, happy smile",
    "walk": "(walking down the festival street holding a candy apple:1.3), looking around at the stalls with sparkling eyes, three-quarter view, mid-stride",
    "game": "(crouching at a festival goldfish scooping stall:1.3), holding a paper scoop over a water tub, excited expression, side view",
}


def scene_cg(name, seed, look, act, place, extra_neg=""):
    wf = c.base_wf(f"scene_{name}", seed, f"(warm colors:1.1), {look}, {act}, {place}, dynamic composition, soft cel shading, brown outlines, visual novel event cg",
                   1344, 768, c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
                   + ", " + m.SAFE_NEG + ", multiple girls, 2girls, crowd in foreground, standing still, looking at viewer" + (", " + extra_neg if extra_neg else ""))
    out = c.CAND / f"{name}_{seed}.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__" and _argv[1] == "festival-scene":
    # 사용법: festival-scene <동작 id> <시드>
    scene_cg(f"cg_festival_{_argv[2]}", int(_argv[3]), TEEN_AUTUMN, FESTIVAL_ACTS[_argv[2]],
             "autumn small-town street festival, festival food stalls with striped awnings, paper lanterns, maple leaves, warm afternoon light",
             "trophy, cup, medal, short skirt, miniskirt")


def fix_parts(src, out, boxes, prompt, seed, denoise, extra_neg="", block=None):
    """인물 그림의 정해진 자리만 다시 그린다(옷 무늬·머리핀 등). block=(상자, 색)이면 그 자리를 먼저 색으로 칠해 두고 그린다."""
    from PIL import ImageDraw, ImageFilter
    img = Image.open(src).convert("RGB")
    work = img.copy()
    if block:
        ImageDraw.Draw(work).rounded_rectangle(block[0], radius=3, fill=block[1])
    mask = Image.new("L", img.size, 0)
    for b in boxes:
        ImageDraw.Draw(mask).rectangle(b, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(5))
    work.save(c.CAND / "_fix_in.png"); mask.convert("RGB").save(c.CAND / "_fix_mask.png")
    wf = c.base_wf("fix", seed, f"{prompt}, soft cel shading, brown outlines, visual novel event cg", img.width, img.height,
                   c.NEG.replace("people, character, 1girl, humans, ", "") + ", " + m.SAFE_NEG + (", " + extra_neg if extra_neg else ""))
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(c.CAND / "_fix_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(c.CAND / "_fix_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = denoise
    gen = Image.open(OUTPUT / c.run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(out)
    print(out)


# [조정값] 축제 시안 A(cg_festival_apple_51) 고칠 자리(1344×768): 카디건 몸통·팔, 머리핀
FEST_A_CARDIGAN = [(515, 262, 760, 548), (700, 355, 868, 445)]
FEST_A_CLIP = (772, 176, 800, 186)

if __name__ == "__main__" and _argv[1] == "festival-fixA":
    S = c.CAND
    seed = int(_argv[2])
    fix_parts(S / "cg_festival_apple_51.png", S / f"_festA_card_{seed}.png", FEST_A_CARDIGAN,
              "1girl, teenage girl leaning forward at a festival stall, (plain smooth pale yellow knit cardigan with buttons:1.4), white blouse, olive green plaid long skirt, warm afternoon light",
              seed, 0.6, "(cable knit:1.4), cable pattern, braided pattern, textured sweater")
    fix_parts(S / f"_festA_card_{seed}.png", S / f"cg_festival_A_{seed}.png", [(762, 166, 810, 196)],
              "1girl, light ash brown hair, (small pink hair clip on the bangs:1.4)", seed, 0.45, "", (FEST_A_CLIP, (240, 150, 170)))
