"""손님 돕기 컷 다시 시도(2026-11-26, 사용자 '다시 시도해 줘'): 도윤·까망이.
- 도윤: 두 사람이 긴 나무판 양 끝을 함께 드는 자세 뼈대(comfy_duo_pose의 뼈대 그리기)로 그리고, 오른쪽은 '30대 남자'로 세게 다듬는다.
  ('함께 쌓기·사포질' 문구만으로는 도윤 대신 아이들이 그려졌다)
- 까망이: 딸 혼자 소포를 들고 오른쪽 아래를 내려다보며 걷는 장면을 그린 뒤, 발치 자리에만 두 꼬리 검은 고양이를 그려 넣는다.
  (두 존재를 한 문구로 그리면 딸이 고양이 귀 아이가 됐다)

사용법: python tools/comfy_duo_retry.py woodworker <시드> | kkamang <시드>
결과: art-source/screens/cut_help_<id>_retry<시드>.png
"""
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_duo_pose as d  # noqa: E402
import comfy_misc_art as m  # noqa: E402
import comfy_screen_art as c  # noqa: E402
from comfy_guided import CONTROLNET, OUTPUT, upload  # noqa: E402
sys.argv = _argv

GIRL_DESC = ("little girl, (short bob light brown hair:1.2), hair clip, grey eyes, pastel yellow cardigan, light blue long skirt, white socks, sneakers, "
             "(human girl, no animal ears:1.3)")
# [조정값] 까망이를 그려 넣을 자리(1344×768, 딸 오른쪽 발치)
CAT_BOX = (700, 500, 1000, 760)


def woodworker(seed):
    # 나무판 왼쪽 끝 ≈ (640, 520), 오른쪽 끝 ≈ (760, 500). 딸은 두 손을 판 왼쪽에, 도윤은 두 손을 판 오른쪽에
    girl = d.skeleton(560, d.FLOOR, d.GIRL_H, (615, 525), (650, 520), 0.5)
    man = d.skeleton(840, d.FLOOR, 600, (755, 500), (790, 498), -0.5)
    pose = c.CAND / "_pose_woodworker_plank.png"
    d.draw_pose([girl, man]).save(pose)
    wf = c.base_wf(f"retry_ww", seed, "(warm colors:1.2), (wide shot:1.3), (full body:1.3), (exactly two characters:1.3), "
                   "a little girl and (a tall adult man in his thirties:1.3) in a work apron (carrying a long wooden plank together:1.4), "
                   "one at each end, small woodworking workshop, wood shavings, tools on the wall, warm light, soft cel shading, brown outlines",
                   1344, 768, d.neg_base() + ", crowd, extra people")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(pose)}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "openpose"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["5", 0],
        "strength": d.POSE_STRENGTH, "start_percent": 0.0, "end_percent": d.POSE_END, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    raw = c.CAND / f"cut_help_woodworker_retry{seed}_raw.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(raw)
    out = c.CAND / f"cut_help_woodworker_retry{seed}.png"
    d.FIX_DENOISE = 0.68
    d.fix(raw, out, d.person_box(girl, 55), GIRL_DESC + ", carrying a wooden plank", d.GIRL_ONLY_NEG, seed + 1)
    d.fix(out, out, d.person_box(man, 55), "(tall adult man in his thirties:1.4), broad shoulders, short black hair, light stubble, grey shirt, "
          "white canvas work apron, carrying a long wooden plank", "1girl, female, child, boy, short, teenager", seed + 2)
    print(out)


def kkamang(seed):
    m.gen("cut", "cut_help_kkamang_solo", seed, f"1girl, solo, {GIRL_DESC}, (walking on the left side of a quiet evening alley:1.2), "
          "holding a small parcel tied with string, (looking down to her right with a smile:1.3), street lamp, wide shot, full body")
    src = c.CAND / f"cut_help_kkamang_solo_{seed}.png"
    out = c.CAND / f"cut_help_kkamang_retry{seed}.png"
    c.redraw_region(src, out, [CAT_BOX], "(small black cat:1.4), (two tails:1.4), nekomata, golden bell collar, round yellow eyes, "
                    "walking beside the girl, carrying a small letter in its mouth, four legs", seed + 1,
                    "human, humanoid, girl, person, anthro, standing on two legs")
    print(out)


if __name__ == "__main__":
    if _argv[1] in ("woodworker", "kkamang"):
        {"woodworker": woodworker, "kkamang": kkamang}[_argv[1]](int(_argv[2]))


# [조정값] 도윤을 그려 넣을 오른쪽 자리(1344×768)
MAN_BOX = (760, 40, 1250, 768)


def woodworker2(seed):
    """딸 혼자 작업대 왼쪽에서 사포질하는 장면 → 오른쪽 자리에 같은 작업대에서 일하는 도윤을 그려 넣는다(뼈대 방식은 둘이 서 있기만 했다)."""
    m.gen("cut", "cut_help_woodworker_solo", seed, f"1girl, solo, {GIRL_DESC}, (standing at the left end of a long wooden workbench:1.2), "
          "(sanding a wooden plank with sandpaper:1.3), small woodworking workshop, wood shavings, tools on the wall, warm light, wide shot, full body")
    src = c.CAND / f"cut_help_woodworker_solo_{seed}.png"
    out = c.CAND / f"cut_help_woodworker_retry{seed}.png"
    c.redraw_region(src, out, [MAN_BOX], "(tall adult man in his thirties:1.4), broad shoulders, short black hair, light stubble, grey shirt, "
                    "white canvas work apron, (standing at the same workbench sanding wood:1.3), smiling at the girl, full body", seed + 1,
                    "1girl, female, child, boy, teenager, short")
    print(out)


