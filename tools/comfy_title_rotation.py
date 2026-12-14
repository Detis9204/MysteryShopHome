"""타이틀 키 아트 돌려쓰기(2026-12-10 사용자 요청: '여러 개 만들어서 돌려쓰기', '아이 얼굴이 어색함').

새 로비 시안(가게 앞 + 오른쪽 칠판 메뉴)에 맞춰 화면 전체(16:9)로 그린다. 계절마다 한 장.
  python tools/comfy_title_rotation.py draw <spring|summer|autumn|winter> [시드...]  → art-source/screens/trot_<계절>_<시드>.png (1344×768 밑그림)
  python tools/comfy_title_rotation.py hires <계절> <시드>    → trot_<계절>_<시드>_hi.png (1920×1088로 키워 다시 다듬기)
  python tools/comfy_title_rotation.py face <계절> <시드> [얼굴 시드]  → trot_<계절>_<시드>_face.png (얼굴만 4배로 키워 다시 그림)
  python tools/comfy_title_rotation.py finish <계절> <시드>   → art-source/export/title/cg_title_<계절>.png (1920×1080, 간판 빈 판 + 도깨비불)
  python tools/comfy_title_rotation.py all <계절> [시드...]   → draw → hires → face 를 한 번에(후보 고르기용)

얼굴이 어색했던 까닭: 예전 타이틀은 1216×1040에서 딸 키가 그림의 2/5라 얼굴이 60px 남짓으로 그려졌다.
이번에는 (1) 딸을 더 크게 놓고 (2) 1920 크기로 한 번 더 다듬고 (3) 얼굴 둘레만 4배로 키워 다시 그린다.
구도: 가게와 딸은 가운데보다 조금 왼쪽, 오른쪽 1/4(칠판 메뉴 자리)은 조용한 담·전봇대, 왼쪽 위(제목 자리)는 하늘.
"""
import sys
from pathlib import Path

_argv = sys.argv[:]
sys.argv = ["x", "noop"]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import comfy_screen_art as c  # noqa: E402
import comfy_lora_train as t  # noqa: E402
import comfy_title_art as ta  # noqa: E402
from comfy_guided import upload  # noqa: E402
from PIL import Image, ImageDraw, ImageFilter  # noqa: E402
sys.argv = _argv

ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = ROOT / "art-source" / "export" / "title"
W, H = 1344, 768
HW, HH = 1920, 1088
WHO = "haru_child"
# [조정값] 딸 모양: 가운데 x, 머리 위 y, 발 y(1344×768). 키 430 → 얼굴이 밑그림에서 약 75px
GIRL = (600, 300, 730)
STRENGTH = 0.55        # [조정값] 딸 학습 모델 세기(장면 그림과 같음)
GUIDE_DN = 0.82        # [조정값] 구도 가이드에서 다시 그리는 정도
CANNY = 0.5            # [조정값] 구도 선 세기
HIRES_DN = 0.38        # [조정값] 1920으로 키운 뒤 다듬는 정도(높으면 구도가 바뀜)
FACE_DN = float(__import__("os").environ.get("TR_FDN", "0.45"))         # [조정값] 얼굴 다시 그리는 정도(높으면 얼굴이 딴사람이 됨)
FACE_ZOOM = 4          # [조정값]

COMMON = ("(muted pastel colors:1.3), (soft dusk light:1.2), (low contrast:1.2), (evening, sunset glow:1.3), {look}, 9 years old, small child body, round childish face, natural warm skin tone, "
          "(cute gentle face:1.2), (big clear grey eyes:1.1), small nose, small mouth, {outfit}, "
          "(confident pose, hands on hips, elbows out:1.3), (standing tall with feet slightly apart:1.2), chin a little up, full body, {expr}, looking at viewer, "
          "the girl fills about half of the picture height, "
          "scenery, (narrow alley between houses:1.2), end of a quiet modern residential alley in a small korean town, "
          "concrete block walls, paved alley, utility pole and wires on the right, "
          "(a small old one-story wooden shop with cream plaster upper walls and vertical wooden planks below:1.3), dark grey tiled roof with slightly upturned ends, "
          "(two sliding doors with paper lattice upper panes glowing warm from the lamps inside and wooden lower panels:1.3), (opaque doors:1.2), warm light spilling softly from the shop windows, "
          "(two round white paper lanterns hanging under the eaves:1.2), low wooden step deck, {extra}, "
          "(simple clean background:1.2), only two lanterns, cozy, gentle, nostalgic, modern fantasy, soft cel shading, soft shadows, brown outlines, light airy colors, visual novel title illustration")

