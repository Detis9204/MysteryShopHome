using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 정식 1차 데이터 묶음(data/full, 2026-11-26): 검사 통과, 36턴·능력치 7개·감성 재능, 끝까지 진행
    public class FullDataTests
    {
        [Test]
        public void 정식_묶음은_검사에서_오류가_없다()
        {
            var report = DataValidator.Validate(TestData.LoadFull());
            CollectionAssert.IsEmpty(report.Errors, string.Join("\n", report.Errors));
        }

        [Test]
        public void 정식_묶음은_36턴_능력치_7개_감성_재능이_있다()
        {
            var defs = TestData.LoadFull();
            Assert.AreEqual(36, defs.Balance.Prototype.Turns);
            Assert.AreEqual(5, defs.Balance.Prototype.IntimacyMaxLevel);
            var growth = defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup).Select(s => s.Id).ToList();
            CollectionAssert.AreEquivalent(new[] { "stamina", "intellect", "social", "appraisal", "sensitivity", "dexterity", "inspiration" }, growth);
            var talent = defs.Balance.Growth.Talent.Single(t => t.MasteryStep > 0);
            Assert.AreEqual("stat:sensitivity>=200", talent.Condition);
            Assert.IsNull(talent.Category, "모든 활동");
        }

        [Test]
        public void 정식_묶음으로_36턴을_끝까지_진행한다()
        {
            var defs = TestData.LoadFull();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 3), new MetaProgress());
            var game = new TurnController(ctx);
            int turns = 0;
            while (game.Phase == TurnPhase.Planning)
            {
                foreach (var band in new[] { "dusk", "afternoon", "morning" })
                    while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign
                           && ScheduleSystem.AssignPenalty(ctx, game.Plan, band) == null) { }
                ScheduleSystem.Place(ctx, game.Plan, "afternoon", "serve");
                ScheduleSystem.Place(ctx, game.Plan, "dusk", "rest");
                Assert.IsNull(game.RunTurn());
                turns++;
            }
            Assert.AreEqual(TurnPhase.Ending, game.Phase);
            Assert.AreEqual(36, turns);
            Assert.IsNull(game.ChooseEnding(game.Endings().First(o => o.Open).Id));
        }
    }
}
