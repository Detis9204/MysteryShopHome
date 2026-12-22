# 06. 캐릭터 그림 규격 (초안)

등장인물 스탠딩 일러스트를 어떻게 나누어 그리고, 파일을 어떻게 이름 붙여 게임에 넣는지 정한다. 수치와 표정 목록은 모두 **기본안**이며 사용자 확인 후 확정한다. 캐릭터 설정은 `05-characters.md`를 따른다.

## 제작 순서

| 단계 | 결과물 | 게임에 쓰는가 |
| --- | --- | --- |
| 1. 시안 | 캐릭터마다 얼굴·의상 2~3안(흑백 러프 가능) | 아니오 |
| 2. 스탠딩 | 확정 시안으로 기본 표정의 스탠딩 1장, 레이어 분리 | 예 |
| 3. 표정 세트 | 얼굴 레이어만 표정 수만큼 | 예 |
| 4. 삼면도 | 디자인 확정 후 정면·측면·후면, 같은 축척, 무표정, 기본 의상 | 아니오(참고용) |

딸은 나이대 3개(유년기·사춘기·청년기)마다 2~4단계를 따로 거친다. 삼면도도 나이대마다 1장씩이다.

## 제작 도구: ComfyUI

이 PC의 ComfyUI(`D:\Utill\ComfyUI_windows_portable`, 주소 `http://127.0.0.1:8188`)로 만든다.

| 항목 | 값 |
| --- | --- |
| 모델 | `waiIllustriousSDXL_v170` (애니풍 SDXL) |
| 화풍 LoRA | `Yoneyama Mai_illustriousXL`, 강도 0.8, 프롬프트 맨 앞에 `yoneyama_mai` (부드러운 빛·파스텔 색) |
| 파스텔 프롬프트 | `(pastel colors:1.3), (washed out:1.2), (colored lineart:1.2), pastel palette, soft colors, faded colors, light colors, high key, thin lineart, watercolor (medium), soft shading, airy, dreamy, gentle`, LoRA 강도 1.0 |
| 제외 프롬프트(추가분) | `black outline, thick lineart, vivid colors, saturated, deep shadows` |
| 기준 시안 | 딸 유년기 `art-source/concepts/msh_d303_p3_00001_.png` (시드 303). 색감도 이 그림을 기준으로 한다(확정) |
| 생성 크기 | 832 × 1216 (생성 후 규격 캔버스로 옮김) |
| 설정 | 28단계, CFG 5.5, euler_ancestral |
| 스크립트 | `python tools/comfy_gen.py <이름> <시드> "<프롬프트>" "<LoRA파일>:<강도>"` → ComfyUI의 `output` 폴더에 저장 |

시안과 비교 이미지는 `art-source/concepts/`에 모은다. 시드 번호를 파일 이름에 남겨 같은 그림을 다시 만들 수 있게 한다.

**체형 가이드로 만들기(확인됨)**: `python tools/comfy_guided.py <이름> <시드> art-source/guides/daughter_<나이대>_bodyguide_control.png "<캐릭터 프롬프트>"`

- 가이드의 바깥 윤곽선(`_control.png`, 관절 구슬 같은 안쪽 선은 뺌)을 ControlNet 윤곽선 입력으로 쓴다. 강도 0.9, 생성 과정의 앞 75%까지 적용.
- 생성 화면을 인형 주변으로 잘라서 만든 뒤 공통 캔버스(바닥선 기준)에 다시 넣는다. 키가 작은 유년기·사춘기를 공통 캔버스 그대로 만들면, AI가 빈 위쪽을 채우려고 머리를 작고 높게 그려 가이드에서 벗어났다.
- 결과 확인: `art-source/concepts/daughter_guided_fit_overlay.png`(가이드 윤곽을 빨간 선으로 겹친 그림). 세 나이대 모두 머리·어깨·다리·발 위치가 가이드와 맞았다.
- 남은 문제: 나이대마다 얼굴 생김새가 조금씩 다르다. 같은 아이로 보이게 하려면 얼굴 참조(IP-Adapter, 현재 미설치)나 딸 전용 LoRA 학습이 필요하다.

**기본 프리셋으로 의상 양산(확인됨)**: 얼굴 일관성은 머리를 고정 레이어로 떼어 내서 맞춘다.

**프리셋 파일(직접 수정 가능)**: `art-source/presets/daughter_<나이대>_body.png`(단색 바디), `_head.png`(고정 머리), `_landmarks.png`(무릎·팔꿈치·손목·발목 표시선, 검은 바탕 흰 선). 모두 1200 × 2400 공통 캔버스, 투명 배경이다. 이 파일을 그림 도구로 고치면 다음 의상 작업부터 그대로 반영된다(바디의 투명하지 않은 부분이 곧 의상 영역의 기준). 코드는 파일이 없거나 `--redraw`를 줄 때만 다시 그려 덮어쓴다. 바디 품질은 2026-11 기준 "이 정도로 확정, 세부는 나중에 조정".

1. `python tools/daughter_base.py <나이대> <확정 스탠딩 PNG>`: 체형 가이드로 **단색 바디**(피부색 + 바깥 윤곽선만, 몸의 세부 묘사 없음)를 코드로 그리고, 확정 스탠딩에서 **턱 위 머리**를 잘라 겹쳐 기본 프리셋(`art-source/base/daughter_<나이대>_base.png`)을 만든다. 단색 바디는 AI로 만들지 않는다(AI가 몸의 세부를 임의로 그릴 수 있어서).
2. `python tools/comfy_outfit.py <나이대> <이름> <시드> "<의상 프롬프트>"`: 프리셋에서 몸 영역(`_bodymask.png`)만 다시 그려 의상을 입힌다. 체형 가이드 윤곽을 ControlNet으로 함께 넣는다. 마스크 밖(머리)은 원본 픽셀을 그대로 쓴다.
3. 결과 확인: `art-source/base/daughter_child_outfit_test_sheet.png`(프리셋 + 의상 3벌). 세 벌 모두 얼굴이 같은 픽셀이고 키·팔다리 위치가 같다.
- 의상 영역은 목(머리 레이어 바로 아래)부터 발끝까지다. 묶은 머리처럼 턱 아래로 내려오는 머리카락은 머리 폭만큼의 띠를 영역에 더해 의상과 함께 이어 그린다.
- 단색 바디는 `make_body_guide.py`의 AGES 표(키·비율·관절 위치·팔다리 굵기·손 길이 `hand`)로 그린다. 손 길이: 유년기 0.34, 사춘기 0.42, 청년기 0.5(머리 길이 대비).
- 세 나이대 같은 의상 확인: `art-source/base/daughter_same_outfit_sheet.png`, 프리셋 3종: `daughter_base_sheet.png`.
- 단색 바디에는 무릎·팔꿈치·손목·발목 **표시선**을 짧게 넣는다(`daughter_<나이대>_landmarks.png`). 몸통에는 아무 선도 넣지 않는다. 표시선은 ControlNet 입력에도 들어가 옷 길이의 기준점이 된다.
- 몸을 AI로 다시 그리는(리터치) 작업은 하지 않는다. 딸은 세 나이대 모두 미성년이고, 옷을 입지 않은 몸을 AI에 맡기면 세부 묘사가 임의로 생기기 때문이다. 바디 다듬기는 코드(AGES 표·`daughter_base.py`)로만 한다.
- **옷 길이 지정**: 프롬프트만으로는 길이가 지켜지지 않는다(무릎 길이로 적어도 짧게 나옴). `comfy_outfit.py`의 다섯 번째 값 `skirt:mini|knee|midi|long[:색]`을 주면
  1. 치마 자리를 단색으로 미리 칠하고(색 블로킹) 그 위를 다시 그린다(denoise 0.8),
  2. 치마 윤곽을 ControlNet 입력에 그리고, 치마에 가려지는 다리 윤곽·표시선은 입력에서 지운다(남겨 두면 비치는 치마가 됨),
  3. 제외 프롬프트에 `miniskirt, short skirt, see-through, sheer`를 넣는다.
  길이 값은 `SKIRT_HEM`(무릎 기준, 팔다리 굵기 단위)에서 고친다. 확인: `art-source/base/daughter_same_outfit6_sheet.png`.
- 체형 수치 조정: 청년기를 어깨 1.2·가슴 1.0·허리 0.76·엉덩이 1.12·팔다리 0.115로, 사춘기를 어깨 1.02·가슴 0.86·허리 0.66·엉덩이 0.95·팔다리 0.105로 키웠다(머리 길이 대비).
- **바디 품질(신체 모형 수준)**: 팔다리는 여러 단면(엉덩이 → 허벅지 위 → 허벅지 중간 → 무릎 위 → 무릎 → 종아리 위 → 종아리 가장 굵은 곳 → 종아리 아래 → 발목)을 이어 그려 허벅지·종아리 곡선을 낸다. 위팔·아래팔도 같은 방식. 가장자리로 갈수록 살짝 어두운 피부색(원통 음영)을 넣어 입체감을 준다. 몸통에는 여전히 세부 묘사가 없다. 팔다리 굵기(`limb`): 유년기 0.125, 사춘기 0.12, 청년기 0.13.
- **머리 배율**: AGES의 `head_scale`로 턱 위치는 그대로 두고 머리만 줄이거나 키운다. 사춘기 0.9(얼굴이 커 보여서 줄임).
- **목 길이**: 어깨 높이(`shoulder`)로 조절한다. 유년기는 1.12 → 1.02로 올려 목을 줄였다(가슴 1.45 → 1.4).
- **목과 얼굴 경계**: 머리 레이어 아래쪽 띠(`blend_band`, 머리 길이의 7%)를 서서히 투명하게 하고, 그 띠까지 의상 단계에서 새로 그린 뒤 머리 레이어를 다시 얹는다. 새로 그린 목의 피부색은 턱 근처 얼굴 피부색 평균에 맞춘다(`comfy_outfit.py`의 `match_neck_color`).
- **턱 아래 머리카락**: 머리 레이어의 잘린 선에 머리카락이 걸쳐 있을 때만 그 자리 아래로 이어 그리는 영역을 둔다. 걸친 머리카락이 없는데 영역을 두면 AI가 없던 머리카락을 지어낸다. 머리색이 섞이지 않게 프롬프트에 `light brown hair`, 제외 프롬프트에 `multicolored hair, blue hair, pink hair`를 넣는다.
- 확인: `art-source/base/daughter_same_outfit_final_sheet.png`, 프리셋 `daughter_base_sheet.png`.
- 남은 일: 치마 색이 지정한 하늘색보다 회색빛으로 나옴(색 블로킹 색과 프롬프트 조정), 같은 방식의 바지·소매 길이 지정, 의상만 투명 레이어로 떼어 내기(프리셋과의 차이로 추출).

**레이어로 나누는 방법(계획)**: AI는 한 장짜리 그림을 만들므로, 확정된 스탠딩 1장을 기준으로 나머지를 부분 다시 그리기(inpaint)로 만든다.

- 표정: 얼굴 부분만 가리고 다시 그려 표정 세트를 만든다. 몸·머리는 그대로라 겹쳐 끼우기 쉽다.
- 의상: ControlNet(설치된 `controlnet-union-sdxl-promax`)으로 기준 포즈를 고정하고 옷 부분만 다시 그린다.
- 배경 제거: ComfyUI의 `RemoveBackground` 노드로 투명 PNG를 만든다.
- 삼면도: 디자인 확정 후 같은 캐릭터 설명으로 측면·후면을 만들고 손으로 다듬는다. AI만으로는 세 면의 일관성이 떨어질 수 있다.

## 공통 규격

- **캔버스**: 모든 캐릭터 같은 크기 1200 × 2400px, 투명 배경 PNG. 발끝을 캔버스 아래에서 100px 위의 **바닥선**에 맞춘다. 같은 캔버스에 같은 바닥선으로 그려야 키 차이가 화면에 그대로 나온다.
- **축척**: 키 1cm = 12px 기준(어른 165cm ≈ 1980px). 딸 9세 약 130cm, 13세 약 152cm, 16세 이상 약 160cm.
- **머리 대 몸 비율**: 유년기 1:4.5, 사춘기 1:5.5, 청년기 1:6.5, 어른 손님 1:6.5~7. 수인도 인간과 같은 비율·같은 화풍으로 그린다.
- **포즈**: 캐릭터(딸은 나이대)마다 포즈 1개로 고정한다. 의상과 표정이 모두 이 포즈 위에서 맞춰져야 갈아 끼울 수 있다.
- **레이어 파일**: 모든 레이어를 같은 캔버스 크기 그대로 내보낸다(빈 곳은 투명). 위치 좌표를 따로 적을 필요가 없고, Unity가 빈 곳은 자동으로 잘라 용량을 줄인다.
- **원본**: 레이어가 살아 있는 원본(PSD·CLIP 등)은 `art-source/`에 보관한다. 게임에는 내보낸 PNG만 넣는다.

## 레이어 구조

아래에서 위 순서로 겹친다. 같은 이름의 레이어끼리는 서로 바꿔 끼울 수 있다.

### 딸 (갈아입히기 + 표정)

| 순서 | 레이어 | 내용 | 바꿔 끼우는 것 |
| --- | --- | --- | --- |
| 1 | `hairback` | 뒷머리(몸 뒤로 넘어가는 부분) | 나이대별 1장 |
| 2 | `body` | 피부 부분: 목·팔·다리(몸통은 그리지 않음, 항상 의상이 덮음) | 나이대별 1장 |
| 3 | `outfit` | 의상. 소매·옷깃·신발까지 포함, 바디의 팔을 가리는 부분도 여기에 그린다 | 나이대별 12~13벌(아래 ‘복장 목록’, 2026-11-11) |
| 4 | `face` | 표정: 눈·눈썹·입·볼 홍조를 한 장으로 | 표정 수만큼 |
| 5 | `hairfront` | 앞머리·옆머리(얼굴 위에 겹침) | 나이대별 1장 |

- 딸은 세 나이대 모두 미성년이므로 **맨몸·속옷 차림 그림은 만들지 않는다**(확정).
- **물가·목욕 장면(2026-11-26 사용자 확정)**: ‘여름 바다’ 같은 장면은 딸이 옷을 갖춰 입은 모습(반팔·반바지·모자, 발만 물에 담금)으로만 그린다. 수영복 장면은 없다. 목욕탕은 옷을 다 입은 로비 장면만(`cut_bathhouse`처럼). 프린세스 메이커 2의 "맨몸"이 하던 역할(붙는 옷도 체형이 통일되게)은 **관절인형 체형 가이드**가 맡는다(확정).
  - 가이드: `art-source/guides/daughter_<나이대>_bodyguide.png`, 세 나이대 비교 `daughter_bodyguide_sheet.png`. 게임에는 넣지 않는 작업용 그림이다.
  - 모든 의상과 `body` 레이어는 가이드의 윤곽과 관절 위치(어깨·팔꿈치·손목·무릎·발목)에 맞춰 그린다. AI로 만들 때는 가이드를 ControlNet의 포즈·윤곽 입력으로 쓴다.
  - 가이드는 `python tools/make_body_guide.py`로 다시 그린다. 키·비율·부위 위치는 스크립트 맨 위 표에서 고친다. 유년기 수치는 기준 시안(303)을 겹쳐 재서 맞췄고(`art-source/guides/check_child_303.png`), 사춘기·청년기는 같은 화풍을 가정한 초안이다.
- 의상이 머리 모양을 바꾸는 경우(모자, 묶은 머리)는 `outfit`에 머리 부분까지 포함하고, 그 의상을 입을 때는 `hairfront`·`hairback`을 숨긴다. 이런 의상은 목록에 따로 표시한다.
- **눈 깜빡임 조각**(2026-12-22 시험, `08` 5-5): `daughter_<나이대>_blink_<표정>.png`. 같은 1200 × 2400 캔버스에 감은 눈 둘레만 그린 투명 그림이고, 그 표정 위에 잠깐 얹는다. 세 나이대 × 표정 8종(`smile` 제외) 24장이 있다(2026-12-22 그림 세션, `tools/comfy_blink_art.py`: 뜬 눈 자리를 둘레 피부색으로 덮고 감은 눈 선을 그림). 미리 보기는 `art-source/preview/blink_<나이대>.png`. 처음 시험에 쓴 임시 그림(`tools/make_blink.py`, `smile`의 눈을 오려 뒤집음)은 `art-source/backup/blink/`에 있고 더는 쓰지 않는다. 사춘기 `tired`·`angry`는 눈꼬리에 머리카락 선이 조금 남아 있다.
- 얼굴(`face`)은 머리카락 아래에 있으므로 앞머리가 눈썹을 가려도 표정 레이어를 다시 그릴 필요가 없다.

### 손님 (표정만)

| 순서 | 레이어 | 내용 |
| --- | --- | --- |
| 1 | `base` | 표정을 뺀 전신(머리카락·의상 포함) |
| 2 | `face` | 표정 |

- **수인**: 귀와 꼬리로도 표정을 보여주므로(05-characters.md), `face`에 귀까지 포함한다. 꼬리 움직임이 표정마다 다르면 `tail` 레이어를 `base` 아래에 따로 두고 표정과 같은 이름으로 짝을 맞춘다(예: `face_happy` + `tail_happy`).
- **요괴·정령**: 형태가 사람과 다르면(까망이처럼 네 발 고양이) 같은 구조에 크기만 맞춘다. 바닥선은 공통으로 지킨다.
- 손님 중 나이를 먹는 사람은 없다고 보고 한 벌만 그린다(9년 동안의 변화가 필요하면 그때 추가).

## 표정 세트 (기본안)

| id | 이름 | 딸 | 손님 | 쓰는 곳 예 |
| --- | --- | --- | --- | --- |
| `normal` | 기본 | ● | ● | 대부분의 대사 |
| `smile` | 웃음 | ● | ● | 칭찬, 의뢰 성공 |
| `joy` | 크게 기쁨 | ● | ● | 친밀도 단계 상승, 축제 |
| `surprise` | 놀람 | ● | ● | 요괴 첫 등장 |
| `sad` | 슬픔 | ● | ● | 성장통, 이별 |
| `angry` | 삐짐·화남 | ● | ● | 타이르기, 다툼 |
| `shy` | 부끄러움 | ● |  | 칭찬받을 때 |
| `worry` | 고민 | ● |  | 사춘기 이벤트, 진로 상담 |
| `tired` | 지침·아픔 | ● |  | 피로 80 이상, 앓아눕기 |

딸은 9종, 손님은 6종. 수인과 인간 손님의 표정 수는 같게 맞춘다.

## 파일 이름과 폴더

```
Assets/Art/Characters/<캐릭터 id>/<캐릭터 id>[_<나이대>]_<레이어>[_<변형>].png
Assets/Art/Reference/<캐릭터 id>[_<나이대>]_turnaround.png   (삼면도, 참고용)
art-source/                                                    (레이어 원본, Unity 밖)
```

- 캐릭터 id는 데이터의 손님 id와 같게 쓴다(`halmeoni`, `friend`, `dokkaebi` …). 딸은 `daughter`.
- 나이대는 `child`·`teen`·`young`(데이터의 연령 단계 이름과 같음). 손님은 생략.
- 의상 이름: `casual`(계절 평상복), `work`(가게 작업복·앞치마), `outing`(외출복), `event`(행사복), `sleep`(잠옷), `uniform`(교복). 같은 종류가 여러 벌이면 뒤에 구분 이름을 붙인다(`outing_onepiece`, `event_hanbok`).
- 계절 평상복은 계절을 붙인다: `casual_spring`·`casual_summer`·`casual_autumn`·`casual_winter`(2026-11-11, 예전 `winter`·`summer` 두 벌을 바꿈). 그림 하나가 복장표(`outfits.json`)의 한 줄과 짝이 된다.

