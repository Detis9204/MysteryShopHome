"""딸의 기본 바디(단색 실루엣)와 고정 머리 레이어를 만든다. docs/06-art.md "기본 프리셋으로 의상 양산".

사용법: python tools/daughter_base.py <나이대> [머리를 딸 스탠딩 PNG(공통 캔버스)] [--redraw]
프리셋(art-source/presets/, 직접 고쳐도 됨):
  daughter_<나이대>_body.png      단색 바디(투명 배경). 이 파일의 모양이 곧 의상 영역의 기준
  daughter_<나이대>_head.png      고정 머리(아래쪽 띠는 서서히 투명)
  daughter_<나이대>_landmarks.png 무릎·팔꿈치·손목·발목 표시선(검은 바탕에 흰 선, AI 입력용)
  파일이 있으면 그대로 쓰고, 없거나 --redraw를 주면 코드로 다시 그려 저장한다.
결과(art-source/base/):
  daughter_<나이대>_body.png     단색 실루엣(피부색 + 바깥 윤곽선만, 몸의 세부는 그리지 않음)
  daughter_<나이대>_head.png     머리카락·얼굴(턱 아래는 잘라 냄)
  daughter_<나이대>_base.png     두 장을 겹친 기본 프리셋(의상 작업의 바탕)
  daughter_<나이대>_bodymask.png 의상을 그릴 영역(목부터 발끝까지, 몸보다 조금 넓게, 흰색)
바디는 AI가 아니라 이 코드로 그린다. 위치·굵기는 make_body_guide.py의 AGES 표를 그대로 쓴다.
"""
import sys
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from make_body_guide import AGES, GROUND, H, PX_PER_CM, W  # noqa: E402

SKIN = (252, 228, 220, 255)
OUTLINE = (196, 150, 140, 255)
OUT = Path("art-source/base")
PRESETS = Path("art-source/presets")   # 직접 고칠 수 있는 바디·머리 프리셋(코드가 덮어쓰지 않음)


def landmarks(age):
    p = AGES[age]
    total = p["height"] * PX_PER_CM
    hu = total / p["heads"]
    return p, hu, GROUND - total


def head_scale(age):
    return AGES[age].get("head_scale", 1.0)


def source_cut(age):
    """원본 스탠딩에서 머리를 잘라 낼 높이: 턱 바로 위(옷깃이 머리 레이어에 섞이지 않게)."""
    p, hu, top = landmarks(age)
    return int(top + p["chin"] * hu - hu * 0.03)


def head_cut(age):
    """프리셋에서 머리 레이어가 끝나는 높이(머리 배율 반영, 턱 위치는 고정)."""
    p, hu, top = landmarks(age)
    return int(top + p["chin"] * hu - hu * 0.03 * head_scale(age))


def blend_band(age):
    """머리 레이어 아래쪽에서 목으로 서서히 넘어가는 띠의 높이(px)."""
    p, hu, top = landmarks(age)
    return int(hu * 0.07 * head_scale(age))


def limb(d, points):
    """(x, y, 반지름) 점들을 둥글게 이어 팔다리 한 줄기를 그린다. 관절이 튀어나오지 않게 반지름을 이어 붙인다."""
    for (x0, y0, r0), (x1, y1, r1) in zip(points, points[1:]):
        steps = max(2, int(abs(y1 - y0) / 4))
        for i in range(steps + 1):
            t = i / steps
            x, y, r = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r0 + (r1 - r0) * t
            d.ellipse([x - r, y - r, x + r, y + r], fill=255)


