using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 7: 이벤트 판정 시점, 우선순위, 턴당 최대 개수, 이월, 반복.
namespace MysteryShop.Rules
{
    public static class EventScheduler
    {
        const string GuestKind = "guest";
        const string AgeKind = "age";

        // 연령 전환 이벤트: 단계가 바뀐 그 자리에서 조건을 채운 것을 모두 재생한다(턴당 개수에 세지 않음, 규칙 8-1).
        public static List<string> RunStageChange(GameContext ctx, IDecisionMaker decider)
        {
            var played = new List<string>();
            foreach (var ev in ctx.Defs.Events.Where(e => e.Kind == AgeKind && e.Timing == "after").OrderBy(e => e.Priority))
            {
                if (!Ready(ctx, ev) || !IsMet(ctx, ev)) continue;
                Play(ctx, decider, ev);
                played.Add(ev.Id);
            }
            return played;
        }

        // 오프닝(새 게임 첫 턴 전): ‘이사 온 날’처럼 timing opening인 연령 전환 이벤트(선택지 없음, 규칙 8-1)
        public static List<string> RunOpening(GameContext ctx, IDecisionMaker decider)
        {
            var played = new List<string>();
            foreach (var ev in ctx.Defs.Events.Where(e => e.Kind == AgeKind && e.Timing == "opening").OrderBy(e => e.Priority))
            {
                if (!Ready(ctx, ev) || !IsMet(ctx, ev)) continue;
                Play(ctx, decider, ev);
                played.Add(ev.Id);
            }
            return played;
        }

        // 활동 중: 장소에 연결된 무작위 이벤트 중 조건을 채운 것 하나를 재생한다. 재생했으면 true.
        // 저녁에 넣은 외출(저녁 산책)은 장소의 duskEvents를 굴리고, 비어 있으면 randomEvents를 쓴다(규칙 0).
        public static bool TryDuring(GameContext ctx, IDecisionMaker decider, string locationId, string band = null)
        {
            var location = ctx.Defs.Locations.FirstOrDefault(l => l.Id == locationId);
            if (location == null) return false;
            var pool = Words.IsDusk(ctx.Defs, band) && location.DuskEvents != null && location.DuskEvents.Count > 0
                ? location.DuskEvents : location.RandomEvents;
            foreach (var id in pool)
            {
                var ev = Find(ctx, id);
                if (ev == null || ev.Timing != "during" || !Ready(ctx, ev) || !IsMet(ctx, ev)) continue;
                Play(ctx, decider, ev);
                return true;
            }
            return false;
        }

        // 정산 후: 큐에 든 이벤트와 조건이 열린 이벤트를 우선순위대로 최대 개수만큼 재생하고, 나머지는 이월하거나 버린다.
        public static List<string> RunAfterSettle(GameContext ctx, IDecisionMaker decider)
        {
            var world = ctx.State.World;
            int turn = ctx.State.Calendar.Turn;
            var candidates = new List<(EventDef ev, int order)>();

            // 1) 큐에 든 이벤트(손님 에피소드, queue: 효과)
            for (int i = 0; i < world.EventQueue.Count; i++)
            {
                var ev = Find(ctx, world.EventQueue[i].EventId);
                if (ev != null && Ready(ctx, ev) && IsMet(ctx, ev)) candidates.Add((ev, i));
            }
            // 2) 조건이 열리면 저절로 나오는 정산 후 이벤트(정기·성장통·일상). 손님 에피소드는 큐로만,
            //    연령 전환은 단계가 바뀔 때(RunStageChange)만 나온다.
            foreach (var ev in ctx.Defs.Events)
            {
                if (ev.Timing != "after" || ev.Kind == GuestKind || ev.Kind == AgeKind) continue;   // 새 역할(role)은 여기서 나온다
                if (world.EventQueue.Any(q => q.EventId == ev.Id)) continue;
                if (Ready(ctx, ev) && IsMet(ctx, ev)) candidates.Add((ev, int.MaxValue));
            }

            var ordered = candidates
                .OrderBy(c => KindRank(ctx, c.ev.Kind))
                .ThenBy(c => c.ev.Priority)
                .ThenBy(c => c.order)
                .Select(c => c.ev)
                .ToList();

            // 손님 위기 에피소드 배분(규칙 7): 이번 턴에 나올 수 없는 위기 에피소드는 빼 두고 큐에 남긴다.
            var held = new HashSet<string>();
            int crisisThisTurn = 0;
            // 마지막 턴(규칙 7, 04 276): 다음 턴이 없으므로 위기 배분으로 미루지 않는다.
            bool lastTurn = turn >= ctx.Defs.Balance.Prototype.Turns;
            foreach (var ev in ordered.Where(e => e.Crisis && !lastTurn).ToList())
            {
                if (CrisisAllowed(ctx, ev, crisisThisTurn)) crisisThisTurn++;
                else held.Add(ev.Id);
            }
            ordered = ordered.Where(e => !held.Contains(e.Id)).ToList();

            // 강제 이벤트(생일 등)는 개수에 세지 않고 가장 먼저, 나머지는 최대 개수까지
            var played = new List<string>();
            var normal = ordered.Where(ev => !ev.Forced).ToList();
            int max = ctx.Defs.Balance.Events.MaxAfterSettle;
            // 마지막 턴에는 예약된 손님 에피소드를 개수에 세지 않고 모두 보여 준다(손님 엔딩이 마지막 이야기를 봐야 열리므로).
            var farewell = lastTurn ? normal.Where(ev => ev.Kind == GuestKind).ToList() : new List<EventDef>();
            normal = normal.Except(farewell).ToList();
            foreach (var ev in ordered.Where(ev => ev.Forced).Concat(farewell).Concat(normal.Take(max)))
            {
                Play(ctx, decider, ev);
                played.Add(ev.Id);
            }
            foreach (var ev in normal.Skip(max))
                if (ev.Kind != GuestKind)
                    ctx.Bus.Publish(new EventDropped { EventId = ev.Id, Reason = "이번 턴 이벤트 수가 다 차서 넘어감" });

            // 3) 큐 정리: 재생한 것은 빼고, 손님 에피소드만 정해진 턴 수까지 남긴다.
            var keep = new List<ScheduledEvent>();
            foreach (var queued in world.EventQueue)
            {
                if (played.Contains(queued.EventId)) continue;
                var ev = Find(ctx, queued.EventId);
                if (ev == null || !Ready(ctx, ev)) continue;
                if (held.Contains(ev.Id))
                {
                    keep.Add(queued);   // 위기 배분 때문에 미룬 에피소드는 이월 기한과 상관없이 기다린다
                    continue;
                }
                int limit = System.Math.Min(ev.CarryOver, ctx.Defs.Balance.Events.GuestCarryOver);
                // 손님의 마지막 단계 이야기는 이월 기한으로 사라지지 않는다(04 277): 놓치면 그 손님 엔딩이 다시는 열리지 않으므로
                bool finale = ev.Kind == GuestKind && EpisodeLevel(ctx, ev) >= ctx.Defs.Balance.Prototype.IntimacyMaxLevel;
                if (finale || (ev.Kind == GuestKind && turn - queued.QueuedTurn < limit))
                    keep.Add(queued);
                else
                    ctx.Bus.Publish(new EventDropped { EventId = ev.Id, Reason = "이월 기한이 지나 사라짐" });
            }
            world.EventQueue = keep;
            return played;
        }

