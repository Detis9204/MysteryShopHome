using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 10: 손님 도감의 다음 친밀도 단계 힌트, 청년기 진입 꿈 이야기({dream})
    public class GuideHintTests
    {
        static GameContext NewCtx()
        {
            var defs = TestData.Load();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            foreach (var key in ctx.State.Child.Stats.Keys.ToList()) ctx.State.Child.Stats[key] = 0;
            return ctx;
        }

        [Test]
        public void 도감_힌트는_돕는_활동과_좋아하는_선물을_말한다()
        {
            var ctx = NewCtx();
            ctx.State.GuestRelations["halmeoni"] = 1;
            var hints = HintSystem.NextIntimacy(ctx, "halmeoni", false);
            Assert.IsTrue(hints.Any(h => h.Contains("‘뜨개방 정리 돕기’를 하면")), string.Join(" / ", hints));
            Assert.IsTrue(hints.Any(h => h.Contains("좋아하는 선물")));
            Assert.IsFalse(hints.Any(h => h.Contains("다음 단계까지")), "숫자는 숫자 자세히에서만");
            Assert.IsTrue(HintSystem.NextIntimacy(ctx, "halmeoni", true).Any(h => h.Contains("다음 단계까지")));
        }

        [Test]
        public void 가장_높은_단계면_더_할_말이_없다()
        {
            var ctx = NewCtx();
            ctx.State.GuestRelations["friend"] = 9999;
            CollectionAssert.AreEqual(new[] { "더없이 가까운 사이가 되었어요" }, HintSystem.NextIntimacy(ctx, "friend", true));
        }

        [Test]
        public void 꿈은_아이의_바람을_채운_엔딩을_먼저_고른다()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["appraisal"] = 50;   // top:appraisal → 어린 감정사의 바람
            Assert.AreEqual(ctx.Defs.Endings.First(e => e.Id == "end_young_appraiser").Dream, TextVars.DreamLine(ctx));
        }

        [Test]
        public void 바람이_없으면_가장_가까운_엔딩_그것도_없으면_기본_엔딩()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["stamina"] = 40;     // 감정안이 최고가 아니라 바람은 아님(동률 0이면 최고로 침)
            Assert.AreEqual(ctx.Defs.Endings.First(e => e.Id == "end_default").Dream, TextVars.DreamLine(ctx));
            ctx.State.Child.Stats["intellect"] = 30;   // 어린 감정사 조건 절반(지성 20 이상)
            Assert.AreEqual(ctx.Defs.Endings.First(e => e.Id == "end_young_appraiser").Dream, TextVars.DreamLine(ctx));
        }

        [Test]
        public void 청년기_진입_대사의_dream_변수가_바뀐다()
        {
            var ctx = NewCtx();
            var ev = ctx.Defs.FindEvent("ev_age_young");
            string line = ev.Lines.First(l => l.Contains("{dream}"));
            string text = TextVars.Apply(ctx, line);
            StringAssert.DoesNotContain("{", text);
            StringAssert.Contains(TextVars.DreamLine(ctx), text);
        }
    }
}
