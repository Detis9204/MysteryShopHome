using System.Collections.Generic;

// 상태 계층: 세이브 대상. 로직을 넣지 않는다.
namespace MysteryShop.State
{
    // 한 회차의 상태. 회차가 끝나면 버린다.
    public class GameState
    {
        public Profile Profile = new Profile();
        public Calendar Calendar = new Calendar();
        public Child Child = new Child();
        public Wallet Wallet = new Wallet();
        public Dictionary<string, int> Inventory = new Dictionary<string, int>();
        public Shop Shop = new Shop();
        public Dictionary<string, int> GuestRelations = new Dictionary<string, int>();
        public HashSet<string> Flags = new HashSet<string>();
        public Dictionary<string, int> Counters = new Dictionary<string, int>();
        public List<string> MemoryLog = new List<string>();
        // 기억 태그 → 그 기억이 생긴 때의 연령 단계(회고에서 단계별로 고를 때 씀)
        public Dictionary<string, string> MemoryStage = new Dictionary<string, string>();
        public World World = new World();
        public uint RngState = 1;
        // 규칙 12: 최근 턴의 보고(정산 3줄·한마디가 읽음), 가족 앨범, 육아 일기, 가게 장식, 옷장
        public List<TurnReport> Reports = new List<TurnReport>();
        public List<AlbumPhoto> Album = new List<AlbumPhoto>();
        public List<DiaryEntry> Diary = new List<DiaryEntry>();
        public ShopDecor ShopDecor = new ShopDecor();
        public Wardrobe Wardrobe = new Wardrobe();
        // 이 회차에 켠 시작 혜택(규칙 11). 배율이 회차 내내 걸린다. 예전 세이브에는 없어 빈 목록
        public HashSet<string> Perks = new HashSet<string>();
    }

    // 이번 턴에 일어난 일(정산 3줄을 고르는 재료). 최근 몇 턴만 보관한다.
    public class TurnReport
    {
        public int Turn;
        public string Season;
        public Dictionary<string, int> StatDelta = new Dictionary<string, int>();
        public int MoneyBefore;
        public int MoneyAfter;
        public int ReputationLevel;      // 0이면 오르지 않음, 아니면 오른 단계
        public List<string> NewGuests = new List<string>();
        public List<string> OpenedEndings = new List<string>();
        public List<string> Activities = new List<string>();
        public Dictionary<string, int> MasteryUp = new Dictionary<string, int>();   // 이번 턴 숙련이 오른 활동 → 새 단계(2026-12-09)
        public Dictionary<string, int> Milestones = new Dictionary<string, int>();  // 이번 턴 처음 넘은 능력치 100 단위(능력치 → 100·200…)
    }

    // 생일 사진 한 장: 그때의 옷·계절·가게 모습
    public class AlbumPhoto
    {
        public int Turn;
        public int Age;
        public string Season;
        public string AgeStage;
        public string Outfit;
        public List<string> Decor = new List<string>();
    }

    public class DiaryEntry
    {
        public int Turn;
        public string Season;
        public int Age;
        public List<string> Lines = new List<string>();
    }

    public class ShopDecor
    {
        public List<string> Visible = new List<string>();         // 지금 가게에 보이는 장식 id(손님 선물 포함)
        public List<string> GiftsReceived = new List<string>();   // 받은 순서대로 손님 id
        public List<int> HeightMarks = new List<int>();           // 키 재기 기둥에 그은 나이
    }

    public class Wardrobe
    {
        public HashSet<string> Owned = new HashSet<string>();     // 가진 옷(outfits id)
        public HashSet<string> Outgrown = new HashSet<string>();  // 작아진 옷(이전 연령 단계)
    }

    // 새 게임 설정
    public class Profile
    {
        public string ChildName = "하루";
        public string Parent = "mom";   // mom / dad
        public string ParentName = "";  // 손님들이 부르는 이름(없으면 ‘사장님’)
        // 생일 계절. 새 게임 설정에서 고른다(아래는 고르지 않았을 때의 값)
        public string ParentBirthSeason = "autumn";
        public string ChildBirthSeason = "summer";
        // 2회차부터: 이사 후 1년 건너뛰기를 골랐는지(첫 턴에 진행자가 처리하고 끈다)
        public bool SkipFirstYear;
    }

    public class Calendar
    {
        public int Turn = 1;
        public string Season = "spring";
        public int Age = 9;
        public string AgeStage = "child";
    }

