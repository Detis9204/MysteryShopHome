using System;
using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 1: 활동 1회의 결과. 주 능력치는 성장 공식, 부 능력치는 활동표의 범위에서 무작위.
namespace MysteryShop.Rules
{
    public static class GrowthCalculator
    {
        // 주 능력치 상승량 = 기본값 × 숙련 × 컨디션 × 재능 × 같은 활동 체감 ± 무작위, 정수로 반올림(0.5는 올림)
        // repeatIndex: 이번 턴에 앞서 같은 활동을 한 횟수(규칙 1, 2026-12-09)
        public static int Primary(GameContext ctx, ActivityDef activity, int masteryLevel, int repeatIndex = 0)
        {
            var growth = ctx.Defs.Balance.Growth;
            double value = activity.Primary.Amount;
            value *= RepeatRules.Multiplier(ctx.Defs, repeatIndex);   // [조정값] growth.repeatInTurn

            value *= growth.MasteryMultipliers[Math.Min(masteryLevel, growth.MasteryMultipliers.Count) - 1];
            value *= growth.Mood[Progress.MoodStage(ctx)];
            if (ctx.State.Child.Fatigue >= growth.FatigueThreshold) value *= growth.FatiguePenalty;

            var names = NameTable.From(ctx.Defs);
            foreach (var talent in growth.Talent)
                if (talent.Category == activity.Category && ConditionParser.Parse(talent.Condition, names).Root.IsMet(ctx))
                    value *= talent.Multiplier;

            // 특성·시작 혜택 보정(규칙 6·11): activity_bonus의 target이 이 활동 id나 분류면 × (1 + value)
            value *= Modifiers.Multiplier(ctx, Modifiers.ActivityBonus, m => m.Target == activity.Id || m.Target == activity.Category);   // [조정값] modifier.value

            value *= 1 + (GameRandom.Unit(ctx.State) * 2 - 1) * growth.RandomRange;
            return (int)Math.Floor(value + 0.5);
        }

        // 부 능력치: 공식 없이 최소~최대 사이의 무작위 정수
        public static int Secondary(GameContext ctx, StatRange range) =>
            GameRandom.Between(ctx.State, range.Min, range.Max);

        // 누적 횟수 → 숙련 단계(1부터). 승급 기준은 활동표의 masteryThresholds.
        // step: 재능으로 승급 기준을 몇 회 앞당길지(1회 아래로는 안 내려감)
        public static int MasteryLevel(ActivityDef activity, int count, int step = 0)
        {
            int level = 1;
            foreach (int threshold in activity.MasteryThresholds)
                if (count >= Math.Max(1, threshold - step)) level++;
            return level;
        }

        // 숙련 승급 재능(규칙 1): 조건을 채운 재능 줄의 masteryStep 합(분류가 비었거나 이 활동 분류인 것)
        public static int MasteryStep(GameContext ctx, ActivityDef activity)
        {
            var names = NameTable.From(ctx.Defs);
            int step = 0;
            foreach (var talent in ctx.Defs.Balance.Growth.Talent)
                if (talent.MasteryStep > 0 && (talent.Category == null || talent.Category == activity.Category)
                    && ConditionParser.Parse(talent.Condition, names).Root.IsMet(ctx))
                    step += talent.MasteryStep;   // [조정값] growth.talent.masteryStep
            return step;
        }
    }

    public static class ActivityResolver
    {
        public static ActivityResolved Execute(GameContext ctx, Placement placement)
        {
            var activity = ctx.Defs.FindActivity(placement.ActivityId);
            var state = ctx.State;
            var result = new ActivityResolved { Band = placement.Band, ActivityId = activity.Id, Locked = placement.Locked };

            int level = state.Child.Mastery.TryGetValue(activity.Id, out int m) ? m : 1;
            var runs = state.World.RunsThisTurn ?? (state.World.RunsThisTurn = new Dictionary<string, int>());
            runs.TryGetValue(activity.Id, out int repeat);
            result.RepeatIndex = repeat;
            result.MasteryBefore = level;

            // 숙련·컨디션은 활동 전의 값으로 계산한다.
            if (activity.Primary != null)   // 의뢰 맡기기처럼 주 능력치가 없는 활동도 있다
                ChangeStat(ctx, result, activity.Primary.Stat, GrowthCalculator.Primary(ctx, activity, level, repeat));
            if (activity.Secondary != null)
                ChangeStat(ctx, result, activity.Secondary.Stat, GrowthCalculator.Secondary(ctx, activity.Secondary));
            foreach (var decrease in activity.Decrease)
                ChangeStat(ctx, result, decrease.Stat, -decrease.Amount);

            int fatigueBefore = state.Child.Fatigue;
            new ModifyGauge(GameDefinitions.FatigueId, activity.Fatigue).Apply(ctx);
            result.FatigueDelta = state.Child.Fatigue - fatigueBefore;

            int moneyBefore = state.Wallet.Money;
            if (activity.Cost > 0) new AddMoney(-activity.Cost).Apply(ctx);
            if (activity.Wage > 0) new AddMoney(activity.Wage).Apply(ctx);
            result.MoneyDelta = state.Wallet.Money - moneyBefore;

            // 활동 id와 분류의 누적 횟수는 자동으로 +1(docs/03-data-format.md AddCount)
            Increment(state.Counters, activity.Id);
            Increment(state.Counters, activity.Category);
            Increment(state.Child.ActivityRuns, activity.Id);
            Increment(runs, activity.Id);
            // 한 번 오른 숙련 단계는 재능 조건을 잃어도 내려가지 않는다
            int newMastery = GrowthCalculator.MasteryLevel(activity, state.Child.ActivityRuns[activity.Id], GrowthCalculator.MasteryStep(ctx, activity));
            state.Child.Mastery[activity.Id] = Math.Max(newMastery, state.Child.Mastery.TryGetValue(activity.Id, out int had) ? had : 1);
            result.MasteryLevel = state.Child.Mastery[activity.Id];

            ctx.Bus.Publish(result);

            // 활동표의 효과 열(손님 돕기의 친밀도 등). 활동 결과를 알린 뒤에 적용해 기록 순서가 자연스럽게 한다.
            EffectParser.Parse(activity.Effects, NameTable.From(ctx.Defs)).Apply(ctx);
            return result;
        }

        static void ChangeStat(GameContext ctx, ActivityResolved result, string stat, int amount)
        {
            bool gauge = ctx.Defs.FindStat(stat)?.Group == GameDefinitions.GaugeGroup;
            int before = gauge ? GaugeAccess.Get(ctx, stat) : StatValue(ctx, stat);
            if (gauge) new ModifyGauge(stat, amount).Apply(ctx);
            else new ModifyStat(stat, amount).Apply(ctx);
            int after = gauge ? GaugeAccess.Get(ctx, stat) : StatValue(ctx, stat);
            result.Changes.Add(new StatChange { Stat = stat, Delta = after - before });
        }

        static int StatValue(GameContext ctx, string stat) =>
            ctx.State.Child.Stats.TryGetValue(stat, out int v) ? v : 0;

        static void Increment(Dictionary<string, int> counters, string key)
        {
            counters.TryGetValue(key, out int v);
            counters[key] = v + 1;
        }
    }
}
