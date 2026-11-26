"""메인 아이콘 줄 7개를 흰 분필 선으로 그린다. docs/06-art.md "UI 스타일표" 아이콘.

AI로 7개를 한 장에 그리면 선 굵기·크기감이 들쭉날쭉해 44px로 줄였을 때 한 세트로 보이지 않는다(기본안의 대안 'B: 코드로 다시 긋기').
그래서 같은 붓(굵기·둥근 끝)으로 코드에서 긋고, 가장자리만 분필처럼 아주 살짝 거칠게 만든다.

사용법: python tools/make_ui_icons.py
결과: art-source/ui/icons/ui_icon_<이름>.png (256×256 투명, 그림은 가운데 192×192 안)
      art-source/preview/ui_icons_new.png (슬레이트 버튼 108×90 위 44×44, 위 줄 지금 코드 아이콘 / 아래 줄 새 아이콘)
"""
import math
import random
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "art-source" / "ui" / "icons"
PREVIEW = ROOT / "art-source" / "preview" / "ui_icons_new.png"
OLD = ROOT / "Assets" / "Art" / "UI"
CODE = ROOT / "art-source" / "ui" / "code"   # 예전 코드 아이콘(비교 그림 위 줄)

SIZE, SS = 256, 4                 # 4배로 그어 줄인다
INK = (0xFF, 0xFA, 0xF1)
# [조정값] 선 굵기(256 기준), 분필 거칠기(가장자리 흔들림 세기, 0이면 매끈), 가장자리 흐림
STROKE = 14
CHALK = 0.35
CHALK_SOFT = 1.6
# [조정값] 확인 그림: 버튼 크기, 아이콘 크기, 9분할 여백(2배 그림 기준)
CELL, ICON_PX, SLICE = (108, 90), 44, 56


class Pen:
    def __init__(self):
        self.img = Image.new("L", (SIZE * SS, SIZE * SS), 0)
        self.d = ImageDraw.Draw(self.img)
        self.r = STROKE * SS / 2

    def line(self, pts, closed=False):
        p = [(x * SS, y * SS) for x, y in pts]
        if closed:
            p = p + [p[0]]
        self.d.line(p, fill=255, width=STROKE * SS, joint="curve")
        for x, y in p:   # 끝과 꺾인 곳을 둥글게
            self.d.ellipse((x - self.r, y - self.r, x + self.r, y + self.r), fill=255)

    def dot(self, x, y, rad):
        self.d.ellipse(((x - rad) * SS, (y - rad) * SS, (x + rad) * SS, (y + rad) * SS), fill=255)


def arc(cx, cy, rx, ry, a0, a1, n=48):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def rrect(x0, y0, x1, y1, r):
    """둥근 사각형 둘레 점(시계 방향, 위 왼쪽 모서리 끝에서 시작)."""
    return (arc(x1 - r, y0 + r, r, r, -90, 0, 12) + arc(x1 - r, y1 - r, r, r, 0, 90, 12)
            + arc(x0 + r, y1 - r, r, r, 90, 180, 12) + arc(x0 + r, y0 + r, r, r, 180, 270, 12))


def talk(p):   # 말풍선(점 세 개), 꼬리는 왼쪽 아래
    x0, y0, x1, y1, r = 44, 56, 212, 168, 38
    pts = (arc(x0 + r, y0 + r, r, r, 180, 270, 12) + arc(x1 - r, y0 + r, r, r, -90, 0, 12)
           + arc(x1 - r, y1 - r, r, r, 0, 90, 12))
    pts += [(122, y1), (78, 206), (88, y1), (x0 + r, y1)]
    pts += arc(x0 + r, y1 - r, r, r, 90, 180, 12)
    p.line(pts, closed=True)
    for x in (92, 128, 164):
        p.dot(x, 112, 11)


def status(p):   # 사람 머리와 어깨
    p.line(arc(128, 90, 36, 36, 0, 360, 48), closed=True)
    p.line(arc(128, 210, 66, 64, 180, 360, 40))


def dex(p):   # 펼친 책
    p.line([(128, 78), (128, 198)])
    for s in (-1, 1):
        top = [(128, 78)] + [(128 + s * (76 * t), 78 - 16 * math.sin(math.pi * t) * 0.9 - 6 * t) for t in (0.25, 0.5, 0.75, 1.0)]
        bottom = [(128 + s * (76 * t), 198 - 14 * math.sin(math.pi * t) * 0.9 - 14 * t) for t in (1.0, 0.75, 0.5, 0.25)] + [(128, 198)]
        p.line(top + bottom)


def market(p):   # 장바구니 가방
    p.line([(60, 100), (196, 100), (184, 208), (72, 208)], closed=True)
    p.line(arc(128, 100, 34, 46, 180, 360, 30))


