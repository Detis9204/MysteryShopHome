using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 0·5: 바깥 아르바이트(사춘기부터, 수당 12)와 저녁 산책(저녁 외출은 장소의 duskEvents를 굴림)
    public class OutsideJobTests
    {
        static GameContext NewCtx()
        {
            var defs = TestData.Load();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            foreach (var l in defs.Locations) ctx.State.World.UnlockedLocations.Add(l.Id);
            return ctx;
        }

        [Test]
        public void 바깥_아르바이트는_사춘기부터_열린다()
        {
            var ctx = NewCtx();
            var job = ctx.Defs.FindActivity("market_help");
            Assert.AreEqual("parttime", job.Category);
            Assert.AreEqual("바깥 아르바이트", Words.Of(ctx.Defs, Words.ActivityCategory, job.Category));
            Assert.IsFalse(ScheduleSystem.IsOpen(ctx, job), "유년기에는 닫힘");
            ctx.State.Calendar.AgeStage = "teen";
            Assert.IsTrue(ScheduleSystem.IsOpen(ctx, job));
            ctx.State.Calendar.AgeStage = "young";
            Assert.IsTrue(ScheduleSystem.IsOpen(ctx, job));
        }

        [Test]
        public void 바깥_아르바이트는_가게_일보다_수당이_높고_손님을_부르지_않는다()
        {
            var ctx = NewCtx();
            var job = ctx.Defs.FindActivity("market_help");
            var shop = ctx.Defs.FindActivity("serve");
            Assert.Greater(job.Wage / job.Ap, shop.Wage / shop.Ap);
            Assert.IsFalse(job.DrawsGuest);
            Assert.AreEqual(new List<string> { "afternoon" }, job.Bands);
        }

        static List<string> Played(GameContext ctx, string band)
        {
            var seen = new List<string>();
            ctx.Bus.Subscribe<EventPlayed>(e => seen.Add(e.EventId));
            EventScheduler.TryDuring(ctx, new FirstAvailableDecider(), "park", band);
            return seen;
        }

        static GameContext AlwaysCtx()
        {
            var ctx = NewCtx();
            foreach (var ev in ctx.Defs.Events.Where(e => e.Id == "ev_park_cat" || e.Id == "ev_park_firefly")) ev.Condition = "";   // 확률 없이
            return ctx;
        }

        [Test]
        public void 저녁_외출은_저녁_산책_이벤트를_굴린다()
        {
            CollectionAssert.AreEqual(new[] { "ev_park_firefly" }, Played(AlwaysCtx(), "dusk"));
        }

        [Test]
        public void 낮_외출은_원래_이벤트를_굴린다()
        {
            CollectionAssert.AreEqual(new[] { "ev_park_cat" }, Played(AlwaysCtx(), "afternoon"));
        }

        [Test]
        public void 저녁_목록이_비면_낮_목록을_쓴다()
        {
            var ctx = AlwaysCtx();
            ctx.Defs.Locations.First(l => l.Id == "park").DuskEvents.Clear();
            CollectionAssert.AreEqual(new[] { "ev_park_cat" }, Played(ctx, "dusk"));
        }

        [Test]
        public void 장소에_활동_중_이벤트가_아닌_것을_넣으면_검사기가_알린다()
        {
            var defs = TestData.LoadWith("locations", json => json.Replace("\"ev_park_firefly\"", "\"ev_sulky\""));
            var report = DataValidator.Validate(defs);
            Assert.IsTrue(report.Errors.Any(e => e.Contains("활동 중 이벤트가 아님 'ev_sulky'")));
        }
    }
}