# 계절마다: 옷(목·어깨 가림, 치마는 발목까지), 표정, 하늘·풍경, 가이드 하늘 색(위, 아래), 바닥 색
SEASONS = {
    "spring": dict(
        outfit="(light pink knit cardigan with long sleeves:1.2), white blouse collar, (long pale green skirt reaching her ankles:1.3), white socks, brown shoes",
        expr="proud confident smile, closed mouth",
        extra="(cherry blossom tree branches over the roof:1.2), falling cherry blossom petals, potted tulips by the door, "
              "(soft spring evening sky, warm peach and soft gold clouds:1.2), (small black cat sitting on the roof:1.1)",
        sky=((236, 216, 200), (252, 226, 190)), ground=(210, 200, 190), tree=(246, 200, 214)),
    "summer": dict(
        outfit="(white short-sleeve blouse with a round collar:1.2), (long navy blue skirt reaching her ankles:1.3), white socks, sandals with socks",
        expr="proud confident smile",
        extra="(glass wind chime hanging under the eaves:1.2), morning glory vines on the wall, a few glowing fireflies, "
              "(summer twilight sky, lavender and soft orange:1.2), green leafy tree, (small black cat sitting on the roof:1.1)",
        sky=((190, 196, 232), (250, 210, 180)), ground=(204, 198, 192), tree=(140, 176, 120)),
    "autumn": dict(
        outfit="(yellow knit cardigan with long sleeves:1.2), white blouse collar, (long light blue skirt reaching her ankles:1.3), white socks, shoes",
        expr="proud confident smile",
        extra="(red and orange maple tree over the roof:1.2), falling maple leaves, persimmons, "
              "(peach and lavender sunset sky, soft clouds:1.2), (small black cat sitting on the roof:1.1)",
        sky=((214, 196, 222), (248, 216, 182)), ground=(206, 196, 186), tree=(226, 140, 90)),
    "winter": dict(
        outfit="(red duffle coat with toggle buttons and long sleeves:1.2), (cream knit scarf:1.2), (long dark green skirt reaching her ankles:1.2), "
               "white tights, brown boots",
        expr="proud confident smile, closed mouth",
        extra="(snow on the roof and the ground:1.3), gently falling snow, warm glowing windows, "
              "(soft gold winter sunset glow over the snow, pale clear sky above:1.2), bare tree with snow, (small black cat sitting on the roof:1.1)",
        sky=((214, 220, 232), (250, 226, 196)), ground=(236, 238, 244), tree=(236, 240, 246)),
}

NEG = ta.NEG + ta.TITLE_NEG.replace(", night,", ",") + ", (tiny face:1.3), (deformed face:1.3), asymmetrical eyes, cross-eyed, bad eyes, (crying:1.2), (blue sky:1.3), daytime, noon, (text:1.5), (letters:1.4), english text, (signboard:1.3), sign, poster, paper notice, hanging scroll, (wooden fence:1.2), (clutter:1.3), boxes, crates, ladder, buckets, (multiple cats:1.3), (many lanterns:1.2), string lights, cluttered, many details, (saturated:1.2), lens flare, (see-through building:1.3), (sunset visible through the doors:1.3), sea, ocean, horizon through window, (red cheeks:1.2), heavy blush, (teeth:1.3), (grin:1.3), (open mouth:1.2), purple skin"

SHOP_REF = ROOT / "art-source" / "export" / "shop" / "shop_sheet_views.png"   # 삼면도(2026-12-10). 정면을 잘라 가이드에 붙인다
SHOP_REF_BOX = (40, 100, 800, 860)   # [조정값] 삼면도(2304×960)에서 정면 칸
REF_DN = 0.62                         # [조정값] 가이드에서 다시 그리는 정도(낮을수록 삼면도 가게가 그대로 남음)
# 가게 자리(밑그림 좌표). 간판 안쪽은 마무리 때 빈 판으로 칠한다
SHOP = (250, 140, 950, 650)
SIGN = (420, 196, 780, 250)      # [조정값] 간판 바깥 테두리
SIGN_IN = (430, 204, 770, 242)   # [조정값] 간판 안쪽(글씨 지울 자리)
LANTERNS = (316, 884)
# [조정값] 도깨비불(가운데 x, y, 크기) — 1920×1080 기준
WISPS = [(372, 560, 26), (1330, 540, 24), (300, 700, 16), (1420, 690, 15), (720, 250, 13)]