| 예 | 뜻 |
| --- | --- |
| `daughter_child_body.png` | 유년기 딸 기본 바디 |
| `daughter_child_outfit_casual.png` | 유년기 평상복 |
| `daughter_teen_face_worry.png` | 사춘기 고민 표정 |
| `friend_base.png`, `friend_face_joy.png`, `friend_tail_joy.png` | 윤서 전신, 기쁨 표정, 기쁨 꼬리 |
| `daughter_young_turnaround.png` | 청년기 딸 삼면도 |

## Unity에 넣는 방법 (M5에서 연결)

- 텍스처 형식 Sprite, 기준점(Pivot)은 **바닥선 가운데**, Pixels Per Unit은 모든 캐릭터 같은 값.
- 화면은 레이어 순서대로 겹쳐 그린다. 딸은 GameState의 `Child.Outfit`과 대사의 표정 id로 `outfit`·`face`를 고른다.

## 게임에 넣는 스탠딩 (지금 단계, 2026-11-04)

레이어(얼굴·머리·의상)를 아직 나누지 않았으므로, 표정이 들어간 **한 장짜리 스탠딩**(`stand`)을 먼저 게임에 연결한다. 표정 세트가 생기면 같은 자리를 레이어 겹치기로 바꾼다.

| 파일 (`Assets/Art/Characters/`) | 원본 | 비고 |
| --- | --- | --- |
| `daughter/daughter_child_stand_casual_winter.png` | `art-source/base/daughter_child_outfit_casual_winter.png` | 유년기 평상복 동복 |
| `daughter/daughter_child_stand_casual_summer.png` | `art-source/base/daughter_child_outfit_casual_summer.png` | 유년기 평상복 하복 |
| `halmeoni/halmeoni_base.png` (2026-11-20 `_stand`에서 이름만 바꿈) | `art-source/concepts/msh_halmeoni_1001.png` | 확정 시드 시안 |
| `friend/friend_base.png` (2026-11-20 `_stand`에서 이름만 바꿈) | `art-source/concepts/msh_friend2_1002.png` | 확정 시드 시안 |
| `dokkaebi/dokkaebi_base.png` (2026-11-20 `_stand`에서 이름만 바꿈) | `art-source/concepts/msh_dokkaebi2_1002.png` | 확정 시드 시안 |

- 파일 이름: 딸 `daughter_<나이대>_stand_<의상>[_<계절 옷>]`, 손님 `<손님 id>_stand`. 계절 옷은 `winter`(동복)·`summer`(하복).
- 만드는 법: `python tools/export_character_art.py`. 흰 배경을 빼서 투명하게 하고 공통 캔버스(1200 × 2400, 바닥선)에 맞춰 위 폴더에 저장한다. 내보낼 목록과 손님 키는 스크립트 맨 위 표에서 고친다. 확인 그림은 `art-source/export_check_sheet.png`(격자 무늬 = 투명, 빨간 선 = 바닥선).
- 흰 배경 빼기: 그림 가장자리에서 이어진 흰색만 지운다. 윤곽선이 연해서 끊긴 곳으로 흰 털(윤서)·흰 옷이 함께 지워지지 않게, 윤곽선을 5px 굵게 만든 벽 안으로는 번지지 않게 한다.
- 손님 시안은 크기가 832 × 1216이라, 윤곽 키(머리카락·귀·뿔 포함)를 cm로 정해 맞춘다: 할머니 145, 윤서 150(귀 포함), 두두리 180(도깨비불 포함). 딸 그림은 이미 공통 캔버스라 위치를 그대로 둔다.
- 게임에 그림을 새로 넣거나 바꾼 뒤에는 Unity 메뉴 `신비한 가게 → 플레이 장면 다시 만들기`를 누른다. 그림 목록(`Assets/Art/CharacterArt.asset`)을 이 폴더에서 다시 모은다.
- 그림이 없는 경우(사춘기·청년기 딸, 다른 손님)는 화면에 그림 자리 상자와 이름만 보인다.
- 2026-11-11 결정으로 계절 평상복이 4벌이 되었다. 지금 연결된 동복·하복 두 장은 M9에서 `casual_spring`~`casual_winter`로 바꾸고, 나머지 계절은 새로 만든다. 한 장짜리 스탠딩은 레이어(베이스 + 의상 + 얼굴) 조합으로 바뀐다(AppearanceResolver, `02`).

## 필요한 그림 목록

### 프로토타입(유년기 1년, 손님 3명)

| 캐릭터 | 그림 | 장 수 |
| --- | --- | --- |
| 딸 유년기 | hairback, body, hairfront, 평상복 1벌, 표정 9 | 13 |
| 복순 할머니(halmeoni) | base, 표정 6 | 7 |
| 윤서(friend, 토끼 수인) | base, 표정 6, (꼬리 변형) | 7~13 |
| 두두리(dokkaebi) | base, 표정 6 | 7 |
| 삼면도 | 위 4명 | 4 |

### 정식 1차

딸: 나이대 3 × (바디·머리 3장 + 의상 12~13벌 + 표정 9) = 약 75장, 삼면도 3장. 손님 10명 × (base + 표정 6) = 70장 안팎, 삼면도 10장. 화면 원화(배경·창밖·소품·딸의 방·정산 그림)는 아래 ‘화면 원화’.

### 복장 목록 (2026-11-11 확정, `01` 규칙 5)

연령 단계마다 12~13벌, 세 단계 합계 약 38벌. 모두 같은 베이스 위에 `outfit` 레이어로 얹는다.

| 종류 | 단계마다 | 파일 이름 예 |
| --- | --- | --- |
| 계절 평상복 | 4 | `daughter_child_outfit_casual_spring` |
| 가게 작업복(앞치마) | 1 | `daughter_child_outfit_work` |
| 외출복 | 3~4 | `daughter_teen_outfit_outing_onepiece` |
| 행사복(설빔 한복, 축제 의상, 생일 옷) | 3 | `daughter_child_outfit_event_hanbok` |
| 잠옷 | 1 | `daughter_young_outfit_sleep` |
| 교복 | 사춘기·청년기 1 | `daughter_teen_outfit_uniform` |

- 맨몸·속옷 그림을 만들지 않는 규칙은 복장이 늘어도 그대로다. 모든 복장은 관절인형 체형 가이드 위에서 만든다.

**새로 그릴 옷 26벌 (2026-11-26 확정, `12-content-list.md` 복장 절)** — 파일은 `art-source/export/daughter_<나이대>_stand_<이름>.png`(지금 평상복과 같은 한 장짜리 스탠딩 규격). 복장표 `image`는 `daughter_<나이대>_outfit_<이름>`이고, 화면은 `_outfit_`을 `_stand_`로 바꿔 찾는다. 그림이 없는 동안은 그 계절 평상복 그림으로 대신 보인다(입혀 보기만 예외). 모든 옷은 목·어깨를 덮고 긴소매 또는 무릎 아래 길이, 잠옷도 긴소매·긴바지로 그린다.

- **2026-11-28 26벌 모두 들어옴**(`Assets/Art/Characters/daughter/`, 1200×2400 투명, 평상복과 같은 규격). 개발 세션이 모아 보기로 옷 규칙을 확인함. 기획과 다른 점 3가지(2026-12-01 그림 그대로 쓰기로 확정, 사춘기 생일 옷 이름은 ‘생일 니트와 주름치마’): ① 유년기 축제 차림의 ‘큰 리본 머리띠’는 머리 레이어를 그대로 두는 방식이라 조끼의 큰 리본으로 바꿈 ② 사춘기 생일 ‘목 폴라 니트 원피스’는 원피스가 계속 짧게 나와 민트 터틀넥 니트 + 연보라 긴 주름치마로 그림 ③ 사춘기 운동복은 형광 노랑이라 채도를 낮춤.

| 파일 | 이름 | 그림 |
| --- | --- | --- |
| `daughter_child_stand_work` | 작은 앞치마 | 어린이용 짧은 앞치마, 주머니에 돋보기 |
| `daughter_child_stand_outing_onepiece` | 꽃 원피스 | 작은 꽃무늬 긴소매 원피스(지금 데이터 그대로) |
| `daughter_child_stand_outing_overall` | 멜빵바지와 줄무늬 티 | 청 멜빵바지 + 줄무늬 긴소매 티 |
| `daughter_child_stand_outing_vest` | 할머니표 털조끼 | 손뜨개 털조끼 + 흰 블라우스 + 긴 치마 |
| `daughter_child_stand_event_hanbok` | 색동 설빔 | 색동저고리 + 다홍 치마 |
| `daughter_child_stand_event_festival` | 축제 리본 차림 | 큰 리본 머리띠 + 반짝이 조끼 + 긴 치마 |
| `daughter_child_stand_event_birthday` | 생일 레이스 원피스 | 레이스 깃 긴소매 원피스 |
| `daughter_child_stand_sleep` | 별무늬 잠옷 | 긴소매·긴바지 별무늬 면 잠옷 |
| `daughter_teen_stand_work` | 가게 앞치마 | 허리 앞치마 + 소매 걷은 셔츠 |
| `daughter_teen_stand_uniform` | 중학교 교복 | 남색 재킷 + 무릎 아래 주름치마 + 리본 |
| `daughter_teen_stand_outing_check` | 체크 셔츠와 청바지 | 빨간 체크 셔츠 + 청바지 + 운동화 |
| `daughter_teen_stand_outing_cardigan` | 단정한 카디건 차림 | 크림색 카디건 + 셔츠 깃 + 긴 치마 |
| `daughter_teen_stand_outing_track` | 윤서와 맞춘 운동복 | 윤서와 같은 색 긴 운동복 세트 |
| `daughter_teen_stand_event_hanbok` | 분홍 설빔 | 연분홍 저고리 + 남색 치마 |
| `daughter_teen_stand_event_festival` | 축제 무대 티셔츠 | 축제 이름이 찍힌 반팔 티 위에 긴소매 셔츠 + 청바지 |
| `daughter_teen_stand_event_birthday` | 생일 니트 원피스 | 목 폴라 니트 원피스 |
| `daughter_teen_stand_sleep` | 체크 잠옷 | 긴소매·긴바지 체크 잠옷 |
| `daughter_young_stand_work` | 이름 새긴 앞치마 | 가슴에 이름을 수놓은 긴 앞치마 |
| `daughter_young_stand_uniform` | 고등학교 교복 | 회색 재킷 + 넥타이 + 무릎 아래 치마 |
| `daughter_young_stand_outing_trench` | 트렌치코트 | 베이지 트렌치코트 + 긴 치마 |
| `daughter_young_stand_outing_formal` | 블라우스와 정장 치마 | 단추 끝까지 채운 블라우스 + 긴 정장 치마 |
| `daughter_young_stand_outing_yeoro` | 여로의 여우 매듭 원피스 | 여우 매듭 장식 긴소매 원피스, 붉은 끈 |
| `daughter_young_stand_event_hanbok` | 단아한 설빔 | 옥색 저고리 + 감색 긴 치마 |
| `daughter_young_stand_event_festival` | 축제 진행 조끼 | ‘진행’ 완장 + 조끼 + 긴소매 셔츠 + 면바지 |
| `daughter_young_stand_event_birthday` | 생일 원피스와 카디건 | 긴 원피스 + 짧은 카디건 |
| `daughter_young_stand_sleep` | 면 잠옷 세트 | 긴소매·긴바지 무지 면 잠옷 |
- 작아진 옷(이전 단계 옷)은 옷장 화면에서 그 단계 그림을 작게 보여 준다. 따로 그리지 않는다.

## 캐릭터 외형 초안 (확인 필요)

설정 문서에서 뽑은 외형 방향이다. 시안 단계에서 바뀔 수 있다.

| 캐릭터 | 외형 방향 |
| --- | --- |
| 딸(하루) | 유년기: 어깨 위 단발, 큰 눈, 호기심 많은 표정, 가게 물건을 손에 든 포즈. 사춘기: 머리를 길러 묶음, 시선이 살짝 아래. 청년기: 긴 머리를 낮게 묶음, 차분하고 여유 있는 자세. 세 나이대에 공통 표식 하나(예: 할머니에게 받은 머리핀)를 남겨 같은 아이임을 보여준다 |
| 복순 할머니 | 작은 체구, 뜨개 목도리, 장바구니, 둥근 안경. 따뜻한 갈색·자주 계열 |
| 윤서 | 토끼 수인 또래 여자아이. 긴 귀가 감정 표현의 중심, 운동화와 책가방. 밝은 색 |
| 강 선생 | 수리부엉이 수인 감정가. 귀깃·눈썹 깃털로 표정, 조끼와 돋보기, 큰 눈 |
| 도윤 | 인간 목공 장인(청년~중년), 앞치마, 나무 부스러기, 소매를 걷은 팔 |
| 두두리 | 도깨비 골동품상, 젊은 남자 모습(확정). 작은 뿔, 방망이 대신 커다란 방울 꾸러미, 도깨비불이 주위를 떠다님 |
| 솔이 | 숲 정령. 나뭇잎·이끼가 섞인 머리, 맨발, 계절마다 머리색이 바뀌는 설정 가능 |
| 물음표 | 길 잃은 넋. 반투명한 몸, 얼굴이 흐릿하다가 이야기가 진행될수록 또렷해짐(표정 세트와 별개로 투명도 단계 필요) |
| 여로 | 구미호. 사람 모습일 때 단정한 정장, 꼬리를 숨긴 상태와 드러낸 상태 두 벌 필요 |
| 까망이 | 네 발 검은 고양이 요괴, 두 갈래 꼬리. 고양이 수인 주민과 한눈에 구분 |
| 첫눈 손님 | 특수 손님. 흰 옷과 눈송이, 얼굴을 반쯤 가린 모자 |

여로(꼬리 숨김·드러냄)와 물음표(투명도 단계)는 표정 외에 상태 변형이 더 필요하다.

## 이미지 생성용 프롬프트 모음

ComfyUI에 바로 넣어 쓸 프롬프트를 캐릭터별로 모았다. **확인됨**은 실제로 만들어 본 값이고, 나머지는 위 외형 초안을 옮긴 **초안**이다. 시안을 만들어 보고 고친 값은 여기에 다시 적는다.

### 쓰는 법

프롬프트는 `공통 화풍 + 캐릭터 + (의상) + (표정)` 순서로 쉼표로 이어 붙인다.

| 스크립트 | 공통 화풍 | 넣을 것 |
| --- | --- | --- |
| `comfy_gen.py` (자유 시안) | 직접 넣는다 | 아래 공통 화풍 + 캐릭터 + 의상 + 표정 전부 |
| `comfy_guided.py` (딸 체형 가이드) | 스크립트가 자동으로 붙임 | 캐릭터 + 의상 + 표정 |
| `comfy_outfit.py` (딸 의상 양산) | 스크립트가 자동으로 붙임 | 의상만(머리는 고정 레이어라 머리 묘사 불필요) |

- 캐릭터별 "추가 제외"는 `comfy_gen.py` 맨 뒤에 `--neg "<추가 제외>"`로 넣는다(공통 제외 프롬프트 뒤에 붙음). 예: `python tools/comfy_gen.py msh_halmeoni_1001 1001 "<공통 화풍>, <캐릭터>" "Yoneyama Mai_illustriousXL.safetensors:1.0" --neg "young"`
- 같은 그림을 다시 만들려면 시드를 같게 둔다. 마음에 든 시드는 아래 "확정 시드" 표에 적는다.
- 괄호와 숫자 `(단어:1.3)`는 그 단어를 1.3배 강하게 반영하라는 뜻이다. 1.0~1.4 사이에서 조절한다.

### 공통 화풍 (확인됨)

```
yoneyama_mai, masterpiece, best quality, (pastel colors:1.3), (washed out:1.2), (colored lineart:1.2), pastel palette, soft colors, faded colors, light colors, high key, thin lineart, watercolor (medium), soft shading, airy, dreamy, gentle, full body, standing, front view, looking at viewer, arms at sides, simple background, white background
```

LoRA: `Yoneyama Mai_illustriousXL.safetensors:1.0`

### 공통 제외 프롬프트 (확인됨)

```
lowres, bad anatomy, bad hands, extra fingers, missing fingers, text, watermark, signature, cropped, out of frame, multiple views, blurry, jpeg artifacts, worst quality, low quality, nsfw, revealing clothes, dark, high contrast, harsh shadows, black outline, thick lineart, vivid colors, saturated, deep shadows
```

- 딸·윤서처럼 미성년 캐릭터는 항상 `nude, underwear, bare torso, miniskirt, short skirt, see-through, sheer`를 더한다.
- 수인은 `human ears, human face`를 더해 사람 얼굴에 동물 귀만 붙는 것을 막는다.

### 딸 (하루)

| 나이대 | 캐릭터 프롬프트 | 상태 |
| --- | --- | --- |
| 유년기 | `1girl, solo, child, young girl, short bob hair, light brown hair, hair clip, large eyes, gentle smile` | 확인됨(시드 303) |
| 사춘기 | `1girl, solo, teenage girl, long hair, ponytail, light brown hair, hair clip, looking slightly down, calm expression` | 초안 |
| 청년기 | `1girl, solo, young woman, long hair, low ponytail, light brown hair, hair clip, relaxed posture, soft smile` | 초안 |

- `hair clip`은 세 나이대 공통 표식(할머니에게 받은 머리핀)이다. 빼지 않는다.
- 머리색이 섞이면 제외 프롬프트에 `multicolored hair, gradient hair, blue hair, pink hair`를 더한다.

**의상** (`comfy_outfit.py`에는 이 칸만 넣는다)

| 의상 | 프롬프트 | 치마 길이 값 | 상태 |
| --- | --- | --- | --- |
| `casual` 평상복 | `pastel yellow cardigan, white blouse, light blue knee-length skirt, white socks, sneakers` | `skirt:knee:#c9def0` (하늘색) | 확인됨(시드 303) |
| `work` 작업복 | `light green apron over white shirt, beige long pants, rolled up sleeves, brown shoes` | 없음 | 초안 |
| `outing` 외출복 | `pale pink one-piece dress, white collar, small shoulder bag, mary janes` | `skirt:midi:#f3d6dc` (연분홍) | 초안 |
| `casual_winter` 평상복 동복 | `cream cable-knit sweater, white collared shirt underneath, (light beige corduroy long pants:1.2), plain pants, white socks, light brown ankle boots, opaque fabric` | 없음 | 유년기 확인(시드 13). 사춘기 시드 12(이 프롬프트), 청년기는 아래 목 막은 프롬프트 시드 21 |
| `casual_summer` 평상복 하복 | `white short-sleeve blouse with round collar, (pale mint green pleated skirt:1.2), knee-length skirt, opaque fabric, white socks, white sneakers` | `skirt:knee:#d3eee2` (연민트) | 유년기 확인(시드 12). 사춘기 시드 23, 청년기 시드 21(둘 다 아래 목 막은 프롬프트) |

**복장 프리셋: 동복·하복 (2026-11-04)**

