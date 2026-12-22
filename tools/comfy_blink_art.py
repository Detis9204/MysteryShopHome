"""딸 눈 깜빡임용 '감은 눈 조각'(2026-12-22, PM·UI 정리 세션 요청).

tools/make_blink.py의 임시 조각(smile 감은 눈을 뒤집음)은 눈 위에 볼 홍조가 비쳐서, 표정마다 새로 그린다.
방법: 그 표정 얼굴(stand + face)에서 뜬 눈 자리(타원)를 위·아래 피부색을 세로로 이어 칠해 덮고,
그 위에 편하게 감은 눈 선(아래로 둥근 곡선 + 바깥쪽 짧은 속눈썹 + 옅은 쌍꺼풀 선)을 코드로 그린다.
AI는 쓰지 않는다(눈 둘레만 바뀌고 나머지는 한 픽셀도 바뀌지 않게).

  (ComfyUI 파이썬으로 실행: OpenCV가 거기에 있다)
  python tools/comfy_blink_art.py <child|teen|young> [표정...]   → Assets/Art/Characters/daughter/daughter_<나이>_blink_<표정>.png
  python tools/comfy_blink_art.py sheet <나이> [표정...]           → art-source/preview/blink_<나이>.png (뜬 눈 / 감은 눈)
같은 그림을 art-source/export에도 둔다. 커밋은 하지 않는다.
"""
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "Assets" / "Art" / "Characters" / "daughter"
EXPORT = ROOT / "art-source" / "export"
SS = 4                                   # 선을 부드럽게 그리려고 4배로 그린 뒤 줄인다
LASH = (62, 40, 40)                      # [조정값] 속눈썹 선 색(스탠딩 선 색에 맞춤)
CREASE = (196, 132, 128)                 # [조정값] 쌍꺼풀 선 색(옅게)
FEATHER = 2.5                            # [조정값] 덮는 자리 가장자리 흐림(px)
RING = 9                                 # [조정값] 피부가 아닌 것을 걸러 낼 둘레 폭(px)
INPAINT_RADIUS = 9                       # [조정값] 둘레 피부색을 끌어오는 폭(px)

# 나이대 → 표정 → 눈 둘(덮을 타원 [왼, 위, 오른, 아래], 감은 눈 선: 양 끝 x, 끝 y, 가운데 y)
# 유년기 normal 기준값(12-22 확대 확인): 뜬 눈은 x 513~573 / 627~685, y 905~952. 오른쪽 눈 바깥(x 690~)은 옆머리라 덮지 않는다.
CHILD_EYES = [((509, 900, 579, 957), (512, 576, 926, 935)),
              ((621, 900, 689, 957), (624, 686, 926, 935))]
# 사춘기·청년기 normal 기준값(12-22 확대 확인)
TEEN_EYES = [((459, 688, 524, 750), (462, 522, 714, 722)),
             ((578, 686, 644, 748), (581, 641, 712, 720))]
YOUNG_EYES = [((498, 562, 559, 608), (501, 557, 583, 590)),
              ((608, 563, 669, 612), (611, 667, 585, 592))]
TABLE = {
    "child": {"_default": CHILD_EYES},
    "teen": {"_default": TEEN_EYES},
    "young": {"_default": YOUNG_EYES},
}
SHEET_BOX = {"child": (470, 850, 740, 1000), "teen": (430, 640, 700, 790), "young": (455, 520, 725, 670)}


def eyes_for(stage, face):
    t = TABLE[stage]
    return t.get(face, t["_default"])


def composite(stage, face, outfit="casual_spring"):
    img = Image.open(ART / f"daughter_{stage}_stand_{outfit}.png").convert("RGBA")
    img.alpha_composite(Image.open(ART / f"daughter_{stage}_face_{face}.png").convert("RGBA"))
    return img


