"""글자·바탕 대비 계산기 (screen-check 4단계 '대비·색'을 눈대중 대신 계산으로).

사용법 (프로젝트 최상위에서):
  python -I .agents/skills/screen-check/contrast.py                      # Game.uss 색 변수의 정해진 짝을 모두 검사
  python -I .agents/skills/screen-check/contrast.py "#3B302A" "#F6EEDF"  # 두 색만 계산

기준: 08-ui.md, 본문 글자 4.5:1 이상, 큰 글자(30px 이상) 3:1 이상.
dataviz 스킬의 원칙 '색은 계산할 수 있으니 계산하라'를 옮겨 온 것. 파일을 고치지 않는다.
"""
import re
import sys
from pathlib import Path

USS = Path("Assets/UI/Game.uss")

# (글자 변수, 바탕 변수, 쓰이는 곳, 큰 글자만인가)
PAIRS = [
    ("ink", "paper", "기본 글자 / 종이 바탕", False),
    ("ink", "panel", "기본 글자 / 카드", False),
    ("ink", "soft", "기본 글자 / 버튼 바탕", False),
    ("ink", "track", "기본 글자 / 막대 바탕", False),
    ("ink", "accent-soft", "기본 글자 / 옅은 강조", False),
    ("ink-soft", "paper", "흐린 글자 / 종이 바탕", False),
    ("ink-soft", "panel", "흐린 글자 / 카드", False),
    ("ink-soft", "soft", "흐린 글자 / 버튼 바탕", False),
    ("off-ink", "off-bg", "고를 수 없는 글자 / 회색 버튼", False),
    ("good", "good-soft", "좋음 글자 / 옅은 초록", False),
    ("panel", "accent", "밝은 글자 / 진행 버튼(주황)", True),
]


# 그림 버튼: 바탕이 그림이라 그림 가운데 색을 따서 글자색과 비교한다(Pillow 필요).
# (글자색, 그림 파일, 쓰이는 곳, 큰 글자만인가)
IMAGE_PAIRS = [   # 2026-12-04 스타일 통일(08 5-0): 탭은 종이 알약 그림
    ("#5A3E33", "Assets/Art/UI/ui_btn_pill_normal.png", "탭 / 보통", False),
    ("#5A3E33", "Assets/Art/UI/ui_btn_pill_hover.png", "탭 / 마우스 올림", False),
    ("#3B302A", "Assets/Art/UI/ui_btn_pill_hover.png", "탭 / 고름(아래 빨강 띠)", False),
    ("#6B5D53", "Assets/Art/UI/ui_btn_pill_disabled.png", "탭 / 고를 수 없음", False),
]


def image_center(path):
    from PIL import Image
    im = Image.open(path).convert("RGB")
    w, h = im.size
    return "#%02X%02X%02X" % im.getpixel((w // 2, h // 2))


def hex_to_rgb(h):
    h = h.strip().lstrip("#")
    if len(h) == 3:
        h = "".join(c * 2 for c in h)
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def luminance(rgb):
    def ch(c):
        return c / 12.92 if c <= 0.03928 else ((c + 0.055) / 1.055) ** 2.4
    r, g, b = (ch(c) for c in rgb)
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def ratio(fg, bg):
    a, b = luminance(hex_to_rgb(fg)), luminance(hex_to_rgb(bg))
    hi, lo = max(a, b), min(a, b)
    return (hi + 0.05) / (lo + 0.05)


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) == 3:
        r = ratio(sys.argv[1], sys.argv[2])
        print(f"{sys.argv[1]} / {sys.argv[2]} = {r:.2f}:1  본문 {'통과' if r >= 4.5 else '부족'} · 큰 글자 {'통과' if r >= 3 else '부족'}")
        return 0
    if not USS.exists():
        print(f"[오류] {USS} 없음. 프로젝트 최상위에서 실행하세요.")
        return 2
    v = dict(re.findall(r"--([a-z-]+):\s*(#[0-9A-Fa-f]{3,6})", USS.read_text(encoding="utf-8")))
    bad = 0
    for fg, bg, where, large_only in PAIRS:
        if fg not in v or bg not in v:
            print(f"[건너뜀] --{fg} 또는 --{bg} 변수가 없음 ({where})")
            continue
        r = ratio(v[fg], v[bg])
        need = 3.0 if large_only else 4.5
        ok = r >= need
        bad += not ok
        print(f"[{'통과' if ok else '부족'}] {r:5.2f}:1 (기준 {need}) {where}  --{fg} {v[fg]} / --{bg} {v[bg]}")
    try:
        for fg, img, where, large_only in IMAGE_PAIRS:
            if not Path(img).exists():
                print(f"[건너뜀] {img} 없음 ({where})")
                continue
            bg = image_center(img)
            r = ratio(fg, bg)
            need = 3.0 if large_only else 4.5
            ok = r >= need
            bad += not ok
            print(f"[{'통과' if ok else '부족'}] {r:5.2f}:1 (기준 {need}) {where}  글자 {fg} / 그림 가운데 {bg}")
    except ImportError:
        print("[건너뜀] Pillow가 없어 그림 버튼은 보지 못함 (pip install pillow)")
    print(f"부족 {bad}건. 그림(나무 틀·종이 그림) 위 글자는 캡처에서 색을 따서 두 색 모드로 계산한다.")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
