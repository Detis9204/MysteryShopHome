"""시안 C(나무 틀 메뉴판 + 리본) 게임용 부품. docs/06-art.md ‘UI 레퍼런스: 화산의 딸’, docs/08-ui.md 4-1.

시안을 그린 함수(make_ui_concepts.textured 등)와 같은 재료로, 게임이 쓰는 2배 크기 부품을 뽑는다.
글자는 그림에 넣지 않는다(버튼 구조 docs/08-ui.md 5-1). 손그림·AI 그림으로 같은 이름을 덮어쓰면 게임이 그것을 쓴다.

사용법: python tools/make_ui_theme_c.py
결과: Assets/Art/UI/ ui_board.png, ui_board_dark.png, ui_scroll.png, ui_name_tab.png, ui_btn_pill_<상태>.png, ui_medal_<상태>.png, ui_obj_<이름>.png, ui_ribbon.png, ui_btn_go_<상태>.png,
      ui_note.png, ui_pin.png, ui_gauge_track.png / 확인 그림 art-source/preview/ui_theme_c_parts.png
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageOps

sys.path.insert(0, str(Path(__file__).parent))
import make_ui_concepts as C  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets" / "Art" / "UI"
PREVIEW = ROOT / "art-source" / "preview" / "ui_theme_c_parts.png"

# [조정값] 상태별 나무·종이 색(메달), 깃발 주황(진행 버튼). 9분할 여백은 Game.uss와 같게
MEDAL_STATES = {
    "normal": (C.WOOD, C.PAPER),
    "hover": ((0xBC, 0x8D, 0x66), (0xFF, 0xF8, 0xEA)),
    "pressed": ((0x92, 0x68, 0x46), (0xEC, 0xDF, 0xC8)),
    "disabled": ((0xA6, 0x9E, 0x96), (0xE6, 0xE0, 0xD6)),
}
FLAG_STATES = {
    "normal": (0xE0, 0xA0, 0x4A),
    "hover": (0xEA, 0xAE, 0x5A),
    "pressed": (0xC8, 0x88, 0x38),
    "disabled": (0xD9, 0xCD, 0xB9),
}
# [조정값] 알약(종이) 상태 색: (속지, 테두리). on = 고른 것(리본 빨강)
PILL_STATES = {
    "normal": ((0xF6, 0xEC, 0xDA), (0x7E, 0x58, 0x3C)),
    "hover": ((0xFF, 0xF8, 0xEA), (0x7E, 0x58, 0x3C)),
    "pressed": ((0xE8, 0xDA, 0xC0), (0x5A, 0x3E, 0x33)),
    "disabled": ((0xE2, 0xDC, 0xD2), (0xB8, 0xAD, 0xA0)),
    "on": ((0xC9, 0x68, 0x4C), (0x5A, 0x3E, 0x33)),
}
FELT = (0x4E, 0x3C, 0x31)   # 어두운 판 속지(짙은 밤색)
SCROLL = (0xF8, 0xEF, 0xDD)  # 대화 두루마리 종이
OBJECTS = ["talk", "status", "dex", "market", "archive", "save", "settings", "coin", "tea", "ledger", "blossom"]


def corner_set(img, inset, scale):
    orn = Image.open(C.UIDIR / "deco" / "orn_corner.png").convert("RGBA")
    orn = orn.resize((round(56 * scale), round(56 * scale)), Image.LANCZOS)
    w, h = img.size
    n = orn.width
    img.alpha_composite(orn, (inset, inset))
    img.alpha_composite(ImageOps.mirror(orn), (w - inset - n, inset))
    img.alpha_composite(ImageOps.flip(orn), (inset, h - inset - n))
    img.alpha_composite(ImageOps.flip(ImageOps.mirror(orn)), (w - inset - n, h - inset - n))
    return img


def board():
    """나무 틀 + 종이 속지 + 놋쇠 줄 + 모서리 장식. 9분할 여백 88(2배)."""
    s = 256
    img = C.textured(C.WOOD, (0, 0, s, s), "wood", radius=44, outline=C.INK_DARK, width=5)
    paper = C.textured(C.PAPER, (0, 0, s - 48, s - 48), "paper", radius=28, outline=C.BRASS, width=4)
    img.alpha_composite(paper, (24, 24))
    return corner_set(img, 24, 1.1)


def board_dark():
    """짙은 나무 틀 + 밤색 속지 + 놋쇠 줄. 스케줄 활동 판·시간대 이름·간판. 여백 88(2배)."""
    s = 256
    img = C.textured(C.WOOD_DARK, (0, 0, s, s), "wood", radius=44, outline=C.INK_DARK, width=5)
    felt = C.textured(FELT, (0, 0, s - 48, s - 48), "slate", radius=28, outline=C.BRASS, width=4)
    img.alpha_composite(felt, (24, 24))
    return corner_set(img, 24, 1.1)


def scroll():
    """대화창 = 크림 종이 두루마리: 오른쪽 끝이 말린 원통. 여백 좌 40 · 우 96 · 위아래 40(2배)."""
    w, h = 320, 256
    img = C.textured(SCROLL, (0, 0, w - 40, h), "paper", radius=22, outline=C.INK, width=4)
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.alpha_composite(img, (0, 0))
    roll = C.textured((0xEC, 0xDD, 0xC2), (0, 0, 64, h - 16), "paper", radius=30, outline=C.INK, width=4)
    d = ImageDraw.Draw(roll)
    d.line((22, 14, 22, h - 30), fill=(255, 250, 238), width=4)          # 원통 빛
    d.line((46, 14, 46, h - 30), fill=(0xD2, 0xC0, 0xA0), width=3)       # 원통 그늘
    canvas.alpha_composite(roll, (w - 72, 8))
    return canvas


def name_tab():
    """대화창 위에 걸치는 짙은 밤색 이름 탭. 여백 좌우 28 · 위아래 24(2배)."""
    w, h = 160, 64
    img = C.textured((0x5A, 0x3E, 0x33), (0, 0, w, h), "wood", radius=14, outline=(0x3A, 0x28, 0x20), width=4)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((7, 7, w - 8, h - 8), 9, outline=(*C.BRASS, 200), width=2)
    return img


def pill(fill, line):
    w, h = 224, 112
    img = C.textured(fill, (0, 0, w, h), "paper", radius=h // 2, outline=line, width=5)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((10, 10, w - 11, h - 11), (h - 20) // 2, outline=(*C.BRASS, 120), width=2)
    return img


def medal(wood, paper):
    """둥근 메달 바탕(나무 테 + 종이 안쪽 + 놋쇠 줄). 물건 그림은 아이콘 칸이 따로 얹는다."""
    s = 168
    img = C.textured(wood, (0, 0, s, s), "wood", radius=s // 2, outline=C.INK_DARK, width=5)
    inner = C.textured(paper, (0, 0, s - 36, s - 36), "paper", radius=(s - 36) // 2, outline=C.BRASS, width=5)
    img.alpha_composite(inner, (18, 18))
    return img


def ribbon():
    """리본 제목 바탕: 가운데 띠 + 양끝 제비꼬리. 좌우 여백 70(2배)만 늘리지 않는다."""
    w, h = 320, 92
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    body = (40, 6, w - 40, h - 14)
    dark = tuple(int(c * 0.8) for c in C.RIBBON)
    for s in (-1, 1):
        xi = w / 2 + s * (w / 2 - 46)
        xe = w / 2 + s * (w / 2 - 2)
        d.polygon([(xi, 18), (xe, 18), (xe - s * 22, 18 + (h - 24) / 2), (xe, h - 4), (xi, h - 4)], fill=dark, outline=C.INK_DARK)
    d.rectangle(body, fill=C.RIBBON, outline=C.INK_DARK, width=3)
    d.line((body[0] + 10, body[1] + 9, body[2] - 10, body[1] + 9), fill=(255, 235, 215), width=3)
    return img


def flag(color):
    """깃발 진행 버튼: 왼쪽 오목, 오른쪽 화살표. 좌 40·우 110 여백, 위아래는 늘림(2배)."""
    w, h = 320, 208
    tip = 92
    shape = [(0, 0), (w - tip, 0), (w - 2, h / 2), (w - tip, h - 1), (0, h - 1), (34, h / 2)]
    img = C.textured(color, (0, 0, w, h), "wood", outline=C.INK_DARK, width=5, shape=shape)
    d = ImageDraw.Draw(img)
    d.line([(30, 16), (w - tip - 6, 16)], fill=(255, 228, 175, 220), width=5)
    return img


def note():
    """한마디 종이 쪽지(줄 없이 — 9분할로 늘리면 줄 간격이 깨진다). 여백 40(2배)."""
    s = 200
    return C.textured(C.PAPER, (0, 0, s, s), "paper", radius=12, outline=C.INK, width=4)


def pin():
    img = Image.new("RGBA", (44, 44), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((2, 2, 42, 42), fill=C.RIBBON, outline=C.INK_DARK, width=3)
    d.ellipse((12, 9, 22, 19), fill=(255, 220, 200))
    return img


def gauge_track():
    w, h = 136, 68
    return C.textured((0xEF, 0xE3, 0xCC), (0, 0, w, h), "paper", radius=h // 2, outline=C.INK, width=5)


def obj(name):
    img = C.obj(name, 192)   # 2배 크기, 긴 변 192
    return img


def main():
    parts = {"ui_board": board(), "ui_ribbon": ribbon(), "ui_note": note(), "ui_pin": pin(), "ui_gauge_track": gauge_track(),
             "ui_board_dark": board_dark(), "ui_scroll": scroll(), "ui_name_tab": name_tab()}
    for state, (fill, line) in PILL_STATES.items():
        parts[f"ui_btn_pill_{state}"] = pill(fill, line)   # 알약 버튼·상태 알약(시안 C 전 화면, 예전 슬레이트를 바꿈)
    for state, (wood, paper) in MEDAL_STATES.items():
        parts[f"ui_medal_{state}"] = medal(wood, paper)
    for state, color in FLAG_STATES.items():
        parts[f"ui_btn_go_{state}"] = flag(color)
    for name in OBJECTS:
        parts[f"ui_obj_{name}"] = obj(name)
    for name, img in parts.items():
        img.save(OUT / f"{name}.png")
    # 확인 그림: 부품을 실제 크기(절반)로 늘어놓음
    sheet = Image.new("RGBA", (1400, 520), (0xEC, 0xE1, 0xCE, 255))
    x, y = 20, 20
    for name, img in parts.items():
        small = img.resize((max(1, img.width // 2), max(1, img.height // 2)), Image.LANCZOS)
        if x + small.width > 1380:
            x, y = 20, y + 140
        sheet.alpha_composite(small, (x, y))
        x += small.width + 16
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(PREVIEW)
    print(f"부품 {len(parts)}장 → {OUT.relative_to(ROOT)}, 확인 그림 {PREVIEW.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
