"""UI 테마 2차(docs/06-art.md ‘UI 테마 2차’): 판·대화창·이름표·말풍선·알림·구분선 장식·화면 바탕 그림.

코드로 모양(테두리·이중 줄·놋쇠 모서리 장식)을 긋고, 결은 이미지 세션이 ComfyUI로 만든 재료 질감
(art-source/ui/tex_*.png, make_ui_materials.detail)을 아주 약하게 얹는다. 모두 2배 크기이고 게임에서 절반으로 보인다.
손그림·AI 그림으로 같은 이름을 덮어쓰면 게임이 그 그림을 쓴다.

사용법: python tools/make_ui_panels.py
결과: Assets/Art/UI/ui_panel_*.png, ui_tag_name.png, ui_speech.png, ui_toast.png, ui_ornament.png, ui_bg_paper_tile.png, ui_bg_dusk_tile.png
art-source/ui/deco/(orn_corner·orn_divider·wall_paper_tile·wall_dusk_tile)가 있으면 코드 도형 대신 그 그림을 쓴다.
     확인 그림 art-source/preview/ui_panels_sheet.png
"""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).parent))
import make_ui_materials as M  # noqa: E402  (질감 잔결 detail, 가장자리 띠 edge_band)
from make_ui_buttons import nine_slice  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets" / "Art" / "UI"
PREVIEW = ROOT / "art-source" / "preview" / "ui_panels_sheet.png"
DECO = ROOT / "art-source" / "ui" / "deco"   # 이미지 세션(ComfyUI) 장식 그림. 있으면 코드 도형 대신 쓴다


def deco(name):
    path = DECO / f"{name}.png"
    return Image.open(path).convert("RGBA") if path.exists() else None


def paste_corners(img, corner, inset):
    """왼쪽 위 모서리 장식 하나를 뒤집어 네 모서리에 얹는다."""
    w, h = img.size
    cw, ch = corner.size
    img.alpha_composite(corner, (inset, inset))
    img.alpha_composite(corner.transpose(Image.FLIP_LEFT_RIGHT), (w - inset - cw, inset))
    img.alpha_composite(corner.transpose(Image.FLIP_TOP_BOTTOM), (inset, h - inset - ch))
    img.alpha_composite(corner.transpose(Image.ROTATE_180), (w - inset - cw, h - inset - ch))
    return img
SS = 4

# [조정값] 색(Game.uss 색 이름표와 맞춤), 결 세기, 장식
PAPER, PAPER_LINE, PAPER_RULE = (0xFB, 0xF6, 0xEC), (0xD2, 0xBC, 0x98), (0xE4, 0xD3, 0xB5)
BRASS, BRASS_DARK = (0xC2, 0x9A, 0x5C), (0x8E, 0x6B, 0x3A)
LACQUER, LACQUER_LINE = (0x23, 0x27, 0x29), (0xC9, 0xA4, 0x6A)
SLATE = (0x3D, 0x44, 0x46)
TAG = (0xE6, 0xAE, 0x5A)
TOAST = (0x4A, 0x3B, 0x32)
WALL, WALL_MOTIF = (0xEC, 0xE1, 0xCE), (0xD9, 0xC8, 0xAA)
DUSK, DUSK_MOTIF = (0x3A, 0x45, 0x6E), (0x46, 0x52, 0x7D)   # 이벤트 대화·타이틀의 저녁 바탕
GRAIN = {"paper": 0.05, "slate": 0.035, "wood": 0.02}   # 슬레이트·나무 결이 9분할로 늘면 줄무늬처럼 보여 약하게


def grain(img, material, strength, seed=2):
    """재료 질감의 잔결을 밝기 ±strength로 얹는다(투명도는 그대로)."""
    d = M.detail(material, seed, img.size)            # 128 = 차이 없음
    r, g, b, a = img.split()
    def apply(ch):
        return Image.eval(ImageChops.add(ch, d.point(lambda v: int((v - 128) * strength * 4)), 1, 0), lambda v: v)
    lighter = ImageChops.add(Image.merge("RGB", (r, g, b)), Image.merge("RGB", [d.point(lambda v: max(0, int((v - 128) * strength * 4)))] * 3))
    darker = ImageChops.subtract(lighter, Image.merge("RGB", [d.point(lambda v: max(0, int((128 - v) * strength * 4)))] * 3))
    out = darker.convert("RGBA")
    out.putalpha(a)
    return out


