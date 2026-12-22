"""능력치·게이지·시간대·분류 선 아이콘 시트(코드로 그림, AI 안 씀).
규격: PM UI 아트 정리안 5장 — 둥근 선 2.5px(1080 기준), 밤색 잉크 선 + 옅은 면 하나, 48px 칸 안 6px 여백.
4배(192px)로 그린 뒤 줄여서 선이 매끄럽게 한다.

사용법: python tools/comfy_icon_sheet.py
결과: art-source/export/icons/ui_icon_<이름>.png(48px), ui_icon_<이름>@2x.png(96px), art-source/preview/ui_icon_sheet.png(모아 보기)
"""
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "art-source" / "export" / "icons"
PREVIEW = ROOT / "art-source" / "preview" / "ui_icon_sheet.png"
# [조정값] 4배 크기 캔버스, 선 굵기(2.5px×4), 잉크 색, 면 색(분류 색은 정리안 3장 표와 같은 계열을 옅게)
S = 192
W = 10
INK = (90, 62, 43, 255)
FILL = {"warm": (246, 222, 190, 255), "blue": (214, 226, 240, 255), "green": (220, 236, 214, 255), "pink": (246, 220, 228, 255),
        "gold": (250, 232, 176, 255), "violet": (228, 220, 244, 255), "orange": (250, 226, 196, 255), "night": (214, 220, 236, 255)}


def new():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def line(d, pts, w=W):
    d.line(pts, fill=INK, width=w, joint="curve")
    r = w / 2
    for x, y in (pts[0], pts[-1]):
        d.ellipse([x - r, y - r, x + r, y + r], fill=INK)


def poly(d, pts, fill):
    d.polygon(pts, fill=fill)
    line(d, list(pts) + [pts[0], pts[1]])


def rrect(d, box, rad, fill=None):
    d.rounded_rectangle(box, radius=rad, fill=fill, outline=INK, width=W)


def circle(d, cx, cy, r, fill=None, w=W):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill, outline=INK, width=w)


def arc_pts(cx, cy, r, a0, a1, n=24):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


# ── 능력치 7 ──
def stamina():   # 운동화
    im, d = new()
    poly(d, [(30, 146), (32, 70), (66, 60), (82, 86), (120, 96), (156, 110), (168, 130), (166, 148), (30, 148)], FILL["orange"])
    line(d, [(32, 128), (166, 128)])
    for x in (66, 84, 102):
        line(d, [(x, 84), (x + 10, 100)], 7)
    return im


def intellect():   # 펼친 책
    im, d = new()
    poly(d, [(96, 62), (66, 50), (26, 56), (26, 142), (66, 136), (96, 148)], FILL["blue"])
    poly(d, [(96, 62), (126, 50), (166, 56), (166, 142), (126, 136), (96, 148)], FILL["blue"])
    line(d, [(96, 62), (96, 148)])
    for y in (80, 100):
        line(d, [(44, y), (78, y + 4)], 6)
        line(d, [(114, y + 4), (148, y)], 6)
    return im


def social():   # 말풍선 둘
    im, d = new()
    rrect(d, (24, 34, 118, 100), 22, FILL["pink"])
    poly(d, [(46, 96), (40, 124), (70, 98)], FILL["pink"])
    rrect(d, (78, 82, 168, 146), 22, FILL["warm"])
    poly(d, [(146, 142), (154, 168), (126, 146)], FILL["warm"])
    return im


def appraisal():   # 돋보기
    im, d = new()
    line(d, [(116, 116), (162, 162)], 16)
    circle(d, 80, 80, 50, FILL["gold"])
    line(d, list(arc_pts(80, 80, 30, 200, 260, 8)), 7)
    return im


def sensitivity():   # 꽃
    im, d = new()
    line(d, [(96, 104), (96, 168)])
    poly(d, [(96, 150), (130, 128), (140, 140), (110, 156)], FILL["green"])
    for k in range(5):
        a = math.radians(-90 + k * 72)
        circle(d, 96 + 32 * math.cos(a), 70 + 32 * math.sin(a), 22, FILL["pink"])
    circle(d, 96, 70, 16, FILL["gold"])
    return im


