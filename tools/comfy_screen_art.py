"""화면 원화(가게 배경·창밖 풍경·진열 소품)를 ComfyUI로 만든다. docs/06-art.md "화면 원화"·"첫 시험 순서".

사용법:
  python tools/comfy_screen_art.py bg   <출력이름> <시드> [<구도 가이드>]   가게 안 배경 후보(1344×768, 구도 가이드를 Canny로)
  python tools/comfy_screen_art.py win  <출력이름> <시드> "<계절 앞부분>"   창밖 풍경 후보(1024×768)
  python tools/comfy_screen_art.py prop <출력이름> <시드> "<물건>"         소품 후보(1024×1024, 흰 바탕)
  python tools/comfy_screen_art.py finish-bg   <후보.png>                    → Assets/Art/Screens/bg_shop_day.png (1920×1080, 창 유리 투명)
  python tools/comfy_screen_art.py finish-win  <후보.png> <파일이름>          → Assets/Art/Screens/<파일이름> (1024×768)
  python tools/comfy_screen_art.py finish-prop <후보.png> <파일이름>          → Assets/Art/Screens/<파일이름> (512×512 투명 + 바닥 그림자)
후보는 art-source/screens/ 에 쌓인다.

화풍은 캐릭터와 같은 체크포인트·화풍 LoRA를 쓰되, 인물용 문구(1girl, full body 등)는 뺀다.
"""
import json, sys, time, urllib.request
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import CKPT, CONTROLNET, HOST, LORA, OUTPUT, upload  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
CAND = ROOT / "art-source" / "screens"
SCREENS = ROOT / "Assets" / "Art" / "Screens"
GUIDES = ROOT / "art-source" / "guides" / "screen-layout"

STYLE = ("yoneyama_mai, masterpiece, best quality, (pastel colors:1.2), soft colors, light colors, thin lineart, "
         "(colored lineart:1.1), watercolor (medium), soft shading")
NEG = "(text:1.4), (japanese text:1.4), (kanji:1.3), (yellow tint:1.3), sepia, monochrome, flat color, (shelf under the window:1.2), cafe, kitchen, (pink walls:1.3), pink tint, (glass jars:1.3), (bottles:1.2), mint green wall, blue wall, people, character, 1girl, humans, text, letters, watermark, signature, lowres, blurry, cluttered, oversaturated, dark, vivid colors, black outline, thick lineart"
SHOP = ("no humans, interior of a small cozy mysterious curio shop in a quiet town, old wooden interior, (cream beige plaster wall:1.2), "
        "dark wooden floorboards, wooden wall shelves on the left, (empty top shelf:1.4), (empty middle shelf:1.4), "
        "a few old books and a small brass scale on the bottom shelf, tall wooden pillar, large wooden window on the right wall, "
        "(blank wooden plank under the window:1.1), wooden shop counter with a small brass bell, "
        "a small paper lantern hanging from the ceiling, potted plant in the corner, warm afternoon sunlight from the window, "
        "soft cel shading, brown outlines, muted warm palette, visual novel background, eye level, wide shot")
# 2026-11-13 다시: 첫 배경(shop_day_24)은 카페처럼 밋밋했고 간판 자리에 작은 선반이 그려졌다(사용자 '배경 다시')
WINDOW = "no humans, scenery, {season}, gentle green hills, clear blue sky, small town rooftops in the distance, soft cel shading, brown outlines, muted warm palette"
PROP = ("{obj}, single object, (no animals:1.2), no face, centered, front view slightly from above, no humans, (simple white background:1.3), "
        "soft cel shading, brown outlines, muted warm palette, game item")

# [조정값] 구도 가이드 ControlNet(Canny) 강도·적용 구간
LAYOUT_STRENGTH, LAYOUT_END = 0.7, 0.6   # 0.55·0.6은 구도를 거의 안 따랐다(2026-11-13)
# [조정값] 구도 가이드에서 시작해 다시 그리는 정도(낮을수록 가이드 색·위치를 그대로 따름)
LAYOUT_DENOISE = 0.92   # 0.72는 가이드처럼 납작하게 나왔다
# [조정값] 배경 채도 배율과 흐림 반지름(px)
BG_SATURATION, BG_BLUR = 0.75, 0.7
# [조정값] 1920×1080 기준 창 유리 자리(문서 표). 이 안에서 밝은 하늘색·흰빛은 투명, 창살·창틀(짙은 갈색)은 남긴다
GLASS_BOX = (1310, 110, 1810, 490)
FRAME_DARK = 140   # 밝기가 이보다 낮으면 창틀로 본다
# [조정값] 소품: 512 캔버스에서 물건 높이 비율, 바닥 그림자 불투명도
PROP_FILL, SHADOW_ALPHA = 0.8, 60


