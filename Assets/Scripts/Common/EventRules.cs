using MysteryShop.Definitions;

// 이벤트표 한 줄을 지금 재생할 수 있는지(반복 규칙·조건). 이벤트 처리와 부모 대화 풀이 함께 쓴다(규칙 3·7).
namespace MysteryShop.Common
{
    public static class EventRules
    {
        // 반복 규칙: once는 한 번만, "cooldown n"은 마지막 재생 후 n턴이 지나야 다시
        public static bool Ready(GameContext ctx, EventDef ev)
        {
            if (!ctx.State.World.EventLastTurn.TryGetValue(ev.Id, out int last)) return true;
            var parts = ev.Repeat.Split(' ');
            if (parts[0] == "cooldown" && parts.Length > 1 && int.TryParse(parts[1], out int wait))
                return ctx.State.Calendar.Turn - last >= wait;
            return false;
        }

        public static bool IsMet(GameContext ctx, EventDef ev) =>
            ConditionParser.Parse(ev.Condition, NameTable.From(ctx.Defs)).Root.IsMet(ctx);

        public static bool IsMet(GameContext ctx, string condition) =>
            ConditionParser.Parse(condition, NameTable.From(ctx.Defs)).Root.IsMet(ctx);

        // 조건 중 채운 비율(0~1). "모두(&)"로 묶인 조건은 채운 조각 수 / 전체, 그 밖에는 채웠으면 1(가까워진 엔딩, 규칙 10)
        public static double MetRatio(GameContext ctx, string condition)
        {
            var root = ConditionParser.Parse(condition, NameTable.From(ctx.Defs)).Root;
            if (root is AllCondition all)
            {
                int total = all.Parts.Count;
                if (total == 0) return 1;
                int met = 0;
                foreach (var part in all.Parts) if (part.IsMet(ctx)) met++;
                return (double)met / total;
            }
            return root.IsMet(ctx) ? 1 : 0;
        }
    }
}
