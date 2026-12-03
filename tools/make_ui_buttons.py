"""UI 버튼 그림을 코드로 그린다(docs/08-ui.md 5-1, docs/06-art.md "UI 그림 파일 이름").

글자는 그림에 넣지 않는다. 바탕(상태 4가지)과 아이콘(흰 선 그림)을 따로 만든다.
지금은 1번 아이콘 버튼(메인 아래 아이콘 줄), 2번 큰 진행 버튼(go), 3번 알약 버튼(pill), 4번 대답·선택지(choice), 5번 탭(tab), 6번 카드 틀(card·card_dusk·slot), 7번 일반 버튼(btn)이 있다. 손그림·AI 그림으로 같은 이름을 덮어쓰면 게임이 그 그림을 쓴다.

사용법: python tools/make_ui_buttons.py
결과: 모두 코드 시안이라 art-source/ui/code/에 둔다(게임 그림을 덮어쓰지 않음): art-source/ui/code/ui_btn_icon_<상태>.png, ui_btn_go_<상태>.png, ui_btn_pill_<상태>.png, ui_btn_choice_<상태>.png, ui_btn_tab_<상태>.png, ui_btn_card(_dusk)_<상태>.png, ui_btn_slot_<상태>.png, ui_btn_btn_<상태>.png, ui_icon_<이름>.png, 확인 그림 art-source/preview/ui_buttons_sheet.png
"""
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets" / "Art" / "UI"
CODE_OUT = ROOT / "art-source" / "ui" / "code"   # 버튼 바탕(코드 시안, 1배). 게임 바탕은 make_ui_states.py --apply가 재료 질감 그림(2배)으로 넣는다
PREVIEW = ROOT / "art-source" / "preview" / "ui_buttons_sheet.png"
SS = 4  # 크게 그린 뒤 줄여서 가장자리를 매끄럽게

