using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 정식 1차 데이터 묶음(data/full, 2026-11-26): 검사 통과, 36턴·능력치 7개·감성 재능, 끝까지 진행
    public class FullDataTests
    {
        [Test]
        public void 정식_묶음은_검사에서_오류가_없다()
        {
            var report = DataValidator.Validate(TestData.LoadFull());
            CollectionAssert.IsEmpty(report.Errors, string.Join("\n", report.Errors));
            // 손님 의뢰를 넣은 뒤(2026-11-26)로는 경고도 없다
            CollectionAssert.IsEmpty(report.Warnings, string.Join("\n", report.Warnings));
        }

        [Test]
        public void 정식_묶음은_36턴_능력치_7개_감성_재능이_있다()
        {
            var defs = TestData.LoadFull();
            Assert.AreEqual(36, defs.Balance.Prototype.Turns);
            Assert.AreEqual(5, defs.Balance.Prototype.IntimacyMaxLevel);
            var growth = defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup).Select(s => s.Id).ToList();
            CollectionAssert.AreEquivalent(new[] { "stamina", "intellect", "social", "appraisal", "sensitivity", "dexterity", "inspiration" }, growth);
            var talent = defs.Balance.Growth.Talent.Single(t => t.MasteryStep > 0);
            Assert.AreEqual("stat:sensitivity>=200", talent.Condition);
            Assert.IsNull(talent.Category, "모든 활동");
        }

        [Test]
        public void 정식_묶음에_활동_목록과_장소_4곳이_있다()
        {
            // 01 규칙 0-1(2026-11-26 확정). 공방 보조·새 손님 돕기 6개는 손님 데이터와 함께 들어온다
            var defs = TestData.LoadFull();
            var ids = defs.Activities.Select(a => a.Id).ToList();
            CollectionAssert.IsSubsetOf(new[] { "study", "exercise", "drawing", "craft", "manners", "display", "serve", "market_help",
                "park", "market_stroll", "library", "forest_walk", "rest", "daydream", "bathhouse" }, ids);
            Assert.AreEqual(6, defs.Activities.Count(a => a.Category == "learn"));    // + 작품 만들기(04 279)
            Assert.AreEqual(5, defs.Activities.Count(a => a.Category == "outing"));   // + 진로 체험 가기(04 279)
            Assert.AreEqual(3, defs.Activities.Count(a => a.Category == "relax"));
            CollectionAssert.AreEquivalent(new[] { "park", "market", "library", "forest" }, defs.Locations.Select(l => l.Id));
            // 일곱 성장 능력치가 모두 어떤 활동의 주 능력치다
            foreach (var stat in new[] { "stamina", "intellect", "social", "appraisal", "sensitivity", "dexterity", "inspiration" })
                Assert.IsTrue(defs.Activities.Any(a => a.Primary != null && a.Primary.Stat == stat), stat);
        }

        [Test]
        public void 정식_묶음에_손님_10명과_에피소드_50개가_있다()
        {
            // 05 정식 1차 손님표(2026-11-26 확정): 손님마다 1~5단계 에피소드, 3단계 선물 장식, 좋아하는 선물, 돕기 활동(첫눈 손님 제외)
            var defs = TestData.LoadFull();
            Assert.AreEqual(10, defs.Guests.Count);
            var events = defs.Events.Select(e => e.Id).ToHashSet();
            var decor = defs.Decor.Select(d => d.Id).ToHashSet();
            foreach (var g in defs.Guests)
            {
                CollectionAssert.AreEquivalent(new[] { "1", "2", "3", "4", "5" }, g.Episodes.Keys, g.Id);
                foreach (var ev in g.Episodes.Values) Assert.IsTrue(events.Contains(ev), ev);
                Assert.IsTrue(decor.Contains(g.Gift), g.Id);
                Assert.IsNotNull(defs.Items.SingleOrDefault(i => i.Id == g.Likes), g.Id);
                if (g.Kind != "special")
                    Assert.IsTrue(defs.Activities.Any(a => a.Category == "job" && a.Effects == $"guest:{g.Id}+2"), g.Id);
            }
            Assert.AreEqual(50, defs.Events.Count(e => e.Kind == "guest"));
            Assert.AreEqual(30, defs.Events.Count(e => e.Kind == "seasonal"), "정기 이벤트 30개(2026-11-26 확정)");
            Assert.AreEqual(20, defs.Events.Count(e => e.Kind == "daily" && e.Timing == "during"), "일상 20개(정산 후 손님 옷 선물 3개 빼고)");
            Assert.AreEqual(15, defs.Events.Count(e => e.Kind == "growth" && e.Id != "ev_school_advance"), "성장통 15개(진학 상담 빼고)");
            // 연령 전환 4·새 역할 5(2026-11-26 확정, 04 151~155): 역할은 그 나이 첫 봄(5·13·21·29·33턴) 강제
            Assert.AreEqual(4, defs.Events.Count(e => e.Kind == "age"), "연령 전환 4개");
            CollectionAssert.AreEquivalent(new[] { "turn:5-5", "turn:13-13", "turn:21-21", "turn:29-29", "turn:33-33" },
                defs.Events.Where(e => e.Kind == "role").Select(e => e.Condition), "새 역할 5개");
            Assert.IsTrue(defs.Events.Where(e => e.Kind == "role").All(e => e.Forced));
            foreach (var place in defs.Locations)
                Assert.AreEqual(5, place.RandomEvents.Count + place.DuskEvents.Count, "장소마다 일상 5개: " + place.Id);
            // 활동 16종 + 손님 돕기 9개 + 의뢰 맡기기
            Assert.AreEqual(2, defs.Activities.Count(a => a.Category == "parttime"));
            Assert.AreEqual(9, defs.Activities.Count(a => a.Category == "job"));
            Assert.AreEqual(30, defs.Activities.Count);   // + 새 역할 뒤에 열리는 활동 4종(2026-12-23, 04 279)
            // 새 역할 이벤트를 본 플래그로만 열린다(나이 조건을 따로 적지 않음)
            var roleFlags = defs.Events.Where(e => e.Kind == "role").Select(e => $"flag:{e.Id}_seen").ToList();
            Assert.AreEqual(4, defs.Activities.Count(a => roleFlags.Contains(a.Unlock)));
        }

        [Test]
        public void 정식_묶음에_엔딩_15개가_있다()
        {
            // 01 규칙 9-1(2026-11-26 확정): 특수 1·손님 2·능력치 11·기본 1, 성장 능력치 7개가 모두 어느 엔딩의 조건에 들어감
            var defs = TestData.LoadFull();
            Assert.AreEqual(15, defs.Endings.Count);
            Assert.AreEqual(1, defs.Endings.Count(e => e.Group == "special"));
            Assert.AreEqual(2, defs.Endings.Count(e => e.Group == "guest"));
            Assert.AreEqual(11, defs.Endings.Count(e => e.Group == "stat"));
            Assert.AreEqual("", defs.Endings.Single(e => e.Group == "default").Requires);
            Assert.IsTrue(defs.Endings.Single(e => e.Group == "special").Hidden);
            foreach (var stat in new[] { "stamina", "intellect", "social", "appraisal", "sensitivity", "dexterity", "inspiration" })
                Assert.IsTrue(defs.Endings.Any(e => e.Requires.Contains("stat:" + stat + ">=")), stat);
        }

        [Test]
        public void 정식_묶음에_딸의_한마디_109줄이_있다()
        {
            // 규칙 12(2026-11-27 확정, 04 164~170): 메인 84·스케줄 11·상태 14, 기억 콜백 27줄은 기억이 남는 이벤트를 가리킴
            var defs = TestData.LoadFull();
            Assert.AreEqual(109, defs.Bubbles.Count);
            StringAssert.Contains("turn:5-36", defs.Bubbles.Single(b => b.Id == "bb_bond_low").Condition, "04 186: 첫 턴부터 서먹한 한마디가 나오지 않게");
            Assert.AreEqual(84, defs.Bubbles.Count(b => b.Screen == "main"));
            Assert.AreEqual(11, defs.Bubbles.Count(b => b.Screen == "schedule"));
            Assert.AreEqual(14, defs.Bubbles.Count(b => b.Screen == "status"));
            Assert.AreEqual(27, defs.Bubbles.Count(b => b.Id.StartsWith("bb_mem_") || b.Id == "bb_cat"), "기억 콜백 27줄");
            var memories = defs.Bubbles.Where(b => b.Condition.StartsWith("mem:")).ToList();
            foreach (var b in memories)
            {
                string id = b.Condition.Substring(4).Split(' ')[0];
                Assert.IsTrue(defs.Events.Any(e => e.Id == id && e.Memory), b.Id);
            }
        }

        [Test]
        public void 정식_묶음에_가게_장식_26개가_있고_진열장은_평판마다_하나다()
        {
            // 규칙 12 가게 장식(2026-11-27 확정, 04 171~175)
            var defs = TestData.LoadFull();
            Assert.AreEqual(26, defs.Decor.Count);
            Assert.AreEqual(3, defs.Decor.Count(d => d.Kind == "showcase"));
            Assert.AreEqual(3, defs.Decor.Count(d => d.Kind == "special"));
            Assert.AreEqual(4, defs.Decor.Count(d => d.Kind == "custom"));
            Assert.AreEqual("birthday:child", defs.Decor.Single(d => d.Id == "special_birthday").Condition);
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 1), new MetaProgress());
            foreach (int rep in new[] { 1, 2, 3 })
            {
                ctx.State.Shop.ReputationPoints = 0;
                while (Progress.ReputationLevel(ctx) < rep) ctx.State.Shop.ReputationPoints++;
                var shown = defs.Decor.Where(d => d.Kind == "showcase" && EventRules.IsMet(ctx, d.Condition)).Select(d => d.Id).ToList();
                CollectionAssert.AreEqual(new[] { $"showcase_{rep}" }, shown, "평판 " + rep);
            }
            // 새 꾸미기는 사면 바로 보인다
            ctx.State.Wallet.Money = 1000;
            ctx.State.Calendar.AgeStage = "teen";
            Assert.IsNull(EconomySystem.Buy(ctx, "item_clock"));   // 산 뒤 평판 +1이라 진열장 단계와 상관없이 확인
            Assert.IsTrue(EventRules.IsMet(ctx, defs.Decor.Single(d => d.Id == "custom_clock").Condition));
        }

        [Test]
        public void 정식_묶음에_부모_대화가_나이대별_8개씩_있다()
        {
            // 규칙 3(2026-11-28 확정, 04 176~180): 새 대화 24개는 한 번만, 지금 있던 talk_shop은 한 번만·talk_tired는 6턴 간격
            var defs = TestData.LoadFull();
            var talks = defs.Events.Where(e => e.Kind == "talk").ToList();
            Assert.AreEqual(29, talks.Count);
            foreach (var stage in new[] { "c", "t", "y" })
                Assert.AreEqual(8, talks.Count(e => e.Id.StartsWith($"talk_{stage}_") && e.Repeat == "once"), stage);
            Assert.AreEqual("once", talks.Single(e => e.Id == "talk_shop").Repeat);
            Assert.AreEqual("cooldown 6", talks.Single(e => e.Id == "talk_tired").Repeat);
            Assert.IsTrue(talks.All(e => e.Timing == "plan" && e.Lines.Count == 1));
        }

        [Test]
        public void 정식_묶음으로_36턴을_끝까지_진행한다()
        {
            var defs = TestData.LoadFull();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 3), new MetaProgress());
            var game = new TurnController(ctx);
            int turns = 0;
            while (game.Phase == TurnPhase.Planning)
            {
                foreach (var band in new[] { "dusk", "afternoon", "morning" })
                    while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign
                           && ScheduleSystem.AssignPenalty(ctx, game.Plan, band) == null) { }
                ScheduleSystem.Place(ctx, game.Plan, "afternoon", "serve");
                ScheduleSystem.Place(ctx, game.Plan, "dusk", "rest");
                Assert.IsNull(game.RunTurn());
                turns++;
            }
            Assert.AreEqual(TurnPhase.Ending, game.Phase);
            Assert.AreEqual(36, turns);
            Assert.IsNull(game.ChooseEnding(game.Endings().First(o => o.Open).Id));
        }
    }
}
