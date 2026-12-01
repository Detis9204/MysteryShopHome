using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 복장 38벌(2026-11-26 확정, 04 156~163): 목록, 손님 옷 선물, 장면 옷, 그림이 없을 때 평상복으로 대신
    public class OutfitListTests
    {
        static GameContext NewGame(GameDefinitions defs)
        {
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            new TurnController(ctx);   // 오프닝: 기본 옷 받기
            return ctx;
        }

        static void Apply(GameContext ctx, string effects) => EffectParser.Parse(effects, NameTable.From(ctx.Defs)).Apply(ctx);

        [Test]
        public void 정식_묶음에_복장_38벌이_있다()
        {
            var defs = TestData.LoadFull();
            Assert.AreEqual(38, defs.Outfits.Count);
            Assert.AreEqual(12, defs.Outfits.Count(o => o.Stage == "child"));
            Assert.AreEqual(13, defs.Outfits.Count(o => o.Stage == "teen"));
            Assert.AreEqual(13, defs.Outfits.Count(o => o.Stage == "young"));
            foreach (var stage in new[] { "child", "teen", "young" })
            {
                Assert.AreEqual(3, defs.Outfits.Count(o => o.Stage == stage && o.Kind == "outing"), stage);
                Assert.AreEqual(3, defs.Outfits.Count(o => o.Stage == stage && o.Kind == "event"), stage);
                Assert.AreEqual(stage == "child" ? 0 : 1, defs.Outfits.Count(o => o.Stage == stage && o.Kind == "uniform"), stage);
            }
            Assert.IsTrue(defs.Outfits.All(o => !string.IsNullOrEmpty(o.Name)));
            Assert.AreEqual("생일 니트와 주름치마", defs.Outfits.Single(o => o.Id == "teen_event_birthday").Name, "04 185");
            Assert.IsTrue(defs.Outfits.Where(o => o.Kind == "outing").All(o => o.Modifier != null), "외출복은 모두 효과가 있음");
            // 손님 선물 옷 3벌은 시장에 나오지 않는다(sell null)
            Assert.AreEqual(3, defs.Items.Count(i => i.Category == "outfit" && i.Sell == null));
            Assert.AreEqual(6, defs.Items.Count(i => i.Category == "outfit" && i.Sell != null));
        }

        [Test]
        public void 손님이_준_옷은_옷장에_들어가고_시장에서는_팔지_않는다()
        {
            var ctx = NewGame(TestData.LoadFull());
            Apply(ctx, "item:item_gift_vest+1");
            CollectionAssert.Contains(ctx.State.Wardrobe.Owned, "child_outing_vest");
            Assert.IsFalse(ctx.State.Inventory.ContainsKey("item_gift_vest"), "소지품에는 남지 않음");
            ctx.State.Wallet.Money = 1000;
            Assert.AreEqual("시장에서 팔지 않는 물건이에요", EconomySystem.Buy(ctx, "item_gift_track"));
            Assert.IsNull(ProgressionSystem.Wear(ctx, "child_outing_vest").Problem);
        }

        [Test]
        public void 손님_옷_선물은_친밀도와_연령_단계를_채우면_나온다()
        {
            var defs = TestData.LoadFull();
            var gift = defs.Events.Single(e => e.Id == "ev_gift_outfit_halmeoni");
            Assert.AreEqual("after", gift.Timing);
            StringAssert.Contains("guest:halmeoni>=4", gift.Condition);
            StringAssert.Contains("age:child", gift.Condition);
            StringAssert.Contains("item:item_gift_vest+1", gift.Effects);
        }

        [Test]
        public void 장면_옷은_지금_단계의_그_옷으로_보여_주고_입은_옷은_그대로다()
        {
            var ctx = NewGame(TestData.LoadFull());
            Assert.AreEqual("child_event_hanbok", AppearanceResolver.Daughter(ctx, null, null, "event_hanbok").OutfitId);
            Assert.AreEqual("child_casual_spring", OutfitRules.Worn(ctx).Id, "상태는 바뀌지 않음");
            // 유년기에는 교복이 없으니 입은 옷 그대로
            Assert.AreEqual("child_casual_spring", AppearanceResolver.Daughter(ctx, null, null, "uniform").OutfitId);
            // 앓아누운 동안(다음 턴 아침이 묶임)은 잠옷
            ctx.State.World.LockedSlot = "morning";
            Assert.AreEqual("child_sleep", AppearanceResolver.Daughter(ctx).OutfitId);
            // 생일·축제·설날·입학 이벤트에 장면 옷이 붙어 있다
            Assert.AreEqual("event_birthday", ctx.Defs.Events.Single(e => e.Id == "ev_birthday_teen").Outfit);
            Assert.AreEqual("uniform", ctx.Defs.Events.Single(e => e.Id == "ev_middle_school").Outfit);
        }

        [Test]
        public void 그림이_없는_옷은_그_계절_평상복_그림으로_대신한다()
        {
            var ctx = NewGame(TestData.LoadFull());
            var look = AppearanceResolver.Daughter(ctx, null, null, "event_hanbok");
            Assert.AreEqual("daughter_child_stand_event_hanbok", look.Stands[0]);
            Assert.AreEqual("daughter_child_stand_casual_spring", look.Stands[1]);
            // 입혀 보기는 대신하지 않는다(사려는 옷을 그대로 보여 줌)
            var tryOn = AppearanceResolver.Daughter(ctx, null, "child_outing_overall");
            CollectionAssert.AreEqual(new[] { "daughter_child_stand_outing_overall" }, tryOn.Stands);
        }

        [Test]
        public void 장면_옷과_복장_이름의_잘못을_검사기가_알린다()
        {
            var defs = TestData.LoadFull();
            defs.Events.First(e => e.Id == "ev_birthday").Outfit = "event_crown";
            defs.Balance.Wardrobe.SickOutfit = "pajama";
            defs.Outfits.First(o => o.Id == "teen_work").Name = "";
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] events/ev_birthday: 장면 옷 'event_crown'에 맞는 복장이 어느 단계에도 없음");
            CollectionAssert.Contains(errors, "[오류] balance/wardrobe: 장면 옷 'pajama'에 맞는 복장이 어느 단계에도 없음(sickOutfit)");
            CollectionAssert.Contains(errors, "[오류] outfits/teen_work: 복장의 name이 비어 있음");
        }
    }
}