def make(stage, face):
    src = composite(stage, face)
    import cv2
    import numpy as np
    W, H = src.size
    mask = Image.new("L", (W, H), 0)
    md = ImageDraw.Draw(mask)
    for (x0, y0, x1, y1), _ in eyes_for(stage, face):
        md.ellipse([x0, y0, x1, y1], fill=255)
    # 뜬 눈 자리를 둘레 피부색으로 채운다(OpenCV inpaint). 위·아래만 이어 칠하면 띠가 보였다(12-22)
    rgb = np.asarray(src.convert("RGB"))[:, :, ::-1].copy()
    hole = np.asarray(mask.filter(ImageFilter.MaxFilter(3))) > 0
    # 둘레 띠(RING px) 안의 어두운 선·회색 머리카락은 피부색 재료로 쓰지 않는다(바깥 속눈썹 끝·옆머리가 번졌다)
    ring = (np.asarray(mask.filter(ImageFilter.MaxFilter(RING * 2 + 1))) > 0) & ~hole
    r_, g_, b_ = [rgb[:, :, 2 - i].astype(int) for i in range(3)]
    not_skin = (r_ + g_ + b_ < 600) | (r_ - b_ < 14)
    hole = hole | (ring & not_skin)
    filled = cv2.inpaint(rgb, hole.astype(np.uint8) * 255, INPAINT_RADIUS, cv2.INPAINT_TELEA)
    fill = Image.fromarray(filled[:, :, ::-1].copy()).filter(ImageFilter.GaussianBlur(1.5)).convert("RGBA")
    fill.putalpha(mask.filter(ImageFilter.GaussianBlur(FEATHER)))
    piece = fill
    # 감은 눈 선(4배로 그려 줄임)
    big = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    for (_, (lx, rx, ey, my)), side in zip(eyes_for(stage, face), (-1, 1)):
        n = 40
        pts = []
        for k in range(n + 1):
            u = k / n
            x = lx + (rx - lx) * u
            y = ey + (my - ey) * (1 - (2 * u - 1) ** 2)      # 아래로 둥근 곡선(∪)
            pts.append((x, y, u))
        outer = 0 if side == -1 else 1                         # 바깥쪽 끝(왼눈은 왼쪽)
        for (x, y, u), (x2, y2, _) in zip(pts, pts[1:]):
            # 가운데·바깥쪽이 굵고 안쪽 끝은 가늘게
            w = 1.6 + 3.2 * (1 - abs(u - (0.6 if outer else 0.4)) * 1.4)
            w = max(1.0, w)
            d.line([(x * SS, y * SS), (x2 * SS, y2 * SS)], fill=LASH + (255,), width=round(w * SS))
        # 바깥쪽 끝 짧은 속눈썹 두 가닥(아래·바깥으로)
        ex, eyy, _ = pts[0] if outer == 0 else pts[-1]
        dx = -1 if outer == 0 else 1
        for k, (lx_, ly_) in enumerate(((7, 4), (4, 7))):
            sx, sy = ex - dx * (2 + k * 4), eyy + 1
            d.line([(sx * SS, sy * SS), ((sx + dx * lx_) * SS, (sy + ly_) * SS)], fill=LASH + (235,), width=round(1.4 * SS))
        # 옅은 쌍꺼풀 선(위쪽 짧게)
        cx0, cx1 = lx + (rx - lx) * 0.25, lx + (rx - lx) * 0.8
        d.arc([cx0 * SS, (ey - 12) * SS, cx1 * SS, (ey + 2) * SS], 200, 330, fill=CREASE + (150,), width=round(1.2 * SS))
    lines = big.resize((W, H), Image.LANCZOS)
    piece.alpha_composite(lines)
    out = ART / f"daughter_{stage}_blink_{face}.png"
    piece.save(out)
    EXPORT.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(out, EXPORT / out.name)
    print(out)


def sheet(stage, faces):
    box = SHEET_BOX[stage]
    s = 2
    cw, ch = (box[2] - box[0]) * s, (box[3] - box[1]) * s
    img = Image.new("RGB", (cw * 2, ch * len(faces)), (255, 255, 255))
    for r, f in enumerate(faces):
        a = composite(stage, f)
        b = a.copy()
        b.alpha_composite(Image.open(ART / f"daughter_{stage}_blink_{f}.png").convert("RGBA"))
        img.paste(a.crop(box).resize((cw, ch), Image.LANCZOS), (0, r * ch))
        img.paste(b.crop(box).resize((cw, ch), Image.LANCZOS), (cw, r * ch))
    out = ROOT / "art-source" / "preview" / f"blink_{stage}.png"
    img.save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "sheet":
        sheet(a[1], a[2:] or ["normal"])
    elif a and a[0] in TABLE:
        for f in a[1:] or ["normal"]:
            make(a[0], f)
    else:
        print(__doc__)