        static void Play(GameContext ctx, IDecisionMaker decider, EventDef ev)
        {
            bool seenBefore = ctx.Meta.SeenEvents.Contains(ev.Id);
            int choice = ChoiceRunner.Present(ctx, decider, ev.Id, ev.Lines, ev.Choices);
            ContentUse.Apply(ctx, ev.Effects);
            int turn = ctx.State.Calendar.Turn;
            ctx.State.World.EventLastTurn[ev.Id] = turn;
            if (ev.Crisis)
            {
                ctx.State.World.CrisisLastTurn = turn;
                string guest = GuestOf(ctx, ev);
                if (guest != null) ctx.State.World.GuestCrisisTurn[guest] = turn;
            }
            ctx.Meta.SeenEvents.Add(ev.Id);
            ctx.Bus.Publish(new EventPlayed { EventId = ev.Id, Timing = ev.Timing, Choice = choice, SeenBefore = seenBefore });
        }

        // 위기 에피소드: 턴당 개수, 두 턴 연속 금지, 같은 손님의 위기 사이 최소 턴, 높은 화는 마지막 연령 단계에만
        static bool CrisisAllowed(GameContext ctx, EventDef ev, int crisisThisTurn)
        {
            var balance = ctx.Defs.Balance.Crisis;
            var world = ctx.State.World;
            int turn = ctx.State.Calendar.Turn;
            if (crisisThisTurn >= balance.PerTurn) return false;                                     // [조정값] perTurn
            if (world.CrisisLastTurn > 0 && turn - world.CrisisLastTurn <= 1) return false;           // 연속 금지
            string guest = GuestOf(ctx, ev);
            if (guest != null && world.GuestCrisisTurn.TryGetValue(guest, out int last) && turn - last < balance.Gap)   // [조정값] gap
                return false;
            var stages = ctx.Defs.Balance.Stages;
            if (EpisodeLevel(ctx, ev) >= balance.YoungOnlyFrom                                        // [조정값] youngOnlyFrom
                && ctx.State.Calendar.AgeStage != stages[stages.Count - 1].Id)
                return false;
            return true;
        }

        // 이 이벤트가 어느 손님의 에피소드인지(손님표 episodes, 없으면 speaker)
        static string GuestOf(GameContext ctx, EventDef ev) =>
            ctx.Defs.Guests.FirstOrDefault(g => g.Episodes.ContainsValue(ev.Id))?.Id ?? ev.Speaker;

        // 손님표 episodes에서 이 이벤트가 몇 단계 에피소드인지(아니면 0)
        static int EpisodeLevel(GameContext ctx, EventDef ev)
        {
            foreach (var guest in ctx.Defs.Guests)
                foreach (var pair in guest.Episodes)
                    if (pair.Value == ev.Id && int.TryParse(pair.Key, out int level)) return level;
            return 0;
        }

        static bool Ready(GameContext ctx, EventDef ev) => EventRules.Ready(ctx, ev);

        static bool IsMet(GameContext ctx, EventDef ev) => EventRules.IsMet(ctx, ev);

        static int KindRank(GameContext ctx, string kind)
        {
            int rank = ctx.Defs.Balance.Events.PriorityOrder.IndexOf(kind);
            return rank < 0 ? int.MaxValue : rank;
        }

        static EventDef Find(GameContext ctx, string id) => ctx.Defs.Events.FirstOrDefault(e => e.Id == id);
    }
}
