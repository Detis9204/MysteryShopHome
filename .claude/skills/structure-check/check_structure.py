# -*- coding: utf-8 -*-
"""구조 규칙 점검 (읽기 전용).

CLAUDE.md '반드시 지킬 구조 규칙'과 '작업 흐름'의 기계적으로 볼 수 있는 부분을 검사한다.
파일을 고치지 않는다. 프로젝트 최상위에서 실행한다.

    python .claude/skills/structure-check/check_structure.py

결과 등급
  [위반]  규칙을 어긴 것이 확실함
  [후보]  사람이 보고 판단해야 함(오탐 가능)
  [통과]  문제 없음
"""
import json
import os
import re
import sys

ROOT = os.getcwd()
SCRIPTS = os.path.join(ROOT, "Assets", "Scripts")
DATA = os.path.join(ROOT, "data", "full")
if not os.path.isdir(DATA):
    DATA = os.path.join(ROOT, "data", "prototype")

results = []  # (등급, 규칙, 내용)


def add(level, rule, msg):
    results.append((level, rule, msg))


def read(path):
    with open(path, encoding="utf-8-sig") as f:
        return f.read()


def cs_files(layer):
    base = os.path.join(SCRIPTS, layer)
    for dirpath, _, files in os.walk(base):
        for name in files:
            if name.endswith(".cs"):
                yield os.path.join(dirpath, name)


def rel(path):
    return os.path.relpath(path, ROOT).replace("\\", "/")


def strip_comments(src):
    src = re.sub(r"/\*.*?\*/", "", src, flags=re.S)
    return re.sub(r"//[^\n]*", "", src)


# ---------------------------------------------------------------- 규칙 1: 계층
# docs/02-architecture.md 'Unity 구성' 표와 같아야 한다.
EXPECTED_REFS = {
    "Definitions": set(),
    "State": set(),
    "Common": {"MysteryShop.Definitions", "MysteryShop.State"},
    "Rules": {"MysteryShop.Definitions", "MysteryShop.State", "MysteryShop.Common"},
    "Presentation": {"MysteryShop.Definitions", "MysteryShop.State", "MysteryShop.Common", "MysteryShop.Rules"},
}


def check_layers():
    ok = True
    for layer, expected in EXPECTED_REFS.items():
        path = os.path.join(SCRIPTS, layer, "MysteryShop.%s.asmdef" % layer)
        if not os.path.exists(path):
            add("위반", "1 계층", "%s 어셈블리 정의 파일이 없음" % rel(path))
            ok = False
            continue
        a = json.loads(read(path))
        refs = set(a.get("references", []))
        extra = refs - expected
        if extra:
            add("위반", "1 계층", "%s 가 참조하면 안 되는 계층을 참조: %s" % (layer, ", ".join(sorted(extra))))
            ok = False
        if layer != "Presentation" and not a.get("noEngineReferences", False):
            add("위반", "1 계층", "%s 의 noEngineReferences 가 꺼져 있음(UnityEngine 차단 풀림)" % layer)
            ok = False
    # Unity를 모르는 계층 안에서 화면 이름을 쓰는지
    for layer in ("Definitions", "State", "Common", "Rules"):
        for p in cs_files(layer):
            src = strip_comments(read(p))
            if re.search(r"\busing\s+UnityEngine", src) or "MysteryShop.Presentation" in src:
                add("위반", "1 계층", "%s 가 UnityEngine 또는 표현 계층을 씀" % rel(p))
                ok = False
    if ok:
        add("통과", "1 계층", "어셈블리 참조와 UnityEngine 차단이 02 문서 표와 같음")


# ---------------------------------------------------------------- 데이터 id 모으기
# 이 표의 id가 코드 분기에 나오면 위반. 그 밖의 표(능력치·계절·장소 등 시스템 기본 id)는 후보로만 알린다
CONTENT_TABLES = {"events.json", "endings.json", "requests.json", "guests.json", "perks.json",
                  "traits.json", "outfits.json", "decor.json", "items.json", "bubbles.json",
                  "activities.json", "flags.json"}


def collect_ids():
    ids = {}
    if not os.path.isdir(DATA):
        return ids
    for name in os.listdir(DATA):
        if not name.endswith(".json") or name == "balance.json":
            continue
        try:
            text = read(os.path.join(DATA, name))
        except OSError:
            continue
        for m in re.finditer(r'"id"\s*:\s*"([^"]+)"', text):
            ids.setdefault(m.group(1), name)
    return ids