def run(wf, out_node):
    req = urllib.request.Request(f"{HOST}/prompt", data=json.dumps({"prompt": wf}).encode(),
                                 headers={"Content-Type": "application/json"})
    pid = json.loads(urllib.request.urlopen(req).read())["prompt_id"]
    while True:
        h = json.loads(urllib.request.urlopen(f"{HOST}/history/{pid}").read())
        if pid in h:
            if h[pid].get("status", {}).get("status_str") == "error":
                raise SystemExit(json.dumps(h[pid]["status"], ensure_ascii=False)[:2000])
            return h[pid]["outputs"][out_node]["images"][0]["filename"]
        time.sleep(1)


def base_wf(prefix, seed, prompt, w, h, neg=NEG):
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{STYLE}, {prompt}"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": neg}},
        "14": {"class_type": "EmptyLatentImage", "inputs": {"width": w, "height": h, "batch_size": 1}},
        "15": {"class_type": "KSampler", "inputs": {
            "model": ["2", 0], "positive": ["3", 0], "negative": ["4", 0], "latent_image": ["14", 0],
            "seed": seed, "steps": 28, "cfg": 5.5, "sampler_name": "euler_ancestral", "scheduler": "normal", "denoise": 1.0}},
        "16": {"class_type": "VAEDecode", "inputs": {"samples": ["15", 0], "vae": ["1", 2]}},
        "17": {"class_type": "SaveImage", "inputs": {"images": ["16", 0], "filename_prefix": prefix}},
    }


def layout_control(guide):
    """구도 가이드에서 선반 위칸·가운데칸 물건과 창 안 풍경을 지운다(그 자리는 비워 둬야 하므로)."""
    img = Image.open(guide).convert("RGB")
    d = ImageDraw.Draw(img)
    wall = img.getpixel((600, 100))
    d.rectangle([60, 90, 350, 180], fill=wall)          # 위칸 꽃병·상자
    d.rectangle([60, 200, 350, 297], fill=wall)         # 가운데칸 위
    glass = (205, 225, 240)
    for box in [(931, 93, 1087, 208), (1097, 93, 1253, 208), (931, 218, 1087, 334), (1097, 218, 1253, 334)]:
        d.rectangle(box, fill=glass)                    # 창 유리는 단색(창살만 남김)
    d.rectangle([1110, 368, 1220, 400], fill=img.getpixel((1000, 385)))   # 간판 별(게임이 그림)
    CAND.mkdir(parents=True, exist_ok=True)
    path = CAND / "_layout_control.png"
    img.save(path)
    return path


def gen_bg(prefix, seed, guide=GUIDES / "layout_spring.png"):
    wf = base_wf(prefix, seed, SHOP, 1344, 768)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(layout_control(guide))}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": LAYOUT_STRENGTH, "start_percent": 0.0, "end_percent": LAYOUT_END, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    # 구도 가이드 자체를 시작 그림으로 쓴다(img2img). 선만으로는 선반·창 위치가 가이드와 달라졌다(2026-11-13)
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = LAYOUT_DENOISE
    save(run(wf, "17"), prefix)


def gen_plain(prefix, seed, prompt, w, h):
    save(run(base_wf(prefix, seed, prompt, w, h), "17"), prefix)


def save(name, prefix):
    CAND.mkdir(parents=True, exist_ok=True)
    Image.open(OUTPUT / name).save(CAND / f"{prefix}.png")
    print(CAND / f"{prefix}.png")


def finish_bg(src, out=None):
    img = Image.open(src).convert("RGB")
    big = img.resize((1920, round(1920 * img.height / img.width)), Image.LANCZOS)   # 1344×768 → 1920×1097
    top = (big.height - 1080) // 2
    big = big.crop((0, top, 1920, top + 1080))
    # 배경이 딸보다 먼저 보이지 않게 채도를 낮추고 아주 살짝 흐린다(문서 판단 기준 3)
    from PIL import ImageEnhance
    big = ImageEnhance.Color(big).enhance(BG_SATURATION).filter(ImageFilter.GaussianBlur(BG_BLUR)).convert("RGBA")
    px = big.load()
    x0, y0, x1, y1 = GLASS_BOX
    alpha = Image.new("L", big.size, 255)
    a = alpha.load()
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b, _ = px[x, y]
            if (r + g + b) / 3 > FRAME_DARK and not (r > g + 25 and g > b):   # 밝고 갈색이 아닌 곳 = 유리
                a[x, y] = 0
    alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    big.putalpha(alpha)
    out = Path(out) if out else SCREENS / "bg_shop_day.png"   # 2026-11-20부터 이미지 세션은 art-source/export/로만 낸다
    out.parent.mkdir(parents=True, exist_ok=True)
    big.save(out)
    print(out)


def finish_win(src, name):
    SCREENS.mkdir(parents=True, exist_ok=True)
    Image.open(src).convert("RGB").resize((1024, 768), Image.LANCZOS).save(SCREENS / name)
    print(SCREENS / name)


