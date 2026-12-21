using MysteryShop.Common;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 화면 글은 데이터에서(2026-12-21, 코드 정리 5): 계절 이름 = 계절표 name, 기분 이름·가게 이름·화면 대사 = balance ui
    public class ScreenTextTests
    {
        GameContext ctx;

        [SetUp]
        public void SetUp() => ctx = TestData.NewContext();

        [Test]
        public void 계절_이름은_계절표에서_읽는다()
        {
            ctx.Defs.FindSeason("spring").Name = "새봄";
            Assert.AreEqual("새봄", Hangul.SeasonName(ctx.Defs, "spring"));
            Assert.AreEqual("새봄에 열려요", ContentText.Condition(ctx, "season:spring", false));
            Assert.AreEqual("nowhere", Hangul.SeasonName(ctx.Defs, "nowhere"));
        }

        [Test]
        public void 기분_이름은_balance에서_읽는다()
        {
            ctx.Defs.Balance.Ui.MoodNames["good"] = "맑음";
            Assert.AreEqual("맑음", Hangul.MoodName(ctx.Defs, "good"));
        }

        [Test]
        public void 화면_글이_비면_검사에서_걸린다()
        {
            const string error = "[오류] balance/ui: shopName이 비었거나 moodNames(good·normal·low)·lines(newGamePreview·consultWish·consultOther)에 빠진 칸이 있음";
            CollectionAssert.DoesNotContain(DataValidator.Validate(ctx.Defs).Errors, error);
            ctx.Defs.Balance.Ui.Lines.ConsultWish = " ";
            CollectionAssert.Contains(DataValidator.Validate(ctx.Defs).Errors, error);
        }
    }
}