    public class Child
    {
        public Dictionary<string, int> Stats = new Dictionary<string, int>();
        public int Fatigue;
        public int Bond;
        public int Mood;
        // 능력치표에 더한 그 밖의 관리 게이지(04 269). 예전 세이브에는 없어 빈 채로 시작
        public Dictionary<string, int> Gauges = new Dictionary<string, int>();
        public Dictionary<string, int> Tendencies = new Dictionary<string, int>();
        public string GrowingPain;       // 지금 성장통 종류(없으면 null, 규칙 3-1). 예전 세이브에는 없어 null
        public int GrowingPainTurns;     // 그 성장통이 지난 턴 수
        public HashSet<string> Traits = new HashSet<string>();
        public Dictionary<string, int> Mastery = new Dictionary<string, int>();
        // 활동별 실행 횟수(숙련 승급용). 활동 id와 분류 이름이 같아도 섞이지 않게 Counters와 따로 둔다.
        public Dictionary<string, int> ActivityRuns = new Dictionary<string, int>();
        public string Outfit;
    }

    public class Wallet
    {
        public int Money;
    }

    public class Shop
    {
        public int ReputationPoints;
    }

    public class World
    {
        public HashSet<string> UnlockedLocations = new HashSet<string>();
        public List<ScheduledEvent> EventQueue = new List<ScheduledEvent>();
        // 앓아눕기: 다음 턴 아침 시간대 전체를 이 활동으로 고정
        public string LockedSlot;
        // 피로가 높게 끝난 턴의 다음 턴에 줄어드는 AP(어느 시간대에서 뺄지는 계획 때 고름)
        public int PendingApPenalty;
        // 이벤트 id → 마지막으로 재생한 턴(한 번만 나오는 이벤트, 대기 턴 판정용)
        public Dictionary<string, int> EventLastTurn = new Dictionary<string, int>();
        // 의뢰함: 손님이 맡기고 간 아직 해결되지 않은 의뢰
        public List<OpenRequest> OpenRequests = new List<OpenRequest>();
        // 부모 대화를 마지막으로 한 턴(턴마다 1회)
        public int TalkedTurn;
        // 이번 턴에 딸이 꺼낼 이야기(대화 풀의 이벤트 id). 없으면 이번 턴엔 대화가 열리지 않음
        public string TalkTopic;
        // 대화가 마지막으로 열린 턴(공백이 길면 일상 대화를 연다)
        public int TalkOfferedTurn;
        public bool Tutorial;            // 이 회차가 튜토리얼을 하는지(새 게임 때 정함, 규칙 11). 예전 세이브는 false
        public int TutorialSeenTurn;     // 안내 카드를 닫은 턴(그 턴에는 다시 띄우지 않음)
        // 한마디 id → 마지막으로 쓴 턴
        public Dictionary<string, int> BubbleLastTurn = new Dictionary<string, int>();
        // 이번 턴 메인 화면의 한마디(턴마다 한 번 고름)
        public int MainBubbleTurn;
        public string MainBubbleId;
        // 메인 밖 화면(스케줄·상태)의 이번 턴 한마디: 화면 이름 → 고른 턴 / 고른 한마디 id(안 뽑혔으면 null). 예전 세이브는 빈 표(04 252)
        public Dictionary<string, int> ScreenBubbleTurn = new Dictionary<string, int>();
        public Dictionary<string, string> ScreenBubbleId = new Dictionary<string, string>();
        // 위기 에피소드를 마지막으로 재생한 턴, 손님별 마지막 위기 턴
        public int CrisisLastTurn;
        public Dictionary<string, int> GuestCrisisTurn = new Dictionary<string, int>();
        // 이번 턴에 보여 준 응대 장면 수(턴이 시작될 때 0)
        public int GuestScenes;
        // 지난 턴 일정("시간대:활동"). ‘지난 계절과 같게’가 읽는다
        public List<string> LastSchedule = new List<string>();
        // 축제 결과(규칙 7). 나이마다 하나. 예전 세이브에는 없어 빈 목록
        public List<FestivalResult> FestivalResults = new List<FestivalResult>();
        // 이번 턴에 활동별로 몇 번 했는지(같은 활동 체감, 규칙 1, 2026-12-09). 실행을 시작할 때 비운다. 예전 세이브에는 없어 빈 사전
        public Dictionary<string, int> RunsThisTurn = new Dictionary<string, int>();
        // 이번 턴에 손님별로 선물을 몇 개 줬는지(규칙 4, 2026-12-22). 하루를 시작할 때 비운다. 예전 세이브에는 없어 빈 사전
        public Dictionary<string, int> GiftsThisTurn = new Dictionary<string, int>();
        // 능력치마다 정산 줄로 알린 가장 높은 100 단위(‘처음 넘은’ 판정, 2026-12-09). 예전 세이브에는 없어 빈 사전
        public Dictionary<string, int> StatMilestones = new Dictionary<string, int>();
    }

