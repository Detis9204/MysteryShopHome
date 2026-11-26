"""사용자가 그린 체형 기준 그림(art-source/reference/daughter_<나이대>.png) 위에 의상만 입힌다. 얼굴·머리·몸 비율은 그대로.

사용법: python tools/comfy_ref_outfit.py <나이대> <winter|summer> <출력이름> <시드> "<의상 프롬프트>" [--neg "<추가 제외>"]
준비: art-source/reference/daughter_<나이대>_kps.json, _pose.png (DWPose로 뽑은 관절 좌표·뼈대 그림)
결과: art-source/base/<출력이름>.png (기준 그림과 같은 832 × 1216)

기준 그림은 체형을 잡기 위한 작업용 그림이다. 결과는 목 아래부터 발까지 모두 의상으로 다시 그린다.
뼈대 방식(comfy_posed_outfit.py)은 코드로 정한 체형표를 따라서 청년기 비율이 계속 어색했다(2026-11-05, 사용자 지적).
"""
import json, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import OUTPUT, upload  # noqa: E402
from comfy_posed_outfit import build, run, silhouette  # noqa: E402

REF = Path("art-source/reference")
BASE = Path("art-source/base")
# [조정값] 다시 그리기 시작 위치(코~목 사이 비율), 허리 위치(목~엉덩이 비율), 치마 밑단(무릎~발목 비율), 치마 폭(엉덩이 관절 폭 대비)
NECK_START = 0.6
WAIST_AT = 0.55
HEM = {"winter": 0.1, "summer": 0.05, "midi": 0.4, "long": 0.85}   # long: 발목 가까이 내려오는 긴 치마(한복 치마 등)
SKIRT_TOP_W, SKIRT_HEM_W = 0.85, 1.15
SLEEVE_AT = {"winter": 1.0, "summer": 0.45}    # 소매 끝(어깨~손목 비율). 동복은 손목까지
SOCK_AT = 0.7                                 # 양말 시작(무릎~발목 비율)
# [조정값] 영역별 다시 그리는 정도(DifferentialDiffusion)
DN = {"top": 0.95, "skirt": 0.85, "legs": 0.3, "feet": 0.8}
GROW = 25
COLORS = {"winter": {"top": "#6a7896", "skirt": "#a9bcd6"},
          "summer": {"top": "#f4f6fa", "skirt": "#a9bcd6"}}
SOCK, SHOE = "#f7f7f7", "#8a5a3c"


def keypoints(age):
    d = json.load(open(REF / f"daughter_{age}_kps.json", encoding="utf-8"))[0]
    k = d["people"][0]["pose_keypoints_2d"]
    names = ["nose", "neck", "rsh", "rel", "rwr", "lsh", "lel", "lwr", "rhip", "rkn", "rank", "lhip", "lkn", "lank"]
    return {n: (k[i * 3], k[i * 3 + 1]) for i, n in enumerate(names)}


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def is_hair(c):
    r, g, b = c
    return g - b >= 22 and r + g + b < 640


