"""그림 손질(색만, 코드로): 회색으로 나온 치마에 색 입히기, 청년기 묶은 머리끝 초록빛 바로잡기.
AI로 몸·옷을 다시 그리지 않는다. 픽셀 색상(색조·채도)만 바꾸고 밝기(명암·주름)는 그대로 둔다.

사용법:
  python tools/comfy_touchup.py skirt <그림.png> <#색> <출력.png>     회색 치마 → 지정한 색(주름 명암 유지)
  python tools/comfy_touchup.py hairtip <그림.png> <출력.png>          묶은 머리끝의 초록·연두빛 → 머리색
  python tools/comfy_touchup.py sheet <출력.png> <그림.png> ...        나란히 놓은 확인 그림
그림은 832×1216(comfy_ref_draw 결과) 기준.
"""
import colorsys
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter
sys.path.insert(0, str(Path(__file__).parent))

# [조정값] 치마로 볼 높이(그림 높이 비율), 회색으로 볼 채도 한도·밝기 범위
SKIRT_Y = (0.30, 0.74)
GRAY_SAT, GRAY_V = 0.12, (0.18, 0.90)
# [조정값] 머리끝을 찾을 자리(832×1216 기준, 목 오른쪽 아래로 내려온 묶은 머리), 초록빛 색조 범위(도)
HAIRTIP_BOX = (470, 200, 640, 360)
GREEN_HUE = (65, 150)   # 45부터 잡으면 노란 가디건(약 55도)까지 바꿨다
TIP_SAT = (0.08, 0.34)   # [조정값] 머리끝 초록빛의 채도 범위. 더 진한 초록(작업복 앞치마 등)은 옷이라 건드리지 않음
HAIR_SAMPLE = (0.42, 0.10)   # 머리색을 잴 자리(정수리 근처, 폭·높이 비율)


def hsv(px):
    r, g, b = (c / 255 for c in px)
    return colorsys.rgb_to_hsv(r, g, b)


