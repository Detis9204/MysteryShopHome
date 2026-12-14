"""타이틀 키 아트(cg_title)와 나이가 안 맞던 유년기 장면 2장(2026-12-09 PM 요청, 사용자 확정).

  python tools/comfy_title_art.py draw <title|festival_child|birthday> [시드...]  → art-source/screens/<이름>_<시드>.png
  python tools/comfy_title_art.py blank-sign <시드> <새 이름>   → 간판 가짜 글씨 지우기(title_<새 이름>.png)
  python tools/comfy_title_art.py no-candy <시드> <새 이름>  → 축제 그림의 떠 있는 사과사탕 지우기
  python tools/comfy_title_art.py draw-guided [시드...]       → 구도 가이드 + Canny로 타이틀(title_g<시드>.png)
  python tools/comfy_title_art.py fix-guided <시드>           → 간판 빈 판 + 도깨비불(title_g<시드>b.png)
  python tools/comfy_title_art.py finish <title|festival_child|birthday> <시드>   → art-source/export/<파일>.png

- title: 저녁 노을 골목 끝 '해거름 상회' 외관 + 가게 앞 유년기 딸 + 등불 아래 반투명 요괴(도깨비불·두 꼬리 검은 고양이).
  액자 안 1050×900의 2배(2100×1800)로 낸다. 왼쪽 위·오른쪽 아래 모서리는 놋쇠 장식에 가려지므로 비워 둔다. 글자 없음.
- festival_child: cg_festival(사춘기 모습) 구도를 따라 유년기 딸로 새로 그린다 → cg_ev_festival_child.
- birthday: 지금 cg_birthday를 바탕으로 구도는 두고 유년기 얼굴·체형으로 다시 그린다 → cg_birthday.
"""
import os
import sys
from pathlib import Path

_argv = sys.argv[:]
sys.argv = ["x", "noop"]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import comfy_screen_art as c  # noqa: E402
import comfy_misc_art as m  # noqa: E402
import comfy_lora_train as t  # noqa: E402
from comfy_guided import upload  # noqa: E402
from PIL import Image  # noqa: E402
sys.argv = _argv

ROOT = Path(__file__).resolve().parent.parent
EXPORT = ROOT / "art-source" / "export"
OUTPUT = t.COMFY / "output"
WHO = "haru_child"
LOOK = f"{t.TRIGGER[WHO]}, {t.LOOK[WHO]}, 9 years old, small child body, short, round childish face"
# [조정값] 딸 학습 모델 세기(장면 그림과 같은 0.55)
STRENGTH = float(os.environ.get("TA_STR", "0.55"))
# [조정값] 생일 다시 그리기 정도. 낮으면 큰 체형이 남고, 높으면 구도가 바뀐다
BIRTHDAY_DN = float(os.environ.get("TA_BDN", "0.62"))
# [조정값] 축제 그림을 cg_festival에서 다시 그리는 정도(구도만 빌림)
FESTIVAL_DN = float(os.environ.get("TA_FDN", "0.78"))

FESTIVAL_OUTFIT = "white long-sleeve blouse, lavender long pleated dress below the knees with a big pink ribbon bow on the chest, white socks, sneakers"
BIRTHDAY_OUTFIT = "yellow knit cardigan with long sleeves, white blouse collar"

NEG = (c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
       + ", " + m.SAFE_NEG + ", multiple girls, 2girls, adult, man, woman, parent, crowd, teenage, teen, tall, mature, "
       + "ponytail, long hair, breasts, short skirt, miniskirt, shorts, bare legs, bare knees, thighs, bare shoulders, sleeveless, "
       + "text, letters, watermark, signature")

TITLE_NEG = (", (signboard text:1.3), kanji, hangul, words, (knee-length skirt:1.3), (skirt above knees:1.4), large cat, giant cat, "
             "dancing, arms raised, outstretched arms, wind, fluttering skirt, barefoot, floating, sitting, (white outline:1.2), sticker, "
             "(stone building:1.3), stone stairs, stone arch, european town, castle, gothic, "
             "(high contrast:1.3), (dark:1.2), deep shadows, oversaturated, harsh lighting, night, "
             "(yellow tint:1.3), (greenish tint:1.3), sepia, monochrome, empty background, floating building, (fog:1.3), mist, white background, open field, plain")

