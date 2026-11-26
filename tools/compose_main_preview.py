"""메인 화면 원화 미리보기(docs/06-art.md "첫 원화 시험").

게임의 메인 화면(Assets/Scripts/Presentation/UI/MainView.cs)과 같은 위치·같은 순서로 그림을 겹쳐 1920 x 1080 한 장을 만든다.
Unity를 열지 않고 원화를 바꿔 끼워 보며, 시안(docs/ui-mockups/16_봄_1년차_유년기.png)과 나란히 비교한다.

겹치는 순서(아래부터): 창밖 → 가게 안 배경 → 진열 소품 → 딸 → 계절 색 보정 → (선택) UI가 덮는 자리
그림을 찾는 곳: Assets/Art/Screens/, Assets/Art/Characters/daughter/. 없는 그림은 게임처럼 대신한다
(배경이 없으면 색 상자, 딸은 계절 평상복 → 동복·하복 → 기본 스탠딩 순서).

사용법: python tools/compose_main_preview.py                 (봄, 유년기, 손님 선물 1개 놓은 모습)
        python tools/compose_main_preview.py summer          (계절 바꾸기)
        python tools/compose_main_preview.py spring --no-ui  (UI 자리 표시 없이)
        python tools/compose_main_preview.py all             (네 계절 모두, 비교 그림 2×2 한 장 더)
결과: art-source/preview/main_<계절>_child.png, main_<계절>_child_compare.png(위 = 합성, 아래 = 그 계절 시안),
      all이면 main_seasons_child.png(네 계절 합성을 2×2로)
"""
import json
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
SCREENS = ROOT / "Assets" / "Art" / "Screens"
DAUGHTER = ROOT / "Assets" / "Art" / "Characters" / "daughter"
DATA = ROOT / "data" / "prototype"
OUT = ROOT / "art-source" / "preview"
MOCKUPS = {   # 계절별 메인 시안(가을·겨울 시안은 사춘기·청년기라 딸 크기는 다르고, 색감·창밖·소품 비교용)
    "spring": "16_봄_1년차_유년기.png",
    "summer": "17_여름_3년차_유년기.png",
    "autumn": "18_가을_6년차_사춘기.png",
    "winter": "19_겨울_9년차_청년기.png",
}
W, H = 1920, 1080

# 화면 배치(MainView.cs의 Place 값과 같다). 바꾸면 두 곳을 함께 고친다.
WINDOW_ART = (1260, 70, 600, 460)       # 창밖 그림 상자(비율 유지로 채움)
WINDOW_FRAME = (1310, 110, 500, 380)    # 배경이 없을 때 그리는 창틀
SIGN = (1363, 505, 394, 72)
PILLAR = (556, 60, 64, 780)
SHELVES_Y = (255, 420, 585)
PROP_SIZE = (120, 110)
PROP_START_X, PROP_STEP = 95, 140
MARK_BASE_Y, MARK_STEP = 705, 39        # 키 재기: 시작 나이의 줄 높이, 한 살마다 위로
UI_COVER = [                            # UI가 덮는 자리(docs/06-art.md, MainView의 상태 알약·아이콘 줄·큰 버튼)
    ("위쪽 상태", (0, 0, 1920, 84)),
    ("아이콘 줄", (30, 960, 840, 90)),
    ("스케줄 짜기", (1605, 942, 285, 108)),
]
BUBBLE_OFFSET = (120, 330, 250, 110)    # 딸 가운데에서 오른쪽으로, 위에서부터, 폭(MainBubbleWidth), 두세 줄 높이


def load(name):
    return json.loads((DATA / f"{name}.json").read_text(encoding="utf-8"))


def find(folder, name):
    path = folder / f"{name}.png"
    return Image.open(path).convert("RGBA") if path.exists() else None


