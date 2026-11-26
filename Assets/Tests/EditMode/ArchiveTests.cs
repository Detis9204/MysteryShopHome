using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 12 육아 일기(2026-11-24): 엔딩을 고를 때 그 회차의 앨범·일기장·요약을 다회차 기록에 한 권으로 남긴다
    public class ArchiveTests
    {
        static string DefaultEnding(GameContext ctx) => ctx.Defs.Endings.First(e => string.IsNullOrWhiteSpace(e.Requires)).Id;

        static GameContext PlayedCtx()
        {
            var ctx = TestData.NewContext();
            var state = ctx.State;
            state.Profile.ChildName = "봄이";
            state.Profile.Parent = "dad";
            state.Profile.ParentName = "윤정";
            foreach (var key in state.Child.Stats.Keys.ToList()) state.Child.Stats[key] = 0;
            state.Child.Stats["social"] = 40;
            state.Child.Stats["appraisal"] = 30;
            state.Child.Stats["stamina"] = 20;
            state.Counters["serve"] = 7;
            state.Counters["study"] = 3;
            ctx.Defs.Balance.Prototype.IntimacyMaxLevel = 5;   // 프로토타입은 2단계까지라 후일담 단계를 보려고 늘림
            state.GuestRelations["halmeoni"] = 9999;
            state.Album.Add(new AlbumPhoto { Turn = 2, Age = 9, Season = "summer", AgeStage = "child", Outfit = "child_casual_summer" });
            state.Diary.Add(new DiaryEntry { Turn = 1, Season = "spring", Age = 9, Lines = new List<string> { "첫 줄" } });
            return ctx;
        }

        [Test]
        public void 엔딩을_고르면_그_회차가_한_권으로_남는다()
        {
            var ctx = PlayedCtx();
            EndingSystem.Choose(ctx, DefaultEnding(ctx));
            var record = ctx.Meta.RunRecords.Single();
            Assert.AreEqual(1, record.Run);
            Assert.AreEqual(DefaultEnding(ctx), record.EndingId);
            Assert.AreEqual("봄이", record.ChildName);
            Assert.AreEqual("dad", record.Parent);
            Assert.AreEqual("윤정", record.ParentName);
            CollectionAssert.AreEqual(new[] { "social", "appraisal", "stamina" }, record.TopStats.Keys.ToArray(), "높은 순 3개");
            CollectionAssert.Contains(record.CloseGuests, "halmeoni");
            Assert.AreEqual("serve", record.TopActivity);
            Assert.AreEqual(1, record.Album.Count);
            Assert.AreEqual("첫 줄", record.Diary.Single().Lines.Single());
        }

        [Test]
        public void 회차_기록은_복사본이라_이어지는_회차가_바꿔도_그대로다()
        {
            var ctx = PlayedCtx();
            EndingSystem.Choose(ctx, DefaultEnding(ctx));
            ctx.State.Diary[0].Lines[0] = "바뀐 줄";
            ctx.State.Album.Clear();
            var record = ctx.Meta.RunRecords.Single();
            Assert.AreEqual("첫 줄", record.Diary[0].Lines[0]);
            Assert.AreEqual(1, record.Album.Count);
        }

        [Test]
        public void 세이브로_되돌려_다른_엔딩을_고르면_따로_한_권()
        {
            var ctx = PlayedCtx();
            EndingSystem.Choose(ctx, DefaultEnding(ctx));
            EndingSystem.Choose(ctx, DefaultEnding(ctx));
            Assert.AreEqual(2, ctx.Meta.RunRecords.Count);
            CollectionAssert.AreEqual(new[] { 1, 2 }, ctx.Meta.RunRecords.Select(r => r.Run).ToArray());
        }

        [Test]
        public void 기록_개수는_수치표를_따른다()
        {
            var ctx = PlayedCtx();
            ctx.Defs.Balance.Archive.TopStats = 1;
            EndingSystem.Choose(ctx, DefaultEnding(ctx));
            CollectionAssert.AreEqual(new[] { "social" }, ctx.Meta.RunRecords.Single().TopStats.Keys.ToArray());
        }
    }
}