JOBS = {
    "festival_child": dict(
        src=EXPORT / "cg_festival.png", dn=FESTIVAL_DN, out="cg_ev_festival_child", size=(1344, 768),
        prompt=f"(warm colors:1.1), {LOOK}, {FESTIVAL_OUTFIT}, leaning forward a little and holding a red candy apple on a stick, "
               "big happy smile, autumn town festival street, market stalls with striped awnings, rows of paper lanterns, "
               "colorful bunting, falling maple leaves, stone pavement, daytime, wide shot, full body, figure centered, "
               "soft cel shading, brown outlines, visual novel event cg"),
    "birthday": dict(
        src=EXPORT / "cg_birthday.png", dn=BIRTHDAY_DN, out="cg_birthday", size=(1344, 768),
        prompt=f"(warm colors:1.1), {LOOK}, {BIRTHDAY_OUTFIT}, holding a small strawberry birthday cake with one candle on a plate "
               "with both hands, big smile, cream wall, white and orange bunting garland, table lamp, warm indoor light, "
               "upper body, soft cel shading, brown outlines, visual novel event cg"),
    # 12-09 사용자 피드백: 돌 계단 서양 건물·진한 대비 → 요즘 동네 골목 끝 작은 나무 가게, 옅고 따뜻한 노을, 딸을 더 크게
    "title": dict(
        src=None, dn=1.0, out="cg_title", size=(1216, 1040),
        prompt=f"(pastel colors:1.2), (soft warm light sunset glow:1.2), (low contrast:1.2), {LOOK}, {BIRTHDAY_OUTFIT}, "
               "(long light blue skirt reaching her ankles:1.3), white socks, shoes, "
               "(standing straight on the paved ground in the foreground in front of the shop, arms down at her sides:1.3), full body, gentle smile, "
               "(medium shot:1.1), the girl fills about a third of the picture height, "
               "scenery, (narrow alley between houses:1.3), end of a quiet modern residential alley in a small korean town, neighboring houses and concrete block walls on both sides, paved alley, utility pole and wires, "
               "(a small old one-story wooden shop:1.3), (blank plain wooden signboard with nothing written on it:1.4), "
               "(wooden sliding doors with glass panes:1.2), warm light spilling softly from the shop windows, "
               "(round paper lanterns hanging under the wooden eaves:1.2), tiled roof, potted plants by the door, "
               "(faint semi-transparent pale blue will-o-wisp spirit flames:1.1) floating softly near the lanterns, "
               "(small black cat silhouette sitting on the roof:1.1), peach and lavender evening sky, soft clouds, "
               "cozy, gentle, nostalgic, modern fantasy, soft cel shading, soft shadows, brown outlines, light airy colors, "
               "visual novel title illustration"),
}


def draw(job, seed):
    j = JOBS[job]
    w, h = j["size"]
    wf = c.base_wf(f"ta_{job}", seed, j["prompt"], w, h, NEG + (TITLE_NEG if job == "title" else ""))
    if j["src"]:
        src = Image.open(j["src"]).convert("RGB").resize((w, h), Image.LANCZOS)
        p = c.CAND / f"_ta_in_{job}.png"
        src.save(p)
        wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(p)}}
        wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
        wf["15"]["inputs"]["latent_image"] = ["10", 0]
        wf["15"]["inputs"]["denoise"] = j["dn"]
    wf = t.with_lora(wf, WHO, STRENGTH)
    out = c.CAND / f"{job}_{seed}.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


def finish(job, seed):
    j = JOBS[job]
    src = c.CAND / f"{job}_{seed}.png"
    if job == "title":
        img = Image.open(src).convert("RGB")
        W, H = 2100, 1800    # 액자 안 1050×900의 2배
        s = max(W / img.width, H / img.height)
        img = img.resize((round(img.width * s), round(img.height * s)), Image.LANCZOS)
        x, y = (img.width - W) // 2, (img.height - H) // 2
        out = EXPORT / "cg_title.png"
        img.crop((x, y, x + W, y + H)).save(out)
        print(out)
        return
    p = c.CAND / f"{job}_{seed}p.png"
    m.pastel(src, p)
    m.finish("cut", p, j["out"])


# ── 12-09 2차: 구도 가이드(코드로 그림) + Canny로 그린다. 글로만 그리면 돌 계단·안에서 내다보는 구도로 샜다 ──
TW, TH = 1216, 1040
GIRL = (608, 590, 1000)   # [조정값] 가운데 x, 머리 위 y, 발 y → 높이 410(그림 높이의 약 2/5)
TITLE_GUIDE_DN = float(os.environ.get("TA_GDN", "0.8"))     # [조정값]
TITLE_CANNY = float(os.environ.get("TA_GCN", "0.5"))        # [조정값]


