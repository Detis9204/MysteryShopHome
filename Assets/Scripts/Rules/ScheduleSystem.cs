using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;

// 규칙 0: 시간대별 활동 배치. AP 한도·넣을 수 있는 시간대·해금·수업료를 확인한다.
// 배치를 거절할 때는 화면에 그대로 보여 줄 수 있는 이유 문장을 돌려주고, 받아들이면 null을 돌려준다.
namespace MysteryShop.Rules
{
    public class Placement
    {
        public string Band;
        public string ActivityId;
        public bool Locked;
        public string Target;    // 대상을 고르는 활동(의뢰 맡기기)이면 그 대상 id
    }

    // 이번 턴의 일정. 계획 단계에서만 쓰므로 세이브하지 않는다.
    public class SchedulePlan
    {
        // 실행 순서대로의 시간대 id(아침 → 낮 → 저녁)
        public List<string> Bands = new List<string>();
        // 연령 단계의 시간대별 AP 한도(감소 전)
        public Dictionary<string, int> BaseLimits = new Dictionary<string, int>();
        public List<Placement> Placements = new List<Placement>();
        // 피로 때문에 줄어든 AP를 뺄 시간대. 1칸이 AP 1이다.
        public List<string> PenaltyBands = new List<string>();
        public int PenaltyToAssign;
        public string LockedBand;

        public int Limit(string band) =>
            BaseLimits[band] - PenaltyBands.Count(b => b == band);

        public int Used(GameDefinitions defs, string band) =>
            Placements.Where(p => p.Band == band).Sum(p => defs.FindActivity(p.ActivityId).Ap);

        public int TotalLimit => Bands.Sum(Limit);

        public int TotalUsed(GameDefinitions defs) => Bands.Sum(b => Used(defs, b));

        public int PlannedCost(GameDefinitions defs) =>
            Placements.Sum(p => defs.FindActivity(p.ActivityId).Cost);
    }

    // 스케줄 화면의 예상(규칙 12): 이번 일정대로 하면 돈·피로가 어떻게 되고, 딸이 어떤 표정을 지을지
    public class SchedulePreview
    {
        public int Money;      // 지금 돈 − 수업료 + 수당(가게 고정 수입·생활비는 치지 않음)
        public int Fatigue;    // 지금 피로 + 활동 피로 + 남긴 AP의 회복(0~피로 최대)
        public string Face;    // 표정 id(balance.json presentation.faces)
        public Dictionary<string, int> Stats = new Dictionary<string, int>();    // 넣은 활동 능력치 변화 어림 합계(08 4-3 ‘이번 계절이 지나면’)
        public Dictionary<string, int> Guests = new Dictionary<string, int>();   // 손님 돕기로 오르는 친밀도 합계
    }

    // 활동 하나의 효과 어림(08 4-3 효과 표시): 주 능력치는 기본값(성장 공식 전), 부 능력치는 범위의 가운데, 줄어드는 것, 활동 효과(능력치·친밀도)
    public class ActivityEstimate
    {
        public Dictionary<string, int> Stats = new Dictionary<string, int>();
        public Dictionary<string, int> Guests = new Dictionary<string, int>();
        public int Fatigue;
        public int Money;   // 수당 − 학비
    }

    public static class ScheduleSystem
    {
        // 예상 돈·피로와 표정. 피로가 기준 이상이면 ‘지침’, 한 분류가 AP의 정해진 비율 이상이면 ‘편중’, 그 밖에는 기분대로.
        public static SchedulePreview Preview(GameContext ctx, SchedulePlan plan)
        {
            var defs = ctx.Defs;
            var child = ctx.State.Child;
            var placements = plan.Placements.Where(p => !p.Locked).Select(p => defs.FindActivity(p.ActivityId)).ToList();
            int unused = plan.TotalLimit - plan.TotalUsed(defs);
            int fatigue = child.Fatigue + placements.Sum(a => a.Fatigue) + unused * defs.Balance.Schedule.UnusedApFatigue;
            fatigue = System.Math.Max(0, System.Math.Min(defs.Balance.Fatigue.CollapseAt, fatigue));
            int money = ctx.State.Wallet.Money - plan.PlannedCost(defs) + placements.Sum(a => a.Wage);

            var presentation = defs.Balance.Presentation;
            var faces = presentation.Faces;
            string face;
            int used = placements.Sum(a => a.Ap);
            bool biased = used > 0 && placements.GroupBy(a => a.Category)
                .Any(g => g.Sum(a => a.Ap) >= presentation.BiasShare * plan.TotalLimit);              // [조정값] biasShare
            if (fatigue >= defs.Balance.Growth.FatigueThreshold) face = faces["tired"];                  // [조정값] growth.fatigueThreshold
            else if (biased) face = faces["bias"];
            else face = faces[Progress.MoodStage(ctx)];
            var preview = new SchedulePreview { Money = money, Fatigue = fatigue, Face = face };
            var repeats = new Dictionary<string, int>();
            foreach (var placement in InOrder(plan))
            {
                repeats.TryGetValue(placement.ActivityId, out int repeat);
                repeats[placement.ActivityId] = repeat + 1;
                if (placement.Locked) continue;
                var estimate = Estimate(ctx, defs.FindActivity(placement.ActivityId), repeat);
                foreach (var s in estimate.Stats) Add(preview.Stats, s.Key, s.Value);
                foreach (var g in estimate.Guests) Add(preview.Guests, g.Key, g.Value);
            }
            return preview;
        }