def finish_prop(src, name):
    from export_character_art import remove_white_background
    cut = remove_white_background(Image.open(src).convert("RGB"))
    cut = cut.crop(cut.getbbox())
    s = 512 * PROP_FILL / max(cut.size)
    cut = cut.resize((round(cut.width * s), round(cut.height * s)), Image.LANCZOS)
    canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    x, y = (512 - cut.width) // 2, 512 - 30 - cut.height
    sh = Image.new("RGBA", (512, 512), (0, 0, 0, 0))   # 바닥에 닿는 줄의 엷은 그림자
    ImageDraw.Draw(sh).ellipse([x + cut.width * 0.1, 512 - 42, x + cut.width * 0.9, 512 - 18], fill=(90, 62, 51, SHADOW_ALPHA))
    canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(5)))
    canvas.alpha_composite(cut, (x, y))
    SCREENS.mkdir(parents=True, exist_ok=True)
    canvas.save(SCREENS / name)
    print(SCREENS / name)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "bg":
        gen_bg(a[1], int(a[2]), Path(a[3]) if len(a) > 3 else GUIDES / "layout_spring.png")
    elif a[0] == "win":
        gen_plain(a[1], int(a[2]), WINDOW.format(season=a[3]), 1024, 768)
    elif a[0] == "prop":
        gen_plain(a[1], int(a[2]), PROP.format(obj=a[3]), 1024, 1024)
    elif a[0] == "finish-bg":
        finish_bg(a[1])
    elif a[0] == "finish-win":
        finish_win(a[1], a[2])
    elif a[0] == "finish-prop":
        finish_prop(a[1], a[2])


def clear_shelves(src, out, seed=1):
    """선반 위칸·가운데칸 위의 물건을 지운다(계절 상품·손님 선물 자리, 문서 '선반 비우기').
    1344×768 후보 기준 자리. [조정값] SHELF_CLEAR"""
    img = Image.open(src).convert("RGB")
    mask = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(mask)
    for box in SHELF_CLEAR:
        d.rectangle(box, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(3))
    CAND.mkdir(parents=True, exist_ok=True)
    img.save(CAND / "_clear_in.png"); mask.convert("RGB").save(CAND / "_clear_mask.png")
    wf = base_wf("shelf_clear", seed, "no humans, (empty wooden wall shelf:1.3), nothing on the shelf, plain cream wall, warm sunlight", img.width, img.height,
                 NEG + ", objects, cups, books, jars, vase, frames")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_clear_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_clear_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(out)
    print(out)


# 선반 위칸·가운데칸 물건 자리(1344×768 기준, 선반 판 바로 위). 후보마다 선반 높이가 조금 달라 고른 후보에 맞춰 고친다
SHELF_CLEAR = [(55, 105, 357, 179), (55, 225, 357, 297)]

if __name__ == "__main__" and sys.argv[1] == "clear-shelves":
    clear_shelves(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 1)


def clear_shelves_patch(src, out, wall_src=(55, 18, 357, 95)):
    """선반 위 물건 자리를 바로 위 빈 벽 조각으로 덮는다(AI 다시 그리기는 자꾸 새 물건을 그려 넣었다, 2026-11-13)."""
    img = Image.open(src).convert("RGB")
    patch = img.crop(wall_src)
    for box in SHELF_CLEAR:
        w, h = box[2] - box[0], box[3] - box[1]
        piece = patch.resize((w, h), Image.LANCZOS)
        m = Image.new("L", (w, h), 255).filter(ImageFilter.GaussianBlur(0))
        fm = Image.new("L", (w, h), 0)
        ImageDraw.Draw(fm).rectangle([4, 4, w - 5, h - 1], fill=255)
        img.paste(piece, box[:2], fm.filter(ImageFilter.GaussianBlur(3)))
    img.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "patch-shelves":
    clear_shelves_patch(sys.argv[2], sys.argv[3])


def gen_win_from(prefix, seed, season, base_png):
    """봄 창밖 그림에서 시작해(img2img) 계절만 바꾼다. 같은 시드라도 처음부터 그리면 구도가 달라져 네 계절이 이어져 보이지 않았다(2026-11-13)."""
    wf = base_wf(prefix, seed, WINDOW.format(season=season), 1024, 768)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(Path(base_png))}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = WIN_SEASON_DENOISE
    save(run(wf, "17"), prefix)


# [조정값] 계절 창밖을 봄 그림에서 바꿀 때 다시 그리는 정도
WIN_SEASON_DENOISE = float(__import__("os").environ.get("WIN_DN", "0.68"))   # 여름·가을은 0.8(0.68은 봄 꽃이 남음)

