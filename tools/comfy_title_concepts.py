"""타이틀 그림 4장, 서로 다른 장면(2026-12-10 사용자: "건물이 너무 작아, 실제 아이 기준으로 더 커야", "서로 다른 컨셉으로 4개").

같은 가게(art-source/export/shop/shop_sheet_views.png, 실제 크기 삼면도)를 따르되 장면·시간·구도를 바꾼다.
  front   봄 저녁, 가게 앞. 문(2m)이 아이보다 훨씬 크게 보이도록 가게를 화면 가득. 허리에 손.
  counter 여름 저녁, 가게 안 카운터 뒤(bg_shop_dusk 실내). 발판에 올라서서 두 손을 카운터에 짚고 당당히. 앞치마.
  night   가을 밤, 열린 가게 문 앞. 등불을 높이 든 아이와 딸에게만 보이는 손님(도깨비불·여우 정령).
  snow    겨울 아침, 첫눈. 3/4 방향 가게 앞, 대빗자루를 짚고 선 아이와 눈사람.

  python tools/comfy_title_concepts.py guide <장면>
  python tools/comfy_title_concepts.py all <장면> [시드...]     → art-source/screens/tcon_<장면>_<시드>_hi.png (밑그림→키우기. 12-11부터 얼굴 단계는 따로 부를 때만)
  python tools/comfy_title_concepts.py face <장면> <시드> [얼굴 시드]
  python tools/comfy_title_concepts.py finish <장면> <시드>     → art-source/export/title/cg_title_<장면>.png (1920×1080)
구도 약속: 오른쪽 1/4(x 966~1204, 밑그림 기준)은 로비 칠판 메뉴 자리, 왼쪽 위는 제목 판 자리라 중요한 것을 두지 않는다.
"""
import os
import sys
from pathlib import Path

_argv = sys.argv[:]
sys.argv = ["x", "noop"]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import comfy_screen_art as c  # noqa: E402
import comfy_lora_train as t  # noqa: E402
import comfy_title_art as ta  # noqa: E402
import comfy_title_rotation as tr  # noqa: E402
from comfy_guided import upload  # noqa: E402
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter  # noqa: E402
sys.argv = _argv

ROOT = tr.ROOT
W, H, HW, HH = tr.W, tr.H, tr.HW, tr.HH
WHO = tr.WHO
SHEET = ROOT / "art-source" / "export" / "shop" / "shop_sheet_views.png"
FRONT_BOX = (30, 462, 770, 905)    # [조정값] 삼면도(2304×960)에서 정면 칸
TQ_BOX = (1700, 330, 2304, 910)    # [조정값] 3/4 칸
SHEET_S = 84                       # 삼면도 1m = 84px, 땅 y = 900
# [조정값] 밑그림에서 다시 그리는 정도. 12-11: 0.64는 밑그림의 납작한 색·고른 빛이 그대로 남아(사용자: "퀄리티가 떨어짐") 예전 키 아트와 같은 0.8로
REF_DN = float(os.environ.get("TC_DN", "0.8"))
CANNY = 0.5                        # [조정값]
SKIN = (250, 228, 214)
HAIR = (170, 140, 116)

BASE_NEG = (ta.NEG + ", (tiny face:1.3), (deformed face:1.3), asymmetrical eyes, cross-eyed, bad eyes, (crying:1.2), (text:1.5), (letters:1.4), english text, "
            "(signboard:1.3), sign, poster, paper notice, hanging scroll, (clutter:1.2), (multiple cats:1.3), cluttered, (saturated:1.2), lens flare, "
            "(see-through building:1.3), (red cheeks:1.2), heavy blush, (teeth:1.3), (grin:1.3), (open mouth:1.2), purple skin, "
            "(chibi:1.4), (big head:1.3), (short legs:1.3), stocky, (squashed body:1.3), (knee-length skirt:1.3), (skirt above knees:1.4), (midi skirt:1.3), (bare calves:1.3), bare legs, (two girls:1.3), adult, (tall building:1.2), (two-story:1.3), (giant girl:1.3), "
            "(yellow tint:1.2), (greenish tint:1.2), sepia, monochrome, (flat colors:1.2), flat lighting, (blueprint:1.3), diagram, (orthographic:1.2)")

STYLE = ("cozy, gentle, nostalgic, modern fantasy, soft cel shading, (soft light and shadow:1.1), (depth, atmospheric perspective:1.1), brown outlines, "
         "detailed background, visual novel title illustration")
FG = "(the girl stands in the foreground, the shop is behind her:1.2), "
SHOP = ("(old one-story wooden shop, wide shopfront:1.2), cream plaster upper walls, vertical dark wooden planks below, dark grey roof with wide eaves, "
        "(wooden sliding doors with paper lattice upper panes and wooden lower panels:1.2), (opaque doors:1.2), low wooden step deck")
GIRL = f"{t.TRIGGER[WHO]}, {t.LOOK[WHO]}, 9 years old, small child body, (slender natural child proportions, long legs for her age:1.2), round childish face, natural warm skin tone, (cute gentle face:1.2), (big clear grey eyes:1.1), small nose, small mouth"

SCENES = {
    "front": dict(
        season="spring",
        prompt=("(soft warm dusk light:1.2), (evening, sunset glow from the left:1.2), (gentle rim light:1.1), " + GIRL + ", "
                "(light pink knit cardigan with long sleeves:1.2), white blouse collar, (long pale green skirt reaching her ankles:1.5), white socks, brown shoes, "
                "(confident pose, hands on hips, elbows out:1.3), standing tall, chin a little up, full body, proud confident smile, closed mouth, looking at viewer, "
                + FG + "(knees up shot:1.1), "
                "scenery, end of a quiet alley in a small modern korean town, neighboring houses and walls on both sides, utility pole and wires, paved alley, " + SHOP + ", (two round white paper lanterns under the eaves:1.2), "
                "warm light glowing through the paper doors, (cherry blossom branches:1.1), falling petals, potted tulips by the deck, small black cat on the deck, "
                "(peach and soft gold dusk sky:1.1), " + STYLE),
        neg=", (blue sky:1.3), daytime, noon, night, dark",
        expr="proud confident smile, closed mouth"),
    "counter": dict(
        season="summer",
        prompt=("(warm lamp light inside:1.2), (cool blue summer dusk through the window:1.1), (soft light and shadow:1.1), summer evening, " + GIRL + ", "
                "(white short-sleeve blouse with a round collar:1.2), (dark green work apron with a pocket:1.2), "
                "(standing on a small step stool behind the wooden shop counter:1.2), (both hands placed firmly on the counter, leaning forward proudly:1.3), "
                "(bright warm welcoming smile:1.3), (head straight, facing forward:1.2), (looking straight at the viewer as if greeting a customer who just came in:1.3), upper body, cowboy shot, "
                "scenery, inside a cozy old wooden curiosity shop, cream plaster wall, wooden wainscot, wooden pillar, wall shelves with old jars, "
                "teacups, small wooden boxes and a brass clock, a hanging orange paper lamp glowing, (big wooden window on the right, summer dusk outside:1.1), "
                "glass wind chime, a few tiny glowing fireflies drifting inside, a small pale blue will-o-wisp sitting on the counter, "
                + STYLE),
        neg=", (outdoors:1.2), street, sky in background, night, dark, (sitting:1.2), (head tilt:1.3), looking away, looking up, (stiff expression:1.2), expressionless",
        expr="proud confident smile, closed mouth"),
    "night": dict(
        season="autumn",
        prompt=("(night:1.1), (deep blue night with warm lantern light:1.2), (soft glow:1.2), starry sky, " + GIRL + ", "
                "(yellow knit cardigan with long sleeves:1.2), white blouse collar, (long light blue skirt reaching her ankles:1.5), "
                "(holding a small glowing round paper lantern on a short stick in her raised right hand:1.4), (left hand relaxed at her side:1.1), "
                "(bright warm welcoming smile:1.3), (head straight, facing forward:1.2), (looking straight at the viewer as if greeting a customer who just came in:1.3), "
                + FG + "(standing on the stone path, full body:1.3), "
                "scenery, quiet alley at night, three-quarter view of the shop, " + SHOP + ", (the sliding doors half open with warm golden light inside:1.2), "
                "(gentle translucent spirits only she can see:1.2), (small pale blue will-o-wisps floating around:1.2), (a small translucent white fox spirit with a glowing tail sitting on the deck:1.2), "
                "red maple leaves falling, " + STYLE),
        neg=", (sitting:1.5), (sitting on the deck:1.4), bare legs, barefoot, (blue sky:1.2), daytime, (horror:1.3), scary, ghost face, skull, (pitch black:1.2), (many lanterns:1.2), (head tilt:1.3), looking away, looking up, (stiff expression:1.2), expressionless, smirk, (hand on hip:1.2)",
        expr="bright warm welcoming smile"),
    "snow": dict(
        season="winter",
        prompt=("(bright winter morning:1.2), (warm golden morning sunlight from the left:1.3), (long soft blue shadows on the snow:1.2), (rich warm wood colors:1.1), (light brown bob hair:1.3), " + GIRL + ", "
                "(red duffle coat with toggle buttons and long sleeves:1.2), (cream knit scarf:1.2), (long dark green skirt reaching her ankles:1.5), white tights, brown boots, "
                "(holding a tall straw broom upright beside her like a flag:1.3), (other hand on her hip:1.2), confident pose, chin up, proud confident smile, full body, looking at viewer, "
                + FG + "scenery, quiet snowy alley, neighboring houses, " + SHOP + ", (dark grey roof tiles:1.2), three-quarter view of the shop from the left, (snow on the roof, the deck and the ground:1.3), gently falling snow, "
                "(a small snowman next to her:1.2), swept path in the snow, warm light in the paper doors, bare tree with snow behind the shop, small black cat on the deck, "
                + STYLE),
        neg=", (green hair:1.5), (dark hair:1.3), (green roof:1.3), (flat colors:1.3), (plain white walls:1.2), empty, (all blue:1.2), (bamboo:1.4), bamboo plants, banner, flag, night, dark, sunset, (orange sky:1.2), (red leaves:1.2), autumn leaves",
        expr="proud confident smile, closed mouth"),
}

