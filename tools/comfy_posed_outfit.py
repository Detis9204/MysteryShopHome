"""뼈대 방식으로 만든 평상복 기본 그림(comfy_posed.py 결과) 위에 의상만 다시 그린다. 얼굴·머리는 그대로 남는다.

사용법: python tools/comfy_posed_outfit.py <나이대> <출력이름> <시드> "<의상 프롬프트>" [skirt:<길이>[:#색][:퍼짐]] [--top "#색"] [--neg "<추가 제외>"]
- --top: 바탕의 흰 티셔츠 자리(목 아래·허리 위, 피부 제외)를 이 색으로 미리 칠한다. 블레이저처럼 흰색이 아닌 윗옷에 쓴다
바탕: art-source/concepts/daughter_<나이대>_posed_303.png (공통 캔버스 1200 × 2400)
결과: art-source/base/<출력이름>.png (공통 캔버스)

comfy_outfit.py는 코드로 그린 단색 몸을 바탕으로 해서, 청년기처럼 팔다리가 가늘고 길게 나오는 문제가 있었다(2026-11-04).
여기서는 몸 비율을 뼈대 방식 그림에서 가져오고, ControlNet에는 포즈 뼈대(+ 치마 윤곽)를 넣는다.
"""
import json, sys, time, urllib.request
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import CKPT, CONTROLNET, HOST, LORA, OUTPUT, upload  # noqa: E402
from comfy_outfit import NEG, STYLE, block_colors, crop_box, is_skin, shape_args, skirt_polygon  # noqa: E402
from make_body_guide import AGES, GROUND, PX_PER_CM  # noqa: E402

CONCEPTS = Path("art-source/concepts")
GUIDES = Path("art-source/guides")
BASE = Path("art-source/base")
# [조정값] ControlNet 강도·적용 구간, 옷 영역을 몸보다 넓히는 폭(px), 목 아래 어디부터 다시 그릴지(머리 길이 비율)
POSE_STRENGTH, POSE_END = 0.9, 0.8
SKIRT_STRENGTH, SKIRT_END = 0.9, 0.8
BLOCK_DENOISE = 0.85   # 치마 자리를 색으로 칠해 둘 때 다시 그리는 정도(1에 가까울수록 칠한 모양을 덜 따름)
# 치마 밖(윗옷·팔·테두리)은 이만큼 다시 그린다. 0.85로 같이 두면 바탕의 흰 티셔츠가 비쳐 하얀 얼룩이 생겼다(2026-11-05)
CLOSE = 21   # 윗옷 칠하기에서 끊긴 윤곽선을 이어 붙이는 폭(px, 홀수)
TOP_DENOISE = 0.95   # 1.0이면 미리 칠한 윗옷 색을 무시하고 다시 흰 옷이 나온다
GROW = 25
NECK_START = 0.12
# 뼈대 방식 그림의 실제 턱 위치가 체형표(AGES)와 다른 만큼 위로 올리는 값(px). 유년기 그림은 머리가 표보다 커서
# 표대로 자르면 티셔츠 깃이 남아 교복 깃이 흐려졌다(2026-11-05)
NECK_SHIFT = {"child": -70}


def neck_y(age):
    p = AGES[age]
    total = p["height"] * PX_PER_CM
    hu = total / p["heads"]
    return int(GROUND - total + p["chin"] * hu + hu * NECK_START) + NECK_SHIFT.get(age, 0)


def silhouette(img):
    """사람 윤곽 안쪽 전체(흰 옷 포함). 배경과 색이 같은 흰 옷은 색만으로는 빠지므로,
    선을 두껍게 해 끊긴 틈을 막고 바깥에서 배경을 채운 뒤 남은 곳을 안쪽으로 본다."""
    gray = ImageChops.difference(img, Image.new("RGB", img.size, img.getpixel((5, 5)))).convert("L")
    sil = gray.point(lambda v: 255 if v > 18 else 0).filter(ImageFilter.MaxFilter(CLOSE)).convert("RGB")
    ImageDraw.floodfill(sil, (0, 0), (128, 128, 128))
    return sil.convert("L").point(lambda v: 0 if v == 128 else 255).filter(ImageFilter.MinFilter(CLOSE + 4))