if __name__ == "__main__" and sys.argv[1] == "win-from":
    gen_win_from(sys.argv[2], int(sys.argv[3]), sys.argv[4], sys.argv[5])


def redraw_region(src, out, boxes, prompt, seed=1, extra_neg=""):
    """배경의 정해진 자리만 다시 그린다(1344×768 후보 기준 좌표). 탁자 위·안 소품 바꾸기 등."""
    img = Image.open(src).convert("RGB")
    mask = Image.new("L", img.size, 0)
    for b in boxes:
        ImageDraw.Draw(mask).rectangle(b, fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(4))
    CAND.mkdir(parents=True, exist_ok=True)
    img.save(CAND / "_region_in.png"); mask.convert("RGB").save(CAND / "_region_mask.png")
    wf = base_wf("region", seed, "no humans, " + prompt + ", warm afternoon sunlight, soft cel shading, brown outlines, muted warm palette",
                 img.width, img.height, NEG + (", " + extra_neg if extra_neg else ""))
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_region_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_region_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(out)
    print(out)


# [조정값] 가게 배경(shop_day_24) 탁자 위 소품 자리와 탁자 안 칸 자리(1344×768 기준)
COUNTER_TOP = (840, 425, 1305, 486)
COUNTER_CUBBY = (838, 512, 1282, 604)

if __name__ == "__main__" and sys.argv[1] == "counter":
    redraw_region(sys.argv[2], sys.argv[3], [COUNTER_TOP, COUNTER_CUBBY],
                  "(old brass shop bell:1.2) and (small antique wooden cash box:1.2) on the wooden shop counter, "
                  "(rows of old leather-bound books and small wooden boxes neatly stored inside the counter shelves:1.2)",
                  int(sys.argv[4]), "bowl, food, popcorn, cup, plate, dishes")


def win_recolor_crown(base_png, prefix, seed, season_prompt):
    """봄 창밖에서 나무 꽃(분홍·흰) 자리만 다시 그린다. 하늘·집·언덕은 봄 그림 그대로라 네 계절 채도·구도가 맞는다.
    여름을 img2img 0.9로 다시 그렸을 때 하늘이 청록으로 진해지고 지붕이 빠졌다(2026-11-13, 개발 세션 요청)."""
    img = Image.open(base_png).convert("RGB").resize((1024, 768), Image.LANCZOS)
    m = Image.new("L", img.size, 0)
    px, mp = img.load(), m.load()
    for y in range(0, CROWN_BOTTOM):
        for x in range(img.width):
            r, g, b = px[x, y]
            if r > 150 and (r >= b - 8 or g < r + 5):   # 분홍·흰·연보라 꽃(하늘은 초록·파랑이 빨강보다 큼)
                mp[x, y] = 255
    m = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(3))
    CAND.mkdir(parents=True, exist_ok=True)
    img.save(CAND / "_crown_in.png"); m.convert("RGB").save(CAND / "_crown_mask.png")
    wf = base_wf(prefix, seed, WINDOW.format(season=season_prompt), 1024, 768, NEG + ", cherry blossom, pink flowers, white flowers, (teal:1.3), (cyan:1.3), purple")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_crown_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_crown_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), m)
    img.save(CAND / f"{prefix}.png")
    print(CAND / f"{prefix}.png")


# [조정값] 창밖 나무 꽃 자리를 찾는 아래 한계(px, 1024×768). 이 아래 집·언덕은 건드리지 않는다
CROWN_BOTTOM = 590

if __name__ == "__main__" and sys.argv[1] == "win-crown":
    win_recolor_crown(sys.argv[2], sys.argv[3], int(sys.argv[4]), sys.argv[5])


# ── D 시안(shop_day_43, 2026-11-13 사용자 선택 '담백한 벽 + 화분') ──
# [조정값] 1344×768 기준. 선반 위칸·가운데칸 물건 자리(계절 상품·손님 선물이 놓일 곳), 간판 판자 위 책 자리
D_SHELF_CLEAR = [(50, 105, 357, 180), (110, 235, 357, 297)]
D_SIGN_CLEAR = (952, 349, 1234, 373)
D_WALL_SRC = (55, 18, 357, 95)
# [조정값] 탁자 위 다시 그릴 자리(왼쪽 화분은 남긴다)
D_COUNTER_TOP = (926, 418, 1302, 493)
# 소품이 어색했던 까닭: 배경은 정면 눈높이인데 소품만 위에서 내려다본 구도였다(사용자, 2026-11-13)
EYE_LEVEL = "(front view:1.3), (from side:1.2)"   # eye level이라 쓰면 눈알을, 가중치 많은 긴 문구는 흐릿한 색을 그렸다
FROM_ABOVE_NEG = "(from above:1.3), top-down view, high angle"


