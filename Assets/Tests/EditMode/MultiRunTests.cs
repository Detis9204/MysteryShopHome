using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 11 다회차 시작 혜택: 엔딩 때 특성 기록·추억 포인트·회차 수, 혜택 열림, 포인트 안에서 고르기, 시작 효과와 회차 내 배율
    public class MultiRunTests
    {
        string folder;

        [SetUp]
        public void MakeFolder() => folder = Path.Combine(Path.GetTempPath(), "msh_multi_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        static string DefaultEnding(GameContext ctx) => ctx.Defs.Endings.First(e => string.IsNullOrWhiteSpace(e.Requires)).Id;

        [Test]
        public void 엔딩을_고르면_특성_기록과_추억_포인트와_회차가_쌓인다()
        {
            var ctx = TestData.NewContext();
            var perks = ctx.Defs.Balance.Perks;
            ctx.State.Child.Traits.Add("daydreamer");
            Assert.IsNotNull(EndingSystem.Choose(ctx, DefaultEnding(ctx)));
            CollectionAssert.Contains(ctx.Meta.InheritableTraits, "daydreamer");
            Assert.AreEqual(perks.PointsPerEnding + perks.NewEndingBonus, ctx.Meta.MemoryPoints, "처음 보는 엔딩은 더 받음");
            Assert.AreEqual(1, ctx.Meta.Runs);

            EndingSystem.Choose(ctx, DefaultEnding(ctx));   // 같은 엔딩을 또 고름
            Assert.AreEqual(perks.PointsPerEnding * 2 + perks.NewEndingBonus, ctx.Meta.MemoryPoints);
            Assert.AreEqual(2, ctx.Meta.Runs);
        }

        [Test]
        public void 혜택은_다회차_기록으로_열린다()
        {
            var defs = TestData.Load();
            var meta = new MetaProgress();
            bool Open(string id) => PerkSystem.Options(defs, meta).First(o => o.Perk.Id == id).Open;
            Assert.IsTrue(Open("warm_start"), "조건이 비면 처음부터");
            Assert.IsFalse(Open("dreaming_child"));
            Assert.IsFalse(Open("eager_learner"));
            Assert.IsFalse(Open("busy_shop"));
            StringAssert.Contains("몽상가", PerkSystem.Options(defs, meta).First(o => o.Perk.Id == "dreaming_child").Hint);

            meta.InheritableTraits.Add("daydreamer");   // 기록된 특성
            meta.Runs = 2;                              // 회차 두 번
            meta.EndingGallery.Add("end_young_appraiser");
            Assert.IsTrue(Open("dreaming_child"));
            Assert.IsTrue(Open("eager_learner"));
            Assert.IsTrue(Open("busy_shop"));
        }

        [Test]
        public void 포인트_안에서_열린_혜택만_켠다()
        {
            var defs = TestData.Load();
            var meta = new MetaProgress { MemoryPoints = 5 };
            Assert.IsFalse(PerkSystem.HasStep(new MetaProgress()), "1회차에는 혜택 단계 없음");
            Assert.IsTrue(PerkSystem.HasStep(meta));
            // 잠긴 꿈꾸는 아이는 빠지고, 넉넉한 이사 자금(2) 다음 단골의 기억(3, 잠김)은 빠짐
            CollectionAssert.AreEqual(new[] { "warm_start" }, PerkSystem.Choose(defs, meta, new[] { "warm_start", "dreaming_child", "regular_memory" }));
            meta.InheritableTraits.Add("regular_darling");
            CollectionAssert.AreEqual(new[] { "warm_start", "regular_memory" }, PerkSystem.Choose(defs, meta, new[] { "warm_start", "regular_memory" }));
            meta.Runs = 2;
            // 2 + 4 = 6 > 5 → 배움의 즐거움은 포인트가 모자라 빠짐
            CollectionAssert.AreEqual(new[] { "warm_start" }, PerkSystem.Choose(defs, meta, new[] { "warm_start", "eager_learner" }));
            Assert.AreEqual(3, PerkSystem.Remaining(defs, meta, new[] { "warm_start" }));
        }

        [Test]
        public void 시작_효과는_한_번_배율은_회차_내내()
        {
            var ctx = TestData.NewContext();
            ctx.Meta.MemoryPoints = 99;
            ctx.Meta.EndingGallery.Add("end_young_appraiser");
            ctx.Meta.Runs = 2;
            int money = ctx.State.Wallet.Money;
            int rep = ctx.State.Shop.ReputationPoints;
            var applied = PerkSystem.Apply(ctx, new[] { "warm_start", "busy_shop", "eager_learner" });
            CollectionAssert.AreEquivalent(new[] { "warm_start", "busy_shop", "eager_learner" }, applied);
            Assert.AreEqual(money + 100, ctx.State.Wallet.Money);
            Assert.AreEqual(rep + 1, ctx.State.Shop.ReputationPoints);
            CollectionAssert.AreEquivalent(applied, ctx.State.Perks);

            Assert.AreEqual(1.05, Modifiers.Multiplier(ctx, Modifiers.ActivityBonus, m => m.Target == "learn"), 1e-9);
            var plain = TestData.NewContext();
            plain.State.Shop.ReputationPoints = ctx.State.Shop.ReputationPoints;
            int baseIncome = EconomySystem.Settle(plain).ShopIncome;
            Assert.AreEqual((int)Math.Floor(baseIncome * 1.1 + 0.5), EconomySystem.Settle(ctx).ShopIncome, "가게 수입 +10%");
        }

        [Test]
        public void 새_게임에서_고른_혜택이_첫_턴_전에_적용된다()
        {
            var store = new SaveStore(folder);
            var defs = TestData.Load();
            var session = new GameSession(defs, store);
            session.NewGame(new NewGameSetup { Perks = new List<string> { "warm_start" } }, 1);
            int firstRun = session.Ctx.State.Wallet.Money;
            CollectionAssert.IsEmpty(session.Ctx.State.Perks, "1회차는 포인트가 없어 적용 안 됨");

            store.SaveMeta(new MetaProgress { MemoryPoints = 5 });
            session.NewGame(new NewGameSetup { Perks = new List<string> { "warm_start" } }, 1);
            Assert.AreEqual(firstRun + 100, session.Ctx.State.Wallet.Money, "같은 시드에서 시작 자금 +100");
            CollectionAssert.Contains(session.Ctx.State.Perks, "warm_start");
        }

        [Test]
        public void 혜택표가_잘못되면_검사기가_알린다()
        {
            var defs = TestData.LoadWith("perks", json => json
                .Replace("\"unlock\": \"runs>=2\"", "\"unlock\": \"stat:intellect>=10\"")
                .Replace("\"type\": \"shop_income\", \"target\": null", "\"type\": \"shop_income\", \"target\": \"learn\""));
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] perks/eager_learner: 열림 조건에는 meta:·runs>=만 쓸 수 있음('stat')");
            CollectionAssert.Contains(errors, "[오류] perks/busy_shop: shop_income 보정에는 대상(target)을 두지 않음");
        }
    }
}