# ---------------------------------------------------------------- 규칙 2: 콘텐츠 하드코딩
def check_hardcoded_content(ids):
    found = 0
    pat = re.compile(r'(?:case\s+|==\s*|!=\s*|\.Equals\(\s*|StartsWith\(\s*)"([^"]+)"')
    for layer in ("Common", "Rules", "Presentation"):
        for p in cs_files(layer):
            src = strip_comments(read(p))
            for i, line in enumerate(src.splitlines(), 1):
                for m in pat.finditer(line):
                    lit = m.group(1)
                    if lit in ids:
                        level = "위반" if ids[lit] in CONTENT_TABLES else "후보"
                        add(level, "2 하드코딩",
                            "%s:%d 코드 분기에 데이터 id '%s'(%s) 가 박혀 있음" % (rel(p), i, lit, ids[lit]))
                        found += level == "위반"
                    elif re.match(r"^(ev|end|ending|guest|req|perk|trait|outfit|decor|item|act|bb)_", lit):
                        add("후보", "2 하드코딩",
                            "%s:%d 콘텐츠 id처럼 보이는 글자 '%s' 로 분기함" % (rel(p), i, lit))
    if not found:
        add("통과", "2 하드코딩", "코드 분기에 콘텐츠 표(이벤트·엔딩·의뢰 등)의 id가 없음")


# ---------------------------------------------------------------- 규칙 3: 시스템끼리 직접 호출
SYSTEM_SUFFIX = ("System", "Resolver", "Scheduler", "Picker")
DRIVERS = {"TurnController"}          # 부르는 순서를 정하는 곳
RUNNERS = {"DebugTextRunner", "SimulationRunner"}   # 텍스트 실행·자동 시뮬레이션 경로(플레이어 역할). 직접 호출은 참고로만 알린다


def check_system_calls():
    rules_dir = os.path.join(SCRIPTS, "Rules")
    names = [f[:-3] for f in os.listdir(rules_dir) if f.endswith(".cs")]
    systems = [n for n in names if n.endswith(SYSTEM_SUFFIX)]
    bad = 0
    for n in names:
        if n in DRIVERS:
            continue
        src = strip_comments(read(os.path.join(rules_dir, n + ".cs")))
        for s in systems:
            if s == n:
                continue
            c = len(re.findall(r"\b%s\." % re.escape(s), src))
            if c:
                if n in RUNNERS:
                    add("후보", "3 직접 호출", "%s 가 %s 를 %d번 직접 부름(텍스트 실행 경로라 허용 여부 확인)" % (n, s, c))
                else:
                    add("위반", "3 직접 호출", "%s 가 %s 를 %d번 직접 부름(TurnController만 순서를 정함)" % (n, s, c))
                    bad += 1
    if not bad:
        add("통과", "3 직접 호출", "시스템끼리 서로 부르지 않음(TurnController 제외)")


# ---------------------------------------------------------------- 규칙 3·작업 흐름 5: 메시지 구독
def check_messages():
    msg_path = os.path.join(SCRIPTS, "Rules", "RuleMessages.cs")
    if not os.path.exists(msg_path):
        add("위반", "3 메시지", "Rules/RuleMessages.cs 가 없음")
        return
    msgs = re.findall(r"public\s+class\s+(\w+)", strip_comments(read(msg_path)))
    # 다른 메시지 안에 담기는 조각(StatChange 등)은 구독 대상이 아님 → Publish 되는 것만 본다
    published = set()
    for layer in ("Rules", "Common"):
        for p in cs_files(layer):
            src = strip_comments(read(p))
            published |= set(re.findall(r"Publish\s*\(\s*new\s+(\w+)", src))
            published |= set(re.findall(r"Publish<(\w+)>", src))
    targets = [m for m in msgs if m in published] or msgs
    session = "".join(strip_comments(read(p)) for p in cs_files("Presentation"))
    runner = strip_comments(read(os.path.join(SCRIPTS, "Rules", "DebugTextRunner.cs")))
    missing = 0
    for m in targets:
        sub = r"Subscribe<%s>" % m
        where = []
        if not re.search(sub, session):
            where.append("화면(GameSession)")
        if not re.search(sub, runner):
            where.append("텍스트 실행(DebugTextRunner)")
        if where:
            add("후보", "3 메시지", "%s 를 %s 에서 구독하지 않음" % (m, ", ".join(where)))
            missing += 1
    if not missing:
        add("통과", "3 메시지", "알리는 메시지 %d종을 화면과 텍스트 실행 둘 다 구독함" % len(targets))


# ---------------------------------------------------------------- 규칙 4: 텍스트 실행 경로
def check_text_runner():
    p = os.path.join(SCRIPTS, "Rules", "DebugTextRunner.cs")
    verify = os.path.join(ROOT, "tools", "verify.ps1")
    if not os.path.exists(p):
        add("위반", "4 텍스트 실행", "Rules/DebugTextRunner.cs 가 없음")
        return
    if os.path.exists(verify) and "run.txt" not in read(verify) and "DebugTextRunner" not in read(verify):
        add("후보", "4 텍스트 실행", "tools/verify.ps1 에서 텍스트 실행 단계를 찾지 못함")
        return
    add("통과", "4 텍스트 실행", "DebugTextRunner 가 있고 verify 에 텍스트 실행 단계가 있음")