def plan(img, age, season):
    """미리 칠한 그림, 영역별 다시 그리는 정도(회색 마스크), 치마 윤곽선을 만든다."""
    k = keypoints(age)
    start = k["nose"][1] + (k["neck"][1] - k["nose"][1]) * NECK_START
    sh_y = min(k["rsh"][1], k["lsh"][1])
    waist = k["neck"][1] + (k["rhip"][1] + k["lhip"][1]) / 2 * 0 + ((k["rhip"][1] + k["lhip"][1]) / 2 - k["neck"][1]) * WAIST_AT
    knee = (k["rkn"][1] + k["lkn"][1]) / 2
    ankle = (k["rank"][1] + k["lank"][1]) / 2
    cx = (k["rhip"][0] + k["lhip"][0]) / 2
    span = k["lhip"][0] - k["rhip"][0]
    hem = knee + (ankle - knee) * HEM[season]
    skirt = [(cx - span * SKIRT_TOP_W, waist), (cx - span * SKIRT_HEM_W, hem),
             (cx + span * SKIRT_HEM_W, hem), (cx + span * SKIRT_TOP_W, waist)]
    wrist = (k["rwr"][1] + k["lwr"][1]) / 2
    sleeve = sh_y + (wrist - sh_y) * SLEEVE_AT[season]
    torso_l, torso_r = k["rel"][0] + span * 0.25, k["lel"][0] - span * 0.25
    sock = knee + (ankle - knee) * SOCK_AT

    sil = silhouette(img)
    out, ins = img.copy(), sil.load()
    px = out.load()
    top_c, sk_c = rgb(COLORS[season]["top"]), rgb(COLORS[season]["skirt"])
    for y in range(int(sh_y - 10), img.height):
        for x in range(img.width):
            c = px[x, y]
            if not ins[x, y] or sum(c) < 450 or is_hair(c):
                continue   # 바깥·선·머리카락은 그대로
            if y <= sleeve or (torso_l < x < torso_r and y <= waist + 20):
                px[x, y] = top_c
            elif y > ankle + (ankle - knee) * 0.05:
                px[x, y] = rgb(SHOE)
            elif y > sock:
                px[x, y] = rgb(SOCK)
    ImageDraw.Draw(out).polygon(skirt, fill=sk_c)

    # 다시 그리는 정도: 윗옷(넓혀서 소매가 팔보다 굵어질 수 있게) > 발 > 치마 > 다리
    grown = sil.filter(ImageFilter.MaxFilter(GROW // 2 * 2 + 1))
    mask = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(mask)
    mask.paste(int(255 * DN["legs"]), (0, 0), grown)
    feet = Image.new("L", img.size, 0)
    ImageDraw.Draw(feet).rectangle([0, sock - 10, img.width, img.height], fill=255)
    mask.paste(int(255 * DN["feet"]), (0, 0), ImageChops_and(grown, feet))
    top = Image.new("L", img.size, 0)
    ImageDraw.Draw(top).rectangle([0, start, img.width, max(sleeve, waist) + 20], fill=255)
    mask.paste(int(255 * DN["top"]), (0, 0), ImageChops_and(grown, top))
    sk = Image.new("L", img.size, 0)
    ImageDraw.Draw(sk).polygon(skirt, fill=255)
    mask.paste(int(255 * DN["skirt"]), (0, 0), sk.filter(ImageFilter.MinFilter(9)))
    d.rectangle([0, 0, img.width, start], fill=0)   # 머리·얼굴은 건드리지 않음
    line = Image.new("RGB", img.size, "black")
    ImageDraw.Draw(line).line(skirt + [skirt[0]], fill="white", width=5)
    return out, mask, line


def ImageChops_and(a, b):
    from PIL import ImageChops
    return ImageChops.multiply(a, b)


def main(age, season, prefix, seed, outfit, extra_neg=""):
    img = Image.open(REF / f"daughter_{age}.png").convert("RGB")
    src, mask, line = plan(img, age, season)
    tmp = BASE / "_tmp"
    tmp.mkdir(exist_ok=True)
    src.save(tmp / f"{prefix}_in.png")
    mask.save(tmp / f"{prefix}_mask.png")
    line.save(tmp / f"{prefix}_skirt.png")
    Image.open(REF / f"daughter_{age}_pose.png").convert("RGB").resize(img.size, Image.LANCZOS).save(tmp / f"{prefix}_pose.png")
    name = run(build(prefix, seed, upload(tmp / f"{prefix}_in.png"), upload(tmp / f"{prefix}_mask.png"),
                     upload(tmp / f"{prefix}_pose.png"), upload(tmp / f"{prefix}_skirt.png"), outfit, extra_neg))
    gen = Image.open(OUTPUT / name).convert("RGB").resize(img.size, Image.LANCZOS)
    soft = mask.point(lambda v: 255 if v else 0).filter(ImageFilter.GaussianBlur(2))
    result = img.copy()
    result.paste(gen, (0, 0), soft)
    result.save(BASE / f"{prefix}.png")
    print(BASE / f"{prefix}.png")


if __name__ == "__main__":
    args = sys.argv[1:]
    extra_neg = ""
    if "--neg" in args:
        i = args.index("--neg")
        extra_neg = args[i + 1]
        args = args[:i] + args[i + 2:]
    main(args[0], args[1], args[2], int(args[3]), args[4], extra_neg)
