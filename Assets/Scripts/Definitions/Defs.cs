using System.Collections.Generic;
using Newtonsoft.Json;

// 정의 계층: docs/03-data-format.md의 데이터 표를 그대로 옮긴 읽기 전용 데이터(Type Object).
// ItemRequired: 열이 빠진 표는 로드 단계에서 오류로 잡는다. 값이 null인 것은 허용한다.
namespace MysteryShop.Definitions
{
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class StatDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Group { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
        [JsonProperty(Required = Required.Default)] public Dictionary<string, int> Cap { get; set; }
        public int Order { get; set; }
        public string Display { get; set; }  // graph(상태 화면의 칠각형 그래프) / bar(막대)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class StatAmount
    {
        public string Stat { get; set; }
        public int Amount { get; set; }
    }

    // 부 능력치: 공식 없이 최소~최대 사이의 무작위 정수로 오른다.
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class StatRange
    {
        public string Stat { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class ActivityDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Ap { get; set; }
        public List<string> Bands { get; set; }
        public int Cost { get; set; }
        public int Wage { get; set; }
        public StatAmount Primary { get; set; }
        public StatRange Secondary { get; set; }
        public List<StatAmount> Decrease { get; set; }
        public int Fatigue { get; set; }
        public string Unlock { get; set; }
        public List<int> MasteryThresholds { get; set; }
        public bool DrawsGuest { get; set; }
        public string Location { get; set; }
        public string Cut { get; set; }
        // 1회마다 성장 계산 뒤에 적용하는 효과(손님 돕기의 친밀도 등)
        public string Effects { get; set; }
        // 배치할 때 대상을 고르는 활동이면 그 종류("request" = 의뢰함의 의뢰), 아니면 null
        public string Targets { get; set; }
        public string Card { get; set; }     // 스케줄 화면의 카드 그림 이름
        public string Summary { get; set; }  // 말로 된 짧은 설명(‘지성이 올라요’)
        public string Tend { get; set; }     // 이 활동이 미는 성향(예 "extrovert+1"), 턴 끝에 축마다 합의 부호로 1칸(규칙 6)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class GuestDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; }
        public string Visit { get; set; }
        public int Weight { get; set; }
        public string Likes { get; set; }
        public Dictionary<string, string> Episodes { get; set; }
        public string Standing { get; set; }
        public string Gift { get; set; }       // 친밀도 3단계에서 주는 선물의 장식 id(decor 표)
        public string Afterword { get; set; }  // 엔딩 회고의 손님 후일담 한 줄
        [JsonProperty(Required = Required.Default)]
        public string MeetAt { get; set; }     // 처음 만날 수 있는 외출 장소 id(규칙 4, 2026-12-09). 없으면 외출로는 만나지 않음
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class ChoiceDef
    {
        public string Text { get; set; }
        public string Condition { get; set; }
        public string Effects { get; set; }
        public string Tag { get; set; }   // 화면에 붙일 표시: 능력치 id(‘○○ 충족·부족’), glad(반가운 대답), 없으면 null
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class RequestDef
    {
        public string Id { get; set; }
        public string Guest { get; set; }
        public string Appear { get; set; }
        public int Reward { get; set; }      // [조정값] 보상 금액(부모·딸 공통)
        public int Deadline { get; set; }    // [조정값] 접수 후 부모가 해결하기까지 턴 수
        public string Growth { get; set; }   // [조정값] 딸이 해냈을 때의 기본 성장(효과 문자열)
        public List<string> Lines { get; set; }
        public List<ChoiceDef> Choices { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class EventDef
    {
        public string Id { get; set; }
        public string Kind { get; set; }
        public string Timing { get; set; }
        public string Condition { get; set; }
        // 강제 이벤트: 턴당 개수에 세지 않고 정산 후 가장 먼저 재생
        public bool Forced { get; set; }
        public int Priority { get; set; }
        public string Repeat { get; set; }
        public int CarryOver { get; set; }
        public string Speaker { get; set; }  // 대사 창에 세울 손님 id(없으면 null). 화면만 쓴다
        public string SpeakerFace { get; set; }  // 그 손님의 표정(presentation.guestFaces, 비우면 normal). 화면만 쓴다
        public bool Crisis { get; set; }     // 손님 위기 에피소드(배분 규칙, 규칙 7)
        public List<string> Lines { get; set; }
        public List<ChoiceDef> Choices { get; set; }
        public string Effects { get; set; }
        public bool Memory { get; set; }
        public string Cg { get; set; }
        // 딸의 편지 문장(기억을 남기는 이벤트만, 2026-12-09). 다른 이벤트는 칸이 없어도 된다
        [JsonProperty(Required = Required.Default)]
        public string Letter { get; set; }
        public string Outfit { get; set; }   // 그 장면 동안만 보여 줄 옷(복장 id에서 단계 앞머리를 뗀 이름, 예 event_hanbok). 화면만 쓴다, null 가능(2026-11-26)
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class ItemDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public int Price { get; set; }
        public string Sell { get; set; }
        public string Use { get; set; }
        public List<string> LikedBy { get; set; }
        public string Outfit { get; set; }   // 의상이면 outfits 표의 id
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class TraitModifier
    {
        public string Type { get; set; }
        public string Target { get; set; }
        public double Value { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class TraitDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Gain { get; set; }
        public TraitModifier Modifier { get; set; }
        public string Description { get; set; }
    }

    // 시작 혜택(규칙 11, 2026-11-20): 추억 포인트로 새 게임마다 골라 켠다
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class PerkDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Unlock { get; set; }          // [C] meta:·runs>=만. 비우면 처음부터 열림
        public string Hint { get; set; }            // 잠겼을 때 보일 말. 비우면 조건 Describe
        public int Cost { get; set; }               // 추억 포인트
        public string Start { get; set; }           // [E] 새 게임 직후 한 번
        public TraitModifier Modifier { get; set; } // 회차 내내(특성과 같은 모양). null 가능
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class LocationDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Unlock { get; set; }
        public List<string> RandomEvents { get; set; }
        public List<string> DuskEvents { get; set; } = new List<string>();   // 저녁에 넣은 외출(저녁 산책) 때만 굴림, 비면 RandomEvents
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class EndingDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Group { get; set; }
        public string Requires { get; set; }
        public string ChildWish { get; set; }
        public int Order { get; set; }
        public bool Hidden { get; set; }
        public string Hint { get; set; }
        public string Cg { get; set; }
        public List<string> Epilogue { get; set; }
        public string Dream { get; set; }   // 청년기 진입 때 딸이 말하는 꿈 한 줄(대사 변수 {dream}, 규칙 10). 비면 후보 아님
        // 엔딩 등급(규칙 9-2, 2026-11-26). 없으면 언제나 1단계
        [JsonProperty(Required = Required.Default)]
        public EndingGradeDef Grade { get; set; }
        // 단계별 엔딩 한 줄 [[1단계], [2단계], [3단계]]. 없으면 Epilogue
        [JsonProperty(Required = Required.Default)]
        public List<List<string>> EpilogueByGrade { get; set; }
    }

    // 엔딩 등급 점수와 기준(규칙 9-2)
    public class EndingGradeDef
    {
        public string By { get; set; }            // stat:<성장 능력치 id> 또는 gauge:<관리 게이지 id>
        public List<int> Steps { get; set; }      // [조정값] [2단계 기준, 3단계 기준]
        // 여러 조건을 함께 거는 기준(2026-12-09): [2단계 조건, 3단계 조건]. 있으면 by·steps 대신 쓴다
        [JsonProperty(Required = Required.Default)]
        public List<string> Conditions { get; set; }   // [조정값] 조건 문자열
    }

    // 가게 장식(규칙 12): 계절 상품·손님 선물·진열장·특별한 날·트로피·가게 꾸미기
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class DecorDef
    {
        public const string GiftKind = "gift";
        public static readonly string[] Kinds = { "season", GiftKind, "showcase", "special", "trophy", "custom" };
        public static readonly string[] Slots = { "top", "middle", "showcase", "wall" };

        public string Id { get; set; }
        public string Kind { get; set; }
        public string Slot { get; set; }
        public string Condition { get; set; }   // 보일 때(손님 선물은 받은 뒤 선반 칸 안에 들 때만)
        public string Image { get; set; }
        public int Order { get; set; }
    }

    // 복장(규칙 5). 그림 연결은 M9
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class OutfitDef
    {
        public const string Casual = "casual";
        public const string Outing = "outing";
        public const string DefaultSource = "default";
        public static readonly string[] Kinds = { Casual, "work", "outing", "event", "sleep", "uniform" };

        public string Id { get; set; }
        public string Name { get; set; }    // 옷장·시장에 보일 이름(2026-11-26)
        public string Stage { get; set; }
        public string Kind { get; set; }
        public string Season { get; set; }   // 평상복이면 계절, 아니면 null
        public string Source { get; set; }   // default 또는 아이템 id
        public TraitModifier Modifier { get; set; }  // 외출복만, 입고 있는 동안 회차 내 배율(특성과 같은 모양, 2026-11-24). null 가능
        public string Image { get; set; }
    }

    // 딸의 한마디(규칙 12)
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class BubbleDef
    {
        public static readonly string[] Screens = { "main", "schedule", "status" };

        public string Id { get; set; }
        public string Screen { get; set; }
        public string Condition { get; set; }
        public int Priority { get; set; }    // 작을수록 먼저
        public string Face { get; set; }
        public string Text { get; set; }
        [JsonProperty(Required = Required.Default)]
        public bool Once { get; set; }       // 회차에 한 번만(기억 콜백 한마디, 2026-12-09)
    }

    // 계절표(규칙 12): 화면 색 보정, 날리는 것, 창밖·정산 그림, 음악
    [JsonObject(ItemRequired = Required.AllowNull)]
    public class SeasonDef
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public TintDef Tint { get; set; }
        public string Particle { get; set; }
        public Dictionary<string, string> Window { get; set; }  // day / dusk → 창밖 그림
        public Dictionary<string, string> WrapUp { get; set; }  // 연령 단계 → 계절 마무리 그림
        public string Bgm { get; set; }
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class TintDef
    {
        public string Color { get; set; }
        public double Opacity { get; set; }   // [조정값] 화면 색 보정 불투명도
    }

    [JsonObject(ItemRequired = Required.AllowNull)]
    public class FlagPrefixDef
    {
        public string Prefix { get; set; }
        public string Meaning { get; set; }
        public string UsedBy { get; set; }
    }
}
