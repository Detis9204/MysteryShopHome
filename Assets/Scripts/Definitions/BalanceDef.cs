using System.Collections.Generic;
using Newtonsoft.Json;

// balance.json: 표 밖의 밸런스 수치. 코드에 숫자를 직접 쓰지 않고 여기서 읽는다.
namespace MysteryShop.Definitions
{
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class BalanceDef
    {
        public PrototypeBalance Prototype { get; set; }
        public EconomyBalance Economy { get; set; }
        public GrowthBalance Growth { get; set; }
        public FatigueBalance Fatigue { get; set; }
        public MoodBalance Mood { get; set; }
        public TendencyBalance Tendency { get; set; }
        public List<GrowingPainDef> GrowingPains { get; set; } = new List<GrowingPainDef>();   // 성장통 종류(규칙 3-1)
        public PerksBalance Perks { get; set; }         // 시작 혜택의 추억 포인트(규칙 11)
        public ArchiveBalance Archive { get; set; }     // 지난 회차 기록(규칙 12). 없으면 능력치 상위 3
        public FestivalBalance Festival { get; set; }   // 축제 판정(규칙 7). 없으면 축제 판정을 하지 않음
        public TitleBalance Title { get; set; }         // 타이틀 그림 돌려쓰기(04 236). 없으면 cg_title 한 장
        public GuestBalance Guest { get; set; }
        public EventBalance Events { get; set; }
        public ConversationBalance Conversation { get; set; }
        public RequestBalance Request { get; set; }
        public ScheduleBalance Schedule { get; set; }
        public SaveBalance Save { get; set; }
        public EndingBalance Ending { get; set; }
        public List<StageBalance> Stages { get; set; }
        public WardrobeBalance Wardrobe { get; set; }
        public StandingBalance Standing { get; set; }
        public PresentationBalance Presentation { get; set; }
        public BubbleBalance Bubble { get; set; }
        public CrisisBalance Crisis { get; set; }
        public HighlightBalance Highlight { get; set; }
        public HintBalance Hint { get; set; }
        public SkipYearBalance SkipYear { get; set; }
        public SoundBalance Sound { get; set; }         // 소리 자리(08 5-3). 없으면 소리 없이
        public TutorialBalance Tutorial { get; set; }   // 튜토리얼(규칙 11). 없으면 튜토리얼 없이
        public TypesBalance Types { get; set; }         // 종류의 동작 표(04 270): 물건·복장·장식 종류가 하는 일
        public UiBalance Ui { get; set; }               // 화면 표시 수치(스케줄 효과 화살표 등, 08 4-3). 없으면 화살표 한 개
    }

    // 손님 도감 카드 속 그림 자리(2026-12-22). 화면 그리기 값
    public class DexFigure
    {
        public float Height { get; set; }
        public float Bottom { get; set; }
    }

    // 화면 표시 수치(2026-12-04): 효과 화살표 개수 경계, 예상 피로 한마디
    public class UiBalance
    {
        public List<int> ArrowSteps { get; set; }        // [조정값] 변화량이 이 값 이상이면 화살표 하나씩 더(초깃값을 두지 않음: 읽을 때 뒤에 붙어 버림)
        public List<UiNote> FatigueNotes { get; set; }   // [조정값] 예상 피로 경계 → 한마디
        public GradeBalance Grade { get; set; }          // 옛 게임 색감(2026-12-05, 08 5-0-1). null이면 색감 없음
        // 화면 글(2026-12-21, 코드 정리 5): 화면 코드에 적혀 있던 이름·대사
        public string ShopName { get; set; }                      // 가게 이름(간판·타이틀·새 게임)
        public string DefaultChildName { get; set; }              // 이름을 비워 두면 쓰는 딸 이름
        // 이름표(2026-12-21, 확장 정리): 묶음(mood·stage·itemCategory…) → id → 화면 이름. 읽는 곳은 Common/Words
        public Dictionary<string, Dictionary<string, string>> Names { get; set; }
        public List<GuestGroupDef> GuestGroups { get; set; }      // 손님 도감 묶음(탭·제목·잘 오는 때·손님 종류)
        public Dictionary<string, ParticleLook> Particles { get; set; }   // 계절표 particle 이름 → 날리는 점의 모양
        public Dictionary<string, DexFigure> DexFigures { get; set; }   // 손님 도감 카드에서 따로 맞추는 그림(그림 이름 → 높이·바닥). 작은 손님의 투명 여백 덜기
        public List<DecorSlotDef> DecorSlots { get; set; }        // 가게 장식 칸의 자리(적힌 순서 = 정렬 순서, 04 271)
        public Dictionary<string, string> ArtNames { get; set; }  // 그림 이름 틀(열쇠 → "bg_shop_{time}" 꼴). 읽는 곳은 Common ArtNames
        public UiLines Lines { get; set; }                        // 화면 대사({parent}·{child} 사용 가능)
    }

