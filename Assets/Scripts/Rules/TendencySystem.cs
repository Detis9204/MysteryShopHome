using System;
using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;

// 규칙 6: 성향 2축. 활동은 턴마다 축마다 최대 1칸(활동표 tend의 합의 부호), 새 게임의 시작 성향.
// 이벤트 선택·타이르기는 효과(tend:)로 바로 움직이므로 여기서 다루지 않는다.
namespace MysteryShop.Rules
{
    public static class TendencySystem
    {
        // 이번 턴에 한 활동들의 tend를 축마다 더해, 합의 부호로 perTurn칸 움직인다.
        public static void ApplyTurn(GameContext ctx, IEnumerable<string> activityIds)
        {
            var balance = ctx.Defs.Balance.Tendency;
            var names = NameTable.From(ctx.Defs);
            var sums = new Dictionary<string, int>();
            foreach (var id in activityIds)
            {
                var activity = ctx.Defs.FindActivity(id);
                if (activity == null || string.IsNullOrWhiteSpace(activity.Tend)) continue;
                foreach (var (axis, amount) in Parse(activity.Tend))
                {
                    sums.TryGetValue(axis, out int v);
                    sums[axis] = v + amount;
                }
            }
            foreach (var axis in balance.Axes)
            {
                if (!sums.TryGetValue(axis.Id, out int sum) || sum == 0) continue;
                int step = Math.Sign(sum) * balance.PerTurn;   // [조정값] tendency.perTurn
                Shift(ctx, axis.Id, step);
            }
        }

        // 새 게임 시작 성향: "extrovert+" / "extrovert-" 처럼 축과 방향. 빈칸이면 0에서 시작.
        // 회차가 시작되기 전(버스가 생기기 전)에 상태에 바로 적는다.
        public static void Start(GameDefinitions defs, MysteryShop.State.GameState state, string side)
        {
            if (string.IsNullOrEmpty(side) || side.Length < 2) return;
            string axis = side.Substring(0, side.Length - 1);
            var balance = defs.Balance.Tendency;
            if (balance.Axes.All(a => a.Id != axis)) return;
            int sign = side.EndsWith("-") ? -1 : 1;
            state.Child.Tendencies[axis] = Math.Max(balance.Min, Math.Min(balance.Max, sign * balance.StartShift));   // [조정값] tendency.startShift
        }

        static void Shift(GameContext ctx, string axis, int amount)
        {
            var tendencies = ctx.State.Child.Tendencies;
            tendencies.TryGetValue(axis, out int before);
            new ShiftTendency(axis, amount).Apply(ctx);
            tendencies.TryGetValue(axis, out int after);
            if (after != before)
                ctx.Bus.Publish(new TendencyShifted { Axis = axis, Delta = after - before, Value = after });
        }

        // "extrovert+1, dreamer-1" → (축, 양)
        public static IEnumerable<(string axis, int amount)> Parse(string text)
        {
            foreach (var part in text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var p = part.Trim();
                int i = p.IndexOfAny(new[] { '+', '-' });
                if (i <= 0 || !int.TryParse(p.Substring(i), out int amount)) continue;
                yield return (p.Substring(0, i), amount);
            }
        }

        // 화면·기록용 말: "외향 3", "현실 2", 0이면 "가운데"
        public static string Describe(GameDefinitions defs, string axisId, int value)
        {
            var axis = defs.Balance.Tendency.Axes.FirstOrDefault(a => a.Id == axisId);
            if (axis == null) return $"{axisId} {value}";
            if (value == 0) return $"{axis.Low}·{axis.High} 가운데";
            return value > 0 ? $"{axis.High} {value}" : $"{axis.Low} {-value}";
        }
    }
}