- 의상마다 동복(`_winter`)·하복(`_summer`) 두 벌만 둔다. 봄·가을용은 만들지 않는다(확정). 첫 작업으로 유년기 평상복 두 벌을 만들었다: `art-source/base/daughter_child_outfit_casual_winter.png`, `daughter_child_outfit_casual_summer.png`, 비교 `daughter_child_casual_season_sheet.png`.
- 만든 방법: `python tools/comfy_outfit.py child <이름> <시드> "<의상 프롬프트>" [치마 값]`. 프리셋 위에 몸 영역만 다시 그리므로 얼굴·키·팔다리 위치는 원본과 같은 픽셀이다.
- 동복 첫 시도(`daughter_child_winter_<시드>.png`)는 바지가 겨자색으로 진하게 나와서 `light beige`로 바꿨다. 무릎 표시선 때문에 바지 무릎에 얼룩이 생기는 시드가 있다(11).
- 하복 치마는 무릎 값으로 줬지만 종아리 중간까지 내려왔다. 미성년 기준(짧은 치마 금지)에는 맞아 그대로 두었다.
- 사춘기·청년기(2026-11-04): 같은 프롬프트로는 몸이 커진 나이대에서 목둘레가 넓게 파이고(오프숄더·V넥) 쇄골·어깨선이 드러났다. 그래서 깃을 단단히 지정한 프롬프트와 추가 제외어로 다시 만들었다(`comfy_outfit.py`에 `--neg` 옵션을 더함. 기본 제외어는 그대로라 예전 결과는 그대로 다시 나온다).
  - 동복: `(white collared shirt, pointed shirt collar visible at neck:1.2), (cream cable-knit crew neck sweater:1.2), closed neckline, (light beige corduroy long pants:1.2), plain pants, white socks, light brown ankle boots, opaque fabric`
  - 하복: `(white blouse with peter pan collar:1.3), buttoned up to the neck, closed neckline, short puff sleeves, (pale mint green pleated skirt:1.2), knee-length skirt, opaque fabric, white socks, white sneakers` + `skirt:knee:#d3eee2`
  - 추가 제외(`--neg`): `off-shoulder, bare shoulders, collarbone, wide neckline, v-neck, scoop neck, low neckline, knee patches, stains`
  - 고른 것: 사춘기 동복 `daughter_teen_winter_12`(처음 프롬프트지만 셔츠 깃이 목을 덮음), 사춘기 하복 `daughter_teen_summer_23`, 청년기 동복 `daughter_young_winter_21`(목 폴라 + 레이스 깃), 청년기 하복 `daughter_young_summer_21`. 정식 파일은 `daughter_<나이대>_outfit_casual_<winter|summer>.png`, 세 나이대 비교 `daughter_casual_season_sheet.png`.
  - 남은 문제: 바지 무릎 얼룩은 제외어로도 없어지지 않았다(청년기 동복에 옅게 남음). 무릎 표시선이 ControlNet 입력에 들어가서 생기는 것으로 보이며, 바지일 때 표시선을 빼는 옵션이 필요하다. 목 막은 프롬프트에서는 허리에 끈·장식이 붙는 시드가 있다(사춘기 21~23).
- 확인할 것: ① (확정) 동복·하복 2벌 ② 게임에서 언제 바꿔 입는지(예: 여름 턴은 하복, 겨울 턴은 동복, 봄·가을은 플레이어가 고름) ③ 작업복·외출복도 계절별로 나눌지. 나누면 딸 의상 수가 나이대마다 3벌 → 6벌이 된다.

**의상은 뼈대 방식 바탕 위에 그린다 (2026-11-04)**

- 지금까지의 의상(평상복 동복·하복, 교복 1·2차)은 코드로 그린 단색 몸(`comfy_outfit.py`) 위에 그려서, 청년기는 팔다리가 가늘고 길게 나왔다(손끝이 허벅지 중간까지 내려옴). 사용자 지적으로 확인했다.
- 앞으로 의상은 `tools/comfy_posed_outfit.py`로 만든다. 바탕은 뼈대 방식 평상복 기본 그림(`art-source/concepts/daughter_<나이대>_posed_303.png`)이고, 그 그림의 사람 영역(목 아래)만 다시 그린다. ControlNet에는 포즈 뼈대(`art-source/guides/daughter_<나이대>_pose.png`)와 치마 윤곽을 넣는다. 얼굴·머리는 바탕 그림 그대로 남는다.
- 사용법: `python tools/comfy_posed_outfit.py <나이대> <출력이름> <시드> "<의상 프롬프트>" [skirt:<길이>[:#색][:퍼짐]] [--top "#색"] [--neg "<추가 제외>"]`. 조정값(뼈대·치마 강도, 옷 영역을 넓히는 폭, 다시 그리기 시작하는 목 위치)은 파일 맨 위에 있다.
- 알려진 문제: 어깨까지 내려오는 머리카락(청년기 묶은 머리)은 다시 그리는 영역에 들어가 짧게 바뀔 수 있다. 팔 가장자리가 흐리게 번지는 시드가 있다.
- 단색 몸 바탕(`comfy_outfit.py`)으로 만든 평상복 동복·하복은 다시 만들어야 한다.
- 첫 시도는 치마 대부분이 허벅지가 드러나는 짧은 길이로 나와 버렸다(바탕의 청바지 다리를 따라감). 미성년 기준에 어긋나 지웠고, 치마 자리를 미리 칠하는 색 블로킹(다시 그리기 0.85)과 `(knee-length skirt:1.3)`, 제외어 `(miniskirt:1.3), bare thighs, jeans, pants`를 넣어 무릎선을 지켰다.
- 교복 3차(뼈대 방식): 동복 유년기 41·사춘기 41·청년기 42, 하복 유년기 42·사춘기 41·청년기 41(`daughter_<나이대>_pschool_<winter|summer>_<시드>.png`). 정식 파일·비교 시트를 덮어썼다. 몸 비율은 자연스러워졌지만, 옷에 하얗게 번진 얼룩이 생기고 유년기는 깃·리본이 흐리게 나온다(바탕의 흰 티셔츠가 비쳐 보이는 것으로 추정).
- 얼룩 고침(2026-11-05). 원인은 세 가지였다.
  1. 옷 영역 마스크를 배경과의 색 차이로만 찾아서, 흰 티셔츠의 밝은 곳이 마스크에서 빠졌다. 그 자리는 다시 그려지지 않고 흰 티셔츠 그대로 남았다(하얀 얼룩의 정체). → 끊긴 윤곽선을 두껍게 이어 붙인 뒤 바깥을 채워 윤곽 안쪽 전체를 마스크로 잡는다(`silhouette`, 조정값 `CLOSE = 21`).
  2. 치마 밖도 0.85로 다시 그려 바탕의 흰 옷 모양이 남았다. → `DifferentialDiffusion`으로 영역마다 다시 그리는 정도를 다르게 했다. 치마 자리는 `BLOCK_DENOISE = 0.85`, 나머지는 `TOP_DENOISE = 0.95`(1.0이면 미리 칠한 윗옷 색을 무시하고 다시 흰 옷이 나왔다).
  3. 유년기는 다시 그리기 시작선이 체형표대로면 티셔츠 깃 아래에 와서, 둥근 티셔츠 깃이 남았다. → 나이대별로 시작선을 올리는 `NECK_SHIFT = {"child": -70}`.
- 새 옵션 `--top "#색"`: 바탕의 흰 티셔츠 자리(목 아래·가랑이 위, 피부 제외)를 미리 그 색으로 칠한다. 동복은 `--top "#6a7896"`(남색), 하복은 `--top "#f4f6fa"`(흰 셔츠, 티셔츠 주름 지우기). 남색 블레이저가 이제 나온다. 추가 제외어에 `t-shirt, crew neck, glowing, light leak, overexposed`를 더했다.
- 교복 4차 고른 것: 동복 유년기 43·사춘기 43·청년기 41, 하복 유년기 41·사춘기 43·청년기 43(`daughter_<나이대>_fschool_<winter|summer>_<시드>.png`). 정식 파일·비교 시트를 덮어썼고, 3차 정식 파일은 `art-source/base/_backup_school_20261105/`에 두었다.
- 남은 문제: 시드에 따라 큰 흰 조각이 여전히 나온다(18장 중 2장, 유년기 동복 42·사춘기 동복 41). 하복 치마 색이 시드마다 회청색~청록색으로 달라진다. 청년기 동복은 목 옆 머리카락 가장자리에 보라색 번짐이 조금 있다.

**사용자 체형 그림 위에 의상을 입힌다 (2026-11-05)**

- 뼈대 방식도 코드로 정한 체형표(AGES)를 따라서 청년기 비율이 계속 어색했다. 사용자가 사춘기·청년기 체형 기준 그림을 직접 만들어 `art-source/reference/daughter_<teen|young>.png`(832 × 1216)에 두었다. 이 그림은 체형을 잡는 작업용이고, 그대로 게임에 쓰거나 내보내지 않는다.
- 관절 위치는 ComfyUI `DWPreprocessor`(사람 상자 찾기 끔)로 뽑아 `daughter_<나이대>_kps.json`·`_pose.png`로 같은 폴더에 두었다. 상자 찾기를 켜면 애니 그림에서 사람을 못 찾는다.
- 도구: `python tools/comfy_ref_outfit.py <나이대> <winter|summer> <출력이름> <시드> "<의상 프롬프트>" [--neg "..."]`. 관절 좌표로 허리·무릎·소매·양말 위치를 계산해 윗옷·치마·양말·구두 자리를 미리 칠하고, 영역마다 다시 그리는 정도를 달리해(윗옷 0.95, 발 0.8, 치마 0.85, 다리 0.3) 목 아래를 모두 의상으로 다시 그린다. 얼굴·머리·몸 비율은 기준 그림 그대로다. 조정값은 파일 맨 위에 있다.
- 결과는 목 아래부터 발까지 모두 옷으로 덮는다(미성년 규칙). 제외어에 `camisole, strap, sleeveless, bare shoulders, bare thighs, barefoot, sandals`를 넣었다.
- 고른 것: 사춘기 동복 51·하복 51, 청년기 동복 51·하복 52(`daughter_<나이대>_rschool_<계절>_<시드>.png`). 정식 후보 `daughter_<나이대>_refschool_<winter|summer>.png`, 비교 `daughter_ref_school_sheet.png`.
- 남은 일: 결과가 832 × 1216이라 공통 캔버스(1200 × 2400, 바닥선 기준)에 옮기는 단계가 아직 없다. 유년기 기준 그림은 없어 유년기는 뼈대 방식 결과를 그대로 쓴다. 치마 양옆 가장자리가 살짝 흐린 시드가 있다.

- 위 방식은 옷 자리를 색으로 통째로 덮어 다리·허리·어깨 선이 사라지고 체형이 뭉개졌다(사용자 지적). 아래 방식으로 바꾼다.

**사용자 체형 그림의 뼈대·깊이로 새로 그린다 (2026-11-05, 지금 방식)**

- 도구: `python tools/comfy_ref_draw.py <나이대> <winter|summer> <출력이름> <시드> "<의상 프롬프트>" [--neg "..."]`. 기준 그림을 덮지 않고, 뼈대(`_pose.png`, 강도 0.9)와 깊이(`_depth.png`, DepthAnythingV2, 강도 0.55·앞 60%)만 ControlNet으로 넣어 처음부터 그린다. 얼굴·머리(코~목의 60% 위)는 기준 그림으로 덮어 고정하고, 배경은 흰색으로 정리한다.
- 깊이 그림의 치마 자리(허리~무릎 아래)는 몸통 깊이 한 덩어리로 칠해 둔다. 안 하면 기준 그림의 짧은 원피스 밑단을 따라 짧은 치마가 나왔다(첫 시험, 미성년 규칙에 어긋나 지움).
- 청년기 1차 시험: 동복 52, 하복 53. 동복·하복 치마 색이 달랐고(연파랑·회청색), 목 아래 묶은 머리를 새로 그려 색이 달라 이음새가 보였다.
- 청년기 2차(2026-11-05):
  - 목 아래로 내려온 머리카락도 기준 그림에서 가져온다(`hair_mask`, 조정값 `HAIR_DOWN = 160`). 머리색 프롬프트를 `(light ash brown hair:1.2)`로 바꿨다.
  - 치마 프롬프트를 동복·하복 공통으로 `(grey-blue pleated skirt:1.3), solid color skirt, ... (white socks:1.2)`로 맞추고, 셔츠는 `(pure white ... shirt:1.2)`로 했다. 추가 제외어: `light blue shirt, blue socks, light blue skirt, gradient skirt, two-tone skirt, dark brown hair`.
  - 결과 치마는 회색으로 나왔다(동복·하복 같은 색). 시드 64는 동복·하복 모두 무릎 위 짧은 치마라 지웠다.
  - 고른 것: 동복 62, 하복 61(`daughter_young_dschool_<계절>_<시드>.png`, 보정 전 `_raw.png`). 비교 `daughter_young_draw_school_sheet.png`.
- 사춘기(2026-11-05): 청년기 2차와 같은 프롬프트·시드 61~64. 시드 64는 다시 무릎 위 짧은 치마라 지웠다(두 나이대 모두 64가 짧게 나옴). 고른 것: 동복 62, 하복 62. 사춘기·청년기 비교 `daughter_draw_school_sheet.png`.

**복장 시안: 청년기 (2026-11-13, 시안)**

- `comfy_ref_draw.py`로 `09` 복장 계획에 맞춰 만들었다. 기준 그림(`art-source/reference/daughter_young.png`)은 그대로 둔다.
- 청년기 평상복 4계절 1차: `daughter_young_dcasual_<spring|summer|autumn|winter>_61.png`, 비교 `daughter_young_dcasual_sheet.png`. 지금 도구는 깊이 그림에 치마 덩어리를 넣으므로 겨울도 바지 대신 치마로 했다.
- 복장 시안(시드 71~74): 가게 작업복 `work_71`, 외출복 원피스 `outing_dress_72`, 외출복 조끼·치마 `outing_vest_71`, 가게 견습생 옷 `mystic_72`(별 자수 조끼·열쇠 목걸이, 기획표에 없는 제안), 설빔 한복 `hanbok_73`·`hanbok_74`, 생일 옷 `birthday_71`. 파일 `daughter_young_concept_<이름>_<시드>.png`, 비교 `daughter_young_concept_sheet.png`.
- 한복 치마는 깊이 그림의 치마를 발목 가까이 내리는 길이 `long`(`comfy_ref_outfit.py`의 `HEM`, 0.85)을 더해 만들었다. 처음 두 장(71·72)은 하늘·구름 배경이 그려져, 제외어에 `sky, clouds, scenery`를 넣고 다시 뽑았다.
- 사용자 의견(2026-11-13): 작업복 `work_71`, 설빔 한복(무릎 길이) `hanbok_73`, 원피스 `outing_dress_72`는 좋음. 나머지는 다시 디자인하고 파티 옷(어른스러운 드레스나 정장)을 더한다.
- 2차(시드 81·82, 치마 길이 `midi` 0.4를 `HEM`에 더함): 외출복 코트 `outing_coat_82`, 견습생 옷 `mystic2_82`(초록 짧은 망토·달 모양 여밈), 생일 옷 `birthday2_81`(노란 데이지 자수 원피스), 파티 드레스 `party_dress_81`, 파티 정장 `party_suit_81`. 비교 `daughter_young_concept_sheet.png`(좋다고 한 3장 + 새 5장).
- 2차에서 남은 문제: 파티 드레스를 남색으로 적었지만 파스텔 화풍 때문에 하늘색으로 나왔다. 트렌치코트는 코트 모양이 약하게 나왔다.
- 파티 옷은 드레스 쪽으로(사용자 선택, 2026-11-13). 3차(시드 91·92): 색을 `(... :1.4)`로 세게 적고 제외어에 `(light blue dress:1.3), (pastel blue:1.2)`를 넣어 짙은 색이 나오게 했다. 남색 벨벳 `party_navy_92`, 와인색 `party_wine_92`, 회색 + 아이보리 케이프 `party_cape_92`, 진초록 새틴 `party_emerald_92`. 비교 `daughter_young_party_sheet.png`.
  - **확정(2026-11-13, 사용자 선택): 회색 + 아이보리 케이프 `party_cape_92`.** 정식 파일 `art-source/base/daughter_young_outfit_event_party.png`(832 × 1216, 공통 캔버스로 옮기기 전). 기획의 행사복 3벌(설빔·축제·생일)에는 파티가 없어, 복장표에 넣을지·어느 행사에 입을지는 기획 확인이 필요하다.
  - **바뀜(2026-11-13): 디자인은 와인색 `party_wine_92`로, 색만 바꾼다(사용자).** 네모 깃 자리만 다시 그려 흰 둥근 깃으로 막았다(`daughter_young_party_wine3_3.png`). 그 그림에서 드레스·구두의 짙은 빨강만 색상을 바꿔 5색을 만들었다: `daughter_young_party_dress_<wine|navy|charcoal|forest|plum>.png`, 비교 `daughter_young_party_color_sheet.png`. 다리 그림자의 붉은 기는 바꾸지 않도록 밑단 위·구두 자리만 고쳤다. **남색으로 확정(2026-11-13, 사용자 선택)**: 정식 파일 `daughter_young_outfit_event_party.png` = `daughter_young_party_dress_navy.png`. 앞서 확정했던 케이프 안은 `art-source/base/_backup_school_20261105/daughter_young_outfit_event_party_cape.png`에 두었다.
  - 와인색은 네모 깃이 쇄골 아래까지 파여 목 막은 규칙에 어긋난다. 고르면 깃을 막아 다시 만든다. 진초록은 올리브색 광택이 강해 화풍과 덜 맞는다.
- 아직: 잠옷(바지 모양은 지금 도구로 못 고정함), 축제 의상, 사춘기 시안.

**교복 시안: 동복·하복 (시안, 기획 확인 필요, 2026-11-04)**

- 지금 기획의 의상 3벌(평상복·작업복·외출복)에는 교복이 없다. 그림 시안만 먼저 만들었고, 게임 의상으로 넣을지는 정하지 않았다.
- 같은 학교 교복이라는 컨셉으로 세 나이대에 같은 프롬프트를 썼다. 치마는 무릎 아래, 목은 깃·리본으로 막는다.
  - 동복: `(school uniform:1.2), (soft navy blazer:1.2), buttoned blazer, white collared shirt, (dusty blue ribbon bow at collar:1.1), closed neckline, (dusty blue pleated skirt:1.2), knee-length skirt, white socks, brown loafers, opaque fabric` + `skirt:knee:#a9bcd6`
  - 하복: `(school uniform:1.2), (white short-sleeve collared school shirt:1.2), buttoned up to the neck, (dusty blue ribbon bow at collar:1.1), closed neckline, (dusty blue pleated skirt:1.2), knee-length skirt, white socks, brown loafers, opaque fabric` + `skirt:knee:#a9bcd6`
  - 추가 제외(`--neg`): 평상복의 목 막은 제외어 + `sailor collar, thighhighs, pantyhose, black legwear`
