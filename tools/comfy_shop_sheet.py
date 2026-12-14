"""'해거름 상회' 외관 삼면도(정면 · 옆면 · 3/4) 디자인 시트(2026-12-10 사용자 요청: "매번 달라지는 걸 피하려고 가게 삼면도부터").

한 장 안에 세 방향을 같이 그려야 모양이 서로 맞는다(따로 그리면 매번 다른 가게가 된다). 구도 가이드(코드로 그린 세 방향 윤곽)를 Canny로 따른다.
  python tools/comfy_shop_sheet.py guide                → art-source/screens/_shop_sheet_guide.png
  python tools/comfy_shop_sheet.py draw [시드...]        → art-source/screens/shop_sheet_<시드>.png (1536×640)
  python tools/comfy_shop_sheet.py hires <시드>          → shop_sheet_<시드>_hi.png (2304×960)
  python tools/comfy_shop_sheet.py front <시드>          → art-source/export/shop/shop_front_<시드>.png (정면만 잘라 낸 것, 타이틀 그림의 바탕)

정한 모양(기본안, 확인 필요): 단층 나무 가게 + 뒤에 붙은 낮은 살림채. 검은 함석·기와 섞인 지붕, 처마 밑 둥근 종이 등 2개,
정면 위 빈 나무 간판 판(글자는 게임이 씀), 가운데 미닫이 유리문 4짝(아래 나무 판, 위 창살), 양옆 작은 창, 앞에 나무 툇마루 한 단,
오른쪽 옆벽에 큰 나무 창(가게 안 그림 bg_shop_day의 오른쪽 큰 창과 같은 자리), 오른쪽 뒤 단풍나무 한 그루.
"""
import sys
from pathlib import Path

_argv = sys.argv[:]
sys.argv = ["x", "noop"]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import comfy_screen_art as c  # noqa: E402
import comfy_title_art as ta  # noqa: E402
from comfy_guided import upload  # noqa: E402
from PIL import Image, ImageDraw, ImageFilter  # noqa: E402
sys.argv = _argv

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "art-source" / "export" / "shop"
W, H = 1536, 640
HW, HH = 2304, 960
CANNY = 0.6        # [조정값] 세 방향 윤곽을 따르는 세기
GUIDE_DN = 0.85    # [조정값]
HIRES_DN = 0.33    # [조정값]

ROOF, ROOF_EDGE, WALL, BEAM, GLASS, PLANK = (70, 70, 80), (110, 78, 56), (156, 110, 76), (110, 76, 50), (244, 226, 190), (200, 160, 112)
PLASTER = (226, 216, 204)
# 실제 크기(12-10 사용자: "건물이 너무 작아, 실제 아이 기준으로 더 커야"). 1m = S px. 딸(9세) 키 1.3m 기준으로 잰다
S = 56                 # [조정값] 1m당 픽셀(밑그림 1536×640)
BASE = 600             # 땅 높이(y)
M = dict(width=7.2, depth=4.5, house_depth=4.5, deck=0.3, deck_out=0.9, door_w=3.6, door_h=2.0, eave=3.2, ridge=5.0,
         house_eave=2.7, house_ridge=4.2, sign=(2.45, 2.9), win=(1.1, 2.1), win_w=1.2, side_win=(1.0, 2.4), side_win_w=2.2)  # [조정값] 미터

PROMPT = ("(architecture design sheet:1.3), (three views of the same building side by side:1.3), front view, side view, three-quarter view, "
          "(the same old one-story wooden japanese-korean style shop in every view:1.3), no humans, "
          "(wide low shopfront, wider than tall:1.3), dark grey tiled roof with wide eaves, two round white paper lanterns hanging under the front eaves, "
          "(plain smooth wooden plank above the front doors:1.2), (four wooden sliding doors in the middle of the front, lattice glass upper panes and wooden lower panels:1.2), "
          "cream plaster wall above, wooden plank wainscot below, lattice windows on both sides of the doors, low wooden step deck along the front, "
          "(ridge parallel to the front, triangular gable ends on the left and right sides:1.3), (large wooden window on the right side wall, no door on the shop side wall:1.2), "
          "a lower attached wooden living house at the back, small red maple tree behind on the right, "
          "warm brown wood, cream plaster, (plain white background:1.3), even soft daylight, clean lines, "
          "soft cel shading, brown outlines, muted warm palette, concept art, game asset reference")
NEG = (c.NEG.replace("people, character, 1girl, humans, ", "") + ", " + "(text:1.5), (letters:1.4), signboard text, kanji, sign, poster, "
       "people, person, girl, animal, cat, (different buildings:1.3), (two-story:1.2), modern building, stone building, castle, "
       "street, alley, sky, clouds, ground shadow, perspective distortion, (cluttered:1.2), night, dark, (tall narrow building:1.3), booth, kiosk")


def Y(m):
    return int(BASE - m * S)


