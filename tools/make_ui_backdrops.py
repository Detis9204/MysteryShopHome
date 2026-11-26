"""화면 바탕 그림(docs/08-ui.md 5-1-2): 흐린 가게 안(계절별) · 비네트 · 타이틀 바탕.

창(판)이 장면 위에 뜨도록, 메인과 같은 가게 배경(bg_shop_day)과 그 계절 창밖(win_<계절>_day)을 합쳐 흐리게 한다.
흐린 그림이라 절반 크기(960×540)로 만들고 게임이 화면 전체로 늘린다.

사용법: python tools/make_ui_backdrops.py
결과: Assets/Art/Screens/bg_shop_blur_<계절>.png, Assets/Art/UI/ui_vignette.png, ui_bg_title.png
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).parent))
from compose_main_preview import WINDOW_ART, fit  # noqa: E402  (메인과 같은 창밖 자리)

ROOT = Path(__file__).resolve().parent.parent
SCREENS = ROOT / "Assets" / "Art" / "Screens"
UI = ROOT / "Assets" / "Art" / "UI"
W, H = 1920, 1080
# [조정값] 흐림 반지름(1920 기준 px), 따뜻한 덮개 색·세기
BLUR = 14
WARM, WARM_ALPHA = (0xF3, 0xE6, 0xD0), 0.18


def shop(season):
    canvas = Image.new("RGBA", (W, H), (0xEA, 0xD9, 0xBF, 255))
    seasons = json.loads((ROOT / "data" / "prototype" / "seasons.json").read_text(encoding="utf-8"))
    sdef = next(s for s in seasons if s["id"] == season)
    win = SCREENS / f"{sdef['window']['day']}.png"
    if win.exists():
        img, pos = fit(Image.open(win).convert("RGBA"), WINDOW_ART)
        canvas.alpha_composite(img, pos)
    bg = SCREENS / "bg_shop_day.png"
    if bg.exists():
        canvas.alpha_composite(Image.open(bg).convert("RGBA").resize((W, H), Image.LANCZOS))
    out = canvas.filter(ImageFilter.GaussianBlur(BLUR))
    warm = Image.new("RGBA", (W, H), (*WARM, int(255 * WARM_ALPHA)))
    out.alpha_composite(warm)
    return out.resize((W // 2, H // 2), Image.LANCZOS).convert("RGB")


def radial(inner, outer, inner_alpha, outer_alpha, power=1.6):
    """가운데 inner → 가장자리 outer 로 바뀌는 타원 그러데이션(960×540)."""
    w, h = W // 2, H // 2
    img = Image.new("RGBA", (w, h))
    px = img.load()
    for y in range(h):
        for x in range(w):
            dx, dy = (x - w / 2) / (w / 2), (y - h / 2) / (h / 2)
            t = min(1.0, (dx * dx + dy * dy) ** 0.5 / 1.25) ** power
            px[x, y] = tuple(int(inner[i] + (outer[i] - inner[i]) * t) for i in range(3)) + (int(inner_alpha + (outer_alpha - inner_alpha) * t),)
    return img


def main():
    seasons = ["spring", "summer", "autumn", "winter"]
    for s in seasons:
        shop(s).save(SCREENS / f"bg_shop_blur_{s}.png")
    radial((40, 26, 18), (40, 26, 18), 0, 150).save(UI / "ui_vignette.png")              # [조정값] 가장자리 어둡게 150/255
    radial((0x6A, 0x3A, 0x2A), (0x1E, 0x10, 0x0B), 255, 255, 1.3).convert("RGB").save(UI / "ui_bg_title.png")
    print(f"흐린 가게 {len(seasons)}장 → {SCREENS.relative_to(ROOT)}, 비네트·타이틀 바탕 → {UI.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
