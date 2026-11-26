using MysteryShop.Common;
using MysteryShop.Definitions;

// 규칙 0·2: 피로와 기분. 남긴 AP의 회복, 앓아눕기, 다음 턴 AP 감소, 턴이 넘어갈 때의 회복.
namespace MysteryShop.Rules
{
    public static class ConditionSystem
    {
        // 남긴 AP 1당 피로 변화(자유 시간). 정산의 처음에 적용한다.
        public static UnusedApRecovered RecoverUnusedAp(GameContext ctx, int unusedAp)
        {
            var result = new UnusedApRecovered { Ap = unusedAp };
            if (unusedAp > 0)
            {
                int before = ctx.State.Child.Fatigue;
                new ModifyGauge(GameDefinitions.FatigueId, unusedAp * ctx.Defs.Balance.Schedule.UnusedApFatigue).Apply(ctx);
                result.FatigueDelta = ctx.State.Child.Fatigue - before;
            }
            ctx.Bus.Publish(result);
            return result;
        }

        // 피로 100: 다음 턴 아침을 쉬기로 고정하고 간병 효과를 준다.
        public static bool CheckCollapse(GameContext ctx)
        {
            var fatigue = ctx.Defs.Balance.Fatigue;
            if (ctx.State.Child.Fatigue < fatigue.CollapseAt) return false;

            new LockSlot(fatigue.CollapseLock).Apply(ctx);
            EffectParser.Parse(fatigue.CollapseEffects, NameTable.From(ctx.Defs)).Apply(ctx);
            ctx.Bus.Publish(new ChildCollapsed());
            return true;
        }

        // 턴이 넘어갈 때: 피로가 높으면 다음 턴 AP 감소(앓아누운 경우는 아침 고정이 대신함),
        // 그 뒤 피로 회복과 기분 복귀.
        public static void EndTurn(GameContext ctx, bool collapsed)
        {
            var balance = ctx.Defs.Balance;
            var child = ctx.State.Child;

            ctx.State.World.PendingApPenalty = 0;
            if (!collapsed && child.Fatigue >= balance.Growth.FatigueThreshold)
            {
                ctx.State.World.PendingApPenalty = balance.Schedule.HighFatigueApPenalty;
                ctx.Bus.Publish(new ApPenaltyScheduled { Amount = balance.Schedule.HighFatigueApPenalty });
            }

            new ModifyGauge(GameDefinitions.FatigueId, balance.Fatigue.TurnDecay).Apply(ctx);

            int step = balance.Mood.DecayPerTurn;
            if (child.Mood > 0) child.Mood = System.Math.Max(0, child.Mood - step);
            else if (child.Mood < 0) child.Mood = System.Math.Min(0, child.Mood + step);

            TickGrowingPain(ctx);
        }

        // 성장통 상태(규칙 3-1): 턴마다 그 종류의 효과, maxTurns가 되면 저절로 풀림(보너스 없음)
        static void TickGrowingPain(GameContext ctx)
        {
            var child = ctx.State.Child;
            if (string.IsNullOrEmpty(child.GrowingPain)) return;
            var def = ctx.Defs.Balance.GrowingPains.Find(p => p.Id == child.GrowingPain);
            if (def == null) { child.GrowingPain = null; return; }
            EffectParser.Parse(def.PerTurn, NameTable.From(ctx.Defs)).Apply(ctx);   // [조정값] growingPains.perTurn
            child.GrowingPainTurns++;
            if (child.GrowingPainTurns >= def.MaxTurns)   // [조정값] growingPains.maxTurns
            {
                string pain = child.GrowingPain;
                child.GrowingPain = null;
                child.GrowingPainTurns = 0;
                ctx.Bus.Publish(new GrowingPainChanged(pain, false, true));
            }
        }
    }
}
