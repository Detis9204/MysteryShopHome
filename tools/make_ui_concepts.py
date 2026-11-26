"""메인 화면 UI 시안 3장(방향 고르기용). docs/06-art.md "UI 레퍼런스: 화산의 딸".

지금 배경·딸 그림(compose_main_preview, UI 없이)은 그대로 두고 UI 층만 위에 그린다. 딸 그림은 고치거나 새로 그리지 않는다.
메뉴 아이콘 자리에 들어갈 '그림 물건'은 ComfyUI로 정면 선반 방식(comfy_screen_art.prop_on_shelf)으로 그리고 잘라 쓴다.
틀·리본·게이지·깃발 버튼은 코드로 긋고, 재료 질감(art-source/ui/tex_*, base_*)과 놋쇠 장식(art-source/ui/deco)을 다시 쓴다.

사용법:
  python tools/make_ui_concepts.py objects [시드]   메뉴 물건 그림 → art-source/concept/ui/obj/<이름>.png
  python tools/make_ui_concepts.py build            → art-source/concept/ui/main_concept_<a|b|c>.png, art-source/preview/ui_concepts_main.png
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps

sys.path.insert(0, str(Path(__file__).parent))

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "art-source" / "concept" / "ui"
OBJ = OUT / "obj"
UIDIR = ROOT / "art-source" / "ui"
PREVIEW = ROOT / "art-source" / "preview" / "ui_concepts_main.png"
W, H = 1920, 1080

OBJECTS = {
    "talk": "cream envelope letter with a red wax seal, standing upright",
    "status": "(round hand mirror:1.3) with a carved wooden handle, standing upright in a small holder",
    "dex": "(old green leather book:1.3) standing upright, front cover visible",
    "market": "small wicker basket with a checkered cloth",
    "archive": "(thick photo album with a brown leather cover:1.3) and a pink ribbon, standing upright",
    "save": "(small brown notebook:1.3) with a red ribbon bookmark hanging out, standing upright",
    "settings": "small brass pocket watch on a little stand",
    "coin": "small cloth coin pouch with gold coins",
    "tea": "warm teacup on a saucer",
    "ledger": "(thick brown ledger book:1.3) standing upright with a feather quill pen tucked in",
    "blossom": "cherry blossom branch in a small glass vase",
}
LABELS = {"talk": "이야기", "status": "상태", "dex": "도감", "market": "시장", "archive": "기록실", "save": "저장", "settings": "설정"}

# [조정값] 시안 색: 진한 장식선(파스텔 안의 갈색), 놋쇠, 종이, 나무, 리본, 주황 진행
INK = (0x8A, 0x6A, 0x4A)
INK_DARK = (0x5A, 0x3E, 0x33)
BRASS = (0xC2, 0x9A, 0x5C)
PAPER = (0xF6, 0xEC, 0xDA)
WOOD = (0xA9, 0x7B, 0x55)
WOOD_DARK = (0x7E, 0x58, 0x3C)
RIBBON = (0xC9, 0x68, 0x4C)
ORANGE = (0xE0, 0xA0, 0x4A)
GAUGE_FILL = {"money": (0xE8, 0xC0, 0x6A), "tired": (0x9C, 0xC4, 0xB4)}


def font(size, bold=False):
    for name in (("malgunbd.ttf",) if bold else ()) + ("malgun.ttf",):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


# ── 물건 그림 ──
def gen_objects(seed, only=None):
    import comfy_screen_art as c
    OBJ.mkdir(parents=True, exist_ok=True)
    for name, what in OBJECTS.items():
        if only and name not in only:
            continue
        c.prop_on_shelf(f"uiobj_{name}_{seed}", seed, what)
        cut_object(c.CAND / f"uiobj_{name}_{seed}.png", OBJ / f"{name}_{seed}.png")


def cut_object(src, out):
    """선반 판 위만 잘라 흰 바탕을 지운다(comfy_screen_art.finish_shelf_prop과 같은 방법, 저장 위치만 시안 폴더)."""
    import comfy_screen_art as c
    from export_character_art import remove_white_background
    img = Image.open(src).convert("RGB").crop((0, 0, 1024, c.SHELF_TOP - 2))
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b = px[x, y]
            if min(r, g, b) > 205 and max(r, g, b) - min(r, g, b) < 45:   # 옅게 물든 바탕 판(연두·하늘)도 바탕으로
                px[x, y] = (255, 255, 255)
    cut = remove_white_background(img)
    cut = cut.crop(cut.getbbox())
    cut.save(out)
    print(out)


def obj(name, size):
    path = OBJ / f"{name}.png"
    if not path.exists():
        path = sorted(OBJ.glob(f"{name}_*.png"))[0]
    img = Image.open(path).convert("RGBA")
    s = size / max(img.size)
    return img.resize((max(1, round(img.width * s)), max(1, round(img.height * s))), Image.LANCZOS)


# ── 공통 그리기 ──
def ss_layer():
    return Image.new("RGBA", (W, H), (0, 0, 0, 0))


def shadow(layer, blur=6, offset=(0, 4), alpha=70):
    a = layer.getchannel("A").point(lambda v: v * alpha // 255)
    sh = Image.new("RGBA", layer.size, (60, 40, 30, 0))
    sh.putalpha(a)
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    out = Image.new("RGBA", layer.size, (0, 0, 0, 0))
    out.alpha_composite(sh, offset)
    out.alpha_composite(layer)
    return out


def textured(fill, box, kind="paper", radius=12, outline=INK, width=3, shape=None):
    """질감 있는 판 하나를 그린 RGBA 조각(그 자리 크기)."""
    x0, y0, x1, y1 = box
    w, h = x1 - x0, y1 - y0
    m = Image.new("L", (w * 4, h * 4), 0)
    d = ImageDraw.Draw(m)
    if shape:
        d.polygon([(x * 4, y * 4) for x, y in shape], fill=255)
    else:
        d.rounded_rectangle((0, 0, w * 4 - 1, h * 4 - 1), radius * 4, fill=255)
    m = m.resize((w, h), Image.LANCZOS)
    base = Image.new("RGB", (w, h), fill)
    tex = UIDIR / ("tex_paper_2.png" if kind == "paper" else "tex_slate_2.png")
    if kind == "wood":
        from make_ui_materials import wood_grain
        g = wood_grain((w, h), 3)
        g = ImageChops.subtract(g, g.filter(ImageFilter.GaussianBlur(12)), 1, 128).point(lambda v: 128 + (v - 128) // 3)
    else:
        t = Image.open(tex).convert("L").crop((0, 0, 300, 300)).resize((max(w, h), max(w, h))).crop((0, 0, w, h))
        g = ImageChops.subtract(t, t.filter(ImageFilter.GaussianBlur(10)), 1, 128).point(lambda v: 128 + (v - 128) // 2)
    base = ImageChops.overlay(base, Image.merge("RGB", (g, g, g)))
    piece = base.convert("RGBA")
    piece.putalpha(m)
    if outline:
        ring = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(width * 2 + 1)))
        o = Image.new("RGBA", (w, h), (*outline, 0))
        o.putalpha(ring)
        piece.alpha_composite(o)
    return piece


def ribbon(canvas, cx, cy, text, w=None, size=26, color=RIBBON):
    """끝이 제비꼬리로 갈라진 리본 제목."""
    f = font(size, True)
    tw = ImageDraw.Draw(canvas).textlength(text, font=f)
    w = w or int(tw + 70)
    h = int(size * 1.7)
    x0, y0 = cx - w / 2, cy - h / 2
    lay = ss_layer()
    d = ImageDraw.Draw(lay)
    tail = 22
    dark = tuple(int(c * 0.8) for c in color)
    for s in (-1, 1):   # 뒤로 접힌 꼬리
        xe = cx + s * (w / 2 + tail)
        xi = cx + s * (w / 2 - 6)
        d.polygon([(xi, y0 + 8), (xe, y0 + 8), (xe - s * 12, y0 + 8 + h / 2), (xe, y0 + h + 8), (xi, y0 + h + 8)], fill=dark, outline=INK_DARK)
    d.rectangle((x0, y0, x0 + w, y0 + h), fill=color, outline=INK_DARK, width=2)
    d.line((x0 + 6, y0 + 5, x0 + w - 6, y0 + 5), fill=(255, 235, 215), width=2)
    d.text((cx, cy + 1), text, font=f, fill=(255, 248, 238), anchor="mm")
    canvas.alpha_composite(shadow(lay, 4, (0, 3), 60))


def corners(canvas, box, scale=1.0):
    orn = Image.open(UIDIR / "deco" / "orn_corner.png").convert("RGBA")
    if scale != 1.0:
        orn = orn.resize((round(56 * scale), round(56 * scale)), Image.LANCZOS)
    x0, y0, x1, y1 = box
    n = orn.width
    canvas.alpha_composite(orn, (x0, y0))
    canvas.alpha_composite(ImageOps.mirror(orn), (x1 - n, y0))
    canvas.alpha_composite(ImageOps.flip(orn), (x0, y1 - n))
    canvas.alpha_composite(ImageOps.flip(ImageOps.mirror(orn)), (x1 - n, y1 - n))


def medallion(canvas, cx, cy, r, name, label=None, dot=False, fill=PAPER, fill_ratio=1.35):
    """그림 물건을 담은 둥근 훈장: 나무 테 + 놋쇠 줄 + 종이 안쪽, 아래에 이름 리본."""
    lay = ss_layer()
    rim = textured(WOOD, (0, 0, 2 * r, 2 * r), "wood", radius=r, outline=INK_DARK, width=3)
    lay.alpha_composite(rim, (cx - r, cy - r))
    inner = textured(fill, (0, 0, 2 * r - 20, 2 * r - 20), "paper", radius=r - 10, outline=BRASS, width=3)
    lay.alpha_composite(inner, (cx - r + 10, cy - r + 10))
    o = obj(name, int(r * fill_ratio))
    lay.alpha_composite(o, (cx - o.width // 2, cy - o.height // 2 - 2))
    canvas.alpha_composite(shadow(lay, 5, (0, 4), 80))
    if dot:   # 새 이야기 알림
        d = ImageDraw.Draw(canvas)
        d.ellipse((cx + r - 22, cy - r - 2, cx + r + 4, cy - r + 24), fill=RIBBON, outline=(255, 248, 238), width=3)
    if label:
        f = font(19, True)
        d = ImageDraw.Draw(canvas)
        tw = d.textlength(label, font=f)
        tag = textured(PAPER, (0, 0, int(tw + 26), 30), "paper", radius=8, outline=INK, width=2)
        canvas.alpha_composite(shadow(tag, 3, (0, 2), 60), (int(cx - tag.width / 2), cy + r - 12))
        d.text((cx, cy + r + 3), label, font=f, fill=INK_DARK, anchor="mm")


def gauge(canvas, x, y, w, icon, text, ratio, color):
    """아이콘 훈장이 왼쪽 끝을 덮는 게이지."""
    h = 34
    bar = textured((0xEF, 0xE3, 0xCC), (0, 0, w, h), "paper", radius=h // 2, outline=INK, width=3)
    lay = ss_layer()
    lay.alpha_composite(bar, (x, y))
    d = ImageDraw.Draw(lay)
    if ratio > 0:
        d.rounded_rectangle((x + 30, y + 6, x + 30 + int((w - 40) * ratio), y + h - 6), (h - 12) // 2, fill=color)
        d.line((x + 36, y + 9, x + 24 + int((w - 40) * ratio), y + 9), fill=(255, 250, 235, 150), width=2)
    canvas.alpha_composite(shadow(lay, 3, (0, 2), 50))
    medallion(canvas, x, y + h // 2, 36, icon, fill_ratio=1.7)
    ImageDraw.Draw(canvas).text((x + w - 18, y + h // 2), text, font=font(20, True), fill=INK_DARK, anchor="rm")


def date_plaque(canvas, x, y):
    """왼쪽 위: 나무 틀 + 종이 속지 + 계절 리본."""
    w, h = 330, 120
    frame = textured(WOOD, (0, 0, w, h), "wood", radius=22, outline=INK_DARK, width=3)
    canvas.alpha_composite(shadow(frame, 6, (0, 5), 80), (x, y))
    inner = textured(PAPER, (0, 0, w - 26, h - 26), "paper", radius=14, outline=BRASS, width=2)
    canvas.alpha_composite(inner, (x + 13, y + 13))
    o = obj("blossom", 84)
    canvas.alpha_composite(o, (x + 28, y + (h - o.height) // 2))
    d = ImageDraw.Draw(canvas)
    d.text((x + 200, y + 44), "1년차 · 봄", font=font(30, True), fill=INK_DARK, anchor="mm")
    d.text((x + 200, y + 84), "9세 유년기 · 1/4턴", font=font(18), fill=INK, anchor="mm")
    corners(canvas, (x + 13, y + 13, x + w - 13, y + h - 13), 0.55)


def paper_note(canvas, x, y, text, angle=-2.0, w=280, h=150):
    """말풍선 = 핀으로 꽂은 종이 쪽지."""
    note = textured(PAPER, (0, 0, w, h), "paper", radius=6, outline=INK, width=2)
    d = ImageDraw.Draw(note)
    for i in range(3):   # 옅은 줄
        d.line((22, 58 + i * 34, w - 22, 58 + i * 34), fill=(0xE2, 0xD3, 0xBA), width=1)
    d.multiline_text((24, 22), text, font=font(24), fill=INK_DARK, spacing=12)
    note = note.rotate(angle, expand=True, resample=Image.BICUBIC)
    canvas.alpha_composite(shadow(note, 6, (3, 6), 80), (x, y))
    dd = ImageDraw.Draw(canvas)
    px, py = x + note.width // 2, y + 8
    dd.ellipse((px - 11, py - 11, px + 11, py + 11), fill=RIBBON, outline=INK_DARK, width=2)
    dd.ellipse((px - 5, py - 7, px + 1, py - 1), fill=(255, 220, 200))


def flag_button(canvas, x, y, w, h, text, sub=None):
    """큰 진행 버튼: 주황 칠 나무 깃발(오른쪽 끝이 화살표)."""
    tip = 46
    shape = [(0, 0), (w - tip, 0), (w, h / 2), (w - tip, h), (0, h), (18, h / 2)]
    board = textured(ORANGE, (0, 0, w, h), "wood", outline=INK_DARK, width=3, shape=shape)
    d = ImageDraw.Draw(board)
    d.line([(14, 8), (w - tip - 4, 8)], fill=(255, 225, 170), width=3)
    canvas.alpha_composite(shadow(board, 6, (0, 6), 90), (x, y))
    dd = ImageDraw.Draw(canvas)
    dd.text((x + (w - tip) / 2 + 12, y + h / 2 - (10 if sub else 0)), text, font=font(34, True), fill=INK_DARK, anchor="mm")
    if sub:
        dd.text((x + (w - tip) / 2 + 12, y + h / 2 + 26), sub, font=font(17), fill=(0x6E, 0x4E, 0x32), anchor="mm")
    o = obj("ledger", 92)
    canvas.alpha_composite(shadow(o, 4, (0, 3), 70), (x - 40, y + h - o.height + 8))


def hang_tag(canvas, x, y, text, string_len=40):
    """물건에 매단 작은 이름표(가격표 모양, 끈으로 매달림)."""
    f = font(20, True)
    tw = int(ImageDraw.Draw(canvas).textlength(text, font=f))
    w, h = tw + 44, 36
    shape = [(14, 0), (w, 0), (w, h), (14, h), (0, h / 2)]
    tag = textured(PAPER, (0, 0, w, h), "paper", outline=INK, width=2, shape=shape)
    td = ImageDraw.Draw(tag)
    td.ellipse((8, h / 2 - 4, 16, h / 2 + 4), outline=INK, width=2)
    td.text((w / 2 + 8, h / 2), text, font=f, fill=INK_DARK, anchor="mm")
    d = ImageDraw.Draw(canvas)
    d.line((x, y, x + 12, y + string_len), fill=INK, width=2)
    canvas.alpha_composite(shadow(tag.rotate(-6, expand=True, resample=Image.BICUBIC), 3, (0, 3), 70), (x, y + string_len - 6))


def sign_board(canvas):
    """간판: 나무 판 + 놋쇠 모서리 + 리본 별."""
    x, y, w, h = 1363, 505, 394, 72
    board = textured(WOOD_DARK, (0, 0, w, h), "wood", radius=10, outline=INK_DARK, width=3)
    canvas.alpha_composite(shadow(board, 5, (0, 4), 80), (x, y))
    corners(canvas, (x + 4, y + 4, x + w - 4, y + h - 4), 0.5)
    ImageDraw.Draw(canvas).text((x + w / 2, y + h / 2), "해거름 상회  ★☆☆☆☆", font=font(28, True), fill=(0xF6, 0xE6, 0xC8), anchor="mm")


# ── 시안 ──
def base():
    from compose_main_preview import compose
    img, _ = compose("spring", show_ui=False)
    return img


def top_bar(c):
    date_plaque(c, 24, 18)
    gauge(c, 1450, 34, 200, "coin", "100", 0.35, GAUGE_FILL["money"])
    gauge(c, 1700, 34, 196, "tea", "피로 12", 0.12, GAUGE_FILL["tired"])


def concept_a():
    c = base()
    sign_board(c)
    top_bar(c)
    names = list(LABELS)
    for i, n in enumerate(names):
        medallion(c, 86 + i * 112, 968, 48, n, LABELS[n], dot=(n == "talk"))
    paper_note(c, 1050, 318, "엄마, 오늘은\n가게 정리\n도와줄까?")
    flag_button(c, 1530, 930, 360, 104, "봄 스케줄 짜기", "이번 계절 일정 정하기")
    return c


def concept_b():
    c = base()
    sign_board(c)
    top_bar(c)
    # 가게 안 물건이 메뉴: 이름표를 매단다(자리는 지금 배경 기준)
    hang_tag(c, 1500, 600, "스케줄 · 장부")       # 탁자 위 초록 책
    hang_tag(c, 1730, 640, "시장 · 진열장")       # 탁자 위 상자
    hang_tag(c, 1400, 680, "이야기 · 종")         # 탁자 위 놋쇠 종
    hang_tag(c, 600, 300, "상태 · 키 재기")        # 기둥
    hang_tag(c, 330, 425, "도감 · 손님 선물")      # 가운데 선반
    hang_tag(c, 1560, 120, "기록실 · 창")          # 창(계절 앨범)
    medallion(c, 1700, 990, 40, "save", "저장")
    medallion(c, 1830, 990, 40, "settings", "설정")
    paper_note(c, 1050, 318, "엄마, 오늘은\n가게 정리\n도와줄까?")
    ImageDraw.Draw(c).text((40, 1040), "물건을 누르면 그 메뉴가 열림(이름표는 마우스를 올리면 진해짐)", font=font(18), fill=INK)
    return c


def concept_c():
    c = base()
    # 아래 전체를 나무 틀 + 종이 속지 메뉴판으로, 위에는 리본 제목
    lay = textured(WOOD, (0, 0, 770, 150), "wood", radius=26, outline=INK_DARK, width=3)
    c.alpha_composite(shadow(lay, 8, (0, 6), 90), (20, 915))
    paper = textured(PAPER, (0, 0, 736, 116), "paper", radius=16, outline=BRASS, width=2)
    c.alpha_composite(paper, (37, 932))
    corners(c, (37, 932, 773, 1048), 0.6)
    ribbon(c, 405, 918, "가게 일 · 집안일", size=22)
    for i, n in enumerate(LABELS):
        medallion(c, 92 + i * 104, 985, 42, n, None, dot=(n == "talk"))
        ImageDraw.Draw(c).text((92 + i * 104, 1040), LABELS[n], font=font(18, True), fill=INK_DARK, anchor="mm")
    sign_board(c)
    # 위: 액자형 날짜 + 리본, 오른쪽 위 게이지 두 개를 한 틀에
    date_plaque(c, 24, 18)
    frame = textured(WOOD, (0, 0, 470, 96), "wood", radius=20, outline=INK_DARK, width=3)
    c.alpha_composite(shadow(frame, 6, (0, 5), 80), (1428, 16))
    inner = textured(PAPER, (0, 0, 446, 72), "paper", radius=12, outline=BRASS, width=2)
    c.alpha_composite(inner, (1440, 28))
    gauge(c, 1490, 47, 170, "coin", "100", 0.35, GAUGE_FILL["money"])
    gauge(c, 1708, 47, 170, "tea", "피로", 0.12, GAUGE_FILL["tired"])
    paper_note(c, 1050, 318, "엄마, 오늘은\n가게 정리\n도와줄까?", angle=1.5)
    flag_button(c, 1530, 930, 360, 104, "봄 스케줄 짜기", "이번 계절 일정 정하기")
    return c


def build():
    OUT.mkdir(parents=True, exist_ok=True)
    shots = {}
    for key, fn in (("a", concept_a), ("b", concept_b), ("c", concept_c)):
        img = fn()
        path = OUT / f"main_concept_{key}.png"
        img.convert("RGB").save(path)
        shots[key] = img
        print(path)
    sheet = Image.new("RGB", (1920, 1080 // 2 * 2 + 40), (0xEF, 0xE8, 0xDC))
    pos = {"a": (0, 40), "b": (960, 40), "c": (480, 624)}
    d = ImageDraw.Draw(sheet)
    titles = {"a": "A. 아이콘 줄 → 그림 훈장", "b": "B. 가게 물건이 메뉴(이름표)", "c": "C. 나무 틀 메뉴판 + 리본"}
    sheet = Image.new("RGB", (1920, 1174), (0xEF, 0xE8, 0xDC))
    d = ImageDraw.Draw(sheet)
    for k, (x, y) in pos.items():
        sheet.paste(shots[k].convert("RGB").resize((960, 540), Image.LANCZOS), (x, y))
        d.text((x + 10, y - 34), titles[k], font=font(24, True), fill=INK_DARK)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(PREVIEW)
    print(PREVIEW)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "objects":
        gen_objects(int(a[1]) if len(a) > 1 else 1, a[2].split(",") if len(a) > 2 else None)
    elif a[0] == "build":
        build()
