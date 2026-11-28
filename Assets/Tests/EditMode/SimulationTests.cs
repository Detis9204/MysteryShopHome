using System.Linq;
using MysteryShop.Rules;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 36턴 자동 시뮬레이션(2026-11-28): 전략 하나로 정식 묶음을 끝까지 돌리고 숫자를 모은다
    public class SimulationTests
    {
        [Test]
        public void 정식_묶음을_전략대로_끝까지_돌리고_열린_엔딩을_센다()
        {
            var defs = TestData.LoadFull();
            var strategy = new SimulationStrategy { Name = "배움 위주", Prefs = { "learn", "shop", "relax" } };
            var a = SimulationRunner.Run(defs, strategy, 1);
            var b = SimulationRunner.Run(defs, strategy, 1);
            Assert.IsTrue(a.Finished, "36턴을 끝까지");
            Assert.Contains("end_default", a.OpenEndings, "기본 엔딩은 항상 열림");
            CollectionAssert.AreEqual(a.OpenEndings, b.OpenEndings, "같은 시드면 같은 결과");
            Assert.AreEqual(a.MoneyEnd, b.MoneyEnd);
            Assert.AreEqual(7, a.Stats.Count);
        }

        [Test]
        public void 고르게_전략은_턴마다_분류를_바꾼다()
        {
            var defs = TestData.LoadFull();
            var strategy = new SimulationStrategy
            {
                Name = "고르게",
                Rotation = new System.Collections.Generic.List<System.Collections.Generic.List<string>>
                {
                    new System.Collections.Generic.List<string> { "learn" },
                    new System.Collections.Generic.List<string> { "shop" },
                },
            };
            var result = SimulationRunner.Run(defs, strategy, 3);
            Assert.IsTrue(result.Finished);
            Assert.Greater(result.EventsPlayed, 0);
        }
    }
}