def archive(p):   # 액자(산과 해)
    p.line(rrect(42, 58, 214, 198, 16), closed=True)
    p.line([(64, 176), (106, 128), (134, 156), (160, 134), (192, 176)])
    p.dot(168, 94, 14)


def save(p):   # 책갈피 꽂힌 공책(가게 분위기, 디스켓 대신)
    p.line(rrect(66, 40, 190, 216, 14), closed=True)
    p.line([(94, 40), (94, 216)])            # 묶은 쪽
    p.line([(140, 40), (140, 110), (155, 96), (170, 110), (170, 40)])   # 책갈피 끈


def settings(p):   # 톱니바퀴 8개 이
    pts, teeth, ro, ri = [], 8, 84, 64
    for i in range(teeth):
        a = 360 / teeth * i
        for da, rad in ((-13, ri), (-8, ro), (8, ro), (13, ri)):
            pts.append((128 + rad * math.cos(math.radians(a + da)), 128 + rad * math.sin(math.radians(a + da))))
    p.line(pts, closed=True)
    p.line(arc(128, 128, 24, 24, 0, 360, 36), closed=True)


ICONS = {"talk": talk, "status": status, "dex": dex, "market": market, "archive": archive, "save": save, "settings": settings}
LABELS = {"talk": "이야기", "status": "상태", "dex": "도감", "market": "시장", "archive": "기록실", "save": "저장", "settings": "설정"}


def chalk(alpha, seed):
    """가장자리만 분필처럼 살짝 거칠게: 흐린 선을 고운 잡음 문턱으로 다시 자른다."""
    if not CHALK:
        return alpha
    rnd = random.Random(seed)
    n = Image.new("L", (alpha.width // 6, alpha.height // 6))
    n.putdata([rnd.randint(0, 255) for _ in range(n.width * n.height)])
    n = n.resize(alpha.size, Image.BICUBIC).point(lambda v: 128 + int((v - 128) * CHALK))
    soft = alpha.filter(ImageFilter.GaussianBlur(CHALK_SOFT * SS))
    return ImageChops.add(soft, n, 1, -128).point(lambda v: 255 if v > 127 else 0)


def make(name, fn, seed):
    p = Pen()
    fn(p)
    a = chalk(p.img, seed).resize((SIZE, SIZE), Image.LANCZOS)
    box = a.getbbox()
    assert box and box[0] >= 32 - 2 and box[1] >= 32 - 2 and box[2] <= 224 + 2 and box[3] <= 224 + 2, f"{name}: 192 칸 밖 {box}"
    img = Image.new("RGBA", (SIZE, SIZE), (*INK, 0))
    img.putalpha(a)
    return img


def nine_slice(img, w, h, m):
    W, H = img.size
    out = Image.new("RGBA", (w, h))
    xs, ys = [(0, m, 0, m), (m, W - m, m, w - m), (W - m, W, w - m, w)], [(0, m, 0, m), (m, H - m, m, h - m), (H - m, H, h - m, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            out.paste(img.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.LANCZOS), (dx0, dy0))
    return out


def sheet(new):
    pad = 14
    w, h = CELL
    bg2 = nine_slice(Image.open(OLD / "ui_btn_icon_normal.png").convert("RGBA"), w * 2, h * 2, SLICE)   # 2배 그림을 2배로 맞춘 뒤 반으로
    bg = bg2.resize((w, h), Image.LANCZOS)
    img = Image.new("RGBA", (pad + len(new) * (w + pad), pad + 2 * (h + pad) + 4), (0xEA, 0xD9, 0xBF, 255))
    d = ImageDraw.Draw(img)
    try:
        font = ImageFont.truetype("malgun.ttf", 18)
    except OSError:
        font = ImageFont.load_default()
    for row, icons in enumerate([{n: Image.open(CODE / f"ui_icon_{n}.png").convert("RGBA") for n in new}, new]):
        for col, (name, ic) in enumerate(icons.items()):
            x, y = pad + col * (w + pad), pad + row * (h + pad)
            img.alpha_composite(bg, (x, y))
            img.alpha_composite(ic.resize((ICON_PX, ICON_PX), Image.LANCZOS), (x + (w - ICON_PX) // 2, y + 10))
            d.text((x + w / 2, y + 70), LABELS[name], font=font, fill=(*INK, 255), anchor="mm")
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    img.save(PREVIEW)
    big = img.resize((img.width * 2, img.height * 2), Image.NEAREST)   # 확대 확인용
    big.save(PREVIEW.with_name("ui_icons_new_x2.png"))
    print(PREVIEW)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    new = {}
    for i, (name, fn) in enumerate(ICONS.items()):
        new[name] = make(name, fn, i + 1)
        new[name].save(OUT / f"ui_icon_{name}.png")
        print(OUT / f"ui_icon_{name}.png")
    sheet(new)
