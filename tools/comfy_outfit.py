"""기본 프리셋(단색 바디 + 고정 머리) 위에 의상만 그린다. 머리는 픽셀 그대로 남는다.

사용법: python tools/comfy_outfit.py <나이대> <출력이름> <시드> "<의상 프롬프트>" [skirt:mini|knee|midi|long[:#색]] [--neg "<추가 제외>"]
입력: art-source/base/daughter_<나이대>_base.png, _bodymask.png (tools/daughter_base.py로 만든 것)
결과: art-source/base/<출력이름>.png (공통 캔버스)
"""
import json, sys
from pathlib import Path
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import CKPT, LORA, CONTROLNET, OUTPUT, run, upload  # noqa: E402

BASE = Path("art-source/base")
STYLE = ("yoneyama_mai, masterpiece, best quality, (pastel colors:1.3), (washed out:1.2), (colored lineart:1.2), "
         "pastel palette, soft colors, light colors, thin lineart, watercolor (medium), soft shading, "
         "1girl, solo, full body, standing, front view, arms at sides, white background, "
         "light brown hair")   # 턱 아래로 이어 그리는 머리카락 색을 고정
NEG = ("nsfw, nude, underwear, revealing clothes, bare torso, lowres, bad anatomy, bad hands, extra fingers, "
       "text, watermark, black outline, thick lineart, vivid colors, saturated, mannequin, doll joints, "
       "miniskirt, short skirt, thighs, see-through, sheer, transparent clothes, "
       "multicolored hair, gradient hair, blue hair, pink hair")


def crop_box(mask, margin=0.05):
    left, top, right, bottom = mask.getbbox()
    pad = int((bottom - top) * margin)
    y0, y1 = top - pad - int((bottom - top) * 0.3), bottom + pad   # 위쪽에 머리가 들어가게 넉넉히
    y0 = max(0, y0)
    width = round((y1 - y0) * 832 / 1216)
    cx = (left + right) // 2
    return (cx - width // 2, y0, cx - width // 2 + width, y1)


def build(prefix, seed, image_name, mask_name, control_name, outfit, denoise=1.0, extra_neg=""):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{STYLE}, {outfit}"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{NEG}, {extra_neg}" if extra_neg else NEG}},
        "5": {"class_type": "LoadImage", "inputs": {"image": image_name}},
        "6": {"class_type": "LoadImage", "inputs": {"image": mask_name}},
        "7": {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}},
        "8": {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}},
        "9": {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}},
        "10": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}},
        "11": {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["10", 0],
                                                                  "type": "canny/lineart/anime_lineart/mlsd"}},
        "16": {"class_type": "LoadImage", "inputs": {"image": control_name}},
        "12": {"class_type": "ControlNetApplyAdvanced", "inputs": {
            "positive": ["3", 0], "negative": ["4", 0], "control_net": ["11", 0], "image": ["16", 0],
            "strength": 0.8, "start_percent": 0.0, "end_percent": 0.8, "vae": ["1", 2]}},
        "13": {"class_type": "KSampler", "inputs": {
            "model": ["2", 0], "positive": ["12", 0], "negative": ["12", 1], "latent_image": ["9", 0],
            "seed": seed, "steps": 30, "cfg": 5.5, "sampler_name": "euler_ancestral",
            "scheduler": "normal", "denoise": denoise}},
        "14": {"class_type": "VAEDecode", "inputs": {"samples": ["13", 0], "vae": ["1", 2]}},
        "15": {"class_type": "SaveImage", "inputs": {"images": ["14", 0], "filename_prefix": prefix}},
    }


# 의상 길이 기준: 프롬프트만으로는 길이가 지켜지지 않아, 치마 윤곽을 ControlNet 입력에 그려 넣는다.
# 값은 무릎 위치에서 아래로(+) 팔다리 굵기 단위
# atknee: 밑단이 무릎선에 오는 길이(knee는 실제로 종아리 중간까지 내려옴)
SKIRT_HEM = {"mini": -2.5, "atknee": 0.0, "knee": 0.8, "midi": 3.0, "long": 6.0}
FLARE = 0.28   # 치마가 아래로 퍼지는 정도 기본값. 'skirt:knee:#색:0.1'처럼 네 번째 값으로 바꾼다


