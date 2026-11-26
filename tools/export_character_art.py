"""확정된 캐릭터 그림을 게임용 스탠딩 PNG로 내보낸다(docs/06-art.md "게임에 넣는 스탠딩").

하는 일
1. 흰 배경 빼기: 그림 가장자리에서 이어진 흰색 부분만 투명하게 만든다(안쪽의 흰 옷·양말은 윤곽선에 막혀 남는다).
2. 공통 캔버스(1200 x 2400, 바닥선은 아래에서 100px 위)에 맞춘다.
   - 이미 공통 캔버스로 만든 딸 그림은 위치를 그대로 둔다.
   - 손님 시안(832 x 1216)은 사람 윤곽의 키를 아래 표(cm, 1cm = 12px)에 맞춰 줄이고 발끝을 바닥선에 놓는다.
3. Assets/Art/Characters/<캐릭터 id>/ 에 저장한다.

사용법: python tools/export_character_art.py            (아래 표 전부)
        python tools/export_character_art.py friend     (한 캐릭터만)
확인 그림: art-source/export_check_sheet.png (격자 무늬 위에 겹쳐 투명 부분을 보여 준다)
"""
import sys
from collections import deque
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "Assets" / "Art" / "Characters"

CANVAS_W, CANVAS_H = 1200, 2400
FLOOR = CANVAS_H - 100          # 바닥선(발끝 높이)
PX_PER_CM = 12

# [조정값] 흰 배경으로 볼 밝기(세 색 모두 이 값 이상이면 배경 후보). 낮추면 더 많이 지운다.
WHITE_LEVEL = 244
# [조정값] 끊긴 윤곽선을 메우는 두께(px). 흰 털·흰 옷으로 배경이 새면 키운다.
LINE_CLOSE = 5
# [조정값] 가장자리를 부드럽게 하는 흐림 반지름(px)
EDGE_SOFTEN = 1.2

# 내보낼 그림 목록. 키(cm)는 손님 시안에만 쓴다: 머리카락·귀·뿔까지 포함한 윤곽 높이.
# [조정값] 손님 키(cm): 할머니 145(작은 체구), 윤서 150(토끼 귀 포함, 몸은 딸 9세와 비슷), 두두리 180(뿔·머리 포함)
# 손님 7명(2026-11-20 사용자 확정, 이미지 세션이 이 키로 art-source/export/guests/에 내보냄): 강 선생 168, 도윤 178,
#   솔이 145(덩굴 포함), 물음표 165(구름·넋빛 포함), 여로 170(귀 포함), 까망이 45(앉은 키), 첫눈 손님 172(눈송이 포함)
SOURCES = [
    # (캐릭터 id, 원본, 내보낼 파일 이름, 손님 키 cm 또는 None=이미 공통 캔버스)
    ("daughter", "art-source/base/daughter_child_outfit_casual_winter.png", "daughter_child_stand_casual_winter.png", None),
    ("daughter", "art-source/base/daughter_child_outfit_casual_summer.png", "daughter_child_stand_casual_summer.png", None),
    ("daughter", "art-source/base/daughter_child_outfit_casual_spring.png", "daughter_child_stand_casual_spring.png", None),
    ("daughter", "art-source/base/daughter_child_outfit_casual_autumn.png", "daughter_child_stand_casual_autumn.png", None),
    ("halmeoni", "art-source/concepts/msh_halmeoni_1001.png", "halmeoni_base.png", 145),
    ("friend", "art-source/concepts/msh_friend2_1002.png", "friend_base.png", 150),
    ("dokkaebi", "art-source/concepts/msh_dokkaebi2_1002.png", "dokkaebi_base.png", 180),
]