# ---------------------------------------------------------------- 규칙 5: 회차와 메타 분리
def check_meta_split():
    p = os.path.join(SCRIPTS, "State", "GameState.cs")
    if not os.path.exists(p):
        add("후보", "5 회차·메타", "State/GameState.cs 를 찾지 못함")
        return
    src = strip_comments(read(p))
    m = re.search(r"class\s+GameState\b[^{]*\{", src)
    if not m:
        add("후보", "5 회차·메타", "GameState 클래스를 찾지 못함")
        return
    # GameState 본문만 잘라 MetaProgress를 품고 있는지 본다
    depth, i = 1, m.end()
    while i < len(src) and depth:
        depth += {"{": 1, "}": -1}.get(src[i], 0)
        i += 1
    body = src[m.end():i]
    if re.search(r"\bMetaProgress\b", body):
        add("위반", "5 회차·메타", "GameState 안에 MetaProgress 가 들어 있음(회차가 끝나면 같이 사라짐)")
    else:
        add("통과", "5 회차·메타", "GameState 가 MetaProgress 를 품지 않음")


# ---------------------------------------------------------------- 규칙 6·CLAUDE.md 수치: 코드 속 숫자
ALLOWED = {"0", "1", "-1", "2", "100", "0f", "1f", "0.5", "0.5f"}  # 0.5는 반올림(Floor(x + 0.5))


def check_magic_numbers():
    found = 0
    num = re.compile(r"(?<![\w.\[])(-?\d+(?:\.\d+)?f?)(?![\w.])")
    for p in cs_files("Rules"):
        raw = read(p).splitlines()
        for i, line in enumerate(raw, 1):
            code = re.sub(r"//.*", "", line)
            code = re.sub(r'"[^"]*"', '""', code)
            if not code.strip() or "const " in code or "[조정값]" in line:
                continue
            hits = [n for n in num.findall(code) if n not in ALLOWED]
            if hits:
                add("후보", "6 수치", "%s:%d 숫자 %s — balance.json 으로 옮길 값인지 확인" % (rel(p), i, ", ".join(hits)))
                found += 1
    if not found:
        add("통과", "6 수치", "규칙 계층 코드에 따로 박힌 숫자가 없음")


# ---------------------------------------------------------------- 작업 흐름 6: 검사기 두 개
def check_validators():
    cs = os.path.join(SCRIPTS, "Common", "DataValidator.cs")
    py = os.path.join(ROOT, "tools", "validate_data.py")
    if not (os.path.exists(cs) and os.path.exists(py)):
        add("후보", "검사기 두 개", "DataValidator.cs 또는 validate_data.py 를 찾지 못함")
        return
    def phrases(text):
        text = re.sub(r'"""[\s\S]*?"""', "", text)   # Python 설명 글은 빼고
        out = set()
        for x in re.findall(r'"([^"\n]*[가-힣][^"\n]*)"', text):
            x = re.sub(r"\{[^}]*\}", "{}", x)   # 끼워 넣는 값은 변수 이름이 달라도 같게 본다
            x = re.sub(r"\d+", "{}", x)          # 숫자를 직접 쓴 것과 상수로 쓴 것도 같게 본다
            x = x.replace("\\n", "").strip()
            if x.startswith("[") or "검사 완료" in x or "선택지" in x or x.startswith("("):
                continue                         # 출력 형식·요약 줄은 비교하지 않는다
            out.add(x)
        return out
    # C# 쪽 문법 오류 문구는 ContentParser.cs 에 있다. 주석 속 따옴표는 빼고 본다
    cs_text = strip_comments(read(cs))
    parser = os.path.join(SCRIPTS, "Common", "ContentParser.cs")
    if os.path.exists(parser):
        cs_text += strip_comments(read(parser))
    a, b = phrases(cs_text), phrases(read(py))
    only_cs = sorted(x for x in a - b if len(x) >= 6)
    only_py = sorted(x for x in b - a if len(x) >= 6)
    for x in only_cs[:15]:
        add("후보", "검사기 두 개", "C# 검사기에만 있는 문구: %s" % x)
    for x in only_py[:15]:
        add("후보", "검사기 두 개", "Python 검사기에만 있는 문구: %s" % x)
    if not only_cs and not only_py:
        add("통과", "검사기 두 개", "두 검사기의 한국어 문구가 같음")


def main():
    if not os.path.isdir(SCRIPTS):
        print("Assets/Scripts 를 찾지 못했습니다. 프로젝트 최상위 폴더에서 실행하세요.")
        return 2
    ids = collect_ids()
    check_layers()
    check_hardcoded_content(ids)
    check_system_calls()
    check_messages()
    check_text_runner()
    check_meta_split()
    check_magic_numbers()
    check_validators()

    order = {"위반": 0, "후보": 1, "통과": 2}
    results.sort(key=lambda r: (order[r[0]], r[1]))
    count = {k: sum(1 for r in results if r[0] == k) for k in order}
    print("구조 규칙 점검 (데이터: %s)" % rel(DATA))
    for level, rule, msg in results:
        print("[%s] %s | %s" % (level, rule, msg))
    print("요약: 위반 %d · 후보 %d · 통과 %d" % (count["위반"], count["후보"], count["통과"]))
    return 1 if count["위반"] else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