def title_guide():
    from PIL import ImageDraw, ImageFilter
    img = Image.new("RGB", (TW, TH))
    d = ImageDraw.Draw(img)
    for y in range(TH):   # 복숭아 → 연보라 하늘
        t = y / 520
        d.line([(0, y), (TW, y)], fill=(int(214 + 34 * t), int(196 + 20 * t), int(222 - 40 * t)) if t < 1 else (248, 216, 182))
    # 골목 양쪽 담과 전봇대
    # 양쪽 이웃집: 벽·창·담장 줄눈(Canny가 잡을 선이 있어야 하늘로 바뀌지 않는다)
    for side in (1, -1):
        X = (lambda x: x) if side == 1 else (lambda x: TW - x)
        d.polygon([(X(0), 180), (X(230), 330), (X(230), 820), (X(0), 1040)], fill=(214, 196, 178))
        d.polygon([(X(0), 150), (X(240), 320), (X(240), 336), (X(0), 176)], fill=(110, 96, 100))      # 처마
        for wy in (420, 560):                                                                         # 창
            d.polygon([(X(60), wy - 20 + 0), (X(170), wy + 20), (X(170), wy + 110), (X(60), wy + 100)], fill=(250, 220, 170), outline=(120, 90, 70))
        d.polygon([(X(0), 760), (X(230), 700), (X(230), 820), (X(0), 1040)], fill=(190, 184, 176))    # 블록 담
        for k in range(1, 5):
            d.line([(X(0), 760 + k * 56), (X(230), 700 + k * 24)], fill=(150, 144, 140), width=2)
        for k in range(1, 6):
            x = 230 * k / 6
            d.line([(X(x), 760 - 60 * k / 6), (X(x), 1040 - 220 * k / 6)], fill=(150, 144, 140), width=2)
    d.rectangle([1060, 120, 1080, 900], fill=(150, 130, 120))
    d.line([(1070, 170), (0, 120)], fill=(90, 80, 80), width=3)
    d.line([(1070, 190), (TW, 230)], fill=(90, 80, 80), width=3)
    # 바닥
    d.polygon([(0, 1040), (230, 820), (986, 820), (TW, 1040)], fill=(206, 196, 186))
    for k in range(1, 6):   # 바닥 보도블록 줄
        y = 820 + (1040 - 820) * (k / 6) ** 1.4
        d.line([(0, y), (TW, y)], fill=(176, 168, 160), width=2)
    for x in range(-600, TW + 600, 120):
        d.line([(608 + (x - 608) * 0.35, 820), (x, 1040)], fill=(176, 168, 160), width=2)
    # 가게: 기와지붕 + 처마, 나무 벽, 간판(빈 판), 유리 미닫이문, 양쪽 창
    d.polygon([(250, 330), (330, 230), (886, 230), (966, 330)], fill=(96, 92, 108))
    d.rectangle([240, 322, 976, 340], fill=(110, 78, 56))
    d.rectangle([270, 340, 946, 820], fill=(156, 110, 76))
    d.rectangle([430, 356, 786, 424], fill=(196, 150, 104), outline=(110, 76, 50), width=5)
    d.rectangle([410, 450, 806, 820], fill=(110, 76, 50))
    for i in range(4):
        x0 = 418 + i * 97
        d.rectangle([x0, 460, x0 + 87, 812], fill=(250, 214, 150))
        d.line([(x0, 600), (x0 + 87, 600)], fill=(110, 76, 50), width=5)
    for x0 in (295, 826):
        d.rectangle([x0, 470, x0 + 95, 640], fill=(250, 214, 150), outline=(110, 76, 50), width=6)
        d.line([(x0 + 47, 470), (x0 + 47, 640)], fill=(110, 76, 50), width=4)
    for lx in (330, 886):   # 처마 등불
        d.line([(lx, 340), (lx, 370)], fill=(80, 60, 40), width=3)
        d.ellipse([lx - 32, 370, lx + 32, 440], fill=(250, 170, 110), outline=(170, 90, 60), width=3)
    for px_ in (300, 880):   # 화분
        d.polygon([(px_, 820), (px_ + 70, 820), (px_ + 60, 760), (px_ + 10, 760)], fill=(196, 120, 80))
        d.ellipse([px_ - 10, 690, px_ + 80, 770], fill=(120, 160, 100))
    # 지붕 위 검은 고양이 실루엣(작게)
    d.ellipse([780, 200, 820, 236], fill=(40, 36, 48)); d.ellipse([808, 184, 832, 208], fill=(40, 36, 48))
    d.polygon([(810, 188), (814, 176), (818, 188)], fill=(40, 36, 48)); d.polygon([(822, 188), (826, 176), (830, 188)], fill=(40, 36, 48))
    # 도깨비불(옅게)
    for wx, wy in ((250, 470), (960, 480), (400, 520), (830, 300)):
        d.ellipse([wx - 12, wy - 16, wx + 12, wy + 16], fill=(200, 224, 246))
    # 딸: 머리·노란 가디건·발목까지 오는 하늘색 긴 치마·흰 양말·신발
    cx, top, foot = GIRL
    h = foot - top
    d.ellipse([cx - 46, top, cx + 46, top + 100], fill=(170, 140, 116))                 # 머리(단발)
    d.ellipse([cx - 32, top + 26, cx + 32, top + 98], fill=(250, 226, 214))              # 얼굴
    # 12-09: 넓은 사다리꼴 치마는 '앉은 무릎'으로 읽혀 좁고 긴 A라인 + 옆으로 내린 팔로 바꿨다
    d.polygon([(cx - 48, top + 108), (cx + 48, top + 108), (cx + 52, top + 205), (cx - 52, top + 205)], fill=(240, 200, 90))
    d.polygon([(cx - 50, top + 200), (cx + 50, top + 200), (cx + 70, foot - 30), (cx - 70, foot - 30)], fill=(176, 206, 236))
    for sx in (-1, 1):   # 팔(소매)과 손
        d.polygon([(cx + sx * 48, top + 112), (cx + sx * 66, top + 120), (cx + sx * 72, top + 245), (cx + sx * 56, top + 245)], fill=(236, 192, 80))
        d.ellipse([cx + sx * 64 - 11, top + 240, cx + sx * 64 + 11, top + 264], fill=(250, 226, 214))
    d.rectangle([cx - 30, foot - 32, cx - 10, foot - 10], fill=(248, 248, 248)); d.rectangle([cx + 10, foot - 32, cx + 30, foot - 10], fill=(248, 248, 248))
    d.ellipse([cx - 36, foot - 16, cx - 4, foot], fill=(120, 80, 60)); d.ellipse([cx + 4, foot - 16, cx + 36, foot], fill=(120, 80, 60))
    img = img.filter(ImageFilter.GaussianBlur(1))
    out = c.CAND / "_title_guide.png"
    img.save(out)
    print(out)
    return out


