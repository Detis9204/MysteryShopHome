"""딸 표정 세트: 스탠딩의 얼굴(눈·눈썹·입·볼)만 다시 그린다. docs/06-art.md "표정 세트"·"표정 태그".

방법: 공통 캔버스(1200×2400) 스탠딩에서 얼굴 둘레를 잘라 3배로 키우고, 앞머리 아래 얼굴 타원만 가려 다시 그린 뒤 줄여 붙인다.
머리카락·몸·옷은 픽셀 그대로라, 같은 나이대의 다른 옷 그림에도 얼굴 조각(face 레이어)을 그대로 얹을 수 있다
(comfy_outfit.py가 머리를 픽셀 그대로 남기기 때문).

사용법: python tools/comfy_face.py <나이대> <바탕 스탠딩.png> <시드> [표정id ...]
결과: art-source/base/daughter_<나이대>_face_<표정>.png (1200×2400 투명, 얼굴 조각만)
      art-source/base/faces/<나이대>_<표정>_stand.png (바탕에 얹은 확인용 한 장)
      art-source/preview/daughter_<나이대>_faces_sheet.png (얼굴 확대 표)
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).parent))
from comfy_guided import CKPT, LORA, OUTPUT, upload  # noqa: E402
from comfy_screen_art import run  # noqa: E402  (워크플로, 출력 노드)

ROOT = Path(__file__).resolve().parent.parent
BASE = ROOT / "art-source" / "base"
PREVIEW = ROOT / "art-source" / "preview"

STYLE = ("yoneyama_mai, masterpiece, best quality, (pastel colors:1.3), (washed out:1.2), (colored lineart:1.2), "
         "pastel palette, soft colors, light colors, thin lineart, watercolor (medium), soft shading, portrait, face focus")
CHARACTER = {
    "child": "1girl, solo, child, young girl, short bob hair, light brown hair, hair clip, large eyes, grey eyes",
    "teen": "1girl, solo, teenage girl, (light ash brown hair:1.2), long hair, high ponytail, hair clip, large eyes, (light green eyes:1.1)",
    "young": "1girl, solo, young woman, (light ash brown hair:1.2), low ponytail, hair clip, (teal eyes:1.1)",
}
# 나이대별 눈 색 제외(기준 그림 눈 색과 다른 색만 뺀다)
EYE_NEG = {"child": "blue eyes, red eyes", "teen": "blue eyes, red eyes, grey eyes", "young": "red eyes, grey eyes, brown eyes"}
NEG = ("nsfw, nude, lowres, bad anatomy, text, watermark, black outline, thick lineart, vivid colors, saturated, "
       "multicolored hair, heterochromia, hands, fingers, extra eyes")
# 표정 태그(06-art.md 초안). worry의 'hand near mouth'는 얼굴 조각 밖이라 뺐다
EXPRESSIONS = {
    "normal": "closed mouth, neutral expression",
    "smile": "smile, closed eyes smile",
    "joy": "open mouth, big smile, happy eyes, laughing",   # sparkling eyes는 별 눈을 그렸다
    "surprise": "surprised, wide eyes, open mouth",
    "sad": "(sad:1.2), (teary eyes:1.3), tears, downcast eyes, frown",   # 1차(sad, teary eyes, frown)는 고민과 비슷했다
    "angry": "pout, puffed cheeks, annoyed",
    "shy": "blush, embarrassed, looking away",
    "worry": "worried, (furrowed brow:1.3), looking to the side, nervous, small sweat drop",
    "tired": "tired, (half-closed eyes:1.2), droopy eyes, small sweat drop",
}
# [조정값] 나이대별 얼굴 자리(1200×2400 캔버스). AREA = 잘라 키울 둘레, FACE = 다시 그릴 얼굴 타원(앞머리 끝 ~ 턱)
AREA = {"child": (430, 800, 770, 1140), "teen": (390, 600, 730, 940), "young": (418, 450, 758, 790)}
FACE = {"child": (512, 868, 688, 1014), "teen": (462, 670, 648, 820), "young": (488, 550, 688, 680)}   # 턱선(약 1025)과 볼 바깥 선은 남긴다. 1036까지 그리면 턱이 목과 끊겼다
ZOOM = 3
# [조정값] 다시 그리는 정도(낮으면 원래 얼굴과 닮고 표정 변화가 작다), 경계 흐림(px, 키운 그림 기준)
COLOR_MATCH = False
DENOISE = 0.78   # 0.62는 표정이 거의 안 바뀜(웃음에 눈을 뜸, 슬픔에 눈물 없음)
FEATHER = 14


def face_mask(age, size):
    ax0, ay0, _, _ = AREA[age]
    fx0, fy0, fx1, fy1 = FACE[age]
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).ellipse(((fx0 - ax0) * ZOOM, (fy0 - ay0) * ZOOM, (fx1 - ax0) * ZOOM, (fy1 - ay0) * ZOOM), fill=255)
    return m.filter(ImageFilter.GaussianBlur(FEATHER))


def redraw(age, stand, seed, expr):
    area = AREA[age]
    w, h = (area[2] - area[0]) * ZOOM, (area[3] - area[1]) * ZOOM
    w, h = w // 8 * 8, h // 8 * 8
    crop = stand.convert("RGB").crop(area).resize((w, h), Image.LANCZOS)
    mask = face_mask(age, (w, h))
    tmp = BASE / "faces"
    tmp.mkdir(parents=True, exist_ok=True)
    crop.save(tmp / "_face_in.png"); mask.convert("RGB").save(tmp / "_face_mask.png")
    wf = {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["1", 1], "lora_name": LORA,
                                                     "strength_model": 1.0, "strength_clip": 1.0}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{STYLE}, {CHARACTER[age]}, ({EXPRESSIONS[expr]}:1.3)"}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": f"{NEG}, {EYE_NEG[age]}"}},
        "5": {"class_type": "LoadImage", "inputs": {"image": upload(tmp / "_face_in.png")}},
        "6": {"class_type": "LoadImage", "inputs": {"image": upload(tmp / "_face_mask.png")}},
        "7": {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}},
        "8": {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}},
        "9": {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}},
        "15": {"class_type": "KSampler", "inputs": {
            "model": ["2", 0], "positive": ["3", 0], "negative": ["4", 0], "latent_image": ["9", 0],
            "seed": seed, "steps": 28, "cfg": 5.5, "sampler_name": "euler_ancestral", "scheduler": "normal", "denoise": DENOISE}},
        "16": {"class_type": "VAEDecode", "inputs": {"samples": ["15", 0], "vae": ["1", 2]}},
        "17": {"class_type": "SaveImage", "inputs": {"images": ["16", 0], "filename_prefix": f"face_{age}_{expr}"}},
    }
    gen = Image.open(OUTPUT / run(wf, "17")).convert("RGB")
    if COLOR_MATCH:   # 다시 그린 얼굴의 평균 색을 원래 얼굴에 맞춘다(물음표 얼굴이 하얗게 바랬다, 2026-11-20)
        from PIL import ImageStat
        m = mask.point(lambda v: 255 if v > 128 else 0)
        a, b = ImageStat.Stat(crop, m).mean, ImageStat.Stat(gen, m).mean
        gen = Image.merge("RGB", [ch.point(lambda v, k=a[i] / max(1, b[i]): min(255, int(v * k))) for i, ch in enumerate(gen.split())])
    small = gen.resize((area[2] - area[0], area[3] - area[1]), Image.LANCZOS).convert("RGBA")
    small.putalpha(mask.resize(small.size, Image.LANCZOS))
    layer = Image.new("RGBA", stand.size, (0, 0, 0, 0))
    layer.alpha_composite(small, area[:2])
    return layer


def main(age, stand_path, seed, exprs):
    stand = Image.open(stand_path).convert("RGBA")
    shots = {}
    for e in exprs:
        layer = redraw(age, stand, seed, e)
        layer.save(BASE / f"daughter_{age}_face_{e}.png")
        full = stand.copy()
        full.alpha_composite(layer)
        full.save(BASE / "faces" / f"{age}_{e}_stand.png")
        shots[e] = full.crop(AREA[age])
        print(BASE / f"daughter_{age}_face_{e}.png")
    cell = 300
    sheet = Image.new("RGB", (cell * len(shots), cell + 34), (240, 236, 228))
    d = ImageDraw.Draw(sheet)
    try:
        f = ImageFont.truetype("malgun.ttf", 20)
    except OSError:
        f = ImageFont.load_default()
    for i, (e, im) in enumerate(shots.items()):
        flat = Image.new("RGBA", im.size, (255, 255, 255, 255)); flat.alpha_composite(im.convert("RGBA"))   # 투명 바탕이 검게 보이지 않게
        sheet.paste(flat.convert("RGB").resize((cell, cell), Image.LANCZOS), (i * cell, 0))
        d.text((i * cell + cell / 2, cell + 16), e, font=f, fill=(90, 70, 60), anchor="mm")
    PREVIEW.mkdir(parents=True, exist_ok=True)
    out = PREVIEW / f"daughter_{age}_faces_sheet.png"
    sheet.save(out)
    print(out)


if __name__ == "__main__" and sys.argv[1] != "guest":
    a = sys.argv[1:]
    main(a[0], a[1], int(a[2]), a[3:] or list(EXPRESSIONS))


# ── 손님 표정(2026-11-20) ──
# 손님은 6종(06-art.md 표정 세트). 스탠딩은 art-source/export/guests/<id>_base.png(1200×2400), 결과도 그 폴더의 <id>_face_<표정>.png
GUEST_EXPR = ["normal", "smile", "joy", "surprise", "sad", "angry"]
GUEST_DIR = ROOT / "art-source" / "export" / "guests"
# [조정값] 손님별 얼굴 자리: (잘라 키울 둘레, 다시 그릴 얼굴 타원, 캐릭터 문구, 눈 색 제외)
# 강 선생·까망이는 표정이 귀깃·귀에서 크게 나서(05-characters.md) 타원에 귀깃·귀를 넣었다
GUESTS = {
    "collector": ((380, 280, 820, 720), (410, 322, 790, 612),
                  "(anthro:1.3), (furry:1.3), owl, eurasian eagle-owl head, feather ear tufts, large orange eyes, beak, round spectacles", "human face, human ears, lips"),
    "woodworker": ((450, 220, 790, 560), (530, 300, 715, 485), "1boy, adult man in his thirties, short black hair, light stubble", "1girl, female"),
    "sori": ((430, 820, 770, 1160), (505, 920, 695, 1060), "1girl, forest spirit, green hair with leaves, pink eyes", "blue eyes"),
    "question": ((405, 400, 745, 740), (480, 485, 670, 612), "1other, pale blue hair, blue eyes", "red eyes, glowing, washed out face"),   # ghost·soft glow를 넣으면 얼굴이 하얗게 날아갔다
    "yeoro": ((406, 440, 746, 780), (492, 540, 660, 676), "1girl, adult woman, kitsune, silver-white hair, golden eyes", "blue eyes, red eyes"),
    "kkamang": ((450, 1720, 760, 2030), (522, 1782, 690, 1932), "no humans, black cat, nekomata, round yellow eyes, cat ears", "human, humanoid"),
    "firstsnow": ((432, 560, 772, 900), (515, 670, 690, 790), "1other, hooded figure, pale blue hair, pink eyes, white hood", "red eyes"),
    # 기존 손님 3명(2026-11-20, 바탕은 게임에 들어간 <id>_stand.png)
    "halmeoni": ((497, 620, 837, 960), (585, 735, 750, 840), "1girl, old woman, grandmother, grey hair, round glasses, purple eyes", "young, red eyes"),
    "friend": ((430, 760, 770, 1100), (470, 850, 730, 1010),
               "(anthro:1.3), (furry:1.3), rabbit girl, (rabbit head:1.2), white fur, blue eyes, pink nose", "human face, human nose, lips, red eyes"),
    "dokkaebi": ((400, 360, 760, 720), (440, 440, 715, 610), "1boy, young man, dokkaebi, messy pale hair, small horns, blue eyes", "1girl, female, red eyes"),
}
# 손님별 표정 문구(없으면 위 EXPRESSIONS). 부엉이·고양이는 사람 표정 낱말 대신 귀깃·귀·눈 모양으로 적는다
ADULT_ANGRY = "angry, (frown:1.2), (furrowed brow:1.3), narrowed eyes, closed mouth"   # 'pout, puffed cheeks'는 어른에게 아이 같았다
GUEST_TAGS = {
    "woodworker": {"angry": ADULT_ANGRY, "normal": "calm, gentle neutral expression, closed mouth"},
    "yeoro": {"angry": ADULT_ANGRY},
    "halmeoni": {"angry": "annoyed, (frown:1.2), furrowed brow, closed mouth", "joy": "laughing, big smile, closed eyes"},
    "friend": {"normal": "calm rabbit, neutral, closed mouth", "smile": "happy rabbit, (closed eyes smiling:1.3), small smile",
               "joy": "very happy rabbit, (open mouth:1.2), sparkling eyes", "surprise": "(wide round eyes:1.3), small open mouth, startled rabbit",
               "sad": "(teary eyes:1.3), sad rabbit, downcast", "angry": "pouting rabbit, (puffed cheeks:1.2), annoyed eyes"},
    "question": {"joy": "(big open-mouth smile:1.3), happy, crescent eyes", "surprise": "surprised, (wide eyes:1.3), (small open mouth:1.2), raised eyebrows"},
    "collector": {
        "normal": "calm owl, neutral, ear tufts upright",
        "smile": "happy owl, (closed eyes:1.4), (eyes curved like upside-down U:1.3), gentle, ear tufts relaxed",
        "joy": "very happy owl, (wide open beak:1.4), (closed happy eyes:1.3), (ear tufts raised high:1.3), fluffed feathers",
        "surprise": "(wide round eyes:1.3), (ear tufts standing straight up:1.3), beak slightly open, startled owl",
        "sad": "(ear tufts drooping down:1.3), (half-lidded sad eyes:1.2), downcast owl",
        "angry": "(ear tufts pulled back flat:1.3), (narrowed eyes:1.3), stern frowning owl, furrowed brow feathers",
    },
    "kkamang": {
        "normal": "calm cat, neutral, ears upright",
        "smile": "happy cat, (eyes closed in content:1.2), :3 mouth, ears relaxed",
        "joy": "very happy cat, (open mouth:1.2), sparkling eyes, ears perked up",
        "surprise": "(wide round eyes:1.3), (dilated pupils:1.2), ears straight up, startled cat",
        "sad": "(ears drooping sideways:1.3), sad teary eyes, downcast cat",
        "angry": "(ears flattened back:1.3), (narrowed eyes:1.2), hissing, angry cat",
    },
}


# [조정값] 손님별 다시 그리는 정도. 부엉이는 0.78이면 여섯 표정이 거의 같았다(2026-11-20)
GUEST_DENOISE = {"collector": 0.92, "kkamang": 0.9, "friend": 0.86}


def guest_main(gid, seed, exprs=None):
    global AREA, FACE, CHARACTER, EYE_NEG, EXPRESSIONS, DENOISE
    global COLOR_MATCH
    DENOISE = GUEST_DENOISE.get(gid, DENOISE)
    COLOR_MATCH = gid in ("question", "dokkaebi")
    area, face, who, eye_neg = GUESTS[gid]
    AREA, FACE = {**AREA, gid: area}, {**FACE, gid: face}
    CHARACTER, EYE_NEG = {**CHARACTER, gid: who}, {**EYE_NEG, gid: eye_neg}
    base_tags = dict(EXPRESSIONS)
    EXPRESSIONS = {e: GUEST_TAGS.get(gid, {}).get(e, base_tags[e]) for e in GUEST_EXPR}
    stand = Image.open(GUEST_DIR / f"{gid}_base.png").convert("RGBA")
    flat = Image.new("RGBA", stand.size, (255, 255, 255, 255))   # 투명 바탕을 흰색으로 깔고 그린다(검은 바탕으로 읽히지 않게)
    flat.alpha_composite(stand)
    shots = {}
    for e in exprs or GUEST_EXPR:
        layer = redraw(gid, flat, seed, e)
        layer.save(GUEST_DIR / f"{gid}_face_{e}.png")
        full = stand.copy()
        full.alpha_composite(layer)
        (BASE / "faces").mkdir(parents=True, exist_ok=True)
        full.save(BASE / "faces" / f"{gid}_{e}_stand.png")
        print(GUEST_DIR / f"{gid}_face_{e}.png")
    guest_sheet(gid)


def guest_sheet(gid):
    area = GUESTS[gid][0]
    cell = 260
    sheet = Image.new("RGB", (cell * len(GUEST_EXPR), cell + 34), (240, 236, 228))
    d = ImageDraw.Draw(sheet)
    try:
        f = ImageFont.truetype("malgun.ttf", 20)
    except OSError:
        f = ImageFont.load_default()
    for i, e in enumerate(GUEST_EXPR):
        p = BASE / "faces" / f"{gid}_{e}_stand.png"
        if not p.exists():
            continue
        im = Image.open(p).convert("RGBA").crop(area)
        flat = Image.new("RGBA", im.size, (255, 255, 255, 255)); flat.alpha_composite(im)
        sheet.paste(flat.convert("RGB").resize((cell, cell), Image.LANCZOS), (i * cell, 0))
        d.text((i * cell + cell / 2, cell + 16), e, font=f, fill=(90, 70, 60), anchor="mm")
    out = PREVIEW / f"guest_{gid}_faces_sheet.png"
    sheet.save(out)
    print(out)


if __name__ == "__main__" and len(sys.argv) > 1 and sys.argv[1] == "guest":
    guest_main(sys.argv[2], int(sys.argv[3]), sys.argv[4:] or None)
