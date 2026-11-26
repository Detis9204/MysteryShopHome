using System.Collections.Generic;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 6: 성향 2축(활동은 턴마다 축마다 최대 1칸, 타이르기는 가장 치우친 축을 가운데로), 특성 보정, 시작 성향(규칙 11)
    public class TendencyTests
    {
        static GameContext NewCtx()
        {
            var defs = TestData.Load();
            return new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
        }

        static int Axis(GameContext ctx, string axis) => ctx.State.Child.Tendencies.TryGetValue(axis, out int v) ? v : 0;

        [Test]
        public void 활동의_성향은_합의_부호로_턴마다_한_칸만_움직인다()
        {
            var ctx = NewCtx();
            // 손님 응대(외향+1) 둘 + 가게 정리(외향−1) 하나 = +1 → 외향 1칸, 공부(현실)는 dreamer −1
            TendencySystem.ApplyTurn(ctx, new[] { "serve", "serve", "display", "study" });
            Assert.AreEqual(1, Axis(ctx, "extrovert"));
            Assert.AreEqual(-1, Axis(ctx, "dreamer"));
            // 합이 0이면 그대로
            TendencySystem.ApplyTurn(ctx, new[] { "serve", "display" });
            Assert.AreEqual(1, Axis(ctx, "extrovert"));
            // 손님 응대를 아무리 많이 해도 한 턴에 1칸(tendency.perTurn)
            TendencySystem.ApplyTurn(ctx, new[] { "serve", "serve", "serve", "serve" });
            Assert.AreEqual(2, Axis(ctx, "extrovert"));
        }

        [Test]
        public void 성향은_범위_끝에서_멈춘다()
        {
            var ctx = NewCtx();
            for (int i = 0; i < 30; i++) TendencySystem.ApplyTurn(ctx, new[] { "park" });
            Assert.AreEqual(ctx.Defs.Balance.Tendency.Max, Axis(ctx, "dreamer"));
        }

        [Test]
        public void 타이르기는_가장_치우친_축을_가운데로_한_칸_돌린다()
        {
            var ctx = NewCtx();
            ctx.State.Child.Tendencies["extrovert"] = 2;
            ctx.State.Child.Tendencies["dreamer"] = -5;
            EffectParser.Parse(ctx.Defs.Balance.Conversation.Effects["scold"], NameTable.From(ctx.Defs)).Apply(ctx);
            Assert.AreEqual(-4, Axis(ctx, "dreamer"), "더 치우친 현실 쪽이 한 칸 돌아옴");
            Assert.AreEqual(2, Axis(ctx, "extrovert"));
        }

        [Test]
        public void 특성_보정은_맞는_활동의_주_능력치를_키운다()
        {
            var ctx = NewCtx();
            var serve = ctx.Defs.FindActivity("serve");
            ctx.State.Child.Mood = 0;
            var defs = ctx.Defs;
            defs.Balance.Growth.RandomRange = 0;   // 무작위 없이 비교
            int plain = GrowthCalculator.Primary(ctx, serve, 1);
            ctx.State.Child.Traits.Add("regular_darling");   // activity_bonus serve +0.05
            int bonus = GrowthCalculator.Primary(ctx, serve, 1);
            Assert.AreEqual(System.Math.Floor(plain * 1.05 + 0.5), bonus);
            // 분류(target = outing) 보정은 다른 분류 활동에 붙지 않는다
            ctx.State.Child.Traits.Clear();
            ctx.State.Child.Traits.Add("daydreamer");
            Assert.AreEqual(plain, GrowthCalculator.Primary(ctx, serve, 1));
        }

        [Test]
        public void 새_게임에서_고른_시작_성향으로_시작한다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_tend_" + System.Guid.NewGuid().ToString("N"));
            var session = new GameSession(TestData.Load(), new SaveStore(folder));
            session.NewGame(new NewGameSetup { StartTendency = "dreamer-" }, 3);
            Assert.AreEqual(-session.Defs.Balance.Tendency.StartShift, session.Ctx.State.Child.Tendencies["dreamer"]);
            Directory.Delete(folder, true);
        }

        [Test]
        public void 성향_이름은_양_끝_이름으로_말한다()
        {
            var defs = TestData.Load();
            Assert.AreEqual("외향 3", TendencySystem.Describe(defs, "extrovert", 3));
            Assert.AreEqual("현실 2", TendencySystem.Describe(defs, "dreamer", -2));
        }

        [Test]
        public void 성향_데이터가_잘못되면_검사기가_알린다()
        {
            var defs = TestData.LoadWith("activities", json => json.Replace("\"tend\": \"extrovert+1\"", "\"tend\": \"bravery+1\""));
            var report = DataValidator.Validate(defs);
            Assert.IsTrue(report.Errors.Any(e => e.Contains("없는 성향 축 'bravery'")));
        }
    }
}