def remove_white_background(im: Image.Image) -> Image.Image:
    """가장자리에서 이어진 밝은 흰색만 투명하게 한다.

    윤곽선이 연해서 끊긴 곳(흰 털·흰 옷)으로 배경이 새어 들어가지 않게, 윤곽선을 LINE_CLOSE px만큼
    굵게 만든 벽 안쪽으로는 번지지 않게 채운 뒤, 벽 두께만큼만 다시 넓혀 윤곽 바로 바깥의 흰색을 지운다.
    """
    rgb = im.convert("RGB")
    w, h = rgb.size
    px = rgb.load()
    bg = bytearray(w * h)  # 1 = 배경

    r, g, b = rgb.split()
    darkest = ImageChops.darker(ImageChops.darker(r, g), b)
    line = darkest.point(lambda v: 255 if v < WHITE_LEVEL else 0)
    wall = line.filter(ImageFilter.MaxFilter(LINE_CLOSE * 2 + 1)).load()

    def whiteish(x, y):
        return wall[x, y] == 0

    queue = deque()
    for x in range(w):
        for y in (0, h - 1):
            if whiteish(x, y) and not bg[y * w + x]:
                bg[y * w + x] = 1
                queue.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if whiteish(x, y) and not bg[y * w + x]:
                bg[y * w + x] = 1
                queue.append((x, y))
    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny * w + nx] and whiteish(nx, ny):
                bg[ny * w + nx] = 1
                queue.append((nx, ny))

    filled = Image.frombytes("L", (w, h), bytes(255 if v else 0 for v in bg))
    # 벽 두께만큼 다시 넓혀 윤곽 바로 바깥의 흰색까지 배경으로 본다(흰색인 곳만).
    near = filled.filter(ImageFilter.MaxFilter(LINE_CLOSE * 2 + 1))
    white = darkest.point(lambda v: 255 if v >= WHITE_LEVEL else 0)
    background = ImageChops.multiply(near, white)
    alpha = ImageChops.invert(ImageChops.lighter(filled, background))
    # 윤곽 바깥의 흰 테두리를 줄이고 가장자리를 부드럽게 한다.
    alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(EDGE_SOFTEN))
    out = rgb.convert("RGBA")
    out.putalpha(alpha)
    return out


def fit_to_canvas(cut: Image.Image, height_cm) -> Image.Image:
    if height_cm is None:
        if cut.size != (CANVAS_W, CANVAS_H):
            raise SystemExit(f"공통 캔버스 크기가 아니에요: {cut.size}")
        return cut
    box = cut.getchannel("A").point(lambda a: 255 if a > 40 else 0).getbbox()
    if box is None:
        raise SystemExit("그림에서 사람 윤곽을 찾지 못했어요")
    figure = cut.crop(box)
    scale = height_cm * PX_PER_CM / figure.height
    figure = figure.resize((round(figure.width * scale), round(figure.height * scale)), Image.LANCZOS)
    canvas = Image.new("RGBA", (CANVAS_W, CANVAS_H), (0, 0, 0, 0))
    canvas.alpha_composite(figure, ((CANVAS_W - figure.width) // 2, FLOOR - figure.height))
    return canvas


def check_sheet(paths):
    thumbs = []
    for p in paths:
        im = Image.open(p).convert("RGBA")
        board = Image.new("RGBA", im.size, (255, 255, 255, 255))
        d = ImageDraw.Draw(board)
        for y in range(0, im.height, 60):
            for x in range(0, im.width, 60):
                if (x // 60 + y // 60) % 2:
                    d.rectangle([x, y, x + 59, y + 59], fill=(205, 215, 230, 255))
        d.line([0, FLOOR, im.width, FLOOR], fill=(220, 60, 60, 255), width=4)
        board.alpha_composite(im)
        thumbs.append(board.resize((im.width // 3, im.height // 3)))
    sheet = Image.new("RGB", (sum(t.width for t in thumbs), thumbs[0].height), "white")
    x = 0
    for t in thumbs:
        sheet.paste(t.convert("RGB"), (x, 0))
        x += t.width
    path = ROOT / "art-source" / "export_check_sheet.png"
    sheet.save(path)
    print(f"확인 그림: {path.relative_to(ROOT)}")


def main():
    only = sys.argv[1] if len(sys.argv) > 1 else None
    written = []
    for char_id, src, name, height_cm in SOURCES:
        if only and char_id != only:
            continue
        cut = remove_white_background(Image.open(ROOT / src))
        result = fit_to_canvas(cut, height_cm)
        folder = OUT / char_id
        folder.mkdir(parents=True, exist_ok=True)
        result.save(folder / name)
        written.append(folder / name)
        print(f"{src} -> {(folder / name).relative_to(ROOT)}")
    if written:
        check_sheet(written)


if __name__ == "__main__":
    main()