def figure_mask(base, age, shape):
    """바탕 그림에서 사람 영역을 찾아 목 아래만 남기고 조금 넓힌다.
    예전에는 배경과 색 차이로만 찾아서 흰 티셔츠의 밝은 곳이 빠졌고, 그 자리가 다시 그려지지 않아 하얀 얼룩으로 남았다(2026-11-05)."""
    fig = silhouette(base)
    if shape:
        extra = Image.new("L", base.size, 0)
        ImageDraw.Draw(extra).polygon(skirt_polygon(age, *shape_args(shape)), fill=255)
        fig = ImageChops.lighter(fig, extra)
    fig = fig.filter(ImageFilter.MaxFilter(GROW // 2 * 2 + 1))
    ImageDraw.Draw(fig).rectangle([0, 0, base.width, neck_y(age)], fill=0)
    return fig


def denoise_mask(mask, age, shape):
    """영역마다 다시 그리는 정도를 회색 단계로 적는다(DifferentialDiffusion이 읽음). 치마 자리만 BLOCK_DENOISE."""
    out = mask.point(lambda v: int(v * TOP_DENOISE))
    if shape:
        skirt = Image.new("L", mask.size, 0)
        ImageDraw.Draw(skirt).polygon(skirt_polygon(age, *shape_args(shape)), fill=255)
        skirt = skirt.filter(ImageFilter.MinFilter(9))   # 치마 테두리는 윗옷 쪽 값으로 둬서 경계가 번지지 않게
        out.paste(int(255 * BLOCK_DENOISE), (0, 0), skirt)
    return out


def block_top(img, age, shape, color):
    """목 아래·가랑이 위에서 사람 윤곽 안의 밝은 옷 부분(바탕의 흰 티셔츠)을 윗옷 색으로 칠한다. 피부·선·머리카락은 그대로."""
    from daughter_base import landmarks
    p, hu, top = landmarks(age)
    y0, y1 = neck_y(age), int(top + p["crotch"] * hu)
    inside = silhouette(img)
    rgb = tuple(int(color[i:i + 2], 16) for i in (1, 3, 5))
    px, ins = img.load(), inside.load()
    for y in range(y0, y1):
        for x in range(img.width):
            c = px[x, y]
            # 피부 판정은 is_skin보다 좁게: 누르스름한 흰 옷(r-b 15 안팎)이 피부로 잡히지 않게
            skin = is_skin(c) and c[0] - c[2] > 28 and c[0] - c[1] > 12
            if ins[x, y] and not skin and sum(c) > 450:
                px[x, y] = rgb
    return img


def build(prefix, seed, image, mask, pose, skirt, outfit, extra_neg, denoise=1.0):
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "20": {"class_type": "DifferentialDiffusion", "inputs": {"model": ["2", 0]}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{STYLE}, {outfit}"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{NEG}, {extra_neg}" if extra_neg else NEG}},
        "5": {"class_type": "LoadImage", "inputs": {"image": image}},
        "6": {"class_type": "LoadImage", "inputs": {"image": mask}},
        "7": {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}},
        "8": {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}},
        "9": {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}},
        "10": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}},
        # 포즈 뼈대
        "11": {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["10", 0], "type": "openpose"}},
        "12": {"class_type": "LoadImage", "inputs": {"image": pose}},
        "13": {"class_type": "ControlNetApplyAdvanced", "inputs": {
            "positive": ["3", 0], "negative": ["4", 0], "control_net": ["11", 0], "image": ["12", 0],
            "strength": POSE_STRENGTH, "start_percent": 0.0, "end_percent": POSE_END, "vae": ["1", 2]}},
    }
    cond = "13"
    if skirt:   # 치마 윤곽(길이·폭 기준)
        wf["14"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["10", 0],
                                                                       "type": "canny/lineart/anime_lineart/mlsd"}}
        wf["15"] = {"class_type": "LoadImage", "inputs": {"image": skirt}}
        wf["16"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
            "positive": ["13", 0], "negative": ["13", 1], "control_net": ["14", 0], "image": ["15", 0],
            "strength": SKIRT_STRENGTH, "start_percent": 0.0, "end_percent": SKIRT_END, "vae": ["1", 2]}}
        cond = "16"
    wf["17"] = {"class_type": "KSampler", "inputs": {
        "model": ["20", 0], "positive": [cond, 0], "negative": [cond, 1], "latent_image": ["9", 0],
        "seed": seed, "steps": 30, "cfg": 5.5, "sampler_name": "euler_ancestral", "scheduler": "normal", "denoise": denoise}}
    wf["18"] = {"class_type": "VAEDecode", "inputs": {"samples": ["17", 0], "vae": ["1", 2]}}
    wf["19"] = {"class_type": "SaveImage", "inputs": {"images": ["18", 0], "filename_prefix": prefix}}
    return wf