# [조정값] 도깨비불(1920×1080). night는 장면 안에 이미 있으므로 적게
WISPS = {"front": [(300, 560, 20), (1180, 300, 16), (460, 330, 13)],
         "counter": [(1150, 560, 16), (240, 320, 14)],
         "night": [(1180, 420, 18), (520, 200, 14)],
         "snow": [(1260, 560, 18), (240, 480, 14)]}


def _sky(d, top, bottom, k_end=420):
    for y in range(H):
        k = min(1.0, y / k_end)
        d.line([(0, y), (W, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * k) for i in range(3)))


def _paste(img, box, scale, at_x, base_y, flip=False):
    """삼면도 칸을 잘라 흰 바탕을 빼고 붙인다. at_x=가운데, base_y=삼면도 땅(900)이 올 자리."""
    ref = Image.open(SHEET).convert("RGB").crop(box)
    if flip:
        ref = ref.transpose(Image.FLIP_LEFT_RIGHT)
    w, h = int(ref.width * scale), int(ref.height * scale)
    ref = ref.resize((w, h), Image.LANCZOS)
    m = Image.eval(ref.convert("L"), lambda v: 255 if v < 240 else 0).filter(ImageFilter.MaxFilter(3))
    top = int(base_y - (900 - box[1]) * scale)
    img.paste(ref, (int(at_x - w / 2), top), m)
    return top


