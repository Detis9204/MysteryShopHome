using System;
using System.IO;
using MysteryShop.Common;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M8 화면이 쓰는 규칙·진행(docs/08-ui.md 4-1·4-3·4-7, 규칙 12). 화면 그림 자체는 플레이로 확인한다.
    public class M8ScreenTests
    {
        static TurnController NewGame()
        {
            var defs = TestData.Load();
            foreach (var guest in defs.Guests) guest.Weight = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            return new TurnController(new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress()));
        }

        [Test]
        public void 스케줄_예상은_돈과_피로를_계산하고_표정을_고른다()
        {
            var game = NewGame();
            var ctx = game.Context;
            ctx.State.Child.Mood = 0;
            var empty = ScheduleSystem.Preview(ctx, game.Plan);
            Assert.AreEqual(ctx.State.Wallet.Money, empty.Money);
            Assert.AreEqual(0, empty.Fatigue, "남긴 AP의 회복은 0 아래로 내려가지 않음");
            Assert.AreEqual("normal", empty.Face);

            ScheduleSystem.Place(ctx, game.Plan, "morning", "study");   // 2AP, 학비 20, 피로 +10
            ScheduleSystem.Place(ctx, game.Plan, "afternoon", "serve"); // 1AP, 수당 8
            var some = ScheduleSystem.Preview(ctx, game.Plan);
            var study = ctx.Defs.FindActivity("study");
            var serve = ctx.Defs.FindActivity("serve");
            Assert.AreEqual(ctx.State.Wallet.Money - study.Cost + serve.Wage, some.Money);
            int unused = game.Plan.TotalLimit - 3;
            Assert.AreEqual(Math.Max(0, study.Fatigue + serve.Fatigue + unused * ctx.Defs.Balance.Schedule.UnusedApFatigue), some.Fatigue);

            ctx.State.Child.Fatigue = 75;
            Assert.AreEqual("tired", ScheduleSystem.Preview(ctx, game.Plan).Face);
        }

        [Test]
        public void 한_분류에_몰리면_표정이_편중으로_바뀐다()
        {
            var game = NewGame();
            var ctx = game.Context;
            ctx.State.Wallet.Money = 999;
            ScheduleSystem.Place(ctx, game.Plan, "morning", "study");
            ScheduleSystem.Place(ctx, game.Plan, "afternoon", "study");   // 배움 4AP / 6AP ≥ 0.67
            Assert.AreEqual(ctx.Defs.Balance.Presentation.Faces["bias"], ScheduleSystem.Preview(ctx, game.Plan).Face);
        }

        [Test]
        public void 지난_계절과_같게는_넣을_수_없는_칸을_비워_둔다()
        {
            var game = NewGame();
            var ctx = game.Context;
            ScheduleSystem.Place(ctx, game.Plan, "morning", "study");
            ScheduleSystem.Place(ctx, game.Plan, "afternoon", "display");
            ScheduleSystem.Place(ctx, game.Plan, "dusk", "rest");
            Assert.IsNull(game.RunTurn());
            CollectionAssert.AreEqual(new[] { "morning:study", "afternoon:display", "dusk:rest" }, ctx.State.World.LastSchedule);

            ctx.State.Wallet.Money = 0;   // 학비가 모자라 공부는 못 넣음
            Assert.AreEqual(2, ScheduleSystem.CopyLast(ctx, game.Plan));
            CollectionAssert.AreEqual(new[] { "display", "rest" }, game.Plan.Placements.ConvertAll(p => p.ActivityId));
        }

        [Test]
        public void 숫자_자세히_설정은_회차와_따로_남는다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_m8_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new GameSession(TestData.Load(), new SaveStore(folder));
                Assert.IsFalse(session.ShowNumbers);
                session.SetShowNumbers(true);
                session.SetAutoSkipSeen(true);
                var again = new GameSession(TestData.Load(), new SaveStore(folder));
                Assert.IsTrue(again.ShowNumbers);
                Assert.IsTrue(again.AutoSkipSeen);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 계절_정산_화면은_3줄과_마무리_그림_이름을_받는다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_m8_" + Guid.NewGuid().ToString("N"));
            try
            {
                var session = new GameSession(TestData.Load(), new SaveStore(folder));
                session.NewGame("mom", "하루", 3);
                session.Place("morning", "study");
                session.StartTurn();
                session.WaitTurn(p => 0);
                session.Update();
                Assert.AreEqual(Page.Report, session.Page);
                Assert.IsNotEmpty(session.SeasonLines);
                Assert.AreEqual("wrap_spring_child", session.SeasonWrapImage);
                Assert.AreEqual(1, session.LastReport.Turn);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 방향_조사는_ㄹ_받침에_로를_붙인다()
        {
            Assert.AreEqual("봄으로", Hangul.Toward("봄"));
            Assert.AreEqual("여름으로", Hangul.Toward("여름"));
            Assert.AreEqual("가을로", Hangul.Toward("가을"));
            Assert.AreEqual("겨울로", Hangul.Toward("겨울"));
            Assert.AreEqual("바다로", Hangul.Toward("바다"));
        }

        [Test]
        public void 스케줄_표정_표가_빠지면_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Balance.Presentation.Faces.Remove("bias");
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] balance/presentation: 표정 'bias'가 faces에 없음");
        }
    }
}