        // repeat: 이번 턴에 앞서 같은 활동을 넣은 횟수. 주 능력치에 같은 활동 체감을 곱한다(규칙 1, 2026-12-09)
        public static ActivityEstimate Estimate(GameContext ctx, ActivityDef activity, int repeat = 0)
        {
            var estimate = new ActivityEstimate { Fatigue = activity.Fatigue, Money = activity.Wage - activity.Cost };
            if (activity.Primary != null)
                Add(estimate.Stats, activity.Primary.Stat, (int)System.Math.Floor(activity.Primary.Amount * RepeatRules.Multiplier(ctx.Defs, repeat) + 0.5));   // [조정값] growth.repeatInTurn
            if (activity.Secondary != null) Add(estimate.Stats, activity.Secondary.Stat, (activity.Secondary.Min + activity.Secondary.Max) / 2);
            foreach (var down in activity.Decrease ?? new List<StatAmount>()) Add(estimate.Stats, down.Stat, -down.Amount);
            foreach (var effect in EffectParser.Parse(activity.Effects, NameTable.From(ctx.Defs)).Effects)
            {
                if (effect is ModifyStat stat) Add(estimate.Stats, stat.Stat, stat.Amount);
                else if (effect is AddIntimacy intimacy) Add(estimate.Guests, intimacy.Guest, intimacy.Amount);
            }
            return estimate;
        }

        static void Add(Dictionary<string, int> map, string key, int amount)
        {
            map.TryGetValue(key, out int current);
            map[key] = current + amount;
        }

        // 지난 턴 일정을 기억해 둔다(‘지난 계절과 같게’용). 앓아눕기 칸과 대상을 고른 칸(의뢰 맡기기)은 빼고 기억한다.
        public static void Remember(GameContext ctx, SchedulePlan plan)
        {
            ctx.State.World.LastSchedule = plan.Placements
                .Where(p => !p.Locked && p.Target == null)
                .Select(p => $"{p.Band}:{p.ActivityId}")
                .ToList();
        }

        // 지난 계절과 같게: 지금 넣은 칸을 비우고 지난 일정을 다시 넣는다. 넣을 수 없는 칸(잠긴 활동, 수업료 부족,
        // 앓아눕기로 고정된 시간대, 줄어든 AP)은 빈칸으로 남는다. 넣은 개수를 돌려준다.
        public static int CopyLast(GameContext ctx, SchedulePlan plan)
        {
            plan.Placements.RemoveAll(p => !p.Locked);
            int placed = 0;
            foreach (var slot in ctx.State.World.LastSchedule)
            {
                var pair = slot.Split(':');
                if (pair.Length == 2 && Place(ctx, plan, pair[0], pair[1]) == null) placed++;
            }
            return placed;
        }

        public static SchedulePlan BeginPlan(GameContext ctx)
        {
            var schedule = ctx.Defs.Balance.Schedule;
            var limits = schedule.ApByStage[ctx.State.Calendar.AgeStage];
            var plan = new SchedulePlan { PenaltyToAssign = ctx.State.World.PendingApPenalty };
            foreach (var band in schedule.Bands.Keys)
            {
                plan.Bands.Add(band);
                plan.BaseLimits[band] = limits.TryGetValue(band, out int limit) ? limit : 0;
            }

            // 앓아눕기: 첫 시간대(아침)를 고정 활동으로 가득 채운다.
            string locked = ctx.State.World.LockedSlot;
            if (!string.IsNullOrEmpty(locked))
            {
                var activity = ctx.Defs.FindActivity(locked);
                plan.LockedBand = plan.Bands[0];
                for (int i = 0; i < plan.BaseLimits[plan.LockedBand] / activity.Ap; i++)
                    plan.Placements.Add(new Placement { Band = plan.LockedBand, ActivityId = locked, Locked = true });
            }
            return plan;
        }