def body_mask(age):
    p, hu, top = landmarks(age)
    y = lambda k: top + p[k] * hu
    half = lambda k: p[k] * hu / 2
    cx, L = W / 2, hu * p["limb"]
    mask = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(mask)
    joints = {"L": L, "knee": [], "elbow": [], "wrist": [], "ankle": []}

    sh, ch, wa, cr = y("shoulder"), y("chest"), y("waist"), y("crotch")
    # 목
    neck = hu * 0.13
    d.rectangle([cx - neck, y("chin") - hu * 0.2, cx + neck, sh + hu * 0.1], fill=255)
    # 몸통: 목 밑 → 어깨 경사 → 겨드랑이 → 허리 → 엉덩이 → 가랑이
    d.polygon([
        (cx - neck * 1.3, sh - hu * 0.02), (cx + neck * 1.3, sh - hu * 0.02),
        (cx + half("shoulder_w") * 0.92, sh + hu * 0.06), (cx + half("chest_w"), ch),
        (cx + half("waist_w"), wa), (cx + half("hip_w"), cr - hu * 0.2),
        (cx + half("hip_w") * 0.92, cr - hu * 0.02), (cx + L * 0.4, cr + hu * 0.04),
        (cx - L * 0.4, cr + hu * 0.04), (cx - half("hip_w") * 0.92, cr - hu * 0.02),
        (cx - half("hip_w"), cr - hu * 0.2), (cx - half("waist_w"), wa),
        (cx - half("chest_w"), ch), (cx - half("shoulder_w") * 0.92, sh + hu * 0.06),
    ], fill=255)

    for s in (-1, 1):
        # 팔: 어깨 → 팔꿈치 → 손목 → 손(손목보다 조금 넓은 둥근 모양)
        shoulder = (cx + s * half("shoulder_w") * 0.8, sh + hu * 0.12, L * 0.95)
        elbow = (cx + s * (half("shoulder_w") * 0.92 + L * 0.3), y("waist"), L * 0.66)
        wrist = (cx + s * (half("hip_w") + L * 0.9), y("wrist"), L * 0.5)
        mid = lambda a, b, t, r: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, r)
        # 위팔은 어깨 쪽이 두툼하고, 아래팔은 팔꿈치 바로 아래가 조금 볼록하다
        limb(d, [shoulder, mid(shoulder, elbow, 0.35, L * 0.85), elbow,
                 mid(elbow, wrist, 0.25, L * 0.7), wrist])
        joints["elbow"].append((elbow[0], elbow[1], s))
        joints["wrist"].append((wrist[0], wrist[1], s))
        hand_len = hu * p["hand"]
        d.ellipse([wrist[0] - L * 0.66, wrist[1] - L * 0.2, wrist[0] + L * 0.66, wrist[1] + hand_len], fill=255)

        # 다리: 엉덩이 → 허벅지(위가 두툼) → 무릎(조금 잘록) → 종아리(바깥쪽이 볼록) → 발목
        hx = cx + s * half("hip_w") * 0.5
        kx = cx + s * half("hip_w") * 0.48
        ax = cx + s * half("hip_w") * 0.5
        kn, an = y("knee"), y("ankle")
        thigh = kn - cr
        shin = an - kn
        limb(d, [(hx, cr - hu * 0.15, L * 1.6), (hx, cr + thigh * 0.25, L * 1.5), (hx - s * L * 0.05, cr + thigh * 0.6, L * 1.3),
                 (kx, kn - thigh * 0.1, L * 1.02), (kx, kn, L * 0.96),
                 (kx + s * L * 0.08, kn + shin * 0.15, L * 1.02), (kx + s * L * 0.12, kn + shin * 0.35, L * 1.1),
                 (ax + s * L * 0.05, kn + shin * 0.65, L * 0.8), (ax, an, L * 0.56)])
        joints["knee"].append((kx, kn, s))
        joints["ankle"].append((ax, an, s))
        # 발(정면에서 본 모양)
        d.polygon([(ax - L * 0.5, an), (ax + L * 0.5, an), (ax + s * L * 0.25 + L * 0.85, GROUND - L * 0.15),
                   (ax + s * L * 0.25 + L * 0.7, GROUND), (ax + s * L * 0.25 - L * 0.7, GROUND),
                   (ax + s * L * 0.25 - L * 0.85, GROUND - L * 0.15)], fill=255)

    # 모서리를 매끈하게
    return mask.filter(ImageFilter.GaussianBlur(5)).point(lambda v: 255 if v > 128 else 0), joints


