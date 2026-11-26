using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 5(2026-11-24): 외출복 효과(입고 있는 동안), 후반 돈 쓸 곳 — 가게 증축, 진학 상담, 축제 출품 준비(service)
    public class MoneySinkTests
    {
        static GameContext NewCtx()
        {
            var ctx = TestData.NewContext();
            ctx.State.Wallet.Money = 1000;
            return ctx;
        }

        [Test]
        public void 외출복_효과는_입고_있는_동안만_걸린다()
        {
            var ctx = NewCtx();
            bool Outing(Definitions.TraitModifier m) => m.Target == "outing";
            Assert.AreEqual(1.0, Modifiers.Multiplier(ctx, Modifiers.ActivityBonus, Outing), 1e-9);
            Assert.IsNull(EconomySystem.Buy(ctx, "item_onepiece"));
            Assert.AreEqual(1.0, Modifiers.Multiplier(ctx, Modifiers.ActivityBonus, Outing), 1e-9, "사기만 하고 안 입으면 없음");
            ProgressionSystem.Wear(ctx, "child_outing_onepiece");
            Assert.AreEqual(1.05, Modifiers.Multiplier(ctx, Modifiers.ActivityBonus, Outing), 1e-9);
            ctx.State.Calendar.AgeStage = "teen";   // 작아진 옷 → 평상복
            Assert.AreEqual(1.0, Modifiers.Multiplier(ctx, Modifiers.ActivityBonus, Outing), 1e-9);
        }

        [Test]
        public void 가게_증축은_사춘기부터_평판_2단계에서_팔고_평판과_장식이_바뀐다()
        {
            var ctx = NewCtx();
            Assert.AreEqual("지금은 팔지 않아요", EconomySystem.Buy(ctx, "item_extension"), "유년기");
            ctx.State.Calendar.AgeStage = "teen";
            Assert.AreEqual("지금은 팔지 않아요", EconomySystem.Buy(ctx, "item_extension"), "평판 부족");
            ctx.State.Shop.ReputationPoints = ctx.Defs.Balance.Guest.ReputationThresholds[2];
            int rep = ctx.State.Shop.ReputationPoints;
            Assert.IsNull(EconomySystem.Buy(ctx, "item_extension"));
            Assert.AreEqual(rep + 2, ctx.State.Shop.ReputationPoints);
            ShopDecorSystem.Update(ctx);
            CollectionAssert.Contains(ctx.State.ShopDecor.Visible, "custom_extension");
            Assert.AreEqual("이미 꾸몄어요", EconomySystem.Buy(ctx, "item_extension"));
        }

        [Test]
        public void 출품_준비는_소지품에_남지_않고_그해_축제_점수에_더해진다()
        {
            var ctx = NewCtx();
            ctx.Defs.Balance.Festival.Luck = 0;
            foreach (var key in ctx.State.Child.Stats.Keys.ToList()) ctx.State.Child.Stats[key] = 0;
            ctx.State.Child.Stats["stamina"] = 10;
            ctx.State.Calendar.Season = "autumn";
            Assert.IsNull(EconomySystem.Buy(ctx, "item_festival_prep"));
            Assert.IsFalse(ctx.State.Inventory.ContainsKey("item_festival_prep"), "사는 즉시 씀");
            Assert.AreEqual("지금은 팔지 않아요", EconomySystem.Buy(ctx, "item_festival_prep"), "준비는 한 해 한 번");

            var result = FestivalSystem.Run(ctx);
            Assert.AreEqual(10 + ctx.Defs.Balance.Festival.PrepBonus, result.Score);
            Assert.IsFalse(ctx.State.Flags.Contains("ev_festival_prep"), "판정 뒤 사라짐");
            Assert.IsNull(EconomySystem.Buy(ctx, "item_festival_prep"), "다음 해에 다시 살 수 있음");
        }

        [Test]
        public void 진학은_학비가_있을_때만_고를_수_있다()
        {
            var ctx = NewCtx();
            var ev = ctx.Defs.FindEvent("ev_school_advance");
            ctx.State.Flags.Add("ev_age_young_seen");
            Assert.IsTrue(EventRules.IsMet(ctx, ev.Condition));
            var advance = ev.Choices[0];
            Assert.IsTrue(EventRules.IsMet(ctx, advance.Condition));
            ctx.State.Wallet.Money = 150;
            Assert.IsFalse(EventRules.IsMet(ctx, advance.Condition), "학비 200이 없으면 못 고름");
            Assert.IsTrue(EventRules.IsMet(ctx, ev.Choices[1].Condition));
        }

        [Test]
        public void 외출복이_아닌_옷에_보정이_있으면_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Outfits.First(o => o.Id == "child_work").Modifier = new Definitions.TraitModifier { Type = "activity_bonus", Target = "shop", Value = 0.1 };
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] outfits/child_work: 외출복이 아닌 복장에 modifier가 있음");
        }
    }
}