def skirt_polygon(age, length, flare_k=FLARE):
    from daughter_base import landmarks
    from make_body_guide import W
    p, hu, top = landmarks(age)
    L = hu * p["limb"]
    cx = W / 2
    waist, knee = top + p["waist"] * hu, top + p["knee"] * hu
    hem = knee + SKIRT_HEM[length] * L
    flare = (hem - waist) * flare_k
    return [(cx - p["waist_w"] * hu / 2, waist), (cx - p["hip_w"] * hu / 2 - flare, hem),
            (cx + p["hip_w"] * hu / 2 + flare, hem), (cx + p["waist_w"] * hu / 2, waist)]


def shape_args(shape):
    """'skirt:<길이>[:#색][:퍼짐]' → (길이, 퍼짐)"""
    parts = shape.split(":")
    return parts[1], float(parts[3]) if len(parts) > 3 else FLARE


def outfit_shape(age, shape):
    """'skirt:knee'처럼 적으면 허리에서 그 길이까지 A라인 치마 윤곽(흰 선)을 그린다."""
    from PIL import ImageDraw
    from make_body_guide import W, H
    _, length, *_ = shape.split(":")
    img = Image.new("L", (W, H), 0)
    ImageDraw.Draw(img).line(skirt_polygon(age, *shape_args(shape)), fill=255, width=6)
    return img


def block_colors(base, age, shape):
    """치마 자리를 미리 단색으로 칠해 둔다(색 블로킹). AI가 이 모양을 바탕으로 다시 그리므로 길이가 지켜진다.
    'skirt:knee:#c9def0'처럼 세 번째 값으로 색을 바꿀 수 있다."""
    from PIL import ImageDraw
    parts = shape.split(":")
    color = parts[2] if len(parts) > 2 else "#cfe2f3"
    img = base.copy()
    ImageDraw.Draw(img).polygon(skirt_polygon(age, *shape_args(shape)), fill=color)
    return img


def is_skin(px):
    r, g, b = px[:3]
    return r > 200 and g > 150 and b > 130 and 8 < r - b < 90 and r >= g


def match_neck_color(result, head, age):
    """새로 그린 목의 피부색 평균을 얼굴(턱 근처) 피부색 평균에 맞춘다. 아래로 갈수록 보정을 약하게."""
    from daughter_base import blend_band, head_cut, landmarks
    p, hu, top = landmarks(age)
    cx, neck = result.width // 2, int(hu * 0.13)
    cut, band = head_cut(age), blend_band(age)

    face = [head.getpixel((x, y)) for y in range(int(cut - hu * 0.3), cut - band)
            for x in range(cx - int(neck * 1.4), cx + int(neck * 1.4))]
    face = [px for px in face if px[3] == 255 and is_skin(px)]
    y0, y1 = cut - band, int(cut + hu * 0.35)
    x0, x1 = cx - int(neck * 1.8), cx + int(neck * 1.8)
    neck_px = [result.getpixel((x, y)) for y in range(y0, y1) for x in range(x0, x1)]
    neck_px = [px for px in neck_px if is_skin(px)]
    if not face or not neck_px:
        return
    diff = [sum(px[i] for px in face) / len(face) - sum(px[i] for px in neck_px) / len(neck_px) for i in range(3)]
    for y in range(y0, y1):
        w = 1 - (y - y0) / (y1 - y0)
        for x in range(x0, x1):
            px = result.getpixel((x, y))
            if is_skin(px):
                result.putpixel((x, y), tuple(max(0, min(255, round(px[i] + diff[i] * w))) for i in range(3)))


def ImageChops_lighter(a, b):
    from PIL import ImageChops
    return ImageChops.lighter(a, b)


