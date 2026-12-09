using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 반복감 줄이기·손님 만남·몰아 하기 방지(2026-12-09 기본안, 04 224~235)
    public class RepetitionGuestTests
    {
        // 무작위 폭 0, 손님 방문·단골 방문 없음
        static GameContext NewCtx(GameDefinitions defs = null)
        {
            defs = defs ?? TestData.Load();
            defs.Balance.Growth.RandomRange = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            return new GameContext(defs, TurnController.NewGameState(defs, 3), new MetaProgress());
        }

        static int Stat(GameContext ctx, string id) => ctx.State.Child.Stats.TryGetValue(id, out int v) ? v : 0;

        // ── 224·225: 한 턴 안 같은 활동 체감 ──

        [Test]
        public void 같은_활동은_두번째_0_7배_세번째부터_0_5배이고_부_능력치와_숙련_횟수는_그대로()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["appraisal"] = 0;
            var deltas = new List<int>();
            var repeats = new List<int>();
            ctx.Bus.Subscribe<ActivityResolved>(r => { repeats.Add(r.RepeatIndex); deltas.Add(r.Changes.First(c => c.Stat == "intellect").Delta); });
            for (int i = 0; i < 4; i++)
                ActivityResolver.Execute(ctx, new Placement { Band = "morning", ActivityId = "study" });

            CollectionAssert.AreEqual(new[] { 10, 7, 5, 5 }, deltas);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, repeats);
            Assert.AreEqual(4, ctx.State.Child.ActivityRuns["study"], "숙련 누적 횟수는 줄지 않음");
            Assert.That(Stat(ctx, "appraisal"), Is.GreaterThanOrEqualTo(4 * 2), "부 능력치는 줄지 않음(2~4씩)");
        }

        [Test]
        public void 같은_활동_횟수는_턴마다_새로_센다()
        {
            var defs = TestData.Load();
            defs.Balance.Guest.IdleVisitChance = 0;
            var game = new TurnController(new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress()), new FirstAvailableDecider());
            Assert.IsNull(ScheduleSystem.Place(game.Context, game.Plan, "morning", "study"));
            Assert.IsNull(ScheduleSystem.Place(game.Context, game.Plan, "afternoon", "study"));
            Assert.IsNull(game.RunTurn());
            Assert.AreEqual(2, game.Context.State.World.RunsThisTurn["study"]);

            ScheduleSystem.Place(game.Context, game.Plan, "morning", "study");
            Assert.IsNull(game.RunTurn());
            Assert.AreEqual(1, game.Context.State.World.RunsThisTurn["study"], "다음 턴에는 다시 첫 번째");
        }

        [Test]
        public void 일정_미리보기도_줄어든_값으로_어림한다()
        {
            var ctx = NewCtx();
            var study = ctx.Defs.FindActivity("study");
            Assert.AreEqual(10, ScheduleSystem.Estimate(ctx, study, 0).Stats["intellect"]);
            Assert.AreEqual(7, ScheduleSystem.Estimate(ctx, study, 1).Stats["intellect"]);
            Assert.AreEqual(5, ScheduleSystem.Estimate(ctx, study, 5).Stats["intellect"], "목록보다 많으면 마지막 값");
        }

        // ── 226·227: 여러 조건 등급 ──

        [Test]
        public void 등급_조건은_앞에서부터_채운_만큼_오르고_3단계는_2단계도_채워야_한다()
        {
            var ctx = NewCtx();
            var ending = ctx.Defs.Endings.Single(e => e.Id == "end_default");
            ending.Grade = new EndingGradeDef { Conditions = new List<string> { "stat:social>=100", "stat:intellect>=100" } };
            ctx.State.Child.Stats["social"] = 0;
            ctx.State.Child.Stats["intellect"] = 500;
            Assert.AreEqual(1, EndingSystem.Grade(ctx, ending), "3단계 조건만 채우면 1단계");
            ctx.State.Child.Stats["social"] = 100;
            Assert.AreEqual(3, EndingSystem.Grade(ctx, ending));
            ctx.State.Child.Stats["intellect"] = 0;
            Assert.AreEqual(2, EndingSystem.Grade(ctx, ending));
        }

        [Test]
        public void 정식_능력치_엔딩은_활동_하나의_두_능력치만으로는_3단계가_안_된다()
        {
            var defs = TestData.LoadFull();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            ctx.State.Child.Bond = 100;
            foreach (var ending in defs.Endings.Where(e => e.Group == "stat"))
            {
                Assert.IsNotNull(ending.Grade?.Conditions, ending.Id);
                foreach (var activity in defs.Activities.Where(a => a.Primary != null && a.Secondary != null))
                {
                    foreach (var key in ctx.State.Child.Stats.Keys.ToList()) ctx.State.Child.Stats[key] = 0;
                    ctx.State.Child.Stats[activity.Primary.Stat] = 500;
                    ctx.State.Child.Stats[activity.Secondary.Stat] = 500;
                    Assert.Less(EndingSystem.Grade(ctx, ending), 3, $"{ending.Id}: {activity.Id}만 몰아 해도 3단계");
                }
            }
        }

        [Test]
        public void 등급_조건이_잘못되면_검사기가_알린다()
        {
            var defs = TestData.Load();
            var ending = defs.Endings.Single(e => e.Id == "end_default");
            ending.Grade = new EndingGradeDef { By = "stat:social", Steps = new List<int> { 1, 2 }, Conditions = new List<string> { "stat:dance>=1" } };
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] endings/end_default: grade에 conditions와 by·steps를 같이 씀");
            CollectionAssert.Contains(errors, "[오류] endings/end_default: grade.conditions는 2개여야 함(2단계·3단계)");
            Assert.IsTrue(errors.Any(e => e.StartsWith("[오류] endings/end_default") && e.Contains("dance")), "조건 문법도 검사");
        }

        // ── 229·230: 인사 방문, 외출에서 처음 만나기 ──

        [Test]
        public void 인사_방문은_처음_몇_년만_못_만난_손님을_1단계로_만들고_소개_에피소드를_예약한다()
        {
            var ctx = NewCtx();
            ctx.Defs.Balance.Guest.GreetYears = 1;
            ctx.State.GuestRelations["halmeoni"] = 5;   // 이미 만난 손님은 오지 않음
            var visits = new List<GuestVisited>();
            ctx.Bus.Subscribe<GuestVisited>(visits.Add);

            var visit = GuestSystem.GreetVisit(ctx);
            Assert.IsNotNull(visit);
            Assert.AreEqual(GuestVisited.Greeting, visit.Meeting);
            Assert.AreNotEqual("halmeoni", visit.GuestId);
            Assert.AreEqual(1, Progress.IntimacyLevel(ctx, visit.GuestId));
            Assert.IsTrue(ctx.State.World.EventQueue.Any(e => e.EventId == $"ev_{visit.GuestId}_1"), "1단계 에피소드가 소개 이벤트");

            ctx.State.Calendar.Turn = ctx.Defs.Balance.Prototype.Seasons.Count + 1;
            Assert.IsNull(GuestSystem.GreetVisit(ctx), "greetYears가 지나면 오지 않음");
        }

        [Test]
        public void 외출_장소에서_meetAt_손님을_처음_만나고_그_시간대_가중치가_0이면_못_만난다()
        {
            var ctx = NewCtx();
            ctx.Defs.Balance.Guest.OutingMeetChance = 100;
            ctx.Defs.FindGuest("friend").MeetAt = "park";
            ctx.Defs.Balance.Schedule.Bands["dusk"].GuestKindWeight["beastfolk"] = 0;

            Assert.IsNull(GuestSystem.MeetOnOuting(ctx, "park", "dusk"), "저녁에 수인 가중치 0");
            Assert.IsNull(GuestSystem.MeetOnOuting(ctx, "market", "afternoon"), "다른 장소");
            var visit = GuestSystem.MeetOnOuting(ctx, "park", "afternoon");
            Assert.AreEqual("friend", visit?.GuestId);
            Assert.AreEqual(GuestVisited.Outing, visit.Meeting);
            Assert.AreEqual(1, Progress.IntimacyLevel(ctx, "friend"));
            Assert.IsNull(GuestSystem.MeetOnOuting(ctx, "park", "afternoon"), "이미 만난 손님은 다시 처음 만나지 않음");
        }

        [Test]
        public void 정식_묶음은_인사_방문과_외출_만남이_켜져_있다()
        {
            var defs = TestData.LoadFull();
            Assert.That(defs.Balance.Guest.GreetYears, Is.GreaterThan(0));
            Assert.That(defs.Balance.Guest.OutingMeetChance, Is.GreaterThan(0));
            Assert.AreEqual("market", defs.FindGuest("halmeoni").MeetAt);
            Assert.AreEqual("park", defs.FindGuest("friend").MeetAt);
            Assert.AreEqual("forest", defs.FindGuest("sori").MeetAt);
        }

        // ── 231~233: 정산 3줄 ──

        static TurnSnapshot Snap(GameContext ctx) => HighlightPicker.Snapshot(ctx, new string[0]);
        static List<string> Summarize(GameContext ctx, TurnSnapshot before)
        {
            HighlightPicker.Summarize(ctx, before, new string[0], new string[0]);
            ctx.State.Calendar.Turn++;
            return ctx.State.Diary.Last().Lines;
        }

        [Test]
        public void 처음_오른_숙련과_처음_넘은_100_단위가_능력치_줄보다_먼저_나온다()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["intellect"] = 95;
            var before = Snap(ctx);
            ctx.State.Child.Mastery["study"] = 2;
            ctx.State.Child.Stats["intellect"] = 105;
            ctx.State.Child.Stats["social"] = 3;
            var lines = Summarize(ctx, before);
            StringAssert.Contains("공부", lines[0]);
            StringAssert.Contains("100", lines[1]);
            StringAssert.Contains("사교", lines[2], "100 단위를 넘은 지성은 능력치 줄에서 다시 쓰지 않음");

            // 같은 100 단위는 한 번만
            before = Snap(ctx);
            ctx.State.Child.Stats["intellect"] = 98;
            before = Snap(ctx);
            ctx.State.Child.Stats["intellect"] = 110;
            CollectionAssert.IsEmpty(Summarize(ctx, before).Where(l => l.Contains("100")));
        }

        [Test]
        public void 능력치_줄은_직전_턴과_다른_문장이다()
        {
            var ctx = NewCtx();
            string previous = null;
            for (int i = 0; i < 6; i++)
            {
                var before = Snap(ctx);
                ctx.State.Child.Stats["social"] += 7;
                string line = Summarize(ctx, before).Single(l => l.Contains("사교"));
                Assert.AreNotEqual(previous, line, $"{i}번째 턴");
                StringAssert.DoesNotContain("{", line);
                previous = line;
            }
        }

        [Test]
        public void 돈_줄은_평소와_다를_때만_나온다()
        {
            var ctx = NewCtx();
            bool MoneyLine(int delta)
            {
                var before = Snap(ctx);
                ctx.State.Wallet.Money += delta;
                return Summarize(ctx, before).Any(l => l.Contains("→"));
            }
            Assert.IsFalse(MoneyLine(8), "첫 턴은 비교할 보고가 없음");
            Assert.IsFalse(MoneyLine(8), "평소와 같음");
            Assert.IsTrue(MoneyLine(8 + ctx.Defs.Balance.Highlight.MoneyUnusual), "평소보다 많이 들어옴");
            Assert.IsTrue(MoneyLine(-1), "돈이 줄면 씀");
        }

        // ── 235: 한마디 ──

        [Test]
        public void once_한마디는_다시_쓸_때가_되어도_회차에_한_번만_나온다()
        {
            var ctx = NewCtx();
            var bubbles = ctx.Defs.Bubbles;
            bubbles.Clear();
            bubbles.Add(new BubbleDef { Id = "b_once", Screen = "main", Condition = "", Priority = 0, Text = "하나", Once = true });
            bubbles.Add(new BubbleDef { Id = "b_again", Screen = "main", Condition = "", Priority = 1, Text = "둘" });
            ctx.Defs.Balance.Bubble.QuietStages.Clear();

            Assert.AreEqual("b_once", BubbleSystem.Pick(ctx, "main").BubbleId);
            ctx.State.Calendar.Turn += ctx.Defs.Balance.Bubble.Cooldown + 1;
            Assert.AreEqual("b_again", BubbleSystem.Pick(ctx, "main").BubbleId);
            ctx.State.Calendar.Turn += ctx.Defs.Balance.Bubble.Cooldown + 1;
            Assert.AreEqual("b_again", BubbleSystem.Pick(ctx, "main").BubbleId, "once는 다시 나오지 않음");
        }

        [Test]
        public void 반복_줄이기_수치가_잘못되면_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Balance.Growth.RepeatInTurn = new List<double> { 0.9, 1.5 };
            defs.Balance.Guest.OutingMeetChance = 120;
            defs.FindGuest("friend").MeetAt = "moon";
            defs.Balance.Highlight.StatLines["teen.dance"] = new List<string> { "x" };
            defs.Bubbles.Add(new BubbleDef { Id = "b_mem", Screen = "main", Condition = "mem:ev_halmeoni_1", Text = "기억" });
            var report = DataValidator.Validate(defs);
            CollectionAssert.Contains(report.Errors, "[오류] balance/growth: repeatInTurn이 비었거나 첫 값이 1이 아니거나 0~1 밖");
            CollectionAssert.Contains(report.Errors, "[오류] balance/guest: greetYears·outingMeetChance가 0 미만이거나 확률이 100 초과");
            CollectionAssert.Contains(report.Errors, "[오류] guests/friend: 없는 장소 'moon'(meetAt)");
            CollectionAssert.Contains(report.Errors, "[오류] balance/highlight: statLines의 열쇠 'teen.dance'가 <나이대>·<능력치 id>.<나이대>가 아님");
            CollectionAssert.Contains(report.Warnings, "[경고] bubbles/b_mem: 기억 조건(mem:)을 쓰는 한마디인데 once가 아님");
        }
    }
}
