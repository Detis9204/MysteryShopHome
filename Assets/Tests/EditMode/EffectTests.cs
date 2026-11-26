using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    public class EffectTests
    {
        GameContext ctx;

        [SetUp]
        public void SetUp() => ctx = TestData.NewContext();

        void Apply(string text)
        {
            var parsed = EffectParser.Parse(text, TestData.Names(ctx));
            Assert.IsEmpty(parsed.Errors, text);
            parsed.Apply(ctx);
        }

        List<string> Queue() => ctx.State.World.EventQueue.Select(e => e.EventId).ToList();

        [TestCase("")]
        [TestCase("  ;  ")]
        public void 빈_효과는_아무것도_안_한다(string text)
        {
            var parsed = EffectParser.Parse(text, TestData.Names(ctx));
            Assert.IsEmpty(parsed.Errors);
            Assert.IsEmpty(parsed.Effects);
        }

        [TestCase("wrong:thing+1", "알 수 없는 효과 'wrong:thing+1'")]
        [TestCase("stat:intellect=5", "알 수 없는 효과 'stat:intellect=5'")]
        [TestCase("stat:intellect", "알 수 없는 효과 'stat:intellect'")]
        [TestCase("rep+", "알 수 없는 효과 'rep+'")]
        public void 문법_오류를_보고한다(string text, string expected)
        {
            CollectionAssert.Contains(EffectParser.Parse(text, TestData.Names(ctx)).Errors, expected);
        }

        [Test]
        public void 능력치는_고정값으로_오르고_연령_상한에서_멈춘다()
        {
            Apply("stat:appraisal+5");
            Assert.AreEqual(5, ctx.State.Child.Stats["appraisal"]);

            ctx.State.Child.Stats["appraisal"] = 198;
            Apply("stat:appraisal+5");
            Assert.AreEqual(200, ctx.State.Child.Stats["appraisal"]);

            ctx.State.Calendar.AgeStage = "teen";
            ctx.State.Child.Stats["appraisal"] = 349;
            Apply("stat:감정안+5");
            Assert.AreEqual(350, ctx.State.Child.Stats["appraisal"]);
        }

        [Test]
        public void 능력치는_최소값_아래로_내려가지_않는다()
        {
            ctx.State.Child.Stats["stamina"] = 1;
            Apply("stat:stamina-5");
            Assert.AreEqual(0, ctx.State.Child.Stats["stamina"]);
        }

        [Test]
        public void 게이지_범위()
        {
            Apply("gauge:fatigue+150; gauge:bond-5; gauge:mood+9");
            Assert.AreEqual(100, ctx.State.Child.Fatigue);
            Assert.AreEqual(0, ctx.State.Child.Bond);
            Assert.AreEqual(2, ctx.State.Child.Mood);
            Apply("gauge:기분-9");
            Assert.AreEqual(-2, ctx.State.Child.Mood);
        }

        [Test]
        public void 성향_범위()
        {
            Apply("tend:extrovert+15");
            Assert.AreEqual(10, ctx.State.Child.Tendencies["extrovert"]);
            Apply("tend:extrovert-25");
            Assert.AreEqual(-10, ctx.State.Child.Tendencies["extrovert"]);
        }

        [Test]
        public void 돈이_모자라면_적용하지_않고_경고한다()
        {
            var warnings = new List<ContentWarning>();
            ctx.Bus.Subscribe<ContentWarning>(warnings.Add);
            ctx.State.Wallet.Money = 10;

            Apply("money-20");
            Assert.AreEqual(10, ctx.State.Wallet.Money);
            Assert.AreEqual(1, warnings.Count);

            Apply("money-10");
            Assert.AreEqual(0, ctx.State.Wallet.Money);
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void 아이템_획득과_소모()
        {
            var warnings = new List<ContentWarning>();
            ctx.Bus.Subscribe<ContentWarning>(warnings.Add);

            Apply("item:gift_tea+2");
            Apply("item:gift_tea-1");
            Assert.AreEqual(1, ctx.State.Inventory["gift_tea"]);

            Apply("item:gift_tea-5");
            Assert.AreEqual(1, ctx.State.Inventory["gift_tea"]);
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void 친밀도_단계가_오르면_에피소드를_예약한다()
        {
            ctx.State.Calendar.Turn = 2;
            Apply("guest:dokkaebi+2");
            Assert.IsEmpty(Queue());

            Apply("guest:dokkaebi+1");
            CollectionAssert.AreEqual(new[] { "ev_dokkaebi_1" }, Queue());
            Assert.AreEqual(2, ctx.State.World.EventQueue[0].QueuedTurn);
        }

        [Test]
        public void 한_번에_두_단계가_올라도_에피소드를_모두_예약한다()
        {
            var raised = new List<int>();
            ctx.Bus.Subscribe<IntimacyLevelRaised>(e => raised.Add(e.Level));

            Apply("guest:halmeoni+7");

            CollectionAssert.AreEqual(new[] { "ev_halmeoni_1", "ev_halmeoni_2" }, Queue());
            CollectionAssert.AreEqual(new[] { 1, 2 }, raised);
        }

        [Test]
        public void 프로토타입의_친밀도는_2단계까지만_오른다()
        {
            Apply("guest:friend+100");
            Assert.AreEqual(2, Progress.IntimacyLevel(ctx, "friend"));
        }

        [Test]
        public void 평판_단계가_오르면_알린다()
        {
            var raised = new List<int>();
            ctx.Bus.Subscribe<ReputationLevelRaised>(e => raised.Add(e.Level));

            Apply("rep+4");
            Assert.IsEmpty(raised);
            Apply("rep+1");
            CollectionAssert.AreEqual(new[] { 1 }, raised);
        }

        [Test]
        public void 플래그_설정과_해제()
        {
            Apply("flag:ev_x");
            Assert.IsTrue(ctx.State.Flags.Contains("ev_x"));
            Apply("!flag:ev_x");
            Assert.IsFalse(ctx.State.Flags.Contains("ev_x"));
        }

        [Test]
        public void 누적_특성_장소는_중복을_무시한다()
        {
            Apply("count:count_x+1; count:count_x+2");
            Assert.AreEqual(3, ctx.State.Counters["count_x"]);

            Apply("trait:regular_darling; trait:regular_darling; loc:market; loc:market");
            Assert.AreEqual(1, ctx.State.Child.Traits.Count);
            Assert.AreEqual(1, ctx.State.World.UnlockedLocations.Count);
        }

        [Test]
        public void 예약_기억_칸_고정()
        {
            Apply("queue:ev_tired; queue:ev_tired; memory:ev_tired; memory:ev_tired; lock:rest");
            CollectionAssert.AreEqual(new[] { "ev_tired" }, Queue());
            CollectionAssert.AreEqual(new[] { "ev_tired" }, ctx.State.MemoryLog);
            Assert.AreEqual("rest", ctx.State.World.LockedSlot);
        }

        [Test]
        public void 적힌_순서대로_적용한다()
        {
            ctx.State.Wallet.Money = 0;
            Apply("money+10; money-10");
            Assert.AreEqual(0, ctx.State.Wallet.Money);

            var warnings = new List<ContentWarning>();
            ctx.Bus.Subscribe<ContentWarning>(warnings.Add);
            Apply("money-10; money+10");
            Assert.AreEqual(10, ctx.State.Wallet.Money);
            Assert.AreEqual(1, warnings.Count);
        }

        [Test]
        public void 문서의_효과_예시()
        {
            Apply("guest:dokkaebi+3; stat:appraisal+5; memory:ev_dokkaebi_1");
            Assert.AreEqual(3, ctx.State.GuestRelations["dokkaebi"]);
            Assert.AreEqual(5, ctx.State.Child.Stats["appraisal"]);
            CollectionAssert.AreEqual(new[] { "ev_dokkaebi_1" }, ctx.State.MemoryLog);
        }
    }
}