def rounded(size, radius, fill, inset=0):
    w, h = size
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    ImageDraw.Draw(img).rounded_rectangle((inset * SS, inset * SS, (w - inset) * SS - 1, (h - inset) * SS - 1), radius * SS, fill=(*fill, 255))
    return img


def line_rect(draw, size, inset, radius, color, width):
    w, h = size
    draw.rounded_rectangle((inset * SS, inset * SS, (w - inset) * SS, (h - inset) * SS), max(1, radius) * SS, outline=color, width=int(width * SS))


def corner_ornaments(draw, size, inset, color, dark):
    """네 모서리 안쪽에 작은 놋쇠 장식: 마름모 하나 + 양쪽으로 뻗는 짧은 선(9분할 여백 56px 안)."""
    w, h = size
    for cx, cy, sx, sy in ((inset, inset, 1, 1), (w - inset, inset, -1, 1), (inset, h - inset, 1, -1), (w - inset, h - inset, -1, -1)):
        r = 8
        pts = [(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)]
        draw.polygon([(x * SS, y * SS) for x, y in pts], fill=(*color, 255), outline=(*dark, 255))
        draw.line(((cx + sx * 11) * SS, cy * SS, (cx + sx * 30) * SS, cy * SS), fill=(*color, 230), width=3 * SS)
        draw.line((cx * SS, (cy + sy * 11) * SS, cx * SS, (cy + sy * 30) * SS), fill=(*color, 230), width=3 * SS)
        draw.ellipse(((cx + sx * 35 - 3) * SS, (cy - 3) * SS, (cx + sx * 35 + 3) * SS, (cy + 3) * SS), fill=(*color, 220))
        draw.ellipse(((cx - 3) * SS, (cy + sy * 35 - 3) * SS, (cx + 3) * SS, (cy + sy * 35 + 3) * SS), fill=(*color, 220))


def soften(img, size):
    return img.resize(size, Image.LANCZOS)


def light_and_shadow(img, top=0.07, bottom=0.10):
    """위 가장자리 옅은 빛, 아래 옅은 그림자(모양 안쪽)."""
    a = img.getchannel("A")
    w, h = img.size
    mask_top = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask_top).rectangle((0, 0, w, int(h * 0.06)), fill=255)
    mask_bot = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask_bot).rectangle((0, int(h * 0.94), w, h), fill=255)
    rgb = img.convert("RGB")
    rgb = M.shade(rgb, ImageChops.multiply(mask_top, a).filter(ImageFilter.GaussianBlur(3)), top)
    rgb = M.shade(rgb, ImageChops.multiply(mask_bot, a).filter(ImageFilter.GaussianBlur(3)), -bottom)
    out = rgb.convert("RGBA")
    out.putalpha(a)
    return out


def panel_paper():
    size = (192, 192)
    img = rounded(size, 18, PAPER)
    d = ImageDraw.Draw(img)
    line_rect(d, size, 1, 18, (*PAPER_LINE, 255), 2)            # 바깥 테두리
    line_rect(d, size, 12, 10, (*PAPER_RULE, 255), 1.5)        # 장부 이중 줄
    line_rect(d, size, 16, 8, (*PAPER_RULE, 200), 1)
    corner = deco("orn_corner")
    if corner is None:
        corner_ornaments(d, size, 12, BRASS, BRASS_DARK)
    out = light_and_shadow(grain(soften(img, size), "paper", GRAIN["paper"]), 0.05, 0.06)
    return paste_corners(out, corner, 4) if corner is not None else out


def panel_dialog():
    size = (192, 192)
    img = rounded(size, 20, LACQUER)
    d = ImageDraw.Draw(img)
    line_rect(d, size, 1, 20, (0x10, 0x12, 0x13, 255), 2)
    line_rect(d, size, 10, 12, (*LACQUER_LINE, 200), 2)
    corner = deco("orn_corner")
    if corner is None:
        corner_ornaments(d, size, 10, LACQUER_LINE, BRASS_DARK)
    out = light_and_shadow(grain(soften(img, size), "slate", GRAIN["slate"]), 0.04, 0.10)
    return paste_corners(out, corner, 4) if corner is not None else out


