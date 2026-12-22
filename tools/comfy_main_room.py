"""메인 방 바탕(bg_shop_day·dusk)을 딸 스탠딩과 같은 그림체로 다시 그린다(2026-12-05, PM UI 다듬기 3차).

지금 바탕은 베이지 벽에 선반·기둥만 떠 있어 비어 보였다. 같은 구도로 벽 아랫단 판자·나무 바닥·등불 빛을 넣은
구도 가이드를 코드로 그리고, 그 가이드에서 img2img + Canny로 다시 그린다. 계절은 창밖 그림(win_*)이 따로 맡으므로
바탕은 낮·저녁 두 장이다.

  python tools/comfy_main_room.py guide                      → art-source/screens/_main_room_guide.png (1344×768)
  python tools/comfy_main_room.py draw <시드...>             → art-source/screens/main_room_<시드>.png
  python tools/comfy_main_room.py finish <시드> [day|dusk]   → art-source/export/bg_shop_<day|dusk>.png (1920×1080, 창 유리 투명)
  python tools/comfy_main_room.py dusk <시드> <낮 후보 시드> → 낮 후보에서 저녁빛으로 바꾼 후보

좌표는 게임(MainView.ShopBackdrop)과 같은 1920×1080 기준이다.
"""
import os
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools"))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_screen_art as c  # noqa: E402
sys.argv = _argv
from comfy_guided import upload  # noqa: E402

GUIDE = c.CAND / "_main_room_guide.png"
EXPORT = ROOT / "art-source" / "export"

# ── 게임 좌표(1920×1080). MainView.ShopBackdrop과 맞춘다 ──
SHELVES_Y = (255, 420, 585)          # 왼쪽 선반 3단 윗면
SHELF_X = (75, 510)
PILLAR = (556, 60, 620, 840)         # 키 재는 기둥
WINDOW = (1290, 90, 1830, 510)       # 창틀 바깥(유리는 c.GLASS_BOX)
SHOWCASE_Y = 690                     # 진열대 윗면(소품이 y 580~690에 놓인다)
SHOWCASE_X = (1150, 1890)
WAINSCOT_TOP, FLOOR_TOP = 640, 840   # 벽 아랫단 판자 시작, 바닥 시작

# [조정값] 다시 그리는 정도와 Canny 강도. 낮으면 가이드처럼 납작하고, 높으면 선반·기둥 자리가 움직인다
ROOM_DENOISE = float(os.environ.get("ROOM_DN", "0.78"))
ROOM_CANNY = float(os.environ.get("ROOM_CN", "0.6"))

ROOM = ("no humans, scenery, indoors, interior of a small cozy old curio shop back room, (warm cream plaster wall:1.1), "
        "(wooden wainscoting on the lower wall:1.2), wooden floorboards, wooden wall shelves on the left, "
        "(empty top shelf:1.3), (empty middle shelf:1.3), a potted plant and two mugs on the bottom shelf, "
        "tall wooden pillar, large wooden window on the right wall, low wooden display cabinet under the window, "
        "a small wooden box and a few books on the cabinet, (warm lamp light:1.2), hanging paper lantern glowing, "
        "soft sunbeams, tiny floating sparkles of light, depth, soft cel shading, soft shadows, brown outlines, "
        "warm palette, visual novel background, eye level, wide shot, anime background, detailed background")
DUSK = ("evening, (warm orange lamplight:1.2), glowing paper lantern, cozy dim room, soft purple shadows, "
        "tiny glowing spirit lights floating")
NEG_ROOM = c.NEG + ", (photorealistic:1.3), photo, 3d, realistic, empty room, minimalist, (furniture in the center:1.2), chair, table, bed, door in the center, stairs, (food:1.3), (cake:1.3), dessert, (coffee cup:1.2), teacup, plates, cafe, bakery"
# 1차(12-05) 시드 1·2는 위칸·가운데칸에 컵·케이크를 그려 카페처럼 보였다 → 음식·찻잔을 빼고, 빈 칸은 clear로 지운다