def _front(d, cx, k=1.0, x_left=None):
    """정면. k는 3/4에서 가로를 줄이는 비율. 반환: 오른쪽 끝 x."""
    w = M["width"] * S * k
    x0 = x_left if x_left is not None else cx - w / 2
    x1 = x0 + w
    u = S * k
    d.polygon([(x0 - 0.6 * u, Y(3.1)), (x0 - 0.2 * u, Y(M["ridge"])), (x1 + 0.2 * u, Y(M["ridge"])), (x1 + 0.6 * u, Y(3.1))], fill=ROOF)
    d.rectangle([x0 - 0.6 * u, Y(3.1) - 2, x1 + 0.6 * u, Y(3.1) + 8], fill=ROOF_EDGE)
    d.rectangle([x0, Y(M["eave"]) + 8, x1, Y(M["deck"])], fill=PLASTER)
    d.rectangle([x0, Y(1.0), x1, Y(M["deck"])], fill=WALL)                      # 아래 나무 판
    for px in (x0, x1 - 0.25 * u):
        d.rectangle([px, Y(M["eave"]) + 8, px + 0.25 * u, Y(M["deck"])], fill=BEAM)   # 모서리 기둥
    dx0 = x0 + (w - M["door_w"] * u) / 2
    dx1 = dx0 + M["door_w"] * u
    d.rectangle([dx0 - 0.15 * u, Y(M["deck"] + M["door_h"]) - 0.15 * u, dx1 + 0.15 * u, Y(M["deck"])], fill=BEAM)
    dw = (dx1 - dx0) / 4
    for i in range(4):
        gx = dx0 + i * dw
        d.rectangle([gx + 2, Y(M["deck"] + M["door_h"]) + 2, gx + dw - 2, Y(M["deck"] + 0.8)], fill=GLASS)
        d.rectangle([gx + 2, Y(M["deck"] + 0.8), gx + dw - 2, Y(M["deck"]) - 1], fill=WALL)
        for q in (1, 2):
            d.line([(gx + dw * q / 3, Y(M["deck"] + M["door_h"])), (gx + dw * q / 3, Y(M["deck"] + 0.8))], fill=BEAM, width=2)
        d.line([(gx, Y(1.9)), (gx + dw, Y(1.9))], fill=BEAM, width=2)
    sy0, sy1 = M["sign"]
    d.rectangle([dx0 + 0.2 * u, Y(sy1), dx1 - 0.2 * u, Y(sy0)], fill=PLANK, outline=BEAM, width=3)
    for wx in (x0 + 0.45 * u, x1 - 0.45 * u - M["win_w"] * u):
        d.rectangle([wx, Y(M["win"][1]), wx + M["win_w"] * u, Y(M["win"][0])], fill=GLASS, outline=BEAM, width=4)
        d.line([(wx + M["win_w"] * u / 2, Y(M["win"][1])), (wx + M["win_w"] * u / 2, Y(M["win"][0]))], fill=BEAM, width=2)
    for lx in (dx0 - 0.7 * u, dx1 + 0.7 * u):
        d.line([(lx, Y(3.1)), (lx, Y(2.85))], fill=BEAM, width=2)
        d.ellipse([lx - 0.2 * u, Y(2.85), lx + 0.2 * u, Y(2.35)], fill=(250, 244, 230), outline=(170, 120, 80), width=2)
    d.rectangle([x0 - 0.3 * u, Y(M["deck"]), x1 + 0.3 * u, BASE], fill=(176, 130, 90))
    return x1