def landmark_lines(joints):
    """무릎·팔꿈치·손목·발목 위치를 알려 주는 짧은 표시선(흰색 = 선). 의상 길이의 기준점이 된다."""
    L = joints["L"]
    lines = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(lines)
    for x, y, s in joints["knee"]:            # 무릎뼈 윗선·아랫선
        d.arc([x - L * 0.5, y - L * 0.55, x + L * 0.5, y + L * 0.2], 200, 340, fill=255, width=3)
        d.arc([x - L * 0.42, y - L * 0.25, x + L * 0.42, y + L * 0.45], 30, 150, fill=255, width=3)
    for x, y, s in joints["elbow"]:           # 팔꿈치 안쪽 주름
        d.arc([x - L * 0.35, y - L * 0.2, x + L * 0.35, y + L * 0.2], 20, 160, fill=255, width=3)
    for x, y, s in joints["wrist"]:           # 손목 주름
        d.line([(x - L * 0.35, y + L * 0.05), (x + L * 0.35, y + L * 0.05)], fill=255, width=3)
    for x, y, s in joints["ankle"]:           # 안쪽·바깥쪽 복사뼈
        for side in (-1, 1):
            bx = x + side * L * 0.42
            d.arc([bx - L * 0.15, y - L * 0.1, bx + L * 0.15, y + L * 0.2], 90 - side * 90, 270 - side * 90,
                  fill=255, width=3)
    return lines


SHADE = (238, 198, 188, 255)


def body_layer(age):
    mask, joints = body_mask(age)
    lines = ImageChops.multiply(landmark_lines(joints), mask.filter(ImageFilter.MinFilter(5)))
    edge = ImageChops.subtract(mask, mask.filter(ImageFilter.MinFilter(5)))
    layer = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    layer.paste(Image.new("RGBA", mask.size, SKIN), (0, 0), mask)
    # 입체감: 가장자리로 갈수록 살짝 어두운 피부색(원통 모양 음영). 세부 묘사는 넣지 않는다.
    _, hu, _ = landmarks(age)
    inner = mask.filter(ImageFilter.GaussianBlur(hu * 0.07))
    rim = ImageChops.multiply(ImageChops.invert(inner), mask).point(lambda v: min(255, int(v * 1.6)))
    layer.paste(Image.new("RGBA", mask.size, SHADE), (0, 0), rim)
    layer.paste(Image.new("RGBA", mask.size, OUTLINE), (0, 0), ImageChops.lighter(edge, lines))
    lines.save(OUT / f"daughter_{age}_landmarks.png")
    return layer, mask