        public static string AssignPenalty(GameContext ctx, SchedulePlan plan, string band)
        {
            if (plan.PenaltyBands.Count >= plan.PenaltyToAssign) return "더 줄일 AP가 없어요";
            if (!plan.Bands.Contains(band)) return $"알 수 없는 시간대 '{band}'";
            if (band == plan.LockedBand) return "쉬기로 고정된 시간대예요";
            if (plan.Limit(band) - plan.Used(ctx.Defs, band) < 1) return $"{BandName(ctx, band)}에 뺄 AP가 남아 있지 않아요";
            plan.PenaltyBands.Add(band);
            return null;
        }

        // 의뢰 맡기기처럼 대상을 고르는 활동은 target에 의뢰 id를 준다. "*"이면 아직 맡기지 않은 첫 의뢰.
        public static string Place(GameContext ctx, SchedulePlan plan, string band, string activityId, string target = null)
        {
            var activity = ctx.Defs.FindActivity(activityId);
            if (activity != null && activity.Targets == "request")
            {
                var taken = plan.Placements.Where(p => p.ActivityId == activityId).Select(p => p.Target).ToList();
                var open = ctx.State.World.OpenRequests.Where(o => !taken.Contains(o.RequestId)).ToList();
                if (target == "*") target = open.FirstOrDefault()?.RequestId;
                if (target == null) return "맡길 의뢰가 없어요";
                if (taken.Contains(target)) return "이 의뢰는 이미 이번 턴에 맡겼어요";
                if (open.All(o => o.RequestId != target)) return "의뢰함에 없는 의뢰예요";
            }
            else target = null;
            if (activity == null) return $"알 수 없는 활동 '{activityId}'";
            if (!plan.Bands.Contains(band)) return $"알 수 없는 시간대 '{band}'";
            if (band == plan.LockedBand) return "앓아누워서 이 시간대는 쉬어야 해요";
            if (!activity.Bands.Contains(band)) return $"{activity.Name}은(는) {BandName(ctx, band)}에 할 수 없어요";

            if (!IsOpen(ctx, activity)) return $"{activity.Name}은(는) 아직 열리지 않았어요";

            if (plan.Used(ctx.Defs, band) + activity.Ap > plan.Limit(band))
            {
                // 알림은 부드럽게(04 246)
                int left = plan.Limit(band) - plan.Used(ctx.Defs, band);
                return left <= 0 ? $"{BandName(ctx, band)}에는 이제 빈칸이 없어요"
                    : $"{BandName(ctx, band)}에 남은 칸(AP {left})으로는 넣을 수 없어요";
            }

            // 앞으로 받을 수입은 치지 않고, 이미 넣은 수업료를 뺀 보유금으로 판단한다(규칙 5).
            if (activity.Cost > 0 && ctx.State.Wallet.Money - plan.PlannedCost(ctx.Defs) < activity.Cost)
                return "수업료가 모자라요";

            plan.Placements.Add(new Placement { Band = band, ActivityId = activityId, Target = target });
            return null;
        }

        // 활동의 해금 조건을 채웠고, 장소가 있는 활동이면 그 장소가 열려 있다(규칙 8).
        public static bool IsOpen(GameContext ctx, ActivityDef activity)
        {
            if (TutorialRules.IsLocked(ctx, activity.Category)) return false;   // 튜토리얼로 아직 닫힌 분류(규칙 11)
            if (!string.IsNullOrEmpty(activity.Location) && !ctx.State.World.UnlockedLocations.Contains(activity.Location))
                return false;
            return ConditionParser.Parse(activity.Unlock, NameTable.From(ctx.Defs)).Root.IsMet(ctx);
        }

        public static string Remove(SchedulePlan plan, int index)
        {
            if (index < 0 || index >= plan.Placements.Count) return "없는 칸이에요";
            if (plan.Placements[index].Locked) return "앓아누운 시간은 바꿀 수 없어요";
            plan.Placements.RemoveAt(index);
            return null;
        }

        // 실행 전에 마지막으로 확인한다.
        public static string Confirm(SchedulePlan plan)
        {
            int left = plan.PenaltyToAssign - plan.PenaltyBands.Count;
            if (left > 0) return $"피로 때문에 줄어든 AP {left}을(를) 뺄 시간대를 골라 주세요";
            return null;
        }

        // 실행 순서: 시간대 순서, 같은 시간대 안에서는 배치한 순서
        public static IEnumerable<Placement> InOrder(SchedulePlan plan) =>
            plan.Bands.SelectMany(band => plan.Placements.Where(p => p.Band == band));

        public static string BandName(GameContext ctx, string band) =>
            ctx.Defs.Balance.Schedule.Bands.TryGetValue(band, out var def) ? def.Name : band;
    }
}