def guide(season):
    s = SEASONS[season]
    img = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(img)
    top, bottom = s["sky"]
    for y in range(H):
        k = min(1.0, y / 420)
        d.line([(0, y), (W, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * k) for i in range(3)))
    # 왼쪽 이웃집(낮게, 하늘이 넓게 보이도록), 오른쪽 담 + 전봇대(칠판 자리라 단순하게)
    d.polygon([(0, 300), (200, 380), (200, 640), (0, 768)], fill=(214, 196, 178))
    d.polygon([(0, 280), (210, 372), (210, 384), (0, 296)], fill=(110, 96, 100))
    d.polygon([(0, 600), (200, 570), (200, 640), (0, 768)], fill=(190, 184, 176))
    d.polygon([(1344, 260), (1000, 380), (1000, 640), (1344, 768)], fill=(216, 200, 184))
    d.polygon([(1344, 240), (990, 372), (990, 384), (1344, 256)], fill=(110, 96, 100))
    for k in range(1, 5):
        d.line([(1000, 580 + k * 14), (1344, 640 + k * 30)], fill=(170, 160, 150), width=2)
    d.rectangle([1180, 60, 1196, 700], fill=(150, 130, 120))
    d.line([(1188, 100), (0, 60)], fill=(90, 80, 80), width=3)
    d.line([(1188, 120), (1344, 150)], fill=(90, 80, 80), width=3)
    # 바닥
    d.polygon([(0, 768), (200, 640), (1000, 640), (1344, 768)], fill=s["ground"])
    for k in range(1, 5):
        y = 640 + 128 * (k / 5) ** 1.4
        d.line([(0, y), (W, y)], fill=tuple(v - 26 for v in s["ground"]), width=2)
    # 나무(계절 색) — 가게 오른쪽 뒤
    d.line([(930, 640), (926, 300), (900, 230)], fill=(110, 80, 60), width=16)          # 줄기(가게 뒤)
    d.line([(926, 330), (980, 250)], fill=(110, 80, 60), width=9)
    tc = tuple(max(0, v - 30) for v in s["tree"])
    for (ex, ey, rx, ry) in [(860, 200, 60, 44), (920, 160, 70, 50), (990, 190, 62, 46), (950, 240, 66, 42), (880, 260, 50, 34), (1010, 250, 44, 32)]:
        d.ellipse([ex - rx, ey - ry, ex + rx, ey + ry], fill=s["tree"], outline=tc, width=3)
    # 가게: 삼면도 정면을 흰 바탕만 빼고 붙인다
    ref = Image.open(SHOP_REF).convert("RGB").crop(SHOP_REF_BOX)
    bbox = Image.eval(ref.convert("L"), lambda v: 255 if v < 244 else 0).getbbox()
    ref = ref.crop(bbox)
    x0, y0, x1, y1 = SHOP
    sc = (y1 - y0) / ref.height
    ref = ref.resize((int(ref.width * sc), y1 - y0), Image.LANCZOS)
    m = Image.eval(ref.convert("L"), lambda v: 255 if v < 244 else 0).filter(ImageFilter.MaxFilter(3))
    img.paste(ref, ((x0 + x1) // 2 - ref.width // 2, y0), m)
    if season == "winter":
        d.polygon([((x0 + x1) // 2 - ref.width // 2 + 10, y0 + 20), ((x0 + x1) // 2 + ref.width // 2 - 10, y0 + 20),
                   ((x0 + x1) // 2 + ref.width // 2 - 40, y0 + 6), ((x0 + x1) // 2 - ref.width // 2 + 40, y0 + 6)], fill=(244, 246, 250))
    # 딸
    cx, top_, foot = GIRL
    hgt = foot - top_
    head = int(hgt * 0.25)
    d.ellipse([cx - 52, top_, cx + 52, top_ + head + 6], fill=(170, 140, 116))
    d.ellipse([cx - 37, top_ + 30, cx + 37, top_ + head + 4], fill=(250, 226, 214))
    body = {"spring": (240, 196, 206), "summer": (246, 246, 246), "autumn": (240, 200, 90), "winter": (200, 70, 60)}[season]
    skirt = {"spring": (196, 220, 190), "summer": (60, 70, 120), "autumn": (176, 206, 236), "winter": (70, 110, 80)}[season]
    by0, by1 = top_ + head + 10, top_ + int(hgt * 0.5)
    d.polygon([(cx - 54, by0), (cx + 54, by0), (cx + 58, by1), (cx - 58, by1)], fill=body)
    d.polygon([(cx - 56, by1 - 4), (cx + 56, by1 - 4), (cx + 78, foot - 34), (cx - 78, foot - 34)], fill=skirt)
    for sx in (-1, 1):   # 허리에 손: 어깨 → 팔꿈치(바깥) → 허리
        d.line([(cx + sx * 54, by0 + 10), (cx + sx * 96, by0 + 62), (cx + sx * 52, by1 - 6)], fill=body, width=26, joint="curve")
        d.ellipse([cx + sx * 52 - 12, by1 - 18, cx + sx * 52 + 12, by1 + 6], fill=(250, 226, 214))
    d.rectangle([cx - 44, foot - 36, cx - 22, foot - 12], fill=(248, 248, 248)); d.rectangle([cx + 22, foot - 36, cx + 44, foot - 12], fill=(248, 248, 248))
    d.ellipse([cx - 54, foot - 18, cx - 16, foot], fill=(120, 80, 60)); d.ellipse([cx + 16, foot - 18, cx + 54, foot], fill=(120, 80, 60))
    img = img.filter(ImageFilter.GaussianBlur(1))
    out = c.CAND / f"_trot_guide_{season}.png"
    img.save(out)
    return out


def prompt(season):
    s = SEASONS[season]
    return COMMON.format(look=f"{t.TRIGGER[WHO]}, {t.LOOK[WHO]}", outfit=s["outfit"], expr=s["expr"], extra=s["extra"])


def draw(season, seed):
    g = guide(season)
    wf = c.base_wf(f"trot_{season}", seed, prompt(season), W, H, NEG)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(g)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": c.CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": CANNY, "start_percent": 0.0, "end_percent": 0.6, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = REF_DN
    wf = t.with_lora(wf, WHO, STRENGTH)
    out = c.CAND / f"trot_{season}_{seed}.png"
    Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)
    return out


def img2img(src_img, season, seed, dn, prefix, extra_prompt="", mask=None):
    w, h = src_img.size
    p = c.CAND / f"_{prefix}_in.png"
    src_img.save(p)
    wf = c.base_wf(prefix, seed, extra_prompt or prompt(season), w, h, NEG)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(p)}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    lat = ["10", 0]
    if mask is not None:
        mp = c.CAND / f"_{prefix}_mask.png"
        mask.convert("RGB").save(mp)
        wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(mp)}}
        wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
        wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["10", 0], "mask": ["7", 0]}}
        lat = ["9", 0]
    wf["15"]["inputs"]["latent_image"] = lat
    wf["15"]["inputs"]["denoise"] = dn
    wf = t.with_lora(wf, WHO, STRENGTH)
    return Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB")


