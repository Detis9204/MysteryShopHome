"""딸 체형 가이드(관절인형)를 나이대별로 그린다. docs/06-art.md의 규격을 따른다.

사용법: python tools/make_body_guide.py [출력 폴더]   (기본: art-source/guides)
결과: daughter_<나이대>_bodyguide.png (규격 캔버스, 투명 배경), daughter_bodyguide_sheet.png (3개 비교)
게임에는 넣지 않는 작업용 그림이다. 의상·표정은 모두 이 윤곽과 관절 위치에 맞춰 그린다.
"""
import math, sys
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

W, H = 1200, 2400          # 공통 캔버스
GROUND = H - 100           # 바닥선
PX_PER_CM = 12

LINE = (138, 111, 90, 255)     # 윤곽선(옅은 갈색)
FILL = (246, 238, 228, 255)    # 인형 면
JOINT = (233, 219, 201, 255)   # 관절 구
GUIDE = (150, 180, 220, 180)   # 기준선
FONT = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 30)

# 키(cm), 머리 대 몸 비율, 그리고 머리 길이(head) 단위의 위치·너비.
# 위치는 정수리에서부터 아래로 잰 값이다. 유년기는 기준 시안(msh_d303_p3)을 겹쳐 재서 맞췄다.
# limb: 팔다리 굵기, hand: 손 길이(손목~손끝). 모두 머리 길이 대비
# head_scale: 머리(얼굴) 레이어 배율. 턱 위치는 그대로 두고 머리만 줄이거나 키운다(기본 1.0)
AGES = {
    "child": dict(name="유년기 9세", height=130, heads=4.5,
                  chin=1.0, shoulder=1.02, chest=1.4, waist=1.75, crotch=2.35, wrist=2.45, knee=3.4, ankle=4.25,
                  shoulder_w=0.85, chest_w=0.7, waist_w=0.62, hip_w=0.8, head_w=0.84, limb=0.125, hand=0.34),
    "teen": dict(name="사춘기 13세", height=152, heads=5.5,
                 chin=1.0, shoulder=1.18, chest=1.7, waist=2.25, crotch=2.85, wrist=2.95, knee=4.1, ankle=5.2,
                 shoulder_w=1.02, chest_w=0.86, waist_w=0.66, hip_w=0.95, head_w=0.8, limb=0.12, hand=0.42,
                 head_scale=0.9),
    "young": dict(name="청년기 16~18세", height=160, heads=6.5,
                  chin=1.0, shoulder=1.22, chest=1.85, waist=2.55, crotch=3.3, wrist=3.4, knee=4.8, ankle=6.15,
                  shoulder_w=1.2, chest_w=1.0, waist_w=0.76, hip_w=1.12, head_w=0.78, limb=0.13, hand=0.5),
}
LABELS = [("chin", "턱"), ("shoulder", "어깨"), ("chest", "겨드랑이"), ("waist", "허리·팔꿈치"),
          ("crotch", "엉덩이 아래"), ("wrist", "손목"), ("knee", "무릎"), ("ankle", "발목")]


def capsule(d, a, b, ra, rb):
    """a에서 b로 가늘어지는 팔다리 마디(윤곽선 있는 면)."""
    dx, dy = b[0] - a[0], b[1] - a[1]
    length = math.hypot(dx, dy)
    nx, ny = -dy / length, dx / length
    poly = [(a[0] + nx * ra, a[1] + ny * ra), (b[0] + nx * rb, b[1] + ny * rb),
            (b[0] - nx * rb, b[1] - ny * rb), (a[0] - nx * ra, a[1] - ny * ra)]
    d.polygon(poly, fill=FILL, outline=LINE, width=4)


def ball(d, c, r):
    d.ellipse([c[0] - r, c[1] - r, c[0] + r, c[1] + r], fill=JOINT, outline=LINE, width=4)


