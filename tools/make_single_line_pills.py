# 알약 버튼 그림의 안쪽 가는 선을 지워 테두리를 한 줄로(docs/08-ui.md 5-0-2, 04 213).
# 바깥 원목 선은 그대로 두고, 안쪽 가는 선이 지나는 띠(가장자리에서 7~15px 안쪽)를
# 같은 방향으로 조금 더 안쪽(17px)의 바탕 픽셀로 덮는다. 원본 그림에 한 번만 쓴다.
# 쓰는 법: python tools/make_single_line_pills.py  (Assets/Art/UI/ui_btn_pill_*.png를 덮어씀)
import glob, math
from PIL import Image

BAND = (7, 15)   # 안쪽 가는 선이 있는 띠(가장자리에서의 거리, 그림 픽셀)
SOURCE = 17      # 덮을 색을 가져올 깊이

for path in sorted(glob.glob("Assets/Art/UI/ui_btn_pill_*.png")):
    src = Image.open(path).convert("RGBA")
    out = src.copy()
    w, h = src.size
    r = h / 2
    sp, op = src.load(), out.load()
    changed = 0
    for y in range(h):
        for x in range(w):
            cx = min(max(x + 0.5, r), w - r)
            dx, dy = x + 0.5 - cx, y + 0.5 - r
            d = math.hypot(dx, dy)
            inside = r - d
            if not (BAND[0] <= inside <= BAND[1]) or d == 0:
                continue
            k = (r - SOURCE) / d
            sx, sy = int(cx + dx * k), int(r + dy * k)
            op[x, y] = sp[sx, sy]   # 색과 불투명도 모두(안쪽 선 자리는 원본에서 반쯤 비어 있음)
            changed += 1
    out.save(path)
    print(path, "바꾼 픽셀", changed)