def skirt(src, color, out):
    img = Image.open(src).convert("RGB")
    w, h = img.size
    tr, tg, tb = (int(color.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4))
    th, ts, tv = colorsys.rgb_to_hsv(tr, tg, tb)
    px = img.load()
    mask = Image.new("L", img.size, 0)
    mp = mask.load()
    vals = []
    for y in range(int(h * SKIRT_Y[0]), int(h * SKIRT_Y[1])):
        for x in range(w):
            hh, s, v = hsv(px[x, y])
            if s < GRAY_SAT and GRAY_V[0] < v < GRAY_V[1]:
                mp[x, y] = 255
                vals.append(v)
    # 큰 덩어리만(셔츠 그림자 같은 작은 회색은 빼기)
    mask = mask.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(9))
    vals.sort()
    mid = vals[len(vals) // 2] if vals else 0.6
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            if mp[x, y]:
                _, s, v = hsv(px[x, y])
                if s > GRAY_SAT * 1.5:
                    continue
                nv = min(1.0, v * tv / mid)          # 가운데 밝기를 목표색 밝기로, 명암 비율 유지
                ns = ts * (0.6 + 0.4 * min(1.0, v / mid))
                r, g, b = colorsys.hsv_to_rgb(th, ns, nv)
                px[x, y] = (round(r * 255), round(g * 255), round(b * 255))
    img.save(out)
    print(out)


def hairtip(src, out):
    img = Image.open(src).convert("RGB")
    w, h = img.size
    px = img.load()
    hx, hy = int(w * HAIR_SAMPLE[0]), int(h * HAIR_SAMPLE[1])
    samples = [hsv(px[x, y]) for x in range(hx - 20, hx + 20) for y in range(hy - 10, hy + 10)]
    samples = [s for s in samples if 0.05 < s[1] < 0.5 and 0.3 < s[2] < 0.9]
    hair_h = sorted(s[0] for s in samples)[len(samples) // 2] if samples else 30 / 360
    hair_s = sorted(s[1] for s in samples)[len(samples) // 2] if samples else 0.22
    x0, y0, x1, y1 = HAIRTIP_BOX
    n = 0
    for y in range(y0, y1):
        for x in range(x0, x1):
            hh, s, v = hsv(px[x, y])
            if GREEN_HUE[0] / 360 <= hh <= GREEN_HUE[1] / 360 and TIP_SAT[0] < s < TIP_SAT[1]:
                r, g, b = colorsys.hsv_to_rgb(hair_h, min(s, hair_s * 1.2), v)
                px[x, y] = (round(r * 255), round(g * 255), round(b * 255))
                n += 1
    img.save(out)
    print(out, f"바꾼 픽셀 {n}개, 머리 색조 {hair_h * 360:.0f}도")


def sheet(out, paths):
    ims = [Image.open(p).convert("RGB") for p in paths]
    cell_w = 300
    cell_h = int(cell_w * ims[0].height / ims[0].width)
    S = Image.new("RGB", (cell_w * len(ims), cell_h), "white")
    for i, im in enumerate(ims):
        S.paste(im.resize((cell_w, cell_h), Image.LANCZOS), (i * cell_w, 0))
    S.save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "skirt":
        skirt(a[1], a[2], a[3])
    elif a[0] == "hairtip":
        hairtip(a[1], a[2])
    elif a[0] == "sheet":
        sheet(a[1], a[2:])


DEGREEN_LIFT = 0.95   # [조정값] 얼룩을 옷 밝기의 몇 배까지 올릴지


def degreen(src, box, sample, out):
    """box 안의 초록·회녹 얼룩을 sample 자리 색(옷 바탕색)의 색조·채도로 바꾼다. 유년기 겨울 바지 무릎 얼룩(2026-11-20)."""
    img = Image.open(src).convert("RGB")
    px = img.load()
    sh, ss, sv = hsv(px[sample[0], sample[1]])
    x0, y0, x1, y1 = box
    n = 0
    for y in range(y0, y1):
        for x in range(x0, x1):
            hh, s, v = hsv(px[x, y])
            if GREEN_HUE[0] / 360 <= hh <= GREEN_HUE[1] / 360 and 0.04 < s < 0.5 and v > 0.35:   # 짙은 선은 남김
                r, g, b = colorsys.hsv_to_rgb(sh, ss, max(v, sv * DEGREEN_LIFT))   # 얼룩은 옷 밝기 가까이 올린다
                px[x, y] = (round(r * 255), round(g * 255), round(b * 255))
                n += 1
    img.save(out)
    print(out, f"바꾼 픽셀 {n}개")


if __name__ == "__main__" and sys.argv[1] == "degreen":
    degreen(sys.argv[2], tuple(int(v) for v in sys.argv[3].split(",")), tuple(int(v) for v in sys.argv[4].split(",")), sys.argv[5])


def lift(src, box, sample, out, v_range=(0.6, 0.82)):
    """box 안에서 옷과 같은 색조인데 둥글게 어두운 얼룩(밝기 v_range)을 sample 자리 밝기로 올린다.
    유년기 겨울 바지 무릎의 회색 얼룩은 초록이 아니라 같은 베이지가 어두워진 것이었다(2026-11-20)."""
    img = Image.open(src).convert("RGB")
    px = img.load()
    sh, ss, sv = hsv(px[sample[0], sample[1]])
    mask = Image.new("L", img.size, 0)
    mp = mask.load()
    x0, y0, x1, y1 = box
    for y in range(y0, y1):
        for x in range(x0, x1):
            hh, s, v = hsv(px[x, y])
            if abs(hh - sh) < 12 / 360 and abs(s - ss) < 0.06 and v_range[0] < v < v_range[1]:
                mp[x, y] = 255
    mask = mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.5))
    fill = Image.new("RGB", img.size, tuple(round(c * 255) for c in colorsys.hsv_to_rgb(sh, ss, sv)))
    img = Image.composite(fill, img, mask)
    img.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "lift":
    lift(sys.argv[2], tuple(int(v) for v in sys.argv[3].split(",")), tuple(int(v) for v in sys.argv[4].split(",")), sys.argv[5])


def lengthen_skirt(src, age, out, color, prompt, seed=1, hem="winter", denoise=0.8):
    """짧게 나온 치마를 무릎 길이로 덮어 그린다: 치마 자리(comfy_ref_draw의 치마 다각형)를 치마 색으로 먼저 칠하고 그 자리만 다시 그림.
    다리를 옷으로 덮는 방향만 하고 몸은 다시 그리지 않는다. 청년기 봄 평상복이 가디건 때문에 계속 짧게 나왔다(2026-11-20)."""
    from comfy_ref_draw import skirt_polygon
    from comfy_screen_art import base_wf, run
    from comfy_guided import OUTPUT, upload
    from comfy_outfit import NEG
    img = Image.open(src).convert("RGB")
    poly = skirt_polygon(age, hem)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    block = img.copy()
    ImageDraw.Draw(block).polygon(poly, fill=tuple(int(color.lstrip("#")[i:i + 2], 16) for i in (0, 2, 4)))
    keep_top = Image.new("L", img.size, 0)                       # 허리 위(가디건 밑단)는 원래 그림을 살린다
    ImageDraw.Draw(keep_top).rectangle((0, 0, img.width, int(poly[0][1]) + 20), fill=255)
    block.paste(img, (0, 0), keep_top)
    mask = ImageChops.subtract(mask, keep_top).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(4))
    tmp = Path(src).parent / "_tmp"
    tmp.mkdir(exist_ok=True)
    block.save(tmp / "_skirt_in.png"); mask.convert("RGB").save(tmp / "_skirt_mask.png")
    wf = base_wf("skirtfix", seed, "1girl, solo, standing, white background, " + prompt, img.width, img.height,
                 NEG + ", (miniskirt:1.4), (short skirt:1.4), bare thighs")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmp / "_skirt_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmp / "_skirt_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = denoise
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "lengthen":
    lengthen_skirt(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5], sys.argv[6], int(sys.argv[7]) if len(sys.argv) > 7 else 1)


