"""상태 화면 바탕 '딸의 방'(bg_room_child·teen·young, 1920×1080)을 메인 방과 같은 그림체로 그린다(2026-12-05, PM 요청).

게임에서 45% 투명도로 흐리게 깔리고, 가운데(735~1410)는 판에 가려진다. 보이는 곳은 왼쪽 0~735, 아래 띠, 오른쪽 아래다.
가장 높은 능력치 소품(prop_room_*)이 (470,640,260,260)에 놓이므로, x 420~800, y 895에 낮은 나무 상자 윗면을 둔다.
딸은 그리지 않는다(빈 방). 구도 가이드를 코드로 그린 뒤 img2img + Canny(comfy_main_room.draw)로 그린다.

  python tools/comfy_daughter_room.py guide <child|teen|young>
  python tools/comfy_daughter_room.py draw <child|teen|young> <시드...>   → art-source/screens/room_<나이>_<시드>.png
  python tools/comfy_daughter_room.py finish <child|teen|young> <시드>    → art-source/export/bg_room_<나이>.png
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools"))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_main_room as mr  # noqa: E402
c = mr.c
sys.argv = _argv

EXPORT = ROOT / "art-source" / "export"
# ── 게임 좌표(1920×1080, 개발 세션 12-05) ──
PROP_STAND = (420, 895, 800)          # 소품이 올라설 낮은 상자 윗면: x0, y, x1
FLOOR_TOP = 780
WINDOW = (70, 130, 430, 560)
BED = (1380, 640, 1920, 1080)

AGES = {
    "child": ("a young girl's cozy bedroom, pastel pink and cream wallpaper with small flower pattern, lace curtains, "
              "a small wooden desk with crayons and drawings under the window, stuffed animals on the bed, "
              "a quilted patchwork blanket, children's picture books, a small rug", (240, 214, 214)),
    "teen": ("a teenage girl's tidy bedroom, light mint and cream wallpaper, simple curtains, a wooden study desk with "
             "a desk lamp and stacked school books under the window, a cork board with pinned photos and notes, "
             "a neat bed with a plain blanket, a small potted plant", (214, 232, 222)),
    "young": ("a young woman's calm bedroom, warm beige wall, linen curtains, a wooden desk with an old ledger, "
              "a small antique lamp and a notebook under the window, a bookshelf with old books, dried flowers in a vase, "
              "a neat bed with a knitted blanket, warm and grown-up atmosphere", (232, 220, 200)),
}
ROOM_BASE = ("no humans, scenery, indoors, {desc}, (low wooden chest in the front with an empty flat top:1.2), "
             "wooden floor, warm afternoon sunlight from the window, soft shadows, cozy, depth, soft cel shading, "
             "brown outlines, warm palette, visual novel background, eye level, wide shot, anime background")
NEG_ROOM = mr.NEG_ROOM + ", (person:1.3), girl, child, doll face, (things on the chest:1.2), poster text, letters"


def make_guide(age):
    W, H = 1920, 1080
    wall = AGES[age][1]
    img = Image.new("RGB", (W, H), wall)
    d = ImageDraw.Draw(img)
    for y in range(FLOOR_TOP):
        t = y / FLOOR_TOP
        d.line([(0, y), (W, y)], fill=tuple(int(v * (0.9 + 0.1 * t)) for v in wall))
    d.rectangle([0, FLOOR_TOP - 12, W, FLOOR_TOP], fill=(150, 108, 74))          # 걸레받이
    for y in range(FLOOR_TOP, H):
        t = (y - FLOOR_TOP) / (H - FLOOR_TOP)
        d.line([(0, y), (W, y)], fill=(int(176 + 18 * t), int(128 + 12 * t), int(88 + 8 * t)))
    for i in range(-14, 15):
        d.line([(W // 2 + i * 40, FLOOR_TOP), (W // 2 + i * 150, H)], fill=(146, 102, 70), width=2)
    # 창과 커튼
    x0, y0, x1, y1 = WINDOW
    d.rectangle(WINDOW, fill=(126, 88, 58))
    d.rectangle([x0 + 16, y0 + 16, x1 - 16, y1 - 16], fill=(206, 230, 244))
    d.rectangle([(x0 + x1) // 2 - 7, y0, (x0 + x1) // 2 + 7, y1], fill=(126, 88, 58))
    d.rectangle([x0, (y0 + y1) // 2 - 7, x1, (y0 + y1) // 2 + 7], fill=(126, 88, 58))
    cur = tuple(min(255, v + 12) for v in wall)
    d.polygon([(x0 - 50, y0 - 40), (x0 + 40, y0 - 40), (x0 + 10, y1 + 60), (x0 - 50, y1 + 60)], fill=cur, outline=(170, 140, 120))
    d.polygon([(x1 - 40, y0 - 40), (x1 + 50, y0 - 40), (x1 + 50, y1 + 60), (x1 - 10, y1 + 60)], fill=cur, outline=(170, 140, 120))
    d.rectangle([x0 - 70, y0 - 50, x1 + 70, y0 - 36], fill=(120, 84, 56))         # 커튼 봉
    # 창 아래 책상
    d.rectangle([30, 620, 470, 645], fill=(140, 96, 62))
    d.rectangle([50, 645, 80, 900], fill=(120, 82, 54))
    d.rectangle([420, 645, 450, 900], fill=(120, 82, 54))
    # 소품 받침: 낮은 나무 상자(윗면 y 895)
    sx0, sy, sx1 = PROP_STAND
    d.rectangle([sx0, sy, sx1, H], fill=(150, 104, 68), outline=(104, 70, 46), width=4)
    d.rectangle([sx0 - 10, sy - 14, sx1 + 10, sy + 6], fill=(132, 90, 58))
    # 오른쪽 아래 침대
    bx0, by0, bx1, by1 = BED
    d.rectangle([bx0, by0 - 160, bx0 + 30, by1], fill=(130, 90, 60))              # 머리판
    d.rectangle([bx0 + 30, by0 + 40, bx1, by0 + 200], fill=(246, 240, 232))       # 이불
    d.rectangle([bx0 + 30, by0 + 200, bx1, by1], fill=(140, 98, 64))
    d.ellipse([bx0 + 50, by0, bx0 + 260, by0 + 100], fill=(250, 248, 240))          # 베개
    # 가운데 벽(판에 가려짐): 액자 둘
    for fx in (900, 1150):
        d.rectangle([fx, 260, fx + 160, 420], fill=(230, 220, 200), outline=(130, 90, 60), width=8)
    # 창빛
    from PIL import ImageChops
    beam = Image.new("RGB", (W, H), (0, 0, 0))
    ImageDraw.Draw(beam).polygon([(x0, y1), (x1, y1), (900, H), (200, H)], fill=(34, 28, 14))
    img = ImageChops.add(img, beam.filter(ImageFilter.GaussianBlur(50)))
    pad = Image.new("RGB", (W, 1097), wall)
    pad.paste(img, (0, 8))
    pad.paste(img.crop((0, H - 9, W, H)), (0, 8 + H))
    out = c.CAND / f"_room_guide_{age}.png"
    pad.resize((1344, 768), Image.LANCZOS).save(out)
    print(out)
    return out


def draw(age, seed):
    guide = make_guide(age)
    mr.NEG_ROOM = NEG_ROOM   # 방에는 사람·상자 위 물건을 더 막는다
    mr.draw(seed, ROOM_BASE.format(desc=AGES[age][0]), guide, None, f"room_{age}_{seed}")


def finish(age, seed):
    img = Image.open(c.CAND / f"room_{age}_{seed}.png").convert("RGB")
    big = img.resize((1920, round(1920 * img.height / img.width)), Image.LANCZOS)
    top = (big.height - 1080) // 2
    out = EXPORT / f"bg_room_{age}.png"
    big.crop((0, top, 1920, top + 1080)).save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "guide":
        make_guide(a[1])
    elif a and a[0] == "draw":
        for s in a[2:] or ["1", "2"]:
            draw(a[1], int(s))
    elif a and a[0] == "finish":
        finish(a[1], a[2])
    else:
        print(__doc__)
