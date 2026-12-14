"""인물 학습 모델(LoRA) 만들기: 확정 그림으로 학습 그림 묶음을 만들고 ComfyUI 기본 학습 노드(TrainLoraNode)로 학습한다.
2026-11-26 사용자 결정: 두 인물이 섞이는 돕기 컷 문제를 인물 모델(LoRA)로 푼다. 바탕 그림 모델은 지금 쓰는 Illustrious + 화풍 LoRA 그대로.

사용법:
  python tools/comfy_lora_train.py dataset <인물>     학습 그림 묶음 → ComfyUI/input/lora_<인물>/ (그림 + 같은 이름 .txt 설명)
  python tools/comfy_lora_train.py train <인물> [걸음 수]   학습 → ComfyUI/models/loras/msh_<인물>.safetensors
  python tools/comfy_lora_train.py test <인물> <시드>   학습 모델을 얹어 시험 그림 → art-source/screens/lora_test_<인물>_<시드>.png
인물: haru_child(유년기 딸), doyun(도윤)
"""
import json
import os
import sys
from pathlib import Path

from PIL import Image, ImageOps

sys.path.insert(0, str(Path(__file__).parent))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_screen_art as c  # noqa: E402
import comfy_misc_art as m  # noqa: E402
from comfy_guided import CKPT, LORA, OUTPUT  # noqa: E402
sys.argv = _argv

ROOT = Path(__file__).resolve().parent.parent
COMFY = Path(r"D:\Utill\ComfyUI_windows_portable\ComfyUI")
EXPORT = ROOT / "art-source" / "export"
BASE = ROOT / "art-source" / "base"
# [조정값] 학습 그림 크기, 학습 걸음 수·학습률·랭크
SIZE = (576, 768)   # 768×1024로 학습하니 ComfyUI가 메모리 부족으로 꺼졌다(2026-11-26)
STEPS, LR, RANK = 1200, 1e-4, 16
CKPT_DEPTH = int(__import__("os").environ.get("LORA_DEPTH", "2"))   # [조정값] 1이면 12-04에 메모리가 넘쳐 한 걸음 41초
OFFLOAD = __import__("os").environ.get("LORA_OFFLOAD", "0") == "1"   # 켜면 12-04에 한 걸음 120초(40시간)라 기본은 끔

TRIGGER = {"haru_child": "msh_haru", "haru_teen": "msh_haru_teen", "haru_young": "msh_haru_young", "doyun": "msh_doyun"}
LOOK = {   # 06-art 나이대별 외형(2026-12-04 스탠딩에서 확인)
    "haru_child": "1girl, little girl, short bob light ash brown hair, two small hair clips, grey eyes",
    "haru_teen": "1girl, teenage girl, light ash brown hair in a high ponytail, bangs, pink hair clip, green eyes",
    "haru_young": "1girl, young woman, long light ash brown hair in a low side ponytail, mint hair clip, blue eyes",
    "doyun": "1boy, adult man in his thirties, short black hair, light stubble",
}
# 옷 파일 이름 → 학습 설명(나이대 공통 이름만, 자세한 색은 그림이 가르침)
OUTFIT_WORDS = {"casual_spring": "yellow cardigan, light blue long skirt", "casual_summer": "summer blouse, long skirt",
                "casual_autumn": "autumn cardigan, plaid long skirt", "casual_winter": "winter knit sweater",
                "event_birthday": "birthday dress", "event_festival": "festival outfit", "event_hanbok": "korean hanbok",
                "sleep": "long-sleeve pajamas", "work": "work apron", "uniform": "school uniform",
                "outing_onepiece": "long-sleeve flower dress", "outing_overall": "denim overalls", "outing_vest": "knitted vest",
                "outing_cardigan": "knit cardigan", "outing_check": "plaid flannel shirt, jeans", "outing_track": "tracksuit",
                "outing_formal": "formal blouse, long navy skirt", "outing_trench": "trench coat", "outing_yeoro": "ivory dress with red fox knot"}


# [조정값] 스탠딩 일부(사춘기 평상복 등 10장)의 목·다리 그늘이 주황(241,133,87)으로 나와 학습 그림에서만 피부색으로 바꾼다(2026-12-04)
SKIN = (250, 224, 214)


def fix_orange_skin(img):
    import numpy as np
    a = np.asarray(img.convert("RGBA")).astype(np.float32)
    m = (a[..., 0] > 200) & (a[..., 1] < 150) & (a[..., 2] < 100) & (a[..., 3] > 0)
    if m.any():
        lum = (a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11) / 160.0   # 주황의 밝기(약 160)를 피부 기준 1로
        for ch in range(3):
            a[..., ch] = np.where(m, np.clip(SKIN[ch] * np.clip(lum, 0.8, 1.05), 0, 255), a[..., ch])
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def flat(img):
    img = fix_orange_skin(img)
    bg = Image.new("RGBA", img.size, (255, 255, 255, 255))
    bg.alpha_composite(img)
    return bg.convert("RGB")