def _wood(d, box, base=(122, 84, 56), grain=True):
    d.rectangle(box, fill=base)
    x0, y0, x1, y1 = box
    dark = tuple(max(0, v - 30) for v in base)
    d.rectangle(box, outline=dark, width=3)
    if grain and x1 - x0 > y1 - y0:
        for y in range(y0 + 6, y1 - 3, 7):
            d.line([(x0 + 4, y), (x1 - 4, y)], fill=tuple(max(0, v - 12) for v in base), width=1)


def make_guide():
    W, H = 1920, 1080
    img = Image.new("RGB", (W, H), (236, 224, 200))
    d = ImageDraw.Draw(img)
    # 벽: 위가 조금 어둡고 아래·창 쪽이 밝게
    for y in range(WAINSCOT_TOP):
        t = y / WAINSCOT_TOP
        d.line([(0, y), (W, y)], fill=(int(222 + 16 * t), int(206 + 16 * t), int(178 + 18 * t)))
    # 벽 아랫단 판자
    d.rectangle([0, WAINSCOT_TOP, W, FLOOR_TOP], fill=(150, 104, 70))
    d.rectangle([0, WAINSCOT_TOP - 14, W, WAINSCOT_TOP + 4], fill=(118, 80, 52))   # 걸레받이 위 몰딩
    for x in range(0, W, 120):
        d.rectangle([x + 14, WAINSCOT_TOP + 28, x + 106, FLOOR_TOP - 24], outline=(124, 84, 56), width=4)
    d.rectangle([0, FLOOR_TOP - 10, W, FLOOR_TOP], fill=(100, 68, 46))
    # 바닥: 원근 판자
    for y in range(FLOOR_TOP, H):
        t = (y - FLOOR_TOP) / (H - FLOOR_TOP)
        d.line([(0, y), (W, y)], fill=(int(168 + 20 * t), int(118 + 14 * t), int(78 + 8 * t)))
    vx = W // 2
    for i in range(-14, 15):
        d.line([(vx + i * 40, FLOOR_TOP), (vx + i * 150, H)], fill=(132, 90, 60), width=2)
    for y in (880, 935, 1005):
        d.line([(0, y), (W, y)], fill=(140, 96, 64), width=2)
    # 왼쪽 선반 3단 + 받침
    for y in SHELVES_Y:
        _wood(d, [SHELF_X[0], y, SHELF_X[1], y + 20])
        for bx in (SHELF_X[0] + 40, SHELF_X[1] - 52):
            d.polygon([(bx, y + 20), (bx + 14, y + 20), (bx + 14, y + 56)], fill=(100, 68, 46))
    # 아랫칸 화분·머그컵(바탕 소품)
    y = SHELVES_Y[2]
    d.polygon([(110, y), (180, y), (190, y - 70), (100, y - 70)], fill=(96, 70, 54))
    d.ellipse([90, y - 160, 200, y - 60], fill=(96, 140, 84))
    d.rectangle([270, y - 60, 320, y], fill=(238, 232, 220), outline=(150, 130, 110), width=3)
    d.rectangle([345, y - 72, 410, y], fill=(238, 232, 220), outline=(150, 130, 110), width=3)
    # 키 재는 기둥(바닥까지)
    _wood(d, [PILLAR[0], PILLAR[1] - 60, PILLAR[2], FLOOR_TOP + 20], base=(116, 78, 52), grain=False)
    # 창
    x0, y0, x1, y1 = WINDOW
    d.rectangle(WINDOW, fill=(118, 80, 52))
    gx0, gy0, gx1, gy1 = c.GLASS_BOX
    d.rectangle(c.GLASS_BOX, fill=(214, 232, 242))
    mx, my = (gx0 + gx1) // 2, (gy0 + gy1) // 2
    d.rectangle([mx - 8, gy0, mx + 8, gy1], fill=(118, 80, 52))
    d.rectangle([gx0, my - 8, gx1, my + 8], fill=(118, 80, 52))
    d.rectangle([x0 - 20, y1, x1 + 20, y1 + 18], fill=(104, 70, 46))                # 창턱
    # 진열장(창 아래, 바닥에 섬)
    _wood(d, [SHOWCASE_X[0], SHOWCASE_Y, SHOWCASE_X[1], SHOWCASE_Y + 24], base=(110, 74, 48))
    d.rectangle([SHOWCASE_X[0] + 20, SHOWCASE_Y + 24, SHOWCASE_X[1] - 20, FLOOR_TOP + 60], fill=(132, 90, 60), outline=(96, 64, 42), width=4)
    for i in range(3):
        cx = SHOWCASE_X[0] + 40 + i * 240
        d.rectangle([cx, SHOWCASE_Y + 50, cx + 200, FLOOR_TOP + 36], outline=(104, 70, 46), width=4)
    d.rectangle([1700, SHOWCASE_Y - 70, 1840, SHOWCASE_Y], fill=(130, 82, 52), outline=(90, 60, 40), width=3)   # 작은 상자
    for i, col in enumerate([(70, 96, 80), (84, 110, 92), (210, 200, 180)]):
        d.rectangle([1600 + i * 26, SHOWCASE_Y - 90, 1622 + i * 26, SHOWCASE_Y], fill=col)
    # 천장에 매단 등불과 따뜻한 빛
    lx = 1000
    d.line([(lx, 0), (lx, 40)], fill=(90, 60, 40), width=3)
    d.ellipse([lx - 45, 40, lx + 45, 140], fill=(250, 214, 150), outline=(160, 110, 70), width=3)
    glow = Image.new("RGB", (W, H), (0, 0, 0))
    ImageDraw.Draw(glow).ellipse([lx - 420, -260, lx + 420, 460], fill=(60, 40, 10))
    glow = glow.filter(ImageFilter.GaussianBlur(120))
    from PIL import ImageChops
    img = ImageChops.add(img, glow)
    # 창으로 들어오는 빛(바닥 위 밝은 띠)
    beam = Image.new("RGB", (W, H), (0, 0, 0))
    ImageDraw.Draw(beam).polygon([(1310, 500), (1810, 500), (1500, 1080), (900, 1080)], fill=(30, 26, 14))
    img = ImageChops.add(img, beam.filter(ImageFilter.GaussianBlur(40)))
    # 게임 배치와 같게 1920×1097로 늘린 뒤 1344×768(finish가 위아래 8px씩 잘라 1080으로 되돌린다)
    pad = Image.new("RGB", (W, 1097), (236, 224, 200))
    pad.paste(img.crop((0, 0, W, 8)).resize((W, 8)), (0, 0))
    pad.paste(img, (0, 8))
    pad.paste(img.crop((0, H - 9, W, H)), (0, 8 + H))
    out = pad.resize((1344, 768), Image.LANCZOS)
    c.CAND.mkdir(parents=True, exist_ok=True)
    out.save(GUIDE)
    print(GUIDE)