    // 옛 게임 색감(08 5-0-1): 그림 층은 아래 값을 모두, UI 층은 따뜻한 색(uiWarm)만. 모두 [조정값]
    public class GradeBalance
    {
        public double Saturation { get; set; }     // [조정값] 채도(1 = 그대로)
        public string WarmColor { get; set; }      // [조정값] 곱할 따뜻한 색 #RRGGBB
        public double Warm { get; set; }           // [조정값] 따뜻한 색 세기 0~1(그림 층)
        public int LiftLow { get; set; }           // [조정값] 검정 들어올림: 가장 어두운 값 0~255
        public int LiftHigh { get; set; }          // [조정값] 가장 밝은 값 0~255
        public double Contrast { get; set; }       // [조정값] 대비(1 = 그대로)
        public double Vignette { get; set; }       // [조정값] 가장자리 어둡게 0~1(화면 가득 그림만)
        public string VignetteColor { get; set; }  // [조정값] 가장자리 색 #RRGGBB
        public double Grain { get; set; }          // [조정값] 종이 결 0~1(멈춘 결)
        public double UiWarm { get; set; }         // [조정값] UI 층(화면 전체) 따뜻한 색 세기 0~1
    }

    // 종류의 동작 표(Type Object): 코드는 종류 id가 아니라 여기 적힌 표시를 본다. 새 종류는 줄을 더하고 표시를 고른다
    public class TypesBalance
    {
        public List<ItemCategoryDef> ItemCategories { get; set; }
        public List<OutfitKindDef> OutfitKinds { get; set; }
        public List<DecorKindDef> DecorKinds { get; set; }
    }

    public class ItemCategoryDef
    {
        public string Id { get; set; }
        public bool Wardrobe { get; set; }    // 사면 옷장에 들어간다(outfit 칸 필요)
        public bool Once { get; set; }        // 한 번만 산다
        public bool UseOnBuy { get; set; }    // 사자마자 use 효과
        public bool Keep { get; set; }        // 소지품에 남는다
        public bool Giftable { get; set; }    // 손님에게 줄 수 있다
        public bool DecorArt { get; set; }    // 그림은 이 물건이 켜는 가게 장식의 그림
    }

    public class OutfitKindDef
    {
        public string Id { get; set; }
        public bool Seasonal { get; set; }    // 계절마다 한 벌인 기본 옷(season 칸 필요, 옷장 목록에 안 나옴)
        public bool Outing { get; set; }      // 외출 때 고르는 옷(modifier 가능, 딸이 다른 옷을 고집할 수 있음)
    }

    public class DecorKindDef
    {
        public string Id { get; set; }
        public bool Shelf { get; set; }       // 손님 선물: 선반 칸 수만큼만 보인다
        public bool Prize { get; set; }       // 축제 상: 시상 장면에 그림
        public bool Seasonal { get; set; }    // 철마다 바뀌는 계절 상품: 앨범 사진에서는 맨 뒤 순위(04 272)
    }

    // 가게 장식 칸 하나의 자리. 화면 그리기 값
    public class DecorSlotDef
    {
        public string Id { get; set; }
        public float Y { get; set; }           // 선반 윗면
        public float X { get; set; }           // 첫 물건의 왼쪽
        public float Step { get; set; }        // 물건 간격
        public float? PlainY { get; set; }     // 바탕 그림이 없을 때(없으면 Y)
        public float? PlainStep { get; set; }  // 바탕 그림이 없을 때(없으면 Step)
        public bool Hanging { get; set; }      // 끈으로 매단다
        public string EmptyNote { get; set; }  // 비었을 때 안내 글(바탕 그림이 없을 때만)
    }