def craft():   # 실패와 바늘
    im, d = new()
    rrect(d, (40, 70, 110, 136), 6, FILL["pink"])
    for y in (88, 104, 120):
        line(d, [(48, y), (102, y)], 5)
    rrect(d, (28, 52, 122, 72), 8, FILL["warm"])
    rrect(d, (28, 134, 122, 154), 8, FILL["warm"])
    line(d, [(160, 30), (132, 168)], 8)
    d.ellipse([150, 36, 162, 56], outline=INK, width=5)
    line(d, [(110, 104), (138, 92), (156, 48)], 5)
    return im


def inspiration():   # 반짝이는 별
    im, d = new()
    c = (88, 104)
    pts = []
    for k in range(8):
        r = 66 if k % 2 == 0 else 18
        a = math.radians(-90 + k * 45)
        pts.append((c[0] + r * math.cos(a), c[1] + r * math.sin(a)))
    poly(d, pts, FILL["gold"])
    sp = [(150, 30), (156, 46), (172, 52), (156, 58), (150, 74), (144, 58), (128, 52), (144, 46)]
    poly(d, sp, FILL["gold"])
    return im


# ── 관리 게이지 3 ──
def fatigue():   # 찻잔
    im, d = new()
    poly(d, [(34, 82), (138, 82), (128, 132), (110, 146), (62, 146), (44, 132)], FILL["warm"])
    line(d, list(arc_pts(140, 106, 20, -80, 90, 12)))
    line(d, [(22, 160), (152, 160)])
    for x in (66, 96):
        line(d, [(x, 66), (x - 8, 52), (x, 38), (x - 6, 26)], 6)
    return im


def heart_pts(cx, cy, s):
    pts = []
    for i in range(60):
        t = 2 * math.pi * i / 60
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((cx + x * s, cy - y * s))
    return pts


def bond():   # 하트
    im, d = new()
    poly(d, heart_pts(96, 92, 4.4), FILL["pink"])
    return im


def money():   # 동전
    im, d = new()
    circle(d, 96, 96, 66, FILL["gold"])
    circle(d, 96, 96, 44, None, 6)
    line(d, [(96, 74), (96, 118)], 8)
    return im


# ── 시간대 3 ──
def morning():   # 지평선 위 반쪽 해
    im, d = new()
    pts = arc_pts(96, 128, 44, 180, 360, 24)
    poly(d, pts + [(140, 128)], FILL["gold"])
    line(d, [(22, 128), (170, 128)])
    for a in (200, 240, 270, 300, 340):
        r = math.radians(a)
        line(d, [(96 + 60 * math.cos(r), 128 + 60 * math.sin(r)), (96 + 76 * math.cos(r), 128 + 76 * math.sin(r))], 8)
    line(d, [(52, 152), (140, 152)], 7)
    return im


def day():   # 해
    im, d = new()
    circle(d, 96, 96, 38, FILL["gold"])
    for k in range(8):
        r = math.radians(k * 45)
        line(d, [(96 + 54 * math.cos(r), 96 + 54 * math.sin(r)), (96 + 72 * math.cos(r), 96 + 72 * math.sin(r))], 8)
    return im


def evening():   # 초승달 + 작은 별
    im, d = new()
    outer = arc_pts(88, 100, 62, 60, 300, 32)
    inner = arc_pts(118, 84, 52, 252, 102, 32)
    poly(d, outer + inner, FILL["night"])
    sp = [(150, 34), (155, 48), (168, 52), (155, 56), (150, 70), (145, 56), (132, 52), (145, 48)]
    poly(d, sp, FILL["gold"])
    return im


# ── 분류 7 ──
def cat_study():   # 연필(배움)
    im, d = new()
    poly(d, [(58, 160), (40, 152), (32, 134), (130, 36), (156, 62)], FILL["blue"])
    line(d, [(40, 152), (66, 126)], 6)
    line(d, [(114, 52), (140, 78)], 6)
    poly(d, [(32, 134), (24, 168), (58, 160)], FILL["warm"])
    return im


def cat_shop():   # 차양 달린 가게(가게 일)
    im, d = new()
    rrect(d, (40, 92, 152, 164), 6, FILL["warm"])
    rrect(d, (80, 116, 112, 164), 4, FILL["orange"])
    poly(d, [(28, 70), (52, 40), (140, 40), (164, 70), (164, 92), (28, 92)], FILL["orange"])
    for x in (60, 96, 132):
        line(d, [(x, 44), (x, 90)], 6)
    return im