def _girl(d, cx, top, hgt, pose, top_col, skirt_col):
    """아이 윤곽. hgt=전신 키(px). pose: hips / counter / lantern / broom"""
    head = hgt * 0.185          # [조정값] 12-11: 0.21은 머리가 크고 몸이 눌려 보였다(9세 약 5.5등신)
    hw = head * 0.5
    d.ellipse([cx - hw * 1.05, top, cx + hw * 1.05, top + head * 1.02], fill=HAIR)
    d.ellipse([cx - hw * 0.75, top + head * 0.28, cx + hw * 0.75, top + head * 0.98], fill=SKIN)
    sh = top + head * 1.05                        # 어깨
    waist = top + hgt * 0.5
    foot = top + hgt
    sw = hgt * 0.11             # [조정값] 어깨 반폭
    d.polygon([(cx - sw, sh), (cx + sw, sh), (cx + sw * 1.08, waist), (cx - sw * 1.08, waist)], fill=top_col)
    if pose != "counter":
        # 12-11: 치마를 발등까지(양말 띠가 보이면 종아리가 드러난 중간 길이로 그려졌다)
        d.polygon([(cx - sw * 1.04, waist - 4), (cx + sw * 1.04, waist - 4), (cx + sw * 1.45, foot - hgt * 0.025), (cx - sw * 1.45, foot - hgt * 0.025)], fill=skirt_col)
        for s in (-1, 1):
            d.ellipse([cx + s * sw * 0.55 - hgt * 0.045, foot - hgt * 0.04, cx + s * sw * 0.55 + hgt * 0.045, foot], fill=(120, 80, 60))
    aw = int(hgt * 0.055)
    hip = (sw * 0.98, waist - hgt * 0.02)

    def hand(x, y):
        d.ellipse([x - aw * 0.6, y - aw * 0.6, x + aw * 0.6, y + aw * 0.6], fill=SKIN)

    def on_hip(s):
        d.line([(cx + s * sw, sh + aw * 0.5), (cx + s * sw * 1.9, sh + hgt * 0.14), (cx + s * hip[0], hip[1])], fill=top_col, width=aw, joint="curve")
        hand(cx + s * hip[0], hip[1])

    if pose == "hips":
        on_hip(-1); on_hip(1)
    elif pose == "counter":
        for s in (-1, 1):
            hx, hy = cx + s * sw * 1.5, waist + hgt * 0.02
            d.line([(cx + s * sw, sh + aw * 0.5), (cx + s * sw * 1.6, sh + hgt * 0.15), (hx, hy)], fill=top_col, width=aw, joint="curve")
            hand(hx, hy)
    elif pose == "lantern":
        on_hip(-1)
        lx, ly = cx + sw * 2.4, top - head * 0.1
        d.line([(cx + sw, sh + aw * 0.5), (cx + sw * 2.0, sh - hgt * 0.02), (lx, ly + head * 0.3)], fill=top_col, width=aw, joint="curve")
        hand(lx, ly + head * 0.3)
        d.line([(lx, ly + head * 0.3), (lx, ly + head * 0.55)], fill=(90, 60, 40), width=3)
        d.ellipse([lx - head * 0.42, ly + head * 0.55, lx + head * 0.42, ly + head * 1.35], fill=(255, 226, 150), outline=(200, 120, 60), width=3)
    elif pose == "broom":
        on_hip(-1)
        bx = cx + sw * 2.3
        d.line([(bx, top - head * 0.4), (bx, foot - hgt * 0.12)], fill=(200, 170, 100), width=max(4, aw // 2))
        d.polygon([(bx - hgt * 0.05, foot - hgt * 0.14), (bx + hgt * 0.05, foot - hgt * 0.14), (bx + hgt * 0.09, foot), (bx - hgt * 0.09, foot)], fill=(196, 160, 90))
        d.line([(cx + sw, sh + aw * 0.5), (cx + sw * 1.9, sh + hgt * 0.12), (bx, sh + hgt * 0.06)], fill=top_col, width=aw, joint="curve")
        hand(bx, sh + hgt * 0.06)


# [조정값] 12-11 다시 그리기: 딸 자리(밑그림 1344×768 기준 가운데 x, 머리 위 y, 전신 키). 화면 앞쪽에 크게(예전 키 아트처럼 그림 높이의 2/5 이상)
GIRL_AT = {"front": (560, 262, 470), "counter": (470, 236, 470), "night": (540, 250, 440), "snow": (470, 280, 470)}
# [조정값] 12-11 2차: 가게는 밑그림부터 삼면도 칸을 그대로 붙인다(칸, 배율, 가운데 x, 땅 y — 밑그림 1344×768 기준).
#   다 그린 뒤 shopfix가 같은 자리에 삼면도를 다시 얹어 모양을 되돌린다
SHOP_AT = {"front": (FRONT_BOX, 62 / SHEET_S, 500, 520), "night": (TQ_BOX, 80 / SHEET_S, 430, 560)}
# [조정값] 그려진 얼굴이 밑그림 자리와 다를 때 (장면, 시드): (가운데 x, y, 머리 반지름), 밑그림 1344×768 기준
FACE_AT = {("counter", 24): (470, 232, 64)}
# 삼면도 색(06-art.md 2026-12-10 확정 팔레트)
ROOF, PLASTER, PLANK, POST, LANTERN, DECK = (74, 69, 63), (212, 200, 179), (122, 71, 16), (120, 74, 13), (253, 250, 212), (75, 46, 0)
PAPER = (250, 222, 172)


def _shop(d, cx, gy, s, side=1, depth=0.0, lit=PAPER, open_doors=False):
    """실제 크기 가게(폭 7.2m·문 2m·처마 3.2m·용마루 5m)를 원근 있는 3/4로 그린다.
    cx=정면 가운데, gy=땅, s=1m 픽셀, side=옆벽이 보이는 쪽(1 오른쪽, -1 왼쪽), depth=옆벽 너비(px)"""
    X = lambda m: cx + m * s
    Y = lambda m: gy - m * s
    rise = depth * 0.18                                   # 옆벽이 멀어지며 조금 위로(소실점 쪽)
    ex = X(3.6 * side)
    if depth:
        far = ex + depth * side
        d.polygon([(ex, Y(0)), (far, Y(0) - rise), (far, Y(3.2) - rise * 0.6), (ex, Y(3.2))], fill=PLASTER)
        d.polygon([(ex, Y(0)), (far, Y(0) - rise), (far, Y(2.3) - rise * 0.8), (ex, Y(2.3))], fill=PLANK)
        for k in range(1, 8):
            x = ex + depth * side * k / 8
            d.line([(x, Y(0) - rise * k / 8), (x, Y(2.3) - rise * 0.8 * k / 8)], fill=(90, 50, 10), width=2)
        wx0, wx1 = ex + depth * side * 0.3, ex + depth * side * 0.7      # 옆 창
        d.polygon([(wx0, Y(1.9) - rise * 0.3), (wx1, Y(1.9) - rise * 0.7), (wx1, Y(1.0) - rise * 0.7), (wx0, Y(1.0) - rise * 0.3)], fill=lit, outline=POST)
        d.line([((wx0 + wx1) / 2, Y(1.9) - rise * 0.5), ((wx0 + wx1) / 2, Y(1.0) - rise * 0.5)], fill=POST, width=3)
        d.polygon([(X(4.2 * side), Y(3.2)), (far + 0.6 * s * side, Y(3.2) - rise * 0.6), (far, Y(5.0) - rise * 0.4), (X(3.0 * side), Y(5.0))], fill=(96, 90, 84))
    # 정면 벽: 위 회벽, 아래 판자
    d.rectangle([X(-3.6), Y(3.2), X(3.6), Y(0)], fill=PLASTER)
    d.rectangle([X(-3.6), Y(2.3), X(3.6), Y(0)], fill=PLANK)
    for k in range(-17, 18):
        d.line([(X(k * 0.2), Y(2.3)), (X(k * 0.2), Y(0.3))], fill=(92, 52, 10), width=2)
    for m in (-3.6, -1.9, 1.9, 3.6):
        d.rectangle([X(m) - s * 0.09, Y(3.2), X(m) + s * 0.09, Y(0)], fill=POST)
    d.rectangle([X(-3.6), Y(2.35), X(3.6), Y(2.1)], fill=POST)                     # 문 위 가로대
    # 미닫이문 4짝: 위 창살 종이(불빛), 아래 나무판
    for i in range(4):
        x0, x1 = X(-1.8 + i * 0.9) + 2, X(-0.9 + i * 0.9) - 2
        if open_doors and i in (1, 2):
            d.rectangle([x0, Y(2.05), x1, Y(0.3)], fill=(255, 214, 140))
            continue
        d.rectangle([x0, Y(2.05), x1, Y(0.3)], fill=POST)
        d.rectangle([x0 + s * 0.06, Y(1.95), x1 - s * 0.06, Y(0.85)], fill=lit)
        for r in range(1, 4):
            yy = Y(1.95) + (Y(0.85) - Y(1.95)) * r / 4
            d.line([(x0 + s * 0.06, yy), (x1 - s * 0.06, yy)], fill=POST, width=2)
        d.line([((x0 + x1) / 2, Y(1.95)), ((x0 + x1) / 2, Y(0.85))], fill=POST, width=2)
    for m in (-2.75, 2.75):                                                         # 양옆 창
        d.rectangle([X(m - 0.5), Y(1.8), X(m + 0.5), Y(1.0)], fill=lit, outline=POST, width=3)
        d.line([(X(m), Y(1.8)), (X(m), Y(1.0))], fill=POST, width=3)
    # 지붕(처마 3.2m, 용마루 5m, 처마 내밀기 0.6m)
    d.polygon([(X(-4.2), Y(3.2)), (X(4.2), Y(3.2)), (X(3.0), Y(5.0)), (X(-3.0), Y(5.0))], fill=ROOF)
    for k in range(-20, 21):
        d.line([(X(k * 0.2), Y(3.2)), (X(k * 0.145), Y(5.0))], fill=(56, 52, 48), width=2)
    d.rectangle([X(-4.25), Y(3.28), X(4.25), Y(3.12)], fill=(60, 56, 52))
    # 툇마루(0.3m)
    d.rectangle([X(-3.9), Y(0.3), X(3.9), Y(0)], fill=DECK)
    d.line([(X(-3.9), Y(0.3)), (X(3.9), Y(0.3))], fill=(110, 72, 30), width=3)
    # 처마 등 2개
    for m in (-2.9, 2.9):
        d.line([(X(m), Y(3.12)), (X(m), Y(3.0))], fill=(60, 40, 20), width=2)
        d.ellipse([X(m) - s * 0.2, Y(3.0), X(m) + s * 0.2, Y(2.45)], fill=LANTERN, outline=(200, 150, 80), width=2)


def _alley(d, horizon, gy, wall=(214, 196, 178), ground=(206, 196, 186), lines=(176, 168, 160)):
    """예전 키 아트의 골목 원근: 양옆 이웃집 벽, 바닥 보도블록 줄(가운데 소실점)."""
    vx = 560
    for side in (1, -1):
        X = (lambda x: x) if side == 1 else (lambda x: W - x)
        edge = 200 if side == 1 else 300
        d.polygon([(X(0), 120), (X(edge), gy - 330), (X(edge), gy), (X(0), H)], fill=wall)
        d.polygon([(X(0), 96), (X(edge + 12), gy - 342), (X(edge + 12), gy - 328), (X(0), 124)], fill=(110, 96, 100))
        for wy in (0.35, 0.6):
            ya, yb = 120 + (H - 120) * wy, gy - 330 + 330 * wy
            d.polygon([(X(edge * 0.25), ya * 0.8 + yb * 0.2 - 40), (X(edge * 0.75), ya * 0.4 + yb * 0.6 - 30),
                       (X(edge * 0.75), ya * 0.4 + yb * 0.6 + 40), (X(edge * 0.25), ya * 0.8 + yb * 0.2 + 50)], fill=(240, 214, 170), outline=(120, 90, 70))
    d.polygon([(0, H), (200, gy), (W - 300, gy), (W, H)], fill=ground)
    for k in range(1, 6):
        y = gy + (H - gy) * (k / 6) ** 1.4
        d.line([(0, y), (W, y)], fill=lines, width=2)
    for x in range(-800, W + 800, 140):
        d.line([(vx + (x - vx) * 0.3, gy), (x, H)], fill=lines, width=2)


def _pole(d, x, top, bottom):
    d.rectangle([x - 9, top, x + 9, bottom], fill=(150, 130, 120))
    d.line([(x, top + 40), (0, top + 10)], fill=(90, 80, 80), width=3)
    d.line([(x, top + 60), (W, top + 110)], fill=(90, 80, 80), width=3)


def guide(scene):
    img = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(img)
    gx, gtop, ghgt = GIRL_AT[scene]
    if scene == "front":
        # 봄 저녁 골목 끝 가게. 가게는 뒤(1m = 62px), 딸은 앞(전신 470px)
        _sky(d, (226, 200, 214), (250, 222, 190), 380)
        _alley(d, 300, 520)
        _pole(d, 1010, 60, 560)
        for (ex, ey, rx, ry) in [(930, 170, 110, 70), (1010, 110, 90, 60), (860, 120, 70, 50)]:   # 벚나무(가게 오른쪽 뒤)
            d.ellipse([ex - rx, ey - ry, ex + rx, ey + ry], fill=(246, 200, 214), outline=(216, 170, 184), width=3)
        d.line([(900, 520), (920, 220)], fill=(110, 80, 70), width=12)
        _paste(img, *SHOP_AT["front"])
        d.ellipse([300, 486, 336, 512], fill=(40, 40, 46)); d.ellipse([322, 470, 344, 492], fill=(40, 40, 46))   # 툇마루 검은 고양이
        for px_ in (250, 720):    # 화분(튤립)
            d.polygon([(px_, 520), (px_ + 44, 520), (px_ + 38, 484), (px_ + 6, 484)], fill=(196, 120, 80))
            d.ellipse([px_ - 6, 440, px_ + 50, 490], fill=(140, 170, 110))
        _girl(d, gx, gtop, ghgt, "hips", (240, 196, 206), (196, 220, 190))
    elif scene == "counter":
        bg = Image.open(ROOT / "art-source" / "export" / "bg_shop_dusk.png").convert("RGB").resize((W, int(W * 1080 / 1920)), Image.LANCZOS)
        img.paste(bg, (0, 0))
        d.rectangle([0, 756, W, H], fill=(120, 80, 50))
        for sx, sy in [(80, 170), (210, 170), (330, 175), (100, 285), (250, 280)]:      # 선반 위 항아리·상자
            d.ellipse([sx, sy - 50, sx + 60, sy + 4], fill=(150, 170, 160), outline=(90, 70, 50), width=3)
        d.rectangle([700, 210, 770, 300], fill=(190, 150, 80), outline=(90, 60, 40), width=3)   # 놋 시계(기둥 오른쪽 벽)
        d.ellipse([712, 222, 758, 268], fill=(246, 236, 210))
        _girl(d, gx, gtop, ghgt, "counter", (246, 246, 246), (60, 110, 80))
        d.polygon([(gx - 50, 340), (gx + 50, 340), (gx + 60, 560), (gx - 60, 560)], fill=(60, 110, 80))   # 앞치마
        d.rectangle([0, 540, 980, H], fill=(140, 92, 56))           # 카운터(앞)
        d.rectangle([0, 530, 990, 560], fill=(170, 116, 72))        # 카운터 윗면
        for x in range(60, 980, 120):
            d.line([(x, 570), (x, H)], fill=(110, 72, 44), width=3)
        d.ellipse([700, 480, 750, 534], fill=(190, 220, 246))       # 카운터 위 도깨비불
        d.rectangle([220, 488, 300, 532], fill=(230, 220, 200), outline=(120, 90, 60), width=3)   # 장부
    elif scene == "night":
        # 가을 밤. 문이 반쯤 열린 가게를 비스듬히(1m = 80px), 딸은 무릎 위까지 크게
        _sky(d, (34, 42, 84), (64, 66, 116), 320)
        for (sx, sy) in [(120, 60), (260, 120), (720, 50), (900, 140), (620, 160), (1080, 80)]:
            d.ellipse([sx - 3, sy - 3, sx + 3, sy + 3], fill=(230, 230, 250))
        _alley(d, 300, 560, wall=(70, 66, 96), ground=(84, 76, 92), lines=(64, 58, 74))
        _paste(img, *SHOP_AT["night"])      # 3/4 칸에는 오른쪽 뒤 단풍나무가 함께 있다
        d.ellipse([140, 470, 260, 560], fill=(230, 240, 250))        # 여우 정령(툇마루에 앉은 모양)
        d.ellipse([180, 420, 250, 486], fill=(230, 240, 250))
        d.polygon([(188, 430), (196, 396), (212, 426)], fill=(230, 240, 250)); d.polygon([(222, 424), (236, 392), (244, 430)], fill=(230, 240, 250))
        d.ellipse([90, 520, 180, 566], fill=(200, 230, 250))         # 꼬리
        for (wx, wy, r) in [(840, 260, 22), (120, 300, 18), (760, 480, 16)]:
            d.ellipse([wx - r, wy - r, wx + r, wy + r], fill=(170, 210, 250))
        _girl(d, gx, gtop, ghgt, "lantern", (240, 200, 90), (176, 206, 236))
    elif scene == "snow":
        # 겨울 아침 첫눈. 가게를 왼쪽에서 비스듬히(1m = 66px), 딸은 앞, 눈사람은 딸 오른쪽
        _sky(d, (176, 200, 232), (252, 226, 196), 400)
        _alley(d, 300, 540, wall=(214, 200, 184), ground=(240, 242, 248), lines=(214, 218, 228))
        d.line([(960, 540), (950, 170)], fill=(120, 100, 90), width=12)   # 눈 덮인 빈 나무
        for a, b in [((952, 300), (1030, 210)), ((954, 380), (880, 280)), ((951, 240), (1000, 150))]:
            d.line([a, b], fill=(120, 100, 90), width=6)
        _shop(d, 560, 540, 66, side=-1, depth=120)
        X = lambda m: 560 + m * 66
        Y = lambda m: 540 - m * 66
        d.polygon([(X(-4.2), Y(3.2) + 4), (X(4.2), Y(3.2) + 4), (X(3.0), Y(5.0) + 6), (X(-3.0), Y(5.0) + 6)], outline=None, fill=None)
        d.polygon([(X(-3.1), Y(4.9)), (X(3.1), Y(4.9)), (X(3.4), Y(4.4)), (X(-3.4), Y(4.4))], fill=(248, 250, 254))   # 지붕 눈
        d.rectangle([X(-3.9), Y(0.34), X(3.9), Y(0.26)], fill=(248, 250, 254))                                     # 툇마루 눈
        _girl(d, gx, gtop, ghgt, "broom", (200, 70, 60), (70, 110, 80))
        d.ellipse([700, 630, 810, 740], fill=(250, 250, 252), outline=(200, 206, 220), width=3)   # 눈사람
        d.ellipse([718, 566, 792, 640], fill=(250, 250, 252), outline=(200, 206, 220), width=3)
    img = img.filter(ImageFilter.GaussianBlur(1))
    out = c.CAND / f"_tcon_guide_{scene}.png"
    img.save(out)
    return out


def neg(scene):
    return BASE_NEG + SCENES[scene]["neg"]


def draw(scene, seed):
    g = guide(scene)
    wf = c.base_wf(f"tcon_{scene}", seed, SCENES[scene]["prompt"], W, H, neg(scene))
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
    wf = t.with_lora(wf, WHO, tr.STRENGTH)
    out = c.CAND / f"tcon_{scene}_{seed}.png"
    Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)
    return out


def _i2i(src_img, scene, seed, dn, prefix, p=None, mask=None):
    tr.NEG = neg(scene)   # 같은 다듬기 함수를 장면별 금지어로
    return tr.img2img(src_img, SCENES[scene]["season"], seed, dn, prefix, p or SCENES[scene]["prompt"], mask)


def hires(scene, seed):
    src = Image.open(c.CAND / f"tcon_{scene}_{seed}.png").convert("RGB").resize((HW, HH), Image.LANCZOS)
    out = c.CAND / f"tcon_{scene}_{seed}_hi.png"
    _i2i(src, scene, seed, tr.HIRES_DN, f"tcon_hi_{scene}").save(out)
    print(out)


def face(scene, seed, fseed=None):
    img = Image.open(c.CAND / f"tcon_{scene}_{seed}_hi.png").convert("RGB")
    sx, sy = HW / W, HH / H
    gx, gtop, ghgt = GIRL_AT[scene]
    head = ghgt * 0.21
    fx0, fy0, r = FACE_AT.get((scene, seed), (gx, gtop + head * 0.62, head * 0.8))   # [조정값] 머리 칸에서 얼굴 자리
    fx, fy, half = int(fx0 * sx), int(fy0 * sy), int(r * sx * 1.15)
    area = (fx - half, fy - half, fx + half, fy + half)
    zw = (area[2] - area[0]) * tr.FACE_ZOOM // 8 * 8
    big = img.crop(area).resize((zw, zw), Image.LANCZOS)
    mask = Image.new("L", (zw, zw), 0)
    rr = zw / 2
    ImageDraw.Draw(mask).ellipse([rr - rr * 0.5, rr - rr * 0.30, rr + rr * 0.5, rr + rr * 0.62], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(zw / 40))
    p = ("portrait, face focus, " + f"{t.TRIGGER[WHO]}, {t.LOOK[WHO]}, 9 years old child, round childish face, "
         "(cute gentle face:1.3), (big clear grey eyes with soft highlights:1.2), symmetrical eyes, small nose, small closed-mouth smile, "
         "(very light blush:0.8), " + SCENES[scene]["expr"] + ", soft cel shading, brown outlines")
    gen = _i2i(big, scene, fseed or seed, tr.FACE_DN, f"tcon_face_{scene}", p, mask)
    big.paste(gen, (0, 0), mask)
    img.paste(big.resize((area[2] - area[0], area[3] - area[1]), Image.LANCZOS), area[:2])
    out = c.CAND / f"tcon_{scene}_{seed}_face.png"
    img.save(out)
    print(out)


# ── 12-11 2차(사용자: "건물이 너무 달라"): 다 그린 그림에서 딸을 오려 두고, 가게 자리에 삼면도 정면을 실제 비율로 붙인 뒤
#    가게 둘레만 낮게 다시 그려 빛·계절을 입히고, 오려 둔 딸을 다시 얹는다. 가게 모양은 삼면도 그대로 남는다.
COMFY_PY = r"D:\Utill\ComfyUI_windows_portable\python_embeded\python.exe"
SHOP_DN = float(os.environ.get("TC_SDN", "0.72"))   # [조정값] 붙인 가게를 다시 그리는 정도. 윤곽선(Canny)으로 모양을 붙잡으니 조금 높여도 된다
SHOP_CANNY = 0.8                                     # [조정값] 가게 윤곽을 붙잡는 세기
# [조정값] (장면, 시드): 가게 정면 가운데 x, 땅(툇마루 바닥) y, 1m 픽셀(1920×1088 기준), 딸 오릴 칸, 손으로 더할 칸(빗자루처럼 가는 것)
SHOPFIX = {
    # 가을 51: 들어 올린 등불·팔과 왼쪽 여우 정령이 가게 앞에 있다
    # 3/4 칸은 단풍나무가 가게 옆벽에 겹쳐 가지가 남고 전체가 금빛으로 떠서, 정면 칸을 쓴다
    ("night", 51): dict(box=FRONT_BOX, cx=614, gy=790, mpx=100,
                       cuts=[(600, 0, 1060, 1088), (110, 520, 450, 830)],
                       light="(night:1.3), dark blue night, moonlight, dark grey roof, (soft warm light behind the paper doors:1.1), two small round paper lanterns glowing"),
    # 가을 61(12-11 3차, 사용자: "가을도 여름처럼 표정이 굳어 있다"): 웃으며 정면 손님에게 손을 흔든다. 등불은 머리 위에 떠 있다
    ("night", 61): dict(box=FRONT_BOX, cx=650, gy=875, mpx=110,
                       cuts=[(600, 110, 1070, 1088), (130, 540, 390, 900)],
                       polys=[[(286, 792), (344, 792), (344, 886), (286, 886)]],   # 여우가 앉은 돌기둥
                       light="(night:1.3), dark blue night, moonlight, dark grey roof, (soft warm light behind the paper doors:1.1), two small round paper lanterns glowing"),
    ("snow", 41): dict(cx=770, gy=765, mpx=104, cut=(340, 290, 1000, 1088),
                      polys=[[(864, 346), (880, 346), (880, 890), (864, 890)], [(845, 880), (900, 880), (975, 1075), (800, 1075)]],
                      snow=True,
                      light="(bright winter morning:1.2), (warm golden morning sunlight from the left:1.2), (thick white snow on the roof:1.3), snow on the deck"),
}


def _masked_cn(img, mask, prompt, negp, seed, prefix):
    """마스크 안만 다시 그리되, 그 그림 자체의 윤곽선(Canny)으로 모양을 붙잡는다."""
    w, h = img.size
    ip, mp = c.CAND / f"_{prefix}_in.png", c.CAND / f"_{prefix}_mask.png"
    img.save(ip); mask.convert("RGB").save(mp)
    wf = c.base_wf(prefix, seed, prompt, w, h, negp)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(ip)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": c.CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": SHOP_CANNY, "start_percent": 0.0, "end_percent": 0.8, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["11"] = {"class_type": "LoadImage", "inputs": {"image": upload(mp)}}
    wf["12"] = {"class_type": "ImageToMask", "inputs": {"image": ["11", 0], "channel": "red"}}
    wf["13"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["10", 0], "mask": ["12", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["13", 0]
    wf["15"]["inputs"]["denoise"] = SHOP_DN
    wf = t.with_lora(wf, WHO, tr.STRENGTH)
    return Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB")


SHOP_LIGHT = {   # [조정값] 가게만 다시 그릴 때의 빛
    "front": "(soft warm dusk light:1.2), sunset glow, (two round paper lanterns glowing:1.2), warm light glowing through the paper doors",
    "night": "(night:1.2), deep blue night, (warm golden light glowing through the paper doors:1.3), (round paper lanterns glowing:1.2), red maple tree",
}


def _cutout(src, box, out):
    """ComfyUI 쪽 파이썬의 rembg로 칸 안의 인물을 오린다(투명 PNG, 원본 크기 캔버스)."""
    import subprocess
    code = ("import sys;from rembg import remove,new_session;from PIL import Image;"
            "im=Image.open(sys.argv[1]).convert('RGB');b=tuple(int(v) for v in sys.argv[3].split(','));"
            "c=remove(im.crop(b),session=new_session('u2net'));o=Image.new('RGBA',im.size,(0,0,0,0));o.paste(c,b[:2]);o.save(sys.argv[2])")
    subprocess.run([COMFY_PY, "-I", "-c", code, str(src), str(out), ",".join(map(str, box))], check=True)
    return Image.open(out).convert("RGBA")


def shopfix(scene, seed):
    f = SHOPFIX.get((scene, seed))
    if f is None:                      # 밑그림에 붙인 자리 그대로(1344×768 → 1920×1088)
        box, k0, gx0, gy0 = SHOP_AT[scene]
        sx, sy = HW / W, HH / H
        cx, top, hgt = GIRL_AT[scene]
        f = dict(box=box, cx=gx0 * sx, gy=gy0 * sy, mpx=k0 * SHEET_S * sx, light=SHOP_LIGHT[scene],
                 cut=(int(max(0, (cx - hgt * 0.55) * sx)), int(max(0, (top - 30) * sy)), int(min(HW, (cx + hgt * 0.62) * sx)), HH))
    box = f.get("box", FRONT_BOX)
    src = c.CAND / f"tcon_{scene}_{seed}_hi.png"
    img = Image.open(src).convert("RGB")
    alpha = Image.new("L", img.size, 0)
    for i, bx in enumerate(f.get("cuts") or [f["cut"]]):     # 딸 말고도 가게 앞에 선 것(정령 등)은 칸을 더 준다
        a_ = _cutout(src, bx, c.CAND / f"_tcon_cut_{scene}_{i}.png").split()[3]
        alpha = ImageChops.lighter(alpha, a_)
    ad = ImageDraw.Draw(alpha)
    for poly in f.get("polys", []):
        ad.polygon(poly, fill=255)
    # 삼면도 정면을 실제 비율로
    k = f["mpx"] / SHEET_S
    ref = Image.open(SHEET).convert("RGB").crop(box)
    ref = ref.resize((int(ref.width * k), int(ref.height * k)), Image.LANCZOS)
    m = Image.eval(ref.convert("L"), lambda v: 255 if v < 240 else 0).filter(ImageFilter.MaxFilter(3))
    if box == TQ_BOX:     # 3/4 칸의 단풍나무(시트 가장자리에서 잘림)는 붙이지 않고 그려진 나무를 남긴다
        rp, mp_ = ref.load(), m.load()
        for yy in range(ref.height):
            for xx in range(ref.width):
                r_, g_, b_ = rp[xx, yy]
                if r_ > 140 and r_ > g_ * 1.5 and r_ > b_ * 1.5:
                    mp_[xx, yy] = 0
        m = m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    x0, y0 = int(f["cx"] - ref.width / 2), int(f["gy"] - (900 - box[1]) * k)
    img.paste(ref, (x0, y0), m)
    if f.get("snow"):     # 지붕 윗부분에 얇은 눈 띠, 툇마루에 눈(다시 그리기가 다듬는다)
        d = ImageDraw.Draw(img)
        roof_top, eave = y0 + int((482 - FRONT_BOX[1]) * k), y0 + int((640 - FRONT_BOX[1]) * k)
        band = (eave - roof_top) * 0.2
        L, R = x0 + int(ref.width * 0.1), x0 + int(ref.width * 0.9)    # 지붕 윗면 안쪽만(양끝은 둥글게)
        d.rounded_rectangle([L, roof_top + 2, R, roof_top + band], radius=int(band / 2), fill=(244, 246, 252))
        for i in range(L + 10, R - 50, 44):
            d.ellipse([i, roof_top + band - 12, i + 44, roof_top + band + 12], fill=(244, 246, 252))
        d.rectangle([x0 + 10, f["gy"] - 0.32 * f["mpx"], x0 + ref.width - 10, f["gy"] - 0.26 * f["mpx"]], fill=(246, 248, 252))
    full = Image.new("L", img.size, 0)
    full.paste(m, (x0, y0))
    mask = full.filter(ImageFilter.MaxFilter(25)).filter(ImageFilter.GaussianBlur(10))
    p = "scenery, no humans, " + SHOP + ", " + f["light"] + ", " + STYLE
    gen = _masked_cn(img, mask, p, neg(scene) + ", (1girl:1.3), person, child", seed, f"tcon_shop_{scene}")
    img = Image.composite(gen, img, mask).convert("RGBA")
    girl_src = Image.open(src).convert("RGBA")
    girl_src.putalpha(alpha)
    img.alpha_composite(girl_src)
    out = c.CAND / f"tcon_{scene}_{seed}_shop.png"
    img.convert("RGB").save(out)
    print(out)
    return out


# [조정값] 치마가 종아리에서 끝난 그림을 발목까지 늘인다(장면, 시드): 단 왼·오른 x, 단 y, 새 단 왼·오른 x, 새 단 y (1920×1088 기준)
#   12-11: 치마 색으로 늘인 자리를 칠하고, 그 둘레만 다리·양말을 막은 채 다시 그린다
SKIRT_FIX = {("front", 52): (690, 902, 906, 680, 916, 985)}
SKIRT_DN = 0.62   # [조정값]


def skirt(scene, seed):
    src = c.CAND / f"tcon_{scene}_{seed}_shop.png"
    img = Image.open(src).convert("RGB")
    l0, y0, r0, l1, r1, y1 = SKIRT_FIX[(scene, seed)]
    col = img.getpixel(((l0 + r0) // 2 - 12, y0 - 30))
    d = ImageDraw.Draw(img)
    d.polygon([(l0, y0 - 4), (r0, y0 - 4), (r1, y1), (l1, y1)], fill=col)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon([(l0 - 16, y0 - 50), (r0 + 16, y0 - 50), (r1 + 16, y1 + 6), (l1 - 16, y1 + 6)], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(5))
    p = ("(pale green long pleated skirt reaching the ankles:1.5), skirt hem just above brown loafers, (legs hidden by the skirt:1.3), soft cel shading, brown outlines")
    tr.NEG = neg(scene) + ", (legs:1.4), (socks:1.4), (calves:1.4), knees, skin"
    gen = tr.img2img(img, SCENES[scene]["season"], seed, SKIRT_DN, f"tcon_skirt_{scene}", p, mask)
    Image.composite(gen, img, mask).save(src)
    print(src, col)


# ── 12-11 4차(사용자: "가게 모양은 같은데 배경이 너무 달라졌다. 이럴 거면 가게를 특정할 수 없게"):
#    삼면도를 붙이지 않고, 자연스럽게 그려진 그림(_hi)에서 딸·정령·눈사람만 또렷이 두고 뒤(가게·골목)를 흐리게 한다(얕은 피사계 심도).
#    가게는 '저녁 불빛 새는 기와집' 정도로만 읽히고 창살·문 모양은 알아볼 수 없다.
BOKEH_R = 7          # [조정값] 뒤 흐림 반지름(1920 기준 픽셀)
BOKEH_FEET = 0.35    # [조정값] 발밑 땅은 이만큼만 흐리게(0=또렷, 1=뒤와 같음). 딸이 땅에 붙어 보이게
BOKEH = {   # [조정값] (장면, 시드): 또렷이 남길 칸(rembg로 오림), 손으로 더할 칸, 발 y
    ("front", 54): dict(cuts=[(600, 360, 1050, 1088)], feet=1035,
                        dark=[(930, 820, 1040, 960)],
                        polys=[[(965, 868), (972, 843), (990, 862)], [(998, 860), (1019, 841), (1021, 870)]]),   # 고양이 귀(안쪽이 밝아 어두운 픽셀로 안 잡힘)   # rembg가 놓치는 검은 고양이 머리: 칸 안의 어두운 픽셀을 그대로 남긴다
    ("night", 61): dict(cuts=[(600, 110, 1070, 1088), (130, 540, 390, 900)],
                        polys=[[(286, 792), (344, 792), (344, 886), (286, 886)]], feet=1060),
    ("snow", 41): dict(cuts=[(340, 290, 1000, 1088)],
                       polys=SHOPFIX[("snow", 41)]["polys"], feet=1075),
}


def bokeh(scene, seed):
    f = BOKEH[(scene, seed)]
    src = c.CAND / f"tcon_{scene}_{seed}_hi.png"
    img = Image.open(src).convert("RGB")
    alpha = Image.new("L", img.size, 0)
    for i, bx in enumerate(f["cuts"]):
        alpha = ImageChops.lighter(alpha, _cutout(src, bx, c.CAND / f"_tcon_bcut_{scene}_{i}.png").split()[3])
    ad = ImageDraw.Draw(alpha)
    for poly in f.get("polys", []):
        ad.polygon(poly, fill=255)
    blur = img.filter(ImageFilter.GaussianBlur(BOKEH_R))
    # 위(먼 곳)는 다 흐리게, 발밑으로 올수록 BOKEH_FEET 만큼만
    w, h = img.size
    top, feet = int(h * 0.55), f["feet"]
    grad = Image.new("L", (1, h))
    for y in range(h):
        t = 1.0 if y <= top else max(0.0, 1 - (1 - BOKEH_FEET) * min(1.0, (y - top) / max(1, feet - top)))
        grad.putpixel((0, y), int(255 * t))
    grad = grad.resize((w, h))
    bg = Image.composite(blur, img, grad)
    keep = alpha.filter(ImageFilter.GaussianBlur(1.5))
    out = c.CAND / f"tcon_{scene}_{seed}_bokeh.png"
    Image.composite(img, bg, keep).save(out)
    print(out)
    return out


# ── 12-11 5차(사용자: "가게 모양을 안 보이게가 아니라, 가게가 없는 다른 배경으로 바꾸자"):
#    확인받은 딸(표정·비율)은 그대로 오려 두고, 그 밖을 가게 없는 계절 배경으로 새로 그린다.
#    1344×768에서 딸 밖을 처음부터(다시 그리기 1.0) 그리고 → 1920으로 키워 다듬은 뒤 → 원래 딸을 다시 얹는다.
REBG = {   # [조정값] 장면별 새 배경(가게 없음). 딸 오리는 칸은 BOKEH와 같다
    "front": ("(spring dusk:1.2), (warm peach and soft gold dusk sky:1.4), (warm orange evening light:1.3), (pale pink cherry blossoms:1.2), "
              "scenery, (narrow riverside footpath of pale stone lined with cherry blossom trees in full bloom:1.3), cherry blossom branches overhead, falling petals, "
              "petals on the paved path, low stone railing along the river, calm river reflecting the sky, small town far away across the river"),
    "night": ("(night:1.2), (deep blue starry sky:1.2), (warm lantern light:1.2), (soft glow:1.2), "
              "scenery, (stone-paved path through a quiet small park at night:1.3), (red maple trees glowing in lantern light:1.3), "
              "a string of small round paper lanterns between the trees, fallen red maple leaves on the stones, low stone wall, "
              "(gentle translucent spirits only she can see:1.1), small pale blue will-o-wisps floating"),
    "snow": ("(bright winter morning:1.2), (warm golden morning sunlight from the left:1.3), (warm cream and soft gold tones:1.3), (soft lavender shadows on the snow:1.1), "
             "scenery, (snowy park path:1.3), snow-covered pine trees and bare trees with snow, low wooden fence covered with snow, "
             "footprints in the snow, swept path, gently falling snow, distant snowy hills, clear pale blue sky"),
}
REBG_NEG = ", (road markings:1.4), (yellow line:1.4), asphalt road, car, (house:1.4), (shop:1.4), (building:1.4), storefront, (roof:1.3), door, window, (multiple girls:1.4), 2girls, extra person"


BG_GRADE = {"snow": (0.55, (255, 236, 212)), "front": (0.8, (255, 244, 236))}   # [조정값] 장면별 (채도 배율, 곱할 따뜻한 색)
REBG_HARM = 0.25   # [조정값] 딸을 얹은 뒤 그림 전체를 한 번 낮게 다시 그려 빛·색을 맞추는 정도(딸은 다시 원래대로 얹는다)


def _bg_prompt(scene):
    return "scenery, no humans, (natural colors:1.2), " + REBG[scene] + ", " + STYLE


def _bg_neg(scene):
    return BASE_NEG + REBG_NEG + ", (1girl:1.5), (person:1.4), child, people, (purple tint:1.4), (blue tint:1.3), (cyan:1.4), (lens flare:1.2), sun glare, (oversaturated:1.3), neon, wallpaper, text, watermark"


def bg(scene, seed):
    """가게 없는 배경만 새로 그린다(사람 없음, 1344×768)."""
    wf = c.base_wf(f"tcon_bg_{scene}", seed, _bg_prompt(scene), W, H, _bg_neg(scene))
    wf = t.with_lora(wf, WHO, tr.STRENGTH)    # 딸 그림과 같은 화풍(없으면 색이 보라·파랑으로 짙게 뜬다)
    out = c.CAND / f"tcon_bg_{scene}_{seed}.png"
    Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)
    return out


def _back(scene, bseed):
    """새 배경을 색 보정하고 1920으로 키워 다듬는다(한 번 만들면 tcon_bghi_로 남겨 다시 쓴다)."""
    cache = c.CAND / f"tcon_bghi_{scene}_{bseed}.png"
    if cache.exists():
        return Image.open(cache).convert("RGB")
    tr.NEG = _bg_neg(scene)
    back = Image.open(c.CAND / f"tcon_bg_{scene}_{bseed}.png").convert("RGB")
    if scene in BG_GRADE:     # 눈 배경은 늘 청록으로 떠서, 채도를 줄이고 따뜻한 빛을 곱한다
        sat, warm = BG_GRADE[scene]
        back = ImageChops.multiply(ImageEnhance.Color(back).enhance(sat), Image.new("RGB", back.size, warm))
        back = ImageEnhance.Contrast(back).enhance(1.08)
    back = back.resize((HW, HH), Image.LANCZOS)
    back = tr.img2img(back, SCENES[scene]["season"], bseed, tr.HIRES_DN, f"tcon_bghi_{scene}", _bg_prompt(scene))
    back.save(cache)
    return back


def rebg(scene, seed, bseed):
    """확인받은 딸(장면·시드의 _hi)을 오려, 새 배경(bseed)에 같은 자리로 얹는다."""
    f = BOKEH[(scene, seed)]
    src = c.CAND / f"tcon_{scene}_{seed}_hi.png"
    hi = Image.open(src).convert("RGB")
    alpha = Image.new("L", hi.size, 0)
    for i, bx in enumerate(f["cuts"]):
        alpha = ImageChops.lighter(alpha, _cutout(src, bx, c.CAND / f"_tcon_bcut_{scene}_{i}.png").split()[3])
    ad = ImageDraw.Draw(alpha)
    for poly in f.get("polys", []):
        ad.polygon(poly, fill=255)
    for bx in f.get("dark", []):
        g = hi.crop(bx).convert("L").point(lambda v: 255 if v < 80 else 0)
        g = g.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7))   # 노란 눈 같은 작은 구멍을 메운다
        alpha.paste(ImageChops.lighter(alpha.crop(bx), g), bx[:2])
    back = _back(scene, bseed)
    # 발밑 그림자(딸이 떠 보이지 않게)
    bb = alpha.getbbox()
    sh = Image.new("L", back.size, 0)
    fx, fy, fw = (bb[0] + bb[2]) // 2, f["feet"], (bb[2] - bb[0]) * 0.42
    ImageDraw.Draw(sh).ellipse([fx - fw, fy - 22, fx + fw, fy + 18], fill=120)
    sh = sh.filter(ImageFilter.GaussianBlur(14))
    back = Image.composite(Image.new("RGB", back.size, (40, 32, 40)), back, sh)
    comp = Image.composite(hi, back, alpha.filter(ImageFilter.GaussianBlur(1.5)))
    tr.NEG = neg(scene) + REBG_NEG
    harm = tr.img2img(comp, SCENES[scene]["season"], seed, REBG_HARM, f"tcon_harm_{scene}",
                      SCENES[scene]["prompt"].split("scenery,")[0] + REBG[scene] + ", " + STYLE)
    keep = alpha.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(2))
    out = c.CAND / f"tcon_{scene}_{seed}_rebg.png"
    Image.composite(hi, harm, keep).save(out)
    print(out)
    return out


# ── 12-11 6차(사용자: "배경 위에 캐릭터를 올려놓은 듯한 어색함", "가을 등불이 손이 아니라 하늘의 선에 매달림"):
#    5차는 딸을 원래 픽셀 그대로 다시 얹어서, 딸만 옛 배경(가게)의 빛·선 굵기를 지닌 채 떠 보였다.
#    6차는 ① 딸 색을 주변 배경의 빛 쪽으로 옮기고 ② 가장자리에 배경 빛을 번지게 한 뒤(라이트 랩)
#    ③ 딸까지 포함해 그림 전체를 선 따라가기(ControlNet)로 한 번 더 그려 빛·선·질감을 하나로 만들고
#    ④ 확인받은 표정을 지키려 얼굴만 원래대로 되돌린다.
BLEND_TINT = {"front": 0.45, "night": 0.3, "snow": 0.3}   # [조정값] 딸 색을 장면 빛 색 쪽으로 옮기는 정도(0~1). 봄은 노을이 짙어 더 세게
BLEND_LIGHT = {"front": (255, 214, 180), "night": (255, 226, 196), "snow": (255, 244, 228)}   # [조정값] 장면 빛 색(노을·등불·아침 햇빛). 주변 평균을 쓰면 밤에 청록으로 물들었다
BLEND_WRAP = 0.45         # [조정값] 딸 가장자리에 번지는 배경 빛 세기(0~1)
BLEND_DN = 0.45           # [조정값] 딸까지 포함해 그림 전체를 다시 그리는 정도
BLEND_CN = (0.6, 0.75)    # [조정값] 선 따라가기 강도, 적용 구간(앞에서부터 비율)
PROTECT = {   # [조정값] 전체 다시 그리기에서 건드리지 않을 타원 칸(봄 고양이는 다시 그리면 족제비·개가 됐다)
    "front": [(855, 830, 1045, 1050)],
}
FACE = {   # [조정값] 얼굴만 원래 그림으로 되돌리는 타원 칸(1920×1088 기준)
    ("front", 54): (735, 385, 860, 525),
    ("night", 61): (700, 360, 840, 500),
    ("snow", 41): (575, 375, 715, 510),
}
# [조정값] 가을: 하늘의 줄에 매달린 등불 → 딸이 손에 든 등불.
#   배경(사람 없음)에서 등불과 줄을 지우고, 떼어 낸 등불을 줄여서 고리가 손바닥에 오게 옮긴 뒤, 손만 고리를 쥔 모양으로 다시 그린다
LANTERN = dict(
    box=(850, 470, 1070, 775),          # 배경에서 등불 칸(1920×1088)
    ring=(965, 492),                    # 등불 고리 꼭대기
    erase=[(945, 0, 1005, 500)],        # 지울 줄
    erase_dn=0.7, grip_dn=0.75,         # 지운 자리·손을 다시 그리는 정도
    hand=(1008, 382), scale=0.8,        # 고리를 옮길 손바닥 자리, 등불 크기 배율
    grip=(968, 330, 1062, 425),         # 다시 그릴 손 칸
    prompt=("(a small hand making a fist around the metal ring of a lantern:1.4), (holding the lantern ring:1.3), "
            "light yellow knit sleeve cuff, warm lantern glow, night"),
)


def _girl_alpha(scene, seed):
    f = BOKEH[(scene, seed)]
    src = c.CAND / f"tcon_{scene}_{seed}_hi.png"
    hi = Image.open(src).convert("RGB")
    alpha = Image.new("L", hi.size, 0)
    for i, bx in enumerate(f["cuts"]):
        alpha = ImageChops.lighter(alpha, _cutout(src, bx, c.CAND / f"_tcon_bcut_{scene}_{i}.png").split()[3])
    ad = ImageDraw.Draw(alpha)
    for poly in f.get("polys", []):
        ad.polygon(poly, fill=255)
    for bx in f.get("dark", []):
        g = hi.crop(bx).convert("L").point(lambda v: 255 if v < 80 else 0)
        g = g.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7))
        alpha.paste(ImageChops.lighter(alpha.crop(bx), g), bx[:2])
    return hi, alpha