def crops_of_stand(path, tag):
    """스탠딩 한 장 → 전신·상반신·얼굴 세 가지로(학습 그림 수를 늘리고 자세 한 가지에 굳지 않게)."""
    im = flat(Image.open(path))
    a = Image.open(path).convert("RGBA").getchannel("A").point(lambda v: 255 if v > 40 else 0)
    x0, y0, x1, y1 = a.getbbox()
    h = y1 - y0
    out = [(ImageOps.pad(im.crop((x0 - 40, y0 - 40, x1 + 40, y1 + 20)), SIZE, color="white"), f"{tag}, full body, standing, white background")]
    out.append((ImageOps.fit(im.crop((x0 - 60, y0 - 30, x1 + 60, y0 + int(h * 0.5))), SIZE), f"{tag}, upper body, white background"))
    cx = (x0 + x1) // 2
    out.append((ImageOps.fit(im.crop((cx - int(h * 0.14), y0 - 20, cx + int(h * 0.14), y0 + int(h * 0.3))), SIZE), f"{tag}, portrait, face focus, white background"))
    return out


def daughter_stands(age):
    """확정 스탠딩 전부(유년기는 Assets, 사춘기·청년기는 export에 있음)."""
    found = {}
    for d in [ROOT / "Assets" / "Art" / "Characters" / "daughter", EXPORT]:
        for p in d.glob(f"daughter_{age}_stand_*.png"):
            found.setdefault(p.name, p)
    return list(found.values())


def dataset(who):
    d = COMFY / "input" / f"lora_{who}"
    d.mkdir(parents=True, exist_ok=True)
    for f in d.glob("*"):
        f.unlink()
    tag = f"{TRIGGER[who]}, {LOOK[who]}"
    items = []
    if who.startswith("haru_") and who != "haru_child_old":
        age = who.split("_")[1]
        for p in sorted(daughter_stands(age)):
            key = p.stem.split("_stand_")[1]
            for img, cap in crops_of_stand(p, f"{tag}, {OUTFIT_WORDS.get(key, key.replace('_', ' '))}"):
                items.append((img, cap))
        for e in ["normal", "smile", "joy", "surprise", "sad", "angry", "shy", "worry", "tired"]:
            p = BASE / "faces" / f"{age}_{e}_stand.png"
            if p.exists():
                img, cap = crops_of_stand(p, f"{tag}, yellow cardigan, {e}")[2]
                items.append((img, cap))
    elif who == "haru_child_old":   # 11-26 첫 판(활동 컷 포함). 활동 컷 일부는 얼굴이 달라 쓰지 않음(12-04)
        outfits = {"spring": "pastel yellow cardigan, light blue long skirt", "summer": "white blouse, mint green pleated skirt",
                   "autumn": "beige cardigan, olive plaid skirt", "winter": "cream cable-knit sweater, beige pants"}
        for s, desc in outfits.items():
            p = EXPORT / f"daughter_child_stand_casual_{s}.png"
            if not p.exists():
                p = ROOT / "Assets" / "Art" / "Characters" / "daughter" / f"daughter_child_stand_casual_{s}.png"
            for img, cap in crops_of_stand(p, f"{tag}, {desc}"):
                items.append((img, cap))
        for e in ["smile", "joy", "surprise", "sad", "angry", "shy"]:
            p = BASE / "faces" / f"child_{e}_stand.png"
            if p.exists():
                im = flat(Image.open(p)).crop((380, 700, 820, 1140))
                items.append((ImageOps.fit(im, SIZE), f"{tag}, pastel yellow cardigan, portrait, {e}"))
        for cut in ["study", "display", "park", "drawing", "craft", "manners", "library", "forest_walk", "daydream", "bathhouse"]:
            p = EXPORT / f"cut_{cut}.png"
            if p.exists():
                im = Image.open(p).convert("RGB")
                items.append((ImageOps.fit(im, (768, 432)), f"{tag}, {cut.replace('_', ' ')} scene"))
    else:
        g = EXPORT / "guests"
        for img, cap in crops_of_stand(g / "woodworker_base.png", f"{tag}, grey shirt, white canvas work apron, dark pants"):
            items.append((img, cap))
        for e in ["normal", "smile", "joy", "surprise", "sad", "angry"]:
            st = flat(Image.open(g / "woodworker_base.png"))
            face = Image.open(g / f"woodworker_face_{e}.png").convert("RGBA")
            st = st.convert("RGBA"); st.alpha_composite(face); st = st.convert("RGB")
            items.append((ImageOps.fit(st.crop((400, 150, 800, 650)), SIZE), f"{tag}, grey shirt, work apron, portrait, {e}"))
            items.append((ImageOps.fit(st.crop((300, 20, 900, 1100)), SIZE), f"{tag}, grey shirt, white canvas work apron, upper body, {e}"))
    # 좌우 뒤집기로 두 배(얼굴이 한쪽 방향에 굳지 않게)
    n = 0
    for img, cap in items:
        for flip in (False, True):
            (ImageOps.mirror(img) if flip else img).save(d / f"{n:03d}.png")
            (d / f"{n:03d}.txt").write_text(cap, encoding="utf-8")
            n += 1
    print(d, n, "장")


