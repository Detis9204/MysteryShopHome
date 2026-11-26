using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 7: 축제 판정 — 가을에 나이마다 한 번, 가장 자신 있는 열린 부문, 단계별 기준으로 상, 상 효과, 관객, 작년 비교
    public class FestivalTests
    {
        static GameContext AutumnCtx()
        {
            var defs = TestData.Load();
            defs.Balance.Festival.Luck = 0;   // 운 없이 기준만 본다
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            ctx.State.Calendar.Season = "autumn";
            foreach (var key in ctx.State.Child.Stats.Keys.ToList()) ctx.State.Child.Stats[key] = 0;
            return ctx;
        }

        static List<FestivalJudged> Watch(GameContext ctx)
        {
            var seen = new List<FestivalJudged>();
            ctx.Bus.Subscribe<FestivalJudged>(seen.Add);
            return seen;
        }

        [Test]
        public void 가장_높은_능력치의_열린_부문에_나가고_기준으로_상을_받는다()
        {
            var ctx = AutumnCtx();
            ctx.State.Child.Stats["appraisal"] = 40;   // 유년기 은상 기준 35
            ctx.State.Child.Stats["social"] = 300;     // 노래 자랑은 사춘기부터라 못 나감
            int rep = ctx.State.Shop.ReputationPoints;
            var result = FestivalSystem.Run(ctx);
            Assert.AreEqual("guessing", result.Entry);
            Assert.AreEqual("silver", result.Grade);
            Assert.Greater(ctx.State.Shop.ReputationPoints, rep, "은상 효과 평판 +1");
            Assert.IsTrue(ctx.State.Flags.Contains("ev_festival_trophy_silver"), "은상은 은 트로피");
        }

        [Test]
        public void 기준을_못_넘으면_참가상이다()
        {
            var ctx = AutumnCtx();
            Assert.AreEqual("entry", FestivalSystem.Run(ctx).Grade);
            Assert.IsFalse(ctx.State.Flags.Any(f => f.StartsWith("ev_festival_trophy")));
        }

        [Test]
        public void 축제_계절이_아니거나_올해_이미_했으면_판정하지_않는다()
        {
            var ctx = AutumnCtx();
            ctx.State.Calendar.Season = "summer";
            Assert.IsNull(FestivalSystem.Run(ctx));
            ctx.State.Calendar.Season = "autumn";
            Assert.IsNotNull(FestivalSystem.Run(ctx));
            Assert.IsNull(FestivalSystem.Run(ctx), "같은 나이에 두 번은 없음");
            Assert.AreEqual(1, ctx.State.World.FestivalResults.Count);
        }

        [Test]
        public void 사춘기에는_부문이_넓어지고_작년_결과와_관객을_알린다()
        {
            var ctx = AutumnCtx();
            var seen = Watch(ctx);
            FestivalSystem.Run(ctx);   // 9세: 참가상
            ctx.State.Calendar.Age = 13;
            ctx.State.Calendar.AgeStage = "teen";
            ctx.State.Child.Stats["social"] = 150;   // 사춘기 은상 기준 140
            ctx.Defs.Balance.Prototype.IntimacyMaxLevel = 5;   // 프로토타입은 2단계까지라 관객 단계(3)를 보려고 늘림
            ctx.State.GuestRelations["halmeoni"] = 9999;   // 친밀도 최고 단계 → 관객
            FestivalSystem.Run(ctx);
            var last = seen.Last();
            Assert.AreEqual("singing", last.EntryId);
            Assert.AreEqual("silver", last.GradeId);
            Assert.AreEqual("entry", last.PrevGradeId);
            CollectionAssert.Contains(last.Audience, "halmeoni");
            StringAssert.Contains("작년 참가상", FestivalSystem.Describe(ctx.Defs, last));
        }

        [Test]
        public void 트로피_장식은_플래그로_보인다()
        {
            var ctx = AutumnCtx();
            ctx.State.Child.Stats["stamina"] = 100;
            FestivalSystem.Run(ctx);
            ShopDecorSystem.Update(ctx);
            CollectionAssert.Contains(ctx.State.ShopDecor.Visible, "trophy_festival", "금상 → 금 트로피");
            CollectionAssert.DoesNotContain(ctx.State.ShopDecor.Visible, "trophy_festival_silver");
            // 다음 해 은상 → 둘 다 진열(기본안 75)
            ctx.State.Calendar.Age++;
            ctx.State.Child.Stats["stamina"] = 40;
            FestivalSystem.Run(ctx);
            ShopDecorSystem.Update(ctx);
            CollectionAssert.IsSubsetOf(new[] { "trophy_festival", "trophy_festival_silver" }, ctx.State.ShopDecor.Visible);
        }

        [Test]
        public void 축제_부문의_능력치가_없으면_검사기가_알린다()
        {
            var defs = TestData.LoadWith("balance", json => json.Replace("\"stat\": \"stamina\", \"fromStage\"", "\"stat\": \"speed\", \"fromStage\""));
            var report = DataValidator.Validate(defs);
            Assert.IsTrue(report.Errors.Any(e => e.Contains("없는 능력치 'speed'")));
        }
    }
}