- 고른 것: 동복 세 나이대 모두 시드 32, 하복 유년기 31·사춘기 33·청년기 33. 정식 파일 `daughter_<나이대>_outfit_school_<winter|summer>.png`, 비교 `daughter_school_season_sheet.png`. 후보는 `daughter_<나이대>_school_<winter|summer>_<31~33>.png`.
- 블레이저를 연남색으로 지정했지만 파스텔 화풍 설정 때문에 9장 모두 베이지·연분홍으로 나왔다. 화풍과는 어울려 그대로 두었다. 남색이 필요하면 화풍 가중치를 낮추거나 색 블로킹을 써야 한다. → 4차(2026-11-05)에서 `--top` 색 블로킹으로 남색이 나오게 했다.
- 유년기에도 교복을 입힌다(2026-11-04 확정).
- 2차 수정(2026-11-04, 사용자 의견): 치마가 아래로 너무 퍼지고, 청년기 하복은 목이 길어 보였다.
  - `comfy_outfit.py` 치마 값에 길이 `atknee`(밑단이 무릎선)와 네 번째 값 퍼짐 정도를 더했다. 예: `skirt:atknee:#a9bcd6:0.1`. 퍼짐 기본값은 0.28이라 예전 결과는 그대로 다시 나온다.
  - 동복은 `skirt:knee:#a9bcd6:0.08`, 하복은 `skirt:atknee:#a9bcd6:0.1`로 했다. 프롬프트의 치마는 `(slim straight pleated skirt:1.2), dusty blue skirt, narrow skirt`로 바꾸고, 하복에는 `shirt collar close to the neck`을 더했다. 추가 제외어에 `flared skirt, voluminous skirt, wide skirt, long neck`을 더했다.
  - 고른 것: 동복 세 나이대 시드 42, 하복 유년기 43·사춘기 41·청년기 42(`daughter_<나이대>_school2_<winter|summer>_<시드>.png`). 위 1차 선택을 대신해 정식 파일에 덮어썼다.
  - 하복 미니스커트 요청은 미성년 기준(짧은 치마 금지)에 따라 넣지 않고, 무릎선 길이로 맞췄다.


### 표정 태그 (초안)

얼굴만 다시 그릴 때(inpaint) 캐릭터 프롬프트 뒤에 붙인다. 표정 id는 위 "표정 세트"와 같다.

| id | 태그 |
| --- | --- |
| `normal` | `closed mouth, neutral expression` |
| `smile` | `smile, closed eyes smile` |
| `joy` | `open mouth, big smile, sparkling eyes` |
| `surprise` | `surprised, wide eyes, open mouth` |
| `sad` | `sad, teary eyes, frown` |
| `angry` | `pout, puffed cheeks, annoyed` |
| `shy` | `blush, embarrassed, looking away` |
| `worry` | `worried, furrowed brow, hand near mouth` |
| `tired` | `tired, half-closed eyes, sweat` |

수인은 귀 모양을 함께 적는다(예: 윤서 `sad`에 `drooping ears`, `joy`에 `perked up ears`).

### 손님

**시안 확인**은 2026-11-03에 시드 1001~1003으로 만들어 본 프롬프트다. 비교 그림: `art-source/concepts/customer_draft_sheet.png`(1차), `customer_draft_sheet_v2.png`(윤서·두두리 수정본).

| 캐릭터 | 캐릭터 프롬프트 | 추가 제외 | 상태 |
| --- | --- | --- | --- |
| 복순 할머니 `halmeoni` | `1girl, solo, old woman, grandmother, small stature, round glasses, grey hair in a bun, knitted scarf, brown cardigan, purple long skirt, holding shopping basket, warm smile` | `young` | 시안 확인 |
| 윤서 `friend` | `1girl, solo, child, (anthro:1.3), (furry:1.3), rabbit girl, rabbit head, snout, white fur, long rabbit ears, animal nose, school backpack, pale yellow hoodie, light blue long pants, sneakers, cheerful` | `human ears, human face, human hair, bangs, bare legs, vivid yellow`, 미성년 제외 목록 | 시안 확인(수정본) |
| 강 선생 | `1boy, solo, (anthro:1.3), (furry:1.3), owl, eurasian eagle-owl, feather ear tufts, large orange eyes, brown feathers, vest, holding magnifying glass, calm` | `human ears, human face, human hair` | 초안 |
| 도윤 | `1boy, solo, adult man, short black hair, canvas apron, rolled up sleeves, wood shavings, workshop gloves, kind expression` |  | 초안 |
| 두두리 `dokkaebi` | `1boy, solo, male focus, young man, short messy hair, (two small horns on forehead:1.3), men's hanbok, jeogori, baggy pants, vest, carrying bundle of large brass bells on a string, (floating blue will-o'-the-wisps around him:1.2), hitodama, mischievous grin` | `1girl, female, skirt, long skirt, dress, oni mask, demon, scary` | 시안 확인(수정본) |
| 솔이 | `1girl, solo, forest spirit, hair with leaves and moss, green hair, barefoot, simple white dress, gentle, fantasy` | `shoes` |
| 물음표 | `1other, solo, ghost, translucent body, faint glow, blurry face, plain clothes, lonely` | `horror, scary` |
| 여로 (숨김) | `1girl, solo, adult woman, kitsune, long black hair, neat black suit, calm smile, elegant` | `fox ears, tail` |
| 여로 (드러냄) | 위와 같고 `fox ears, nine tails, white fox tails`를 더함 |  |
| 까망이 | `no humans, black cat, yokai, nekomata, two tails, four legs, yellow eyes, sitting` | `anthro, humanoid, standing on two legs` |
| 첫눈 손님 `firstsnow` | `1other, solo, white clothes, long white coat, wide brimmed hat covering eyes, snowflakes, mysterious, gentle` |  |

- 수인: `anthro, furry`만 쓰면 세 장 중 한 장이 사람 얼굴에 귀만 붙어 나왔다. `(anthro:1.3), (furry:1.3), rabbit head, snout`와 제외 `human hair, bangs`를 넣자 세 장 모두 전신형(동물 머리)으로 나왔다. 강 선생 등 다른 수인도 같은 방식으로 쓴다.
- 1차에서 `yellow hoodie`는 너무 진한 노랑으로 나와서 `pale yellow`로 바꿨다. 윤서는 후드만 입은 차림이 되어 긴 바지를 넣었다.
- 두두리: `dokkaebi, hanbok`만 쓰면 여자 한복(치마)을 입은 소녀로 나왔다. 남자 한복 부위(`jeogori, baggy pants, vest`)를 직접 적고 제외에 `1girl, skirt`를 넣어 해결. 방울 꾸러미는 아직 작게 나온다.
- 물음표의 투명도 단계, 여로의 두 벌은 위 "캐릭터 외형 초안"의 상태 변형을 따른다.

### 손님 7명 스탠딩 (2026-11-20 밤, 사용자 선택)

`Assets/Art/Characters/<id>/<id>_base.png`(1200×2400 투명, 발끝 바닥선 2300). 게임은 손님 그림을 `<id>_stand` → `<id>_base` 순서로 찾는다. 시안 도구는 `tools/comfy_guests.py <id> [시드...]`(공통 화풍 + 캐릭터 문구, 시안·비교 그림).

| id | 고른 시안(시드) | 모습 | 윤곽 키 |
| --- | --- | --- | --- |
| collector 강 선생 | 1002 | 수리부엉이 수인, 베이지 체크 조끼·나비넥타이·돋보기 | 168cm |
| woodworker 도윤 | 2012 | 30대 남자, 회색 셔츠 + 흰 앞치마 | 178cm |
| sori 솔이 | 2011 | 숲 정령, 잎 귀, 긴 흰 원피스, 맨발, 주위에 덩굴 정령빛 | 145cm(덩굴 포함) |
| question 물음표 | 2013 | 하늘색 코트·분홍 목도리, 구름 위에 뜸, 넋빛 | 165cm(구름·넋빛 포함) |
| yeoro 여로 | 1002(여성안) | 구미호 여성, 크림 가디건 + 하늘색 긴 치마, 아홉 꼬리 | 170cm(귀 포함) |
| kkamang 까망이 | 1003 | 네 발로 앉은 검은 고양이, 두 갈래 꼬리, 방울 목걸이 | 45cm(앉은 키) |
| firstsnow 첫눈 손님 | 1003 | 흰 두건 망토, 머리 위 눈송이 | 172cm(눈송이 포함) |

- 윤곽 키는 2026-11-20 사용자 확정이다(덩굴·구름·눈송이가 들어가 몸은 표보다 작게 보임). 키 표는 `tools/export_character_art.py` 맨 위 주석에도 있다.
- 1차 실패와 고친 점: 도윤은 앳된 여성처럼 나와 `(adult male:1.3), (mature man in his thirties:1.2)`, 제외 `1girl, female, feminine`. 솔이는 숲 배경·짧은 원피스라 `(ankle-length ... dress:1.3), (plain white background:1.4)`, 제외 `forest, scenery, short dress`. 물음표는 반투명 몸에 옷이 안 보여 맨몸처럼 보여서 `(wearing an old-fashioned long wool coat, scarf and trousers:1.3), fully clothed`, 제외 `nude, bare skin`.
- **표정 6종 (2026-11-20 밤, 사용자 확인)**: `<id>_face_<normal|smile|joy|surprise|sad|angry>` 42장(1200×2400 투명, 얼굴 조각만)을 게임에 넣었다. 손님 전신(`<id>_base`)을 쓸 때 그 위에 겹친다(한 장짜리 `<id>_stand`에는 얹지 않음). 장면의 표정은 이벤트표 `speakerFace`가 정하고(비우면 `normal`, 2026-11-20), 없는 표정 조각은 `normal`로 대신한다. 손님 10명 모두 전신 + 표정 6종이 있다(2026-11-20).
  - 도구: `tools/comfy_face.py guest <id> <시드> [표정...]`. 손님별 얼굴 자리·문구는 파일의 `GUESTS`, 표정 문구 덮어쓰기는 `GUEST_TAGS`.
  - 부엉이·고양이는 사람 표정 낱말(smile 등)이 잘 안 먹어 눈 모양·부리·귀로 적고, 다시 그리는 정도를 0.9 안팎으로 올렸다(`GUEST_DENOISE`, 0.78이면 여섯 장이 거의 같았음).
  - 어른 손님(도윤·여로)의 화남은 `pout, puffed cheeks`가 아이 같아 `frown, furrowed brow, narrowed eyes`로 바꿨다(`ADULT_ANGRY`).
  - 물음표는 `ghost`·`soft glow` 문구로 얼굴이 하얗게 날아가 빼고, 다시 그린 얼굴의 평균 색을 원래 얼굴에 맞춘다(`COLOR_MATCH`). 기쁨·놀람은 얼굴색을 맞춰 다시 그렸다(사용자 결정).
  - 까망이 웃음은 머리 위에 작은 고양이가 자꾸 생겨 얼굴 조각의 귀 위쪽(y < 1838)을 지운다.
  - 강 선생 귀깃은 지금 표정마다 같다(나중에 따로, 사용자 결정). 수인 표정 기준 시트: `art-source/preview/guest_collector_expression_reference.png`(표정마다 눈·부리·눈썹깃 설명).
  - 확정 시드: 기본 7. 다시 그린 것: 도윤 normal·surprise·angry 11, 여로 angry 11, 솔이 normal 11, 물음표 joy·surprise 21, 까망이 smile 21.

### 손님 3명 표정·엔딩 그림·장식·딸의 방 소품 (2026-11-20 밤, 사용자 선택)

- **할머니·윤서·두두리**: 한 장짜리 `<id>_stand`를 표정을 얹을 수 있게 `<id>_base`로 이름만 바꾸고(그림은 같음), 표정 6종 `<id>_face_<표정>` 18장을 넣었다. 이제 이벤트표 `speakerFace`대로 장면마다 표정이 바뀐다. `comfy_face.py`의 `GUESTS`에 세 명 얼굴 자리를 더했다. 윤서(토끼)는 다시 그리는 정도 0.86·토끼용 표정 문구, 할머니 화남은 `annoyed, frown`으로 순하게, 두두리는 놀람 얼굴이 회색으로 얼룩져 색 맞춤(`COLOR_MATCH`).
- **엔딩 그림**: `cg_end_dokkaebi`(도깨비의 단짝 2안, 시드 12: 뒤 사람 둘·딸 머리의 작은 뿔 지움, 파란 도깨비불 더함), `cg_end_appraiser`(어린 감정사 1안, 시드 11), `cg_end_default`(다정한 하루하루 3안, 시드 13). 1920×1080, `Assets/Art/Screens/`. `comfy_misc_art.py cut`으로 그렸다. 배경용 제외어의 `(yellow tint), sepia` 때문에 온통 파랗게 나와 엔딩 그림에선 빼고 `(warm colors)`를 더했더니 진한 노란빛이라, `pastel`(채도 0.62·흰색 12%·대비 0.92, 조정값 `CG_*`)로 파스텔에 맞췄다.
- **가게 장식 5장**(512×512 투명 + 바닥 그림자): `prop_gift_friend`(토끼 인형), `prop_gift_dokkaebi`(파란 도깨비불 등롱), `prop_showcase_1`(유리문 진열장), `prop_special_birthday`(생일 케이크), `prop_custom_lamp`(놋쇠 등잔).
- **새 가게 장식 6장 (2026-11-27 확정, `12-content-list.md` 장식 절)** — 같은 규격(512×512 투명 + 바닥 그림자), `art-source/export/<파일>.png`: `prop_showcase_2`(조명 단 진열장 — 유리문 진열장에 작은 노란 전구 줄과 놋쇠 손잡이를 더한 것); `prop_showcase_3`(자개 진열장 — 자개 무늬 나무 틀의 큰 진열장, 유리 선반 3단); `prop_special_seollal`(설날 복주머니 — 벽에 거는 빨강·금색 복주머니 세 개와 매듭); `prop_special_festival`(가을 축제 깃발 — 골목 축제 삼각 깃발 줄(주황·노랑·초록)); `prop_custom_windchime`(처마 풍경 — 작은 놋쇠 풍경, 물고기 모양 추에 붉은 끈); `prop_custom_clock`(골동품 괘종시계 — 나무 괘종시계, 진자가 보이는 유리문). 그림이 없는 동안은 화면에 이름 상자로 보인다. 2026-11-28 6장 모두 들어옴(`Assets/Art/Screens/`).
- **딸의 방 소품 7장** `prop_room_<능력치 id>`: intellect(책), stamina(줄넘기·운동화), social(친구 사진 액자), appraisal(돋보기). 아직 능력치표에 없는 능력치도 id가 정해졌다(2026-11-21 사용자 확정, `03` ‘능력치 id’): 감성 `sensitivity`(이젤, 그림 세션 파일 이름 `sensibility`에서 바꿔 넣음), 손재주 `dexterity`(공구함), 영감 `inspiration`(부적). 능력치 데이터는 콘텐츠 작업 때 넣는다.
- 한 번에 잘 안 나온 것: 감정 도구는 놋쇠 원판을 먼저 놓고(prop-shelf 덩어리) 다시 그림. 이젤은 흰 캔버스가 흰 바탕과 함께 지워져 파란빛 캔버스로. 친구 사진은 뒤 판을 지우고 액자에 이어진 부분만 남김. 토끼 인형 옆 작은 토끼 지움.
- 남은 그림: 진열장 2·3단계, 가게 외관, 손님 선물 7명분.
- **가게 외관 삼면도(2026-12-10, 사용자 요청 “매번 달라지는 걸 피하려고 삼면도부터”, 같은 날 “실제 아이 기준으로 더 커야”로 다시 그림)**: `art-source/export/shop/shop_sheet_views.png`(정면·오른쪽 옆면·3/4, 2304×960, 1m = 84px, 땅 y=900), 만드는 도구 `tools/comfy_shop_sheet.py`(밑그림을 미터 단위로 그림). 처음 판(문이 처마까지 닿는 작은 매대 모양)은 `shop_sheet_views_v1_small.png`로 남겼다. 외관이 나오는 그림은 이 시트의 정면·3/4을 실제 크기 비율로 잘라 구도 가이드에 붙여 그린다(`tools/comfy_title_concepts.py`). **실제 크기(2026-12-10 확정, `04` 240)**: 앞 폭 약 7.2m, 툇마루 0.3m, 미닫이문 높이 2m(폭 3.6m), 간판 띠 2.45~2.9m, 처마 3.2m, 용마루 5m, 가게 깊이 4.5m + 살림채 4.5m(처마 2.7m). 9세 딸 키 1.3m는 문 높이의 2/3쯤이라, 아이가 문 앞에 서면 문과 처마가 머리 위로 한참 높게 보여야 한다. 정한 모양(2026-12-10 확정): 단층, 용마루는 정면과 나란하고 양옆은 세모 박공, 위 회벽·아래 세로 나무 판, 가운데 미닫이문(위 창살 창호지, 아래 나무)과 양옆 창, 문 위 가로 띠가 간판 자리(글자는 게임이 씀), 처마 밑 둥근 종이 등 2개, 앞 툇마루, 오른쪽 옆벽 큰 창과 박공 둥근 창, 뒤에 낮은 살림채(출입문은 살림채 옆), 오른쪽 뒤 단풍나무. 색: 지붕 `#4A453F` · 회벽 `#D4C8B3` · 아래 나무 판 `#7A4710` · 기둥·문틀 `#784A0D` · 종이 등 `#FDFAD4` · 툇마루 `#4B2E00`.
- **타이틀 그림 4장, 서로 다른 장면(2026-12-10, 사용자 요청 “서로 다른 컨셉으로 4개”)**: `art-source/export/title/cg_title_<front|counter|night|snow>.png`(1920×1080), 만드는 도구 `tools/comfy_title_concepts.py`. **지금(12-11 6차, 사용자 확정)**: front=봄 저녁 벚꽃 강변길(허리에 손, 검은 고양이), counter=여름 저녁 가게 안 카운터 뒤(두 손으로 카운터를 짚고 손님을 정면으로, 앞치마, 실내는 `bg_shop_dusk`), night=가을 밤 단풍 공원 돌길(손등불 고리를 쥐고 손님맞이, 딸에게만 보이는 도깨비불·여우 정령), snow=겨울 아침 첫눈 숲길(빗자루 옆에 선 딸과 눈사람). 처음(12-10) 장면은 넷 다 가게 앞·안이었고, 아래가 바뀐 경위다. **2026-12-11 다시 그림(사용자: “로비 그림 퀄리티가 이전보다 너무 떨어짐”)**: 삼면도 정면을 그대로 붙이고 0.64만 다시 그리게 했더니 도면처럼 납작하고 빛이 고르게 남았다. 그래서 예전 키 아트처럼 골목 원근 밑그림을 코드로 새로 그리고(가게는 삼면도 치수·색으로 3/4 원근, 딸은 앞쪽에 화면 높이의 2/5 이상), 다시 그리는 정도를 0.8로 올렸으며, ‘흐린 파스텔·낮은 대비’ 같은 색 누르는 말을 뺐다. 대신 가게 세부(창살 수·옆벽)는 삼면도와 조금씩 다르다. 얼굴 둘레 4배 다시 그리기는 눈이 작아지고 코끝이 붉어져 기본에서 뺐다. 12-10판 3장은 `art-source/export/title/v1_1210/`에 남겼다. **같은 날 2차(사용자: 건물이 너무 다름, 봄·가을 딸 비율 어색, 가을 딸이 너무 큼, 여름은 웃으며 들어오는 손님을 정면으로)**: 다 그린 그림에서 딸(과 정령·눈사람)을 오려 두고(rembg), 가게 자리에 삼면도 정면을 실제 비율로 얹은 뒤 그 둘레만 윤곽선(Canny)으로 모양을 붙잡고 다시 그려 빛·계절을 입힌 다음 오려 둔 것을 다시 얹는다(`comfy_title_concepts.py shop`). 그래서 4장 모두 가게 정면은 삼면도와 같다. 딸 밑그림은 머리 0.185·어깨 반폭 0.11(키 대비)로 줄였고, 가을 딸은 전신 440px(밑그림 기준)로 작게 했다. **3차(사용자: 가을도 여름처럼 표정이 굳어 있음)**: 가을도 허리에 손·턱을 든 자세를 빼고 ‘밝게 웃으며 고개를 바로 들고 들어오는 손님을 정면으로 봄’으로 바꿔 다시 그렸다(시드 61, 손을 흔드는 딸 머리 위에 등불이 떠 있음). **4차·5차(사용자: “봄·가을·겨울 가게 모양은 같은데 배경이 너무 달라졌다” → “가게가 없는 다른 배경으로 바꾸자”)**: 봄·가을·겨울은 가게가 나오지 않는다. 확인받은 딸(과 고양이·여우 정령·눈사람·빗자루)을 그대로 오려 두고(rembg, 검은 고양이 머리는 어두운 픽셀로 보탬), 사람 없는 계절 배경을 따로 그린 뒤(`comfy_title_concepts.py bg`, 딸 LoRA를 걸어 화풍을 맞춤) 같은 자리에 얹고 발밑 그림자를 깐 다음, 그림 전체를 0.25로 한 번 다시 그려 빛을 맞추고 딸을 다시 얹는다(`rebg`). 배경: 봄 저녁=벚꽃 강변 돌길(배경 시드 7, 3번에서 길 가운데 노란 선을 지운 것), 가을 밤=단풍 공원 돌길과 등불(1), 겨울 아침=눈 덮인 숲길(5, 청록으로 뜨는 눈빛을 채도 0.55·따뜻한 색 곱하기로 보정). 새 배경 문구·보정값은 `REBG`·`BG_GRADE`·`REBG_HARM`([조정값]). **6차(사용자: “배경 위에 캐릭터를 올려놓은 듯 어색함”, “가을 등불이 손이 아니라 하늘의 선에 매달려 있음”)**: 5차는 딸을 원래 픽셀 그대로 다시 얹어 딸만 옛 빛·선 굵기를 지닌 채 떠 보였다. 그래서 ① 딸 색을 장면 빛(노을·등불·아침 햇빛) 쪽으로 옮기고 ② 가장자리에 배경 빛을 번지게 한 뒤 ③ 딸까지 포함해 그림 전체를 윤곽선(Canny)으로 모양을 붙잡고 0.45로 다시 그려 빛·선·질감을 하나로 만들고 ④ 확인받은 얼굴만 원래대로 되돌린다(`comfy_title_concepts.py blend`). 봄 고양이는 다시 그리면 족제비·개처럼 바뀌어 그 칸은 다시 그리지 않는다. 가을은 배경의 매달린 등불과 줄을 지우고(줄 자리는 옆 하늘을 옮겨 붙임), 등불을 0.8배로 줄여 고리가 딸 손에 오게 옮긴 뒤 손만 고리를 쥔 주먹으로 다시 그렸다(손 시드 1). 값은 `BLEND_TINT`·`BLEND_LIGHT`·`BLEND_DN`·`BLEND_CN`·`PROTECT`·`FACE`·`LANTERN`([조정값]). 겨울 빗자루 자루는 다시 그리며 은색 막대로, 가을 신발은 검은 끈 구두로, 눈사람은 당근 코로 조금 바뀌었다. 5차판은 `art-source/backup/title_v5_rebg/`에 남겼다. 여름은 가게 안 카운터라 그대로다. 그래서 위 2차의 ‘4장 모두 가게 정면은 삼면도와 같다’는 더 이상 맞지 않는다. 4차에 해 본 ‘뒤를 흐리게(`bokeh`)’판은 쓰지 않는다. 삼면도를 붙인 판은 `art-source/screens/tcon_<장면>_<시드>_shop.png`에 남아 있다. 오른쪽 1/4(로비 칠판 메뉴)·왼쪽 위(제목 판)에는 중요한 것을 두지 않는다. 같은 날 먼저 만든 ‘같은 가게 앞 계절 4장’(`cg_title_<spring…winter>`, `tools/comfy_title_rotation.py`)은 가게가 아이보다 작게 그려져 쓰지 않는다. 돌려쓰는 규칙은 `04` 236~238.