def _relight(girl, back, alpha, scene):
    """딸 색을 장면 빛 쪽으로 옮기고, 가장자리에 배경 빛을 번지게 한다."""
    light = BLEND_LIGHT[scene]
    lum = sum(light) / 3
    k_ = BLEND_TINT[scene]
    gain = [1 - k_ + k_ * v / lum for v in light]
    tinted = Image.merge("RGB", [ch.point(lambda v, k=k: min(255, int(v * k))) for ch, k in zip(girl.split(), gain)])
    edge = ImageChops.subtract(alpha, alpha.filter(ImageFilter.MinFilter(17))).filter(ImageFilter.GaussianBlur(8))
    edge = edge.point(lambda v: int(v * BLEND_WRAP))
    wrap = ImageChops.screen(tinted, back.filter(ImageFilter.GaussianBlur(30)))
    return Image.composite(wrap, tinted, edge)


def _cn_img2img(img, seed, dn, prefix, prompt, negp, mask=None):
    p = c.CAND / f"_{prefix}_in.png"
    img.save(p)
    wf = c.base_wf(prefix, seed, prompt, img.width, img.height, negp)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(p)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": c.CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": BLEND_CN[0], "start_percent": 0.0, "end_percent": BLEND_CN[1], "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    if mask is not None:      # 흰 곳만 다시 그린다
        mp = c.CAND / f"_{prefix}_mask.png"
        mask.convert("RGB").save(mp)
        wf["11"] = {"class_type": "LoadImage", "inputs": {"image": upload(mp)}}
        wf["12"] = {"class_type": "ImageToMask", "inputs": {"image": ["11", 0], "channel": "red"}}
        wf["13"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["10", 0], "mask": ["12", 0]}}
        wf["15"]["inputs"]["latent_image"] = ["13", 0]
    wf["15"]["inputs"]["denoise"] = dn
    wf = t.with_lora(wf, WHO, tr.STRENGTH)
    return Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB")