def draw(seed, prompt=ROOM, src=None, denoise=None, prefix=None):
    wf = c.base_wf(prefix or f"main_room_{seed}", seed, prompt, 1344, 768, NEG_ROOM)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(Path(src) if src else GUIDE)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": c.CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": ROOM_CANNY, "start_percent": 0.0, "end_percent": 0.7, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = denoise or ROOM_DENOISE
    c.save(c.run(wf, "17"), prefix or f"main_room_{seed}")


# [조정값] 위칸·가운데칸 물건을 지울 자리(1344×768 후보 기준, 선반 판 바로 위). 후보마다 선반 높이를 보고 맞춘다
CLEAR_BOXES = [(58, 238, 350, 299)]   # 시드 4: 위칸은 이미 비어 있고 가운데칸 머그컵만 지운다
CLEAR_WALL = (58, 100, 350, 160)   # 덮을 빈 벽 조각(위칸 위)


def clear(name, out_name):
    """선반 위칸(계절 상품)·가운데칸(손님 선물) 위 물건을 빈 벽 조각으로 덮는다. AI로 지우면 새 물건을 또 그렸다(11-13)."""
    # 벽 조각을 옮겨 붙이면 밝기가 달라 네모가 보였다(12-05) → 줄마다 상자 왼쪽·오른쪽 벽 색을 이어 칠한다
    img = Image.open(c.CAND / f"{name}.png").convert("RGB")
    px = img.load()
    for x0, y0, x1, y1 in CLEAR_BOXES:
        for y in range(y0, y1):
            left = [sum(px[x0 - k, y][i] for k in range(1, 4)) / 3 for i in range(3)]
            right = [sum(px[x1 + k, y][i] for k in range(0, 3)) / 3 for i in range(3)]
            for x in range(x0, x1):
                t = (x - x0) / (x1 - x0)
                px[x, y] = tuple(round(left[i] * (1 - t) + right[i] * t) for i in range(3))
    img.save(c.CAND / f"{out_name}.png")
    print(c.CAND / f"{out_name}.png")


