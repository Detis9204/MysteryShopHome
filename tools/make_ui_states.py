"""재료 기본 그림 4장에서 버튼 7종의 상태 그림을 만든다(docs/06-art.md "UI 스타일표", 기본안 37).

이미지 세션이 만든 art-source/ui/base_*.png(2배 크기, 슬레이트·종이·나무 간판)의 질감은 그대로 두고,
색만 지금 정해 둔 상태별 색(make_ui_buttons.py의 *_STATES)으로 바꾼다. 그래서 색 결정은 그대로, 질감만 더해진다.
- 색 바꾸기: 픽셀마다 (기본 그림 색 / 재료 바탕색) 비율을 새 색에 곱한다 → 결·테두리의 밝고 어두움이 남는다.
- 카드·일반 버튼 테두리: 모양 가장자리 고리에 상태별 테두리 색을 다시 칠한다(올림·고름 = 강조색).
- 대답 칸: 올림·누름일 때 왼쪽에 강조색 띠.

사용법:
  python tools/make_ui_states.py           상태 그림 → art-source/ui/states/ (2배 크기), 비교 그림 art-source/preview/ui_buttons_compare.png
  python tools/make_ui_states.py --apply   위 그림을 Assets/Art/UI/에 덮어쓴다(게임에 넣기. Game.uss는 9분할 여백 2배 + -unity-slice-scale: 0.5)
"""
import shutil
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).parent))
import make_ui_buttons as B  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
BASE_DIR = ROOT / "art-source" / "ui"
STATES_DIR = BASE_DIR / "states"
GAME_UI = ROOT / "Assets" / "Art" / "UI"
CODE_UI = BASE_DIR / "code"          # make_ui_buttons.py가 그린 코드 시안(1배), 비교 그림의 "지금" 줄
COMPARE = ROOT / "art-source" / "preview" / "ui_buttons_compare.png"

# 재료 바탕색(make_ui_materials.py BASE와 같음)
MATERIAL = {"slate": (0x3D, 0x44, 0x46), "paper": (0xF3, 0xE7, 0xD2), "wood": (0xE0, 0xA0, 0x4A)}


def flat(states):
    """상태 표를 {상태: (바탕색, 테두리색|None, 굵기, 왼쪽 띠)} 꼴로 맞춘다."""
    out = {}
    for state, spec in states.items():
        if isinstance(spec[0], tuple) and len(spec) == 3:        # 카드·일반 버튼: (바탕, 테두리, 굵기)
            out[state] = (spec[0], spec[1], spec[2], False)
        elif isinstance(spec[0], tuple):                          # 대답: (바탕, 띠 있음)
            out[state] = (spec[0], B.CHOICE_LINE[:3], 2, spec[1])
        else:                                                     # 단색
            out[state] = (spec, None, 0, False)
    return out


# 종류 → (재료, 기본 그림, 2배 크기, 1배 9분할 여백, 상태 표)  [조정값] 크기·여백은 Game.uss와 같게
KINDS = {
    "icon": ("slate", "slate_square", (192, 192), 28, flat(B.BG_STATES)),
    # "go"는 2026-11-14 시안 C의 깃발 버튼(make_ui_theme_c.py)이 맡는다 — 여기서 덮어쓰지 않음
    # "pill"은 2026-11-14 시안 C 전 화면 적용으로 make_ui_theme_c.py(크림 종이)가 맡는다 — 여기서 덮어쓰지 않음
    "choice": ("paper", "paper_square", (192, 192), 28, flat(B.CHOICE_STATES)),
    "tab": ("slate", "slate_pill", (160, 80), 19, flat(B.TAB_STATES)),
    "card": ("paper", "paper_square", (192, 192), 28, flat(B.CARD_STATES)),
    "card_dusk": ("paper", "paper_square", (192, 192), 28, flat(B.CARD_DUSK_STATES)),
    "slot": ("paper", "paper_square", (192, 192), 28, flat(B.SLOT_STATES)),
    "btn": ("paper", "paper_square", (192, 192), 20, flat(B.BTN_STATES)),
}
# 비교 그림에서 보여 줄 게임 속 크기(1배)
SAMPLE = {"icon": (108, 90), "go": (270, 84), "pill": (130, 54), "choice": (300, 78), "tab": (80, 40),
          "card": (100, 126), "card_dusk": (100, 126), "slot": (100, 126), "btn": (140, 52)}


