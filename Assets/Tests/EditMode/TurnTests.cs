using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M2 완료 기준: 시간대·AP 스케줄, 활동·경제·피로, 같은 시드 같은 결과
    public class TurnTests
    {
        // 경제·피로만 보려고 손님 방문과 이벤트를 끈 게임(의뢰·이벤트 보상이 돈·피로를 바꾸지 않게)
        static TurnController NewGame(uint seed = 1)
        {
            var defs = TestData.Load();
            foreach (var guest in defs.Guests) guest.Weight = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            defs.Events.Clear();
            return new TurnController(new GameContext(defs, TurnController.NewGameState(defs, seed), new MetaProgress()));
        }

        static void PlaceAll(TurnController game, params string[] placements)
        {
            foreach (var p in placements)
            {
                var pair = p.Split(':');
                Assert.IsNull(ScheduleSystem.Place(game.Context, game.Plan, pair[0], pair[1]), $"{p} 배치가 거절됨");
            }
        }

        static int TurnBalance(params string[] placements)
        {
            var game = NewGame();
            int before = game.Context.State.Wallet.Money;
            PlaceAll(game, placements);
            Assert.IsNull(game.RunTurn());
            return game.Context.State.Wallet.Money - before;
        }

        // 규칙 5 검산표(유년기 6AP, 평판 0)
        [Test]
        public void 검산_배움2_가게일2AP는_마이너스14()
        {
            Assert.AreEqual(-14, TurnBalance("morning:study", "afternoon:study", "dusk:display", "dusk:serve"));
        }

        [Test]
        public void 검산_배움1_가게일4AP는_플러스22()
        {
            Assert.AreEqual(22, TurnBalance("morning:study", "afternoon:display", "afternoon:serve", "dusk:display", "dusk:serve"));
        }

        [Test]
        public void 검산_배움2_쉼2AP는_마이너스30()
        {
            Assert.AreEqual(-30, TurnBalance("morning:study", "afternoon:study", "dusk:rest", "dusk:rest"));
        }

        [Test]
        public void 검산_배움2_비워둠2AP는_마이너스30이고_피로_마이너스10()
        {
            var game = NewGame();
            int recovered = 0;
            game.Context.Bus.Subscribe<UnusedApRecovered>(r => recovered = r.FatigueDelta);
            int before = game.Context.State.Wallet.Money;
            PlaceAll(game, "morning:study", "afternoon:study");
            Assert.IsNull(game.RunTurn());

            Assert.AreEqual(-30, game.Context.State.Wallet.Money - before);
            Assert.AreEqual(-10, recovered);
        }

        [Test]
        public void 시간대_한도를_넘는_배치는_거절()
        {
            var game = NewGame();
            PlaceAll(game, "dusk:display", "dusk:serve");
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "dusk", "rest"));
        }

        // 다 채운 시간대의 알림은 ‘AP가 모자라요’ 대신 부드러운 말(04 246)
        [Test]
        public void 다_채운_시간대에_넣으면_빈칸이_없다고_알린다()
        {
            var game = NewGame();
            PlaceAll(game, "dusk:display", "dusk:serve");
            string why = ScheduleSystem.Place(game.Context, game.Plan, "dusk", "rest");
            StringAssert.EndsWith("에는 이제 빈칸이 없어요", why);
        }

        [Test]
        public void 허용되지_않은_시간대_배치는_거절()
        {
            var game = NewGame();
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "dusk", "study"));
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "morning", "display"));
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "night", "rest"));
        }

        [Test]
        public void 수업료를_낼_수_없는_배움은_고를_수_없다()
        {
            var game = NewGame();
            game.Context.State.Wallet.Money = 30;
            PlaceAll(game, "morning:study");
            Assert.AreEqual("수업료가 모자라요", ScheduleSystem.Place(game.Context, game.Plan, "afternoon", "study"));
        }

        [Test]
        public void 주_능력치는_공식_부_능력치는_범위_안에서_오른다()
        {
            var game = NewGame();
            PlaceAll(game, "morning:study");
            ActivityResolved result = null;
            game.Context.Bus.Subscribe<ActivityResolved>(r => result = r);
            game.RunTurn();

            int intellect = result.Changes.First(c => c.Stat == "intellect").Delta;
            int appraisal = result.Changes.First(c => c.Stat == "appraisal").Delta;
            Assert.That(intellect, Is.InRange(9, 11));   // 10 × (1 ± 10%)
            Assert.That(appraisal, Is.InRange(2, 4));    // 활동표 2~4
            Assert.AreEqual(0, game.Context.State.Child.Stats["stamina"]); // 0 아래로 내려가지 않음
        }

        [Test]
        public void 누적_4회에_숙련_2단계()
        {
            var game = NewGame();
            game.Context.State.Wallet.Money = 1000;
            PlaceAll(game, "morning:study", "afternoon:study");
            game.RunTurn();
            Assert.AreEqual(1, game.Context.State.Child.Mastery["study"]);
            PlaceAll(game, "morning:study", "afternoon:study");
            game.RunTurn();
            Assert.AreEqual(2, game.Context.State.Child.Mastery["study"]);
            Assert.AreEqual(4, game.Context.State.Child.ActivityRuns["study"]);
        }

        [Test]
        public void 피로_100이면_다음_턴_아침이_쉬기로_고정()
        {
            var game = NewGame();
            game.Context.State.Child.Fatigue = 90;
            // AP를 남기면 정산 전에 피로가 회복되므로 모두 채운다.
            PlaceAll(game, "morning:exercise", "afternoon:study", "dusk:display", "dusk:serve");
            game.RunTurn();

            Assert.AreEqual(3, game.Context.State.Child.Bond); // 간병 +3
            Assert.AreEqual("morning", game.Plan.LockedBand);
            Assert.AreEqual(2, game.Plan.Placements.Count(p => p.Locked && p.ActivityId == "rest"));
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "morning", "rest"));
            Assert.AreEqual(0, game.Plan.PenaltyToAssign); // 아침 고정이 AP 감소를 대신함
        }

        [Test]
        public void AP_감소를_고르지_않으면_진행할_수_없다()
        {
            var game = NewGame();
            game.Context.State.World.PendingApPenalty = 2;
            var plan = ScheduleSystem.BeginPlan(game.Context);
            Assert.IsNotNull(ScheduleSystem.Confirm(plan));

            Assert.IsNull(ScheduleSystem.AssignPenalty(game.Context, plan, "dusk"));
            Assert.IsNull(ScheduleSystem.AssignPenalty(game.Context, plan, "dusk"));
            Assert.IsNotNull(ScheduleSystem.AssignPenalty(game.Context, plan, "afternoon")); // 이미 다 뺐음
            Assert.IsNull(ScheduleSystem.Confirm(plan));
            Assert.AreEqual(0, plan.Limit("dusk"));
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, plan, "dusk", "rest"));
        }

        [Test]
        public void 피로_80으로_끝난_턴_뒤에는_AP가_2_줄어든다()
        {
            var game = NewGame();
            game.Context.State.Child.Fatigue = 50;
            PlaceAll(game, "morning:exercise", "afternoon:exercise", "dusk:display", "dusk:serve");
            game.RunTurn(); // 50 + 15 + 15 + 10 + 10 = 100 → 앓아누움이므로 AP 감소는 없음
            Assert.AreEqual(0, game.Plan.PenaltyToAssign);

            game = NewGame();
            game.Context.State.Child.Fatigue = 45;
            PlaceAll(game, "morning:exercise", "afternoon:exercise", "dusk:display");
            game.RunTurn(); // 45 + 15 + 15 + 10 − 5(남긴 AP 1) = 80
            Assert.AreEqual(2, game.Plan.PenaltyToAssign);
            Assert.AreEqual(70, game.Context.State.Child.Fatigue); // 턴이 넘어가며 −10
        }

        [Test]
        public void 기분은_턴이_넘어갈_때_0쪽으로_1씩_돌아온다()
        {
            var game = NewGame();
            game.Context.State.Child.Mood = 2;
            game.RunTurn();
            Assert.AreEqual(1, game.Context.State.Child.Mood);
            game.Context.State.Child.Mood = -1;
            game.RunTurn();
            Assert.AreEqual(0, game.Context.State.Child.Mood);
        }

        [Test]
        public void 텍스트_실행으로_4턴을_끝까지_진행한다()
        {
            string log = DebugTextRunner.Run(TestData.Load(), 42);
            StringAssert.Contains("== 4턴", log);
            StringAssert.Contains("== 끝 ==", log);
            StringAssert.DoesNotContain("[배치 거절]", log);
            StringAssert.DoesNotContain("[진행 불가]", log);
        }

        [Test]
        public void 같은_시드면_같은_결과()
        {
            var defs = TestData.Load();
            Assert.AreEqual(DebugTextRunner.Run(defs, 7), DebugTextRunner.Run(defs, 7));
            Assert.AreNotEqual(DebugTextRunner.Run(defs, 7), DebugTextRunner.Run(defs, 8));
        }
    }
}