def run(wf):
    req = urllib.request.Request(f"{HOST}/prompt", data=json.dumps({"prompt": wf}).encode(),
                                 headers={"Content-Type": "application/json"})
    pid = json.loads(urllib.request.urlopen(req).read())["prompt_id"]
    while True:
        hist = json.loads(urllib.request.urlopen(f"{HOST}/history/{pid}").read())
        if pid in hist:
            if hist[pid].get("status", {}).get("status_str") == "error":
                raise SystemExit(json.dumps(hist[pid]["status"], ensure_ascii=False)[:2000])
            return hist[pid]["outputs"]["19"]["images"][0]["filename"]
        time.sleep(1)


def main(age, prefix, seed, outfit, shape=None, extra_neg="", top=None):
    base = Image.open(CONCEPTS / f"daughter_{age}_posed_303.png").convert("RGB")
    mask = figure_mask(base, age, shape)
    box = crop_box(mask)
    size = (832, 1216)
    tmp = BASE / "_tmp"
    tmp.mkdir(exist_ok=True)
    # 치마 길이는 윤곽선만으로 지켜지지 않아(바탕의 청바지 다리를 따라 짧은 치마가 나옴), 치마 자리를 미리 칠해 둔다
    source = block_top(base.copy(), age, shape, top) if top else base
    source = block_colors(source, age, shape) if shape else source
    source.crop(box).resize(size, Image.LANCZOS).save(tmp / f"{prefix}_in.png")
    denoise_mask(mask, age, shape).crop(box).resize(size, Image.LANCZOS).save(tmp / f"{prefix}_mask.png")
    Image.open(GUIDES / f"daughter_{age}_pose.png").convert("RGB").crop(box).resize(size, Image.LANCZOS) \
        .save(tmp / f"{prefix}_pose.png")
    skirt = None
    if shape:
        line = Image.new("L", base.size, 0)
        ImageDraw.Draw(line).line(skirt_polygon(age, *shape_args(shape)), fill=255, width=6)
        line.convert("RGB").crop(box).resize(size, Image.LANCZOS).save(tmp / f"{prefix}_skirt.png")
        skirt = upload(tmp / f"{prefix}_skirt.png")

    name = run(build(prefix, seed, upload(tmp / f"{prefix}_in.png"), upload(tmp / f"{prefix}_mask.png"),
                     upload(tmp / f"{prefix}_pose.png"), skirt, outfit, extra_neg))
    gen = Image.open(OUTPUT / name).convert("RGB").resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS)
    region = base.copy()
    region.paste(gen, box[:2])
    soft = mask.filter(ImageFilter.GaussianBlur(3))
    result = base.copy()
    result.paste(region, (0, 0), soft)
    result.save(BASE / f"{prefix}.png")
    print(BASE / f"{prefix}.png")


if __name__ == "__main__":
    args = sys.argv[1:]
    extra_neg = ""
    if "--neg" in args:
        i = args.index("--neg")
        extra_neg = args[i + 1]
        args = args[:i] + args[i + 2:]
    top = None
    if "--top" in args:
        i = args.index("--top")
        top = args[i + 1]
        args = args[:i] + args[i + 2:]
    main(args[0], args[1], int(args[2]), args[3], args[4] if len(args) > 4 else None, extra_neg, top)
