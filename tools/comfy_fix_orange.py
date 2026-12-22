"""딸 스탠딩의 목·다리 주황 그늘(241,133,87)을 살구색 그늘로 옅게 바꾼다 (2026-12-04 사용자 결정, PM 전달).

색만 바꾼다: 다시 그리기·AI 덧칠 없음, 선·옷·모양 그대로. 원본은 art-source/backup/orange_shade/에 둔다.
  python tools/comfy_fix_orange.py   → art-source/export/<같은 이름>.png, 비교 art-source/preview/orange_shade_fix.png
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "Assets/Art/Characters/daughter"
BACKUP = ROOT / "art-source/backup/orange_shade"
EXPORT = ROOT / "art-source/export"
NAMES = [f"daughter_teen_stand_casual_{s}" for s in ("spring", "summer", "autumn", "winter")] + [
    "daughter_teen_stand_outing_cardigan", "daughter_teen_stand_outing_check", "daughter_teen_stand_sleep",
    "daughter_young_stand_casual_autumn", "daughter_young_stand_outing_yeoro", "daughter_child_stand_outing_overall"]
# 그림마다 주황 값이 달라서(248,104,48 / 240,80,0 / 240,136,112 …) 한 색이 아니라 "주황 색상대"로 찾는다.
# [조정값] 주황 색상대(도), 이보다 진하고 밝은 것만, 바꾼 뒤 채도 배율·상한, 색상(살구색 쪽)
HUE_LO, HUE_HI = 8.0, 32.0
SAT_MIN, VAL_MIN = 0.42, 0.72
SAT_SCALE, SAT_CAP, NEW_HUE = 0.45, 0.30, 14.0


def fix(img):
    a = np.asarray(img.convert("RGBA")).astype(np.float32)
    rgb = a[..., :3] / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    v, d = mx, mx - mn
    sat = np.where(mx > 0, d / np.maximum(mx, 1e-6), 0)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.where(d > 0, (60 * ((g - b) / np.maximum(d, 1e-6))) % 360, 0)   # 빨강이 가장 클 때의 색상
    hue = np.where(mx == r, hue, -1)
    m = (a[..., 3] > 0) & (hue >= HUE_LO) & (hue <= HUE_HI) & (v >= VAL_MIN)
    w = np.clip((sat - SAT_MIN) / 0.1 + 1, 0, 1) * m        # 채도 문턱 근처는 부드럽게
    ns = np.minimum(sat * SAT_SCALE, SAT_CAP)
    nv = np.minimum(v * 1.03, 1.0)
    # HSV → RGB (색상 NEW_HUE 고정, 0~60도 구간: R 최대, G 중간, B 최소)
    nr = nv
    nb = nv * (1 - ns)
    ng = nb + (nr - nb) * (NEW_HUE / 60.0)
    new = np.stack([nr, ng, nb], -1) * 255
    a[..., :3] = a[..., :3] * (1 - w[..., None]) + new * w[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA"), int((w > 0.5).sum())


if __name__ == "__main__":
    BACKUP.mkdir(parents=True, exist_ok=True)
    pairs = []
    for n in NAMES:
        src = SRC / f"{n}.png"
        img = Image.open(src)
        bk = BACKUP / f"{n}.png"
        if not bk.exists():
            img.save(bk)
        new, count = fix(Image.open(bk))
        new.save(EXPORT / f"{n}.png")
        print(n, "바꾼 점", count)
        pairs.append((n, Image.open(bk).convert("RGBA"), new))
    # 전후 비교: 목·다리가 보이게 줄여서 위(전)·아래(후)
    th = 360
    cells = []
    for n, b, f in pairs:
        s = th / b.height
        size = (round(b.width * s), th)
        cells.append((b.resize(size), f.resize(size)))
    W = sum(c[0].width for c in cells)
    sheet = Image.new("RGB", (W, th * 2 + 24), (246, 240, 230))
    d = ImageDraw.Draw(sheet)
    x = 0
    for b, f in cells:
        sheet.paste(b, (x, 24), b)
        sheet.paste(f, (x, 24 + th), f)
        x += b.width
    d.text((6, 4), "위: 전 / 아래: 후 (사춘기 casual 4·cardigan·check·sleep, 청년기 casual_autumn·yeoro, 유년기 overall)", fill=(60, 40, 30))
    sheet.save(ROOT / "art-source/preview/orange_shade_fix.png")
