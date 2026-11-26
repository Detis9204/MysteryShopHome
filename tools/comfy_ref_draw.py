"""사용자 체형 기준 그림(art-source/reference/daughter_<나이대>.png)의 뼈대·입체(깊이)만 빌려 의상을 처음부터 새로 그린다.
얼굴·머리는 기준 그림에서 그대로 덮어 고정한다.

사용법: python tools/comfy_ref_draw.py <나이대> <winter|summer|midi|long|pants> <출력이름> <시드> "<의상 프롬프트>" [--neg "<추가 제외>"]
준비: art-source/reference/daughter_<나이대>_pose.png, _kps.json (DWPose 결과)
결과: art-source/base/<출력이름>.png (832 × 1216)

옷 자리를 색으로 덮고 다시 그리는 방식(comfy_ref_outfit.py)은 다리·허리·어깨 선이 사라져 체형이 뭉개졌다(2026-11-05, 사용자 지적).
여기서는 기준 그림을 덮지 않고, 뼈대(관절 위치)와 깊이(몸 두께·윤곽)를 ControlNet으로 넣어 체형을 따르게 한다.
"""
import json, sys
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import CKPT, CONTROLNET, LORA, OUTPUT, upload  # noqa: E402
from comfy_outfit import NEG, STYLE  # noqa: E402
from comfy_posed_outfit import run, silhouette  # noqa: E402
from comfy_ref_outfit import HEM, SKIRT_HEM_W, SKIRT_TOP_W, WAIST_AT, keypoints  # noqa: E402

REF = Path("art-source/reference")
BASE = Path("art-source/base")
# [조정값] 뼈대·깊이 ControlNet 강도와 적용 구간. 깊이가 너무 세면 기준 그림의 옷 모양(끈 원피스)까지 따라 그린다
POSE_STRENGTH, POSE_END = 0.9, 0.8
DEPTH_STRENGTH, DEPTH_END = 0.55, 0.6
# 깊이 그림에서 치마 자리(허리~무릎 아래)를 몸통 깊이 한 덩어리로 칠해 둔다. 안 하면 기준 그림의 짧은 원피스 밑단을 따라
# 짧은 치마가 나왔다(2026-11-05, 미성년 규칙 위반이라 지움)
# [조정값] 얼굴·머리를 기준 그림으로 덮는 경계(코~목 사이 비율)와 경계 흐림 폭(px)
HEAD_CUT, HEAD_FEATHER = 0.6, 12
HAIR_DOWN = 160   # 목 아래 몇 px까지 기준 그림의 머리카락을 가져올지
CHARACTER = {
    "young": "1girl, solo, teenage girl, (light ash brown hair:1.2), low ponytail, hair clip, blue eyes, calm soft smile",
    "teen": "1girl, solo, young teenage girl, (light ash brown hair:1.2), long hair, high ponytail, hair clip, green eyes",
}


def cn(wf, nid, prev, kind, image_node, strength, end):
    wf[f"{nid}a"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["10", 0], "type": kind}}
    wf[f"{nid}b"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": [prev, 0], "negative": [prev, 1] if prev != "3" else ["4", 0], "control_net": [f"{nid}a", 0],
        "image": image_node, "strength": strength, "start_percent": 0.0, "end_percent": end, "vae": ["1", 2]}}
    return f"{nid}b"


def build(prefix, seed, ref_name, pose_name, prompt, extra_neg):
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": prompt}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{NEG}, {extra_neg}" if extra_neg else NEG}},
        "6": {"class_type": "LoadImage", "inputs": {"image": ref_name}},
        "7": {"class_type": "LoadImage", "inputs": {"image": pose_name}},
        "10": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}},
        "20": {"class_type": "EmptyLatentImage", "inputs": {"width": 832, "height": 1216, "batch_size": 1}},
    }
    c = cn(wf, "11", "3", "openpose", ["7", 0], POSE_STRENGTH, POSE_END)
    c = cn(wf, "12", c, "depth", ["6", 0], DEPTH_STRENGTH, DEPTH_END)
    wf["17"] = {"class_type": "KSampler", "inputs": {
        "model": ["2", 0], "positive": [c, 0], "negative": [c, 1], "latent_image": ["20", 0],
        "seed": seed, "steps": 30, "cfg": 5.5, "sampler_name": "euler_ancestral", "scheduler": "normal", "denoise": 1.0}}
    wf["18"] = {"class_type": "VAEDecode", "inputs": {"samples": ["17", 0], "vae": ["1", 2]}}
    wf["19"] = {"class_type": "SaveImage", "inputs": {"images": ["18", 0], "filename_prefix": prefix}}
    return wf


