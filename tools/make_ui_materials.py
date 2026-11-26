"""UI 버튼 바탕 재료 3가지(슬레이트·종이·나무 간판)의 기본 상태 그림. docs/06-art.md "UI 스타일표".

방법: ComfyUI로 재료 겉면 질감만 넓게 그리고(texture), 그 질감의 잔결만 뽑아 아주 약하게(5~10%) 정해진 색 위에 얹은 뒤,
코드로 버튼 모양을 오려 위 가장자리 옅은 빛·아래 옅은 그림자(모양 안쪽)를 넣는다.
AI가 버튼 모양까지 그리면 크기·둥글기·9분할 여백을 맞출 수 없고, 가운데에 얼룩이 생겨 9분할로 늘릴 때 티가 난다.

사용법:
  python tools/make_ui_materials.py texture <재료> <시드>   질감 후보 → art-source/ui/tex_<재료>_<시드>.png (재료: slate, paper, wood)
  python tools/make_ui_materials.py build [slate=시드 paper=시드 wood=시드]
        → art-source/ui/base_slate_square.png, base_slate_pill.png, base_paper_square.png, base_wood_sign.png
          art-source/preview/ui_base_materials.png (넷을 나란히, 밝은 바탕·어두운 바탕 두 줄)
"""
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

sys.path.insert(0, str(Path(__file__).parent))
from comfy_screen_art import NEG, OUTPUT, base_wf, run  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
UI = ROOT / "art-source" / "ui"
PREVIEW = ROOT / "art-source" / "preview"

# 문서 프롬프트 초안의 재료별 문구. 버튼 모양이 아니라 겉면만 화면 가득 그리게 바꿨다
TEXTURE = {
    "slate": "(full frame flat texture:1.3), dark slate chalkboard surface, blue grey, faint chalk dust, subtle, even, no objects",
    "paper": "(full frame flat texture:1.3), cream watercolor paper surface, faint paper grain, subtle fibers, even, no objects",
    "wood": "(full frame flat texture:1.3), painted wooden plank surface, warm orange paint, (horizontal wood grain:1.2), subtle, even, no objects",
}
TEX_NEG = (NEG + ", text, letters, numbers, icon, symbol, logo, frame, border, ornament, busy pattern, 3d render, glossy, plastic, "
           "metal, bevel, photo, shadow, objects, stains, spots")

# [조정값] 재료별 바탕색, 질감 세기(잔결 밝기 폭, 0.06 = ±6%), 잔결로 볼 흐림 반지름(px)
BASE = {"slate": (0x3D, 0x44, 0x46), "paper": (0xF3, 0xE7, 0xD2), "wood": (0xE0, 0xA0, 0x4A)}
TEX_STRENGTH = {"slate": 0.12, "paper": 0.08, "wood": 0.022}   # 나무는 결이 또렷해 0.08이면 장판처럼 보였다
TEX_HIGHPASS = 12
# [조정값] 위 가장자리 빛(두께 px, 밝기 +), 아래 그림자(두께 px, 밝기 −). 모두 모양 안쪽에만
TOP_LIGHT_PX, TOP_LIGHT = 5, 0.10
BOTTOM_SHADOW_PX, BOTTOM_SHADOW = 4, 0.22
# [조정값] 종이 테두리(진한 갈색, 두께 px, 불투명도), 종이 가장자리 고르지 않음(px)
PAPER_LINE, PAPER_LINE_PX, PAPER_LINE_ALPHA = (0x5A, 0x3E, 0x33), 2, 0.45
PAPER_EDGE_WOBBLE = 1.5
PAPER_INSET = 3
PAPER_WOBBLE_AMOUNT = 0.25   # [조정값] 0.6은 과자처럼 울퉁불퉁했다
# [조정값] 나무 간판 가장자리 닳음: 폭(px), 드러나는 나무색, 세기
WOOD_WEAR_PX, WOOD_BARE, WOOD_WEAR = 9, (0xC9, 0x9A, 0x66), 0.55
# [조정값] 슬레이트 테두리(바탕보다 한 단계 진한 같은 색)
SLATE_LINE, SLATE_LINE_PX = (0x2C, 0x32, 0x34), 2

# 파일 이름: (재료, 크기, 둥글기). 둥글기 = 반지름(px, 2배 크기 기준). 9분할 여백 56px 안에 들어가야 한다
SHAPES = {
    "base_slate_square": ("slate", (192, 192), 44),
    "base_slate_pill": ("slate", (224, 112), 56),
    "base_paper_square": ("paper", (192, 192), 28),
    "base_wood_sign": ("wood", (192, 192), 48),
}
SLICE = 56
SS = 4   # 가장자리를 매끄럽게 하려고 4배로 그린 뒤 줄인다


def gen_texture(material, seed):
    wf = base_wf(f"uitex_{material}", seed, TEXTURE[material], 1024, 1024, TEX_NEG)
    UI.mkdir(parents=True, exist_ok=True)
    out = UI / f"tex_{material}_{seed}.png"
    Image.open(OUTPUT / run(wf, "17")).convert("RGB").save(out)
    print(out)


