"""설정 ‘글자 크게’용 글자 크기를 공통 모양 파일(Assets/UI/Game.uss) 끝에 자동으로 만든다(docs/08-ui.md 9-4).

Game.uss에서 font-size가 있는 규칙을 모두 찾아, 화면 맨 위 칸에 `.text-large`가 붙었을 때 쓸 크기(SCALE배)를
같은 파일 끝의 표시 사이에 다시 쓴다. 손으로 고치지 말고, 글자 크기를 바꾼 뒤 이 도구를 다시 돌린다.

사용법: python tools/make_large_text_uss.py
"""
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
USS = ROOT / "Assets" / "UI" / "Game.uss"
SCALE = 1.15   # [조정값] 글자 크게 배율(docs/04-roadmap.md "임시 수치")
EXCLUDE = (".sign",)   # 그림 속 글자(가게 간판)처럼 정해진 상자에 맞춘 글자는 키우지 않는다
BEGIN = "/* ── 글자 크게(자동 생성: tools/make_large_text_uss.py, 손으로 고치지 않음) ── */"
END = "/* ── 글자 크게 끝 ── */"


def main():
    text = USS.read_text(encoding="utf-8")
    if BEGIN in text:
        # 끝 표시 뒤에 손으로 쓴 규칙이 있으면 버리지 않고 자동 생성 묶음 앞으로 옮긴다(2026-12-15에 88줄이 잘려 나간 적이 있음)
        tail = text[text.index(END) + len(END):].strip() if END in text else ""
        text = text[:text.index(BEGIN)].rstrip() + "\n"
        if tail:
            text += "\n" + tail + "\n"
    body = re.sub(r"/\*.*?\*/", "", text, flags=re.S)   # 주석 빼고 규칙만
    rules = []
    for selectors, block in re.findall(r"([^{}]+)\{([^{}]*)\}", body):
        size = re.search(r"font-size:\s*(\d+)px", block)
        if not size:
            continue
        if any(x in selectors for x in EXCLUDE):
            continue
        large = round(int(size.group(1)) * SCALE)
        parts = []
        for selector in (s.strip() for s in selectors.split(",")):
            parts.append(".text-large" if selector == ":root" else f".text-large {selector}")
        rules.append(f"{', '.join(parts)} {{ font-size: {large}px; }}")
    USS.write_text(text + "\n" + BEGIN + "\n" + "\n".join(rules) + "\n" + END + "\n", encoding="utf-8")
    print(f"글자 크게 규칙 {len(rules)}개 → {USS.relative_to(ROOT)}")


if __name__ == "__main__":
    main()