### 이벤트 그림·스케줄 카드·실행 컷 (2026-11-24, 사용자 선택)

- **이벤트 그림 4장**: `cg_birthday`, `cg_festival`, `cg_age_teen`, `cg_age_young`(1920×1080, 모두 2안, 시드 22, pastel 손질). 이벤트표 `cg` 이름 그대로 `Assets/Art/Screens/`.
- **방향(사용자 확정)**: 스케줄 카드 = 사람 없는 물건 정물(300×280), 실행 컷 = 유년기 딸이 그 일을 하는 장면(1920×1080, pastel 손질).
- **카드·컷 10장씩**: `card_<활동>`·`cut_<활동>` — study, exercise, display, serve, rest, park, delegate, help_halmeoni, help_friend, help_dokkaebi(카드 시드 1). 시장 일손(market_help)까지 프로토타입 활동 11개의 카드·컷이 모두 있다. 쉼 컷은 긴소매 잠옷 + 담요.
- **두 사람 컷**(손님 응대, 할머니·윤서·두두리 돕기): 한 문구로 그리면 손님 특징(토끼 귀·뿔·안경)이 딸에게도 붙어서, `tools/comfy_duo_cut.py`로 그린다: 사람 없는 배경을 그리고, 확정된 딸(유년기 봄 평상복 스탠딩)과 손님 `base` 그림을 왼쪽·오른쪽에 붙인 뒤 0.42(할머니와 함께는 0.32)만 다시 그려 어우러지게 한다. 인물은 서 있는 자세 그대로라 동작은 적다.
- **두 사람 컷 다시 그림 (2026-11-24, 사용자 요청 ‘서로 떨어져 있어 상호작용하는 느낌이 없다’)**: `cut_serve`·`cut_help_halmeoni`·`cut_help_friend`·`cut_help_dokkaebi`를 바꿨다. `tools/comfy_duo_pose.py`: 코드로 그린 두 사람 자세 뼈대(OpenPose: 건네기·손잡고 걷기·손뼉)로 장면을 그리고, 딸 자리와 손님 자리를 각자 문구로 한 번 더 다듬는다. 응대·할머니는 2안. 윤서는 둘 다 원본 디자인에서 바뀌어 원본 문구(딸 단발·노란 가디건·하늘색 치마·귀 없음 / 윤서 흰 토끼 머리·연노랑 후드·하늘색 긴 바지·책가방)로 0.72 다시 다듬음. 두두리는 2안(이마의 작은 뿔은 원래 디자인) + 파란 도깨비불을 코드로 더함(몸 전체를 다시 다듬으면 여자 모습이 됨).
- **가게 증축·출품 준비 그림 (2026-11-24)**: `prop_custom_extension`(나무 아치 문 + 등나무 꽃 + 작은 등), `prop_item_item_festival_prep`(리본·장미가 담긴 바구니 + 붓). 512×512 투명 + 바닥 그림자.
- ComfyUI가 꺼져 있으면 생성 스크립트가 조용히 실패하니, 먼저 http://127.0.0.1:8188/queue 가 열리는지 확인한다.

### 확정 시드

| 캐릭터 | 시드 | 파일 | 비고 |
| --- | --- | --- | --- |
| 딸 유년기 | 303 | `art-source/concepts/msh_d303_p3_00001_.png` | 화풍·색감 기준 |
| 복순 할머니 | 1001 | `art-source/concepts/msh_halmeoni_1001.png` | 장바구니 하나, 갈색 구두(2026-11-04 확정) |
| 윤서 | 1002 | `art-source/concepts/msh_friend2_1002.png` | 수정본 프롬프트. 색이 가장 연함(2026-11-04 확정) |
| 두두리 | 1002 | `art-source/concepts/msh_dokkaebi2_1002.png` | 수정본 프롬프트. 방울 꾸러미가 거의 안 보여 스탠딩 단계에서 보강 필요(2026-11-04 확정) |

### 워크플로 파일

확정 시드 그림을 ComfyUI 화면에서 그대로 다시 만들 수 있는 워크플로다. 모델·LoRA·프롬프트·시드·설정이 모두 들어 있고, 시드는 실행해도 바뀌지 않게 `fixed`로 두었다.

| 캐릭터 | 화면용(ComfyUI에서 열기) | 스크립트·API용 |
| --- | --- | --- |
| 딸 유년기 | `신비한가게_딸_유년기_303.json` | `daughter_child_303_api.json` |
| 복순 할머니 | `신비한가게_복순할머니_1001.json` | `halmeoni_1001_api.json` |
| 윤서 | `신비한가게_윤서_1002.json` | `friend_1002_api.json` |
| 두두리 | `신비한가게_두두리_1002.json` | `dokkaebi_1002_api.json` |

- 위치: `art-source/workflows/`. 화면용 파일은 ComfyUI의 워크플로 목록(`ComfyUI/user/default/workflows/`)에도 넣어 두었으므로, ComfyUI 왼쪽 "워크플로" 메뉴에서 바로 열 수 있다. 다른 PC에서는 파일을 ComfyUI 화면에 끌어다 놓으면 된다.
- 프롬프트 노드는 제목이 "긍정 프롬프트", "제외 프롬프트"로 붙어 있다. 의상·표정을 바꿔 보려면 긍정 프롬프트만 고치고 실행(Queue)한다. 같은 시드에서 일부만 바꾸면 전체 구도가 크게 달라질 수 있다.
- 다시 만든 그림은 원본과 눈으로는 같지만 픽셀 단위로 아주 조금 다르다(평균 차이 1/255 미만, 그래픽카드 연산 차이). 2026-11-04 복순 할머니로 확인.
**딸 제작 워크플로** (나이대마다 3개, 유년기·사춘기·청년기)

| 워크플로(화면용) | 하는 일 | 스크립트 | 재현 정도 |
| --- | --- | --- | --- |
| `신비한가게_딸_<나이대>_평상복기본.json` | **체형을 잡는 기본 스탠딩(권장).** 가이드 관절 위치로 그린 포즈 뼈대(강도 0.9, 앞 80%)와 가이드 윤곽(강도 0.3, 앞 35%)을 함께 넣어, 무지 긴소매 티셔츠 + 슬림 청바지 차림으로 만든다 | `comfy_posed.py` | 시드 303. 결과 `art-source/concepts/daughter_<나이대>_posed_303.png`, 가이드 겹친 비교 `daughter_posed_fit_sheet.png` |
| `신비한가게_딸_<나이대>_체형가이드.json` | 체형 가이드 윤곽을 ControlNet(강도 0.9, 앞 75%)에 넣어 스탠딩을 새로 만든다 | `comfy_guided.py` | 템플릿. 예전 시안(`daughter_<나이대>_guided_fit.png`)의 시드·프롬프트 기록이 남아 있지 않아, 시드 303과 위 딸 프롬프트(평상복)로 채웠다. **사춘기에서 납작한 색 덩어리가 나와 쓰지 않는다**(아래 참고) |

- **평상복 기본을 만든 이유(2026-11-04)**: 체형가이드 워크플로(윤곽만 강하게)를 사춘기로 돌리니, 가이드의 딱딱한 모양(직선 몸통, 허리 틈)을 그대로 따라 사람이 아닌 납작한 색 덩어리가 나왔다. 그래서 관절 위치는 **포즈 뼈대**로 잡고, 윤곽은 머리 크기·몸 폭만 알려 주도록 약하게 넣었다. 세 나이대 모두 머리·어깨·손목·다리·발이 가이드 윤곽과 맞았다.
- 포즈 뼈대는 `python tools/make_pose_guide.py`로 그린다(`art-source/guides/daughter_<나이대>_pose.png`). 관절 좌표는 `make_body_guide.py`의 AGES 표와 같은 계산이라, 표를 고치면 두 스크립트를 다시 돌리면 된다. AI가 그리는 것이 아니라 코드로 그린 선이다.
- 체형이 드러나야 하므로 의상은 슬림한 평범한 옷으로 정했다. 헐렁한 바지는 다리 모양을 가려서(1차 시험) 제외 프롬프트에 `baggy pants, wide pants`를 넣었다. 딸은 세 나이대 모두 미성년이므로 맨몸·속옷·몸에 달라붙는 옷(`bodysuit, leggings`)은 만들지 않는다(위 "레이어 구조"의 확정 사항).
- 강도 값은 `comfy_posed.py` 맨 위 `[조정값]` 줄에서 고친다. 의상을 바꿔 보려면 다섯 번째 값에 의상 프롬프트를 준다.
- **청년기는 어른스러운 인상 프롬프트를 쓴다(2026-11-04)**: 키는 가이드(160cm)와 맞았지만 둥근 얼굴·통통한 체격 때문에 작고 어려 보였다. 키 규격은 그대로 두고 캐릭터 프롬프트를 `1girl, solo, young woman, (mature:1.2), slender, long legs, small face, adult proportions, long hair, low ponytail, light brown hair, hair clip, calm soft smile`로, 추가 제외(`--neg`)를 `child, loli, round face, chubby, short stature, big head`로 바꿨다. 예전 결과는 `daughter_young_posed_303_old.png`. 시드 305는 얼굴이 가장 어른스럽지만 소매가 반소매로 나왔다.
- 남은 문제: 긴소매로 적어도 반소매로 나오는 시드가 있다(304·305). 배경이 아주 옅은 크림색으로 나오는 시드가 있다.
| `신비한가게_딸_<나이대>_의상입히기.json` | 프리셋에서 마스크 영역(목~발끝)만 다시 그려 옷을 입힌다(denoise 0.8, ControlNet 강도 0.8) | `comfy_outfit.py` | 정확. 최종 확인본(`daughter_<나이대>_same_outfit11.png`, 시드 11, 하늘색 무릎 치마)과 같은 설정 |

- 2026-11-04 확인: 유년기 의상입히기를 화면에서 다시 실행하니 최종 확인본과 픽셀까지 같았다. 유년기 체형가이드 템플릿은 예전 시안과 거의 같은 아이·옷으로 나왔지만, 치마가 무릎 위로 짧게 나왔다(프롬프트만으로 길이가 안 지켜지는 문제. 그래서 옷은 의상입히기로 만든다).
- 같은 이름의 API용 파일은 `daughter_<나이대>_guided_api.json`, `daughter_<나이대>_outfit_api.json`.
- 입력 그림은 `art-source/workflows/inputs/`에 모아 두었다(ComfyUI `input` 폴더에도 이미 있음). 다른 PC에서는 이 그림을 ComfyUI `input` 폴더에 넣은 뒤 연다. 노드 제목에 "(입력)"이 붙은 것이 입력 그림이다.
- **워크플로만으로는 최종 그림이 아니다.** 두 스크립트는 ComfyUI 앞뒤로 파이썬 처리를 한다. 워크플로는 가운데 "AI로 그리는" 부분만 담는다.
  - 앞 처리: 인형 주변 자르기(832 × 1216 비율), 의상입히기는 치마 색 블로킹·치마 윤곽 그리기·마스크 넓히기. 그래서 입력 그림은 스크립트가 만든 중간 파일(`_crop`, `_in`, `_mask`, `_control`)이다.
  - 뒤 처리: 공통 캔버스(1200 × 2400, 바닥선 기준)에 되돌려 넣기. 의상입히기는 마스크 밖을 원본 픽셀로 되돌리고, 목 색을 얼굴에 맞추고, 머리 레이어를 다시 얹는다.
  - 그래서 게임용 그림을 만들 때는 스크립트를 쓴다. 워크플로는 ComfyUI 화면에서 프롬프트·시드·강도를 바꿔 보며 시험할 때 쓴다. 마음에 드는 값을 찾으면 그 값으로 스크립트를 실행한다.
- 의상입히기 워크플로에서 옷만 바꿔 볼 때는 "긍정 프롬프트(의상)"의 마지막 의상 부분만 고친다. 입력 그림에 하늘색 치마가 미리 칠해져 있으므로, 치마가 아닌 옷이나 다른 색을 시험하려면 스크립트로 새 입력 그림을 만든다(`skirt` 값 없이 실행하면 색 블로킹 없음).

- 새 캐릭터의 API용 파일은 `comfy_gen.py`에 `--save <파일.json>`을 붙이면 생성하지 않고 파일로만 저장된다. 화면용으로 바꾸려면 API용 파일을 ComfyUI 화면에 끌어다 놓고 "워크플로 → 저장"한다(이때 KSampler의 `control after generate`를 `fixed`로 바꾼다).

## 게임이 그림을 찾는 순서 (M9, 2026-11-13)

그림 파일은 `Assets/Art/Characters/`(캐릭터)와 `Assets/Art/Screens/`(배경·창밖·소품)에 넣고, Unity 메뉴 `신비한 가게 → 플레이 장면 다시 만들기`를 누르면 그림 목록에 모인다. 게임은 파일 이름으로 찾고, 없으면 그 자리에 상자를 그린다.

- **딸**: 아래 다섯 장이 모두 있으면 아래부터 겹쳐 그린다 — `daughter_<나이대>_hairback`, `daughter_<나이대>_body`, 입은 옷(복장표 `image`, 예 `daughter_child_outfit_casual_spring`), `daughter_<나이대>_face_<표정>`, `daughter_<나이대>_hairfront`. 하나라도 없으면 한 장짜리 스탠딩을 찾는다: 옷 그림 이름의 `outfit`을 `stand`로 바꾼 이름(`daughter_child_stand_casual_spring`) → (평상복이면) `wardrobe.seasonVariant`의 계절(`..._casual_winter`) → `daughter_<나이대>_stand_casual`.
- **표정**: 장면이 정한 표정, 없으면 피로가 기준 이상이면 `tired`, 아니면 기분(`presentation.faces`).
- **표정 조각 얹기 (2026-11-20)**: 레이어가 다 없어 한 장짜리 스탠딩을 쓸 때도, 그 나이대 표정 조각 `daughter_<나이대>_face_<표정>`이 있으면 스탠딩 위에 겹쳐 그린다. 표정 조각은 스탠딩과 같은 1200×2400 투명 캔버스에 얼굴 타원만 그린 그림이다. 유년기 9종(normal·smile·joy·surprise·sad·angry·shy·worry·tired)이 들어가 있고, 유년기 옷 그림 어디에나 얹힌다. sad·worry는 2안으로 확정(2026-11-20).

### 표정·색 손질 도구 (2026-11-20, 이미지 세션 인계)

- **표정**: `tools/comfy_face.py <나이대> <바탕> <시드>` — 얼굴 둘레를 3배 확대해 앞머리 아래~턱선 위 타원만 다시 그린다(denoise 0.78, 표정 태그 가중치 1.3). 0.62는 표정이 거의 안 바뀌고, 턱까지 그리면 목과 끊긴다. joy는 `sparkling eyes` 대신 `happy eyes`(별 눈 방지).
- **색 손질**: `tools/comfy_touchup.py` — 색만 코드로 바꾼다(AI로 다시 그리지 않음).
  - `skirt <그림> "#8fa3bf" <출력>`: 회색 치마를 지정색으로, 명암 유지. 교복 치마는 회청색 `#8FA3BF`(2026-11-20 사용자 선택).
  - `hairtip`: 색조 65~150도·채도 0.08~0.34만 머리색으로 바꾼다. 45도부터 잡으면 노란 가디건까지, 채도 제한이 없으면 초록 앞치마까지 바뀐다. 청년기 그림의 머리끝 초록빛 손질본은 `art-source/base/touchup/<원본이름>_tip.png`.
  - `degreen`: 초록 얼룩 지우기(유년기 겨울 평상복 무릎에 쓸 예정).