# 질감만 그려 달라고 해도 AI가 물건(칠판 조각·케이크·나무 받침)을 그렸다(2026-11-14). 그림 안 평평한 겉면만 잘라 쓴다.
# [조정값] (시드, 자를 자리 1024 기준). 나무는 코드로 만든 가로 나뭇결(wood_grain)
TEX_CROP = {"slate": (2, (70, 80, 250, 260)), "paper": (2, (0, 0, 300, 300))}


def wood_grain(size, seed):
    """가로로 길게 늘인 잡음 = 가로 나뭇결."""
    rnd = random.Random(seed)
    w, h = size
    n = Image.new("L", (3, h // 3))
    n.putdata([rnd.randint(0, 255) for _ in range(n.width * n.height)])
    n = n.resize((w, h), Image.BICUBIC)
    fine = Image.new("L", (w // 2, h))
    fine.putdata([rnd.randint(96, 160) for _ in range(fine.width * fine.height)])
    return ImageChops.overlay(n, fine.resize((w, h), Image.BICUBIC)).filter(ImageFilter.GaussianBlur(0.6))


def detail(material, seed, size):
    """질감 그림의 잔결(큰 얼룩을 뺀 고운 결)만 −1~1 범위 밝기 차로. 가운데가 고르게 이어지게 큰 무늬는 버린다."""
    if material == "wood":
        tex = wood_grain(size, seed)
    else:
        sd, box = TEX_CROP[material]
        tex = Image.open(UI / f"tex_{material}_{sd}.png").convert("L").crop(box)
        tex = ImageOps.fit(tex, (max(size), max(size)), Image.LANCZOS).crop((0, 0, *size))
    low = tex.filter(ImageFilter.GaussianBlur(TEX_HIGHPASS))
    diff = ImageChops.subtract(tex, low, 1, 128)   # 128 = 차이 없음
    return diff


def rounded_mask(size, radius, wobble=0.0, seed=0):
    w, h = size
    m = Image.new("L", (w * SS, h * SS), 0)
    i = int(PAPER_INSET * SS) if wobble else 0   # [조정값] 종이만 그림 끝에서 PAPER_INSET px 안쪽
    ImageDraw.Draw(m).rounded_rectangle((i, i, w * SS - 1 - i, h * SS - 1 - i), radius * SS, fill=255)
    if wobble:   # 가장자리만 살짝 고르지 않게: 경계를 낮은 주파수 잡음으로 넓히고 줄인다
        rnd = random.Random(seed)
        noise = Image.new("L", (w // 6 + 2, h // 6 + 2))
        noise.putdata([rnd.randint(0, 255) for _ in range(noise.width * noise.height)])
        noise = ImageOps.autocontrast(noise.resize(m.size, Image.BICUBIC).filter(ImageFilter.GaussianBlur(6 * SS)))
        noise = noise.point(lambda v: 128 + int((v - 128) * PAPER_WOBBLE_AMOUNT))
        soft = m.filter(ImageFilter.GaussianBlur(wobble * 2 * SS))
        m = ImageChops.add(soft, noise, 1, -128).point(lambda v: 255 if v > 127 else 0)
    return m.resize(size, Image.LANCZOS)


def shift(mask, dy):
    out = Image.new("L", mask.size, 0)
    out.paste(mask, (0, dy))
    return out


def edge_band(mask, px):
    """모양 가장자리에서 안쪽으로 px 폭의 띠(0~255)."""
    # 그림 밖을 투명으로 한 칸 두르고 계산한다(안 그러면 그림 끝에 닿은 곧은 변에는 띠가 안 생겼다)
    pad = px + 2
    big = Image.new("L", (mask.width + pad * 2, mask.height + pad * 2), 0)
    big.paste(mask, (pad, pad))
    inner = big.filter(ImageFilter.MinFilter(px * 2 + 1))
    band = ImageChops.subtract(big, inner).filter(ImageFilter.GaussianBlur(px / 3))
    return band.crop((pad, pad, pad + mask.width, pad + mask.height))


def shade(img, amount_mask, factor):
    """amount_mask(0~255) 만큼 밝기에 factor(+면 밝게, −면 어둡게)."""
    target = Image.new("RGB", img.size, (255, 255, 255) if factor > 0 else (0, 0, 0))
    a = amount_mask.point(lambda v: int(v * abs(factor)))
    return Image.composite(target, img, a)


def build_one(name, seeds):
    material, size, radius = SHAPES[name]
    w, h = size
    base = Image.new("RGB", size, BASE[material])
    # 질감: 잔결 차이를 세기만큼 밝게·어둡게
    d = detail(material, seeds[material], size)
    k = TEX_STRENGTH[material]
    lut = [max(0, min(255, 128 + int((v - 128) * k * 4))) for v in range(256)]   # 잔결 폭을 세기로 줄인다
    d = d.point(lut)
    img = ImageChops.overlay(base, Image.merge("RGB", (d, d, d)))
    mask = rounded_mask(size, radius, PAPER_EDGE_WOBBLE if material == "paper" else 0, seeds[material])
    if material == "wood":   # 가장자리 칠이 닳아 나무색이 조금 드러난다(잔결로 들쭉날쭉하게)
        band = edge_band(mask, WOOD_WEAR_PX)
        grit = detail("wood", seeds["wood"], size).point(lambda v: 255 if v > 132 else 90)
        wear = ImageChops.multiply(band, grit).point(lambda v: int(v * WOOD_WEAR))
        img = Image.composite(Image.new("RGB", size, WOOD_BARE), img, wear)
    # 빛은 위에서: 위 가장자리 옅은 빛, 아래 옅은 그림자(모두 모양 안쪽)
    top = ImageChops.subtract(mask, shift(mask, TOP_LIGHT_PX)).filter(ImageFilter.GaussianBlur(TOP_LIGHT_PX / 2))
    bottom = ImageChops.subtract(mask, shift(mask, -BOTTOM_SHADOW_PX)).filter(ImageFilter.GaussianBlur(1.2))
    img = shade(img, top, TOP_LIGHT)
    img = shade(img, bottom, -BOTTOM_SHADOW)
    if material in ("paper", "slate"):
        line, px, alpha = (PAPER_LINE, PAPER_LINE_PX, PAPER_LINE_ALPHA) if material == "paper" else (SLATE_LINE, SLATE_LINE_PX, 0.8)
        ring = edge_band(mask, px).point(lambda v: int(min(255, v * 2) * alpha))
        img = Image.composite(Image.new("RGB", size, line), img, ring)
    out = img.convert("RGBA")
    out.putalpha(mask)
    path = UI / f"{name}.png"
    out.save(path)
    check(out, name, radius)
    print(path)
    return out


def check(img, name, radius):
    """크기·투명 가장자리·모서리 여백 확인(스크립트 검사의 최소판, 개발 세션이 따로 다시 검사한다)."""
    a = img.getchannel("A")
    w, h = img.size
    assert a.getpixel((0, 0)) == 0 and a.getpixel((w - 1, h - 1)) == 0, f"{name}: 모서리가 투명하지 않음"
    assert radius <= SLICE, f"{name}: 둥글기 {radius}px가 9분할 여백 {SLICE}px보다 큼"
    # 9분할 가운데 줄이 다 차 있는지(가로·세로 가운데 선에서 모서리 여백 안쪽은 불투명)
    for x in range(SLICE, w - SLICE):
        assert a.getpixel((x, h // 2)) == 255, f"{name}: 가운데 줄이 비어 있음 x={x}"


def sheet(images):
    cell = 260
    S = Image.new("RGBA", (cell * len(images), cell * 2), (0, 0, 0, 0))
    for row, bg in enumerate([(0xEF, 0xE8, 0xDC, 255), (0x55, 0x4A, 0x44, 255)]):   # 밝은 바탕·어두운 바탕
        ImageDraw.Draw(S).rectangle((0, row * cell, S.width, row * cell + cell), fill=bg)
        for i, im in enumerate(images):
            S.alpha_composite(im, (i * cell + (cell - im.width) // 2, row * cell + (cell - im.height) // 2))
    # 9분할 가운데를 늘린 모습도 한 줄(알약 제외, 폭 2배로 늘려 이음매 확인)
    PREVIEW.mkdir(parents=True, exist_ok=True)
    stretched = []
    for im in images:
        w, h = im.size
        big = Image.new("RGBA", (w * 2, h), (0, 0, 0, 0))
        big.paste(im.crop((0, 0, SLICE, h)), (0, 0))
        big.paste(im.crop((SLICE, 0, w - SLICE, h)).resize((w * 2 - SLICE * 2, h), Image.LANCZOS), (SLICE, 0))
        big.paste(im.crop((w - SLICE, 0, w, h)), (w * 2 - SLICE, 0))
        stretched.append(big)
    T = Image.new("RGBA", (S.width, cell), (0xEF, 0xE8, 0xDC, 255))
    x = 10
    for big in stretched:
        sc = min(1.0, (S.width / len(images) * 1.0 - 10) / big.width)
        b = big.resize((int(big.width * sc), int(big.height * sc)), Image.LANCZOS)
        T.alpha_composite(b, (x, (cell - b.height) // 2))
        x += int(S.width / len(images))
    out = Image.new("RGBA", (S.width, S.height + cell))
    out.alpha_composite(S); out.alpha_composite(T, (0, S.height))
    path = PREVIEW / "ui_base_materials.png"
    out.save(path)
    print(path)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "texture":
        gen_texture(a[1], int(a[2]))
    elif a[0] == "build":
        seeds = {"slate": 1, "paper": 1, "wood": 1}
        for kv in a[1:]:
            k, v = kv.split("=")
            seeds[k] = int(v)
        sheet([build_one(n, seeds) for n in SHAPES])
