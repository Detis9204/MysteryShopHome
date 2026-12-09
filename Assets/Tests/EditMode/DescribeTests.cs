using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 03 힌트 생성 규칙(2026-11-24): 조건·효과의 말로 된 설명과 숫자 설명
    public class DescribeTests
    {
        static GameContext NewCtx()
        {
            var ctx = TestData.NewContext();
            foreach (var key in ctx.State.Child.Stats.Keys.ToList()) ctx.State.Child.Stats[key] = 0;
            return ctx;
        }

        [Test]
        public void 조건은_말과_숫자_두_가지로_설명한다()
        {
            var ctx = NewCtx();
            Assert.AreEqual("지성이 아직 한참 모자라요", ContentText.Condition(ctx, "stat:intellect>=200", false));
            Assert.AreEqual("지성 200 이상", ContentText.Condition(ctx, "stat:intellect>=200", true));
            Assert.AreEqual("할머니 친밀도 3단계 이상".Replace("할머니", ctx.Defs.FindGuest("halmeoni").Name), ContentText.Condition(ctx, "guest:halmeoni>=3", true));
            Assert.AreEqual("끝낸 이야기 2번 이상", ContentText.Condition(ctx, "runs>=2", true));
        }

        [Test]
        public void 여러_조건의_숫자_설명은_못_채운_것만_잇는다()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["intellect"] = 250;
            Assert.AreEqual("체력 50 이상", ContentText.Condition(ctx, "stat:intellect>=200 & stat:stamina>=50", true).Replace(ctx.Defs.FindStat("stamina").Name, "체력"));
        }

        [Test]
        public void 효과는_말과_숫자_두_가지로_설명하고_숨길_것은_뺀다()
        {
            var ctx = NewCtx();
            string text = "stat:intellect+30; gauge:bond+3; money-200; flag:ev_school_advanced";
            Assert.AreEqual("지성이 올라요 · 더 가까워져요 · 돈이 들어요", ContentText.Effects(ctx, text, false));
            Assert.AreEqual($"지성 +30 · {ctx.Defs.FindStat("bond").Name} +3 · 돈 -200", ContentText.Effects(ctx, text, true));
            Assert.AreEqual("", ContentText.Effects(ctx, "flag:ev_x_seen; count:count_x+1; memory:ev_birthday", false));
            Assert.AreEqual("기분이 좋아져요", ContentText.Effects(ctx, "gauge:mood+1", false));
        }

        [Test]
        public void 배율은_말과_퍼센트로_설명한다()
        {
            var ctx = NewCtx();
            var outing = new TraitModifier { Type = Modifiers.ActivityBonus, Target = "outing", Value = 0.05 };
            StringAssert.Contains("+5%", ContentText.Modifier(ctx, outing, true));
            StringAssert.Contains("조금 더 자라요", ContentText.Modifier(ctx, outing, false));
            Assert.AreEqual("가게 수입 +10%", ContentText.Modifier(ctx, new TraitModifier { Type = Modifiers.ShopIncome, Value = 0.10 }, true));
        }

        [Test]
        public void 잠긴_시작_혜택은_숫자_자세히에서_숫자_힌트를_보인다()
        {
            var defs = TestData.Load();
            var meta = new MetaProgress();
            Assert.AreEqual("이야기를 두 번 끝내 보면 열려요", PerkSystem.Options(defs, meta).First(o => o.Perk.Id == "eager_learner").Hint);
            Assert.AreEqual("끝낸 이야기 2번 이상", PerkSystem.Options(defs, meta, true).First(o => o.Perk.Id == "eager_learner").Hint);
        }
    }
}