def train(who, steps):
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA, "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "LoadImageTextDataSetFromFolder", "inputs": {"folder": f"lora_{who}"}},
        "4": {"class_type": "MakeTrainingDataset", "inputs": {"images": ["3", 0], "texts": ["3", 1], "vae": ["1", 2], "clip": ["2", 1]}},
        "5": {"class_type": "TrainLoraNode", "inputs": {
            "model": ["2", 0], "latents": ["4", 0], "positive": ["4", 1], "batch_size": 1, "grad_accumulation_steps": 1, "steps": steps,
            "learning_rate": LR, "rank": RANK, "optimizer": "AdamW", "loss_function": "MSE", "seed": 1, "training_dtype": "bf16",
            "lora_dtype": "bf16", "quantized_backward": False, "algorithm": "LoRA", "gradient_checkpointing": True, "checkpoint_depth": CKPT_DEPTH,
            "offloading": OFFLOAD, "existing_lora": "[None]", "bucket_mode": False, "bypass_mode": False}},
        "6": {"class_type": "SaveLoRA", "inputs": {"lora": ["5", 0], "prefix": f"loras/msh_{who}", "steps": ["5", 2]}},
    }
    run_any(wf)
    print("학습 끝:", who)


def run_any(wf):
    import time
    import urllib.request
    req = urllib.request.Request(f"{c.HOST}/prompt", data=json.dumps({"prompt": wf}).encode(), headers={"Content-Type": "application/json"})
    r = json.loads(urllib.request.urlopen(req).read())
    pid = r["prompt_id"]
    while True:
        h = json.loads(urllib.request.urlopen(f"{c.HOST}/history/{pid}").read())
        if pid in h:
            st = h[pid].get("status", {})
            if st.get("status_str") == "error":
                raise SystemExit(json.dumps(st, ensure_ascii=False)[:3000])
            return h[pid]
        time.sleep(5)


# [조정값] 시험 그림에서 학습 모델을 얹는 세기
TEST_STRENGTH = float(os.environ.get("LORA_STR", "0.8"))


def with_lora(wf, who, strength=TEST_STRENGTH, after="2", nid="2b"):
    """그림 흐름(base_wf)에 학습 모델을 하나 더 얹는다. 이후 모델·글 인코더는 nid 노드에서 나온다."""
    wf[nid] = {"class_type": "LoraLoader", "inputs": {"model": [after, 0], "clip": [after, 1], "lora_name": f"msh_{who}.safetensors",
                                                     "strength_model": strength, "strength_clip": strength}}
    for k, node in wf.items():
        if k == nid:
            continue
        for key, v in node["inputs"].items():
            if isinstance(v, list) and v and v[0] == after and node["class_type"] != "LoraLoader":
                node["inputs"][key] = [nid, v[1]]
    return wf


def test(who, seed, scene):
    tag = f"{TRIGGER[who]}, {LOOK[who]}"
    wf = c.base_wf(f"lora_test_{who}", seed, f"{tag}, {scene}, soft cel shading, brown outlines, visual novel event cg", 1344, 768,
                   c.NEG.replace("people, character, 1girl, humans, ", "") + ", " + m.SAFE_NEG)
    wf = with_lora(wf, who)
    out = c.CAND / f"lora_test_{who}_{seed}.png"
    from PIL import Image as I
    I.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    a = _argv[1:]
    if a[0] == "dataset":
        dataset(a[1])
    elif a[0] == "train":
        train(a[1], int(a[2]) if len(a) > 2 else STEPS)
    elif a[0] == "test":
        test(a[1], int(a[2]), a[3] if len(a) > 3 else "walking in a park, autumn, smiling, full body")