def panel_dark():
    size = (192, 192)
    img = rounded(size, 20, SLATE)
    d = ImageDraw.Draw(img)
    line_rect(d, size, 1, 20, (0x2C, 0x32, 0x34, 255), 2)
    line_rect(d, size, 10, 12, (255, 255, 255, 34), 2)
    return light_and_shadow(grain(soften(img, size), "slate", GRAIN["slate"]))


def tag_name():
    """가게 가격표: 왼쪽 끝을 비스듬히 자르고 끈 구멍을 뚫는다."""
    w, h = 176, 72
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cut = 20
    pts = [(cut, 2), (w - 10, 2), (w - 2, 10), (w - 2, h - 10), (w - 10, h - 2), (cut, h - 2), (2, h / 2)]
    d.polygon([(x * SS, y * SS) for x, y in pts], fill=(*TAG, 255), outline=(0xA8, 0x74, 0x2E, 255))
    d.line([(x * SS, y * SS) for x, y in pts + [pts[0]]], fill=(0xA8, 0x74, 0x2E, 255), width=2 * SS, joint="curve")
    hole = (22, h / 2)
    d.ellipse(((hole[0] - 6) * SS, (hole[1] - 6) * SS, (hole[0] + 6) * SS, (hole[1] + 6) * SS), fill=(0, 0, 0, 0), outline=(0xA8, 0x74, 0x2E, 255), width=2 * SS)
    img = soften(img, (w, h))
    return light_and_shadow(grain(img, "paper", 0.05), 0.08, 0.10)


def speech():
    size = (192, 192)
    img = rounded(size, 22, (0xFF, 0xFA, 0xF1))
    d = ImageDraw.Draw(img)
    line_rect(d, size, 1, 22, (0xE0, 0xCF, 0xB2, 255), 2)
    line_rect(d, size, 9, 14, (0xF0, 0xE4, 0xD0, 255), 1.5)
    return light_and_shadow(grain(soften(img, size), "paper", 0.04), 0.03, 0.05)


def toast():
    size = (192, 192)
    img = rounded(size, 18, TOAST)
    d = ImageDraw.Draw(img)
    line_rect(d, size, 8, 12, (0xF6, 0xE6, 0xC8, 60), 2)
    out = light_and_shadow(grain(soften(img, size), "wood", GRAIN["wood"]))
    out.putalpha(out.getchannel("A").point(lambda v: int(v * 0.94)))
    return out


def ornament():
    if deco("orn_divider") is not None:
        return deco("orn_divider")
    w, h = 64, 32
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = w / 2, h / 2
    d.polygon([(cx * SS, (cy - 9) * SS), ((cx + 9) * SS, cy * SS), (cx * SS, (cy + 9) * SS), ((cx - 9) * SS, cy * SS)], fill=(*BRASS, 255), outline=(*BRASS_DARK, 255))
    d.polygon([(cx * SS, (cy - 4) * SS), ((cx + 4) * SS, cy * SS), (cx * SS, (cy + 4) * SS), ((cx - 4) * SS, cy * SS)], fill=(0xF3, 0xDF, 0xB2, 255))
    for dx in (-18, 18):
        d.ellipse(((cx + dx - 3) * SS, (cy - 3) * SS, (cx + dx + 3) * SS, (cy + 3) * SS), fill=(*BRASS, 255))
    return soften(img, (w, h))


def bg_tile(color=WALL, motif=WALL_MOTIF, deco_name="wall_paper_tile"):
    """화면 바탕 벽지: 아주 옅은 마름모 격자 + 종이 결. 거울로 붙여 이음매가 없다."""
    if deco(deco_name) is not None:
        return deco(deco_name).resize((512, 512), Image.LANCZOS)
    half = 256
    base = Image.new("RGBA", (half, half), (*color, 255))
    d = ImageDraw.Draw(base)
    step = 64
    for y in range(0, half + step, step):
        for x in range(0, half + step, step):
            for ox, oy in ((0, 0), (step / 2, step / 2)):
                cx, cy = x + ox, y + oy
                d.polygon([(cx, cy - 5), (cx + 5, cy), (cx, cy + 5), (cx - 5, cy)], fill=(*motif, 255))
    base = grain(base, "paper", 0.035)
    tile = Image.new("RGBA", (half * 2, half * 2))
    tile.paste(base, (0, 0))
    tile.paste(base.transpose(Image.FLIP_LEFT_RIGHT), (half, 0))
    tile.paste(base.transpose(Image.FLIP_TOP_BOTTOM), (0, half))
    tile.paste(base.transpose(Image.ROTATE_180), (half, half))
    return tile


