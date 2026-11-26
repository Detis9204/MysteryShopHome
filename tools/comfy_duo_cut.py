"""두 사람이 나오는 실행 컷: 사람 없는 배경을 그리고, 확정된 딸·손님 스탠딩 그림을 왼쪽·오른쪽에 붙인 뒤 살짝만 다시 그려 어우러지게 한다.
- 두 사람을 한 문구로 그리면 손님 특징(토끼 귀·뿔·안경)이 딸에게도 붙었다(2026-11-24)
- 딸만 그린 뒤 오른쪽에 손님을 그려 넣으면 '빈 자리' 문구를 우주로 읽고 딸이 가운데에 크게 나왔다
딸 그림은 유년기 봄 평상복 스탠딩(옷 입은 그림)을 그대로 쓰고, 다시 그리는 정도는 낮게(DUO_DENOISE) 둔다.

사용법: python tools/comfy_duo_cut.py <id> <시드>   (id: serve, help_halmeoni, help_friend, help_dokkaebi)
결과: art-source/screens/cut_<id>_bg<시드>.png(배경), cut_<id>_duo<시드>.png(1344×768). 이후 comfy_misc_art.py pastel·finish cut
"""
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
_argv = sys.argv[:]
sys.argv = ["x", "noop"]
import comfy_misc_art as m  # noqa: E402
import comfy_screen_art as c  # noqa: E402
from comfy_guided import OUTPUT, upload  # noqa: E402
sys.argv = _argv

ROOT = Path(__file__).resolve().parent.parent
DAUGHTER = ROOT / "Assets" / "Art" / "Characters" / "daughter" / "daughter_child_stand_casual_spring.png"
GUESTS = ROOT / "art-source" / "export" / "guests"
# [조정값] 붙일 자리: 바닥선 높이(1344×768), 딸·손님의 가운데 x, 키 배율(공통 캔버스 1200×2400 → 이 높이 px), 다시 그리는 정도
FLOOR_Y = 740
GIRL_X, GUEST_X = 470, 880
# 장면별로 더 가까이(여로: 자세 뼈대 방식에선 여우 무리가 나와 붙이는 방식으로, 2026-11-26)
CLOSE_X = {"help_yeoro": (560, 760), "help_kkamang": (600, 760)}
CANVAS_TO_PX = 0.30
DUO_DENOISE = float(__import__("os").environ.get("DUO_DN", "0.42"))   # 할머니와 함께면 0.42에서 딸 머리가 하얗게 바뀌어 0.32
SCENES = {   # id: (배경 문구, 손님 id, 어울리게 할 때 문구)
    "serve": ("interior of a cozy curio shop, wooden counter, shelves of antiques, warm afternoon light", "halmeoni",
              "a little girl and an old grandmother customer in a cozy curio shop, smiling at each other"),
    "help_halmeoni": ("small town street with shops, flower pots, warm afternoon", "halmeoni",
                      "a little girl and an old grandmother walking together on a small town street"),
    "help_friend": ("school yard with trees and a fence, sunny afternoon", "friend",
                    "a little girl and her friend, a white rabbit girl, in a school yard, cheerful"),
    "help_yeoro": ("cozy shop corner at evening, small tea table with two cups, warm lamp light", "yeoro",
                   "a little girl chatting with a calm fox woman with nine white tails, friendly conversation, smiling at each other"),
    "help_kkamang": ("quiet evening alley with a street lamp and potted plants, warm dusk light", "kkamang",
                     "a little girl smiling at a black cat with two tails and a bell collar sitting beside her, evening errand"),
    "help_dokkaebi": ("night market street with paper lanterns and stalls, dusk", "dokkaebi",
                      "a little girl and a young dokkaebi man with small horns at a lantern-lit night market, blue will-o'-the-wisps"),
}


def paste(canvas, stand, cx):
    a = stand.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    box = a.getbbox()
    fig = stand.crop((box[0], box[1], box[2], 2300))   # 바닥선(2300)까지
    s = CANVAS_TO_PX
    fig = fig.resize((round(fig.width * s), round(fig.height * s)), Image.LANCZOS)
    canvas.alpha_composite(fig, (round(cx - fig.width / 2), FLOOR_Y - fig.height))


def make(sid, seed):
    bg_prompt, gid, harmony = SCENES[sid]
    m.gen("cut", f"cut_{sid}_bg", seed, f"no humans, scenery, {bg_prompt}")
    bg = Image.open(c.CAND / f"cut_{sid}_bg_{seed}.png").convert("RGBA")
    gxp, hxp = CLOSE_X.get(sid, (GIRL_X, GUEST_X))
    paste(bg, Image.open(GUESTS / f"{gid}_base.png").convert("RGBA"), hxp)   # 손님(꼬리 등)을 먼저, 딸을 앞에
    paste(bg, Image.open(DAUGHTER).convert("RGBA"), gxp)
    tmp = c.CAND / f"_duo_{sid}.png"
    bg.convert("RGB").save(tmp)
    wf = c.base_wf(f"duo_{sid}", seed, f"(warm colors:1.2), (little girl with light brown bob hair:1.2), {harmony}, {bg_prompt}, soft cel shading, brown outlines, visual novel event cg",
                   1344, 768, c.NEG.replace("people, character, 1girl, humans, ", "").replace("(yellow tint:1.3), sepia, ", "")
                   + ", " + m.SAFE_NEG + ", (blue tint:1.3)")
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(tmp)}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = DUO_DENOISE
    out = c.CAND / f"cut_{sid}_duo{seed}.png"
    Image.open(OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    make(sys.argv[1], int(sys.argv[2]))
