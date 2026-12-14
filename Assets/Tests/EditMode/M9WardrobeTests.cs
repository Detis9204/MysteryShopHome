using System;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M9: 옷 고르기·시장(규칙 5), 딸 그림 조합과 그림 찾는 순서(docs/06-art.md "게임이 그림을 찾는 순서")
    public class M9WardrobeTests
    {
        static GameContext NewGame(GameDefinitions defs = null)
        {
            defs = defs ?? TestData.Load();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            new TurnController(ctx);   // 오프닝: 기본 옷 받기
            return ctx;
        }

        [Test]
        public void 고른_옷이_없으면_계절_평상복을_입는다()
        {
            var ctx = NewGame();
            Assert.AreEqual("child_casual_spring", OutfitRules.Worn(ctx).Id);
            ctx.State.Calendar.Season = "winter";
            Assert.AreEqual("child_casual_winter", OutfitRules.Worn(ctx).Id);
        }

        [Test]
        public void 시장에서_산_옷은_옷장에_들어가고_입을_수_있다()
        {
            var ctx = NewGame();
            int money = ctx.State.Wallet.Money;
            Assert.IsNull(EconomySystem.Buy(ctx, "item_onepiece"));
            Assert.AreEqual(money - 40, ctx.State.Wallet.Money);
            CollectionAssert.Contains(ctx.State.Wardrobe.Owned, "child_outing_onepiece");
            Assert.IsNotNull(EconomySystem.Buy(ctx, "item_onepiece"), "같은 옷은 한 벌만");

            var chosen = ProgressionSystem.Wear(ctx, "child_outing_onepiece");
            Assert.IsNull(chosen.Problem);
            Assert.IsFalse(chosen.Refused, "유년기는 거절하지 않음");
            Assert.AreEqual("child_outing_onepiece", OutfitRules.Worn(ctx).Id);

            ProgressionSystem.Wear(ctx, null);
            Assert.AreEqual("child_casual_spring", OutfitRules.Worn(ctx).Id);
            Assert.IsNotNull(ProgressionSystem.Wear(ctx, "child_work_nope").Problem);
        }

        [Test]
        public void 파는_조건을_채우지_않으면_살_수_없다()
        {
            var ctx = NewGame();
            ctx.State.Calendar.AgeStage = "teen";   // 봄 원피스는 age:child
            Assert.AreEqual("지금은 팔지 않아요", EconomySystem.Buy(ctx, "item_onepiece"));
        }

        [Test]
        public void 가게_꾸미기는_사는_즉시_장식이_켜진다()
        {
            var ctx = NewGame();
            Assert.IsNull(EconomySystem.Buy(ctx, "item_lamp"));
            ShopDecorSystem.Update(ctx);
            CollectionAssert.Contains(ctx.State.ShopDecor.Visible, "custom_lamp");
            Assert.AreEqual("이미 꾸몄어요", EconomySystem.Buy(ctx, "item_lamp"));
        }

        [Test]
        public void 사춘기에는_골라_준_외출복_대신_다른_외출복을_고를_수_있다()
        {
            var defs = TestData.Load();
            defs.Balance.Wardrobe.RefuseStages["teen"] = 100;
            defs.Outfits.Add(new OutfitDef { Id = "teen_outing_a", Stage = "teen", Kind = "outing", Source = "default", Image = "a" });
            defs.Outfits.Add(new OutfitDef { Id = "teen_outing_b", Stage = "teen", Kind = "outing", Source = "default", Image = "b" });
            var ctx = NewGame(defs);
            ctx.State.Calendar.AgeStage = "teen";
            ProgressionSystem.UpdateWardrobe(ctx);
            var chosen = ProgressionSystem.Wear(ctx, "teen_outing_a");
            Assert.IsTrue(chosen.Refused);
            Assert.AreEqual("teen_outing_b", ctx.State.Child.Outfit);
        }

        [Test]
        public void 딸에게_맡기기는_정해진_단계부터_열린다()
        {
            var ctx = NewGame();
            Assert.IsFalse(ProgressionSystem.CanLetChildChoose(ctx));
            Assert.IsNotNull(ProgressionSystem.LetChildChoose(ctx).Problem);
            ctx.State.Calendar.AgeStage = "young";
            var chosen = ProgressionSystem.LetChildChoose(ctx);
            Assert.IsNull(chosen.Problem);
            Assert.IsTrue(chosen.ByChild);
        }

        [Test]
        public void 딸_그림은_레이어_이름과_한_장짜리_후보를_차례로_만든다()
        {
            var ctx = NewGame();
            var look = AppearanceResolver.Daughter(ctx);
            CollectionAssert.AreEqual(new[]
            {
                "daughter_child_hairback", "daughter_child_body", "daughter_child_outfit_casual_spring",
                "daughter_child_face_normal", "daughter_child_hairfront",
            }, look.Layers);   // 새 게임은 기분 0 = 보통
            CollectionAssert.AreEqual(new[]
            {
                "daughter_child_stand_casual_spring", "daughter_child_stand_casual_winter", "daughter_child_stand_casual",
            }, look.Stands);

            var tryOn = AppearanceResolver.Daughter(ctx, "worry", "child_outing_onepiece");
            CollectionAssert.Contains(tryOn.Layers, "daughter_child_outfit_outing_onepiece");
            CollectionAssert.Contains(tryOn.Layers, "daughter_child_face_worry");
            CollectionAssert.AreEqual(new[] { "daughter_child_stand_outing_onepiece" }, tryOn.Stands);
        }

        [Test]
        public void 표정은_피로가_쌓이면_지침이다()
        {
            var ctx = NewGame();
            ctx.State.Child.Fatigue = ctx.Defs.Balance.Growth.FatigueThreshold;
            Assert.AreEqual("tired", AppearanceResolver.AutoFace(ctx));
            Assert.AreEqual("prop_room_stamina", AppearanceResolver.RoomProp(ctx));
            Assert.AreEqual("bg_room_child", AppearanceResolver.Room(ctx));
        }

        [Test]
        public void 옷장_설정과_물건_종류의_잘못을_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Balance.Wardrobe.RefuseStages["tean"] = 10;
            defs.Balance.Wardrobe.DelegateFrom = "adult";
            defs.Items.First(i => i.Id == "item_onepiece").Outfit = null;
            defs.Items.First(i => i.Id == "gift_tea").Category = "food";
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] balance/wardrobe: 없는 나이대 'tean'(refuseStages)");
            CollectionAssert.Contains(errors, "[오류] balance/wardrobe: 없는 나이대 'adult'(delegateFrom)");
            CollectionAssert.Contains(errors, "[오류] items/item_onepiece: 의상인데 outfit이 비어 있음");
            CollectionAssert.Contains(errors, "[오류] items/gift_tea: 알 수 없는 종류 'food'");
        }

        [Test]
        public void 저장하면_찍어_둔_썸네일을_그_칸_이름으로_남긴다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_m9_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new GameSession(TestData.Load(), new SaveStore(folder));
                session.KeepThumbnail(new byte[] { 9, 9, 9 });   // 새 게임 전에 찍힌 그림(지난 회차)은 새 저장 칸에 남지 않는다
                session.NewGame("mom", "하루", 1);
                Assert.IsFalse(File.Exists(session.ThumbnailPath(SaveStore.AutoSlot)), "지난 회차 그림이 자동 저장 칸에 남음");
                session.KeepThumbnail(new byte[] { 1, 2, 3 });   // 이번 계절 메인 화면: 같은 계절 자동 저장 칸에도 남긴다(04 249)
                CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, File.ReadAllBytes(session.ThumbnailPath(SaveStore.AutoSlot)));
                Assert.IsNull(session.SaveManual(1));
                CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, File.ReadAllBytes(session.ThumbnailPath("manual1")));
                Assert.IsTrue(File.Exists(session.ThumbnailPath(SaveStore.AutoSlot)));
                session.DeleteSlot("manual1");
                Assert.IsFalse(File.Exists(session.ThumbnailPath("manual1")));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }
}