def finish(name, time="day"):
    c.finish_bg(c.CAND / f"{name}.png", EXPORT / f"bg_shop_{time}.png")


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "guide":
        make_guide()
    elif a and a[0] == "draw":
        for s in a[1:] or ["1", "2"]:
            draw(int(s))
    elif a and a[0] == "dusk":
        draw(int(a[1]), ROOM + ", " + DUSK, c.CAND / f"main_room_{a[2]}.png", 0.5, f"main_room_dusk_{a[1]}")
    elif a and a[0] == "clear":
        clear(a[1], a[2])
    elif a and a[0] == "finish":
        finish(a[1], a[2] if len(a) > 2 else "day")
    elif not a or a[0] not in ("dusk-grade", "finish-dusk", "clear-cabinet"):
        print(__doc__)


# [조정값] 저녁 색 입히기: 방 전체를 이 색으로 곱하고, 등불 둘레(1344×768 기준)에 따뜻한 빛을 더한다
DUSK_MULT = (0.66, 0.56, 0.66)
DUSK_LAMP = (700, 70, 520, (120, 70, 20))   # 중심 x, y, 반지름, 더하는 색


def dusk_grade(name, out_name):
    """AI로 저녁빛을 그리면 낮처럼 밝게 나왔다(12-05) → 고른 저녁 후보에 코드로 저녁 색을 입힌다."""
    from PIL import ImageChops
    img = Image.open(c.CAND / f"{name}.png").convert("RGB")
    r, g, b = img.split()
    img = Image.merge("RGB", [ch.point(lambda v, k=k: round(v * k)) for ch, k in zip((r, g, b), DUSK_MULT)])
    x, y, rad, col = DUSK_LAMP
    glow = Image.new("RGB", img.size, (0, 0, 0))
    ImageDraw.Draw(glow).ellipse([x - rad, y - rad, x + rad, y + rad], fill=col)
    img = ImageChops.add(img, glow.filter(ImageFilter.GaussianBlur(rad * 0.45)))
    img.save(c.CAND / f"{out_name}.png")
    print(c.CAND / f"{out_name}.png")


if __name__ == "__main__" and sys.argv[1:2] == ["dusk-grade"]:
    dusk_grade(sys.argv[2], sys.argv[3])