def sheet(images):
    """확인용: 게임 크기(절반)로 9분할해 늘린 모습."""
    W, H = 1400, 760
    out = Image.new("RGBA", (W, H))
    tile = images["ui_bg_paper_tile"].resize((256, 256), Image.LANCZOS)
    for y in range(0, H, 256):
        for x in range(0, W, 256):
            out.paste(tile, (x, y))
    try:
        font = ImageFont.truetype(str(ROOT / "Assets" / "Fonts" / "NanumSquareRoundR.ttf"), 26)
        bold = ImageFont.truetype(str(ROOT / "Assets" / "Fonts" / "NanumSquareRoundB.ttf"), 30)
    except OSError:
        font = bold = ImageFont.load_default()
    d = ImageDraw.Draw(out)

    def place(name, x, y, w, h, border=56):
        img = nine_slice(images[name], w * 2, h * 2, border).resize((w, h), Image.LANCZOS)
        out.alpha_composite(img, (x, y))

    place("ui_panel_paper", 30, 30, 520, 330)
    d.text((70, 70), "가까워진 엔딩", font=bold, fill=(0x3B, 0x30, 0x2A))
    orn = images["ui_ornament"].resize((32, 16), Image.LANCZOS)
    d.line((70, 122, 270, 122), fill=(0xD2, 0xBC, 0x98), width=2); d.line((302, 122, 500, 122), fill=(0xD2, 0xBC, 0x98), width=2)
    out.alpha_composite(orn, (270, 114))
    d.text((70, 150), "청년기부터 보여요. 지금은 하루가\n무엇을 좋아하는지 지켜봐 주세요.", font=font, fill=(0x6B, 0x5D, 0x53), spacing=10)
    place("ui_speech", 600, 40, 300, 110)
    d.text((630, 72), "엄마, 오늘은\n가게 정리 도와줄까?", font=font, fill=(0x3B, 0x30, 0x2A), spacing=6)
    place("ui_toast", 600, 190, 420, 64)
    d.text((625, 207), "공부 잘 해냈어요! 지성 +9", font=font, fill=(0xFF, 0xFA, 0xF1))
    place("ui_panel_dark", 950, 30, 420, 300)
    d.text((980, 60), "빈칸이 없어요", font=font, fill=(0xFF, 0xFA, 0xF1))
    place("ui_panel_dialog", 30, 420, 1340, 300)
    tag = nine_slice(images["ui_tag_name"], 180, 72, 28).resize((90, 36), Image.LANCZOS)
    out.alpha_composite(tag, (70, 455))
    d.text((96, 459), "하루", font=bold, fill=(0x3B, 0x30, 0x2A))
    d.text((70, 520), "엄마, 여기 손님들 좀 이상해. 근데 재밌어.", font=ImageFont.truetype(str(ROOT / "Assets" / "Fonts" / "NanumSquareRoundR.ttf"), 34) if font is not None else font, fill=(0xFF, 0xFA, 0xF1))
    return out


def main():
    makers = {
        "ui_panel_paper": panel_paper, "ui_panel_dialog": panel_dialog, "ui_panel_dark": panel_dark,
        "ui_tag_name": tag_name, "ui_speech": speech, "ui_toast": toast, "ui_ornament": ornament, "ui_bg_paper_tile": bg_tile,
        "ui_bg_dusk_tile": lambda: bg_tile(DUSK, DUSK_MOTIF, "wall_dusk_tile"),
    }
    images = {name: fn() for name, fn in makers.items()}
    for name, img in images.items():
        img.save(OUT / f"{name}.png")
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    sheet(images).save(PREVIEW)
    print(f"{len(images)}장 → {OUT.relative_to(ROOT)}, 확인 그림 {PREVIEW.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