def head_layer(age, source):
    img = Image.open(source).convert("RGB")
    head = img.crop((0, 0, img.width, source_cut(age)))
    # 바깥 배경만 투명하게(머리카락 안쪽의 밝은 부분은 남김). 배경이 흰색이 아닐 때도 있어 위쪽 여러 곳에서 채운다.
    marker = (255, 0, 255)
    for x in range(0, head.width, 40):
        if head.getpixel((x, 2)) != marker:
            ImageDraw.floodfill(head, (x, 2), marker, thresh=24)
    for yy in range(0, head.height, 40):
        for x in (2, head.width - 3):
            if head.getpixel((x, yy)) != marker:
                ImageDraw.floodfill(head, (x, yy), marker, thresh=24)
    # 턱 근처(머리카락 사이로 보이는 배경)는 거의 흰색이면 배경으로 본다. 눈의 흰자는 이보다 위에 있다.
    p, hu, top = landmarks(age)
    band_top = int(top + p["chin"] * hu - hu * 0.3)
    rgba = head.convert("RGBA")
    alpha = Image.new("L", rgba.size, 255)
    alpha.putdata([0 if px[:3] == marker or (i // rgba.width >= band_top and min(px[:3]) > 232) else 255
                   for i, px in enumerate(rgba.get_flattened_data())])
    rgba.putalpha(alpha)

    # 머리 배율: 턱 가운데를 기준점으로 줄이거나 키운다
    scale = head_scale(age)
    chin = top + p["chin"] * hu
    if scale != 1.0:
        rgba = rgba.resize((round(rgba.width * scale), round(rgba.height * scale)), Image.LANCZOS)
    ox = round(W / 2 - (W / 2) * scale)
    oy = round(chin - chin * scale)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    layer.paste(rgba, (ox, oy), rgba)

    # 아래쪽 띠는 서서히 투명하게: 의상 단계에서 새로 그린 목과 자연스럽게 섞인다
    a = layer.getchannel("A")
    cut, band = head_cut(age), blend_band(age)
    fade = Image.new("L", layer.size, 255)
    fd = ImageDraw.Draw(fade)
    for row in range(band):
        fd.line([(0, cut - band + row), (W, cut - band + row)], fill=round(255 * (1 - row / band)))
    fd.rectangle([0, cut, W, H], fill=0)
    layer.putalpha(ImageChops.multiply(a, fade))
    return layer


def load_or_make_presets(age, source, redraw):
    """바디·머리 프리셋은 art-source/presets/에 따로 둔다. 파일이 있으면 그대로 쓰고(직접 고친 내용 보존),
    없거나 --redraw를 주면 코드로 다시 그려 그 폴더에 저장한다."""
    PRESETS.mkdir(parents=True, exist_ok=True)
    body_path = PRESETS / f"daughter_{age}_body.png"
    marks_path = PRESETS / f"daughter_{age}_landmarks.png"
    head_path = PRESETS / f"daughter_{age}_head.png"

    if redraw or not body_path.exists():
        body, _ = body_layer(age)
        body.save(body_path)
        Image.open(OUT / f"daughter_{age}_landmarks.png").save(marks_path)
    body = Image.open(body_path).convert("RGBA")
    Image.open(marks_path).save(OUT / f"daughter_{age}_landmarks.png")   # 의상 단계에서 쓰는 사본
    mask = body.getchannel("A").point(lambda a: 255 if a > 0 else 0)

    if redraw or not head_path.exists():
        if not source:
            raise SystemExit(f"{head_path}가 없어서 머리를 잘라 낼 스탠딩 그림이 필요합니다")
        head_layer(age, source).save(head_path)
    head = Image.open(head_path).convert("RGBA")
    return body, mask, head


def main(age, source=None, redraw=False):
    OUT.mkdir(parents=True, exist_ok=True)
    body, mask, head = load_or_make_presets(age, source, redraw)
    base = Image.new("RGBA", body.size, (255, 255, 255, 255))
    base.alpha_composite(body)
    base.alpha_composite(head)
    body.save(OUT / f"daughter_{age}_body.png")
    head.save(OUT / f"daughter_{age}_head.png")
    base.convert("RGB").save(OUT / f"daughter_{age}_base.png")
    # 의상 영역: 목(머리 레이어 바로 아래)부터 발끝까지, 몸보다 조금 넓게
    area = mask.filter(ImageFilter.MaxFilter(61))
    # 턱 아래 섞임 띠까지 다시 그리는 영역에 넣는다(완성 그림에서 머리 레이어가 그 위에 서서히 겹쳐짐)
    ImageDraw.Draw(area).rectangle([0, 0, area.width, head_cut(age) - blend_band(age)], fill=0)
    # 머리 레이어에서 잘린 긴 머리카락(묶은 머리 등)이 있으면 그 자리만 아래로 띠를 더해 이어 그리게 한다.
    # 머리카락이 잘린 곳이 없으면 띠를 넣지 않는다(넣으면 AI가 없던 머리카락을 지어냄).
    p, hu, top = landmarks(age)
    row = head_cut(age) - blend_band(age) - 2
    neck = hu * 0.13
    alpha = head.getchannel("A")
    hair_x = [x for x in range(W) if alpha.getpixel((x, row)) > 0 and abs(x - W / 2) > neck * 1.3]
    if hair_x:
        ImageDraw.Draw(area).rectangle([min(hair_x) - 20, head_cut(age) - blend_band(age),
                                        max(hair_x) + 20, head_cut(age) + hu * 0.8], fill=255)
    area.save(OUT / f"daughter_{age}_bodymask.png")
    print(OUT / f"daughter_{age}_base.png")


if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if a != "--redraw"]
    main(args[0], args[1] if len(args) > 1 else None, "--redraw" in sys.argv)
