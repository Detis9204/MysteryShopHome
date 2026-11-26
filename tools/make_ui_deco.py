"""UI 테마 2차 장식: 벽지 무늬 타일 2종(ComfyUI)과 놋쇠 장식 2종(코드). docs/06-art.md "UI 테마 2차".

사용법:
  python tools/make_ui_deco.py pattern <paper|dusk> <시드>   무늬 후보 → art-source/ui/deco/src_<종류>_<시드>.png (ComfyUI)
  python tools/make_ui_deco.py build paper=<시드> dusk=<시드>
        → art-source/ui/deco/wall_paper_tile.png, wall_dusk_tile.png (512, 이음매 없음),
          orn_corner.png (56×56), orn_divider.png (128×32), 확인 그림 art-source/preview/ui_deco_sheet.png

벽지: AI가 그린 무늬를 그대로 쓰면 밝기 차가 커서 글자를 가린다. 무늬의 밝기 결만 뽑아 정해진 폭(6%·8%)으로 줄여 바탕색에 얹고,
가운데는 원본, 가장자리는 반 칸 밀린 그림으로 섞어 이음매를 없앤다.
놋쇠 장식: 56px·32px 크기에서 좌우·대각선 대칭이 조금만 흔들려도 티가 나서 코드로 긋는다(진한 선 위에 놋쇠색 선을 한 번 더 그어 테두리 있는 선).
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps, ImageStat

sys.path.insert(0, str(Path(__file__).parent))

ROOT = Path(__file__).resolve().parent.parent
DECO = ROOT / "art-source" / "ui" / "deco"
PREVIEW = ROOT / "art-source" / "preview" / "ui_deco_sheet.png"

PATTERN = {
    "paper": "(seamless wallpaper pattern:1.3), (botanical damask:1.2), leaves and small flowers, symmetrical repeating motif, "
             "flat, (monochrome beige:1.2), low contrast, vintage wallpaper, top view, full frame, no objects",
    "dusk": "(seamless wallpaper pattern:1.3), (many tiny stars:1.3) and (tiny paper lanterns:1.2), small scattered repeating motifs, even spacing, "
            "flat, (monochrome navy blue:1.2), low contrast, vintage wallpaper, top view, full frame, no objects",
}
PATTERN_NEG = ("text, letters, kanji, watermark, person, character, animal, face, frame, border, room, furniture, "
               "3d, photo, glossy, vignette, shadow, lowres, blurry")
# [조정값] 벽지 바탕색, 무늬와 바탕 밝기 차 한도(0.06 = 6%), 종이 결 세기
WALL_BASE = {"paper": (0xEC, 0xE1, 0xCE), "dusk": (0x3A, 0x45, 0x6E)}
WALL_CONTRAST = {"paper": 0.055, "dusk": 0.075}
WALL_GRAIN = {"paper": 0.02, "dusk": 0.012}
TILE = 512
# [조정값] 한 칸(512)에 AI 무늬를 몇 번 되풀이할지. 저녁 무늬는 등불이 커서 2(별·등불이 작아짐)
WALL_REPEAT = {"paper": 1, "dusk": 2}

# [조정값] 놋쇠 장식 색과 선 굵기(그림 크기 기준 px)
BRASS, BRASS_DARK = (0xC2, 0x9A, 0x5C), (0x8E, 0x6B, 0x3A)
LINE, EDGE = 1.6, 0.7       # 놋쇠 선 굵기, 그 바깥 진한 테두리 두께
SS = 8                      # 8배로 그어 줄인다
CORNER, CORNER_REACH = 56, 28
DIVIDER = (128, 32)


# ── 벽지 ──
def gen_pattern(kind, seed):
    from comfy_screen_art import OUTPUT, base_wf, run
    wf = base_wf(f"wall_{kind}", seed, PATTERN[kind], 1024, 1024, PATTERN_NEG)
    DECO.mkdir(parents=True, exist_ok=True)
    out = DECO / f"src_{kind}_{seed}.png"
    Image.open(OUTPUT / run(wf, "17")).convert("RGB").save(out)
    print(out)


def seamless(img):
    """가운데는 원본, 가장자리로 갈수록 반 칸 밀린 그림(이음매가 가운데로 간 그림)을 섞는다."""
    w, h = img.size
    rolled = ImageChops.offset(img, w // 2, h // 2)
    mask = Image.new("L", (w, h))
    mask.putdata([int(255 * min(1.0, min(x, w - 1 - x, y, h - 1 - y) / (w * 0.22)))
                  for y in range(h) for x in range(w)])
    return Image.composite(img, rolled, mask)


def wall(kind, seed):
    src = Image.open(DECO / f"src_{kind}_{seed}.png").convert("L")
    rep = WALL_REPEAT[kind]
    t = TILE // rep
    src = ImageOps.fit(src, (t, t), Image.LANCZOS)
    tile = seamless(src)
    tile = ImageChops.subtract(tile, tile.filter(ImageFilter.GaussianBlur(40 / rep)), 1, 128)   # 큰 얼룩(밝기 쏠림) 빼기
    tile = seamless(tile)
    if rep > 1:   # 무늬가 커서 한 칸에 rep×rep번 되풀이(작은 별·등불로 보이게)
        big = Image.new("L", (TILE, TILE))
        for i in range(rep):
            for j in range(rep):
                big.paste(tile, (i * t, j * t))
        tile = big
    st = ImageStat.Stat(tile)
    lo, hi = sorted(tile.tobytes())[TILE * TILE // 200], sorted(tile.tobytes())[-TILE * TILE // 200]   # 양끝 0.5%는 버림
    amp = WALL_CONTRAST[kind]
    mid = st.mean[0]
    span = max(1, max(hi - mid, mid - lo))
    # 종이 결(재료 질감)도 아주 약하게
    grain = Image.open(ROOT / "art-source" / "ui" / "tex_paper_2.png").convert("L").crop((0, 0, 300, 300)).resize((TILE, TILE), Image.LANCZOS)
    grain = seamless(ImageChops.subtract(grain, grain.filter(ImageFilter.GaussianBlur(10)), 1, 128))
    base = WALL_BASE[kind]
    tp, gp = tile.load(), grain.load()
    out = Image.new("RGB", (TILE, TILE))
    op = out.load()
    for y in range(TILE):
        for x in range(TILE):
            k = 1 + max(-1, min(1, (tp[x, y] - mid) / span)) * amp + (gp[x, y] - 128) / 128 * WALL_GRAIN[kind]
            op[x, y] = tuple(max(0, min(255, round(c * k))) for c in base)
    path = DECO / f"wall_{kind}_tile.png"
    out.save(path)
    print(path)
    return out


# ── 놋쇠 장식 ──
class Brass:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.dark = Image.new("L", (w * SS, h * SS), 0)
        self.light = Image.new("L", (w * SS, h * SS), 0)

    def stroke(self, pts, width=LINE):
        p = [(x * SS, y * SS) for x, y in pts]
        for layer, wd in ((self.dark, width + EDGE * 2), (self.light, width)):
            d = ImageDraw.Draw(layer)
            d.line(p, fill=255, width=round(wd * SS), joint="curve")
            r = wd * SS / 2
            for x, y in (p[0], p[-1]):
                d.ellipse((x - r, y - r, x + r, y + r), fill=255)

    def blob(self, pts):   # 채운 도형(잎·마름모): 놋쇠색 채움 + 진한 테두리
        p = [(x * SS, y * SS) for x, y in pts]
        ImageDraw.Draw(self.dark).polygon(p, fill=255)
        ImageDraw.Draw(self.dark).line(p + [p[0]], fill=255, width=round(EDGE * 2 * SS), joint="curve")
        ImageDraw.Draw(self.light).polygon(p, fill=255)

    def image(self):
        size = (self.w, self.h)
        img = Image.new("RGBA", size, (*BRASS_DARK, 0))
        img.putalpha(self.dark.resize(size, Image.LANCZOS))
        top = Image.new("RGBA", size, (*BRASS, 0))
        top.putalpha(self.light.resize(size, Image.LANCZOS))
        img.alpha_composite(top)
        return img


def spiral(cx, cy, r0, r1, a0, turns, n=40, sign=1):
    return [(cx + (r0 + (r1 - r0) * i / n) * math.cos(math.radians(a0 + sign * 360 * turns * i / n)),
             cy + (r0 + (r1 - r0) * i / n) * math.sin(math.radians(a0 + sign * 360 * turns * i / n))) for i in range(n + 1)]


def leaf(x0, y0, x1, y1, fat=0.35):
    """(x0,y0)에서 (x1,y1)로 뻗은 잎 하나."""
    dx, dy = x1 - x0, y1 - y0
    nx, ny = -dy * fat, dx * fat
    pts = []
    for i in range(13):
        t = i / 12
        s = math.sin(math.pi * t)
        pts.append((x0 + dx * t + nx * s * 0.5, y0 + dy * t + ny * s * 0.5))
    for i in range(12, -1, -1):
        t = i / 12
        s = math.sin(math.pi * t)
        pts.append((x0 + dx * t - nx * s * 0.5, y0 + dy * t - ny * s * 0.5))
    return pts


def mirror_diag(pts):
    return [(y, x) for x, y in pts]


def corner():
    """왼쪽 위 모서리. 대각선(x = y)에 대칭: 한쪽 반을 긋고 뒤집어 한 번 더."""
    b = Brass(CORNER, CORNER)
    o = 3.0                                   # 판 가장자리에서 띄움
    b.stroke([(o, o), (o, 22)])                # 모서리 두 변을 따라 짧게(가운데로 28px 안)
    half = [
        [(o, 22), (o + 1.5, 25.5), (o + 4.5, 26.5)],                               # 변 끝에서 안쪽으로 말림
    ]
    curl = spiral(o + 6.5, 23.5, 3.2, 1.0, 100, 0.8, sign=-1)
    for side in (lambda p: p, mirror_diag):
        b.stroke(side([(o, o), (o, 22)]))
        for seg in half:
            b.stroke(side(seg))
        b.stroke(side(curl), LINE * 0.8)
        b.stroke(side([(o + 2, o + 2), (8.5, 13), (10, 17)]), LINE * 0.8)          # 대각선 줄기에서 갈라지는 덩굴
        b.blob(side(leaf(10, 17, 13, 22.5, 0.5)))
    b.stroke([(o, o), (16, 16)])               # 대각선 줄기
    b.blob(leaf(14, 14, 22.5, 22.5, 0.55))     # 끝 잎(28px 안)
    b.blob([(o - 1.5, o + 1.8), (o + 1.8, o - 1.5), (o + 5, o + 1.8), (o + 1.8, o + 5)])   # 모서리 작은 마름모 못
    img = b.image()
    box = img.getchannel("A").point(lambda v: 255 if v > 24 else 0).getbbox()   # 줄일 때 생긴 아주 옅은 가장자리는 빼고
    assert box[2] <= CORNER_REACH + 1 and box[3] <= CORNER_REACH + 1, f"모서리 장식이 {CORNER_REACH}px를 넘음: {box}"
    return img


def divider():
    w, h = DIVIDER
    cx, cy = w / 2, h / 2
    b = Brass(w, h)
    for s in (-1, 1):
        X = lambda x: cx + s * x
        P = lambda pts: [(X(x), cy + y) for x, y in pts]   # (가운데에서 바깥쪽 거리, 위아래) → 그림 좌표
        b.stroke(P([(8, 0), (w / 2, 0)]), LINE * 0.9)       # 양 끝까지 가는 줄(코드 선과 이어짐)
        # 위로 말리는 덩굴(안쪽) + 아래로 말리는 덩굴(바깥쪽): 좌우 대칭, 고리처럼 닫히지 않게 위아래를 엇갈린다
        up = [(10, 0), (13, -3.5), (17.5, -6.5)] + [(21 + 3.4 * (1 - t) * math.cos(math.radians(200 + 300 * t)),
                                                     -4.5 + 3.4 * (1 - t) * math.sin(math.radians(200 + 300 * t)))
                                                    for t in [i / 20 for i in range(21)]]
        down = [(x + 12, -y) for x, y in up]
        b.stroke(P(up), LINE * 0.75)
        b.stroke(P(down), LINE * 0.75)
        b.blob(P(leaf(38, 0, 47, 0, 0.45)))                 # 바깥쪽 작은 잎
    b.blob([(cx, cy - 9), (cx + 9, cy), (cx, cy + 9), (cx - 9, cy)])                         # 가운데 마름모
    img = b.image()
    inner = Brass(w, h)                                                                       # 마름모 안 작은 점
    inner.blob([(cx, cy - 3), (cx + 3, cy), (cx, cy + 3), (cx - 3, cy)])
    dot = inner.image()
    dot.putalpha(dot.getchannel("A").point(lambda v: v))
    darkdot = Image.new("RGBA", (w, h), (*BRASS_DARK, 0)); darkdot.putalpha(dot.getchannel("A"))
    img.alpha_composite(darkdot)
    return img


def sheet(paper, dusk, orn, div):
    W, H = 1200, 580
    S = Image.new("RGBA", (W, H), (255, 255, 255, 255))
    # 이음매 확인: 2×2로 붙여 줄여 보기
    for i, t in enumerate((paper, dusk)):
        big = Image.new("RGB", (TILE * 2, TILE * 2))
        for dx in (0, TILE):
            for dy in (0, TILE):
                big.paste(t, (dx, dy))
        S.paste(big.resize((280, 280), Image.LANCZOS), (10 + i * 290, 10))
    # 종이 판 위·옻칠 대화창 위에 장식 얹기(4배로 키워 보기)
    for i, (bg, line) in enumerate((((0xF3, 0xE7, 0xD2), (0x8E, 0x6B, 0x3A)), ((0x4A, 0x2E, 0x26), (0xC2, 0x9A, 0x5C)))):
        x0 = 600 + i * 300
        panel = Image.new("RGBA", (280, 280), (*bg, 255))
        d = ImageDraw.Draw(panel)
        d.rectangle((6, 6, 273, 273), outline=line, width=1)
        for flip in range(4):
            c = orn
            if flip & 1:
                c = ImageOps.mirror(c)
            if flip & 2:
                c = ImageOps.flip(c)
            panel.alpha_composite(c, (280 - CORNER if flip & 1 else 0, 280 - CORNER if flip & 2 else 0))
        d.line((20, 140, 76, 140), fill=line, width=1)
        d.line((204, 140, 260, 140), fill=line, width=1)
        panel.alpha_composite(div, (76, 124))
        S.alpha_composite(panel, (x0, 10))
    S.alpha_composite(orn.resize((CORNER * 4, CORNER * 4), Image.NEAREST), (10, 300))
    S.alpha_composite(div.resize((DIVIDER[0] * 4, DIVIDER[1] * 4), Image.NEAREST), (260, 380))
    d = ImageDraw.Draw(S)
    try:
        f = ImageFont.truetype("malgun.ttf", 16)
    except OSError:
        f = ImageFont.load_default()
    d.text((10, 298), "벽지 2×2 이어 붙임(줄임)        종이 판 / 옻칠 대화창 위 장식(실제 크기)", font=f, fill=(90, 70, 60))
    d.text((10, 552), "모서리·구분선 4배 확대", font=f, fill=(90, 70, 60))
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    S.save(PREVIEW)
    print(PREVIEW)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "pattern":
        gen_pattern(a[1], int(a[2]))
    elif a[0] == "build":
        seeds = dict(kv.split("=") for kv in a[1:])
        DECO.mkdir(parents=True, exist_ok=True)
        paper = wall("paper", int(seeds.get("paper", 1)))
        dusk = wall("dusk", int(seeds.get("dusk", 1)))
        orn, div = corner(), divider()
        orn.save(DECO / "orn_corner.png"); print(DECO / "orn_corner.png")
        div.save(DECO / "orn_divider.png"); print(DECO / "orn_divider.png")
        sheet(paper, dusk, orn, div)
