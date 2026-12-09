using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 규칙 6·8·8-1: 연령 단계 전환, 연령 전환 이벤트, 장소 해금, 특성 부여, 단계별 기억
    public class ProgressionTests
    {
        // 손님 방문을 끄고 연령 단계를 짧게 줄인 게임(유년기 1턴 → 사춘기 1턴 → 청년기 2턴)
        static TurnController ShortStages(List<string> played = null)
        {
            var defs = TestData.Load();
            foreach (var guest in defs.Guests) guest.Weight = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            defs.Balance.Stages = new List<StageBalance>
            {
                new StageBalance { Id = "child", Turns = 1 },
                new StageBalance { Id = "teen", Turns = 1 },
                new StageBalance { Id = "young", Turns = 2 },
            };
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            if (played != null) ctx.Bus.Subscribe<EventPlayed>(e => played.Add(e.EventId));
            return new TurnController(ctx);
        }

        static TurnController NewGame(GameDefinitions defs) =>
            new TurnController(new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress()));

        [Test]
        public void 턴_번호로_연령_단계를_정한다()
        {
            var defs = TestData.Load();   // 유년기 16 / 사춘기 12 / 청년기 8
            Assert.AreEqual("child", ProgressionSystem.StageForTurn(defs, 1));
            Assert.AreEqual("child", ProgressionSystem.StageForTurn(defs, 16));
            Assert.AreEqual("teen", ProgressionSystem.StageForTurn(defs, 17));
            Assert.AreEqual("teen", ProgressionSystem.StageForTurn(defs, 28));
            Assert.AreEqual("young", ProgressionSystem.StageForTurn(defs, 29));
            Assert.AreEqual("young", ProgressionSystem.StageForTurn(defs, 36));
            Assert.AreEqual("young", ProgressionSystem.StageForTurn(defs, 37));   // 목록을 넘으면 마지막 단계
        }

        [Test]
        public void 단계가_바뀌면_다음_턴부터_AP_한도가_바뀌고_전환_이벤트가_바로_나온다()
        {
            var played = new List<string>();
            var changes = new List<AgeStageChanged>();
            var game = ShortStages(played);
            game.Context.Bus.Subscribe<AgeStageChanged>(changes.Add);

            Assert.AreEqual("child", game.Context.State.Calendar.AgeStage);
            Assert.AreEqual(6, game.Plan.TotalLimit);

            Assert.IsNull(game.RunTurn());
            Assert.AreEqual("teen", game.Context.State.Calendar.AgeStage);
            Assert.AreEqual(8, game.Plan.TotalLimit);
            CollectionAssert.Contains(played, "ev_age_teen");
            Assert.AreEqual(2, game.Context.State.World.EventLastTurn["ev_age_teen"]);   // 넘어간 다음 턴(사춘기 첫 턴)에 기록

            Assert.IsNull(game.RunTurn());
            Assert.AreEqual("young", game.Context.State.Calendar.AgeStage);
            Assert.AreEqual(9, game.Plan.TotalLimit);
            CollectionAssert.Contains(played, "ev_age_young");

            Assert.IsNull(game.RunTurn());   // 청년기 안에서는 바뀌지 않는다
            Assert.AreEqual(2, changes.Count);
            Assert.AreEqual("child", changes[0].From);
            Assert.AreEqual("teen", changes[0].To);
            Assert.AreEqual(1, played.Count(id => id == "ev_age_teen"));
        }

        [Test]
        public void 본편_길이_36턴을_끝까지_진행한다()
        {
            var defs = TestData.Load();
            defs.Balance.Prototype.Turns = 36;
            var played = new List<string>();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 5), new MetaProgress());
            ctx.Bus.Subscribe<EventPlayed>(e => played.Add(e.EventId));
            var game = new TurnController(ctx);
            var ages = new Dictionary<int, (int age, string stage, int ap)>();
            while (game.Phase == TurnPhase.Planning)
            {
                var cal = ctx.State.Calendar;
                ages[cal.Turn] = (cal.Age, cal.AgeStage, game.Plan.TotalLimit);   // 피로 감소를 고르기 전이라 단계 기본 한도
                foreach (var band in new[] { "dusk", "afternoon", "morning" })
                    while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign
                           && ScheduleSystem.AssignPenalty(ctx, game.Plan, band) == null) { }
                ScheduleSystem.Place(ctx, game.Plan, "afternoon", "serve");
                ScheduleSystem.Place(ctx, game.Plan, "dusk", "rest");
                Assert.IsNull(game.RunTurn());
            }
            Assert.AreEqual(TurnPhase.Ending, game.Phase);
            Assert.AreEqual((9, "child", 6), ages[1]);
            Assert.AreEqual((12, "child", 6), ages[16]);
            Assert.AreEqual((13, "teen", 8), ages[17]);
            Assert.AreEqual((16, "young", 9), ages[29]);
            Assert.AreEqual((17, "young", 9), ages[36]);
            Assert.AreEqual(1, played.Count(id => id == "ev_age_teen"));
            Assert.AreEqual(1, played.Count(id => id == "ev_age_young"));
            Assert.IsNull(game.ChooseEnding(game.Endings().First(o => o.Open).Id));
        }

        [Test]
        public void 연령_전환_이벤트는_정산_후_이벤트로는_나오지_않는다()
        {
            var played = new List<string>();
            var defs = TestData.Load();
            foreach (var guest in defs.Guests) guest.Weight = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            ctx.Bus.Subscribe<EventPlayed>(e => played.Add(e.EventId));
            var game = new TurnController(ctx);
            ctx.State.Calendar.AgeStage = "teen";   // 조건(age:teen)은 맞지만 단계가 바뀐 것은 아님

            Assert.IsNull(game.RunTurn());
            CollectionAssert.DoesNotContain(played, "ev_age_teen");
        }

        [Test]
        public void 연령_상한은_새_단계_기준으로_바뀐다()
        {
            var game = ShortStages();
            var stat = game.Context.Defs.Stats.First(s => s.Cap != null && s.Cap.ContainsKey("child") && s.Cap.ContainsKey("teen"));
            game.Context.State.Child.Stats[stat.Id] = stat.Cap["child"];
            new ModifyStat(stat.Id, 5).Apply(game.Context);
            Assert.AreEqual(stat.Cap["child"], game.Context.State.Child.Stats[stat.Id]);   // 유년기 상한에서 멈춤

            Assert.IsNull(game.RunTurn());
            new ModifyStat(stat.Id, 5).Apply(game.Context);
            Assert.AreEqual(System.Math.Min(stat.Cap["child"] + 5, stat.Cap["teen"]), game.Context.State.Child.Stats[stat.Id]);
        }

        [Test]
        public void 장소는_조건을_채운_턴이_끝날_때_열리고_닫히지_않는다()
        {
            var defs = TestData.Load();
            foreach (var guest in defs.Guests) guest.Weight = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            defs.Locations.First(l => l.Id == "park").Unlock = "stat:intellect>=60";
            var game = NewGame(defs);
            var unlocked = new List<string>();
            game.Context.Bus.Subscribe<LocationUnlocked>(u => unlocked.Add(u.LocationId));

            CollectionAssert.Contains(game.Context.State.World.UnlockedLocations, "market");   // 조건이 빈 장소는 처음부터
            CollectionAssert.DoesNotContain(game.Context.State.World.UnlockedLocations, "park");
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "afternoon", "park"));

            game.Context.State.Child.Stats["intellect"] = 60;
            Assert.IsNull(game.RunTurn());
            CollectionAssert.AreEqual(new[] { "park" }, unlocked);
            Assert.IsNull(ScheduleSystem.Place(game.Context, game.Plan, "afternoon", "park"));

            game.Context.State.Child.Stats["intellect"] = 0;
            Assert.IsNull(game.RunTurn());
            CollectionAssert.Contains(game.Context.State.World.UnlockedLocations, "park");
            Assert.AreEqual(1, unlocked.Count);
        }

        [Test]
        public void 장소_해금_효과로도_열린다()
        {
            var defs = TestData.Load();
            defs.Locations.First(l => l.Id == "park").Unlock = "flag:ev_never_seen";
            var game = NewGame(defs);
            Assert.IsNotNull(ScheduleSystem.Place(game.Context, game.Plan, "afternoon", "park"));
            new UnlockLocation("park").Apply(game.Context);
            Assert.IsNull(ScheduleSystem.Place(game.Context, game.Plan, "afternoon", "park"));
        }

        [Test]
        public void 특성은_조건을_채운_턴이_끝날_때_붙는다()
        {
            var game = ShortStages();
            var gained = new List<string>();
            game.Context.Bus.Subscribe<TraitGained>(t => gained.Add(t.TraitId));

            Assert.IsNull(game.RunTurn());
            CollectionAssert.IsEmpty(gained);

            game.Context.State.GuestRelations["halmeoni"] = 7;   // 할머니 친밀도 2단계 = regular_darling 조건
            Assert.IsNull(game.RunTurn());
            CollectionAssert.AreEqual(new[] { "regular_darling" }, gained);
            CollectionAssert.Contains(game.Context.State.Child.Traits, "regular_darling");

            game.Context.State.GuestRelations["halmeoni"] = 0;
            Assert.IsNull(game.RunTurn());
            CollectionAssert.Contains(game.Context.State.Child.Traits, "regular_darling");   // 없어지지 않음
            Assert.AreEqual(1, gained.Count);
        }

        [Test]
        public void 회고의_기억은_단계마다_최근_몇_개씩_순서대로()
        {
            var ctx = TestData.NewContext();
            ctx.State.Calendar.AgeStage = "child";
            foreach (var tag in new[] { "ev_birthday", "ev_festival", "ev_tired" }) new AddMemory(tag).Apply(ctx);
            ctx.State.Calendar.AgeStage = "teen";
            new AddMemory("ev_age_teen").Apply(ctx);
            Assert.AreEqual("teen", ctx.State.MemoryStage["ev_age_teen"]);

            string defaultEnding = ctx.Defs.Endings.First(e => string.IsNullOrWhiteSpace(e.Requires)).Id;
            var result = EndingSystem.Choose(ctx, defaultEnding);
            string Line(string id) => TextVars.Apply(ctx, ctx.Defs.Events.First(e => e.Id == id).Letter);   // 편지 문장(2026-12-09)
            CollectionAssert.AreEqual(new[] { Line("ev_festival"), Line("ev_tired"), Line("ev_age_teen") }, result.Memories);
        }

        [Test]
        public void 연령_단계_표가_잘못되면_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Balance.Stages.Add(new StageBalance { Id = "adult", Turns = 0 });
            var report = DataValidator.Validate(defs);
            CollectionAssert.Contains(report.Errors, "[오류] balance/stages: 'adult'의 AP 한도가 schedule.apByStage에 없음");
            CollectionAssert.Contains(report.Errors, "[오류] balance/stages: 'adult'의 턴 수가 1보다 작음");
        }
    }
}