- **유년기 계절 평상복 (2026-11-20 사용자 선택)**: 봄 `daughter_child_spring_302`, 여름 `daughter_child_summer_402`, 가을 `daughter_child_autumn_401`, 겨울 `daughter_child_winter_402`(무릎 손질본).
- **세 나이대 계절 평상복 (2026-11-20 오후)**: `daughter_<child|teen|young>_stand_casual_<계절>` 12장을 1200×2400 공통 캔버스(투명, 발끝 바닥선 2300, 키 사춘기 152cm·청년기 160cm)로 게임에 넣었다. 디자인은 세 나이대가 같다: 봄 노란 가디건 + 하늘색 치마, 여름 흰 블라우스 + 연민트 주름치마, 가을 베이지 가디건 + 올리브 체크 치마, 겨울 크림 꽈배기 니트 + 베이지 바지. 사춘기·청년기는 머리 둘레에 흰 테가 조금 남은 곳이 있고, 사춘기 목·어깨 그늘이 주황빛이다(기준 그림 방식 그대로, 다음 손질 대상).
  - 만든 방법: `comfy_ref_draw.py`(뼈대·깊이) 시드 91. 겨울 바지는 길이 옵션 `pants`(깊이 그림에 치마 덩어리를 넣지 않음). 청년기 봄은 긴 가디건 때문에 치마가 계속 무릎 위로 짧게 나와(시드 91~96, 미성년 규칙에 어긋나 모두 지움) 시드 97의 치마 자리를 하늘색으로 칠하고 그 자리만 다시 그렸다(`comfy_touchup.py lengthen`, 다리를 옷으로 덮는 방향만). 가을 체크가 형광 연두라 `calm`(채도 ×0.5). 공통 캔버스는 `comfy_touchup.py canvas`.
  - 유년기 겨울 바지 무릎 얼룩은 초록이 아니라 같은 베이지가 어두워진 둥근 그늘이었다 → `comfy_touchup.py lift`(같은 색조·밝기 0.6~0.82 픽셀을 옷 밝기로).
- **사춘기·청년기 표정 (2026-11-20 저녁, 사용자 확인)**: `daughter_<teen|young>_face_<표정>` 각 9종(유년기와 같은 목록, sad·worry는 2안 태그)을 게임에 넣었다. 만든 방법: `comfy_face.py <teen|young> art-source/export/daughter_<나이대>_stand_casual_spring.png 7`. 얼굴 자리(AREA·FACE)를 나이대별로 둔다: 사춘기 얼굴 타원 가로 462~648 × 세로 670~820, 청년기 488~688 × 550~680. 눈 색 프롬프트·제외도 나이대별(사춘기 연두, 청년기 청록).
- **평상복 머리 위치 맞춤 (2026-11-20 저녁)**: 사춘기·청년기 평상복 8장을 다시 내보냈다. 이전 판은 옷마다 윤곽 폭으로 가운데를 맞춰 머리가 2~9px씩 옆으로 밀렸다. 지금은 같은 나이대의 모든 옷에 봄 그림의 배율·위치를 그대로 써서 머리 위치가 같다(얼굴 조각이 모든 옷에 맞음). 도구: `comfy_touchup.py canvas <그림> <나이대> <출력> <기준 그림>`.
- **표정 sad·worry 2안 (2026-11-20 사용자 선택)**: sad `(sad:1.2), (teary eyes:1.3), tears, downcast eyes, frown` / worry `worried, (furrowed brow:1.3), looking to the side, nervous, small sweat drop`. 1차본은 `art-source/base/..._v1`로 남김.
- **교복 치마 회청색 손질본**: `art-source/base/touchup/daughter_<teen|young>_dschool_<계절>_6x_skirt.png`(832×1216, 공통 캔버스 전). 복장표에 사춘기·청년기 교복이 없어 아직 게임에 넣지 않았다.
- **카드·컷·소품 낱장**: `tools/comfy_misc_art.py`(card·cut·prop 후보, `finish`로 규격 맞춤). 규격(카드·컷은 2026-11-20 사용자 확정, 소품은 기존 진열 소품과 같음): 스케줄 카드 그림 `card_<활동>` 300×280(카드 그림 자리 150×140의 2배), 활동 컷 `cut_<활동>` 1920×1080(실행 연출 화면 전체), 진열 소품 `prop_<id>` 512×512 투명 + 바닥 그림자. 첫 세 장: `card_market_help`(사과 바구니 좌판), `cut_market_help`(사춘기 딸이 앞치마 차림으로 사과 정리), `prop_trophy_festival`(빨간 리본 금 트로피 = 금상. 은상은 `prop_trophy_festival_silver`로 따로, 2026-11-20 사용자 결정. 은 트로피는 금 트로피에서 색만 바꿔 만든다: 금빛 → 은색, 빨간 리본 → 파란 리본, `tools/comfy_misc_art.py silver <금> <은>`, 조정값 GOLD_HUE·SILVER_SAT·SILVER_VAL·RIBBON_HUE. 따로 그리면 모양이 달라지고 받침에 가짜 글자가 생겨 쓰지 않음). 스케줄 카드와 실행 연출은 그림이 있으면 그리고, 없으면 지금처럼 이름 상자를 그린다.
- **가게**: 창밖 `win_<계절>_day`(창 자리 아래), 가게 안 `bg_shop_day`. 저녁 시간대 실행 연출(컷 그림이 없을 때)은 `bg_shop_dusk`·`win_<계절>_dusk`(없으면 낮 그림)(있으면 선반·기둥·계산대 상자를 그리지 않음), 장식은 장식표 `image`. 간판 별·키 재기 표시·색 보정·날리는 효과는 코드로 그린다.
- **딸의 방**: `bg_room_<나이대>`, 소품 `prop_room_<가장 높은 능력치 id>`.
- **시장 물건**: 의상은 복장표 `image`, 가게 꾸미기는 장식표 `image`, 그 밖은 `prop_item_<아이템 id>`.

## 화면 원화: 배경·창밖·소품 (2026-11-11, 예전 `10-screen-art-guide.md`를 합침)

원본: https://claude.ai/artifact/9SEAjshXjKoQTMgj2VNtdb. 딸·손님 캐릭터 규격과 ComfyUI 설정은 위 내용이 기준이고, 여기는 **화면 배경·창밖 풍경·진열 소품**과 메인 화면 첫 시험을 다룬다. 화면 배치는 `08-ui.md`, 구도 가이드는 `art-source/guides/screen-layout/`(구도 가이드 4장, 배치 기준 1장)에 있다.

### 첫 시험 범위

메인 화면 ‘1년차 봄 · 유년기’ 1장만 만든다. `docs/ui-mockups/16_봄_1년차_유년기.png`와 같은 구도로 배경·창밖·딸·소품을 따로 뽑아 겹쳐 보고, 그림 중심 화면이 맞는 방향인지 판단한다.

- 만들 것: 가게 안 배경 1(봄·낮, 창 유리는 비움), 창밖 봄 풍경 1, 딸 유년기 봄 평상복 1(위 방식), 소품 2(봄 꽃병, 손님 선물 화분)
- 성공 기준: UI를 얹어도 딸 얼굴과 창밖이 가려지지 않는다 · 레이어를 바꿔 끼워도 경계가 티 나지 않는다 · 시안보다 분위기가 따뜻하고 정돈돼 보인다
- 하지 않을 것: 다른 계절, 사춘기·청년기, 손님 캐릭터

### 화면 레이어

기준 화면 1920×1080. 한 장을 통째로 그리지 않고 6개 레이어를 겹친다. 계절·성장 변화는 레이어를 바꿔 끼워 처리한다.

| 순서(아래부터) | 레이어 | 담길 것 | 바뀌는 조건 | 크기 |
| --- | --- | --- | --- | --- |
| 1 | 창밖 풍경 | 하늘·나무·언덕 | 계절, 시간대 | 창 영역보다 사방 10% 크게 |
| 2 | 가게 안 배경 | 벽·바닥·선반·계산대·키 재기 기둥·창틀(창 유리는 투명) | 낮/저녁, 평판 단계 | 1920×1080 |
| 3 | 진열 소품 | 계절 상품, 손님 선물 | 계절, 손님 친밀도 | 개별 투명 PNG, 512px |
| 4 | 딸 스탠딩 | 베이스 + 의상 + 얼굴 | 성장 단계, 계절, 표정 | 위 공통 규격 |
| 5 | 효과 | 꽃잎·빛·낙엽·눈, 색 보정, 키 재기 표시 | 계절, 시간대, 나이 | 코드(그림 없음) |
| 6 | UI | 상태 표시, 메뉴 줄, 큰 버튼, 말풍선 | — | — |

UI가 덮는 자리(1920×1080 기준, 중요한 그림을 두지 않는다): 위쪽 띠 높이 84px, 아래 왼쪽 880×150px(메뉴 아이콘 줄), 아래 오른쪽 400×150px(‘스케줄 짜기’ 버튼), 딸 얼굴 오른쪽 위(말풍선 자리).

딸 위치·크기는 `04-roadmap.md`의 확정 기본안(머리 약 110/85/70px, 무릎 위쯤 잘림)을 따른다. `art-source/guides/screen-layout/placement.png`의 점선 위치(머리 37/27/19%)는 시안 기준이라 다르므로 구도 참고로만 쓴다(2026-11-11 확정).

### 화풍 기준 (화면 배경)

위 공통 화풍을 따르고, 화면 배경은 아래를 더한다.