    public class FestivalResult
    {
        public int Age;
        public string Entry;
        public string Grade;
        public int Score;
    }

    public class OpenRequest
    {
        public string RequestId;
        public string GuestId;
        public int ReceivedTurn;
    }

    public class ScheduledEvent
    {
        public string EventId;
        public int QueuedTurn;
    }

    // 모든 회차에 걸쳐 남는 기록. GameState와 따로 저장한다.
    public class MetaProgress
    {
        public HashSet<string> EndingGallery = new HashSet<string>();
        public HashSet<string> GuestDex = new HashSet<string>();
        public HashSet<string> Unlocks = new HashSet<string>();
        public MetaSettings Settings = new MetaSettings();
        // 한 번이라도 본 이벤트(다회차의 본 이벤트 자동 넘김)
        public HashSet<string> SeenEvents = new HashSet<string>();
        // 엔딩 때 딸이 가진 특성(규칙 11, 시작 혜택의 열림 조건 meta:가 읽음). 예전 meta.json에는 없어 빈 목록
        public HashSet<string> InheritableTraits = new HashSet<string>();
        // 추억 포인트 총량(쓰면 사라지지 않음)과 끝낸 회차 수(엔딩을 고른 횟수). 예전 meta.json에는 없어 0
        public int MemoryPoints;
        public int Runs;
        // 지난 회차 기록(엔딩을 고를 때 한 권씩, 규칙 12 육아 일기). 예전 meta.json에는 없어 빈 목록
        public List<RunRecord> RunRecords = new List<RunRecord>();
        // 엔딩마다 본 등급 중 가장 높은 것(규칙 9-2). 예전 meta.json에는 없어 빈 목록 → 본 엔딩은 1단계로 본다
        public Dictionary<string, int> EndingGrades = new Dictionary<string, int>();
        // 지난번 켰을 때 타이틀 그림(04 236, 같은 그림이 연달아 나오지 않게). 예전 meta.json에는 없어 null
        public string LastTitleArt;
    }

    // 한 회차의 기록: 기록실 ‘키운 기록’과 엔딩 상세가 읽는다
    public class RunRecord
    {
        public int Run;                 // 몇 번째로 끝낸 회차인지(1부터)
        public string EndingId;
        public string ChildName;
        public string Parent;           // mom·dad
        public string ParentName;
        public Dictionary<string, int> TopStats = new Dictionary<string, int>();   // 능력치 상위(높은 순)
        public List<string> CloseGuests = new List<string>();                     // 후일담 단계 이상인 손님
        public string TopActivity;      // 가장 많이 한 활동 id(없으면 null)
        public List<AlbumPhoto> Album = new List<AlbumPhoto>();
        public List<DiaryEntry> Diary = new List<DiaryEntry>();
        public int Grade;               // 그 회차 엔딩 등급(규칙 9-2). 예전 기록은 0 → 1단계로 본다
    }

    // 회차와 상관없이 남는 설정
    public class MetaSettings
    {
        public bool ShowNumbers;      // ‘숫자 자세히’를 계속 켜 둠
        public bool AutoSkipSeen;     // 본 이벤트 자동 넘김
        public bool LargeText;        // 글자 크게(모든 화면 글자 1.15배, 2026-11-14). 예전 meta.json에는 없어 false
        public bool ReduceMotion;     // 움직임 줄이기(2026-12-04, 08 5-4). 예전 meta.json에는 없어 false
        public bool RetroColors = true;   // 옛 게임 색감(2026-12-05, 08 5-0-1). 기본 켜짐, 예전 meta.json에는 없어 켜짐
        public int? MusicVolume;      // 음악 음량 0~100(2026-11-28). 비면 balance sound.musicVolume
        public int? EffectsVolume;    // 효과음 음량 0~100. 비면 balance sound.effectsVolume
    }
}