def patch_d(src, out):
    """D 배경의 선반 위칸·가운데칸 물건과 간판 판자 위 책을 빈 벽 조각으로 덮는다."""
    img = Image.open(src).convert("RGB")
    patch = img.crop(D_WALL_SRC)
    for box in D_SHELF_CLEAR + [D_SIGN_CLEAR]:
        w, h = box[2] - box[0], box[3] - box[1]
        piece = patch.resize((w, h), Image.LANCZOS)
        fm = Image.new("L", (w, h), 0)
        ImageDraw.Draw(fm).rectangle([3, 3, w - 4, h - 1], fill=255)
        img.paste(piece, box[:2], fm.filter(ImageFilter.GaussianBlur(2)))
    img.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] == "patch-d":
    patch_d(sys.argv[2], sys.argv[3])

if __name__ == "__main__" and sys.argv[1] == "counter-d":
    redraw_region(sys.argv[2], sys.argv[3], [D_COUNTER_TOP],
                  EYE_LEVEL + ", on the wooden shelf: (old brass shop bell:1.2), (small antique wooden cash box:1.1), "
                  "(two old books standing upright:1.1)",
                  int(sys.argv[4]), FROM_ABOVE_NEG + ", bowl, food, dough, cream, cloth, cup, plate, dishes")

# 소품 하나씩(정면 눈높이). 탁자 자리를 AI로 다시 그리면 큰 상자 하나로 뭉쳤다(2026-11-13)
PROP_EYE = ("{obj}, single object, (no animals:1.2), no face, centered, " + EYE_LEVEL + ", no humans, (simple white background:1.3), "
            "soft cel shading, brown outlines, muted warm palette, game item")
# [조정값] D 탁자 빈 벽을 가져올 자리(같은 높이, 기둥과 탁자 사이 빈 벽)
D_COUNTER_WALL_X = 450

if __name__ == "__main__" and sys.argv[1] == "prop-eye":
    wf = base_wf(sys.argv[2], int(sys.argv[3]), PROP_EYE.format(obj=sys.argv[4]), 1024, 1024, NEG + ", " + FROM_ABOVE_NEG)
    save(run(wf, "17"), sys.argv[2])

if __name__ == "__main__" and sys.argv[1] == "clear-counter-d":
    img = Image.open(sys.argv[2]).convert("RGB")
    x0, y0, x1, y1 = D_COUNTER_TOP
    piece = img.crop((D_COUNTER_WALL_X, y0, D_COUNTER_WALL_X + x1 - x0, y1))
    fm = Image.new("L", piece.size, 0)
    ImageDraw.Draw(fm).rectangle([3, 3, piece.width - 4, piece.height - 1], fill=255)
    img.paste(piece, (x0, y0), fm.filter(ImageFilter.GaussianBlur(2)))
    img.save(sys.argv[3]); print(sys.argv[3])

# [조정값] D 탁자 위 소품을 하나씩 그릴 자리와 내용(1344×768). 자리 크기가 곧 소품 크기다.
# 소품만 흰 바탕에 따로 그리면 'front view/from side/eye level'을 사람·눈 그림으로 읽었다(2026-11-13)
D_COUNTER_ITEMS = [
    ((936, 442, 992, 493), "a small antique brass hand bell standing on the shelf"),
    ((1022, 424, 1092, 493), "(three old leather-bound books standing upright:1.2), spines facing forward"),
    ((1150, 448, 1272, 493), "(small antique wooden chest with brass corners:1.2), lid closed"),
]

if __name__ == "__main__" and sys.argv[1] == "counter-items-d":
    src, out, seed = sys.argv[2], sys.argv[3], int(sys.argv[4])
    for i, (box, what) in enumerate(D_COUNTER_ITEMS):
        redraw_region(src if i == 0 else out, out, [box], "wooden wall shelf, " + what + ", one object only",
                      seed + i, FROM_ABOVE_NEG + ", bowl, food, cup, plate")


def redraw_zoomed(src, out, area, box, prompt, seed, extra_neg="", zoom=2, denoise=1.0):
    """area(1344×768 좌표)를 zoom배 키워 box 자리만 그리고 다시 줄여 붙인다. 작은 소품이 뭉개지지 않게(2026-11-13)."""
    img = Image.open(src).convert("RGB")
    ax0, ay0, ax1, ay1 = area
    w, h = (ax1 - ax0) * zoom // 8 * 8, (ay1 - ay0) * zoom // 8 * 8
    big = img.crop(area).resize((w, h), Image.LANCZOS)
    sx, sy = w / (ax1 - ax0), h / (ay1 - ay0)
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rectangle([(box[0] - ax0) * sx, (box[1] - ay0) * sy, (box[2] - ax0) * sx, (box[3] - ay0) * sy], fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(6))
    big.save(CAND / "_zoom_in.png"); mask.convert("RGB").save(CAND / "_zoom_mask.png")
    wf = base_wf("zoom", seed, "no humans, " + prompt + ", soft cel shading, brown outlines, muted warm palette", w, h,
                 NEG + (", " + extra_neg if extra_neg else ""))
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_zoom_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_zoom_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = denoise
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    big.paste(gen, (0, 0), mask)
    img.paste(big.resize((ax1 - ax0, ay1 - ay0), Image.LANCZOS), area[:2])
    img.save(out)


