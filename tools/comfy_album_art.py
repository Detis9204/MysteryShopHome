"""가족 앨범 사진 그림 3종(2026-12-15, UI 정리 세션 요청서 art-request-album-2026-12-15.md).

사진 속 그림은 게임이 가게 배경 + 그날 옷 딸 스탠딩을 겹쳐 그린다. 여기서는 그 위·아래에 놓일 틀·테이프·속지만 만든다.
글자·숫자·사람 없음. 색은 원래 색(옛 게임 색감은 게임이 입힘).

  python tools/comfy_album_art.py kraft [시드...]   → art-source/ui/album/kraft_<시드>.png (ComfyUI로 크라프트지 질감)
  python tools/comfy_album_art.py frame             → ui_photo_frame.png 480×600 (가운데 사진 창 투명)
  python tools/comfy_album_art.py tape              → ui_photo_tape.png 160×60
  python tools/comfy_album_art.py page <시드>       → bg_album_page.png 1920×1080
  python tools/comfy_album_art.py sheet             → art-source/preview/album_art.png (회고 ② 배치 흉내)
최종본은 art-source/export에 두고, 요청서가 정한 Assets 경로에도 복사한다(커밋은 하지 않음).
"""
import math
import random
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
WORK = ROOT / "art-source" / "ui" / "album"
EXPORT = ROOT / "art-source" / "export"
PAPER_TEX = ROOT / "art-source" / "ui" / "album" / "kraft_2.png"   # tex_paper_1은 접힌 종이 모양이 비쳐 쓰지 않음(12-15)
DEST = {"ui_photo_frame": ROOT / "Assets/Art/UI", "ui_photo_tape": ROOT / "Assets/Art/UI", "bg_album_page": ROOT / "Assets/Art/Screens"}

# ── 사진 틀(요청서 크기) ──
FRAME_W, FRAME_H = 480, 600
WIN = (30, 30, 30, 130)                 # 사진 창 여백: 왼, 위, 오른, 아래
FRAME_COLOR = (247, 240, 224)           # [조정값] 살짝 바랜 크림색
FRAME_GRAIN = 0.10                      # [조정값] 종이 결 세기
EDGE_SHADE = 0.10                       # [조정값] 가장자리 옅은 그림자(어둡게 하는 정도)
# ── 테이프 ──
TAPE_W, TAPE_H = 160, 60
TAPE_COLOR = (238, 206, 140)            # [조정값] 옅은 꿀색
TAPE_ALPHA = 200                        # [조정값] 반투명(0~255)
# ── 속지 ──
PAGE_W, PAGE_H = 1920, 1080
PAGE_TINT = (120, 86, 60)               # [조정값] 짙은 크라프트 갈색(질감 평균을 이 색에 맞춤)
PAGE_VIGNETTE = 0.28                    # [조정값] 가장자리 어둡게
MOUNT_COLOR = (88, 62, 44)              # [조정값] 사진 꽂이 자국 색
KRAFT_PROMPT = ("(seamless brown kraft paper texture:1.3), flat top view, uniform lighting, subtle paper fibers, "
                "faint speckles, matte, no objects, full frame texture")
KRAFT_NEG = "text, letters, watermark, objects, shadow, fold, crease, wrinkles, photo frame, border, people, nsfw"


def _grain(size, seed=3, amount=FRAME_GRAIN):
    """종이 결: ComfyUI로 만든 민무늬 종이(kraft_2)에서 밝기 변화만 빌린다(평균 0인 -/+ 값)."""
    import numpy as np
    # 크게 흐린 것과의 차이(잔결)만 쓴다
    src = Image.open(PAPER_TEX).convert("L").resize(size, Image.LANCZOS)
    tex = np.asarray(src, dtype=np.float32) - np.asarray(src.filter(ImageFilter.GaussianBlur(6)), dtype=np.float32)
    return tex * amount * 25


def _apply_grain(img, grain):
    import numpy as np
    a = np.asarray(img, dtype=np.float32).copy()
    a[..., :3] += grain[..., None]
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), img.mode)


