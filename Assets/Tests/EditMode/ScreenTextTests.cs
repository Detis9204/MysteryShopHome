using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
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
        // ── 구조 확장(04 269~271): 게이지·종류의 동작·장식 칸·그림 이름 틀 ──

        [Test]
        public void 능력치표에_더한_게이지는_조건과_효과에_쓸_수_있다()
        {
            var defs = TestData.LoadWith("stats", json => json.TrimEnd().TrimEnd(']') +
                ",{\"id\":\"trust\",\"name\":\"믿음\",\"group\":\"gauge\",\"min\":0,\"max\":10,\"order\":9,\"display\":\"bar\"}]");
            var game = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            Assert.AreEqual(0, GaugeAccess.Get(game, "trust"));
            ContentUse.Apply(game, "gauge:trust+4");
            Assert.IsTrue(ContentUse.IsMet(game, "gauge:trust>=4"));
            ContentUse.Apply(game, "gauge:믿음+99");
            Assert.AreEqual(10, GaugeAccess.Get(game, "trust"), "표의 max에서 멈춘다");
            Assert.AreEqual(0, game.State.Child.Fatigue);
        }

        [Test]
        public void 게이지_말은_이름표에서_읽는다()
        {
            Assert.AreEqual("피로가 풀려요", ContentText.Effects(ctx, "gauge:fatigue-5", false));
            Assert.AreEqual("기분 +1", ContentText.Effects(ctx, "gauge:mood+1", true));
        }

        [Test]
        public void 종류의_동작은_types_표에서_읽는다()
        {
            Assert.IsTrue(ctx.Defs.ItemCategory("service").UseOnBuy);
            Assert.IsFalse(ctx.Defs.ItemCategory("service").Keep);
            Assert.IsTrue(ctx.Defs.ItemCategory("gift").Giftable);
            Assert.IsTrue(ctx.Defs.ItemCategory("nowhere").Keep, "표에 없는 종류는 소지품에 남는 보통 물건");
            Assert.IsTrue(ctx.Defs.OutfitKind("casual").Seasonal);
            Assert.IsTrue(ctx.Defs.OutfitKind("outing").Outing);
            Assert.IsTrue(ctx.Defs.DecorKind("gift").Shelf);
        }

        [Test]
        public void types에_없는_종류와_없는_장식_칸은_검사에서_걸린다()
        {
            var item = ctx.Defs.Items[0];
            ctx.Defs.Balance.Types.ItemCategories.RemoveAll(c => c.Id == item.Category);
            var decor = ctx.Defs.Decor[0];
            ctx.Defs.Balance.Ui.DecorSlots.RemoveAll(x => x.Id == decor.Slot);
            var errors = DataValidator.Validate(ctx.Defs).Errors;
            CollectionAssert.Contains(errors, $"[오류] items/{item.Id}: 알 수 없는 종류 '{item.Category}'");
            CollectionAssert.Contains(errors, $"[오류] decor/{decor.Id}: 알 수 없는 칸 '{decor.Slot}'");
        }

        [Test]
        public void 그림_이름은_이름_틀로_만든다()
        {
            Assert.AreEqual("bg_shop_dusk", ArtNames.Of(ctx.Defs, ArtNames.Shop, ("time", "dusk")));
            Assert.AreEqual("bg_market_day", ArtNames.Of(ctx.Defs, ArtNames.Place, ("location", "market"), ("time", "day")));
            Assert.AreEqual("daughter_child_stand_casual", ArtNames.Stand(ctx.Defs.Balance.Wardrobe, "child", "casual"));
            ctx.Defs.Balance.Ui.ArtNames.Remove(ArtNames.Icon);
            CollectionAssert.Contains(DataValidator.Validate(ctx.Defs).Errors, "[오류] balance/ui: artNames에 'icon' 이름 틀이 없음");
        }

        [Test]
        public void 사진_장식_개수가_음수면_검사에서_걸린다()
        {
            ctx.Defs.Balance.Presentation.PhotoDecorMax = -1;
            CollectionAssert.Contains(DataValidator.Validate(ctx.Defs).Errors, "[오류] balance/presentation: photoDecorMax는 0 이상이어야 함");
        }

        [Test]
        public void 사진_장식은_새로_생긴_것이_먼저고_계절_상품이_맨_뒤다()
        {
            var seasonal = ctx.Defs.Decor.First(d => ctx.Defs.DecorKind(d.Kind).Seasonal);
            var others = ctx.Defs.Decor.Where(d => !ctx.Defs.DecorKind(d.Kind).Seasonal).Take(2).ToList();
            Assert.AreEqual(2, others.Count);
            var first = new AlbumPhoto { Turn = 3, Decor = { seasonal.Id, others[0].Id } };
            var second = new AlbumPhoto { Turn = 7, Decor = { seasonal.Id, others[0].Id, others[1].Id } };
            var album = new System.Collections.Generic.List<AlbumPhoto> { first, second };
            CollectionAssert.AreEqual(new[] { others[0].Id, seasonal.Id }, PhotoDecor.Pick(ctx.Defs, album, first).Select(d => d.Id).ToList());
            CollectionAssert.AreEqual(new[] { others[1].Id, others[0].Id, seasonal.Id }, PhotoDecor.Pick(ctx.Defs, album, second).Select(d => d.Id).ToList());
        }
    }
}
