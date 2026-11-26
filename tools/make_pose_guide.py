"""딸 체형 가이드의 관절 위치를 OpenPose 뼈대 그림으로 그린다. ControlNet의 포즈 입력으로 쓴다.

사용법: python tools/make_pose_guide.py   → art-source/guides/daughter_<나이대>_pose.png (검은 바탕, 공통 캔버스)
윤곽선 입력은 가이드의 딱딱한 모양(직선 몸통, 허리 틈)까지 그대로 따라 그려 납작한 그림이 나오기 쉽다.
뼈대는 관절 위치와 비율만 정하고 몸·옷 모양은 AI에 맡긴다. 위치 값은 make_body_guide.py의 AGES 표를 그대로 쓴다.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
from make_body_guide import AGES, GROUND, H, PX_PER_CM, W  # noqa: E402

# OpenPose(COCO 18점) 순서와 색. ControlNet이 학습한 그림과 같아야 알아본다
# 0 코, 1 목, 2 오른어깨, 3 오른팔꿈치, 4 오른손목, 5 왼어깨, 6 왼팔꿈치, 7 왼손목,
# 8 오른엉덩이, 9 오른무릎, 10 오른발목, 11 왼엉덩이, 12 왼무릎, 13 왼발목, 14 오른눈, 15 왼눈, 16 오른귀, 17 왼귀
LIMBS = [(1, 2), (1, 5), (2, 3), (3, 4), (5, 6), (6, 7), (1, 8), (8, 9), (9, 10), (1, 11), (11, 12), (12, 13),
         (1, 0), (0, 14), (14, 16), (0, 15), (15, 17)]
COLORS = [(255, 0, 0), (255, 85, 0), (255, 170, 0), (255, 255, 0), (170, 255, 0), (85, 255, 0), (0, 255, 0),
          (0, 255, 85), (0, 255, 170), (0, 255, 255), (0, 170, 255), (0, 85, 255), (0, 0, 255), (85, 0, 255),
          (170, 0, 255), (255, 0, 255), (255, 0, 170), (255, 0, 85)]


def keypoints(age):
    """make_body_guide.draw_guide와 같은 계산으로 관절 좌표를 구한다. 정면이라 '오른쪽'은 그림의 왼쪽."""
    p = AGES[age]
    total = p["height"] * PX_PER_CM
    hu = total / p["heads"]
    top = GROUND - total
    y = lambda k: top + p[k] * hu
    cx = W / 2
    half = lambda k: p[k] * hu / 2
    limb = hu * p["limb"]
    scale = p.get("head_scale", 1.0)
    head_top = y("chin") - (y("chin") - top) * scale
    eye = head_top + hu * scale * 0.55
    hw = p["head_w"] * hu / 2 * scale

    pts = [None] * 18
    pts[0] = (cx, eye + hu * scale * 0.18)                     # 코
    pts[1] = (cx, y("shoulder"))                                # 목(어깨선 가운데)
    for s, (sh, el, wr, hip, kn, an, ey, ear) in ((-1, (2, 3, 4, 8, 9, 10, 14, 16)), (1, (5, 6, 7, 11, 12, 13, 15, 17))):
        pts[sh] = (cx + s * half("shoulder_w") * 0.9, y("shoulder") + hu * 0.08)
        pts[el] = (cx + s * (half("shoulder_w") + limb * 0.6), y("waist"))
        pts[wr] = (cx + s * (half("hip_w") + limb * 1.2), y("wrist"))
        pts[hip] = (cx + s * half("hip_w") * 0.55, y("crotch") - hu * 0.12)
        pts[kn] = (cx + s * half("hip_w") * 0.58, y("knee"))
        pts[an] = (cx + s * half("hip_w") * 0.6, y("ankle"))
        pts[ey] = (cx + s * hw * 0.38, eye)
        pts[ear] = (cx + s * hw * 0.95, eye + hu * scale * 0.05)
    return pts


def draw_pose(age, width=10, radius=9):
    img = Image.new("RGB", (W, H), "black")
    d = ImageDraw.Draw(img)
    pts = keypoints(age)
    for i, (a, b) in enumerate(LIMBS):
        d.line([pts[a], pts[b]], fill=tuple(int(c * 0.6) for c in COLORS[i]), width=width)
    for i, (px, py) in enumerate(pts):
        d.ellipse([px - radius, py - radius, px + radius, py + radius], fill=COLORS[i])
    return img


if __name__ == "__main__":
    out = Path("art-source/guides")
    for age in AGES:
        draw_pose(age).save(out / f"daughter_{age}_pose.png")
        print(out / f"daughter_{age}_pose.png")
