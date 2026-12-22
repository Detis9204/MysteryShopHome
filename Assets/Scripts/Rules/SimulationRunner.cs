using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 자동 시뮬레이션(2026-11-28): 일정 전략 하나로 회차를 끝까지 돌리고 숫자를 모은다. M6 수치 조정의 기초 자료.
// 텍스트 실행처럼 규칙만으로 돌고, 플레이어 역할(일정 넣기·대화)만 대신한다(구조 점검의 ‘실행 경로’, 화면 없음). 전략(어떤 분류·활동을 먼저 넣을지)은 부르는 쪽(에디터 도구)이 준다.
namespace MysteryShop.Rules
{
    // 일정 전략: 시간대마다 prefs의 앞에서부터 넣을 수 있는 만큼 넣는다. prefs 항목은 활동 분류 이름이나 활동 id.
    public class SimulationStrategy
    {
        public string Name;
        public List<string> Prefs = new List<string>();
        public List<List<string>> Rotation;   // 있으면 턴마다 차례로 바꿔 쓴다(고르게)
        public int RestAtFatigue = 60;        // 피로가 이 이상이면 쉼 분류를 먼저(조정값 아님, 전략의 성격)
        public string RestCategory = "relax";
    }

    public class SimulationResult
    {
        public string Strategy;
        public uint Seed;
        public bool Finished;
        public List<string> OpenEndings = new List<string>();
        public int TalkOffers;
        public int Talks;
        public int Collapses;
        public int MoneyMin = int.MaxValue;
        public int MoneyEnd;
        public Dictionary<string, int> Stats = new Dictionary<string, int>();
        public Dictionary<string, int> GuestLevel = new Dictionary<string, int>();
        public Dictionary<string, int> GuestLevel5Turn = new Dictionary<string, int>();
        public int EventsPlayed;
        public Dictionary<string, int> Grades = new Dictionary<string, int>();   // 열린 엔딩마다 지금 고르면 받을 등급(규칙 9-2)
        public Dictionary<string, int> GuestMetTurn = new Dictionary<string, int>();   // 손님을 처음 만난 턴(2026-12-22)
        public Dictionary<string, int> ActivityRuns = new Dictionary<string, int>();   // 활동마다 한 횟수(2026-12-22)
        public HashSet<string> GuestsMet = new HashSet<string>();                // 한 번이라도 들른 손님(가게 방문·인사 방문·외출 만남)
    }

    public static class SimulationRunner
    {
        public static SimulationResult Run(GameDefinitions defs, SimulationStrategy strategy, uint seed)
        {
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, seed), new MetaProgress());
            var result = new SimulationResult { Strategy = strategy.Name, Seed = seed };
            ctx.Bus.Subscribe<TalkOffered>(_ => result.TalkOffers++);
            ctx.Bus.Subscribe<ParentTalked>(_ => result.Talks++);
            ctx.Bus.Subscribe<ChildCollapsed>(_ => result.Collapses++);
            ctx.Bus.Subscribe<EventPlayed>(_ => result.EventsPlayed++);
            ctx.Bus.Subscribe<GuestVisited>(v =>
            {
                result.GuestsMet.Add(v.GuestId);
                if (!result.GuestMetTurn.ContainsKey(v.GuestId)) result.GuestMetTurn[v.GuestId] = ctx.State.Calendar.Turn;
            });
            ctx.Bus.Subscribe<IntimacyLevelRaised>(e =>
            {
                if (e.Level >= defs.Balance.Prototype.IntimacyMaxLevel && !result.GuestLevel5Turn.ContainsKey(e.GuestId))
                    result.GuestLevel5Turn[e.GuestId] = ctx.State.Calendar.Turn;
            });

            var game = new TurnController(ctx, new FirstAvailableDecider());
            string[] talkKinds = { "praise", "listen" };
            int guard = 0;
            while (game.Phase == TurnPhase.Planning && guard++ < 200)
            {
                game.Talk(talkKinds[ctx.State.Calendar.Turn % talkKinds.Length]);   // 딸이 꺼낸 이야기가 없으면 아무것도 하지 않음
                FillPlan(ctx, game.Plan, strategy);
                if (game.RunTurn() != null) break;
                result.MoneyMin = System.Math.Min(result.MoneyMin, ctx.State.Wallet.Money);
            }

            result.Finished = game.Phase == TurnPhase.Ending;
            if (result.Finished)
            {
                var open = game.Endings().Where(o => o.Open).ToList();
                result.OpenEndings = open.Select(o => o.Id).ToList();
                foreach (var option in open) result.Grades[option.Id] = option.Grade;
            }
            result.MoneyEnd = ctx.State.Wallet.Money;
            result.ActivityRuns = new Dictionary<string, int>(ctx.State.Child.ActivityRuns);
            foreach (var stat in defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup))
                result.Stats[stat.Id] = ctx.State.Child.Stats.TryGetValue(stat.Id, out int v) ? v : 0;
            foreach (var guest in defs.Guests)
                result.GuestLevel[guest.Id] = Progress.IntimacyLevel(ctx, guest.Id);
            return result;
        }

        // 피로로 줄어든 AP를 늦은 시간대부터 빼고, 시간대마다 전략 순서대로 넣을 수 있는 만큼 넣는다. 남는 칸은 쉼.
        static void FillPlan(GameContext ctx, SchedulePlan plan, SimulationStrategy strategy)
        {
            foreach (var band in plan.Bands.AsEnumerable().Reverse())
                while (plan.PenaltyBands.Count < plan.PenaltyToAssign && ScheduleSystem.AssignPenalty(ctx, plan, band) == null) { }

            var prefs = strategy.Rotation != null && strategy.Rotation.Count > 0
                ? strategy.Rotation[(ctx.State.Calendar.Turn - 1) % strategy.Rotation.Count]
                : strategy.Prefs;
            if (ctx.State.Child.Fatigue >= strategy.RestAtFatigue) prefs = new[] { strategy.RestCategory }.Concat(prefs).ToList();

            foreach (var band in plan.Bands)
            {
                if (band == plan.LockedBand) continue;
                foreach (var pref in prefs.Concat(new[] { strategy.RestCategory }))
                {
                    var candidates = ctx.Defs.Activities.Where(a => a.Id == pref || a.Category == pref).ToList();
                    bool placed = true;
                    while (placed)
                    {
                        placed = false;
                        // 이번 턴과 지금까지 가장 적게 한 것부터(같은 분류 안의 활동을 고루 돌림)
                        foreach (var activity in candidates.OrderBy(a => Count(plan, a.Id) + Done(ctx, a.Id)))
                        {
                            if (ScheduleSystem.Place(ctx, plan, band, activity.Id, activity.Targets == "request" ? "*" : null) == null)
                            {
                                placed = true;
                                break;
                            }
                        }
                    }
                }
            }
        }

        static int Count(SchedulePlan plan, string activityId) => plan.Placements.Count(p => p.ActivityId == activityId);

        static int Done(GameContext ctx, string activityId) => ctx.State.Counters.TryGetValue(activityId, out int n) ? n : 0;
    }
}