# [조정값] 너무 진하게 나온 초록 체크 치마를 차분하게: 채도 배율, 밝기 배율
CALM_SAT, CALM_VAL = 0.5, 1.04


def calm(src, out):
    """치마 높이(SKIRT_Y)의 진한 초록·연두를 채도만 낮춘다. 사춘기·청년기 가을 체크 치마가 형광 연두로 나왔다(2026-11-20)."""
    img = Image.open(src).convert("RGB")
    w, h = img.size
    px = img.load()
    for y in range(int(h * SKIRT_Y[0]), int(h * SKIRT_Y[1])):
        for x in range(w):
            hh, s, v = hsv(px[x, y])
            if 50 / 360 <= hh <= 160 / 360 and s > 0.25:
                r, g, b = colorsys.hsv_to_rgb(hh, s * CALM_SAT, min(1.0, v * CALM_VAL))
                px[x, y] = (round(r * 255), round(g * 255), round(b * 255))
    img.save(out)
    print(out)


def to_canvas(src, age, out, ref=None):
    """832×1216 그림 → 1200×2400 공통 캔버스(흰 배경 투명, 키 cm × 12px, 발끝 바닥선).
    ref(같은 나이대 기준 그림, 보통 봄 평상복)를 주면 그 그림의 윤곽으로 정한 배율·위치를 그대로 쓴다.
    옷마다 윤곽 폭으로 가운데를 맞추면 머리가 옷마다 몇 px씩 옆으로 밀려 얼굴 조각이 어긋났다(2026-11-20)."""
    from export_character_art import CANVAS_H, CANVAS_W, FLOOR, remove_white_background
    heights = {"teen": 152, "young": 160}   # make_body_guide.py 표와 같게
    cut = remove_white_background(Image.open(src).convert("RGB"))
    base = remove_white_background(Image.open(ref or src).convert("RGB"))
    box = base.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox()
    scale = heights[age] * 12 / (box[3] - box[1])
    ox = (CANVAS_W - (box[2] - box[0]) * scale) / 2 - box[0] * scale
    oy = FLOOR - box[3] * scale
    big = cut.resize((round(cut.width * scale), round(cut.height * scale)), Image.LANCZOS)
    canvas = Image.new("RGBA", (CANVAS_W, CANVAS_H), (0, 0, 0, 0))
    canvas.alpha_composite(big, (round(ox), round(oy)))
    canvas.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "calm":
    calm(sys.argv[2], sys.argv[3])
if __name__ == "__main__" and sys.argv[1] == "canvas":
    to_canvas(sys.argv[2], sys.argv[3], sys.argv[4], sys.argv[5] if len(sys.argv) > 5 else None)