# [조정값] 키워 그릴 탁자 둘레(1344×768)
D_COUNTER_AREA = (800, 340, 1330, 580)
D_COUNTER_ITEMS = [
    ((934, 432, 998, 494), "(small antique brass hand bell with a dark wooden handle:1.2) standing on the wooden shelf"),
    ((1018, 404, 1098, 494), "(three old leather-bound books in muted brown and dark green standing upright:1.2) on the wooden shelf"),
    ((1138, 438, 1282, 494), "(small antique dark wooden chest with brass corners:1.2), lid closed, on the wooden shelf"),
]

if __name__ == "__main__" and sys.argv[1] == "counter-zoom-d":
    src, out, seed = sys.argv[2], sys.argv[3], int(sys.argv[4])
    for i, (box, what) in enumerate(D_COUNTER_ITEMS):
        redraw_zoomed(src if i == 0 else out, out, D_COUNTER_AREA, box, what + ", one object only", seed + i,
                      FROM_ABOVE_NEG + ", bowl, food, cup, plate, purple")
    print(out)


# 빈 자리에 상자를 그려 달라고 하면 벽만 다시 그렸다. 갈색 덩어리를 먼저 놓고 덜 다시 그린다(2026-11-13)
# [조정값] 상자 덩어리 자리·색, 다시 그리는 정도
D_CHEST_BLOCK = (1152, 452, 1268, 493)
D_CHEST_COLOR, D_CHEST_LID = (112, 74, 48), (92, 60, 38)
D_CHEST_DENOISE = 0.7

