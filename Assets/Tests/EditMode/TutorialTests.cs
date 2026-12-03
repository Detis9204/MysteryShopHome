using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 튜토리얼(규칙 11, 2026-12-04, 04 189~194): 첫 회차 1~4턴 동안 활동 분류와 부모 대화를 차례로 연다
    public class TutorialTests
    {
        static (GameContext ctx, TurnController game) NewGame(int runs)
        {
            var defs = TestData.LoadFull();
            var meta = new MetaProgress { Runs = runs };
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 7), meta);
            return (ctx, new TurnController(ctx));
        }

        static bool Open(GameContext ctx, string category) =>
            ctx.Defs.Activities.Where(a => a.Category == category).Any(a => ScheduleSystem.IsOpen(ctx, a));

        static void RunRestTurn(GameContext ctx, TurnController game)
        {
            foreach (var band in game.Plan.Bands.AsEnumerable().Reverse())
                while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign && ScheduleSystem.AssignPenalty(ctx, game.Plan, band) == null) { }
            ScheduleSystem.Place(ctx, game.Plan, "dusk", "rest");
            Assert.IsNull(game.RunTurn());
        }

        [Test]
        public void 첫_회차는_한_턴씩_활동과_대화가_열린다()
        {
            var (ctx, game) = NewGame(0);
            Assert.IsTrue(ctx.State.World.Tutorial);
            // 1턴: 배움·쉼만
            Assert.IsTrue(Open(ctx, "learn"));
            Assert.IsTrue(Open(ctx, "relax"));
            Assert.IsFalse(Open(ctx, "shop"));
            Assert.IsFalse(Open(ctx, "outing"));
            Assert.IsNull(ctx.State.World.TalkTopic, "대화는 4턴부터");
            StringAssert.Contains("배움", TutorialRules.Step(ctx).Guide);
            RunRestTurn(ctx, game);
            // 2턴: 가게 일
            Assert.IsTrue(Open(ctx, "shop"));
            Assert.IsFalse(Open(ctx, "outing"));
            RunRestTurn(ctx, game);
            // 3턴: 외출
            Assert.IsTrue(Open(ctx, "outing"));
            Assert.IsTrue(TutorialRules.IsLocked(ctx, TutorialRules.Talk));
            RunRestTurn(ctx, game);
            // 4턴: 부모 대화 — 첫날 대화가 이때 나온다
            Assert.IsFalse(TutorialRules.IsLocked(ctx, TutorialRules.Talk));
            Assert.AreEqual("talk_first", ctx.State.World.TalkTopic);
            RunRestTurn(ctx, game);
            Assert.IsNull(TutorialRules.Step(ctx), "5턴부터는 안내 없음");
        }

        [Test]
        public void 두_번째_회차부터는_처음부터_모두_열려_있다()
        {
            var (ctx, _) = NewGame(1);
            Assert.IsFalse(ctx.State.World.Tutorial);
            Assert.IsTrue(Open(ctx, "shop"));
            Assert.IsTrue(Open(ctx, "outing"));
            Assert.IsNull(TutorialRules.Step(ctx));
            Assert.AreEqual("talk_first", ctx.State.World.TalkTopic, "1턴 첫날 대화 그대로");
        }

        [Test]
        public void 튜토리얼_묶음의_잘못을_검사기가_알린다()
        {
            var defs = TestData.LoadFull();
            defs.Balance.Tutorial.Steps[0].Open.Add("magic");
            defs.Balance.Tutorial.Steps[1].Open.Add("learn");
            defs.Balance.Tutorial.Steps[2].Guide = "";
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] balance/tutorial: 알 수 없는 분류 'magic'(open)");
            CollectionAssert.Contains(errors, "[오류] balance/tutorial: 같은 분류가 두 단계에 있음 'learn'");
            CollectionAssert.Contains(errors, "[오류] balance/tutorial: 3턴 안내 문구가 비어 있음");
        }
    }
}