if __name__ == "__main__" and _argv[1] == "woodworker2":
    woodworker2(int(_argv[2]))


def woodworker3(seed, base_seed=93):
    """빈 자리에 사람을 그려 달라고 하면 배경만 다시 그렸다 → 도윤 모양의 색 덩어리(머리·셔츠·앞치마·바지)를 먼저 놓고 0.85만 다시 그린다."""
    from PIL import ImageDraw, ImageFilter
    src = Image.open(c.CAND / f"cut_help_woodworker_solo_{base_seed}.png").convert("RGB")
    d_ = ImageDraw.Draw(src)
    cx, top, floor = 1080, 150, 740   # [조정값] 도윤 덩어리 가운데 x, 머리 위, 바닥
    d_.ellipse((cx - 42, top, cx + 42, top + 95), fill=(235, 205, 180))                   # 얼굴
    d_.ellipse((cx - 48, top - 12, cx + 48, top + 45), fill=(40, 40, 45))                 # 머리카락
    d_.rounded_rectangle((cx - 95, top + 100, cx + 95, top + 330), 30, fill=(150, 150, 155))   # 회색 셔츠
    d_.rectangle((cx - 70, top + 140, cx + 70, top + 430), fill=(240, 236, 228))          # 흰 앞치마
    d_.rectangle((cx - 65, top + 430, cx - 8, floor), fill=(70, 65, 60))                  # 바지
    d_.rectangle((cx + 8, top + 430, cx + 65, floor), fill=(70, 65, 60))
    blk = c.CAND / f"_ww_block_{seed}.png"
    src.filter(ImageFilter.GaussianBlur(2)).save(blk)
    out = c.CAND / f"cut_help_woodworker_retry{seed}.png"
    img = Image.open(blk).convert("RGB")
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rectangle((cx - 170, top - 40, cx + 170, floor + 20), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(14))
    tin, tmk = c.CAND / "_ww_in.png", c.CAND / "_ww_mask.png"
    img.save(tin); mask.convert("RGB").save(tmk)
    wf = c.base_wf("ww3", seed, "(warm colors:1.2), (tall adult man in his thirties:1.4), short black hair, light stubble, grey shirt, white canvas work apron, "
                   "dark pants, (sanding a wooden plank at the workbench:1.3), smiling, woodworking workshop, soft cel shading, brown outlines",
                   img.width, img.height, d.neg_base() + ", 1girl, female, child, boy, teenager")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tin)}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmk)}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = 0.85
    gen = Image.open(OUTPUT / c.run(wf, "17")).convert("RGB")
    orig = Image.open(c.CAND / f"cut_help_woodworker_solo_{base_seed}.png").convert("RGB")
    orig.paste(gen, (0, 0), mask)
    orig.save(out)
    print(out)


if __name__ == "__main__" and _argv[1] == "woodworker3":
    woodworker3(int(_argv[2]))


def woodworker4(seed, base_seed=93, denoise=0.5):
    """색 덩어리로 그려 넣으면 단발 여자가 됐다 → 확정된 도윤 스탠딩(woodworker_base)을 작업대 오른쪽에 붙이고 그 자리만 0.5 다시 그려 손을 작업대에 올리게 한다."""
    from PIL import ImageDraw, ImageFilter
    bg = Image.open(c.CAND / f"cut_help_woodworker_solo_{base_seed}.png").convert("RGBA")
    stand = Image.open(Path(__file__).resolve().parent.parent / "art-source" / "export" / "guests" / "woodworker_base.png").convert("RGBA")
    box = stand.getchannel("A").point(lambda v: 255 if v > 40 else 0).getbbox()
    fig = stand.crop((box[0], box[1], box[2], 2300))
    h = 700   # [조정값] 도윤 키(px, 1344×768)
    fig = fig.resize((round(fig.width * h / fig.height), h), Image.LANCZOS)
    cx, floor = 1090, 735
    bg.alpha_composite(fig, (cx - fig.width // 2, floor - h))
    tin = c.CAND / "_ww4_in.png"
    bg.convert("RGB").save(tin)
    mask = Image.new("L", bg.size, 0)
    ImageDraw.Draw(mask).rectangle((cx - fig.width // 2 - 30, floor - h - 20, cx + fig.width // 2 + 30, floor + 20), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(16))
    tmk = c.CAND / "_ww4_mask.png"
    mask.convert("RGB").save(tmk)
    wf = c.base_wf("ww4", seed, "(warm colors:1.2), adult man in his thirties, short black hair, light stubble, grey shirt, white canvas work apron, "
                   "(both hands on the workbench sanding a wooden plank:1.3), smiling at the girl, woodworking workshop, soft cel shading, brown outlines",
                   bg.width, bg.height, d.neg_base() + ", 1girl, female, child, woman")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tin)}}
    wf["6"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmk)}}
    wf["7"] = {"class_type": "ImageToMask", "inputs": {"image": ["6", 0], "channel": "red"}}
    wf["8"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["9"] = {"class_type": "SetLatentNoiseMask", "inputs": {"samples": ["8", 0], "mask": ["7", 0]}}
    wf["15"]["inputs"]["latent_image"] = ["9", 0]
    wf["15"]["inputs"]["denoise"] = denoise
    gen = Image.open(OUTPUT / c.run(wf, "17")).convert("RGB")
    out_img = bg.convert("RGB")
    out_img.paste(gen, (0, 0), mask)
    out = c.CAND / f"cut_help_woodworker_retry{seed}.png"
    out_img.save(out)
    print(out)


if __name__ == "__main__" and _argv[1] == "woodworker4":
    woodworker4(int(_argv[2]), denoise=float(_argv[3]) if len(_argv) > 3 else 0.5)
