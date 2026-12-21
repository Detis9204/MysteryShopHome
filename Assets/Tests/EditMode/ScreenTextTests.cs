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
            ctx.Defs.Balance.Ui.Names[Words.Mood]["good"] = "맑음";
            Assert.AreEqual("맑음", Words.Of(ctx.Defs, Words.Mood, "good"));
            Assert.AreEqual("기분 맑음", ContentText.Condition(ctx, "mood:good", true));
        }

        [Test]
        public void 화면_글이_비면_검사에서_걸린다()
        {
            const string error = "[오류] balance/ui: shopName·defaultChildName이 비었거나 lines(newGamePreview·consultWish·consultOther)에 빠진 칸이 있음";
            CollectionAssert.DoesNotContain(DataValidator.Validate(ctx.Defs).Errors, error);
            ctx.Defs.Balance.Ui.Lines.ConsultWish = " ";
            CollectionAssert.Contains(DataValidator.Validate(ctx.Defs).Errors, error);
        }

        // ── 이름표(balance ui.names): 새 분류·종류는 데이터에 이름만 더하면 된다 ──

        [Test]
        public void 이름표에_없는_id는_그대로_돌려준다()
        {
            Assert.AreEqual("유년기", Words.Stage(ctx.Defs, "child"));
            Assert.AreEqual("nowhere", Words.Of(ctx.Defs, Words.ItemCategory, "nowhere"));
            Assert.AreEqual("", Words.OrEmpty(ctx.Defs, Words.ItemLead, "gift"));
        }

        [Test]
        public void 새_분류는_이름만_더하면_화면_이름이_나온다()
        {
            ctx.Defs.Balance.Ui.Names[Words.ItemCategory]["book"] = "책";
            Assert.AreEqual("책", Words.Of(ctx.Defs, Words.ItemCategory, "book"));
        }

        [Test]
        public void 표가_쓰는_분류에_이름이_없으면_검사에서_걸린다()
        {
            ctx.Defs.Balance.Ui.Names[Words.ItemCategory].Remove("gift");
            CollectionAssert.Contains(DataValidator.Validate(ctx.Defs).Errors, "[오류] balance/ui: names.itemCategory에 'gift'의 이름이 없음");
        }

        [Test]
        public void 손님_종류는_도감_묶음_하나에만_들어간다()
        {
            string kind = ctx.Defs.Guests[0].Kind;
            foreach (var group in ctx.Defs.Balance.Ui.GuestGroups) group.Kinds.Remove(kind);
            CollectionAssert.Contains(DataValidator.Validate(ctx.Defs).Errors, $"[오류] balance/ui: guestGroups에 손님 종류 '{kind}'가 없거나 두 번 들어 있음");
        }

        [Test]
        public void 부모_호칭과_딸_기본_이름은_데이터에서_읽는다()
        {
            ctx.State.Profile.Parent = "dad";
            Assert.AreEqual("아빠, 안녕", TextVars.Apply(ctx, "{parent}, 안녕"));
            Assert.AreEqual("엄마", Words.Parent(ctx.Defs, null));
            Assert.AreEqual(ctx.Defs.Balance.Ui.DefaultChildName, Words.ChildName(ctx.Defs, "  "));
            Assert.AreEqual("나래", Words.ChildName(ctx.Defs, " 나래 "));
        }

        [Test]
        public void 저녁_시간대는_시간대_표의_dusk로_안다()
        {
            Assert.IsTrue(Words.IsDusk(ctx.Defs, "dusk"));
            Assert.IsFalse(Words.IsDusk(ctx.Defs, "morning"));
            Assert.IsFalse(Words.IsDusk(ctx.Defs, null));
        }
    }
}