def font(size):
    for name in ("malgun.ttf", "malgunbd.ttf", "AppleSDGothicNeo.ttc", "NotoSansCJK-Regular.ttc"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def fit(img, box):
    """비율을 지켜 상자 안에 넣고 가운데 정렬한 (그림, 위치)."""
    x, y, w, h = box
    scale = min(w / img.width, h / img.height)
    size = (max(1, round(img.width * scale)), max(1, round(img.height * scale)))
    small = img.resize(size, Image.LANCZOS)
    return small, (round(x + (w - size[0]) / 2), round(y + (h - size[1]) / 2))


UI = ROOT / "Assets" / "Art" / "UI"
ICON_ROW = [("이야기", "talk"), ("상태", "status"), ("도감", "dex"), ("시장", "market"), ("기록실", "archive"), ("저장", "save"), ("설정", "settings")]


def slice_any(bg, w, h, border):
    """게임처럼 9분할로 늘린다. 버튼 그림이 2배 크기면(-unity-slice-scale 0.5) 2배로 늘린 뒤 절반으로."""
    from make_ui_buttons import nine_slice
    if bg.width >= 160:
        return nine_slice(bg, w * 2, h * 2, border * 2).resize((w, h), Image.LANCZOS)
    return nine_slice(bg, w, h, border)


def icon_row(layer, x, y):
    """메인 아래 아이콘 줄(1번 아이콘 버튼, docs/08-ui.md 5-1)을 게임처럼 그린다. 바탕 그림이 없으면 False."""
    bg = find(UI, "ui_btn_icon_normal")
    if bg is None:
        return False
    from make_ui_buttons import nine_slice   # 게임과 같은 9분할
    d = ImageDraw.Draw(layer)
    for i, (label, name) in enumerate(ICON_ROW):
        bx = x + i * 120
        layer.alpha_composite(slice_any(bg, 108, 90, 28), (bx, y))
        icon = find(UI, f"ui_icon_{name}")
        if icon:
            layer.alpha_composite(icon.resize((44, 44), Image.LANCZOS), (bx + 32, y + 10))
        d.text((bx + 54, y + 68), label, font=font(20), fill=(255, 250, 241, 255), anchor="mm")
    return True


def go_button(layer, label, x, y, w, h):
    """2번 큰 진행 버튼(docs/08-ui.md 5-1)을 게임처럼 그린다. 바탕 그림이 없으면 False."""
    bg = find(UI, "ui_btn_go_normal")
    if bg is None:
        return False
    from make_ui_buttons import nine_slice
    layer.alpha_composite(slice_any(bg, w, h, 28), (x, y))
    try:
        bold = ImageFont.truetype("malgunbd.ttf", 32)
    except OSError:
        bold = font(32)
    ImageDraw.Draw(layer).text((x + w / 2, y + h / 2), label, font=bold, fill=(0x3B, 0x30, 0x2A, 255), anchor="mm")
    return True


def compose(season, show_ui=True, gifts=("halmeoni",)):
    balance, decor_table, seasons, guests = load("balance"), load("decor"), load("seasons"), load("guests")
    season_def = next(s for s in seasons if s["id"] == season)
    canvas = Image.new("RGBA", (W, H), (0xEA, 0xD9, 0xBF, 255))
    draw = ImageDraw.Draw(canvas)
    notes = []

    # 1) 창밖 → 2) 가게 안 배경(창 유리는 투명)
    window = find(SCREENS, season_def["window"]["day"])
    background = find(SCREENS, "bg_shop_day")
    if window:
        img, pos = fit(window, WINDOW_ART)
        canvas.alpha_composite(img, pos)
    else:
        notes.append(f"창밖 없음: {season_def['window']['day']}.png")
    if background:
        canvas.alpha_composite(background.resize((W, H), Image.LANCZOS))
    else:
        notes.append("배경 없음: bg_shop_day.png (색 상자로 대신)")
        draw.rectangle((0, 645, W, 840), fill=(0xD9, 0xC2, 0xA0, 255))
        draw.rectangle((0, 840, W, H), fill=(0xC9, 0xAE, 0x86, 255))
        x, y, w, h = WINDOW_FRAME
        draw.rectangle((x, y, x + w, y + h), outline=(0x8A, 0x6A, 0x3E, 255), width=16,
                       fill=None if window else (0xCF, 0xE2, 0xEE, 255))
        for sy in SHELVES_Y:
            draw.rectangle((75, sy, 510, sy + 18), fill=(0x9C, 0x76, 0x51, 255))
        x, y, w, h = PILLAR
        draw.rectangle((x, y, x + w, y + h), fill=(0x9C, 0x76, 0x51, 255))
        draw.rectangle((1155, 690, 1875, 870), fill=(0xA2, 0x7B, 0x52, 255), outline=(0x6E, 0x52, 0x36, 255), width=3)

    # 간판 글자·평판 별·키 재기 표시는 게임이 코드로 그린다
    x, y, w, h = SIGN
    draw.rounded_rectangle((x, y, x + w, y + h), 10, fill=(0x5A, 0x46, 0x37, 255))
    draw.text((x + w / 2, y + h / 2), "해거름 상회   ☆☆☆☆☆", font=font(30), fill=(0xF6, 0xEE, 0xDF, 255), anchor="mm")
    start_age = balance["prototype"]["startAge"]
    draw.rectangle((PILLAR[0], MARK_BASE_Y, PILLAR[0] + 44, MARK_BASE_Y + 4), fill=(0x6E, 0x52, 0x36, 255))
    draw.text((628, MARK_BASE_Y - 12), f"{start_age}세", font=font(17), fill=(0x6B, 0x5D, 0x53, 255))

    # 3) 진열 소품: 위칸 = 이 계절 상품, 가운데칸 = 손님 선물
    def props(rows, shelf_y):
        px = PROP_START_X
        for row in rows:
            img = find(SCREENS, row["image"])
            if img:
                small, pos = fit(img, (px, shelf_y - PROP_SIZE[1], *PROP_SIZE))
                canvas.alpha_composite(small, pos)
            else:
                notes.append(f"소품 없음: {row['image']}.png")
                draw.rounded_rectangle((px, shelf_y - 100, px + 130, shelf_y - 4), 10, outline=(0xB9, 0xA2, 0x7F, 255), width=2)
                draw.text((px + 65, shelf_y - 52), row["image"].replace("prop_", ""), font=font(13), fill=(0x6B, 0x5D, 0x53, 255), anchor="mm")
            px += PROP_STEP

    props([d for d in decor_table if d["kind"] == "season" and d["condition"] == f"season:{season}"], SHELVES_Y[0])
    gift_ids = [g["gift"] for g in guests if g["id"] in gifts and g["gift"]]
    props([d for d in decor_table if d["id"] in gift_ids], SHELVES_Y[1])

    # 4) 딸: 공통 캔버스를 배율만큼 키우고 바닥선을 floorY에 맞춘다(아래로 나간 다리는 잘림)
    place = balance["standing"]["daughter"]["child"]
    variant = balance["wardrobe"]["seasonVariant"].get(season)
    names = [f"daughter_child_stand_casual_{season}", f"daughter_child_stand_casual_{variant}", "daughter_child_stand_casual"]
    daughter = next((img for img in (find(DAUGHTER, n) for n in names) if img), None)
    used = next((n for n in names if (DAUGHTER / f"{n}.png").exists()), None)
    if used != names[0]:
        notes.append(f"딸 {names[0]}.png 없음 → {used or '상자'}로 대신")
    scale, canvas_floor = place["scale"], balance["standing"]["canvasFloor"]
    if daughter:
        size = (round(daughter.width * scale), round(daughter.height * scale))
        big = daughter.resize(size, Image.LANCZOS)
        canvas.alpha_composite(big, (round(place["centerX"] - size[0] / 2), round(place["floorY"] - canvas_floor * scale)), )

    # 5) 계절 색 보정(계절표 tint)
    tint = season_def["tint"]
    color = tuple(int(tint["color"][i:i + 2], 16) for i in (1, 3, 5))
    canvas.alpha_composite(Image.new("RGBA", (W, H), (*color, round(255 * tint["opacity"]))))

    # 6) UI가 덮는 자리(반투명 상자와 말풍선)
    if show_ui:
        layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        ui = ImageDraw.Draw(layer)
        for label, (x, y, w, h) in UI_COVER:
            if label == "아이콘 줄" and icon_row(layer, x, y):
                continue   # 버튼 그림이 있으면 게임과 같은 버튼으로
            if label == "스케줄 짜기" and go_button(layer, f"{SEASON_NAMES[season]} 스케줄 짜기", x, y, w, h):
                continue
            ui.rounded_rectangle((x, y, x + w, y + h), 18, fill=(61, 68, 70, 150), outline=(255, 250, 241, 200), width=2)
            ui.text((x + w / 2, y + h / 2), label, font=font(22), fill=(255, 250, 241, 255), anchor="mm")
        bx, by, bw, bh = BUBBLE_OFFSET
        bx += place["centerX"]
        ui.rounded_rectangle((bx, by, bx + bw, by + bh), 20, fill=(255, 250, 241, 220), outline=(0xE6, 0xD8, 0xC3, 255), width=2)
        ui.multiline_text((bx + 20, by + 18), "엄마, 오늘은\n가게 정리\n도와줄까?", font=font(22), fill=(0x3B, 0x30, 0x2A, 255), spacing=6)
        canvas.alpha_composite(layer)
    return canvas, notes


SEASONS = ("spring", "summer", "autumn", "winter")
SEASON_NAMES = {"spring": "봄", "summer": "여름", "autumn": "가을", "winter": "겨울"}


def main(args):
    season = next((a for a in args if not a.startswith("--")), "spring")
    show_ui = "--no-ui" not in args
    if season == "all":
        sheet = Image.new("RGB", (W, H), "white")
        for i, s in enumerate(SEASONS):
            main([s] + [a for a in args if a.startswith("--")])
            part = Image.open(OUT / f"main_{s}_child.png").resize((W // 2, H // 2), Image.LANCZOS)
            sheet.paste(part, ((i % 2) * W // 2, (i // 2) * H // 2))
        sheet.save(OUT / "main_seasons_child.png")
        print(f"네 계절: {(OUT / 'main_seasons_child.png').relative_to(ROOT)}")
        return
    image, notes = compose(season, show_ui)
    OUT.mkdir(parents=True, exist_ok=True)
    out = OUT / f"main_{season}_child.png"
    image.convert("RGB").save(out)
    print(f"저장: {out.relative_to(ROOT)}")
    mockup = ROOT / "docs" / "ui-mockups" / MOCKUPS.get(season, "")
    if season in MOCKUPS and mockup.exists():
        mock = Image.open(mockup).convert("RGB").resize((W, H), Image.LANCZOS)
        both = Image.new("RGB", (W, H * 2), "white")
        both.paste(image.convert("RGB"), (0, 0))
        both.paste(mock, (0, H))
        both = both.resize((W // 2, H), Image.LANCZOS)
        compare = OUT / f"main_{season}_child_compare.png"
        both.save(compare)
        print(f"비교: {compare.relative_to(ROOT)} (위 = 합성, 아래 = 시안)")
    for note in notes:
        print(f"  - {note}")


if __name__ == "__main__":
    main(sys.argv[1:])
