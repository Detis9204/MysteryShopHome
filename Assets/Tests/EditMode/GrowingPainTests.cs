using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 3-1: 성장통 상태 — 이벤트로 시작, 턴마다 효과, 타이르기로 풀림(보너스) 또는 maxTurns 뒤 저절로(보너스 없음)
    public class GrowingPainTests
    {
        static GameContext NewCtx()
        {
            var defs = TestData.Load();
            return new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
        }

        static void Apply(GameContext ctx, string effects) => EffectParser.Parse(effects, NameTable.From(ctx.Defs)).Apply(ctx);

        static bool Met(GameContext ctx, string condition) => ConditionParser.Parse(condition, NameTable.From(ctx.Defs)).Root.IsMet(ctx);

        [Test]
        public void 성장통은_하나만_시작하고_조건으로_알_수_있다()
        {
            var ctx = NewCtx();
            Assert.IsFalse(Met(ctx, "pain:any"));
            var seen = new List<GrowingPainChanged>();
            ctx.Bus.Subscribe<GrowingPainChanged>(seen.Add);
            Apply(ctx, "pain:sulky");
            Assert.AreEqual("sulky", ctx.State.Child.GrowingPain);
            Assert.IsTrue(Met(ctx, "pain:any"));
            Assert.IsTrue(Met(ctx, "pain:sulky"));
            Apply(ctx, "pain:sulky");   // 이미 있으면 무시
            Assert.AreEqual(1, seen.Count(p => p.Started));
        }

        [Test]
        public void 있는_동안_턴마다_기분이_내려가고_정해진_턴_뒤_저절로_풀린다()
        {
            var ctx = NewCtx();
            var def = ctx.Defs.Balance.GrowingPains.First(p => p.Id == "sulky");
            ctx.Defs.Balance.Mood.DecayPerTurn = 0;   // 기분 복귀를 빼고 성장통 효과만 본다
            var seen = new List<GrowingPainChanged>();
            ctx.Bus.Subscribe<GrowingPainChanged>(seen.Add);
            Apply(ctx, "pain:sulky");
            int moodBefore = ctx.State.Child.Mood;
            for (int i = 0; i < def.MaxTurns - 1; i++) ConditionSystem.EndTurn(ctx, false);
            Assert.AreEqual("sulky", ctx.State.Child.GrowingPain, "maxTurns 전에는 그대로");
            Assert.Less(ctx.State.Child.Mood, moodBefore);
            ConditionSystem.EndTurn(ctx, false);
            Assert.IsNull(ctx.State.Child.GrowingPain);
            Assert.IsTrue(seen.Any(p => !p.Started && p.Natural));
        }

        [Test]
        public void 타이르기로_풀면_보너스가_붙는다()
        {
            var ctx = NewCtx();
            Apply(ctx, "pain:sulky");
            int bond = GaugeAccess.Get(ctx, "bond");
            Apply(ctx, ctx.Defs.Balance.Conversation.Effects["scold"]);
            Assert.IsNull(ctx.State.Child.GrowingPain);
            Assert.AreEqual(bond + 2, GaugeAccess.Get(ctx, "bond"), "resolveEffects 유대 +2");
        }

        [Test]
        public void 성장통이_없을_때_타이르기는_보너스가_없다()
        {
            var ctx = NewCtx();
            int bond = GaugeAccess.Get(ctx, "bond");
            Apply(ctx, ctx.Defs.Balance.Conversation.Effects["scold"]);
            Assert.AreEqual(bond, GaugeAccess.Get(ctx, "bond"));
        }

        [Test]
        public void 없는_성장통을_쓰면_검사기가_알린다()
        {
            var defs = TestData.LoadWith("events", json => json.Replace("\"effects\": \"pain:sulky\"", "\"effects\": \"pain:angry\""));
            var report = DataValidator.Validate(defs);
            Assert.IsTrue(report.Errors.Any(e => e.Contains("없는 성장통 'angry'")));
        }
    }
}
