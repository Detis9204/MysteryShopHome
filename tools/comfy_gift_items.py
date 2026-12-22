"""시장 선물 9종 물건 그림 (2026-12-04, PM 요청). 처마 등불과 같은 방식: 정면 선반 → 512×512 투명 + 바닥 그림자.

  python tools/comfy_gift_items.py draw [id...]        후보 → art-source/screens/prop_item_<id>_<시드>.png (시드 1, 2)
  python tools/comfy_gift_items.py finish <id> <시드>  → art-source/export/prop_item_<id>.png
게임은 선물 물건 그림을 `prop_item_<아이템 id>`로 찾는다(MainView.Market.ItemArt).
"""
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PY = sys.executable

# 아이템 id → 그릴 물건(영어 묘사)
GIFTS = {
    "gift_tea": "a small bundle of loose tea leaves wrapped in kraft paper tied with twine, korean tea package",
    "gift_candy": "a small square candy box with lid slightly open, colorful round hard candies inside, pastel paper box",
    "gift_bookmark": "a closed brown hardcover book with a brown leather bookmark sticking out of the top, tassel",
    "gift_ricecake": "an open small wooden box filled with many tiny round colorful sweets like marbles, pink, light green and white, glossy with honey",
    "gift_buckwheat": "a wooden plate with a rectangular block of brown translucent jelly cut into cubes, chopsticks",
    "gift_seeds": "a small paper envelope of flower seeds with a printed flower picture, a few seeds spilled",
    "gift_candle": "a small scented candle in a glass jar with a cloth lid tied with ribbon",
    "gift_yakgwa": "a few korean honey cookies (yakgwa), flower shaped glossy brown cookies on a small dish",
    "gift_fishsnack": "a small kraft paper bag filled with small golden fish-shaped crackers, a few crackers in front",
}
SEEDS = tuple(int(x) for x in __import__("os").environ.get("GIFT_SEEDS", "1 2").split())


def tool(*args):
    subprocess.run([PY, "-I", str(ROOT / "tools/comfy_misc_art.py"), *args], check=True)


# 선반 방식은 납작하거나 작은 물건(책갈피·과자 봉지·떡)을 아주 작게 그리거나 엉뚱한 것을 그려서(12-04),
# 흰 바탕에 물건 하나만 크게 그리는 방식을 더했다.
#   python tools/comfy_gift_items.py solo <id> [시드...]        → art-source/screens/prop_item_<id>_s<시드>.png
#   python tools/comfy_gift_items.py finish-solo <id> <시드>    → art-source/export/prop_item_<id>.png (512×512 투명 + 바닥 그림자)
COMFY_OUT = Path("D:/Utill/ComfyUI_windows_portable/ComfyUI/output")


def _libs():
    argv = sys.argv[:]
    sys.argv = ["x", "noop"]
    sys.path.insert(0, str(ROOT / "tools"))
    import comfy_screen_art as c
    import comfy_misc_art as m
    sys.argv = argv
    return c, m


def solo(gid, seed):
    c, m = _libs()
    from PIL import Image
    wf = c.base_wf(f"gift_{gid}", seed, f"single object, {GIFTS[gid]}, centered, isolated on plain white background, "
                   "game item illustration, slightly from above, soft cel shading, brown outlines, still life",
                   1024, 1024, "person, people, hands, text, watermark, multiple objects, cluttered, shelf, table edge, " + m.SAFE_NEG)
    out = c.CAND / f"prop_item_{gid}_s{seed}.png"
    Image.open(COMFY_OUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


def finish_solo(gid, seed):
    c, m = _libs()
    from export_character_art import remove_white_background
    from PIL import Image, ImageDraw, ImageFilter
    img = Image.open(c.CAND / f"prop_item_{gid}_s{seed}.png").convert("RGB")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b = px[x, y]
            if min(r, g, b) > c.SHELF_WHITE and max(r, g, b) - min(r, g, b) < 18:
                px[x, y] = (255, 255, 255)
    cut = remove_white_background(img)
    cut = cut.crop(cut.getbbox())
    size = m.PROP_SIZE
    s = size * c.PROP_FILL / max(cut.size)
    cut = cut.resize((round(cut.width * s), round(cut.height * s)), Image.LANCZOS)
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    x, y = (size - cut.width) // 2, size - 30 - cut.height
    sh = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([x + cut.width * 0.1, size - 42, x + cut.width * 0.9, size - 18], fill=(90, 62, 51, c.SHADOW_ALPHA))
    canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5)))
    canvas.alpha_composite(cut, (x, y))
    out = ROOT / f"art-source/export/prop_item_{gid}.png"
    canvas.save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "solo":
        for sd in (a[2:] or ["1", "2"]):
            solo(a[1], int(sd))
    elif a and a[0] == "finish-solo":
        finish_solo(a[1], int(a[2]))
    elif a and a[0] == "draw":
        for gid in (a[1:] or GIFTS):
            for s in SEEDS:
                tool("prop", f"prop_item_{gid}", str(s), GIFTS[gid])
    elif a and a[0] == "finish":
        tool("finish", "prop", str(ROOT / f"art-source/screens/prop_item_{a[1]}_{a[2]}.png"), f"prop_item_{a[1]}")
    else:
        print(__doc__)