def draw_guided(seed):
    j = JOBS["title"]
    guide = title_guide()
    wf = c.base_wf(f"ta_title_g", seed, j["prompt"], TW, TH, NEG + TITLE_NEG)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(guide)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": c.CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": TITLE_CANNY, "start_percent": 0.0, "end_percent": 0.6, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = TITLE_GUIDE_DN
    wf = t.with_lora(wf, WHO, STRENGTH)
    out = c.CAND / f"title_g{seed}.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


# [조정값] title_g29 간판 글씨 자리(1216×1040). 줄마다 판의 왼쪽·오른쪽 끝 색을 이어 칠해 빈 판으로 만든다
G29_SIGNS = [(446, 374, 776, 414), (151, 505, 196, 674)]
# [조정값] 은은한 도깨비불(가운데 x, y, 크기). AI 다시 그리기로는 안 나와서(12-09) 코드로 옅게 얹는다
G29_WISPS = [(262, 486, 22), (956, 470, 20), (220, 600, 14), (1000, 600, 13), (500, 318, 12)]
WISP_ALPHA = 0.7   # [조정값] 도깨비불 진하기(반투명)


def blank_signs(src, out, boxes):
    img = Image.open(src).convert("RGB")
    px = img.load()
    for x0, y0, x1, y1 in boxes:
        for y in range(y0, y1):
            left = [sum(px[x0 - k, y][i] for k in range(1, 4)) / 3 for i in range(3)]
            right = [sum(px[x1 + k, y][i] for k in range(0, 3)) / 3 for i in range(3)]
            for x in range(x0, x1):
                t_ = (x - x0) / (x1 - x0)
                px[x, y] = tuple(round(left[i] * (1 - t_) + right[i] * t_) for i in range(3))
    img.save(out)
    print(out)