    public class GuestGroupDef
    {
        public string Id { get; set; }
        public string Tab { get; set; }      // 도감 탭 이름
        public string Name { get; set; }     // 묶음 제목
        public string When { get; set; }     // ‘잘 오는 때’
        public List<string> Kinds { get; set; }
    }

    // 날리는 점 하나의 모양. 화면 그리기 값
    public class ParticleLook
    {
        public string Color { get; set; }    // #RRGGBB
        public double Alpha { get; set; }    // 0~1
        public double Flat { get; set; }     // 세로 ÷ 가로(1 = 동그라미)
        public bool Pointed { get; set; }    // 한쪽 모서리를 뾰족하게(꽃잎)
    }

    public class UiLines
    {
        public string NewGamePreview { get; set; }   // 새 게임 미리 보기의 딸 한마디
        public string ConsultWish { get; set; }      // 진로 상담: 아이의 바람인 엔딩을 볼 때
        public string ConsultOther { get; set; }     // 진로 상담: 그 밖의 엔딩
    }

    public class UiNote
    {
        public int Min { get; set; }
        public string Text { get; set; }
    }

    // 튜토리얼(규칙 11, 2026-12-04): 켤 조건과, 턴마다 열리는 활동 분류(부모 대화는 talk)·안내 문구
    public class TutorialBalance
    {
        public string When { get; set; }                                         // [조정값] 켤 조건(새 게임 때 한 번)
        public List<TutorialStep> Steps { get; set; } = new List<TutorialStep>();  // [조정값] 열리는 차례
    }

    public class TutorialStep
    {
        public int Turn { get; set; }
        public List<string> Open { get; set; } = new List<string>();
        public string Guide { get; set; }
    }