# [조정값] 1번 아이콘 버튼 바탕: 시안 03의 어두운 둥근 칸(상태별 색). 9분할 여백은 Game.uss의 -unity-slice와 같게 둔다.
BG_SIZE, BG_RADIUS = 96, 22
BG_STATES = {
    "normal": (0x3D, 0x44, 0x46),
    "hover": (0x2C, 0x32, 0x34),
    "pressed": (0x22, 0x27, 0x28),
    "disabled": (0x8C, 0x8F, 0x8E),
}
# [조정값] 2번 큰 진행 버튼 바탕: 시안의 주황 둥근 칸 + 안쪽 옅은 종이색 테두리. 못 누를 때는 바랜 베이지.
GO_STATES = {
    "normal": (0xE0, 0xA0, 0x4A),
    "hover": (0xD4, 0x92, 0x36),
    "pressed": (0xC0, 0x82, 0x2C),
    "disabled": (0xD9, 0xCD, 0xB9),
}
GO_RADIUS, GO_INNER = 24, (0xFF, 0xF3, 0xDC, 110)
# [조정값] 3번 알약 버튼 바탕: 아이콘 줄과 같은 어두운 색, 켜 둔 것·고른 탭(on)은 강조색 테라코타.
PILL_STATES = {
    "normal": (0x3D, 0x44, 0x46),
    "hover": (0x2C, 0x32, 0x34),
    "pressed": (0x22, 0x27, 0x28),
    "disabled": (0x8C, 0x8F, 0x8E),
    "on": (0xC9, 0x68, 0x4C),
}
PILL_SIZE = (112, 56)                # 양끝 반원(둥글기 = 높이의 절반), 9분할 여백 27px
# [조정값] 4번 대답·선택지 바탕: 종이색 칸 + 옅은 테두리. 올리거나 누르면 밝아지고 왼쪽에 강조색 띠(바탕, 띠 있음).
CHOICE_STATES = {
    "normal": ((0xF5, 0xF0, 0xE6), False),
    "hover": ((0xFF, 0xFF, 0xFF), True),
    "pressed": ((0xF1, 0xE7, 0xD6), True),
    "disabled": ((0xD9, 0xD3, 0xC8), False),
}
CHOICE_RADIUS, CHOICE_LINE, CHOICE_BAR = 16, (0xE6, 0xD8, 0xC3, 255), (0xC9, 0x68, 0x4C, 255)
# [조정값] 5번 탭 바탕: 스케줄 어두운 판(#3D4446) 위의 조금 밝은 회색 알약, 고른 탭(on)은 주황.
TAB_STATES = {
    "normal": (0x56, 0x5E, 0x60),
    "hover": (0x4A, 0x52, 0x54),
    "pressed": (0x3D, 0x44, 0x46),
    "disabled": (0xA4, 0xAA, 0xAC),   # 2026-12-04: 글자 #2A2E30과 대비 5.8:1(예전 #7A8082 + 흰 글자는 3.5:1)
    "on": (0xE0, 0xA0, 0x4A),
}
TAB_SIZE = (80, 40)                  # 양끝 반원, 9분할 여백 19px
# [조정값] 6번 카드 틀: (바탕, 테두리, 테두리 굵기). 안의 내용(그림 자리·이름 띠)은 화면 코드가 얹는다.
CARD_RADIUS, CARD_ACCENT, CARD_LINE = 14, (0xC9, 0x68, 0x4C), (0xB9, 0xA2, 0x7F)
CARD_STATES = {        # 활동·시장·도감·기록실·진로·저장 칸 카드, 낮 일정 칸
    "normal": ((0xF3, 0xE7, 0xD2), CARD_LINE, 3),
    "hover": ((0xF8, 0xEF, 0xDF), CARD_ACCENT, 3),
    "pressed": ((0xEA, 0xDB, 0xC0), CARD_ACCENT, 3),
    "disabled": ((0x6E, 0x71, 0x6F), (0x6E, 0x71, 0x6F), 3),
    "on": ((0xF3, 0xE7, 0xD2), CARD_ACCENT, 4),
}
CARD_DUSK_STATES = {   # 저녁(요괴 손님 시간) 일정 칸
    "normal": ((0xCB, 0xD0, 0xE4), CARD_LINE, 3),
    "hover": ((0xD6, 0xDA, 0xEB), CARD_ACCENT, 3),
    "pressed": ((0xBC, 0xC2, 0xDA), CARD_ACCENT, 3),
    "disabled": ((0xD8, 0xD0, 0xC3), CARD_LINE, 3),
}
# [조정값] 7번 일반 버튼: (바탕, 테두리, 굵기). 9분할 여백 20px(높이 44px 작은 버튼까지).
BTN_RADIUS = 14
BTN_STATES = {
    "normal": ((0xFB, 0xF2, 0xE2), (0xE6, 0xD8, 0xC3), 2),
    "hover": ((0xFF, 0xF8, 0xEC), (0xD9, 0xC3, 0xA2), 2),
    "pressed": ((0xF3, 0xE6, 0xCF), (0xD9, 0xC3, 0xA2), 2),
    "disabled": ((0xF4, 0xEE, 0xE4), (0xED, 0xE3, 0xD3), 2),
    "on": ((0x3B, 0x30, 0x2A), (0x3B, 0x30, 0x2A), 2),
}
SLOT_STATES = {        # 아직 비어 있는 일정 칸(on = 지금 넣을 칸)
    "normal": ((0x80, 0x7A, 0x67), CARD_LINE, 3),     # 2026-11-14: 흰 글자 대비를 위해 #9A9480에서 어둡게
    "hover": ((0x74, 0x6E, 0x5C), CARD_ACCENT, 3),
    "pressed": ((0x68, 0x62, 0x51), CARD_ACCENT, 3),
    "disabled": ((0xB5, 0xAF, 0xA0), (0xB5, 0xAF, 0xA0), 3),
    "on": ((0x80, 0x7A, 0x67), CARD_ACCENT, 4),
}
INK = (0xFF, 0xFA, 0xF1, 255)       # 아이콘 선 색(종이색 흰빛)
ICON_SIZE, LINE = 128, 7             # 아이콘 캔버스, 선 굵기(128 기준)


