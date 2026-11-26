"""ComfyUI API로 스탠딩 시안을 생성한다.
사용: python comfy_gen.py <출력이름> <seed> "<긍정 프롬프트>" [lora이름:강도 ...] [--neg "<추가 제외 프롬프트>"] [--save <워크플로.json>]
"""
import json, sys, time, urllib.request

HOST = "http://127.0.0.1:8188"
CKPT = "waiIllustriousSDXL_v170.safetensors"
NEG = ("lowres, bad anatomy, bad hands, extra fingers, missing fingers, text, watermark, signature, "
       "cropped, out of frame, multiple views, blurry, jpeg artifacts, worst quality, low quality, "
       "nsfw, revealing clothes, dark, high contrast, harsh shadows, "
       "black outline, thick lineart, vivid colors, saturated, deep shadows")

def build(prefix, seed, positive, loras, extra_neg=""):
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
    }
    model, clip, nid = ["1", 0], ["1", 1], 10
    for spec in loras:
        name, strength = spec.rsplit(":", 1)
        wf[str(nid)] = {"class_type": "LoraLoader", "inputs": {
            "model": model, "clip": clip, "lora_name": name,
            "strength_model": float(strength), "strength_clip": float(strength)}}
        model, clip, nid = [str(nid), 0], [str(nid), 1], nid + 1
    wf.update({
        "2": {"class_type": "CLIPTextEncode", "inputs": {"clip": clip, "text": positive}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": clip, "text": f"{NEG}, {extra_neg}" if extra_neg else NEG}},
        "4": {"class_type": "EmptyLatentImage", "inputs": {"width": 832, "height": 1216, "batch_size": 1}},
        "5": {"class_type": "KSampler", "inputs": {
            "model": model, "positive": ["2", 0], "negative": ["3", 0], "latent_image": ["4", 0],
            "seed": seed, "steps": 28, "cfg": 5.5, "sampler_name": "euler_ancestral",
            "scheduler": "normal", "denoise": 1.0}},
        "6": {"class_type": "VAEDecode", "inputs": {"samples": ["5", 0], "vae": ["1", 2]}},
        "7": {"class_type": "SaveImage", "inputs": {"images": ["6", 0], "filename_prefix": prefix}},
    })
    return wf

def run(wf):
    req = urllib.request.Request(f"{HOST}/prompt", data=json.dumps({"prompt": wf}).encode(),
                                 headers={"Content-Type": "application/json"})
    pid = json.loads(urllib.request.urlopen(req).read())["prompt_id"]
    while True:
        hist = json.loads(urllib.request.urlopen(f"{HOST}/history/{pid}").read())
        if pid in hist:
            out = hist[pid]["outputs"]["7"]["images"][0]
            return out["subfolder"], out["filename"]
        time.sleep(1)

if __name__ == "__main__":
    args = sys.argv[4:]
    extra_neg = ""
    if "--neg" in args:   # 캐릭터별 추가 제외 프롬프트
        i = args.index("--neg")
        extra_neg = args[i + 1]
        args = args[:i] + args[i + 2:]
    save = ""
    if "--save" in args:   # 생성하지 않고 ComfyUI API 형식 워크플로 파일로만 저장
        i = args.index("--save")
        save = args[i + 1]
        args = args[:i] + args[i + 2:]
    prefix, seed, positive = sys.argv[1], int(sys.argv[2]), sys.argv[3]
    wf = build(prefix, seed, positive, args, extra_neg)
    if save:
        with open(save, "w", encoding="utf-8") as f:
            json.dump(wf, f, ensure_ascii=False, indent=2)
        print(save)
    else:
        sub, name = run(wf)
        print(f"{sub}/{name}" if sub else name)