    // 소리 자리(2026-11-28, 08 5-3): 소리 이름 → 파일, 화면·계절·동작·이벤트 → 소리 이름. 파일이 없으면 조용히
    public class SoundBalance
    {
        public int MusicVolume { get; set; } = 70;      // [조정값] 기본 음악 음량(0~100)
        public int EffectsVolume { get; set; } = 80;    // [조정값] 기본 효과음 음량(0~100)
        public string Folder { get; set; } = "Audio";   // Resources 아래 폴더
        public Dictionary<string, string> Cues { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> Music { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> Ambience { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> Hooks { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> EventCues { get; set; } = new Dictionary<string, string>();
        public static readonly string[] Screens = { "title", "slots", "gallery", "planning", "running", "report", "event", "festival", "ending", "retrospective" };
    }

    // 규칙 3: 부모와의 대화. 대화 3종의 효과와 대화 풀 고르기
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class ConversationBalance
    {
        public Dictionary<string, string> Effects { get; set; }  // praise / scold / listen → 효과 문자열
        public int MaxGap { get; set; }      // [조정값] 대화 없이 이 턴 수를 넘기면 조건 없는 일상 대화를 연다
        public int TargetMin { get; set; }   // [조정값] 36턴 중 대화 목표(데이터 작성 기준, 코드는 쓰지 않음)
        public int TargetMax { get; set; }
    }

    // 규칙 12: 화면 연출 횟수
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class PresentationBalance
    {
        public int CutTimes { get; set; }      // [조정값] 활동 컷을 보여 주는 처음 횟수
        public int ToastSeconds { get; set; }  // [조정값] 결과 알림이 떠 있는 초
        public int PhotoDecorMax { get; set; } // [조정값] 가족 앨범 사진 한 장에 놓는 가게 장식 개수(04 272)
        public int TiredFatigue { get; set; }  // [조정값] 스케줄 카드가 ‘많이 피곤해요’라고 적는 피로 경계(2026-12-14)
        public Dictionary<string, List<GaugeWord>> GaugeWords { get; set; }   // [조정값] 상태 화면 피로·유대의 말(낮은 값부터, 2026-12-01 04 188)
        public double TextSpeed { get; set; }  // [조정값] 대사가 한 자씩 나오는 빠르기(초당 글자 수, 0이면 한꺼번에, 2026-11-28)
        public double CutSeconds { get; set; } // [조정값] 활동 컷 하나를 보여 주는 초(2배속이면 절반)
        public double BiasShare { get; set; }  // [조정값] 한 분류가 AP의 이 비율 이상이면 스케줄 표정이 ‘편중’
        public Dictionary<string, string> Faces { get; set; }  // 스케줄 표정: tired·bias·good·normal·low → 표정 id
        public List<string> GuestFaces { get; set; }           // 손님 표정 이름(이벤트표 speakerFace가 쓰는 것, 2026-11-20)
        public MotionBalance Motion { get; set; }              // 메인 화면 딸의 숨쉬기·눈 깜빡임(2026-12-22 시험, 04 275). 없으면 움직이지 않음
    }

    // [조정값] 딸 스탠딩의 작은 움직임. ‘움직임 줄이기’를 켜면 모두 멈춘다.
    public class MotionBalance
    {
        public double BreathAmount { get; set; }    // 숨쉴 때 키가 늘어나는 비율(0.006 = 0.6%)
        public double BreathSeconds { get; set; }   // 숨 한 번의 길이(초)
        public double SwayDegrees { get; set; }     // 몸이 좌우로 기우는 각도(도)
        public double SwaySeconds { get; set; }     // 기울기 한 번의 길이(초)
        public double BlinkMinSeconds { get; set; } // 다음 깜빡임까지 가장 짧은 간격(초)
        public double BlinkMaxSeconds { get; set; } // 가장 긴 간격(초)
        public double BlinkSeconds { get; set; }    // 눈을 감고 있는 시간(초)
    }

    public class GaugeWord
    {
        public int Min { get; set; }
        public string Word { get; set; }
    }

    // 규칙 12: 딸의 한마디
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class BubbleBalance
    {
        public int Cooldown { get; set; }                         // [조정값] 같은 한마디를 다시 쓰기까지 턴
        public Dictionary<string, int> QuietStages { get; set; }  // [조정값] 연령 단계 → 한마디가 나오는 확률(%). 없는 단계는 100
    }

    // 규칙 7: 손님 위기 에피소드 배분
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class CrisisBalance
    {
        public int PerTurn { get; set; }        // [조정값] 턴당 위기 에피소드 수
        public int Gap { get; set; }            // [조정값] 같은 손님의 위기 화와 화 사이 최소 턴
        public int YoungOnlyFrom { get; set; }  // [조정값] 이 친밀도 단계 이상의 에피소드는 마지막 연령 단계에만
    }

    // 규칙 12: 계절 정산 3줄(부모의 일기 문장)
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class HighlightBalance
    {
        public int Lines { get; set; }                          // [조정값] 요약 줄 수
        public int KeepReports { get; set; }                    // [조정값] 보관할 최근 턴 보고 수
        public Dictionary<string, string> Templates { get; set; } // 종류 → 일기 문장 틀
        public Dictionary<string, List<string>> StatLines { get; set; } // [조정값] 능력치 줄 변형: "<나이대>" 또는 "<능력치 id>.<나이대>" → 문장들(2026-12-09)
        public int MoneyUnusual { get; set; }                   // [조정값] 돈 줄을 쓰는 기준: 지난 보고 평균 변화와 이만큼 다를 때(2026-12-09)
    }

    // 규칙 10: 가까워진 엔딩
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class HintBalance
    {
        public string NearEndingFrom { get; set; }  // [조정값] 보이기 시작하는 연령 단계
        public int NearEndingCount { get; set; }    // [조정값] 못 연 엔딩 중 보여 줄 개수
        // 엔딩 힌트(규칙 9, 2026-12-09 기본안)
        public List<HintLevel> Levels { get; set; } // [조정값] 능력치 힌트 단계(지금÷필요 기준이 큰 것부터, 마지막은 0)
        public int MaxLines { get; set; }           // [조정값] 닫힘 줄에 보일 조건 수(가장 먼 것부터)
        public int TendencyFar { get; set; }        // [조정값] 성향 힌트가 ‘훨씬’이 되는 남은 칸
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class HintLevel
    {
        public double AtLeast { get; set; }   // 지금 값 ÷ 필요 값이 이 이상이면
        public string Text { get; set; }      // ‘○○이 ’ 뒤에 붙는 문구
    }

    // 규칙 11: 이사 후 1년 건너뛰기(2회차부터)
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class SkipYearBalance
    {
        public int Turns { get; set; }              // [조정값] 자동으로 진행할 턴 수
        public List<string> Schedule { get; set; }  // [조정값] 매 턴 넣을 일정("시간대:활동")
    }

    // 딸 스탠딩을 가게 장면에 크게 놓는 자리(docs/08-ui.md 4-1). 공통 캔버스를 배율만큼 키우고, 캔버스 바닥선을 화면의 floorY에 맞춘다.
    // floorY가 가게 장면 아래로 내려가면 다리 쪽이 잘려서 상반신이 크게 보인다.
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class StandingBalance
    {
        public float CanvasFloor { get; set; }                         // 공통 캔버스의 바닥선 높이(위에서부터 px, 06-art.md 규격)
        public Dictionary<string, StandingPlace> Daughter { get; set; } // 나이대 → 자리
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class StandingPlace
    {
        public float Scale { get; set; }   // [조정값] 화면 px ÷ 캔버스 px
        public float CenterX { get; set; } // [조정값] 가게 장면 안에서 몸 가운데의 가로 위치(px)
        public float FloorY { get; set; }  // [조정값] 가게 장면 위에서부터 바닥선까지(px). 장면 높이(992)보다 크면 다리가 잘림
        public float FigureTop { get; set; } // [조정값] 캔버스 높이 대비 머리 위 끝(0~1). 작은 칸(옷장 카드·새 게임 미리 보기)에서 위 빈 곳을 잘라 크게 보일 때(2026-12-09)
    }

    // 규칙 5: 딸의 옷. 화면이 스탠딩 그림을 고를 때 쓴다(docs/06-art.md "게임에 넣는 스탠딩")
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class WardrobeBalance
    {
        public string StandName { get; set; }                         // 딸 한 장짜리 그림 이름 틀(daughter_{stage}_stand_{outfit})
        public string DefaultOutfit { get; set; }                     // [조정값] 옷장이 생기기 전 기본 의상
        public Dictionary<string, string> SeasonVariant { get; set; } // [조정값] 그 계절 평상복 그림이 없을 때 대신 찾을 계절(동복·하복 두 장 시절의 그림)
        public Dictionary<string, int> RefuseStages { get; set; }      // [조정값] 연령 단계 → 골라 준 외출복을 거절할 확률(%)
        public string DelegateFrom { get; set; }                      // [조정값] ‘딸에게 맡기기’가 열리는 연령 단계
        public string SickOutfit { get; set; }                        // 앓아누운 동안 보여 줄 옷(이벤트표 outfit과 같은 이름 규칙, 예 sleep, 2026-11-26)
    }

    // 규칙 8-1: 연령 단계. 순서대로 적고, 앞에서부터 턴 수를 더해 지금 단계를 정한다.
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class StageBalance
    {
        public string Id { get; set; }               // child / teen / young
        public int Turns { get; set; }               // 이 단계의 턴 수
    }

    // 규칙 11: 저장 칸
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class SaveBalance
    {
        public int ManualSlots { get; set; }         // [조정값] 수동 저장 칸 수
    }

    // 규칙 9: 엔딩 회고
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class EndingBalance
    {
        public int MemoryCount { get; set; }         // [조정값] 회고에서 연령 단계마다 다시 보여 줄 기억 수
        public List<BondLine> BondLines { get; set; } // [조정값] 유대에 따른 부모의 마지막 대사
        public int AfterwordLevel { get; set; }      // [조정값] 회고의 손님 후일담에 나오는 친밀도 단계
        // 딸의 편지(규칙 9, 2026-12-09 기본안)
        public string LetterHead { get; set; }                 // [조정값] 머리말(예 {parent}에게.)
        public List<LetterOpener> LetterOpeners { get; set; }  // [조정값] 단계마다 여는 말
        public List<BondLine> LetterClosings { get; set; }     // [조정값] 유대에 따른 맺음말(bondLines와 같은 방식)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class LetterOpener
    {
        public string Stage { get; set; }
        public string Text { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class BondLine
    {
        public int MinBond { get; set; }
        public string Text { get; set; }
    }

    // 규칙 4-2: 의뢰함과 의뢰 해결 보상. 모두 [조정값]
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class RequestBalance
    {
        public int MaxOpen { get; set; }             // [조정값] 의뢰함 최대 건수
        public int ParentIntimacy { get; set; }      // [조정값] 부모가 해결했을 때 친밀도
        public int DaughterIntimacy { get; set; }    // [조정값] 딸이 해결했을 때 친밀도(선택지 효과와 별도)
        public int DaughterReputation { get; set; }  // [조정값] 딸이 해결했을 때 평판
    }

    // 규칙 0: 시간대와 AP
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class ScheduleBalance
    {
        // 연령 단계 → 시간대 → AP 한도
        public Dictionary<string, Dictionary<string, int>> ApByStage { get; set; }
        public int UnusedApFatigue { get; set; }
        public int HighFatigueApPenalty { get; set; }
        // 실행 순서대로 적힌 시간대(아침 → 낮 → 저녁)
        public Dictionary<string, BandBalance> Bands { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class BandBalance
    {
        public string Name { get; set; }
        public bool Dusk { get; set; }   // 저녁 시간대(저녁 그림·저녁 이벤트·저녁 칸 모양)
        public Dictionary<string, int> GuestKindWeight { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class PrototypeBalance
    {
        public int Turns { get; set; }
        public int StartAge { get; set; }
        public List<string> Seasons { get; set; }
        public int IntimacyMaxLevel { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class EconomyBalance
    {
        public int StartMoney { get; set; }
        public int ShopBaseIncome { get; set; }
        public int IncomePerReputationLevel { get; set; }
        public int IncomePerReputationMax { get; set; }
        public int LivingCost { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class GrowthBalance
    {
        public List<double> MasteryMultipliers { get; set; }
        public Dictionary<string, double> Mood { get; set; }
        public int FatigueThreshold { get; set; }
        public double FatiguePenalty { get; set; }
        public double RandomRange { get; set; }
        public List<TalentBalance> Talent { get; set; }
        public List<double> RepeatInTurn { get; set; }   // [조정값] 한 턴 안 같은 활동 n번째의 주 능력치 배율(2026-12-09, 규칙 1). 목록보다 많으면 마지막 값
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class TalentBalance
    {
        [JsonProperty("if")] public string Condition { get; set; }
        public string Category { get; set; }      // 활동 분류. null이면 모든 활동(숙련 승급 재능용)
        public double Multiplier { get; set; }    // [조정값] 그 분류 주 능력치 배율(1이면 없음)
        [JsonProperty(Required = Required.Default)]
        public int MasteryStep { get; set; }      // [조정값] 숙련 승급 기준을 몇 회 앞당길지(감성 200 재능, 2026-11-24). 없으면 0
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class FatigueBalance
    {
        public int TurnDecay { get; set; }
        public int CollapseAt { get; set; }
        public string CollapseLock { get; set; }
        public string CollapseEffects { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class MoodBalance
    {
        public int Min { get; set; }
        public int Max { get; set; }
        public int Good { get; set; }
        public int Low { get; set; }
        public int DecayPerTurn { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    // 지난 회차 기록(규칙 12 육아 일기, 2026-11-24)
    public class ArchiveBalance
    {
        public int TopStats { get; set; }   // [조정값] 회차 요약에 남길 능력치 상위 개수
    }

    // 시작 혜택(규칙 11, 2026-11-20): 엔딩을 고를 때 받는 추억 포인트
    public class PerksBalance
    {
        public int PointsPerEnding { get; set; }   // [조정값]
        public int NewEndingBonus { get; set; }    // [조정값] 처음 보는 엔딩이면 더 받음
    }

    public class TendencyBalance
    {
        public int Min { get; set; }
        public int Max { get; set; }
        public List<TendencyAxis> Axes { get; set; } = new List<TendencyAxis>();   // 축과 양 끝 이름(규칙 6)
        public int PerTurn { get; set; } = 1;       // [조정값] 활동으로 한 턴에 움직이는 최대 칸
        public int StartShift { get; set; } = 3;    // [조정값] 새 게임 시작 성향 칸 수
    }

    // 타이틀 그림 돌려쓰기(04 236, 2026-12-10 확정): 켤 때마다 목록에서 하나, 바로 전 그림은 빼고
    public class TitleBalance
    {
        public List<string> Arts { get; set; } = new List<string>();   // [조정값] 돌려쓸 그림 이름(Assets/Art/Screens)
    }

    // 축제 판정(규칙 7)
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class FestivalBalance
    {
        public string Season { get; set; }                 // 축제가 열리는 계절
        public int Luck { get; set; }                      // [조정값] 점수에 더하는 운(0~luck)
        public int AudienceLevel { get; set; }             // [조정값] 관객으로 오는 손님의 친밀도 단계
        public List<FestivalEntry> Entries { get; set; }   // 출품 부문
        public List<FestivalGrade> Grades { get; set; }    // 높은 상부터. 마지막은 기준 없는 참가상
        public string PrepFlag { get; set; }               // 출품 준비를 사면 켜지는 플래그(판정 뒤 꺼짐, 규칙 5). 비우면 준비 없음
        public int PrepBonus { get; set; }                 // [조정값] 출품 준비가 있으면 점수에 더함
        public Dictionary<string, string> Cg { get; set; } // 축제 결과 장면에 깔 그림 이름(연령 단계 → 그림, 없는 단계는 그림 없이. 2026-12-09 단계별로, 08 4-5-1)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class FestivalEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Stat { get; set; }        // 이 부문의 점수가 되는 능력치
        public string FromStage { get; set; }   // 이 연령 단계부터 열림
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class FestivalGrade
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public Dictionary<string, int> Min { get; set; } = new Dictionary<string, int>();   // [조정값] 연령 단계 → 기준 점수
        public string Effects { get; set; }                                                 // [조정값] 상 효과
    }

    // 성장통 종류(규칙 3-1): 있는 동안 턴마다 perTurn, maxTurns 뒤 저절로 풀림, 타이르면 resolveEffects
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class GrowingPainDef
    {
        public string Id { get; set; }
        public string Name { get; set; }             // 화면에 보일 말(‘조금 토라져 있어요’)
        public string PerTurn { get; set; }          // [조정값] 턴마다 효과
        public int MaxTurns { get; set; }            // [조정값] 저절로 풀리기까지 턴
        public string ResolveEffects { get; set; }   // [조정값] 타이르기로 풀렸을 때 효과
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class TendencyAxis
    {
        public string Id { get; set; }
        public string Low { get; set; }    // − 쪽 이름(내향, 현실)
        public string High { get; set; }   // + 쪽 이름(외향, 몽상)
        public string LowLike { get; set; }   // 엔딩 힌트의 − 쪽 방향 말(혼자 있는 걸 좋아하는, 2026-12-09)
        public string HighLike { get; set; }  // 엔딩 힌트의 + 쪽 방향 말(바깥을 좋아하는)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class GuestBalance
    {
        public List<int> IntimacyThresholds { get; set; }
        public List<int> ReputationThresholds { get; set; }
        public int IdleVisitChance { get; set; }
        public int GiftLiked { get; set; }
        public int GiftNormal { get; set; }
        public int GiftPerTurn { get; set; }     // [조정값] 같은 손님에게 한 턴에 줄 수 있는 선물 개수(2026-12-22). 0이면 제한 없음
        public int ScenesPerTurn { get; set; }   // [조정값] 응대 장면(새 의뢰) 턴당 최대
        public int GiftLevel { get; set; }       // [조정값] 손님이 선물을 주는 친밀도 단계
        public int GiftShelf { get; set; }       // [조정값] 가게 선반의 선물 칸 수
        public int GreetYears { get; set; }      // [조정값] 인사 방문이 오는 햇수(처음 n년, 계절마다 못 만난 손님 1명, 2026-12-09). 0이면 없음
        public int OutingMeetChance { get; set; } // [조정값] 손님표 meetAt 장소로 외출할 때 처음 만날 확률 %(2026-12-09)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class EventBalance
    {
        public int MaxAfterSettle { get; set; }
        public int MaxDuring { get; set; }
        public List<string> PriorityOrder { get; set; }
        public int GuestCarryOver { get; set; }
        public int DailyCooldown { get; set; }
    }
}
