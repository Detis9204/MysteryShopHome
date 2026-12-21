using MysteryShop.Common;
using MysteryShop.Presentation;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 한마디의 표정(04 267): 한마디 표정을 따르되 피로가 기준 이상이면 ‘지침’이 먼저
    public class SpokenFaceTests
    {
        GameContext ctx;

        [SetUp]
        public void SetUp() => ctx = TestData.NewContext();

        [Test]
        public void 한마디_표정을_따른다()
        {
            ctx.State.Child.Fatigue = 0;
            Assert.AreEqual("shy", AppearanceResolver.SpokenFace(ctx, "shy"));
        }

        [Test]
        public void 피로가_기준_이상이면_지침이_먼저()
        {
            ctx.State.Child.Fatigue = ctx.Defs.Balance.Growth.FatigueThreshold;
            Assert.AreEqual(ctx.Defs.Balance.Presentation.Faces["tired"], AppearanceResolver.SpokenFace(ctx, "joy"));
        }

        [Test]
        public void 한마디가_없으면_피로와_기분대로()
        {
            ctx.State.Child.Fatigue = 0;
            Assert.AreEqual(AppearanceResolver.AutoFace(ctx), AppearanceResolver.SpokenFace(ctx, null));
            Assert.AreEqual(AppearanceResolver.AutoFace(ctx), AppearanceResolver.SpokenFace(ctx, ""));
        }
    }
}
