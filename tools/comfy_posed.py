"""포즈 뼈대(강하게) + 체형 가이드 윤곽(약하게)으로 딸의 평상복 기본 스탠딩을 만든다.

사용법: python tools/comfy_posed.py <나이대> <출력이름> <시드> "<캐릭터 프롬프트>" ["<의상 프롬프트>"] [--neg "<추가 제외>"] [--save <워크플로.json>]
- 의상을 생략하면 기본 평상복(무지 긴소매 티셔츠 + 긴 바지)
- 결과: ComfyUI output 폴더의 <출력이름>_canvas.png (공통 캔버스 1200 × 2400, 바닥선 기준)

윤곽선만 강하게 넣으면 가이드의 딱딱한 모양을 그대로 따라 납작한 그림이 나온다(2026-11-04 확인).
뼈대가 관절 위치·비율을 잡고, 윤곽은 머리 크기·몸 폭만 살짝 알려 준다.
"""
import json, sys, time, urllib.request
from pathlib import Path
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import CKPT, CONTROLNET, HOST, LORA, OUTPUT, STYLE, crop_to_figure, place_on_canvas, upload  # noqa: E402

GUIDES = Path("art-source/guides")
PLAIN = ("plain white long-sleeve t-shirt, no pattern, slim-fit light blue jeans, white sneakers, simple casual clothes, "
         "fully clothed, opaque fabric")
NEG = ("lowres, bad anatomy, bad hands, extra fingers, missing fingers, text, watermark, signature, "
       "cropped, out of frame, multiple views, blurry, jpeg artifacts, worst quality, low quality, "
       "nsfw, nude, underwear, revealing clothes, bare shoulders, bare legs, cleavage, bodysuit, leggings, baggy pants, wide pants, striped shirt, ripped jeans, short sleeves, "
       "dark, high contrast, harsh shadows, black outline, thick lineart, vivid colors, saturated, deep shadows, "
       "flat color, silhouette, gradient body, mannequin, doll joints, robot, "
       "multicolored hair, gradient hair, blue hair, pink hair")
# [조정값] ControlNet 강도와 적용 구간(생성 과정의 앞쪽 몇 %까지)
POSE_STRENGTH, POSE_END = 0.9, 0.8
OUTLINE_STRENGTH, OUTLINE_END = 0.3, 0.35


def build(prefix, seed, pose_name, outline_name, prompt, extra_neg=""):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{STYLE}, {prompt}"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{NEG}, {extra_neg}" if extra_neg else NEG}},
        "5": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}},
        # 포즈 뼈대
        "6": {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["5", 0], "type": "openpose"}},
        "7": {"class_type": "LoadImage", "inputs": {"image": pose_name}},
        "8": {"class_type": "ImageScale", "inputs": {"image": ["7", 0], "upscale_method": "lanczos",
                                                     "width": 832, "height": 1216, "crop": "disabled"}},
        "9": {"class_type": "ControlNetApplyAdvanced", "inputs": {
            "positive": ["3", 0], "negative": ["4", 0], "control_net": ["6", 0], "image": ["8", 0],
            "strength": POSE_STRENGTH, "start_percent": 0.0, "end_percent": POSE_END, "vae": ["1", 2]}},
        # 체형 가이드 윤곽(약하게)
        "10": {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["5", 0],
                                                                  "type": "canny/lineart/anime_lineart/mlsd"}},
        "11": {"class_type": "LoadImage", "inputs": {"image": outline_name}},
        "12": {"class_type": "ImageScale", "inputs": {"image": ["11", 0], "upscale_method": "lanczos",
                                                      "width": 832, "height": 1216, "crop": "disabled"}},
        "13": {"class_type": "ControlNetApplyAdvanced", "inputs": {
            "positive": ["9", 0], "negative": ["9", 1], "control_net": ["10", 0], "image": ["12", 0],
            "strength": OUTLINE_STRENGTH, "start_percent": 0.0, "end_percent": OUTLINE_END, "vae": ["1", 2]}},
        "14": {"class_type": "EmptyLatentImage", "inputs": {"width": 832, "height": 1216, "batch_size": 1}},
        "15": {"class_type": "KSampler", "inputs": {
            "model": ["2", 0], "positive": ["13", 0], "negative": ["13", 1], "latent_image": ["14", 0],
            "seed": seed, "steps": 28, "cfg": 5.5, "sampler_name": "euler_ancestral",
            "scheduler": "normal", "denoise": 1.0}},
        "16": {"class_type": "VAEDecode", "inputs": {"samples": ["15", 0], "vae": ["1", 2]}},
        "17": {"class_type": "SaveImage", "inputs": {"images": ["16", 0], "filename_prefix": prefix}},
    }


def run(wf):
    req = urllib.request.Request(f"{HOST}/prompt", data=json.dumps({"prompt": wf}).encode(),
                                 headers={"Content-Type": "application/json"})
    pid = json.loads(urllib.request.urlopen(req).read())["prompt_id"]
    while True:
        hist = json.loads(urllib.request.urlopen(f"{HOST}/history/{pid}").read())
        if pid in hist:
            if hist[pid].get("status", {}).get("status_str") == "error":
                raise SystemExit(json.dumps(hist[pid]["status"], ensure_ascii=False)[:2000])
            return hist[pid]["outputs"]["17"]["images"][0]["filename"]
        time.sleep(1)


def inputs(age):
    """윤곽선과 포즈 뼈대를 같은 자리(인형 주변)로 잘라 둔다."""
    outline, box = crop_to_figure(GUIDES / f"daughter_{age}_bodyguide_control.png")
    pose = GUIDES / f"daughter_{age}_pose_crop.png"
    Image.open(GUIDES / f"daughter_{age}_pose.png").crop(box).save(pose)
    return pose, outline, box


if __name__ == "__main__":
    args = sys.argv[1:]
    extra_neg = ""
    if "--neg" in args:   # 나이대·캐릭터별 추가 제외 프롬프트
        i = args.index("--neg")
        extra_neg = args[i + 1]
        args = args[:i] + args[i + 2:]
    save = ""
    if "--save" in args:
        i = args.index("--save")
        save = args[i + 1]
        args = args[:i] + args[i + 2:]
    age, prefix, seed, character = args[0], args[1], int(args[2]), args[3]
    clothes = args[4] if len(args) > 4 else PLAIN
    pose, outline, box = inputs(age)
    wf = build(prefix, seed, pose.name, outline.name, f"{character}, {clothes}", extra_neg)
    if save:
        with open(save, "w", encoding="utf-8") as f:
            json.dump(wf, f, ensure_ascii=False, indent=2)
        print(save)
        sys.exit()
    upload(pose), upload(outline)
    name = run(wf)
    final = OUTPUT / f"{prefix}_canvas.png"
    place_on_canvas(OUTPUT / name, box, Image.open(GUIDES / f"daughter_{age}_bodyguide_control.png").size, final)
    print(final)
