using System.Linq;
using MysteryShop.Common;

// 규칙 12: 딸의 한마디(말풍선). 그 화면에 쓰는 한마디 중 조건이 맞고 최근에 쓰지 않은 것 하나를 고른다.
// 기억 콜백(mem: 조건)과 능력치 상한 안내도 한마디표의 조건으로 만든다. 사춘기처럼 말수가 줄어드는 단계는 확률로 거른다.
namespace MysteryShop.Rules
{
    public static class BubbleSystem
    {
        // 메인 화면의 한마디는 턴마다 한 번만 고른다(불러와도 같은 한마디).
        public static BubbleShown Main(GameContext ctx)
        {
            var world = ctx.State.World;
            int turn = ctx.State.Calendar.Turn;
            if (world.MainBubbleTurn == turn)
            {
                var kept = ctx.Defs.Bubbles.FirstOrDefault(b => b.Id == world.MainBubbleId);
                return kept == null ? null
                    : new BubbleShown { Screen = kept.Screen, BubbleId = kept.Id, Face = kept.Face, Text = TextVars.Apply(ctx, kept.Text) };
            }
            var shown = Pick(ctx, "main");
            world.MainBubbleTurn = turn;
            world.MainBubbleId = shown?.BubbleId;
            return shown;
        }

        // 스케줄·상태 화면의 한마디도 턴마다 한 번만 고른다(화면을 다시 그려도 난수를 더 쓰지 않는다, 04 252).
        public static BubbleShown ForScreen(GameContext ctx, string screen)
        {
            var world = ctx.State.World;
            int turn = ctx.State.Calendar.Turn;
            if (world.ScreenBubbleTurn.TryGetValue(screen, out int picked) && picked == turn)
            {
                world.ScreenBubbleId.TryGetValue(screen, out string id);
                var kept = id == null ? null : ctx.Defs.Bubbles.FirstOrDefault(b => b.Id == id);
                return kept == null ? null
                    : new BubbleShown { Screen = kept.Screen, BubbleId = kept.Id, Face = kept.Face, Text = TextVars.Apply(ctx, kept.Text) };
            }
            var shown = Pick(ctx, screen);
            world.ScreenBubbleTurn[screen] = turn;
            world.ScreenBubbleId[screen] = shown?.BubbleId;
            return shown;
        }

        public static BubbleShown Pick(GameContext ctx, string screen)
        {
            var balance = ctx.Defs.Balance.Bubble;
            int turn = ctx.State.Calendar.Turn;
            if (balance.QuietStages.TryGetValue(ctx.State.Calendar.AgeStage, out int rate)     // [조정값] quietStages
                && !GameRandom.Roll(ctx.State, rate))
                return null;

            var used = ctx.State.World.BubbleLastTurn;
            var pick = ctx.Defs.Bubbles
                .Where(b => b.Screen == screen)
                .Where(b => !used.TryGetValue(b.Id, out int last) || (!b.Once && turn - last >= balance.Cooldown))   // [조정값] cooldown, once는 회차에 한 번
                .Where(b => EventRules.IsMet(ctx, b.Condition))
                .OrderBy(b => b.Priority)
                .FirstOrDefault();
            if (pick == null) return null;

            used[pick.Id] = turn;
            var shown = new BubbleShown { Screen = screen, BubbleId = pick.Id, Face = pick.Face, Text = TextVars.Apply(ctx, pick.Text) };
            ctx.Bus.Publish(shown);
            return shown;
        }
    }
}