def finish_dusk(name, graded):
    """저녁 색을 입히면 유리가 갈색으로 보여 투명 처리가 덜 됐다(12-05) → 유리 자리는 색 입히기 전 그림에서 잡는다."""
    tmp = c.CAND / "_dusk_alpha.png"
    c.finish_bg(c.CAND / f"{name}.png", tmp)
    c.finish_bg(c.CAND / f"{graded}.png", EXPORT / "bg_shop_dusk.png")
    out = Image.open(EXPORT / "bg_shop_dusk.png")
    out.putalpha(Image.open(tmp).getchannel("A"))
    out.save(EXPORT / "bg_shop_dusk.png")
    print(EXPORT / "bg_shop_dusk.png")


if __name__ == "__main__" and sys.argv[1:2] == ["finish-dusk"]:
    finish_dusk(sys.argv[2], sys.argv[3])


# [조정값] 진열장 윗면 물건 지우기(1344×768 기준, 12-05 PM: 진열 소품이 6개까지 나와 그림 속 화분·상자와 겹쳤다).
# 창턱·벽·판자는 가로로 같은 무늬라, 물건 왼쪽의 깨끗한 띠(TILE_SRC)를 가로로 되풀이해 덮는다
CABINET_CLEAR = [((1018, 334, 1087, 356), (960, 1015)), ((1100, 334, 1135, 356), (960, 1015)),   # 창 아래틀(가운데 창살은 남김)
                 ((1015, 356, 1291, 494), (935, 1000))]     # 창턱·벽·몰딩·판자·진열장 윗면(같은 줄의 깨끗한 띠)
CABINET_FEATHER = 1    # 오른쪽 끝 섞는 폭(px). 되풀이 무늬 이음새는 아래 cabinet_smooth로 다듬는다
# 넓은 띠(x 600~1000)에서 가져오면 창턱 그림자·진열장 모서리가 없어 더 어색했다(12-05)
CABINET_SMOOTH_DN = 0.4   # [조정값] 덮은 자리를 살짝 다시 그려 이음새를 지우는 정도



def clear_cabinet(name, out_name):
    img = Image.open(c.CAND / f"{name}.png").convert("RGB")
    src = img.copy()
    px, sp = img.load(), src.load()
    for (x0, y0, x1, y1), (s0, s1) in CABINET_CLEAR:
        for y in range(y0, y1):
            for x in range(x0, x1):
                new = sp[s0 + (x - x0) % (s1 - s0), y]
                t = min(1.0, (x1 - x) / CABINET_FEATHER) if y >= 380 else 1.0
                px[x, y] = tuple(round(n * t + o * (1 - t)) for n, o in zip(new, sp[x, y]))
    img.save(c.CAND / f"{out_name}.png")
    print(c.CAND / f"{out_name}.png")


def cabinet_smooth(name, out_name, seed=7, prompt=ROOM):
    """덮은 자리만 낮은 세기로 다시 그려 되풀이 무늬 이음새를 지운다."""
    from comfy_guided import upload as up
    img = Image.open(c.CAND / f"{name}.png").convert("RGB")
    mask = Image.new("L", img.size, 0)
    for (x0, y0, x1, y1), _ in CABINET_CLEAR:
        ImageDraw.Draw(mask).rectangle([x0 - 6, y0, x1 + 6, y1], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(4))
    img.save(c.CAND / "_cab_in.png"); mask.convert("RGB").save(c.CAND / "_cab_mask.png")
    wf = c.base_wf("cab", seed, prompt + ", (empty cabinet top:1.3), nothing on the cabinet", img.width, img.height,
                   NEG_ROOM + ", plant, pot, box, vase, books, objects on the cabinet")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": up(c.CAND / "_cab_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": up(c.CAND / "_cab_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = CABINET_SMOOTH_DN
    gen = Image.open(c.OUTPUT / c.run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(c.CAND / f"{out_name}.png")
    print(c.CAND / f"{out_name}.png")


if __name__ == "__main__" and sys.argv[1:2] == ["clear-cabinet"]:
    clear_cabinet(sys.argv[2], sys.argv[3] + "_t")
    cabinet_smooth(sys.argv[3] + "_t", sys.argv[3])
