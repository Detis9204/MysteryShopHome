"""활동 카드·실행 컷·진열 소품 낱장 그림(ComfyUI). 결과는 art-source/에만 쓴다(게임 폴더는 코드 세션이 옮김).

사용법:
  python tools/comfy_misc_art.py card <id> <시드> "<내용>"     카드 그림 후보 → art-source/screens/<id>_<시드>.png
  python tools/comfy_misc_art.py cut <id> <시드> "<내용>"      실행 컷 후보(1344×768) → art-source/screens/<id>_<시드>.png
  python tools/comfy_misc_art.py prop <id> <시드> "<물건>"     진열 소품 후보(정면 선반 방식) → art-source/screens/<id>_<시드>.png
  python tools/comfy_misc_art.py finish <card|cut|prop> <후보.png> <id>   → art-source/export/<id>.png
규격(기본안, 기존 그림이 아직 없어 화면 자리에서 정함):
  card 300×280 (스케줄 카드 150×190 안의 그림 자리 약 150×140의 2배)
  cut 1920×1080 (실행 연출에서 화면 전체)
  prop 512×512 투명 + 바닥 그림자 (다른 진열 소품과 같음)
딸이 나오면 미성년자 규칙을 지킨다(옷 입은 모습, 제외어에 nsfw·nude·underwear·see-through).
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageOps

sys.path.insert(0, str(Path(__file__).parent))
import comfy_screen_art as c  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
EXPORT = ROOT / "art-source" / "export"
SAFE_NEG = "nsfw, nude, underwear, see-through, revealing clothes, cleavage, miniskirt, short skirt, bare thighs"
# [조정값] 규격
CARD_SIZE, CUT_SIZE, PROP_SIZE = (300, 280), (1920, 1080), 512


def gen(kind, ident, seed, what):
    if kind == "prop":
        c.prop_on_shelf(f"{ident}_{seed}", seed, what)
        return
    if kind == "card":
        prompt = f"no humans, still life, {what}, simple soft background, centered, soft cel shading, brown outlines, muted warm palette, game card illustration"
        w, h = 1024, 960
    else:
        prompt = f"{what}, scenery, wide shot, soft cel shading, brown outlines, muted warm palette, visual novel event cg"
        w, h = 1344, 768
    neg = c.NEG.replace("people, character, 1girl, humans, ", "") + ", " + SAFE_NEG
    if kind == "cut":   # 배경용 제외어의 '(yellow tint)·sepia'가 따뜻한 색을 빼 엔딩 그림이 온통 파랗게 나왔다(2026-11-20)
        neg = neg.replace("(yellow tint:1.3), sepia, ", "") + ", (blue tint:1.3), monochrome blue, cold colors"
        prompt = "(warm colors:1.2), " + prompt
    wf = c.base_wf(f"{ident}_{seed}", seed, prompt, w, h, neg)
    c.save(c.run(wf, "17"), f"{ident}_{seed}")


def finish(kind, src, ident):
    EXPORT.mkdir(parents=True, exist_ok=True)
    out = EXPORT / f"{ident}.png"
    img = Image.open(src).convert("RGB")
    if kind == "card":
        ImageOps.fit(img, CARD_SIZE, Image.LANCZOS).save(out)
    elif kind == "cut":
        ImageOps.fit(img, CUT_SIZE, Image.LANCZOS).save(out)
    else:   # comfy_screen_art.finish_shelf_prop과 같은 손질, 저장만 art-source/export
        from export_character_art import remove_white_background
        cut = img.crop((0, 0, 1024, c.SHELF_TOP - 2))
        px = cut.load()
        for y in range(cut.height):
            for x in range(cut.width):
                r, g, b = px[x, y]
                if min(r, g, b) > c.SHELF_WHITE and max(r, g, b) - min(r, g, b) < 18:
                    px[x, y] = (255, 255, 255)
        cut = remove_white_background(cut)
        cut = cut.crop(cut.getbbox())
        s = PROP_SIZE * c.PROP_FILL / max(cut.size)
        cut = cut.resize((round(cut.width * s), round(cut.height * s)), Image.LANCZOS)
        canvas = Image.new("RGBA", (PROP_SIZE, PROP_SIZE), (0, 0, 0, 0))
        x, y = (PROP_SIZE - cut.width) // 2, PROP_SIZE - 30 - cut.height
        sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse([x + cut.width * 0.1, PROP_SIZE - 42, x + cut.width * 0.9, PROP_SIZE - 18], fill=(90, 62, 51, c.SHADOW_ALPHA))
        canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5)))
        canvas.alpha_composite(cut, (x, y))
        canvas.save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] in ("card", "cut", "prop"):
        gen(a[0], a[1], int(a[2]), a[3])
    elif a[0] == "finish":
        finish(a[1], a[2], a[3])


# [조정값] 금 → 은 바꾸기: 금빛 색조 범위(도), 은색 채도·밝기 배율, 리본 새 색조(도)
GOLD_HUE, SILVER_SAT, SILVER_VAL, RIBBON_HUE = (18, 62), 0.08, 1.08, 215


def to_silver(src, out):
    """금 트로피 그림에서 금빛은 은색으로, 빨간 리본은 파랑으로 색만 바꾼다(모양·명암 그대로, 금상과 짝이 맞게).
    은상만 따로 그리면 모양이 달라지고 받침에 가짜 글자가 생겼다(2026-11-20)."""
    import colorsys
    img = Image.open(src).convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            deg = h * 360
            if GOLD_HUE[0] <= deg <= GOLD_HUE[1] and s > 0.18 and v > 0.25:
                h, s, v = 0.6, s * SILVER_SAT, min(1.0, v * SILVER_VAL)
            elif (deg < 15 or deg > 340) and s > 0.35:
                h = RIBBON_HUE / 360
            else:
                continue
            nr, ng, nb = colorsys.hsv_to_rgb(h, s, v)
            px[x, y] = (round(nr * 255), round(ng * 255), round(nb * 255), a)
    img.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "silver":
    to_silver(sys.argv[2], sys.argv[3])


# [조정값] CG 파스텔 맞추기: 채도 배율, 흰색 섞기, 대비 배율. 따뜻하게 그리면 진한 노란빛이 되어 덜어 낸다(2026-11-20)
CG_SAT, CG_WHITE, CG_CONTRAST = 0.62, 0.12, 0.92


def pastel(src, out):
    from PIL import ImageEnhance
    img = Image.open(src).convert("RGB")
    img = ImageEnhance.Color(img).enhance(CG_SAT)
    img = ImageEnhance.Contrast(img).enhance(CG_CONTRAST)
    img = Image.blend(img, Image.new("RGB", img.size, (255, 250, 242)), CG_WHITE)
    img.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "pastel":
    pastel(sys.argv[2], sys.argv[3])
