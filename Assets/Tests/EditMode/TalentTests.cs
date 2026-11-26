using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 1 재능(2026-11-24): 재능표 masteryStep — 감성 200 이상이면 숙련 승급 기준 −1회.
    // 감성 능력치는 콘텐츠 작업 때 들어오므로, 테스트에서는 같은 줄을 있는 능력치(사교)로 만들어 확인한다.
    public class TalentTests
    {
        static GameContext CtxWithTalent(int step = 1)
        {
            var ctx = TestData.NewContext();
            ctx.Defs.Balance.Growth.Talent.Add(new TalentBalance { Condition = "stat:social>=200", Category = null, Multiplier = 1, MasteryStep = step });
            ctx.State.Wallet.Money = 1000;
            return ctx;
        }

        static void Run(GameContext ctx, string activity, int times)
        {
            for (int i = 0; i < times; i++) ActivityResolver.Execute(ctx, new Placement { Band = "afternoon", ActivityId = activity });
        }

        [Test]
        public void 승급_기준을_앞당기고_1회_아래로는_내려가지_않는다()
        {
            var display = TestData.Load().FindActivity("display");   // 승급 4·10회
            Assert.AreEqual(1, GrowthCalculator.MasteryLevel(display, 3));
            Assert.AreEqual(2, GrowthCalculator.MasteryLevel(display, 3, 1));
            Assert.AreEqual(3, GrowthCalculator.MasteryLevel(display, 9, 1));
            Assert.AreEqual(3, GrowthCalculator.MasteryLevel(display, 1, 99), "기준은 1회 아래로 안 내려감(4·10 → 1·1)");
            Assert.AreEqual(1, GrowthCalculator.MasteryLevel(display, 0, 99), "0회는 승급 없음");
        }

        [Test]
        public void 재능_조건을_채우면_세_번째에_숙련이_오른다()
        {
            var ctx = CtxWithTalent();
            ctx.State.Child.Stats["social"] = 200;
            Run(ctx, "display", 3);
            Assert.AreEqual(2, ctx.State.Child.Mastery["display"]);

            var plain = CtxWithTalent();
            plain.State.Child.Stats["social"] = 0;
            Run(plain, "display", 3);
            Assert.AreEqual(1, plain.State.Child.Mastery["display"], "조건을 못 채우면 그대로 4회");
        }

        [Test]
        public void 한_번_오른_숙련은_조건을_잃어도_내려가지_않는다()
        {
            var ctx = CtxWithTalent(step: 2);   // 4회 → 2회에 승급
            ctx.State.Child.Stats["social"] = 200;
            Run(ctx, "display", 2);
            Assert.AreEqual(2, ctx.State.Child.Mastery["display"]);
            ctx.State.Child.Stats["social"] = 0;   // 재능을 잃음 → 3회째는 원래 기준(4회)으로 1단계지만
            Run(ctx, "display", 1);
            Assert.AreEqual(2, ctx.State.Child.Mastery["display"], "내려가지 않음");
        }

        [Test]
        public void 재능표가_잘못되면_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Balance.Growth.Talent.Add(new TalentBalance { Condition = "", Category = "dance", Multiplier = 1, MasteryStep = -1 });
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] balance/growth.talent: 없는 활동 분류 'dance'");
            CollectionAssert.Contains(errors, "[오류] balance/growth.talent: masteryStep은 0 이상");
        }
    }
}