def background(color, pressed=False, radius=BG_RADIUS, inner=None, size=(BG_SIZE, BG_SIZE)):
    sw, s = size[0] * SS, size[1] * SS
    img = Image.new("RGBA", (sw, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r = radius * SS
    d.rounded_rectangle((0, 0, sw - 1, s - 1), r, fill=(*color, 255))
    # 위쪽 옅은 빛, 아래쪽 옅은 그림자(누르면 반대로). 덮어쓰지 않고 겹친다.
    light, shade = (255, 255, 255, 22), (0, 0, 0, 40)
    if pressed:
        light, shade = shade, light
    glow = Image.new("RGBA", (sw, s), (0, 0, 0, 0))
    g = ImageDraw.Draw(glow)
    g.rounded_rectangle((2 * SS, 2 * SS, sw - 2 * SS, s // 2), r - 2 * SS, fill=light)
    band = min(10, size[1] // 6) * SS
    g.rounded_rectangle((2 * SS, s - band, sw - 2 * SS, s - 2 * SS), min(r - 2 * SS, (band - 2 * SS) // 2), fill=shade)
    g.rounded_rectangle((0, 0, sw - 1, s - 1), r, outline=(255, 255, 255, 30), width=2 * SS)
    if inner:   # 안쪽 테두리(9분할 여백 28px 안쪽에 걸치게 6px 들여서)
        g.rounded_rectangle((6 * SS, 6 * SS, sw - 6 * SS, s - 6 * SS), r - 6 * SS, outline=inner, width=2 * SS)
    glow.putalpha(ImageChops.multiply(glow.getchannel("A"), img.getchannel("A")))   # 버튼 모양 밖으로 새지 않게
    img.alpha_composite(glow)
    return img.resize(size, Image.LANCZOS)


def choice_background(color, bar):
    """대답 칸: 평평한 종이색 칸 + 테두리 + (올림·누름일 때) 왼쪽 강조색 띠. 띠는 9분할 왼쪽 여백(28px) 안에 있어 늘어나지 않는다."""
    s = BG_SIZE * SS
    r = CHOICE_RADIUS * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((0, 0, s - 1, s - 1), r, fill=(*color, 255), outline=CHOICE_LINE, width=2 * SS)
    if bar:
        strip = Image.new("RGBA", (s, s), (0, 0, 0, 0))
        ImageDraw.Draw(strip).rectangle((0, 0, 8 * SS, s), fill=CHOICE_BAR)
        strip.putalpha(ImageChops.multiply(strip.getchannel("A"), img.getchannel("A")))
        img.alpha_composite(strip)
    return img.resize((BG_SIZE, BG_SIZE), Image.LANCZOS)


def card_background(fill, line, width, radius=None):
    """카드 틀: 평평한 바탕 + 테두리 + 아래쪽 옅은 그림자(종이가 살짝 뜬 느낌). 테두리 굵기만큼 게임이 안쪽 여백을 둔다."""
    s = BG_SIZE * SS
    r = (radius or CARD_RADIUS) * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    ImageDraw.Draw(img).rounded_rectangle((0, 0, s - 1, s - 1), r, fill=(*fill, 255))
    shade = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    ImageDraw.Draw(shade).rectangle((0, s - 8 * SS, s, s), fill=(0, 0, 0, 22))
    shade.putalpha(ImageChops.multiply(shade.getchannel("A"), img.getchannel("A")))
    img.alpha_composite(shade)
    ImageDraw.Draw(img).rounded_rectangle((0, 0, s - 1, s - 1), r, outline=(*line, 255), width=width * SS)
    return img.resize((BG_SIZE, BG_SIZE), Image.LANCZOS)


def icon(draw_fn):
    s = ICON_SIZE * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    w = LINE * SS

    def P(*xy):  # 128 기준 좌표 → 크게 그린 좌표
        return [v * SS for v in xy]

    draw_fn(d, P, w)
    return img.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS)


def talk(d, P, w):          # 말풍선
    d.rounded_rectangle(P(20, 26, 108, 86), 18 * SS, outline=INK, width=w)
    d.line(P(44, 84, 38, 104, 62, 86), fill=INK, width=w, joint="curve")
    for x in (46, 64, 82):
        d.ellipse(P(x - 5, 51, x + 5, 61), fill=INK)


def status(d, P, w):        # 사람(머리와 어깨)
    d.ellipse(P(44, 18, 84, 58), outline=INK, width=w)
    d.arc(P(22, 66, 106, 150), 200, 340, fill=INK, width=w)
    d.line(P(30, 104, 30, 106), fill=INK, width=w)


def dex(d, P, w):           # 펼친 책
    d.rounded_rectangle(P(16, 28, 62, 100), 6 * SS, outline=INK, width=w)
    d.rounded_rectangle(P(66, 28, 112, 100), 6 * SS, outline=INK, width=w)
    for y in (48, 64):
        d.line(P(26, y, 52, y), fill=INK, width=w // 2)
        d.line(P(76, y, 102, y), fill=INK, width=w // 2)


def market(d, P, w):        # 장바구니 가방
    d.rounded_rectangle(P(24, 46, 104, 108), 10 * SS, outline=INK, width=w)
    d.arc(P(42, 18, 86, 66), 180, 360, fill=INK, width=w)


def archive(d, P, w):       # 액자(산과 해)
    d.rounded_rectangle(P(18, 24, 110, 104), 10 * SS, outline=INK, width=w)
    d.line(P(26, 94, 56, 60, 76, 80, 88, 68, 104, 90), fill=INK, width=w, joint="curve")
    d.ellipse(P(78, 38, 94, 54), fill=INK)


def save(d, P, w):          # 저장(디스켓)
    d.polygon(P(22, 20, 92, 20, 108, 36, 108, 108, 22, 108), outline=INK, width=w)
    d.rectangle(P(40, 20, 84, 46), outline=INK, width=w)
    d.rounded_rectangle(P(38, 66, 92, 108), 4 * SS, outline=INK, width=w)


def settings(d, P, w):      # 톱니바퀴
    import math
    cx, cy = 64, 64
    for i in range(8):
        a = i * math.pi / 4
        d.line(P(cx + 30 * math.cos(a), cy + 30 * math.sin(a), cx + 46 * math.cos(a), cy + 46 * math.sin(a)), fill=INK, width=w + 4 * SS)
    d.ellipse(P(30, 30, 98, 98), outline=INK, width=w)
    d.ellipse(P(52, 52, 76, 76), outline=INK, width=w)


ICONS = {"talk": talk, "status": status, "dex": dex, "market": market, "archive": archive, "save": save, "settings": settings}
LABELS = {"talk": "이야기", "status": "상태", "dex": "도감", "market": "시장", "archive": "기록실", "save": "저장", "settings": "설정"}


def sheet(backgrounds, icons, go, pill, choice, tab, cards, btn):
    """확인용: 상태 4줄 × 아이콘 7칸, 아래에 큰 진행 버튼 상태 4개. 게임과 같이 바탕 위에 아이콘과 글자(글자는 여기서만 그림)."""
    cell_w, cell_h, pad = 108, 90, 14
    go_w, go_h = 270, 84
    names = list(icons)
    top = pad + len(backgrounds) * (cell_h + pad) + 30
    pill_top = top + 2 * (go_h + pad) + 30
    choice_top = pill_top + 54 + pad + 30
    choice_w, choice_h = 400, 78
    tab_top = choice_top + 2 * (choice_h + pad) + 30
    card_top = tab_top + 40 + 2 * pad + 30
    card_w, card_h = 100, 126
    btn_top = card_top + len(cards) * (card_h + pad)
    img = Image.new("RGBA", (pad + len(names) * (cell_w + pad), btn_top + 52 + pad + 30), (0xEA, 0xD9, 0xBF, 255))
    try:
        font = ImageFont.truetype("malgun.ttf", 18)
        bold = ImageFont.truetype("malgunbd.ttf", 30)
    except OSError:
        font = bold = ImageFont.load_default()
    d = ImageDraw.Draw(img)
    for row, (state, bg) in enumerate(backgrounds.items()):
        for col, name in enumerate(names):
            x, y = pad + col * (cell_w + pad), pad + row * (cell_h + pad)
            img.alpha_composite(nine_slice(bg, cell_w, cell_h, 28), (x, y))
            ic = icons[name].resize((44, 44), Image.LANCZOS)
            if state == "disabled":
                ic.putalpha(ic.getchannel("A").point(lambda a: a * 0.6))
            img.alpha_composite(ic, (x + (cell_w - 44) // 2, y + 10))
            d.text((x + cell_w / 2, y + 70), LABELS[name], font=font, fill=(0xFF, 0xFA, 0xF1, 255), anchor="mm")
        d.text((pad, pad + len(backgrounds) * (cell_h + pad)), "normal · hover · pressed · disabled (위에서부터)", font=font, fill=(0x6B, 0x5D, 0x53, 255))
    go_labels = {"normal": "이대로 보내기", "hover": "이대로 보내기", "pressed": "이대로 보내기", "disabled": "이 길로 정하기"}
    for i, (state, bg) in enumerate(go.items()):
        x, y = pad + (i % 2) * (go_w + 110), top + (i // 2) * (go_h + pad)
        img.alpha_composite(nine_slice(bg, go_w, go_h, 28), (x, y))
        ink = (0xA8, 0x9C, 0x8C, 255) if state == "disabled" else (0x3B, 0x30, 0x2A, 255)
        d.text((x + go_w / 2, y + go_h / 2), go_labels[state], font=bold, fill=ink, anchor="mm")
        d.text((x + go_w + 8, y + go_h / 2), state, font=font, fill=(0x6B, 0x5D, 0x53, 255), anchor="lm")
    d.text((pad, top + 2 * (go_h + pad)), "큰 진행 버튼(go): normal · hover / pressed · disabled", font=font, fill=(0x6B, 0x5D, 0x53, 255))
    pill_labels = {"normal": "메인으로", "hover": "닫기", "pressed": "2배속", "disabled": "이어하기", "on": "숫자 자세히"}
    pill_font = ImageFont.truetype("malgun.ttf", 21) if font is not bold else font
    x = pad
    for state, bg in pill.items():
        w = int(d.textlength(pill_labels[state], font=pill_font)) + 48
        img.alpha_composite(nine_slice(bg, w, 54, 27), (x, pill_top))
        ink = (0xE4, 0xE0, 0xDA, 255) if state == "disabled" else (0xFF, 0xFA, 0xF1, 255)
        d.text((x + w / 2, pill_top + 27), pill_labels[state], font=pill_font, fill=ink, anchor="mm")
        x += w + 12
    d.text((pad, pill_top + 54 + pad), "알약 버튼(pill): normal · hover · pressed · disabled · on(고른 것)", font=font, fill=(0x6B, 0x5D, 0x53, 255))
    choice_labels = {"normal": "오늘 하루 어땠어?", "hover": "요즘 고민 있어?", "pressed": "같이 놀까?", "disabled": "(힘 부족) 들어 올려 본다"}
    choice_font = ImageFont.truetype("malgun.ttf", 24) if font is not bold else font
    for i, (state, bg) in enumerate(choice.items()):
        x, y = pad + (i % 2) * (choice_w + pad * 2), choice_top + (i // 2) * (choice_h + pad)
        img.alpha_composite(nine_slice(bg, choice_w, choice_h, 28), (x, y))
        ink = (0xA8, 0x9C, 0x8C, 255) if state == "disabled" else (0x3B, 0x30, 0x2A, 255)
        d.text((x + 34, y + choice_h / 2), choice_labels[state], font=choice_font, fill=ink, anchor="lm")
    d.text((pad, choice_top + 2 * (choice_h + pad)), "대답·선택지(choice): normal · hover / pressed · disabled", font=font, fill=(0x6B, 0x5D, 0x53, 255))
    # 탭은 게임처럼 어두운 판 위에 놓아 본다
    tab_labels = {"normal": "전체", "hover": "공부", "pressed": "일", "disabled": "쉼", "on": "가게"}
    tab_font = ImageFont.truetype("malgun.ttf", 17) if font is not bold else font
    widths = {s: int(d.textlength(tab_labels[s], font=tab_font)) + 28 for s in tab}
    panel_w = sum(widths.values()) + 8 * len(tab) + 28
    d.rounded_rectangle((pad, tab_top, pad + panel_w, tab_top + 40 + 2 * pad), 20, fill=(0x3D, 0x44, 0x46, 255))
    x = pad + 14
    for state, bg in tab.items():
        w = max(widths[state], 40)
        img.alpha_composite(nine_slice(bg, w, 40, 19), (x, tab_top + pad))
        ink = (0x3B, 0x30, 0x2A, 255) if state == "on" else (0xC9, 0xCC, 0xCB, 255) if state == "disabled" else (0xFF, 0xFA, 0xF1, 255)
        d.text((x + w / 2, tab_top + pad + 20), tab_labels[state], font=tab_font, fill=ink, anchor="mm")
        x += w + 8
    d.text((pad, tab_top + 40 + 2 * pad + 4), "탭(tab, 어두운 판 위): normal · hover · pressed · disabled · on(고른 것)", font=font, fill=(0x6B, 0x5D, 0x53, 255))
    # 카드: 게임처럼 틀 위에 그림 자리 글자와 아래 이름 띠(코드가 얹는 내용)를 올려 본다
    small = ImageFont.truetype("malgun.ttf", 15) if font is not bold else font
    for row, (kind, states) in enumerate(cards.items()):
        y = card_top + row * (card_h + pad)
        for col, (state, bg) in enumerate(states.items()):
            x = pad + col * (card_w + pad)
            img.alpha_composite(nine_slice(bg, card_w, card_h, 28), (x, y))
            if kind == "slot":
                d.text((x + card_w / 2, y + card_h / 2), "비워 두면\n쉬어요", font=small, fill=(0xF6, 0xEE, 0xDF, 255), anchor="mm", align="center")
            else:
                b = 3 if state != "on" else 4
                d.rounded_rectangle((x + b, y + card_h - 34 - b, x + card_w - b, y + card_h - b), 11, fill=(0x3D, 0x44, 0x46, 255))
                d.text((x + card_w / 2, y + card_h - 17 - b), "가게 일", font=small, fill=(0xFF, 0xFA, 0xF1, 255), anchor="mm")
            d.text((x + 8, y + 8), state, font=small, fill=(0x6B, 0x5D, 0x53, 255))
        d.text((pad + len(states) * (card_w + pad), y + card_h / 2), kind, font=font, fill=(0x6B, 0x5D, 0x53, 255), anchor="lm")
    btn_labels = {"normal": "불러오기", "hover": "타이틀로", "pressed": "지우기", "disabled": "이전", "on": "엄마"}
    btn_font = ImageFont.truetype("malgun.ttf", 20) if font is not bold else font
    x = pad
    for state, bg in btn.items():
        w = 140
        img.alpha_composite(nine_slice(bg, w, 52, 20), (x, btn_top))
        ink = (0xFF, 0xFA, 0xF1, 255) if state == "on" else (0x7A, 0x6D, 0x63, 255) if state == "disabled" else (0x3B, 0x30, 0x2A, 255)
        d.text((x + w / 2, btn_top + 26), btn_labels[state], font=btn_font, fill=ink, anchor="mm")
        x += w + 12
    d.text((pad, btn_top + 52 + pad), "일반 버튼(btn): normal · hover · pressed · disabled · on(고른 것)", font=font, fill=(0x6B, 0x5D, 0x53, 255))
    return img


def nine_slice(src, w, h, b):
    """게임의 9분할과 같게 늘린 확인용 그림."""
    out = Image.new("RGBA", (w, h))
    sw, sh = src.size
    xs, ys = [0, b, sw - b, sw], [0, b, sh - b, sh]
    xd, yd = [0, b, w - b, w], [0, b, h - b, h]
    for i in range(3):
        for j in range(3):
            part = src.crop((xs[i], ys[j], xs[i + 1], ys[j + 1]))
            size = (xd[i + 1] - xd[i], yd[j + 1] - yd[j])
            if size[0] > 0 and size[1] > 0:
                out.paste(part.resize(size, Image.LANCZOS), (xd[i], yd[j]))
    return out


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    CODE_OUT.mkdir(parents=True, exist_ok=True)
    backgrounds = {state: background(color, pressed=state == "pressed") for state, color in BG_STATES.items()}
    for state, img in backgrounds.items():
        img.save(CODE_OUT / f"ui_btn_icon_{state}.png")
    go = {state: background(color, pressed=state == "pressed", radius=GO_RADIUS, inner=GO_INNER) for state, color in GO_STATES.items()}
    for state, img in go.items():
        img.save(CODE_OUT / f"ui_btn_go_{state}.png")
    pill = {state: background(color, pressed=state == "pressed", radius=PILL_SIZE[1] // 2, size=PILL_SIZE) for state, color in PILL_STATES.items()}
    for state, img in pill.items():
        img.save(CODE_OUT / f"ui_btn_pill_{state}.png")
    icons = {name: icon(fn) for name, fn in ICONS.items()}
    for name, img in icons.items():
        img.save(CODE_OUT / f"ui_icon_{name}.png")   # 게임 아이콘은 make_ui_icons.py 그림(2026-11-14~)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    choice = {state: choice_background(color, bar) for state, (color, bar) in CHOICE_STATES.items()}
    for state, img in choice.items():
        img.save(CODE_OUT / f"ui_btn_choice_{state}.png")
    tab = {state: background(color, pressed=state == "pressed", radius=TAB_SIZE[1] // 2, size=TAB_SIZE) for state, color in TAB_STATES.items()}
    for state, img in tab.items():
        img.save(CODE_OUT / f"ui_btn_tab_{state}.png")
    cards = {}
    for kind, states in (("card", CARD_STATES), ("card_dusk", CARD_DUSK_STATES), ("slot", SLOT_STATES)):
        cards[kind] = {state: card_background(*spec) for state, spec in states.items()}
        for state, img in cards[kind].items():
            img.save(CODE_OUT / f"ui_btn_{kind}_{state}.png")
    btn = {state: card_background(*spec, radius=BTN_RADIUS) for state, spec in BTN_STATES.items()}
    for state, img in btn.items():
        img.save(CODE_OUT / f"ui_btn_btn_{state}.png")
    sheet(backgrounds, icons, go, pill, choice, tab, cards, btn).save(PREVIEW)
    print(f"바탕 {len(backgrounds) + len(go) + len(pill) + len(choice) + len(tab) + sum(map(len, cards.values())) + len(btn)}장, 아이콘 {len(icons)}장 → {OUT.relative_to(ROOT)}")
    print(f"확인 그림: {PREVIEW.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