def recolor(img, material, color):
    """질감의 밝고 어두움은 두고 색만 바꾼다."""
    # 밝기 비율만 쓴다(채널마다 비율을 쓰면 주황 나무를 베이지로 바꿀 때 파란 얼룩이 생겼다)
    base = MATERIAL[material]
    base_l = 0.299 * base[0] + 0.587 * base[1] + 0.114 * base[2]
    lum = img.convert("L")
    a = img.getchannel("A")
    chans = [lum.point(lambda v, d=dst: max(0, min(255, round(v * d / base_l)))) for dst in color]
    return Image.merge("RGBA", (*chans, a))


def ring(alpha, width):
    """모양 가장자리 고리(안쪽으로 width px)."""
    inner = alpha.filter(ImageFilter.MinFilter(width * 2 + 1))
    return ImageChops.subtract(alpha, inner)


def make_state(base, material, spec):
    fill, line, width, bar = spec
    img = recolor(base, material, fill)
    alpha = img.getchannel("A")
    if line is not None and width:
        paint = Image.new("RGBA", img.size, (*line, 255))
        paint.putalpha(ring(alpha, width * 2))            # 2배 그림이라 굵기도 2배
        img.alpha_composite(paint)
    if bar:
        strip = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(strip).rectangle((0, 0, 16, img.height), fill=B.CHOICE_BAR)
        strip.putalpha(ImageChops.multiply(strip.getchannel("A"), alpha))
        img.alpha_composite(strip)
    return img


def build():
    STATES_DIR.mkdir(parents=True, exist_ok=True)
    made = {}
    for kind, (material, base_name, size, _, states) in KINDS.items():
        base = Image.open(BASE_DIR / f"base_{base_name}.png").convert("RGBA")
        if base.size != size:
            base = base.resize(size, Image.LANCZOS)
        made[kind] = {}
        for state, spec in states.items():
            img = make_state(base, material, spec)
            img.save(STATES_DIR / f"ui_btn_{kind}_{state}.png")
            made[kind][state] = img
    return made


def at_game_size(img2x, w, h, border):
    """2배 그림을 게임처럼 9분할로 늘린 뒤 절반으로 줄인다."""
    return B.nine_slice(img2x, w * 2, h * 2, border * 2).resize((w, h), Image.LANCZOS)


def compare(made):
    """종류마다 위 줄 = 코드 시안(art-source/ui/code), 아래 줄 = 새 그림(재료 질감)."""
    try:
        font = ImageFont.truetype("malgun.ttf", 16)
    except OSError:
        font = ImageFont.load_default()
    pad, label_w = 12, 92
    rows = []
    for kind, states in made.items():
        w, h = SAMPLE[kind]
        rows.append((kind, w, h, list(states)))
    width = label_w + max(len(s) * (w + pad) for _, w, _, s in rows) + pad
    height = sum(2 * (h + pad) + 18 for _, _, h, _ in rows) + pad
    sheet = Image.new("RGBA", (width, height), (0xEA, 0xD9, 0xBF, 255))
    d = ImageDraw.Draw(sheet)
    y = pad
    for kind, w, h, states in rows:
        border = KINDS[kind][3]
        d.text((pad, y + h / 2), f"{kind}\n지금", font=font, fill=(0x6B, 0x5D, 0x53, 255), anchor="lm")
        d.text((pad, y + h + pad + h / 2), "새 그림", font=font, fill=(0x6B, 0x5D, 0x53, 255), anchor="lm")
        for i, state in enumerate(states):
            x = label_w + i * (w + pad)
            old_path = CODE_UI / f"ui_btn_{kind}_{state}.png"
            if old_path.exists():
                sheet.alpha_composite(B.nine_slice(Image.open(old_path).convert("RGBA"), w, h, border), (x, y))
            sheet.alpha_composite(at_game_size(made[kind][state], w, h, border), (x, y + h + pad))
            d.text((x + 4, y + 2 * (h + pad) - 4), state, font=font, fill=(0x8A, 0x7A, 0x6A, 255), anchor="ls")
        y += 2 * (h + pad) + 18
    COMPARE.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(COMPARE)


def apply():
    files = sorted(STATES_DIR.glob("ui_btn_*.png"))
    for f in files:
        shutil.copyfile(f, GAME_UI / f.name)
    print(f"게임에 넣음: {len(files)}장 → {GAME_UI.relative_to(ROOT)}")


def main(args):
    made = build()
    compare(made)
    print(f"상태 그림 {sum(map(len, made.values()))}장 → {STATES_DIR.relative_to(ROOT)}")
    print(f"비교 그림: {COMPARE.relative_to(ROOT)}")
    if "--apply" in args:
        apply()


if __name__ == "__main__":
    main(sys.argv[1:])