def cat_rest():   # 잎(쉼)
    im, d = new()
    pts = arc_pts(96, 160, 110, 225, 300, 16) + arc_pts(96, 32, 110, 45, 120, 16)
    pts = [(x * 0.8 + 18, y) for x, y in pts]
    poly(d, pts, FILL["green"])
    line(d, [(44, 158), (150, 46)], 7)
    for t in (0.35, 0.6):
        x, y = 44 + (150 - 44) * t, 158 + (46 - 158) * t
        line(d, [(x, y), (x + 26, y + 8)], 5)
    return im


def cat_outing():   # 길 표지판(외출)
    im, d = new()
    line(d, [(96, 40), (96, 168)])
    poly(d, [(56, 52), (140, 52), (160, 70), (140, 88), (56, 88)], FILL["orange"])
    poly(d, [(136, 100), (52, 100), (32, 118), (52, 136), (136, 136)], FILL["warm"])
    line(d, [(70, 168), (122, 168)])
    return im


def cat_help():   # 손바닥(손님 돕기)
    im, d = new()
    poly(d, [(60, 150), (16, 112), (18, 94), (36, 90), (72, 122)], FILL["pink"])   # 엄지
    for x, top in [(66, 44), (90, 32), (114, 34), (138, 48)]:
        rrect(d, (x - 11, top, x + 11, 112), 11, FILL["pink"])
    poly(d, [(54, 100), (150, 100), (150, 136), (130, 168), (76, 168), (56, 140)], FILL["pink"])
    return im


def cat_request():   # 편지 봉투(의뢰)
    im, d = new()
    rrect(d, (26, 52, 166, 144), 10, FILL["violet"])
    line(d, [(32, 60), (96, 108), (160, 60)])
    return im


def cat_job():   # 가방(바깥 일)
    im, d = new()
    rrect(d, (70, 38, 122, 68), 10)
    rrect(d, (26, 60, 166, 154), 14, FILL["warm"])
    line(d, [(26, 98), (166, 98)], 7)
    rrect(d, (84, 88, 108, 110), 4, FILL["gold"])
    return im


ICONS = [   # (파일 이름, 함수, 뜻)
    ("stat_stamina", stamina, "체력"), ("stat_intellect", intellect, "지성"), ("stat_social", social, "사교"),
    ("stat_appraisal", appraisal, "감정안"), ("stat_sensitivity", sensitivity, "감성"), ("stat_dexterity", craft, "손재주"),
    ("stat_inspiration", inspiration, "영감"), ("gauge_fatigue", fatigue, "피로"), ("gauge_bond", bond, "유대"),
    ("gauge_money", money, "돈"), ("time_morning", morning, "아침"), ("time_day", day, "낮"), ("time_evening", evening, "저녁"),
    ("cat_study", cat_study, "배움"), ("cat_shop", cat_shop, "가게 일"), ("cat_rest", cat_rest, "쉼"),
    ("cat_outing", cat_outing, "외출"), ("cat_help", cat_help, "손님 돕기"), ("cat_request", cat_request, "의뢰"),
    ("cat_job", cat_job, "바깥 일"),
]


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    font = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 18)
    cols = 7
    rows = math.ceil(len(ICONS) / cols)
    sheet = Image.new("RGB", (cols * 170, rows * 190), (255, 250, 241))
    sd = ImageDraw.Draw(sheet)
    for i, (name, fn, label) in enumerate(ICONS):
        big = fn()
        big.resize((96, 96), Image.LANCZOS).save(OUT / f"ui_icon_{name}@2x.png")
        small = big.resize((48, 48), Image.LANCZOS)
        small.save(OUT / f"ui_icon_{name}.png")
        x, y = (i % cols) * 170, (i // cols) * 190
        sheet.paste(big.resize((96, 96), Image.LANCZOS), (x + 10, y + 10), big.resize((96, 96), Image.LANCZOS))
        sheet.paste(small, (x + 112, y + 34), small)
        sd.text((x + 12, y + 116), label, fill=(59, 48, 42), font=font)
        sd.text((x + 12, y + 142), name, fill=(107, 93, 83), font=ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 13))
    sheet.save(PREVIEW)
    print(PREVIEW, len(ICONS))


if __name__ == "__main__":
    main()
