"""사진처럼 보이는 진열 소품을 딸 스탠딩과 같은 그림체로 다시 그린다(2026-12-05, PM UI 다듬기 3차).

지금 소품 그림을 흰 바탕에 올려 1024로 키운 뒤 img2img로 다시 그린다. 모양·구도는 그대로 두고 그림체만
셀 + 부드러운 그림자 + 갈색 선으로 바꾸는 것이 목표다. 파일 이름은 그대로 둔다.

  python tools/comfy_restyle_props.py draw <이름|group> [시드...]   → art-source/screens/re_<이름>_s<시드>.png
  python tools/comfy_restyle_props.py finish <이름> <시드>           → art-source/export/<이름>.png (512×512 투명 + 바닥 그림자)
  python tools/comfy_restyle_props.py sheet <이름...>                → art-source/preview/props_restyle.png (위: 전, 아래: 후)
group: main(늘 보이는 계절·트로피), room, custom, special, showcase, gift
"""
import os
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "tools"))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_screen_art as c  # noqa: E402
import comfy_misc_art as m  # noqa: E402
sys.argv = _argv
from comfy_guided import upload  # noqa: E402

SRC = ROOT / "Assets" / "Art" / "Screens"
EXPORT = ROOT / "art-source" / "export"
COMFY_OUT = Path("D:/Utill/ComfyUI_windows_portable/ComfyUI/output")

# [조정값] 다시 그리는 정도. 낮으면 사진 느낌이 남고, 높으면 다른 물건이 된다
RESTYLE_DENOISE = float(os.environ.get("RE_DN", "0.62"))

STYLE_WORDS = ("anime style, game item illustration, (flat cel shading:1.2), soft shadows, (clean brown lineart:1.2), "
               "pastel warm colors, simple shapes, hand-drawn, centered, isolated on plain white background, still life")
NEG_RE = ("(photorealistic:1.4), (realistic:1.3), photo, 3d render, (glossy:1.2), metallic reflections, specular highlights, "
          "detailed texture, person, people, hands, face, text, letters, watermark, multiple objects, shelf, table, "
          "cluttered, dark background, " + m.SAFE_NEG)

PROPS = {
    # 메인에 늘 보이는 것
    "prop_season_spring_vase": "a small clear glass vase with three pink cosmos flowers",
    "prop_season_summer_fan": "a round korean paper hand fan with a wooden handle, light blue with red flowers",
    "prop_season_autumn_persimmon": "a woven basket full of orange persimmons",
    "prop_season_winter_mittens": "a pair of red knitted mittens with white cuffs",
    "prop_trophy_festival": "a small gold trophy cup with a red ribbon",
    "prop_trophy_festival_silver": "a small silver trophy cup with a blue ribbon",
    # 방 소품(가장 높은 능력치)
    "prop_room_appraisal": "a brass magnifying glass on a small stand",
    "prop_room_dexterity": "a small blue wooden toolbox and a little hammer",
    "prop_room_inspiration": "a bamboo wind chime with a red paper strip",
    "prop_room_intellect": "a row of colorful hardcover books standing upright",
    "prop_room_sensitivity": "a small easel with a watercolor painting of purple flowers",
    "prop_room_social": "a small framed photo on a tiny wooden easel",
    "prop_room_stamina": "a pair of light blue sneakers and a small pink ball",
    # 꾸미기
    "prop_custom_clock": "a round wooden wall clock with a pendulum",
    "prop_custom_lamp": "a small brass oil lamp with a tiny flame",
    "prop_custom_windchime": "a small brass bell wind chime with a fish-shaped paper tail",
    "prop_custom_extension": "an arched wooden doorway with hanging purple wisteria flowers",
    # 특별한 날
    "prop_special_birthday": "a small birthday cake with strawberries and one candle",
    "prop_special_festival": "a small string of colorful pennant flags on a wooden pole",
    "prop_special_seollal": "a red korean silk lucky pouch with a colorful tassel",
    # 진열장
    "prop_showcase_1": "a tall light wooden glass display cabinet, empty",
    "prop_showcase_2": "a tall blue painted glass display cabinet with a small lamp inside",
    "prop_showcase_3": "a tall dark wooden glass display cabinet with two flower vases inside",
    # 손님 선물
    "prop_gift_collector": "an antique brass magnifying glass with a long handle",
    "prop_gift_dokkaebi": "a small blue paper lantern glowing with blue fire",
    "prop_gift_firstsnow": "a glass jar with a cork lid holding a glowing snowflake",
    "prop_gift_friend": "a small white bunny plush toy with a pink bow",
    "prop_gift_halmeoni": "a potted lily of the valley plant in a terracotta pot",
    "prop_gift_kkamang": "a lavender cat-shaped cushion with paw prints",
    "prop_gift_question": "a small origami paper crane hanging from a string",
    "prop_gift_sori": "a small bonsai sapling in a grey pot with moss",
    "prop_gift_woodworker": "a small carved wooden bird on a wooden block with a long walking cane",
    "prop_gift_yeoro": "a small round orange lantern charm with red tassels on a red cushion",
}
GROUPS = {
    "main": [k for k in PROPS if k.startswith(("prop_season_", "prop_trophy_"))],
    "room": [k for k in PROPS if k.startswith("prop_room_")],
    "custom": [k for k in PROPS if k.startswith("prop_custom_")],
    "special": [k for k in PROPS if k.startswith("prop_special_")],
    "showcase": [k for k in PROPS if k.startswith("prop_showcase_")],
    "gift": [k for k in PROPS if k.startswith("prop_gift_")],
}


