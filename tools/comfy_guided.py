"""체형 가이드(윤곽선)를 ControlNet에 넣어 스탠딩을 만든다. 설정은 docs/06-art.md의 "제작 도구".

사용법: python tools/comfy_guided.py <출력이름> <시드> <윤곽선 PNG> "<캐릭터 프롬프트>" [강도] [끝 지점]
- 강도(기본 0.6): 높을수록 가이드 윤곽을 강하게 따른다
- 끝 지점(기본 0.5): 생성 과정의 앞쪽 몇 %까지만 가이드를 쓸지. 낮을수록 옷·머리가 자유로워진다
"""
import json, sys, time, urllib.request, uuid
from pathlib import Path

HOST = "http://127.0.0.1:8188"
CKPT = "waiIllustriousSDXL_v170.safetensors"
LORA = "Yoneyama Mai_illustriousXL.safetensors"
CONTROLNET = "controlnet-union-sdxl-promax.safetensors"
STYLE = ("yoneyama_mai, masterpiece, best quality, (pastel colors:1.3), (washed out:1.2), (colored lineart:1.2), "
         "pastel palette, soft colors, faded colors, light colors, high key, thin lineart, watercolor (medium), "
         "soft shading, airy, dreamy, gentle, full body, standing, front view, looking at viewer, arms at sides, "
         "simple background, white background")
NEG = ("lowres, bad anatomy, bad hands, extra fingers, missing fingers, text, watermark, signature, "
       "cropped, out of frame, multiple views, blurry, jpeg artifacts, worst quality, low quality, "
       "nsfw, revealing clothes, dark, high contrast, harsh shadows, "
       "black outline, thick lineart, vivid colors, saturated, deep shadows, doll joints, mannequin, robot")


def upload(path):
    boundary = uuid.uuid4().hex
    data = Path(path).read_bytes()
    body = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"image\"; filename=\"{Path(path).name}\"\r\n"
            f"Content-Type: image/png\r\n\r\n").encode() + data + \
           f"\r\n--{boundary}\r\nContent-Disposition: form-data; name=\"overwrite\"\r\n\r\ntrue\r\n--{boundary}--\r\n".encode()
    req = urllib.request.Request(f"{HOST}/upload/image", data=body,
                                 headers={"Content-Type": f"multipart/form-data; boundary={boundary}"})
    return json.loads(urllib.request.urlopen(req).read())["name"]


def crop_to_figure(control_path, margin=0.05):
    """윤곽선 그림을 인형 주변만 남기고 잘라 낸다. 키가 작은 나이대도 생성 화면을 꽉 채우게 해서
    AI가 빈 위쪽을 채우려고 머리를 올려 그리는 것을 막는다. 잘린 그림, 잘린 위치, 생성 크기를 돌려준다."""
    from PIL import Image
    img = Image.open(control_path).convert("L")
    left, top, right, bottom = img.getbbox()
    pad = int((bottom - top) * margin)
    cy0, cy1 = max(0, top - pad), min(img.height, bottom + pad)
    height = cy1 - cy0
    width = round(height * 832 / 1216)              # SDXL 세로 비율에 맞춘 폭
    cx = (left + right) // 2
    box = (cx - width // 2, cy0, cx - width // 2 + width, cy1)
    cropped = img.crop(box)
    path = Path(control_path).with_name(Path(control_path).stem + "_crop.png")
    cropped.save(path)
    return path, box


def place_on_canvas(generated_path, box, canvas_size, out_path):
    """생성 결과를 잘라 낸 위치에 다시 넣어 공통 캔버스(바닥선 기준)로 맞춘다."""
    from PIL import Image
    gen = Image.open(generated_path).convert("RGB")
    canvas = Image.new("RGB", canvas_size, "white")
    canvas.paste(gen.resize((box[2] - box[0], box[3] - box[1]), Image.LANCZOS), box[:2])
    canvas.save(out_path)


def build(prefix, seed, image_name, character, strength, end):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{STYLE}, {character}"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": NEG}},
        "5": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}},
        "6": {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["5", 0],
                                                                 "type": "canny/lineart/anime_lineart/mlsd"}},
        "7": {"class_type": "LoadImage", "inputs": {"image": image_name}},
        "8": {"class_type": "ImageScale", "inputs": {"image": ["7", 0], "upscale_method": "lanczos",
                                                     "width": 832, "height": 1216, "crop": "disabled"}},
        "9": {"class_type": "ControlNetApplyAdvanced", "inputs": {
            "positive": ["3", 0], "negative": ["4", 0], "control_net": ["6", 0], "image": ["8", 0],
            "strength": strength, "start_percent": 0.0, "end_percent": end, "vae": ["1", 2]}},
        "10": {"class_type": "EmptyLatentImage", "inputs": {"width": 832, "height": 1216, "batch_size": 1}},
        "11": {"class_type": "KSampler", "inputs": {
            "model": ["2", 0], "positive": ["9", 0], "negative": ["9", 1], "latent_image": ["10", 0],
            "seed": seed, "steps": 28, "cfg": 5.5, "sampler_name": "euler_ancestral",
            "scheduler": "normal", "denoise": 1.0}},
        "12": {"class_type": "VAEDecode", "inputs": {"samples": ["11", 0], "vae": ["1", 2]}},
        "13": {"class_type": "SaveImage", "inputs": {"images": ["12", 0], "filename_prefix": prefix}},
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
            return hist[pid]["outputs"]["13"]["images"][0]["filename"]
        time.sleep(1)


OUTPUT = Path(r"D:\Utill\ComfyUI_windows_portable\ComfyUI\output")

if __name__ == "__main__":
    prefix, seed, control, character = sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4]
    strength = float(sys.argv[5]) if len(sys.argv) > 5 else 0.9
    end = float(sys.argv[6]) if len(sys.argv) > 6 else 0.75
    cropped, box = crop_to_figure(control)
    name = run(build(prefix, seed, upload(cropped), character, strength, end))
    from PIL import Image
    size = Image.open(control).size
    final = OUTPUT / f"{prefix}_canvas.png"
    place_on_canvas(OUTPUT / name, box, size, final)
    print(final)