def _hold_lantern(scene, seed, bseed, girl, alpha, back, lseed):
    L = LANTERN
    cut = _cutout(c.CAND / f"tcon_bghi_{scene}_{bseed}.png", L["box"], c.CAND / f"_tcon_lantern_{scene}.png").crop(L["box"])   # 등불만
    back = back.copy()
    for x0, y0, x1, y1 in L["erase"]:      # 줄은 바로 왼쪽 하늘을 옮겨 붙여 지운다(다시 그리면 초록 얼룩이 남았다)
        w_ = x1 - x0
        patch = back.crop((x0 - w_, y0, x0, y1))
        pm = Image.new("L", patch.size, 255).filter(ImageFilter.GaussianBlur(0))
        edge = Image.new("L", patch.size, 0)
        ImageDraw.Draw(edge).rectangle((6, 0, w_ - 7, y1 - y0), fill=255)
        back.paste(patch, (x0, y0), edge.filter(ImageFilter.GaussianBlur(4)))
    m = Image.new("L", back.size, 0)
    m.paste(cut.split()[3].filter(ImageFilter.MaxFilter(9)), L["box"][:2], cut.split()[3].filter(ImageFilter.MaxFilter(9)))
    m = m.filter(ImageFilter.MaxFilter(5))
    fill = back.copy()        # 지울 자리를 둘레 색으로 먼저 메워, 다시 그릴 때 등불·줄이 또 생기지 않게 한다
    for r in (8, 16, 32, 64):
        bl = Image.composite(back.filter(ImageFilter.GaussianBlur(r)), back, m)
        fill = Image.composite(bl.filter(ImageFilter.GaussianBlur(r)), fill, m)
    tr.NEG = _bg_neg(scene) + ", (rope:1.4), (string:1.4), wire, cable, pole, (lantern:1.5), lamp, light bulb"
    back = tr.img2img(fill, SCENES[scene]["season"], bseed, LANTERN["erase_dn"], f"tcon_sky_{scene}",
                      "scenery, no humans, (night:1.2), (deep blue starry sky:1.2), dark trees, red maple leaves, quiet stone path, " + STYLE,
                      m.filter(ImageFilter.GaussianBlur(6)))
    comp = Image.composite(girl, back, alpha.filter(ImageFilter.GaussianBlur(1.5)))
    s_ = L["scale"]
    cut = cut.resize((int(cut.width * s_), int(cut.height * s_)), Image.LANCZOS)
    rx, ry = (L["ring"][0] - L["box"][0]) * s_, (L["ring"][1] - L["box"][1]) * s_
    pos = (int(L["hand"][0] - rx), int(L["hand"][1] - ry))
    comp.paste(cut, pos, cut)
    comp.paste(girl.crop(L["grip"]), L["grip"][:2], alpha.crop(L["grip"]))   # 손가락은 고리 앞에
    comp.save(c.CAND / f"_tcon_{scene}_{seed}_hold0.png")
    gm = Image.new("L", comp.size, 0)
    ImageDraw.Draw(gm).ellipse(L["grip"], fill=255)
    tr.NEG = neg(scene) + ", (extra fingers:1.3), (bad hands:1.4), (rope going up:1.4), string, girl, face"
    held = tr.img2img(comp, SCENES[scene]["season"], lseed or seed, L["grip_dn"], f"tcon_hold_{scene}",
                      L["prompt"] + ", " + STYLE, gm.filter(ImageFilter.GaussianBlur(6)))
    # 손 둘레 하늘이 초록 얼룩으로 다시 그려져서, 밝은 손 픽셀만 받는다
    bright = ImageChops.lighter(held.convert("L"), comp.convert("L"))     # 새 주먹 + 원래 펴진 손가락 자리
    bright = bright.point(lambda v: 255 if v > 110 else 0).filter(ImageFilter.MaxFilter(9))
    comp = Image.composite(held, comp, ImageChops.multiply(gm, bright).filter(ImageFilter.GaussianBlur(2)))
    comp.save(c.CAND / f"_tcon_{scene}_{seed}_hold.png")
    return comp