def _on_white(name):
    src = Image.open(SRC / f"{name}.png").convert("RGBA")
    a = src.getchannel("A")
    box = a.point(lambda v: 255 if v > 200 else 0).getbbox()   # 바닥 그림자(옅은 알파)는 뺀다
    obj = src.crop(box)
    s = 820 / max(obj.size)
    obj = obj.resize((round(obj.width * s), round(obj.height * s)), Image.LANCZOS)
    can = Image.new("RGBA", (1024, 1024), (255, 255, 255, 255))
    can.alpha_composite(obj, ((1024 - obj.width) // 2, (1024 - obj.height) // 2))
    p = c.CAND / f"_re_in_{name}.png"
    can.convert("RGB").save(p)
    return p


def draw(name, seed):
    wf = c.base_wf(f"re_{name}", seed, f"single object, {PROPS[name]}, {STYLE_WORDS}", 1024, 1024, NEG_RE)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(_on_white(name))}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = RESTYLE_DENOISE
    out = c.CAND / f"re_{name}_s{seed}.png"
    Image.open(COMFY_OUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


def finish(name, seed):
    from export_character_art import remove_white_background
    from PIL import ImageFilter
    img = Image.open(c.CAND / f"re_{name}_s{seed}.png").convert("RGB")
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
    out = EXPORT / f"{name}.png"
    canvas.save(out)
    print(out)


def sheet(names, out=ROOT / "art-source/preview/props_restyle.png"):
    s = 220
    img = Image.new("RGB", (s * len(names), s * 2 + 30), (238, 226, 204))
    d = ImageDraw.Draw(img)
    for i, n in enumerate(names):
        for row, p in enumerate([SRC / f"{n}.png", EXPORT / f"{n}.png"]):
            if p.exists():
                im = Image.open(p).convert("RGBA").resize((s, s))
                img.paste(im, (i * s, row * s), im)
        d.text((i * s + 4, s * 2 + 8), n.replace("prop_", ""), fill=(60, 40, 30))
    out.parent.mkdir(parents=True, exist_ok=True)
    img.save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "draw":
        names = GROUPS.get(a[1], [a[1]])
        for n in names:
            for sd in (a[2:] or ["1", "2"]):
                draw(n, int(sd))
    elif a and a[0] == "finish":
        finish(a[1], int(a[2]))
    elif a and a[0] == "sheet":
        names = [x for g in a[1:] for x in GROUPS.get(g, [g])]
        sheet(names)
    else:
        print(__doc__)