def frame():
    W, H = FRAME_W, FRAME_H
    img = Image.new("RGBA", (W, H), FRAME_COLOR + (255,))
    img = _apply_grain(img, _grain((W, H)))
    # 가장자리 옅은 그림자(종이 안쪽으로 번짐)
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).rectangle([0, 0, W - 1, H - 1], outline=255, width=6)
    m = m.filter(ImageFilter.GaussianBlur(5)).point(lambda v: round(v * EDGE_SHADE * 2.2))
    dark = Image.new("RGBA", (W, H), (120, 96, 70, 255))
    img = Image.composite(dark, img, m)
    # 사진 창: 안쪽 가장자리에 아주 얇은 눌림 그림자(위·왼쪽 진하게)
    x0, y0, x1, y1 = WIN[0], WIN[1], W - WIN[2], H - WIN[3]
    sh = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(sh)
    d.rectangle([x0 - 3, y0 - 3, x1 + 2, y1 + 2], fill=90)
    d.rectangle([x0 - 1, y0 - 1, x1 + 3, y1 + 3], fill=40)
    sh = sh.filter(ImageFilter.GaussianBlur(2))
    img = Image.composite(Image.new("RGBA", (W, H), (110, 90, 66, 255)), img, sh.point(lambda v: v // 2))
    # 창 뚫기
    a = img.getchannel("A")
    ImageDraw.Draw(a).rectangle([x0, y0, x1 - 1, y1 - 1], fill=0)
    img.putalpha(a)
    return _save(img, "ui_photo_frame")


def tape():
    W, H = TAPE_W, TAPE_H
    rnd = random.Random(7)
    # 양 끝을 손으로 찢은 톱니 모양
    pts = []
    for y in range(0, H + 1, 4):
        pts.append((4 + rnd.randint(0, 6), y))
    right = [(W - 5 - rnd.randint(0, 6), y) for y in range(H, -1, -4)]
    poly = pts + right
    a = Image.new("L", (W, H), 0)
    ImageDraw.Draw(a).polygon(poly, fill=TAPE_ALPHA)
    img = Image.new("RGBA", (W, H), TAPE_COLOR + (255,))
    img = _apply_grain(img, _grain((W, H), amount=0.06))
    # 테이프 위·아래 가장자리는 살짝 진하게, 가운데는 살짝 밝게(광택 대신 얇은 종이 느낌)
    band = Image.new("L", (W, H), 0)
    bd = ImageDraw.Draw(band)
    for y in range(H):
        t = abs(y - H / 2) / (H / 2)
        bd.line([(0, y), (W, y)], fill=round(28 * t ** 3))
    img = Image.composite(Image.new("RGBA", (W, H), (180, 140, 80, 255)), img, band)
    img.putalpha(a.filter(ImageFilter.GaussianBlur(0.6)))
    return _save(img, "ui_photo_tape")


def kraft(seed):
    sys.argv = ["x", "noop"]
    sys.path.insert(0, str(ROOT / "tools"))
    import comfy_screen_art as c
    import comfy_lora_train as t
    wf = c.base_wf(f"kraft_{seed}", seed, KRAFT_PROMPT, 1344, 768, KRAFT_NEG)
    WORK.mkdir(parents=True, exist_ok=True)
    out = WORK / f"kraft_{seed}.png"
    Image.open(t.COMFY / "output" / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


def page(seed):
    tex = Image.open(WORK / f"kraft_{seed}.png").convert("RGB").resize((PAGE_W, PAGE_H), Image.LANCZOS)
    # 큰 얼룩은 빼고 결만 남긴다: 크게 흐린 것과의 차이 + 정한 색
    low = tex.filter(ImageFilter.GaussianBlur(60))
    detail = ImageChops.subtract(tex, low, 1, 128)
    base = Image.new("RGB", (PAGE_W, PAGE_H), PAGE_TINT)
    img = ImageChops.add(base, detail, 1, -128)
    # 가장자리 어둡게(가운데는 그대로 → 사진 9장이 올라갈 자리)
    vig = Image.new("L", (PAGE_W, PAGE_H), 0)
    vd = ImageDraw.Draw(vig)
    for i in range(60):
        t_ = i / 59
        vd.rectangle([i * 6, i * 4, PAGE_W - 1 - i * 6, PAGE_H - 1 - i * 4], outline=round(255 * PAGE_VIGNETTE * (1 - t_) ** 1.6))
    vig = vig.filter(ImageFilter.GaussianBlur(30))
    img = Image.composite(Image.new("RGB", img.size, (40, 26, 18)), img, vig)
    # 네 모서리 사진 꽂이 자국: 바깥 여백에 옛 사진이 꽂혀 있던 삼각 자국(옅게)
    marks = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(marks)
    for (cx, cy, w, h) in ((120, 110, 230, 170), (PAGE_W - 350, PAGE_H - 280, 230, 170)):   # 옛 사진 두 장의 흔적
        for (px, py, sx, sy) in ((cx, cy, 1, 1), (cx + w, cy, -1, 1), (cx, cy + h, 1, -1), (cx + w, cy + h, -1, -1)):
            md.polygon([(px, py), (px + sx * 34, py), (px, py + sy * 34)], fill=70)
        md.rectangle([cx, cy, cx + w, cy + h], outline=22, width=2)
    img = Image.composite(Image.new("RGB", img.size, MOUNT_COLOR), img, marks.filter(ImageFilter.GaussianBlur(1.2)))
    return _save(img.convert("RGBA"), "bg_album_page", rgb=True)


def _save(img, name, rgb=False):
    EXPORT.mkdir(parents=True, exist_ok=True)
    out = EXPORT / f"{name}.png"
    (img.convert("RGB") if rgb else img).save(out)
    dest = DEST[name] / f"{name}.png"
    shutil.copyfile(out, dest)
    print(out, "→", dest)
    return out


def sheet():
    """회고 ② 배치(240×300 칸, 3×3)를 흉내 낸 미리 보기. 사진 칸에는 가게 바탕을 임시로 넣는다."""
    page_ = Image.open(EXPORT / "bg_album_page.png").convert("RGBA")
    fr = Image.open(EXPORT / "ui_photo_frame.png").convert("RGBA")
    tp = Image.open(EXPORT / "ui_photo_tape.png").convert("RGBA")
    shop = Image.open(ROOT / "Assets/Art/Screens/bg_shop_day.png").convert("RGBA")
    fw, fh = 240, 300
    fr_s = fr.resize((fw, fh), Image.LANCZOS)
    wx0, wy0, wx1, wy1 = WIN[0] // 2, WIN[1] // 2, fw - WIN[2] // 2, fh - WIN[3] // 2
    photo = shop.resize((round(shop.width * (wy1 - wy0) / shop.height), wy1 - wy0), Image.LANCZOS)
    photo = photo.crop(((photo.width - (wx1 - wx0)) // 2, 0, (photo.width - (wx1 - wx0)) // 2 + wx1 - wx0, wy1 - wy0))
    rnd = random.Random(2)
    for i in range(9):
        x = 360 + (i % 5) * 250 if i < 5 else 485 + (i - 5) * 250
        y = 180 if i < 5 else 560
        card = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
        card.alpha_composite(photo, (wx0, wy0))
        card.alpha_composite(fr_s)
        ang = rnd.uniform(-4, 4)
        card = card.rotate(ang, expand=True, resample=Image.BICUBIC)
        shadow = Image.new("RGBA", card.size, (0, 0, 0, 0))
        shadow.putalpha(card.getchannel("A").point(lambda v: v // 3).filter(ImageFilter.GaussianBlur(6)))
        page_.alpha_composite(shadow, (x + 4, y + 6))
        page_.alpha_composite(card, (x, y))
        t_ = tp.resize((96, 36), Image.LANCZOS).rotate(rnd.uniform(-8, 8), expand=True, resample=Image.BICUBIC)
        page_.alpha_composite(t_, (x + card.width // 2 - t_.width // 2, y - 14))
    out = ROOT / "art-source/preview/album_art.png"
    page_.convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    a = sys.argv[1:]
    if a and a[0] == "kraft":
        for s in a[1:] or ["1", "2", "3"]:
            kraft(int(s))
    elif a and a[0] == "frame":
        frame()
    elif a and a[0] == "tape":
        tape()
    elif a and a[0] == "page":
        page(a[1])
    elif a and a[0] == "sheet":
        sheet()
    else:
        print(__doc__)