def guide():
    img = Image.new("RGB", (W, H), (255, 255, 255))
    d = ImageDraw.Draw(img)
    # ── 정면 ──
    _front(d, 265)
    # ── 옆면(오른쪽 벽): 왼쪽이 앞. 용마루가 정면과 나란하므로 세모 박공 + 뒤에 낮은 살림채 ──
    x0 = 585
    x1 = x0 + M["depth"] * S
    mid = (x0 + x1) / 2
    d.polygon([(x0 - 0.6 * S, Y(3.0)), (mid, Y(M["ridge"]) - 4), (x1 + 0.6 * S, Y(3.0))], fill=ROOF)
    d.polygon([(x0 + 4, Y(M["eave"])), (mid, Y(M["ridge"]) + 14), (x1 - 4, Y(M["eave"]))], fill=PLASTER)
    d.rectangle([x0, Y(M["eave"]), x1, Y(0.3)], fill=PLASTER)
    d.rectangle([x0, Y(1.0), x1, Y(0.3)], fill=WALL)
    d.rectangle([x0, Y(M["eave"]), x0 + 0.25 * S, BASE], fill=BEAM); d.rectangle([x1 - 0.25 * S, Y(M["eave"]), x1, BASE], fill=BEAM)
    sw = M["side_win_w"] * S
    d.rectangle([mid - sw / 2, Y(M["side_win"][1]), mid + sw / 2, Y(M["side_win"][0])], fill=GLASS, outline=BEAM, width=5)
    d.line([(mid, Y(M["side_win"][1])), (mid, Y(M["side_win"][0]))], fill=BEAM, width=3)
    d.rectangle([x0 - M["deck_out"] * S, Y(M["deck"]), x0, BASE], fill=(176, 130, 90))       # 앞 툇마루 옆모습
    d.rectangle([x0, Y(0.3), x1, BASE], fill=(150, 120, 96))
    hx1 = x1 + M["house_depth"] * S
    d.polygon([(x1, Y(M["house_ridge"])), (hx1 + 0.2 * S, Y(M["house_ridge"])), (hx1 + 0.5 * S, Y(M["house_eave"] - 0.1)), (x1, Y(M["house_eave"] - 0.1))], fill=ROOF)
    d.rectangle([x1, Y(M["house_eave"] - 0.1), hx1, BASE], fill=(214, 200, 182))
    d.rectangle([x1 + 0.6 * S, Y(2.0), x1 + 1.6 * S, Y(1.1)], fill=GLASS, outline=BEAM, width=4)
    d.rectangle([hx1 - 1.4 * S, Y(2.0), hx1 - 0.5 * S, BASE], fill=WALL, outline=BEAM, width=3)   # 살림채 출입문
    # ── 3/4(왼쪽 앞에서) ──
    fx1 = _front(d, 0, k=0.6, x_left=1175)
    sk = 22
    sd = M["depth"] * S * 0.4
    d.polygon([(fx1 + 0.4 * S * 0.6, Y(3.1)), (fx1 + 0.13 * S, Y(M["ridge"])), (fx1 + sd, Y(M["ridge"]) - sk), (fx1 + sd + 0.3 * S, Y(3.1) - sk)], fill=(176, 150, 120))
    d.line([(fx1 + 0.13 * S, Y(M["ridge"])), (fx1 + sd + 0.3 * S, Y(3.1) - sk)], fill=ROOF, width=9)
    d.polygon([(fx1, Y(M["eave"]) + 8), (fx1 + sd, Y(M["eave"]) + 8 - sk), (fx1 + sd, Y(0.3) - sk), (fx1, Y(0.3))], fill=(200, 186, 170))
    d.polygon([(fx1 + 0.25 * sd, Y(2.4) - sk * 0.25), (fx1 + 0.8 * sd, Y(2.4) - sk * 0.8), (fx1 + 0.8 * sd, Y(1.0) - sk * 0.8), (fx1 + 0.25 * sd, Y(1.0) - sk * 0.25)],
              fill=GLASS, outline=BEAM)
    d.polygon([(fx1, Y(M["deck"])), (fx1 + sd, Y(M["deck"]) - sk), (fx1 + sd, BASE - sk), (fx1, BASE)], fill=(150, 120, 96))
    d.ellipse([fx1 + sd - 70, Y(M["ridge"]) - 90, fx1 + sd + 10, Y(M["ridge"]) - 10], fill=(220, 130, 90))   # 뒤 단풍
    img = img.filter(ImageFilter.GaussianBlur(0.8))
    out = c.CAND / "_shop_sheet_guide.png"
    img.save(out)
    return out


def draw(seed):
    g = guide()
    wf = c.base_wf("shop_sheet", seed, PROMPT, W, H, NEG)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(g)}}
    wf["6"] = {"class_type": "Canny", "inputs": {"image": ["5", 0], "low_threshold": 0.2, "high_threshold": 0.5}}
    wf["7"] = {"class_type": "ControlNetLoader", "inputs": {"control_net_name": c.CONTROLNET}}
    wf["8"] = {"class_type": "SetUnionControlNetType", "inputs": {"control_net": ["7", 0], "type": "canny/lineart/anime_lineart/mlsd"}}
    wf["9"] = {"class_type": "ControlNetApplyAdvanced", "inputs": {
        "positive": ["3", 0], "negative": ["4", 0], "control_net": ["8", 0], "image": ["6", 0],
        "strength": CANNY, "start_percent": 0.0, "end_percent": 0.7, "vae": ["1", 2]}}
    wf["15"]["inputs"]["positive"], wf["15"]["inputs"]["negative"] = ["9", 0], ["9", 1]
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = GUIDE_DN
    out = c.CAND / f"shop_sheet_{seed}.png"
    Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


def hires(seed):
    src = Image.open(c.CAND / f"shop_sheet_{seed}.png").convert("RGB").resize((HW, HH), Image.LANCZOS)
    p = c.CAND / "_shop_hi_in.png"
    src.save(p)
    wf = c.base_wf("shop_sheet_hi", seed, PROMPT, HW, HH, NEG)
    wf["5"] = {"class_type": "LoadImage", "inputs": {"image": upload(p)}}
    wf["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["5", 0], "vae": ["1", 2]}}
    wf["15"]["inputs"]["latent_image"] = ["10", 0]
    wf["15"]["inputs"]["denoise"] = HIRES_DN
    out = c.CAND / f"shop_sheet_{seed}_hi.png"
    Image.open(ta.OUTPUT / c.run(wf, "17")).convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    a = _argv[1:]
    if not a:
        print(__doc__)
    elif a[0] == "guide":
        print(guide())
    elif a[0] == "draw":
        for sd in a[1:] or ["1", "2", "3"]:
            draw(int(sd))
    elif a[0] == "hires":
        hires(int(a[1]))