def blend(scene, seed, bseed, lseed=None):
    """6차: 딸을 새 배경에 '그려 넣은' 것처럼 합친다. lseed는 가을 손등불을 그릴 시드."""
    f = BOKEH[(scene, seed)]
    hi, alpha = _girl_alpha(scene, seed)
    back = _back(scene, bseed)
    girl = _relight(hi, back, alpha, scene)
    bb = alpha.getbbox()
    sh = Image.new("L", back.size, 0)
    fx, fy, fw = (bb[0] + bb[2]) // 2, f["feet"], (bb[2] - bb[0]) * 0.42
    ImageDraw.Draw(sh).ellipse([fx - fw, fy - 22, fx + fw, fy + 18], fill=120)
    back = Image.composite(Image.new("RGB", back.size, (40, 32, 40)), back, sh.filter(ImageFilter.GaussianBlur(14)))
    comp = Image.composite(girl, back, alpha.filter(ImageFilter.GaussianBlur(1.5)))
    gprompt = SCENES[scene]["prompt"].split("scenery,")[0]
    if scene == "night":
        comp = _hold_lantern(scene, seed, bseed, girl, alpha, back, lseed)
    negp = neg(scene) + REBG_NEG + ", (sticker:1.3), (cutout:1.3), (outline glow:1.2), (white border:1.3), (rope from the sky:1.4), wire"
    keep = list(PROTECT.get(scene, [])) + ([LANTERN["grip"]] if scene == "night" else [])
    nm = None
    if keep:
        nm = Image.new("L", comp.size, 255)
        for e in keep:
            ImageDraw.Draw(nm).ellipse(e, fill=0)
        nm = nm.filter(ImageFilter.GaussianBlur(10))
    out_img = _cn_img2img(comp, seed, BLEND_DN, f"tcon_blend_{scene}",
                          gprompt + "(cohesive lighting, the girl lit by the same light as the scene:1.2), " + REBG[scene] + ", " + STYLE, negp, nm)
    # 확인받은 얼굴만 되돌린다(빛을 입힌 쪽으로)
    fm = Image.new("L", comp.size, 0)
    ImageDraw.Draw(fm).ellipse(FACE[(scene, seed)], fill=255)
    out_img = Image.composite(comp, out_img, fm.filter(ImageFilter.GaussianBlur(12)))
    out = c.CAND / f"tcon_{scene}_{seed}_blend.png"
    out_img.save(out)
    print(out)
    return out