def skirt_polygon(age, season):
    k = keypoints(age)
    hip = (k["rhip"][1] + k["lhip"][1]) / 2
    waist = k["neck"][1] + (hip - k["neck"][1]) * WAIST_AT
    knee = (k["rkn"][1] + k["lkn"][1]) / 2
    ankle = (k["rank"][1] + k["lank"][1]) / 2
    cx, span = (k["rhip"][0] + k["lhip"][0]) / 2, k["lhip"][0] - k["rhip"][0]
    hem = knee + (ankle - knee) * HEM[season]
    return [(cx - span * SKIRT_TOP_W, waist), (cx - span * SKIRT_HEM_W, hem),
            (cx + span * SKIRT_HEM_W, hem), (cx + span * SKIRT_TOP_W, waist)]


def depth_input(age, season, size):
    """기준 그림의 깊이 그림(미리 뽑아 둔 것)에 치마 덩어리를 그려 넣는다."""
    d = Image.open(REF / f"daughter_{age}_depth.png").convert("L").resize(size, Image.LANCZOS)
    if season == "pants":   # 바지는 다리 깊이를 그대로 둔다(2026-11-20, 유년기 겨울 평상복과 맞추려고 더함)
        return d.convert("RGB")
    poly = skirt_polygon(age, season)
    k = keypoints(age)
    cx = int((k["rhip"][0] + k["lhip"][0]) / 2)
    torso = d.getpixel((cx, int(poly[0][1])))
    ImageDraw.Draw(d).polygon(poly, fill=torso)
    return d.convert("RGB")


def head_line(age):
    d = json.load(open(REF / f"daughter_{age}_kps.json", encoding="utf-8"))[0]
    k = d["people"][0]["pose_keypoints_2d"]
    nose, neck = k[1], k[4]
    return int(nose + (neck - nose) * HEAD_CUT)


def main(age, season, prefix, seed, outfit, extra_neg=""):
    ref = Image.open(REF / f"daughter_{age}.png").convert("RGB")
    pose = REF / f"daughter_{age}_pose.png"
    small = BASE / "_tmp" / f"{prefix}_pose.png"
    small.parent.mkdir(exist_ok=True)
    Image.open(pose).convert("RGB").resize(ref.size, Image.LANCZOS).save(small)
    depth = BASE / "_tmp" / f"{prefix}_depth.png"
    depth_input(age, season, ref.size).save(depth)
    prompt = f"{STYLE}, {CHARACTER[age]}, {outfit}"
    name = run(build(prefix, seed, upload(depth), upload(small), prompt, extra_neg))
    gen = Image.open(OUTPUT / name).convert("RGB").resize(ref.size, Image.LANCZOS)
    gen.save(BASE / f"{prefix}_raw.png")
    finish(gen, ref, age).save(BASE / f"{prefix}.png")
    print(BASE / f"{prefix}.png")


def hair_mask(ref, cut):
    """목 아래로 내려온 머리카락(묶은 머리)을 기준 그림에서 찾는다. 회갈색 머리만 고르고, 가는 윤곽선은 열기 연산으로 지운다.
    새로 그린 머리카락은 색이 달라 목 근처에 이음새가 보였다(2026-11-05)."""
    m = Image.new("L", ref.size, 0)
    px, mp = ref.load(), m.load()
    for y in range(max(0, cut - 30), min(ref.height, cut + HAIR_DOWN)):
        for x in range(ref.width):
            r, g, b = px[x, y]
            if r - g < 22 and 150 < r + g + b < 640 and r >= b:
                mp[x, y] = 255
    return m.filter(ImageFilter.MinFilter(7)).filter(ImageFilter.MaxFilter(11))


def finish(gen, ref, age):
    """새로 그린 그림의 누르스름한 배경을 흰색으로 바꾸고, 얼굴·머리를 기준 그림으로 덮는다."""
    white = Image.new("RGB", gen.size, "white")
    white.paste(gen, (0, 0), silhouette(gen).filter(ImageFilter.GaussianBlur(1.5)))
    gen = white
    # 얼굴·머리는 기준 그림으로 덮는다(목 위만, 경계는 흐리게)
    cut = head_line(age)
    m = Image.new("L", ref.size, 0)
    ImageDraw.Draw(m).rectangle([0, 0, ref.width, cut], fill=255)
    m = ImageChops.lighter(m, hair_mask(ref, cut))
    m = m.filter(ImageFilter.GaussianBlur(HEAD_FEATHER))
    out = gen.copy()
    out.paste(ref, (0, 0), m)
    return out


if __name__ == "__main__":
    args = sys.argv[1:]
    extra_neg = ""
    if "--neg" in args:
        i = args.index("--neg")
        extra_neg = args[i + 1]
        args = args[:i] + args[i + 2:]
    main(args[0], args[1], args[2], int(args[3]), args[4], extra_neg)
