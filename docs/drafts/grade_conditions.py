# 엔딩 등급 ‘여러 조건’ 기준(2026-12-09, `01` 규칙 9-2, `04` 226~227, 사용자 확인 필요)을 data/full/endings.json에 넣는다.
# 실행: python docs/drafts/grade_conditions.py   (숫자를 고친 뒤 다시 돌리면 덮어씀. 01 표도 같이 고칠 것)
# 짜는 방법: 2단계 = 중심 +80 · 둘째 +50, 3단계 = 중심 420~450 · 둘째 +100 · 셋째(중심을 키우는 배움 활동이 올리지 않는 능력치)
#          · (유대 60 또는 관련 손님 4단계). 활동 하나는 능력치 두 개만 올리므로 몰아 하기로는 3단계가 나오지 않는다.
import json
import pathlib

WARM = "gauge:bond>=60"

GRADES = {
    "end_shop_heir": ["gauge:bond>=50", "gauge:bond>=80 & rep>=3"],
    "end_dokkaebi_friend": ["stat:appraisal>=250", f"stat:appraisal>=350 & stat:inspiration>=200 & {WARM}"],
    "end_forest_child": ["stat:stamina>=250", f"stat:stamina>=350 & stat:sensitivity>=200 & {WARM}"],
    "end_appraiser": ["stat:appraisal>=380 & stat:intellect>=250",
                      f"stat:appraisal>=420 & stat:intellect>=300 & stat:social>=200 & ({WARM} | guest:collector>=4)"],
    "end_folklorist": ["stat:intellect>=430 & stat:inspiration>=200",
                       f"stat:intellect>=440 & stat:inspiration>=250 & stat:social>=200 & ({WARM} | guest:question>=4)"],
    "end_teacher": ["stat:intellect>=330 & stat:social>=300",
                    f"stat:intellect>=420 & stat:social>=350 & stat:sensitivity>=150 & ({WARM} | guest:collector>=4)"],
    "end_runner": ["stat:stamina>=430 & stat:social>=150",
                   f"stat:stamina>=440 & stat:social>=200 & stat:intellect>=150 & ({WARM} | guest:friend>=4)"],
    "end_picturebook": ["stat:sensitivity>=380 & stat:inspiration>=250",
                        f"stat:sensitivity>=420 & stat:inspiration>=300 & stat:intellect>=150 & ({WARM} | guest:question>=4)"],
    "end_furniture": ["stat:dexterity>=430 & stat:sensitivity>=150",
                      f"stat:dexterity>=440 & stat:sensitivity>=200 & stat:stamina>=150 & ({WARM} | guest:woodworker>=4)"],
    "end_musicbox": ["stat:dexterity>=330 & stat:sensitivity>=300",
                     f"stat:dexterity>=420 & stat:sensitivity>=350 & stat:inspiration>=150 & ({WARM} | guest:woodworker>=4)"],
    "end_guide": ["stat:social>=380 & stat:stamina>=150",
                  f"stat:social>=420 & stat:stamina>=200 & stat:intellect>=150 & ({WARM} | guest:yeoro>=4)"],
    "end_mediator": ["stat:inspiration>=430 & stat:sensitivity>=150",
                     f"stat:inspiration>=440 & stat:sensitivity>=200 & stat:social>=200 & ({WARM} | guest:dokkaebi>=4)"],
    "end_vet": ["stat:intellect>=380 & stat:sensitivity>=250",
                f"stat:intellect>=420 & stat:sensitivity>=300 & stat:stamina>=200 & ({WARM} | guest:kkamang>=4)"],
    "end_reporter": ["stat:social>=330 & stat:intellect>=250",
                     f"stat:social>=420 & stat:intellect>=300 & stat:stamina>=150 & ({WARM} | guest:halmeoni>=4)"],
    "end_default": ["gauge:bond>=50", "gauge:bond>=80"],
}

if __name__ == "__main__":
    path = pathlib.Path(__file__).resolve().parents[2] / "data" / "full" / "endings.json"
    endings = json.loads(path.read_text(encoding="utf-8"))
    for ending in endings:
        if ending["id"] in GRADES:
            ending["grade"] = {"conditions": GRADES[ending["id"]]}
    missing = [e["id"] for e in endings if e["id"] not in GRADES]
    path.write_text(json.dumps(endings, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"엔딩 {len(endings) - len(missing)}개에 grade.conditions를 넣음" + (f", 빠진 엔딩: {missing}" if missing else ""))
