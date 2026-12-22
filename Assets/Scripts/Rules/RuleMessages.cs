using System.Collections.Generic;

// 규칙 계층이 이벤트 버스로 알리는 일들. 화면과 텍스트 실행 경로는 이것을 구독해서 보여준다.
namespace MysteryShop.Rules
{
    public class StatChange
    {
        public string Stat;
        public int Delta;
    }

    public class ActivityResolved
    {
        public string Band;
        public string ActivityId;
        public bool Locked;
        public List<StatChange> Changes = new List<StatChange>();
        public int FatigueDelta;
        public int MoneyDelta;
        public int MasteryLevel;
        public int MasteryBefore;  // 활동 전 숙련 단계(정산 줄 ‘처음 오른 숙련’, 2026-12-09)
        public int RepeatIndex;    // 이번 턴 같은 활동 몇 번째인지(0부터). 1 이상이면 주 능력치가 줄어듦(규칙 1)
    }

    public class UnusedApRecovered
    {
        public int Ap;
        public int FatigueDelta;
    }

    public class IncomeSettled
    {
        public int ShopIncome;
        public int LivingCost;
    }

    public class ChildCollapsed { }

    public class ApPenaltyScheduled
    {
        public int Amount;
    }

    public class TurnEnded
    {
        public int Turn;
    }

    public class AgeStageChanged
    {
        public string From;
        public string To;
        public int Age;
    }

    public class LocationUnlocked
    {
        public string LocationId;
    }

    public class TraitGained
    {
        public string TraitId;
    }

    public class GuestVisited
    {
        public string GuestId;
        public string Band;      // 정산 후 방문이면 null
        public bool Scene;       // 응대 장면으로 보여 줌(새 의뢰가 들어올 때). false면 ‘단골 ○○가 다녀갔어요’ 알림(규칙 4)
        public string Meeting;   // 처음 만남(2026-12-09): Greeting 인사 방문, Outing 외출에서 만남. 가게·단골 방문은 null
        public const string Greeting = "greet";
        public const string Outing = "outing";
        public const string Shop = "shop";       // 가게 일을 하다 처음 들름(2026-12-22, 04 278)
    }

    public class RequestReceived
    {
        public string RequestId;
        public string GuestId;
        public bool Scene;       // 응대 장면(턴당 최대 개수 안). false면 알림으로 받고 의뢰함에는 그대로 들어감
    }

    public class RequestResolved
    {
        public string RequestId;
        public string GuestId;
        public bool ByDaughter;  // false면 시간이 지나 부모가 해결
        public int Reward;
        public int Choice;       // 딸이 고른 방식(0부터). 부모가 해결했거나 고를 수 있는 것이 없으면 -1
    }

    public class EventPlayed
    {
        public string EventId;
        public string Timing;    // during / after / opening
        public int Choice;
        public bool SeenBefore;  // 이전 회차에 본 이벤트(설정에 따라 화면이 자동으로 넘김)
    }

    public class EventDropped
    {
        public string EventId;
        public string Reason;
    }

    public class ParentTalked
    {
        public string Kind;      // praise / scold / listen
        public string Hint;      // 이야기 듣기의 힌트 1줄(없으면 빈 문자열)
        public string Topic;     // 딸이 꺼낸 이야기(대화 풀의 이벤트 id)
    }

    // 계획 단계 시작: 딸이 할 말이 있어 대화가 열림(규칙 3)
    public class TalkOffered
    {
        public string EventId;
        public string Line;      // 딸이 꺼내는 첫마디({parent} 등을 바꾼 글)
        public string AgeStage;  // 첫 연출이 나이마다 다름
    }

    // 딸의 한마디(규칙 12)
    public class BubbleShown
    {
        public string Screen;
        public string BubbleId;
        public string Face;
        public string Text;
    }

    // 새 게임에 켠 시작 혜택(규칙 11)
    public class PerksApplied
    {
        public List<string> PerkIds = new List<string>();
    }

    // 축제 판정 결과(규칙 7). 작년 결과가 없으면 PrevGradeId는 null
    public class FestivalJudged
    {
        public string EntryId;
        public string GradeId;
        public string PrevGradeId;
        public int Score;
        public List<string> Audience = new List<string>();
    }

    // 친밀도 단계에 이른 손님이 선물을 줌(규칙 4)
    public class GiftReceived
    {
        public string GuestId;
        public string DecorId;
    }

    // 가게 장식이 바뀜(규칙 12)
    public class DecorChanged
    {
        public List<string> Added = new List<string>();
        public List<string> Removed = new List<string>();
    }

    // 키 재기 기둥에 한 줄
    public class HeightMarked
    {
        public int Age;
    }

    // 계절 정산 3줄(부모의 일기 문장)과 계절 마무리 그림
    public class SeasonSummarized
    {
        public int Turn;
        public List<string> Lines = new List<string>();
        public string WrapUpImage;
    }

    // 생일 사진 한 장
    public class PhotoTaken
    {
        public int Age;
    }

    // 연령 단계가 바뀌어 이전 단계 옷이 작아짐
    public class OutfitsOutgrown
    {
        public List<string> Outfits = new List<string>();
    }

    // 옷장에서 옷을 고름(규칙 5). 사춘기에는 딸이 다른 옷을 고를 수 있음
    public class OutfitChosen
    {
        public string Asked;      // 골라 준 옷(null = 계절 평상복)
        public string Worn;       // 실제로 입은 옷
        public bool Refused;      // “이건 좀…”
        public bool ByChild;      // 딸에게 맡김
        public string Problem;    // 입을 수 없으면 이유(그때는 알리지 않음)
    }

    // 성향이 움직임(규칙 6): 활동(턴 끝)·시작 성향
    public class TendencyShifted
    {
        public string Axis;
        public int Delta;
        public int Value;
    }

    // 시장에서 물건을 삼
    public class ItemBought
    {
        public string ItemId;
        public int Price;
    }

    // 2회차: 이사 후 1년 건너뛰기를 마침
    public class YearSkipped
    {
        public int Turns;
    }

    public class EndingReached { }

    public class EndingChosen
    {
        public string EndingId;
        public bool NewInGallery;
        public int Grade;   // 엔딩 등급 1~3(규칙 9-2)
    }

    public class GameSaved
    {
        public string Slot;
    }

    public class GiftGiven
    {
        public string GuestId;
        public string ItemId;
        public int Intimacy;
    }
}