def hires(season, seed):
    src = Image.open(c.CAND / f"trot_{season}_{seed}.png").convert("RGB").resize((HW, HH), Image.LANCZOS)
    out = c.CAND / f"trot_{season}_{seed}_hi.png"
    img2img(src, season, seed, HIRES_DN, f"trot_hi_{season}").save(out)
    print(out)
    return out


SKIN = (246, 226, 214)   # [조정값] 얼굴 피부 기준색(가을 타이틀 얼굴). 저녁 하늘빛에 보랏빛으로 물드는 것을 되돌린다
SKIN_MIX = 0.0           # [조정값] 얼마나 기준색 쪽으로 옮길지


def skin_match(img, mask):
    """마스크 안 밝은 피부 픽셀의 평균을 SKIN 쪽으로 옮긴다(얼굴 전체에 같은 만큼)."""
    px, mp = img.load(), mask.load()
    w, h = img.size
    acc, n = [0, 0, 0], 0
    for y in range(0, h, 2):
        for x in range(0, w, 2):
            if mp[x, y] > 200:
                r, g, b = px[x, y]
                if 170 < r < 245 and r > b:
                    acc[0] += r; acc[1] += g; acc[2] += b; n += 1
    if not n:
        return img
    shift = [(SKIN[i] - acc[i] / n) * SKIN_MIX for i in range(3)]
    return Image.eval(img, lambda v: v).point(lambda v: v) if False else Image.merge("RGB", [
        ch.point(lambda v, k=shift[i]: max(0, min(255, round(v + k)))) for i, ch in enumerate(img.split())])