def main(age, prefix, seed, outfit, shape=None, extra_neg=""):
    base = Image.open(BASE / f"daughter_{age}_base.png").convert("RGB")
    mask = Image.open(BASE / f"daughter_{age}_bodymask.png").convert("L")
    box = crop_box(mask)
    size = (832, 1216)
    tmp = BASE / "_tmp"
    tmp.mkdir(exist_ok=True)
    # 의상 모양을 정했으면 색 블로킹한 그림을 바탕으로, 처음부터 다 지우지 않고(denoise < 1) 다시 그린다
    source = block_colors(base, age, shape) if shape else base
    denoise = 0.8 if shape else 1.0
    if shape:   # 치마 자리(조금 넓게)도 다시 그리는 영역에 넣는다
        from PIL import ImageDraw, ImageFilter as _F
        extra = Image.new("L", mask.size, 0)
        ImageDraw.Draw(extra).polygon(skirt_polygon(age, *shape_args(shape)), fill=255)
        mask = ImageChops_lighter(mask, extra.filter(_F.MaxFilter(31)))
    source.crop(box).resize(size, Image.LANCZOS).save(tmp / f"{prefix}_in.png")
    mask.crop(box).resize(size, Image.LANCZOS).save(tmp / f"{prefix}_mask.png")
    # ControlNet 입력: 단색 바디의 바깥 윤곽(검은 바탕에 흰 선)
    from PIL import ImageChops, ImageFilter
    silhouette = Image.open(BASE / f"daughter_{age}_body.png").getchannel("A").point(lambda a: 255 if a else 0)
    edge = ImageChops.subtract(silhouette, silhouette.filter(ImageFilter.MinFilter(7)))
    marks = Image.open(BASE / f"daughter_{age}_landmarks.png").convert("L").filter(ImageFilter.MaxFilter(3))
    control = ImageChops.lighter(edge, marks)                       # 바깥 윤곽 + 무릎·팔꿈치 표시선
    if shape:
        # 옷에 가려지는 자리의 몸 윤곽·표시선은 지운다(남겨 두면 다리가 비치는 옷으로 그려짐)
        from PIL import ImageDraw
        cover = Image.new("L", control.size, 255)
        ImageDraw.Draw(cover).polygon(skirt_polygon(age, *shape_args(shape)), fill=0)
        control = ImageChops.multiply(control, cover.filter(ImageFilter.MinFilter(9)))
        control = ImageChops.lighter(control, outfit_shape(age, shape))
    control = control.convert("RGB")
    control.crop(box).resize(size, Image.LANCZOS).save(tmp / f"{prefix}_control.png")

    name = run_with_output(build(prefix, seed, upload(tmp / f"{prefix}_in.png"), upload(tmp / f"{prefix}_mask.png"),
                                 upload(tmp / f"{prefix}_control.png"), outfit, denoise, extra_neg))
    gen = Image.open(OUTPUT / name).convert("RGB").resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS)

    # 마스크 밖(머리·배경)은 원본 픽셀 그대로 두고, 마스크 안만 새 그림으로 바꾼다
    result = base.copy()
    region = Image.new("RGB", base.size, "white")
    region.paste(gen, box[:2])
    # 경계가 티 나지 않게 마스크 가장자리를 살짝 흐리되, 머리 레이어 쪽으로는 번지지 않게 한다
    soft = ImageChops.multiply(mask.filter(ImageFilter.GaussianBlur(3)), mask.filter(ImageFilter.MaxFilter(3)))
    result.paste(region, (0, 0), soft)

    # 목 색을 얼굴 피부색에 맞추고, 머리 레이어(아래쪽이 서서히 투명)를 다시 얹어 경계를 없앤다
    head = Image.open(BASE / f"daughter_{age}_head.png").convert("RGBA")
    match_neck_color(result, head, age)
    result = result.convert("RGBA")
    result.alpha_composite(head)
    result = result.convert("RGB")
    result.save(BASE / f"{prefix}.png")
    print(BASE / f"{prefix}.png")


def run_with_output(wf):
    import comfy_guided
    import urllib.request, time
    req = urllib.request.Request(f"{comfy_guided.HOST}/prompt", data=json.dumps({"prompt": wf}).encode(),
                                 headers={"Content-Type": "application/json"})
    pid = json.loads(urllib.request.urlopen(req).read())["prompt_id"]
    while True:
        hist = json.loads(urllib.request.urlopen(f"{comfy_guided.HOST}/history/{pid}").read())
        if pid in hist:
            if hist[pid].get("status", {}).get("status_str") == "error":
                raise SystemExit(json.dumps(hist[pid]["status"], ensure_ascii=False)[:2000])
            return hist[pid]["outputs"]["15"]["images"][0]["filename"]
        time.sleep(1)


if __name__ == "__main__":
    args = sys.argv[1:]
    extra_neg = ""
    if "--neg" in args:   # 의상별 추가 제외 프롬프트(기본 제외어는 바꾸지 않아 예전 결과가 그대로 다시 나온다)
        i = args.index("--neg")
        extra_neg = args[i + 1]
        args = args[:i] + args[i + 2:]
    main(args[0], args[1], int(args[2]), args[3], args[4] if len(args) > 4 else None, extra_neg)
