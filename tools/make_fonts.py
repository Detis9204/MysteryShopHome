"""게임 글꼴 파일을 Assets/Fonts/에 정리한다(docs/08-ui.md "글꼴").

내려받은 원본은 art-source/fonts/download/에 둔다(출처·라이선스는 docs/08-ui.md).
Nunito·Fredoka는 굵기가 한 파일에 다 든 형태(가변 글꼴)라, 쓸 굵기만 보통 글꼴 파일로 뽑는다(fonttools 필요).
나눔스퀘어라운드·Quicksand·고운바탕·고운돋움·개구는 그대로 복사한다.

사용법: python -I tools/make_fonts.py
"""
import shutil
import sys
from pathlib import Path

from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "art-source" / "fonts" / "download"
OUT = ROOT / "Assets" / "Fonts"

COPY = ["NanumSquareRoundR.ttf", "NanumSquareRoundB.ttf", "NanumSquareRoundEB.ttf", "Quicksand-Regular.ttf", "Quicksand-Bold.ttf",
        "GowunBatang-Bold.ttf", "GowunDodum-Regular.ttf", "Gaegu-Regular.ttf"]   # 2026-12-14 글꼴 B안(08 5-2)
# (가변 글꼴, 축 값, 결과 파일, 글꼴 이름에 붙일 굵기)
INSTANCES = [
    ("Nunito[wght].ttf", {"wght": 400}, "Nunito-Regular.ttf", "Regular"),
    ("Nunito[wght].ttf", {"wght": 700}, "Nunito-Bold.ttf", "Bold"),
    ("Fredoka[wdth,wght].ttf", {"wdth": 100, "wght": 600}, "Fredoka-SemiBold.ttf", "SemiBold"),
]
LICENSES = ["OFL-Nunito.txt", "OFL-Quicksand.txt", "OFL-Fredoka.txt", "OFL-GowunBatang.txt", "OFL-GowunDodum.txt", "OFL-Gaegu.txt"]


def rename(font, style):
    """뽑은 굵기가 원래 가변 글꼴과 같은 이름으로 보이지 않게 이름표의 굵기를 바꾼다."""
    name = font["name"]
    family = name.getDebugName(1) or "Font"
    for rec in list(name.names):
        if rec.nameID in (2, 17):
            rec.string = style
        elif rec.nameID in (4,):
            rec.string = f"{family} {style}"
        elif rec.nameID in (6,):
            rec.string = f"{family.replace(' ', '')}-{style}"


def main():
    if not SRC.exists():
        sys.exit(f"원본 글꼴이 없어요: {SRC}")
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "Licenses").mkdir(exist_ok=True)
    for name in COPY:
        shutil.copyfile(SRC / name, OUT / name)
    for src, axes, out, style in INSTANCES:
        font = instantiateVariableFont(TTFont(SRC / src), axes)
        rename(font, style)
        font.save(OUT / out)
    for name in LICENSES:
        shutil.copyfile(SRC / name, OUT / "Licenses" / name)
    files = sorted(p.name for p in OUT.glob("*.ttf"))
    print(f"글꼴 {len(files)}개 → {OUT.relative_to(ROOT)}: {', '.join(files)}")


if __name__ == "__main__":
    main()