def face(season, seed, fseed=None):
    """얼굴 둘레(1920 기준)를 4배로 키워 얼굴 타원만 다시 그리고 줄여 붙인다(comfy_face.py와 같은 방법)."""
    img = Image.open(c.CAND / f"trot_{season}_{seed}_hi.png").convert("RGB")
    sx, sy = HW / W, HH / H
    cx, top_, foot = GIRL
    head = int((foot - top_) * 0.25)
    fx, fy = int(cx * sx), int((top_ + head * 0.62) * sy)     # 얼굴 가운데
    half = int(head * sx * 0.95)
    area = (fx - half, fy - half, fx + half, fy + half)
    zw = (area[2] - area[0]) * FACE_ZOOM // 8 * 8
    big = img.crop(area).resize((zw, zw), Image.LANCZOS)
    mask = Image.new("L", (zw, zw), 0)
    r = zw / 2
    # 앞머리 아래 얼굴만(이마 위 머리카락·귀 옆 머리는 그대로)
    ImageDraw.Draw(mask).ellipse([r - r * 0.52, r - r * 0.34, r + r * 0.52, r + r * 0.62], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(zw / 40))
    p = ("portrait, face focus, " + f"{t.TRIGGER[WHO]}, {t.LOOK[WHO]}, 9 years old child, round childish face, "
         "(cute gentle face:1.3), (big clear grey eyes with soft highlights:1.2), symmetrical eyes, small nose, small closed-mouth smile, "
         "(very light blush:0.8), " + SEASONS[season]["expr"] + ", soft cel shading, brown outlines, warm evening light")
    gen = img2img(big, season, fseed or seed, FACE_DN, f"trot_face_{season}", p, mask)
    gen = skin_match(gen, mask)
    big.paste(gen, (0, 0), mask)
    img.paste(big.resize((area[2] - area[0], area[3] - area[1]), Image.LANCZOS), area[:2])
    out = c.CAND / f"trot_{season}_{seed}_face.png"
    img.save(out)
    print(out)
    return out


def finish(season, seed):
    src = c.CAND / f"trot_{season}_{seed}_face.png"
    img = Image.open(src).convert("RGB")
    sx, sy = HW / W, HH / H
    tmp = c.CAND / f"_trot_fin_{season}.png"
    img.save(tmp)
    # 삼면도 가게로 바꾼 뒤(12-10)로는 간판에 가짜 글씨가 생기지 않아 지우지 않는다. 문 위 띠에 게임이 '해거름 상회'를 쓴다
    wisp = c.CAND / f"_trot_wisp_{season}.png"
    ta.add_wisps(tmp, wisp, [(x, y * HH // 1080, r) for x, y, r in WISPS])
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    out = OUT_DIR / f"cg_title_{season}.png"
    Image.open(wisp).crop((0, 4, 1920, 1084)).save(out)
    print(out)


if __name__ == "__main__":
    a = _argv[1:]
    if not a:
        print(__doc__)
    elif a[0] == "guide":
        print(guide(a[1]))
    elif a[0] == "draw":
        for sd in a[2:] or ["1", "2"]:
            draw(a[1], int(sd))
    elif a[0] == "hires":
        hires(a[1], int(a[2]))
    elif a[0] == "face":
        face(a[1], int(a[2]), int(a[3]) if len(a) > 3 else None)
    elif a[0] == "finish":
        finish(a[1], int(a[2]))
    elif a[0] == "all":
        for sd in a[2:] or ["1", "2"]:
            draw(a[1], int(sd)); hires(a[1], int(sd)); face(a[1], int(sd))
    else:
        print(__doc__)
