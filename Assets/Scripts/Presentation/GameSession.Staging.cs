using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MysteryShop.Common;
using MysteryShop.Rules;

// 실행 연출(docs/08-ui.md 4-4, 규칙 12): 활동 컷, 2초 알림, 선택지 없는 이벤트의 대화 멈춤.
// 화면이 있을 때(Interactive)만 작업 스레드를 잠깐 세운다. 테스트·텍스트 실행은 멈추지 않는다.
namespace MysteryShop.Presentation
{
    public class NewGameSetup
    {
        public string Parent = "mom";
        public string ParentName = "";
        public string ParentBirthSeason;
        public string ChildName = "하루";
        public string ChildBirthSeason;
        public bool SkipFirstYear;
        public List<string> Perks = new List<string>();   // 켤 시작 혜택 id(2회차부터, 규칙 11)
        public string StartTendency = "";   // ""(고르지 않음) 또는 "extrovert+"·"extrovert-"·"dreamer-"·"dreamer+"(규칙 11)
    }

    public class RunningCut
    {
        public string Band;
        public string ActivityId;
    }

    public partial class GameSession
    {
        // 화면(MainView)이 켠다. 켜져 있으면 컷마다 잠깐 기다리고, 선택지 없는 이벤트는 다음을 누를 때까지 멈춘다.
        public bool Interactive;
        public float Speed = 1;          // 2배속이면 2
        public bool ResultsOnly;         // ‘결과만 보기’: 컷과 이벤트 멈춤을 건너뜀

        public RunningCut Cut { get; private set; }
        public int Step { get; private set; }
        public int Steps { get; private set; }

        readonly List<(DateTime at, string text)> toasts = new List<(DateTime, string)>();
        readonly SemaphoreSlim storyNext = new SemaphoreSlim(0);
        volatile string storyEvent;
        volatile FestivalJudged festival;
        Dictionary<string, int> masteryBefore = new Dictionary<string, int>();

        // 지금 대화창에 띄울 선택지 없는 이벤트(없으면 null)
        public string StoryEvent => storyEvent;

        // 지금 보여 줄 축제 결과(08 4-5-1, 없으면 null)
        public FestivalJudged Festival => festival;

        public void ContinueStory()
        {
            if (storyEvent == null && festival == null) return;
            storyEvent = null;
            festival = null;
            storyNext.Release();
        }

        // 떠 있어야 할 알림(최근 몇 초)
        public List<string> Toasts()
        {
            double seconds = Defs.Balance.Presentation.ToastSeconds;   // [조정값] toastSeconds
            lock (gate) return toasts.Where(t => (DateTime.Now - t.at).TotalSeconds < seconds).Select(t => t.text).ToList();
        }

        void Toast(string text)
        {
            lock (gate) toasts.Add((DateTime.Now, text));
        }

        // 턴을 시작할 때: 진행 막대와 숙련 단계(오르는 회차를 알아보려고)를 찍어 둔다.
        void BeginStaging()
        {
            Step = 0;
            Steps = Plan.Placements.Count;
            Cut = null;
            storyEvent = null;
            lock (gate) toasts.Clear();
            masteryBefore = new Dictionary<string, int>(Ctx.State.Child.Mastery);
        }

        void SubscribeStaging(GameContext ctx)
        {
            var bus = ctx.Bus;
            bus.Subscribe<ActivityResolved>(r =>
            {
                Step++;
                var activity = Defs.FindActivity(r.ActivityId);
                var parts = r.Changes.Where(c => c.Delta > 0).Select(c => $"{StatName(c.Stat)} +{c.Delta}").ToList();
                if (r.MoneyDelta != 0) parts.Add($"돈 {(r.MoneyDelta > 0 ? "+" : "−")}{Math.Abs(r.MoneyDelta)}");
                Toast($"{activity.Name} 잘 해냈어요!  {string.Join(" · ", parts)}");

                // 컷: 활동마다 처음 몇 번과 숙련이 오르는 회차만(규칙 12)
                ctx.State.Child.ActivityRuns.TryGetValue(r.ActivityId, out int runs);
                masteryBefore.TryGetValue(r.ActivityId, out int before);
                bool masteryUp = r.MasteryLevel > Math.Max(before, 1);
                masteryBefore[r.ActivityId] = r.MasteryLevel;
                if (runs <= Defs.Balance.Presentation.CutTimes || masteryUp)                     // [조정값] cutTimes
                    Hold(new RunningCut { Band = r.Band, ActivityId = r.ActivityId });
            });
            // 처음 만난 손님(인사·밖에서 만남)은 ‘단골’이라고 하지 않는다(기록 글과 같은 갈래)
            bus.Subscribe<GuestVisited>(v =>
                Toast(v.Meeting == GuestVisited.Greeting ? $"{Hangul.Subject(GuestName(v.GuestId))} 인사하러 들렀어요"
                    : v.Meeting == GuestVisited.Outing ? $"밖에서 {Hangul.With(GuestName(v.GuestId))} 처음 만났어요"
                    : v.Scene ? $"[손님] {Hangul.Subject(GuestName(v.GuestId))} 들어왔어요"
                    : v.Meeting == GuestVisited.Shop ? $"{Hangul.Subject(GuestName(v.GuestId))} 가게에 처음 들렀어요"
                    : $"단골 {Hangul.Subject(GuestName(v.GuestId))} 다녀갔어요"));
            bus.Subscribe<GiftReceived>(g => Toast($"{Hangul.Subject(GuestName(g.GuestId))} 선물을 두고 갔어요"));
            bus.Subscribe<OutfitsOutgrown>(_ => Toast("옷이 작아졌어요. 옷장에 남겨 둘게요"));   // 연령 단계가 바뀔 때(규칙 5, 2026-11-28)
            bus.Subscribe<FestivalJudged>(j =>
            {
                if (!CanPause()) return;   // 결과만 보기·텍스트 실행은 알림으로 끝
                festival = j;
                storyNext.Wait();
            });
            bus.Subscribe<EventPlayed>(e =>
            {
                var ev = Defs.FindEvent(e.EventId);
                if (ev == null || ev.Choices.Count > 0) return;                 // 선택지가 있으면 선택지 창이 이미 보여 줌
                if (Meta.Settings.AutoSkipSeen && e.SeenBefore) return;         // 다회차: 본 이벤트 자동 넘김
                if (!CanPause()) return;
                storyEvent = e.EventId;
                storyNext.Wait();
            });
        }

        // 작업 스레드에서, 화면이 있고 ‘결과만 보기’가 아닐 때만 멈춘다(새 게임 오프닝처럼 화면 스레드에서 나는 일은 멈추지 않음).
        bool CanPause() => Interactive && !ResultsOnly && running && Thread.CurrentThread == worker;

        void Hold(RunningCut cut)
        {
            if (!CanPause()) return;
            Cut = cut;
            var until = DateTime.Now.AddSeconds(Defs.Balance.Presentation.CutSeconds / Math.Max(1f, Speed));   // [조정값] cutSeconds
            while (DateTime.Now < until && !ResultsOnly) Thread.Sleep(20);
            Cut = null;
        }
    }
}