if __name__ == "__main__" and sys.argv[1] == "chest-d":
    src, out, seed = sys.argv[2], sys.argv[3], int(sys.argv[4])
    img = Image.open(src).convert("RGB")
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = D_CHEST_BLOCK
    d.rectangle(D_CHEST_BLOCK, fill=D_CHEST_COLOR)
    d.rectangle((x0 - 2, y0, x1 + 2, y0 + 10), fill=D_CHEST_LID)
    d.rectangle(((x0 + x1) // 2 - 5, y0 + 8, (x0 + x1) // 2 + 5, y0 + 20), fill=(190, 150, 80))
    img.save(CAND / "_chest_block.png")
    redraw_zoomed(CAND / "_chest_block.png", out, D_COUNTER_AREA, (x0 - 6, y0 - 8, x1 + 6, y1),
                  "(small antique dark wooden chest with brass corners and a brass latch:1.3), lid closed, on the wooden shelf, one object only",
                  seed, FROM_ABOVE_NEG + ", bowl, white, cup, plate", denoise=D_CHEST_DENOISE)
    print(out)


# ── 선반 위 소품을 정면으로(2026-11-13, 사용자 '다시 그려 줘') ──
# 흰 벽 + 정면 나무 선반 판을 깔고 그 위 자리만 그린다. 판이 정면이라 소품도 정면 눈높이로 그려진다.
# [조정값] 1024 캔버스에서 선반 판 위쪽 줄, 판 두께, 소품 자리(가로 여백)
SHELF_TOP, SHELF_THICK, SHELF_MARGIN = 800, 60, 330   # 여백 250은 소품을 두세 개 그렸다


def shelf_canvas():
    img = Image.new("RGB", (1024, 1024), (250, 248, 244))
    d = ImageDraw.Draw(img)
    d.rectangle((0, SHELF_TOP, 1024, SHELF_TOP + SHELF_THICK), fill=(120, 80, 52))
    d.line((0, SHELF_TOP, 1024, SHELF_TOP), fill=(150, 104, 70), width=4)
    return img


def prop_on_shelf(prefix, seed, obj, block=None):
    """block: (색, 상자) 소품 자리에 먼저 놓을 덩어리. 빈 자리만 주면 벽을 다시 그리는 일이 있었다."""
    img = shelf_canvas()
    denoise = 1.0
    if block:
        color, box = block
        ImageDraw.Draw(img).ellipse(box, fill=color)
        denoise = 0.85
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rectangle((SHELF_MARGIN, 120, 1024 - SHELF_MARGIN, SHELF_TOP + 4), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(8))
    img.save(CAND / "_shelf_in.png"); mask.convert("RGB").save(CAND / "_shelf_mask.png")
    wf = base_wf(prefix, seed, f"no humans, (single {obj} standing on a wooden shelf:1.3), plain white wall, "
                 "simple background, still life, centered, soft cel shading, brown outlines, muted warm palette, game item",
                 1024, 1024, NEG + ", " + FROM_ABOVE_NEG + ", (multiple objects:1.3), (two vases:1.2), animal, sheep, face")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_shelf_in.png")}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(CAND / "_shelf_mask.png")}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = denoise
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    img.paste(gen, (0, 0), mask)
    img.save(CAND / f"{prefix}.png")
    print(CAND / f"{prefix}.png")


# [조정값] 소품으로 볼 밝기 한계, 한 덩어리로 볼 빈 줄 폭(px)
SHELF_INK, SHELF_GAP = 225, 14
SHELF_WHITE = 226   # [조정값] 이보다 밝은 무채색은 바탕


def finish_shelf_prop(src, name):
    """선반 판 위만 잘라 흰 바탕을 지우고 finish_prop과 같은 규격(512, 그림자)으로 만든다."""
    cut = Image.open(src).convert("RGB").crop((0, 0, 1024, SHELF_TOP - 2))
    # 캔버스 바탕(250,248,244)과 다시 그린 자리의 바탕이 조금 달라 옅은 판이 남았다: 밝고 색이 옅은 곳은 흰색으로
    px = cut.load()
    for y in range(cut.height):
        for x in range(cut.width):
            r, g, b = px[x, y]
            if min(r, g, b) > SHELF_WHITE and max(r, g, b) - min(r, g, b) < 18:
                px[x, y] = (255, 255, 255)
    # 옆에 딸려 그려진 작은 싹·꽃은 버린다: 빈 세로줄로 나뉜 덩어리 중 가장 넓은 것만 남긴다
    gray = cut.convert("L").point(lambda v: 255 if v < SHELF_INK else 0)
    cols = [any(gray.getpixel((x, y)) for y in range(0, gray.height, 3)) for x in range(gray.width)]
    runs, start = [], None
    for x, on in enumerate(cols + [False]):
        if on and start is None: start = x
        if not on and start is not None: runs.append((start, x)); start = None
    merged = []
    for r in runs:   # 틈이 좁으면 한 덩어리
        if merged and r[0] - merged[-1][1] < SHELF_GAP: merged[-1] = (merged[-1][0], r[1])
        else: merged.append(r)
    if merged:
        x0, x1 = max(merged, key=lambda r: r[1] - r[0])
        blank = Image.new("RGB", cut.size, (255, 255, 255)); blank.paste(cut.crop((x0, 0, x1, cut.height)), (x0, 0)); cut = blank
    tmp = CAND / "_shelf_cut.png"
    white = Image.new("RGB", (1024, 1024), (255, 255, 255)); white.paste(cut, (0, 0)); white.save(tmp)
    finish_prop(tmp, name)


if __name__ == "__main__" and sys.argv[1] == "prop-shelf":
    blk = None
    if len(sys.argv) > 5:   # 덩어리 색 "#rrggbb" 와 "x0,y0,x1,y1"
        c = sys.argv[5].lstrip("#")
        blk = (tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)), tuple(int(v) for v in sys.argv[6].split(",")))
    prop_on_shelf(sys.argv[2], int(sys.argv[3]), sys.argv[4], blk)

if __name__ == "__main__" and sys.argv[1] == "finish-shelf-prop":
    finish_shelf_prop(sys.argv[2], sys.argv[3])


# ── 저녁 가게(2026-11-20) ──
# 낮 배경(D, shop_day_43_k3)에서 시작해 빛만 저녁으로 바꾼다. 선반·창·간판 자리가 낮과 같아야 게임 배치가 그대로 맞는다.
DUSK_SHOP = ("no humans, interior of a small cozy curio shop in the evening, (warm orange lamp light:1.3), (dusk:1.2), "
             "soft blue evening shadows, (glowing paper lantern:1.1), cream plaster wall, wooden shelves, wooden pillar, "
             "large wooden window, wooden counter shelf, soft cel shading, brown outlines, muted warm palette, visual novel background, eye level")
# [조정값] 저녁 배경 다시 그리는 정도(높으면 선반·창 자리가 바뀜)
DUSK_DENOISE = float(__import__("os").environ.get("DUSK_DN", "0.5"))


def gen_bg_dusk(prefix, seed, base_png):
    wf = base_wf(prefix, seed, DUSK_SHOP, 1344, 768, NEG + ", daylight, bright sunlight, night sky inside, people")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(Path(base_png))}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = DUSK_DENOISE
    save(run(wf, "17"), prefix)


if __name__ == "__main__" and sys.argv[1] == "bg-dusk":
    gen_bg_dusk(sys.argv[2], int(sys.argv[3]), sys.argv[4])
if __name__ == "__main__" and sys.argv[1] == "finish-bg-to":
    finish_bg(sys.argv[2], sys.argv[3])