def draw_guide(age, labels=True):
    p = AGES[age]
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    total = p["height"] * PX_PER_CM
    hu = total / p["heads"]                       # 머리 하나 길이(px)
    top = GROUND - total
    y = lambda k: top + p[k] * hu if isinstance(k, str) else top + k * hu
    cx = W / 2
    half = lambda k: p[k] * hu / 2

    # 기준선: 가운데 세로선, 부위 높이, 바닥선 (labels=False면 인형만 그려 AI 입력으로 쓴다)
    if labels:
        d.line([(cx, top - 20), (cx, GROUND)], fill=GUIDE, width=2)
        for key, label in LABELS:
            d.line([(60, y(key)), (W - 60, y(key))], fill=GUIDE, width=1)
            d.text((W - 60, y(key) - 36), label, font=FONT, fill=GUIDE, anchor="ra")
        d.line([(0, GROUND), (W, GROUND)], fill=(220, 120, 140, 220), width=3)
        d.text((60, GROUND + 12), f"바닥선  ·  {p['name']}  키 {p['height']}cm  ·  머리 1 : {p['heads']}", font=FONT, fill=LINE)
        for i in range(int(p["heads"]) + 1):       # 머리 단위 눈금
            d.line([(30, top + i * hu), (50, top + i * hu)], fill=LINE, width=3)

    sh, ch, wa, cr = y("shoulder"), y("chest"), y("waist"), y("crotch")
    kn, an, wr = y("knee"), y("ankle"), y("wrist")
    limb = hu * p["limb"]                          # 팔다리 굵기 기준

    # 다리: 엉덩이 관절 → 무릎 → 발목, 발
    for s in (-1, 1):
        hip = (cx + s * half("hip_w") * 0.55, cr - hu * 0.12)
        knee = (cx + s * half("hip_w") * 0.58, kn)
        ankle = (cx + s * half("hip_w") * 0.6, an)
        capsule(d, hip, knee, limb * 1.25, limb * 0.9)
        capsule(d, knee, ankle, limb * 0.9, limb * 0.55)
        foot = [(ankle[0] - limb * 0.6, ankle[1]), (ankle[0] + limb * 0.6, ankle[1]),
                (ankle[0] + s * limb * 0.3 + limb * 1.0, GROUND), (ankle[0] + s * limb * 0.3 - limb * 1.0, GROUND)]
        d.polygon(foot, fill=FILL, outline=LINE, width=4)
        ball(d, knee, limb * 0.85)
        ball(d, ankle, limb * 0.55)

    # 골반(허리 → 엉덩이 아래)
    d.polygon([(cx - half("waist_w") * 0.92, wa), (cx + half("waist_w") * 0.92, wa),
               (cx + half("hip_w"), cr - hu * 0.15), (cx + half("hip_w") * 0.35, cr + hu * 0.05),
               (cx - half("hip_w") * 0.35, cr + hu * 0.05), (cx - half("hip_w"), cr - hu * 0.15)],
              fill=FILL, outline=LINE, width=4)
    # 몸통(어깨 → 허리)
    d.polygon([(cx - half("shoulder_w") * 0.82, sh), (cx + half("shoulder_w") * 0.82, sh),
               (cx + half("chest_w"), ch), (cx + half("waist_w") * 0.85, wa - hu * 0.08),
               (cx - half("waist_w") * 0.85, wa - hu * 0.08), (cx - half("chest_w"), ch)],
              fill=FILL, outline=LINE, width=4)
    ball(d, (cx, wa - hu * 0.04), half("waist_w") * 0.3)    # 허리 관절

    # 팔: 어깨 → 팔꿈치(허리 높이) → 손목, 손
    for s in (-1, 1):
        shoulder = (cx + s * half("shoulder_w") * 0.9, sh + hu * 0.08)
        elbow = (cx + s * (half("shoulder_w") + limb * 0.6), wa)
        wrist = (cx + s * (half("hip_w") + limb * 1.2), wr)
        capsule(d, shoulder, elbow, limb * 0.85, limb * 0.65)
        capsule(d, elbow, wrist, limb * 0.65, limb * 0.45)
        hand_len = hu * p["hand"]
        d.ellipse([wrist[0] - limb * 0.6, wrist[1], wrist[0] + limb * 0.6, wrist[1] + hand_len],
                  fill=FILL, outline=LINE, width=4)
        ball(d, shoulder, limb * 0.95)
        ball(d, elbow, limb * 0.6)
        ball(d, wrist, limb * 0.45)

    # 목과 머리(눈높이 가이드 포함)
    neck_w = hu * 0.17
    d.rectangle([cx - neck_w, y("chin") - hu * 0.15, cx + neck_w, sh + hu * 0.05], fill=FILL, outline=LINE, width=4)
    scale = p.get("head_scale", 1.0)
    hw = p["head_w"] * hu / 2 * scale
    head_top = y("chin") - (y("chin") - top) * scale
    d.ellipse([cx - hw, head_top, cx + hw, y("chin")], fill=FILL, outline=LINE, width=4)
    if labels:
        eye = head_top + hu * scale * 0.55
        d.line([(cx - hw, eye), (cx + hw, eye)], fill=LINE, width=2)
        d.line([(cx, head_top), (cx, y("chin"))], fill=LINE, width=2)
    return img


def control_image(age):
    """ControlNet 윤곽선 입력: 검은 바탕에 바깥 윤곽만 흰 선. 관절 구슬 같은 안쪽 선은 넣지 않는다."""
    mask = draw_guide(age, labels=False).getchannel("A").point(lambda a: 255 if a > 0 else 0)
    eroded = mask.filter(ImageFilter.MinFilter(7))
    return ImageChops.subtract(mask, eroded)


def main(out):
    out.mkdir(parents=True, exist_ok=True)
    images = {}
    for age in AGES:
        images[age] = draw_guide(age)
        images[age].save(out / f"daughter_{age}_bodyguide.png")
        control_image(age).save(out / f"daughter_{age}_bodyguide_control.png")

    sheet = Image.new("RGBA", (W * 3, H), (255, 255, 255, 255))
    for i, age in enumerate(AGES):
        sheet.alpha_composite(images[age], (W * i, 0))
    sheet.save(out / "daughter_bodyguide_sheet.png")
    print("\n".join(str(p) for p in sorted(out.glob("daughter_*bodyguide*.png"))))


if __name__ == "__main__":
    main(Path(sys.argv[1] if len(sys.argv) > 1 else "art-source/guides"))