def finish(scene, seed):
    # 12-11: 얼굴 다시 그리기는 눈이 작아지고 코끝이 붉어져 기본으로 건너뛴다. 키운 그림(_hi)을 그대로 쓴다
    src = c.CAND / f"tcon_{scene}_{seed}_blend.png"      # 12-11 6차: 딸을 배경에 그려 넣은 그림
    if not src.exists():
        src = c.CAND / f"tcon_{scene}_{seed}_rebg.png"   # 12-11 5차: 가게 없는 새 배경이 있으면 그것을 쓴다
    if not src.exists():
        src = c.CAND / f"tcon_{scene}_{seed}_bokeh.png"  # 12-11 4차: 뒤를 흐린 그림
    if not src.exists():
        src = c.CAND / f"tcon_{scene}_{seed}_shop.png"
    if not src.exists():
        src = c.CAND / f"tcon_{scene}_{seed}_hi.png"
    wisp = c.CAND / f"_tcon_wisp_{scene}.png"
    ta.add_wisps(src, wisp, [(x, y * HH // 1080, r) for x, y, r in WISPS[scene]])
    tr.OUT_DIR.mkdir(parents=True, exist_ok=True)
    out = tr.OUT_DIR / f"cg_title_{scene}.png"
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
    elif a[0] == "skirt":
        skirt(a[1], int(a[2]))
    elif a[0] == "shop":
        shopfix(a[1], int(a[2]))
    elif a[0] == "bg":
        for sd in a[2:] or ["1", "2"]:
            bg(a[1], int(sd))
    elif a[0] == "rebg":
        rebg(a[1], int(a[2]), int(a[3]))
    elif a[0] == "blend":
        blend(a[1], int(a[2]), int(a[3]), int(a[4]) if len(a) > 4 else None)
    elif a[0] == "bokeh":
        bokeh(a[1], int(a[2]))
    elif a[0] == "finish":
        finish(a[1], int(a[2]))
    elif a[0] == "all":
        for sd in a[2:] or ["1", "2"]:
            draw(a[1], int(sd)); hires(a[1], int(sd))
    else:
        print(__doc__)