- 선: 검정 대신 진한 갈색(#5A3E33) 외곽선. 인물 선이 배경 선보다 조금 굵게.
- 명암: 셀 셰이딩 2단 + 부드러운 하이라이트 하나. 그라데이션은 하늘과 빛에만.
- 색: 벽 #EADCC0, 나무 #8A6A3E, 강조 주황 #E0A04A, 저녁 남색 #5B6FA8. 배경은 인물보다 채도를 낮추고 디테일을 줄여 딸이 먼저 보이게 한다.
- 빛: 주광원은 오른쪽 위 창. 낮은 따뜻한 햇빛, 저녁은 창밖 주황→남색에 실내등이 켜진 상태.
- 고정할 것: 같은 체크포인트·화풍 LoRA·샘플러 설정. 화풍 기준 이미지 1장을 IP-Adapter(강도 0.3~0.5)로 넣는다.

### 배경 만들기

가게 안 배경은 **낮 1장 + 저녁 1장**만 그린다. 계절은 창밖 풍경·소품·색 보정으로 바꾼다.

1. **생성**: SDXL 애니메이션 계열 체크포인트, 1344×768. `art-source/guides/screen-layout/layout_spring.png`를 ControlNet(Lineart 또는 Canny, 강도 0.5~0.6, 적용 구간 0~0.6)에 넣어 선반·기둥·창·계산대 위치를 고정한다. 4~8장 뽑아 1장 고른다.
2. **크게**: 2배 업스케일(2688×1536) 후 1920×1080으로 맞춰 자른다.
3. **창 비우기**: 창 유리 영역을 마스크로 지워 투명하게. 창밖은 따로 그린 풍경을 아래에 깐다.
4. **선반 비우기**: 맨 윗칸·가운데칸은 비워 둔다(계절 상품·손님 선물 자리). 아랫칸 책·항아리는 배경에 그린다.
5. **저녁**: 낮 배경을 img2img(denoise 0.35~0.45)로 ‘저녁, 실내등 켜짐’으로 다시 돌린다.
6. **창밖 풍경**: 1024×768로 따로. 계절 4종 × 낮·저녁 = 8장.

가게 안 프롬프트

```
no humans, interior of a small cozy antique shop, wooden wall shelves on the left, empty top shelf, books and jars on the bottom shelf, tall wooden pillar, large window on the right wall, wooden counter on the right, warm afternoon sunlight from the window, soft cel shading, brown outlines, muted warm palette, visual novel background, eye level, wide shot
```

네거티브

```
people, character, text, letters, watermark, signature, lowres, blurry, cluttered, oversaturated, dark
```

창밖 풍경(봄·낮)

```
no humans, scenery, spring, cherry blossom tree, gentle green hills, clear blue sky, small town rooftops in the distance, soft cel shading, brown outlines, muted warm palette
```

다른 계절은 앞부분만 바꾼다: 여름 `summer, lush green tree, bright sun, white clouds` · 가을 `autumn, red and orange maple tree, golden field` · 겨울 `winter, snow covered hills, bare tree, snowy rooftops, light snowfall`.

### 소품 만들기

하나씩 512×512로 뽑아 투명 PNG로 만들고, 선반 칸 높이의 60~80% 크기로 올린다. 시점은 모두 ‘정면, 살짝 위에서’.

| 종류 | 수량 | 예시 | 첫 시험 |
| --- | --- | --- | --- |
| 계절 상품 | 4 | 봄 꽃병 · 여름 풍경과 부채 · 가을 감 바구니 · 겨울 털장갑 | 봄 꽃병 |
| 손님 선물 | 10 | 손님마다 1개(화분, 등불, 찻잔 등) | 화분 1개 |
| 방 소품 | 7 | 책장 · 이젤 · 작업대 · 감정 도구 · 부적과 풍경 · 운동 도구 · 친구 사진 | — |

```
<object>, single object, centered, front view slightly from above, no humans, simple white background, soft cel shading, brown outlines, muted warm palette, game item
```

예: `small glass vase with pink spring flowers` · `small clay flower pot with lily of the valley`.

**시점 주의 (2026-11-13, 사용자 지적)**: 가게 배경은 정면 눈높이라 소품도 정면에서 본 모습이어야 한다. 위에서 내려다본 소품(윗면·그릇 안이 보이는 것)은 배경에서 어색하다. 위 문구의 `slightly from above`는 이 기준에 어긋나 쓰지 않는다. 지금 방식은 아래 '선반 위에 정면으로 그리기'. 흰 바탕에 따로 그릴 때 `eye level`은 눈알을, `front view`·`from side`는 사람을 그려서 쓸 수 없었다. 배경 안 자리에 하나씩 그리면 정면이 잘 나온다(아래 'D 배경').

배경을 투명하게 한 뒤 바닥에 닿는 줄에 엷은 그림자를 하나 넣어 선반에 떠 보이지 않게 한다. 후보정은 PhotoCraft photocraft-cli(`D:\Utill\photocraft-0.10.0`)로 하고 원본은 덮어쓰지 않는다.

### 그림과 코드의 나눔

| 변화 | 그림으로 | 코드로 |
| --- | --- | --- |
| 계절 | 창밖 풍경, 계절 상품, 딸의 계절 평상복, 계절 정산 그림 | 화면 색 보정, 꽃잎·빛·낙엽·눈 |
| 시간대 | 저녁 배경 1장 | 아침 = 낮 배경 색 보정, 등불 반짝임 |
| 성장 단계 | 딸 스탠딩, 딸의 방 3장 | 키 재기 기둥 표시 |
| 성장 방향 | 방 소품 7종 | 가장 높은 능력치로 소품 고르기 |
| 평판 | 진열장 3단계, 가게 외관 3 | 간판 별 |
| 손님 친밀도 | 선물 소품 | 선반에 놓는 순서 |
| 특별한 날 | 장식 3(생일·수확제·설) | — |

색 보정 값(화면 전체에 덮는 색과 불투명도, 시안 기준, 계절표 `seasons`의 `tint`, `[조정값]`): 봄 #F4B6C6 6% · 여름 #FFE9A8 6% · 가을 #E0A04A 8% · 겨울 #8FA4C9 7% + 왼쪽 위 램프 빛.

추가 그림 합계(시안 21번 ‘변화 리소스 정리’): 창밖 8(계절 4 × 낮·저녁) · 계절 상품 4 · 계절 평상복 12 · 계절 정산 그림 12(계절 4 × 단계 3) · 딸의 방 3 · 방 소품 7 · 진열장 3 · 가게 외관 3 · 손님 선물 10 · 저녁 배경 1 · 특별한 날 장식 3. 평상복 12장은 기존 의상 계획과 일부 겹쳐 실제로 늘어나는 것은 약 45장이다.

### UI 그림 파일 이름 (버튼, 2026-11-13)

버튼 구조는 `08-ui.md` 5-1. 글자는 그림에 넣지 않는다. 파일은 `Assets/Art/UI/`, 투명 PNG.

| 종류 | 규칙 | 예 | 크기 |
| --- | --- | --- | --- |
| 버튼 바탕(상태별) | `ui_btn_<종류>_<상태>.png`, 종류 = icon(아이콘 줄)·go(큰 진행 버튼)·pill(알약 버튼)·choice(대답·선택지)·tab(탭)·card(카드 틀)·card_dusk(저녁 일정 칸)·slot(빈 일정 칸)·btn(일반 버튼), 상태 = normal·hover·pressed·disabled(알약·탭·카드·빈 칸·일반 버튼은 고른 상태 on이 하나 더) | `ui_btn_icon_normal.png`, `ui_btn_go_hover.png`, `ui_btn_pill_on.png` | **2배 크기**(게임에서 절반으로 보임, `-unity-slice-scale: 0.5`): icon·go·choice·card·card_dusk·slot은 192×192, 9분할 여백 56px. pill은 224×112(양끝 반원), 54px. tab은 160×80, 38px. btn은 192×192, 40px(높이 44px까지 줄어도 되게) |
| 버튼 아이콘 | `ui_icon_<이름>.png`, 흰 선 그림(색은 바탕이 정함) | `ui_icon_talk.png` | 256×256, 가운데 192×192 안에 그림(게임에서 44×44로 보임) |
| 효과 아이콘(2026-12-05) | `ui_icon_stat_<능력치 id>`, `ui_icon_gauge_<fatigue·bond·money>`, `ui_icon_time_<시간대>`, `ui_icon_cat_<활동 종류>` (+ `@2x`) | `ui_icon_stat_dexterity@2x.png` | 48px·96px(@2x). 밤색 잉크 선 + 옅은 면. 게임은 @2x를 30px로 보인다. 이름 끝은 데이터 id와 같게(손재주는 `craft`가 아니라 `dexterity`) |

- **게임 바탕 그림(2026-11-14~)**: 이미지 세션이 만든 재료 기본 그림 4장(`art-source/ui/base_*.png`, 슬레이트·종이·나무 간판)에 `python tools/make_ui_states.py --apply`가 상태별 색을 입혀 넣은 것이다(41장). 색은 아래 코드 시안과 같고 질감만 더해졌다. 비교 그림: `art-source/preview/ui_buttons_compare.png`.
- 코드 시안: `python tools/make_ui_buttons.py`가 그리는 평평한 도형(1배)은 `art-source/ui/code/`에 둔다(게임 그림을 덮어쓰지 않음). 예전 코드 아이콘도 여기 둔다.
- **게임 아이콘(2026-11-14~)**: `tools/make_ui_icons.py`가 같은 붓으로 그은 흰 분필 선 7개(아래 "아이콘 7개 결과")를 `Assets/Art/UI/ui_icon_*.png`에 넣었다. 다시 만들면 `art-source/ui/icons/`에 나오므로 고른 뒤 복사한다. 1번 아이콘 버튼은 시안 03의 어두운 둥근 칸 + 흰 선 아이콘, 2번 큰 진행 버튼은 시안의 주황 둥근 칸(안쪽에 옅은 종이색 테두리), 3번 알약 버튼은 어두운 알약(고르면 테라코타), 4번 대답·선택지는 종이색 칸(올리면 왼쪽에 테라코타 띠), 5번 탭은 어두운 판 위의 작은 회색 알약(고르면 주황), 6번 카드는 종이색 카드 + 갈색 테두리(고르면 테라코타 굵은 테두리), 7번 일반 버튼은 크림색 칸 + 베이지 테두리(고르면 진한 갈색). 같은 이름으로 손그림·AI 그림을 덮어쓰면 그대로 바뀐다(이미지 세션에 맡길 수 있음).
- 확인 그림: `art-source/preview/ui_buttons_sheet.png`(아이콘 버튼 상태 4가지 × 아이콘 7개, 아래에 큰 진행 버튼 상태 4가지, 알약 버튼 상태 5가지, 대답·선택지 상태 4가지, 탭 상태 5가지, 카드·저녁 칸·빈 칸 상태, 일반 버튼 상태 5가지).

### UI 스타일표 (2026-11-14, 2026-11-20 확정)

버튼 7종의 구조(그림·글자 분리, 파일 이름)는 끝났다. 지금 그림은 코드로 그린 평평한 도형이라, 이 표를 확정한 뒤 이미지 세션이 같은 이름으로 그림을 바꾼다(코드는 안 바뀜).

**기준 시안**: `ui-mockups/03`(메인)·`05`(스케줄). 어두운 회청색 판 + 종이색 카드 + 주황 진행 버튼의 세 가지 바탕을 그대로 쓴다.

**재료: 가게 물건 세 가지로 묶는다** (기본안)

| 재료 | 느낌 | 쓰는 종류 |
| --- | --- | --- |
| 슬레이트(작은 칠판) | 짙은 회청색 #3D4446, 아주 옅은 분필 자국 질감, 흰 분필 선 아이콘 | 1 아이콘 버튼, 3 알약, 5 탭 |
| 종이 | 크림색 수채화 종이 #F3E7D2~#FBF2E2, 옅은 종이 결, 가장자리 살짝 고르지 않음 | 4 대답·선택지(편지지, 왼쪽 띠는 책갈피 끈), 6 카드(두꺼운 카드지), 7 일반 버튼 |
| 나무 간판 | 주황 칠 #E0A04A 위에 옅은 나뭇결, 가장자리 칠이 조금 닳음 | 2 큰 진행 버튼 |

**공통 규칙**

- 화풍: 캐릭터·배경과 같은 수채 파스텔(`공통 화풍`). 반짝이는 플라스틱·3D 느낌·강한 그라데이션은 쓰지 않는다.
- 빛은 위에서: 위쪽 가장자리에 옅은 빛, 아래쪽에 2~4px 옅은 그림자. 누르면 그림자가 사라지고 살짝 어두워진다.
- 선: 테두리가 필요하면 검정 대신 진한 갈색(#5A3E33) 또는 바탕보다 한 단계 진한 같은 색.
- 질감은 **아주 약하게**(보통 5~10%): 글자가 바탕보다 먼저 읽혀야 한다. 9분할 가운데 부분은 무늬가 이어져야 하므로 큰 무늬·얼룩을 두지 않는다.
- 강조색: 고른 것·마우스 올림 = 테라코타 #C9684C, 진행 = 주황 #E0A04A, 저녁 = 남색 계열 #CBD0E4.
- 둥글기: 큰 버튼·카드 14~24px, 알약·탭은 양끝 반원. 지금 파일 크기와 9분할 여백(위 표)을 지킨다.
- 해상도: 그림은 **2배 크기**로 만들고 게임에서 절반으로 보이게 한다(`-unity-slice-scale: 0.5`, 9분할 여백도 2배). 큰 모니터에서도 선명하게.

**만드는 순서 (2번: 이미지 세션 + 스크립트)**

1. 이미지 세션이 재료별 **기본 상태 한 장**을 2배 크기·투명 배경으로 그린다(슬레이트 정사각·알약, 종이 정사각, 나무 간판 정사각). 글자·아이콘은 넣지 않는다.
2. 스크립트(`tools/make_ui_buttons.py`에 더함)가 그 한 장에서 상태를 만든다: 올림 = 밝기 +6%, 누름 = 밝기 −10%·아래 그림자 없앰, 못 누름 = 채도 −70%·밝기 +10%, 켜짐 = 강조색으로 색 바꿈(알약·탭·카드·일반 버튼).
3. 스크립트가 검사한다: 크기, 투명 가장자리, 모서리가 9분할 여백 안에 드는지, 가운데가 고르게 이어지는지.
4. 확인 그림(`ui_buttons_sheet.png`)과 메인·스케줄 화면 합성 그림을 시안과 나란히 놓고 고른다. 마지막 손질은 PhotoCraft.

**이미지 생성 프롬프트 (초안)**

- 공통: `game ui button background, flat front view, centered, (watercolor:1.1), pastel, soft, simple, transparent background, no text, empty center, seamless center, top light, subtle bottom shadow`
- 슬레이트: `small dark slate chalkboard tile, blue grey #3D4446, faint chalk dust texture, rounded corners`
- 종이: `cream watercolor paper card, #F3E7D2, faint paper grain, slightly uneven soft edges, rounded corners`
- 나무 간판: `small wooden shop sign painted warm orange #E0A04A, faint wood grain, slightly worn paint edges, rounded corners`
- 제외(공통 제외에 더함): `text, letters, numbers, icon, symbol, logo, frame ornament, busy pattern, 3d render, glossy, plastic, metal, bevel, drop shadow outside, photo`

**재료 기본 그림 결과 (2026-11-14, 개발 세션 요청)**: `tools/make_ui_materials.py`. 질감만 그려 달라는 프롬프트에도 AI가 물건(칠판 조각·케이크·나무 받침)을 그려서, 버튼 모양은 코드로 오리고 질감은 그림 안 평평한 겉면을 잘라 잔결만 아주 약하게 얹었다(슬레이트 12%·종이 8%, `TEX_CROP`·`TEX_STRENGTH`). 나뭇결은 코드로 만든 가로 결(2.2%, 0.08이면 장판처럼 보임). 위 가장자리 빛 5px·아래 그림자 4px는 모양 안쪽에만. 종이는 그림 끝에서 3px 안쪽에 가장자리를 살짝 고르지 않게(`PAPER_WOBBLE_AMOUNT` 0.25), 진한 갈색 얇은 테두리. 결과 `art-source/ui/base_slate_square.png`(192², 둥글기 44) · `base_slate_pill.png`(224×112) · `base_paper_square.png`(192², 28) · `base_wood_sign.png`(192², 48), 확인 그림 `art-source/preview/ui_base_materials.png`(밝은·어두운 바탕, 아래 줄은 가운데를 2배로 늘린 모습).

**아이콘** (기본안): 이미지 세션이 7개를 한 장의 표(같은 프롬프트, 같은 시드)로 그리고 스크립트가 잘라 흰 선만 남긴다. 결과가 들쭉날쭉하면 지금 코드 아이콘을 다듬어 쓴다.

**아이콘 7개 결과 (2026-11-14, 개발 세션 요청)**: `tools/make_ui_icons.py`. AI로 한 장에 그리면 선 굵기·크기감이 들쭉날쭉해 44px에서 한 세트로 보이지 않을 것이라, 기본안의 대안대로 코드로 그었다. 같은 붓(256 기준 굵기 14px, 끝·꺾임 둥글게, 흰색 #FFFAF1 한 가지)으로 가운데 192×192 안에 긋고, 가장자리만 고운 잡음으로 살짝 거칠게 해 분필 느낌을 냈다(`CHALK` 0.35, 0이면 매끈). 저장은 디스켓 대신 '책갈피 꽂힌 공책'. 결과 `art-source/ui/icons/ui_icon_<talk|status|dex|market|archive|save|settings>.png`, 확인 그림 `art-source/preview/ui_icons_new.png`(슬레이트 버튼 108×90 위 44×44, 위 줄 지금 코드 아이콘 / 아래 줄 새 아이콘, `_x2`는 2배 확대).

### UI 레퍼런스: 화산의 딸 (2026-11-14, 사용자 지정)

사용자가 정한 UI 레퍼런스다. 실제 게임 화면을 캡처해 `art-source/references/ui/volcano/`에 두었다(33장: 타이틀, 메인 방, 커리큘럼(일정), 결산, 대화, 컷인, 선택지, 평가, 설정, 저장).

| 요소 | 화산의 딸에서 보이는 것 | 우리 게임에 가져올 것(기본안) |
| --- | --- | --- |
| 전체 톤 | 따뜻한 호박색·갈색 중심, 모든 것에 짙은 갈색 굵은 외곽선, 만화풍 채색 | 색은 우리 파스텔을 조금 더 따뜻하게. 외곽선 굵기는 확인 필요(아래 질문 1) |
| 창(판) | 짙은 나무 액자 + 위 가운데 보석·문장 장식, 안쪽 크림 종이. 결산 창은 주황 다마스크 무늬 판 | 판을 ‘나무 액자 + 크림 종이 속지’ 두 겹으로. 위 가운데 작은 장식(우리는 등불이나 가게 문양) |
| 창 제목 | 주황 리본 배너 + 작은 그림(딸 얼굴) | 판 제목을 리본 배너로(지금의 선 + 마름모 구분선 대신) |
| 진행 버튼 | 주황 꼬리표·깃발 모양, 양끝 장식, ‘이어하기’는 화살표 모양 | 큰 진행 버튼을 깃발·화살표 모양으로 |
| 분류 탭 | 색깔이 다른 큰 알약(검술 빨강, 과학 초록, 예법 노랑, 그림 보라) + 오른쪽 원형 그림 아이콘 | 스케줄 분류 탭을 분류마다 다른 색 + 그림 아이콘으로 |
| 아이콘 | 선 아이콘이 아니라 작은 물건 그림(굵은 외곽선), 둥근 메달 안 | 아이콘 줄을 흰 선 → 색 있는 물건 그림 메달로 |
| 위쪽 상태 | 날짜는 나무 테두리 메달, 돈·행동력·기분은 왼쪽에 큰 그림 아이콘이 걸친 굵은 게이지와 큰 숫자 | 위쪽 알약을 ‘아이콘 걸친 게이지’로. 기분·평판 숫자는 우리 규칙대로 숨김 |
| 능력치 | 왼쪽 아래 세로 목록, 굵은 숫자 + 등급 글자(C+, B) + 막대 | 상태 화면 칠각형은 유지, 메인에는 넣지 않음(우리 규칙: 기본 화면은 그림과 말) |
| 메뉴 방식 | 방 안 물건(일정 노트, 지도, 침대, 평가 배지)에 이름표가 달려 그 물건을 누름 | 가게 안 물건(장부 = 스케줄, 진열장 = 시장, 앨범 = 기록실)을 누르는 방식 검토(확인 필요, 아래 질문 2) |
| 대화창 | 크림 종이 두루마리(오른쪽 끝이 말린 장식), 짙은 갈색 이름 탭, 왼쪽 아래 말하는 사람 얼굴이 창에 걸침, 위에 검은 장식 테두리의 컷인 그림 | 대화창을 종이 두루마리로, 이름표는 짙은 탭, 얼굴이 창에 걸치는 배치 |
| 확인 창 | 크림 종이 + 꽃 모서리 장식, 회색 ‘아니요’·갈색 ‘네’ | 작은 창을 같은 방식으로 |
| 정보 밀도 | 높다(리뷰에서 UI가 복잡하다는 평) | 장식은 가져오되 한 화면의 정보량은 지금 기준(필요한 것만) 유지 |

**2026-11-14 사용자 결정**: 그림체는 지금의 **수채 파스텔을 유지**하고, 화산의 딸에서는 **구조와 장식만** 가져온다(나무 액자 + 종이 속지, 리본 제목, 깃발·화살표 진행 버튼, 색으로 나눈 분류 탭, 물건 그림 아이콘 메달, 아이콘이 걸친 게이지, 종이 두루마리 대화창). 굵은 갈색 외곽선 만화풍은 쓰지 않는다. 장식의 선은 파스텔 톤 안에서 지금보다 조금 진하게(갈색 #8A6A4A 안팎).
방 안 물건을 메뉴로 쓰는 방식은 아직 정하지 않았다(기본안: 아래 아이콘 줄 유지, 콘셉트 시안에서 함께 비교).

### UI 테마 2차: 해거름 상회의 장부와 진열장 (2026-11-14, 2026-11-20 확정)

버튼 7종(1차)에 이어, 판·대화창·이름표·말풍선·구분선·화면 바탕까지 같은 재료로 꾸민다. 기준은 `08-ui.md` 9-1의 레퍼런스다.

- **프린세스 메이커 계열**: 창마다 장식 테두리가 있어 ‘물건’처럼 보인다 → 판에 장부 종이의 이중 줄과 놋쇠 모서리 장식.
- **Stardew Valley**: 나무·종이 같은 재료로 창을 만들고, 바탕에도 옅은 질감이 있다 → 화면 바탕에 아주 옅은 벽지 무늬.
- **Spiritfarer·아늑한 게임**: 손으로 그린 듯 부드러운 가장자리, 장식은 모서리와 제목에만 → 장식은 판 안쪽 가장자리(9분할 여백 안)에만 두고 가운데는 비운다.

| 요소 | 재료와 모양 | 그림 파일(2배 크기, `Assets/Art/UI/`) | 쓰는 곳(모양 이름) |
| --- | --- | --- | --- |
| 종이 판 | 크림색 장부 종이 + 옅은 결, 바깥 갈색 테두리와 안쪽 가는 이중 줄, 네 모서리 작은 놋쇠 장식 | `ui_panel_paper.png` 192×192, 여백 56 | `card`, `wrap-card`, 작은 창(`dialog`) |
| 대화창 | 짙은 옻칠 나무 + 결, 안쪽 놋쇠색 가는 줄, 모서리 놋쇠 장식 | `ui_panel_dialog.png` 192×192, 여백 56 | `dialog-box` |
| 어두운 판 | 슬레이트 + 결, 안쪽 옅은 줄 | `ui_panel_dark.png` 192×192, 여백 56 | `dark-panel`(스케줄 활동 판) |
| 이름표 | 끈 구멍이 있는 가게 가격표(주황 종이) | `ui_tag_name.png` 176×72, 여백 왼 56·오른 28·위아래 28 | `name-chip` |
| 말풍선 | 종이 쪽지 + 얇은 테두리 | `ui_speech.png` 192×192, 여백 56 | `speech` |
| 알림 | 짙은 밤색 판 + 안쪽 옅은 줄 | `ui_toast.png` 192×192, 여백 56 | `toast` |
| 상태 알약 | 알약 버튼 그림을 그대로(버튼과 같은 재료) | `ui_btn_pill_normal/on.png`, `ui_btn_choice_normal.png` | `pill`, `pill-on`, `pill-light` |
| 구분선 장식 | 놋쇠 마름모 + 점 두 개, 양쪽은 코드로 그은 선 | `ui_ornament.png` 64×32 | 판 제목 아래(`Ui.Divider`) |
| 화면 바탕 | 아주 옅은 벽지(작은 마름모 격자) + 종이 결, 이어 붙여도 이음매 없음 | `ui_bg_paper_tile.png` 512×512 | `scene-wall`, 글자 화면 바탕 |

색은 지금 색 이름표(`Game.uss` `:root`)를 그대로 쓰고 결·줄·장식만 더한다. 지금 그림은 `python tools/make_ui_panels.py`가 코드와 재료 질감(`art-source/ui/tex_*.png`, ComfyUI로 만든 것)으로 만든다. 벽지 무늬·모서리 장식처럼 손맛이 더 필요한 것은 이미지 세션(ComfyUI)에 맡겨 같은 이름으로 바꾼다.

**도구 추천(ComfyUI로 부족할 때)**

| 무엇 | 도구 | 이유 |
| --- | --- | --- |
| 모서리 장식·구분선·아이콘처럼 선이 또렷해야 하는 것 | Inkscape(무료) 또는 Figma(무료 요금제) | 벡터라 크기를 바꿔도 깨지지 않고, 9분할 여백에 정확히 맞출 수 있다. AI는 대칭·선 굵기가 흔들린다 |
| 종이·나무·천 질감, 벽지 무늬 | ComfyUI(지금 쓰는 것) | 질감과 무늬는 AI가 잘 만든다. 이음매 없는 타일은 ‘seamless’ 노드나 거울 붙이기로 |
| 마지막 손질(가장자리 다듬기, 색 맞추기) | Krita(무료) 또는 PhotoCraft(이 PC에 연결됨) | 붓으로 얼룩·빛을 조금 더하거나 지우기 |
| 9분할 확인 | Unity UI Builder | 실제 크기로 늘려 보며 여백 확인 |

**장식 그림 결과 (2026-11-14, 개발 세션 요청)**: `tools/make_ui_deco.py`. 결과는 `art-source/ui/deco/`, 확인 그림 `art-source/preview/ui_deco_sheet.png`.
- 벽지 `wall_paper_tile.png`·`wall_dusk_tile.png`(512, 이음매 없음): ComfyUI로 무늬를 그리고(`pattern`, 고른 것 종이 `src_paper_3` 잎·꽃 덩굴, 저녁 `src_dusk_3` 별·등불), 밝기 결만 뽑아 바탕색(#ECE1CE·#3A456E)에 정해진 폭으로 얹었다(`WALL_CONTRAST` 5.5%·7.5%, 잰 값 종이 −4.9~+1.3%, 저녁 −5.8~+2.6%). 이음매는 가운데 원본·가장자리 반 칸 밀린 그림을 섞어 없앴다. 저녁 무늬는 등불이 커서 한 칸에 2×2로 되풀이했다(`WALL_REPEAT`). '작은 별·등불'을 강조하면 오히려 큰 별 하나를 그렸다.
- 놋쇠 장식 `orn_corner.png`(56², 왼쪽 위, 판 안쪽 28px 안)·`orn_divider.png`(128×32): 작은 크기에서 대칭이 조금만 흔들려도 티가 나 처음부터 코드로 그었다. 진한 선(#8E6B3A) 위에 놋쇠색(#C29A5C) 선을 한 번 더 그어 테두리 있는 납작한 선. 모서리 = 두 변을 따라 짧은 선 + 대각선 줄기 끝 잎 + 양옆 잎(대각선 대칭), 구분선 = 가운데 마름모 + 위·아래로 엇갈려 말리는 덩굴 + 끝 잎, 양 끝은 가운데 높이 줄로 이어짐. 굵기 `LINE`·`EDGE`.

**메인 화면 UI 시안 3장 (2026-11-14, 개발 세션 요청, 사용자가 고를 것)**: `tools/make_ui_concepts.py`. 지금 배경·딸 합성(`compose_main_preview`, UI 없이)은 그대로 두고 UI 층만 코드로 그렸다(딸 그림은 고치지 않음). 메뉴 훈장 안 '그림 물건' 11개(편지·손거울·책·바구니·앨범·공책·회중시계·동전 주머니·찻잔·장부·벚꽃 병)는 ComfyUI 정면 선반 방식으로 그려 잘랐다(`art-source/concept/ui/obj/`). 책 종류는 흐린 사각형만 나와 책 모양 색 덩어리를 먼저 놓고 다시 그렸다(표지에 가짜 글자가 조금 남음, 시안용). 틀·리본·게이지·깃발 버튼은 재료 질감(`art-source/ui/tex_*`)과 놋쇠 모서리(`deco/orn_corner`)로 그렸고 장식선은 #8A6A4A.

**2026-11-14 사용자 결정: 시안 C**(나무 틀 메뉴판 + 리본). 게임용 부품은 `python tools/make_ui_theme_c.py`가 시안과 같은 함수(`make_ui_concepts.py`)로 2배 크기 9분할 부품을 뽑아 `Assets/Art/UI/`에 둔다: 나무 틀 판 `ui_board.png`(여백 64), 메달 바탕 `ui_medal_<상태>.png`, 물건 그림 `ui_obj_<이름>.png`, 리본 `ui_ribbon.png`(좌우 여백 64), 깃발 진행 버튼 `ui_btn_go_<상태>.png`(오른쪽 화살표), 종이 쪽지 `ui_note.png` + 핀 `ui_pin.png`, 게이지 바탕 `ui_gauge_track.png`. 장식선 #8A6A4A, 수채 파스텔 유지(굵은 만화 외곽선 없음).
- A `main_concept_a.png`: 아이콘 줄 → 나무 테 그림 훈장 + 이름표, 위 상태는 훈장이 덮는 게이지, 깃발 모양 진행 버튼(장부 그림), 말풍선은 핀 꽂은 종이 쪽지, 날짜는 나무 틀 + 종이 속지.
- B `main_concept_b.png`: A와 같은 위·말풍선, 메뉴는 가게 물건에 매단 가격표 이름표(장부=스케줄, 상자=시장, 종=이야기, 기둥=상태, 선물 선반=도감, 창=기록실), 아래는 저장·설정 훈장만.
- C `main_concept_c.png`: 아래 훈장 7개를 나무 틀 + 종이 속지 메뉴판에 모으고 리본 제목, 위 게이지 두 개도 한 틀에.
- 비교 그림 `art-source/preview/ui_concepts_main.png`.

### 화면 원화 파일 이름

위 파일 이름 규칙과 폴더를 따르고, 화면 배경·소품은 `Assets/Art/Screens/`에 아래 이름으로 둔다.

| 종류 | 규칙 | 예 |
| --- | --- | --- |
| 가게 배경 | `bg_{장소}_{시간대}.png` | `bg_shop_day.png` |
| 창밖 | `win_{계절}_{시간대}.png` | `win_spring_day.png` |
| 계절 상품 | `prop_season_{계절}_{이름}.png` | `prop_season_spring_vase.png` |
| 손님 선물 | `prop_gift_{손님id}.png` | `prop_gift_halmeoni.png` |
| 방 소품 | `prop_room_{능력치id}.png` | `prop_room_intellect.png` |
| 딸의 방 | `bg_room_{나이대}.png` | `bg_room_child.png` |
| 계절 정산 그림 | `wrap_{계절}_{나이대}.png` | `wrap_spring_child.png` |
| 딸 계절 평상복 | 위 의상 이름 규칙 | `daughter_child_outfit_casual_spring.png` |
| 스케줄 카드 그림 | `card_{활동id}.png`, 300×280(2026-11-20 확정) | `card_market_help.png` |
| 활동 컷 | `cut_{활동id}.png`, 1920×1080(2026-11-20 확정) | `cut_market_help.png` |
| 시장 물건 그림 | `prop_item_{아이템 id}.png`. 아이템 id가 `item_`으로 시작하면 이름에 item이 두 번 들어간다(예: `prop_item_item_festival_prep.png`, 의도대로임) | `prop_item_gift_tea.png` |
| 가게 증축 | `prop_custom_extension.png`, 512×512 투명(진열 소품 규격, 벽 칸) | |
| 축제 트로피 | 금상 `prop_trophy_festival.png`, 은상 `prop_trophy_festival_silver.png`, 512×512 투명 | |
| 저녁 가게 | `bg_shop_dusk.png` 1920×1080(창 유리 투명, 낮과 같은 자리), 창밖 `win_{계절}_dusk.png` 1024×768 | `win_spring_dusk.png` |

**저녁 가게 만드는 법 (2026-11-20)**: AI로 다시 그리면(img2img 0.5~0.62) 빛이 낮 그대로이고 선반 가운데 칸(선물 자리)에 등이 생겨서, 낮 그림에 저녁 빛을 코드로 입힌다: `comfy_screen_art.py dusk-bg`·`dusk-win`(조정값 DUSK_BRIGHT·DUSK_SHADE·DUSK_LAMPS·DUSK_SKY_*). 등불빛은 겹치기(overlay)로 넣는다(스크린은 뿌옇게 뜸). 저녁 배경의 창 유리 투명 칸은 밝기로 찾지 못해 낮 배경의 투명 칸을 옮긴다(`alpha-from`). 가게 안은 네 계절이 같이 쓰고 창밖만 계절별이다.

### 첫 시험 순서

계획 확정: 2026-11-13. 그림 만들기는 이미지 생성 세션이, 합성·게임 연결 확인은 개발 세션이 맡는다.

**만들 그림 5장** (파일 이름이 게임이 찾는 이름이다. 위 ‘게임이 그림을 찾는 순서’)

| # | 파일 | 크기 | 넣을 곳 | 화면에 놓이는 자리(1920×1080) | 만드는 법 |
| --- | --- | --- | --- | --- | --- |
| 1 | `bg_shop_day.png` | 1920×1080 | `Assets/Art/Screens/` | 화면 전체 | 위 ‘배경 만들기’ 1~4. 창 유리(1310~1810 × 110~490)는 투명, 선반 위칸·가운데칸은 비움, 간판 판은 비워 둬도 됨(글자·별은 게임이 씀) |
| 2 | `win_spring_day.png` | 1024×768 | `Assets/Art/Screens/` | 1260, 70에 600×460 상자(비율 유지) — 창보다 사방 넉넉하게 | 위 ‘창밖 풍경(봄·낮)’ 프롬프트 |
| 3 | `daughter_child_stand_casual_spring.png` | 1200×2400(공통 캔버스) | `Assets/Art/Characters/daughter/` | 배율 0.72, 가운데 930, 바닥선 1321(무릎 위쯤 잘림) | 위 ‘기본 프리셋으로 의상 양산’: `comfy_outfit.py child casual_spring <시드> "<봄 평상복 프롬프트>"` → `export_character_art.py`의 SOURCES에 한 줄 더해 내보냄. 몸은 코드로 그린 단색 바디 그대로, 옷 영역만 다시 그림(AI로 몸을 다시 그리지 않음, 제외 프롬프트 유지) |
| 4 | `prop_season_spring_vase.png` | 512×512 투명 | `Assets/Art/Screens/` | 선반 위칸, 120×110 | 위 ‘소품 만들기’ |
| 5 | `prop_gift_halmeoni.png` | 512×512 투명 | `Assets/Art/Screens/` | 선반 가운데칸, 120×110(할머니가 준 화분) | 위 ‘소품 만들기’ |

**순서**

- [x] 쓸 체크포인트: 캐릭터와 같은 `waiIllustriousSDXL_v170` + 화풍 LoRA(위 표). 배경도 같은 조합으로 화풍을 맞춘다(IP-Adapter는 설치되지 않아 쓰지 않음)
- [x] (이미지 세션) 가게 안 낮 배경 4~8장(`layout_spring.png`를 ControlNet에) → 1장 고르기 → 업스케일 → 창 유리 투명 처리 → 1번 파일
- [x] (이미지 세션) 창밖 봄 풍경 → 2번 파일
- [x] (이미지 세션) 딸 유년기 봄 평상복 → 3번 파일. 동복과 같은 머리 레이어라 얼굴이 같아야 한다
- [x] (이미지 세션) 소품 2개 → 4·5번 파일
- [ ] (개발 세션) `python tools/compose_main_preview.py`로 합성해 시안과 나란히 비교: `art-source/preview/main_spring_child_compare.png`(위 = 합성, 아래 = 시안). 없는 그림은 목록으로 알려 주고 게임처럼 대신 그린다. `--no-ui`면 UI 자리 표시 없이
- [ ] (개발 세션) Unity 메뉴 `신비한 가게 → 플레이 장면 다시 만들기` → ▶ 로 실제 화면 확인(색 보정·꽃잎·말풍선 포함)
- [ ] (사용자) 판단: 아래 기준을 넘으면 여름·가을·겨울과 저녁 배경으로 넓힌다

**판단 기준**

1. UI(위쪽 상태 띠, 아이콘 줄, ‘스케줄 짜기’, 말풍선)가 딸 얼굴과 창밖 나무를 가리지 않는다 — 합성 그림의 반투명 상자로 본다.
2. 창밖·배경·소품·딸 사이 경계(창틀 안쪽, 소품 바닥 그림자, 딸 윤곽)가 티 나지 않는다.
3. 배경 채도가 딸보다 낮아 딸이 먼저 보인다. 색은 벽 #EADCC0, 나무 #8A6A3E 근처.
4. 시안보다 따뜻하고 정돈돼 보인다.

지금 상태(2026-11-13): 다섯 장 모두 만들었다. 합성 비교 `art-source/preview/main_spring_child_compare.png`.

**만든 방법과 기록 (이미지 세션, 2026-11-13)**

- 도구: `tools/comfy_screen_art.py`(배경 `bg`, 창밖 `win`, 소품 `prop`, 마무리 `finish-bg`·`finish-win`·`finish-prop`, 선반 비우기 `patch-shelves`). 후보는 `art-source/screens/`.
- 배경: 구도 가이드를 Canny로만 넣으면(강도 0.55) 구도를 거의 안 따랐고, 가이드를 시작 그림으로 쓰는 img2img를 더했다(다시 그리기 0.88, Canny 0.7·앞 60%. 0.72는 가이드처럼 납작). 가이드의 위칸 꽃병·상자와 창 안 풍경은 미리 지운다. 고른 것 `shop_day_24`.
- 선반 비우기: AI로 다시 그리면 자꾸 새 물건을 그려 넣어서, 바로 위 빈 벽 조각을 복사해 덮었다(`shop_day_24_patch.png`). 위칸 위쪽에 아주 옅은 사각 경계가 남는다.
- 마무리: 1344×768 → 1920×1097 확대 후 가운데 1080 자르기, 채도 0.75·흐림 0.7px(판단 기준 3), 창 유리 상자(1310~1810 × 110~490) 안의 밝은 곳만 투명(창살·창틀은 남김).
- 창밖 `win_spring_1`, 꽃병 `vase_3`, 손님 선물 화분 `gift_pot_3`(은방울꽃), 딸 봄 평상복 `daughter_child_spring_302`(`comfy_outfit.py`, 노란 가디건 + 흰 블라우스 + 하늘색 무릎 치마). 딸은 `export_character_art.py` SOURCES에 한 줄 더해 내보냈다.
- 합성에서 본 것: ① 말풍선 자리가 창밖 나무 아래쪽 일부를 덮는다 ② 간판 판 자리에 배경의 작은 선반(그릇)이 그려져 있어 게임 간판이 그 위를 덮는다 ③ 배경 채도는 딸보다 조금 낮아졌다 ④ 유년기 블라우스 깃이 둥글게 조금 파여 있다.
- 개발 세션에서 처리(2026-11-13): ① 메인 말풍선을 얼굴 오른쪽 벽에 폭 250으로 좁혀 창을 가리지 않게 했다(`04` 기본안 34, 합성 도구도 같이 고침). ② 지금은 게임 간판이 덮어 자연스럽다. 다음 배경(저녁·다른 계절 확장 때)부터 간판 자리(1363~1757 × 505~577)는 빈 벽으로 둔다. ③ 판단 기준 3에 맞는 방향이라 그대로 둔다.

**판단: 통과(사용자, 2026-11-13).** 다른 계절로 넓힌다.

### 계절 확장 (2026-11-13 계획)

가게 안 낮 배경(`bg_shop_day`)은 네 계절이 같이 쓴다. 계절마다 바뀌는 것은 창밖·계절 상품·딸의 계절 평상복이고, 색 보정과 날리는 효과는 코드가 계절표(`seasons`)대로 바꾼다.

| # | 파일 | 크기 | 넣을 곳 | 비고 |
| --- | --- | --- | --- | --- |
| 1 | `win_summer_day.png` | 1024×768 | `Assets/Art/Screens/` | 봄과 같은 구도(나무·언덕·지붕 위치), 앞부분만 여름 프롬프트 |
| 2 | `win_autumn_day.png` | 1024×768 | 같은 곳 | 가을 프롬프트 |
| 3 | `win_winter_day.png` | 1024×768 | 같은 곳 | 겨울 프롬프트 |
| 4 | `prop_season_summer_fan.png` | 512×512 투명 | 같은 곳 | 여름 풍경(風磬)과 부채 |
| 5 | `prop_season_autumn_persimmon.png` | 512×512 투명 | 같은 곳 | 감 바구니 |
| 6 | `prop_season_winter_mittens.png` | 512×512 투명 | 같은 곳 | 털장갑 |
| 7 | `daughter_child_stand_casual_autumn.png` | 1200×2400 | `Assets/Art/Characters/daughter/` | 가을 평상복. 봄과 같은 방식·같은 머리 레이어 |

- 딸의 여름·겨울 평상복은 예전 하복·동복(`..._casual_summer`, `..._casual_winter`)을 그대로 쓴다. 봄 그림(`daughter_child_spring_302`)과 나란히 놓고 선 굵기·색감이 많이 다르면 같은 방식으로 다시 만든다(이미지 세션 판단).
- 창밖은 봄 그림과 같은 시드·같은 구도에서 계절 낱말만 바꿔 네 장이 이어져 보이게 한다.
- 이번에 하지 않을 것: 저녁 배경(`bg_shop_dusk`)과 저녁 창밖(`win_<계절>_dusk`) — 저녁 장면(손님 응대·이벤트 대화 배경)에 연결하는 코드와 함께 다음에 한다. 사춘기·청년기 딸, 다른 손님 선물 소품, 계절 정산 그림.
- 확인: `python tools/compose_main_preview.py all` → `art-source/preview/main_seasons_child.png`(네 계절 2×2), 계절마다 `main_<계절>_child_compare.png`(아래는 그 계절 시안. 가을·겨울 시안은 사춘기·청년기라 딸 크기는 다르고 색감·창밖·소품만 비교). 판단 기준은 첫 시험과 같다. 네 계절이 같은 가게로 이어져 보이는지를 더 본다.

**가게 배경 탁자 소품 교체 (2026-11-13, 사용자 '탁자의 소품이 너무 어색해')**: 탁자 위 흰 그릇과 탁자 안 그릇·책을 `comfy_screen_art.py counter`로 그 자리만 다시 그려 나무 상자 두 개(위)와 책·작은 상자(안)로 바꿨다(`shop_day_24_counter1.png` → `bg_shop_day.png`). 자리는 `COUNTER_TOP`·`COUNTER_CUBBY`(조정값). 배경 방향(A~D, `art-source/screens/shop_day_direction_sheet.png`)은 사용자 답을 기다린다.

**가게 배경 D로 교체 (2026-11-13, 사용자 'D형태로')**: D 시안 `shop_day_43`(담백한 벽 + 화분)을 쓴다. 이전 배경은 `art-source/screens/_backup_bg_shop_day_A24.png`.
- 정리 `comfy_screen_art.py patch-d`: 선반 위칸·가운데칸 물건(크림 같은 흰 덩어리, 그릇)과 간판 판자 위 책을 빈 벽 조각으로 덮었다(`D_SHELF_CLEAR`·`D_SIGN_CLEAR`). 맨 아래 칸 화분·머그는 남겼다. → `shop_day_43_clean.png`
- 탁자 위 비우기 `clear-counter-d`: 컵·접시·흰 덩어리를 같은 높이의 빈 벽(기둥 오른쪽, `D_COUNTER_WALL_X`)으로 덮었다. 벽과 아래 벽판의 경계선이 이어진다. 왼쪽 화분은 남겼다. → `shop_day_43_clean2.png`
- 탁자 소품: 어색했던 까닭은 배경은 정면 눈높이인데 소품이 위에서 본 구도였기 때문이다(사용자 지적). 한 자리에 여러 소품을 한꺼번에 그리면 큰 상자 하나로 뭉쳤고, 흰 바탕에 따로 그리면 시점 문구를 눈·사람으로 읽었다. 그래서 탁자 둘레(`D_COUNTER_AREA`)를 두 배로 키워 자리마다 하나씩 그리고 줄여 붙였다(`counter-zoom-d`, 자리·내용 `D_COUNTER_ITEMS`): 놋쇠 종, 세워 둔 초록 책 세 권. 상자는 빈 자리에 그려 달라고 하면 벽만 다시 그려서, 갈색 덩어리를 먼저 놓고 0.7만 다시 그렸다(`chest-d`, `D_CHEST_*`). 고른 것 `shop_day_43_k3.png` → `finish-bg` → `bg_shop_day.png`.
- 선반 높이·기둥·창·간판 자리는 게임 배치(`SHELVES_Y` 255·420·585, 기둥, 창 유리 상자)와 맞는다. 간판(게임이 그림)이 탁자 위 책의 윗부분과 조금 겹친다.

**진열 소품 다시 그리기: 선반 위에 정면으로 (2026-11-13, 사용자 '다시 그려 줘')**: 계절 상품 4개와 손님 선물 화분이 위에서 본 구도라 모두 다시 그렸다. 이전 파일은 `art-source/screens/_backup_props_topview/`.
- `comfy_screen_art.py prop-shelf <이름> <시드> "<물건>"`: 1024 흰 캔버스에 정면 나무 선반 판(`SHELF_TOP` 800)을 깔고 그 위 가운데 자리(`SHELF_MARGIN` 330)만 그린다. 판이 정면이라 소품도 정면 눈높이로 나온다. 여백을 250으로 넓히면 소품을 두세 개 그렸다.
- 털장갑은 이 방식에서도 양 인형이 되어, 장갑 두 짝 모양 빨간 덩어리를 먼저 그려 놓고 0.85만 다시 그렸다(`sp_mittens_b1`).
- `finish-shelf-prop <후보> <파일>`: 선반 판 위만 잘라, 옅은 바탕(`SHELF_WHITE` 226 넘는 무채색)을 흰색으로 맞추고, 빈 세로줄로 나뉜 덩어리 중 가장 넓은 것만 남긴 뒤 `finish-prop`과 같은 512 규격·그림자로 만든다. 화분 옆 작은 싹은 이것으로 안 떨어져 손으로 지웠다(`sp_pot_4c`).
- 고른 것: 봄 꽃병 `sp_vase_5`, 선물 화분(은방울꽃) `sp_pot_4c`, 여름 부채(받침 달린 파란 둥근 부채) `sp_fan_3`, 가을 감 바구니 `sp_persimmon_2`, 겨울 털장갑 `sp_mittens_b1`.

## 그림체 통일 (2026-12-04, PM 스타일 정리안 — 2026-12-05 사용자 확정, `04` 200)

활동 컷 중 딸 얼굴·머리색이 스탠딩과 다른 것(예: `cut_study`)은 같은 인물 학습 모델로 다시 다듬어 회갈색 단발·머리핀으로 맞추고, 선 굵기·채색(셀 + 부드러운 그림자)을 스탠딩에 맞춘다(그림 세션). UI 판·버튼·색 기준은 `08-ui.md` 5-0.

**옛 게임 색감(2026-12-05, `08` 5-0-1)**: 게임이 그림에 따뜻하고 살짝 바랜 색감을 입혀 보여 준다. 그림 파일은 원래 색 그대로 만든다(색감을 미리 입히지 않음). 게임이 파일 이름 앞머리로 층을 가르므로 이름 규칙(`bg_`·`cg_`·`cut_`·`prop_`·`card_`·`win_`·`ui_`)을 지킨다. 나이 구분 없는 장면 그림은 `cg_ev_<이름>_<나이대>`(child·teen·young)로 저장하고, 이벤트표에는 나이대를 뺀 `cg_ev_<이름>`을 적는다(`04` 204).
