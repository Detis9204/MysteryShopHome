using System.Linq;
using MysteryShop.Definitions;

// 튜토리얼(규칙 11, 2026-12-04): 첫해 몇 턴 동안 활동 분류와 부모 대화를 차례로 연다.
// 무엇이 언제 열리는지는 balance.json tutorial(데이터). 스케줄·대화 시스템과 화면이 함께 읽는다(시스템끼리 부르지 않으려고 공통에 둠).
namespace MysteryShop.Common
{
    public static class TutorialRules
    {
        public const string Talk = "talk";   // 부모 대화를 가리키는 이름(활동 분류가 아님)

        // 새 게임 때 한 번: 켤 조건(when)을 채우면 이 회차는 튜토리얼을 한다
        public static void Begin(GameContext ctx)
        {
            var tutorial = ctx.Defs.Balance.Tutorial;
            ctx.State.World.Tutorial = tutorial != null && EventRules.IsMet(ctx, tutorial.When);
        }

        // 그 분류(또는 talk)가 열리는 턴. 튜토리얼이 아니거나 단계에 없으면 0(처음부터 열림)
        public static int OpensAt(GameContext ctx, string key)
        {
            var tutorial = ctx.Defs.Balance.Tutorial;
            if (!ctx.State.World.Tutorial || tutorial == null || key == null) return 0;
            return tutorial.Steps.FirstOrDefault(s => s.Open.Contains(key))?.Turn ?? 0;
        }

        public static bool IsLocked(GameContext ctx, string key) => ctx.State.Calendar.Turn < OpensAt(ctx, key);

        // 지금 턴의 단계(안내 문구). 튜토리얼이 아니거나 그 턴 단계가 없으면 null
        public static TutorialStep Step(GameContext ctx)
        {
            var tutorial = ctx.Defs.Balance.Tutorial;
            if (!ctx.State.World.Tutorial || tutorial == null) return null;
            return tutorial.Steps.FirstOrDefault(s => s.Turn == ctx.State.Calendar.Turn);
        }
    }
}
