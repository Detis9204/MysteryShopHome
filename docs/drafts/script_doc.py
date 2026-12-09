# 이벤트 대본 문서(docs/11-event-script.md)의 한 절을 표시 사이에 다시 쓴다. 대본 파일들이 같이 쓴다.
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
PATH = os.path.join(ROOT, "docs", "11-event-script.md")
HEAD = ("# 이벤트 대본\n\n이벤트·의뢰의 대사 초안을 묶음별로 모은다(2026-11-26 시작). 확인을 받으면 `data/full`에 넣고 각 절 제목의 ‘확인 필요’를 지운다. "
        "각 절은 `docs/drafts/`의 대본 파일이 만든다(손으로 고치면 다시 만들 때 덮어써지므로 대사는 그 파일에서 고친다).\n")
ORDER = ["guest", "seasonal", "daily", "age", "talk", "letter"]   # 문서 안 절 순서


def write_section(name, text):
    s = open(PATH, encoding="utf-8").read() if os.path.exists(PATH) else HEAD
    begin, end = f"<!-- {name}:begin -->", f"<!-- {name}:end -->"
    block = f"{begin}\n{text.rstrip()}\n{end}"
    if begin in s:
        a, b = s.index(begin), s.index(end) + len(end)
        s = s[:a] + block + s[b:]
    else:
        # 정해진 순서에서 이 절 뒤에 오는 절이 있으면 그 앞에, 없으면 맨 끝에
        later = [f"<!-- {n}:begin -->" for n in ORDER[ORDER.index(name) + 1:]] if name in ORDER else []
        pos = min([s.index(m) for m in later if m in s], default=None)
        s = (s.rstrip() + "\n\n" + block + "\n") if pos is None else (s[:pos] + block + "\n\n" + s[pos:])
    if not s.startswith("# 이벤트 대본"): s = HEAD + "\n" + s
    open(PATH, "w", encoding="utf-8").write(s)