def add_wisps(src, out, wisps):
    """옅은 하늘색 도깨비불: 번진 빛 + 물방울 모양 불꽃 + 흰 심지. 반투명으로 얹는다."""
    from PIL import ImageDraw, ImageFilter
    base = Image.open(src).convert("RGBA")
    glow = Image.new("RGBA", base.size, (0, 0, 0, 0))
    flame = Image.new("RGBA", base.size, (0, 0, 0, 0))
    gd, fd = ImageDraw.Draw(glow), ImageDraw.Draw(flame)
    import math
    for i, (x, y, r) in enumerate(wisps):
        turn = 1 if i % 2 == 0 else -1   # 꼬리가 휘는 방향을 번갈아
        gd.ellipse([x - r * 2.6, y - r * 3.0, x + r * 2.6, y + r * 2.2], fill=(120, 180, 255, int(120 * WISP_ALPHA)))
        # 꼬리: 몸통에서 위로 올라가며 옆으로 휘고 가늘어지는 원들(두두리 스탠딩의 도깨비불 모양)
        n = 26
        for k in range(n):
            t_ = k / (n - 1)
            cx_ = x + turn * r * 1.1 * math.sin(t_ * math.pi * 0.9)
            cy_ = y - r * 0.2 - r * 2.8 * t_
            rr = r * (0.85 - 0.75 * t_)
            fd.ellipse([cx_ - rr, cy_ - rr, cx_ + rr, cy_ + rr], fill=(150, 200, 255, int(220 * WISP_ALPHA)))
        fd.ellipse([x - r, y - r * 0.8, x + r, y + r * 1.1], fill=(150, 200, 255, int(235 * WISP_ALPHA)))
        fd.ellipse([x - r * 0.55, y - r * 0.35, x + r * 0.55, y + r * 0.75], fill=(235, 246, 255, int(255 * WISP_ALPHA)))
    base.alpha_composite(glow.filter(ImageFilter.GaussianBlur(16)))
    base.alpha_composite(flame.filter(ImageFilter.GaussianBlur(1.6)))
    base.convert("RGB").save(out)
    print(out)


def title_g_fix(seed):
    a = c.CAND / f"title_g{seed}a.png"
    blank_signs(c.CAND / f"title_g{seed}.png", a, G29_SIGNS)
    add_wisps(a, c.CAND / f"title_g{seed}b.png", G29_WISPS)


# [조정값] festival_child_2에서 손과 떨어져 떠 있는 사과사탕 자리(1344×768 기준, 12-09 사용자 피드백)
CANDY_BOXES = [(772, 250, 860, 355), (742, 318, 800, 360)]   # 사탕 / 막대 끝(얼굴은 피함)


def no_candy(seed, out_seed):
    c.redraw_region(c.CAND / f"festival_child_{seed}.png", c.CAND / f"festival_child_{out_seed}.png", CANDY_BOXES,
                    "autumn festival street background, striped market stall awnings, soft sunlight, blurry distant stalls", seed=5,
                    extra_neg="candy apple, apple, lollipop, food, stick, hand, red ball")


# [조정값] title_23 오른쪽 벽 간판의 가짜 글씨 자리(1216×1040 기준)
TITLE_SIGN = (912, 370, 990, 525)


def blank_sign(seed, out_seed):
    c.redraw_region(c.CAND / f"title_{seed}.png", c.CAND / f"title_{out_seed}.png", [TITLE_SIGN],
                    "(plain blank dark wooden signboard on a stone wall:1.3), no writing, dusk, warm lantern light", seed=3,
                    extra_neg="(text:1.4), letters, writing, words, kanji, scribbles")


if __name__ == "__main__":
    a = _argv[1:]
    if a and a[0] == "draw":
        for s in a[2:] or ["1", "2"]:
            draw(a[1], int(s))
    elif a and a[0] == "guide":
        title_guide()
    elif a and a[0] == "draw-guided":
        for sd in a[1:] or ["1", "2"]:
            draw_guided(int(sd))
    elif a and a[0] == "fix-guided":
        title_g_fix(a[1])
    elif a and a[0] == "no-candy":
        no_candy(a[1], a[2])
    elif a and a[0] == "blank-sign":
        blank_sign(a[1], a[2])
    elif a and a[0] == "finish":
        finish(a[1], a[2])
    else:
        print(__doc__)
