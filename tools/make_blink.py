"""눈 깜빡임 조각 만들기(딸 움직임 시험, 2026-12-22).

※ 지금 게임에 든 조각은 그림 세션의 tools/comfy_blink_art.py로 만든 것이다. 이 도구를 다시 돌리면
   daughter_child_blink_normal.png를 임시 그림으로 덮어쓰므로, 비교가 필요할 때만 쓴다.

눈을 감은 표정(smile)의 눈 둘레만 잘라 위아래로 뒤집어 '편하게 감은 눈'으로 만들고,
같은 1200x2400 캔버스의 투명 PNG로 저장한다. 게임은 뜬 눈 표정 위에 이 조각을 잠깐 얹는다.
  python tools/make_blink.py
자리(눈 상자)는 아래 표에서 고친다. 새 그림을 만든 뒤에는 Unity 메뉴 '신비한 가게 → 플레이 장면 다시 만들기'.
"""
import os
from PIL import Image, ImageFilter, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
ART = os.path.join(ROOT, "Assets", "Art", "Characters", "daughter")
FEATHER = 5   # 조각 가장자리를 흐리게 하는 폭(px)

# 나이대: (감은 눈을 가져올 표정, 깜빡일 표정들, 눈 상자 [왼쪽, 위, 오른쪽, 아래] 둘)
TABLE = {
    "child": ("smile", ["normal"], [(506, 894, 596, 956), (614, 894, 706, 956)]),
}


def make(stage, source, targets, boxes):
    closed = Image.open(os.path.join(ART, f"daughter_{stage}_face_{source}.png")).convert("RGBA")
    out = Image.new("RGBA", closed.size, (0, 0, 0, 0))
    for box in boxes:
        piece = closed.crop(box).transpose(Image.FLIP_TOP_BOTTOM)
        mask = Image.new("L", piece.size, 0)
        ImageDraw.Draw(mask).rounded_rectangle(
            (FEATHER, FEATHER, piece.width - FEATHER, piece.height - FEATHER), radius=14, fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(FEATHER / 2))
        piece.putalpha(Image.composite(mask, Image.new("L", piece.size, 0), piece.getchannel("A").point(lambda v: 255 if v > 0 else 0)))
        out.alpha_composite(piece, (box[0], box[1]))
    for face in targets:
        path = os.path.join(ART, f"daughter_{stage}_blink_{face}.png")
        out.save(path)
        print("저장:", os.path.relpath(path, ROOT))


if __name__ == "__main__":
    for stage, (source, targets, boxes) in TABLE.items():
        make(stage, source, targets, boxes)