if __name__ == "__main__" and sys.argv[1] == "finish-win-to":
    Path(sys.argv[3]).parent.mkdir(parents=True, exist_ok=True)
    Image.open(sys.argv[2]).convert("RGB").resize((1024, 768), Image.LANCZOS).save(sys.argv[3])
    print(sys.argv[3])


# [조정값] 저녁 빛(코드로 입힘): 전체 밝기, 푸른 그늘 색(곱하기), 등불 빛 자리(1344×768)·반지름·색·세기
DUSK_BRIGHT = 0.66
DUSK_SHADE = (0.80, 0.80, 1.0)
DUSK_LAMPS = [((1080, 470), 560, (255, 170, 90), 0.75), ((280, 300), 420, (255, 180, 105), 0.45)]   # 0.42·0.22는 빛이 거의 안 보이고 회보라만 남았다
# [조정값] 저녁 창밖: 하늘 위 보라·지평선 주황 덧칠 세기, 전체 밝기
DUSK_SKY_TOP, DUSK_SKY_LOW, DUSK_SKY_ALPHA, DUSK_WIN_BRIGHT = (150, 110, 170), (250, 140, 90), 0.9, 0.9   # 위를 보라로만 하면 파란 하늘이 남았다


def dusk_grade(img, lamps=DUSK_LAMPS):
    """낮 그림에 저녁 빛을 입힌다. 그림을 다시 그리지 않아 선반·창·간판 자리가 낮과 같다.
    AI로 다시 그리면(0.5~0.62) 빛은 낮 그대로이고 선반에 등이 생겼다(가운데 칸은 선물 자리라 비워야 함, 2026-11-20)."""
    from PIL import ImageChops
    img = img.convert("RGB")
    w, h = img.size
    dark = Image.eval(img, lambda v: int(v * DUSK_BRIGHT))
    shade = Image.new("RGB", (w, h), tuple(int(255 * c) for c in DUSK_SHADE))
    out = ImageChops.multiply(dark, shade)
    for (cx, cy), r, col, k in lamps:   # 등불 빛: 둥글게 퍼지는 따뜻한 빛을 '스크린'으로 더한다
        sx, sy = cx * w / 1344, cy * h / 768
        m = Image.new("L", (w, h), 0)
        rr = r * w / 1344
        ImageDraw.Draw(m).ellipse((sx - rr, sy - rr, sx + rr, sy + rr), fill=int(255 * k))
        m = m.filter(ImageFilter.GaussianBlur(rr / 2.2))
        warm = ImageChops.overlay(out, Image.new("RGB", (w, h), col))   # 겹치기라 어두운 선은 그대로(스크린은 뿌옇게 떴다)
        out = Image.composite(warm, out, m)
    return out


def dusk_window(img):
    """낮 창밖에 저녁 하늘을 덧칠한다(위 보라 → 지평선 주황을 곱하고, 아래쪽에 주황 노을빛을 더함). 네 계절이 같은 빛이 된다."""
    from PIL import ImageChops
    img = img.convert("RGB")
    w, h = img.size
    grad = Image.new("RGB", (1, h))
    for y in range(h):
        t = y / (h - 1)
        grad.putpixel((0, y), tuple(int(a + (b - a) * t) for a, b in zip(DUSK_SKY_TOP, DUSK_SKY_LOW)))
    grad = grad.resize((w, h))
    tinted = ImageChops.multiply(img, Image.eval(grad, lambda v: min(255, v + 40)))
    out = Image.blend(img, tinted, DUSK_SKY_ALPHA)
    glow = Image.new("L", (w, h), 0)
    ImageDraw.Draw(glow).ellipse((-w * 0.2, h * 0.55, w * 1.2, h * 1.5), fill=110)
    glow = glow.filter(ImageFilter.GaussianBlur(h / 6))
    out = ImageChops.screen(out, Image.composite(Image.new("RGB", (w, h), DUSK_SKY_LOW), Image.new("RGB", (w, h)), glow))
    return Image.eval(out, lambda v: int(v * DUSK_WIN_BRIGHT))


if __name__ == "__main__" and sys.argv[1] == "dusk-bg":
    dusk_grade(Image.open(sys.argv[2])).save(sys.argv[3]); print(sys.argv[3])
if __name__ == "__main__" and sys.argv[1] == "dusk-win":
    dusk_window(Image.open(sys.argv[2])).save(sys.argv[3]); print(sys.argv[3])


if __name__ == "__main__" and sys.argv[1] == "alpha-from":
    # 저녁 배경은 창 유리가 어두워져 밝기로 유리를 못 찾는다. 같은 자리의 낮 배경 투명 칸을 그대로 옮긴다(2026-11-20)
    img = Image.open(sys.argv[2]).convert("RGBA")
    img.putalpha(Image.open(sys.argv[3]).convert("RGBA").getchannel("A"))
    img.save(sys.argv[2]); print(sys.argv[2])
