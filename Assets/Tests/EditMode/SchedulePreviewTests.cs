using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 스케줄 개편(2026-12-04, 08 4-3, 04 201): 카드 효과 어림과 ‘이번 계절이 지나면’ 합계는 규칙 쪽 미리보기가 준다
    public class SchedulePreviewTests
    {
        [Test]
        public void 활동_효과_어림은_주_능력치_기본값과_부_능력치_가운데와_줄어드는_것이다()
        {
            var defs = TestData.LoadFull();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress { Runs = 1 });
            var study = defs.FindActivity("study");
            var estimate = ScheduleSystem.Estimate(ctx, study);
            Assert.AreEqual(study.Primary.Amount, estimate.Stats[study.Primary.Stat]);
            if (study.Secondary != null)
                Assert.AreEqual((study.Secondary.Min + study.Secondary.Max) / 2, estimate.Stats[study.Secondary.Stat]);
            foreach (var down in study.Decrease) Assert.Less(estimate.Stats[down.Stat], 0, down.Stat);
            Assert.AreEqual(study.Fatigue, estimate.Fatigue);
            Assert.AreEqual(study.Wage - study.Cost, estimate.Money);

            // 손님 돕기는 그 손님 친밀도가 오른다(활동 효과 guest:…)
            var help = defs.Activities.First(a => a.Category == "job" && a.Effects.StartsWith("guest:"));
            Assert.Greater(ScheduleSystem.Estimate(ctx, help).Guests.Values.Sum(), 0, help.Id);
        }

        [Test]
        public void 미리보기_합계는_넣은_활동을_모두_더한다()
        {
            var defs = TestData.LoadFull();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress { Runs = 1 });
            var game = new TurnController(ctx);
            Assert.IsNull(ScheduleSystem.Place(ctx, game.Plan, "morning", "study"));
            Assert.IsNull(ScheduleSystem.Place(ctx, game.Plan, "afternoon", "study"));
            var preview = ScheduleSystem.Preview(ctx, game.Plan);
            // 두 번째 공부는 같은 활동 체감(규칙 1, 2026-12-09)으로 주 능력치가 줄어든 값
            var first = ScheduleSystem.Estimate(ctx, defs.FindActivity("study"), 0);
            var second = ScheduleSystem.Estimate(ctx, defs.FindActivity("study"), 1);
            foreach (var stat in first.Stats) Assert.AreEqual(stat.Value + second.Stats[stat.Key], preview.Stats[stat.Key], stat.Key);
            Assert.Less(second.Stats["intellect"], first.Stats["intellect"]);
        }

        [Test]
        public void 화살표_경계는_오름차순이어야_한다()
        {
            var defs = TestData.LoadFull();
            Assert.AreEqual(new[] { 1, 6, 15 }, defs.Balance.Ui.ArrowSteps.ToArray());
            defs.Balance.Ui.ArrowSteps = new System.Collections.Generic.List<int> { 6, 1 };
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] balance/ui: arrowSteps가 1 이상의 오름차순이 아님");
        }
    }
}
