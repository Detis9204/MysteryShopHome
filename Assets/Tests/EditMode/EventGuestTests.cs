using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M3 완료 기준: 이벤트 우선순위·턴당 최대 개수·이월, 손님 방문과 의뢰
    public class EventGuestTests
    {
        static GameContext NewContext(uint seed = 1)
        {
            var defs = TestData.Load();
            return new GameContext(defs, TurnController.NewGameState(defs, seed), new MetaProgress());
        }

        static readonly IDecisionMaker First = new FirstAvailableDecider();

        static void Queue(GameContext ctx, string id) =>
            ctx.State.World.EventQueue.Add(new ScheduledEvent { EventId = id, QueuedTurn = ctx.State.Calendar.Turn });

        [Test]
        public void 가게에_처음_들른_손님은_친밀도_1단계가_된다()
        {
            var ctx = NewContext();
            var met = new List<GuestVisited>();
            ctx.Bus.Subscribe<GuestVisited>(v => met.Add(v));
            for (int i = 0; i < 50; i++) GuestSystem.Visit(ctx, First, "afternoon");

            Assert.IsNotEmpty(met);
            int first = ctx.Defs.Balance.Guest.IntimacyThresholds[1];
            foreach (var id in met.Select(v => v.GuestId).Distinct())
            {
                Assert.GreaterOrEqual(ctx.State.GuestRelations[id], first);
                Assert.AreEqual(1, met.Count(v => v.GuestId == id && v.Meeting == GuestVisited.Shop));   // 처음 한 번만 ‘처음 들름’
            }
        }

        [Test]
        public void 손님의_마지막_단계_이야기는_이월_기한이_지나도_남는다()
        {
            var ctx = NewContext();
            ctx.Defs.Balance.Events.MaxAfterSettle = 0;          // 이번 턴에는 아무것도 못 봄
            ctx.Defs.Balance.Prototype.IntimacyMaxLevel = 2;     // 프로토타입의 가장 높은 이야기를 마지막 단계로
            ctx.Defs.Balance.Prototype.Turns = 99;               // 마지막 턴이 아님
            ctx.State.GuestRelations["halmeoni"] = 7;
            Queue(ctx, "ev_halmeoni_1");
            Queue(ctx, "ev_halmeoni_2");

            ctx.State.Calendar.Turn += 5;                         // 이월 기한(2턴)을 넘김
            EventScheduler.RunAfterSettle(ctx, First);

            var left = ctx.State.World.EventQueue.Select(q => q.EventId).ToList();
            CollectionAssert.Contains(left, "ev_halmeoni_2");
            CollectionAssert.DoesNotContain(left, "ev_halmeoni_1");
        }

        [Test]
        public void 마지막_턴에는_예약된_손님_에피소드를_개수와_상관없이_모두_본다()
        {
            var ctx = NewContext();
            ctx.Defs.Balance.Events.MaxAfterSettle = 1;
            ctx.State.GuestRelations["halmeoni"] = 7;
            ctx.State.GuestRelations["friend"] = 3;
            Queue(ctx, "ev_halmeoni_1");
            Queue(ctx, "ev_halmeoni_2");
            Queue(ctx, "ev_friend_1");

            ctx.State.Calendar.Turn = ctx.Defs.Balance.Prototype.Turns;   // 마지막 턴
            var played = EventScheduler.RunAfterSettle(ctx, First);

            CollectionAssert.IsSubsetOf(new[] { "ev_halmeoni_1", "ev_halmeoni_2", "ev_friend_1" }, played);
        }

        [Test]
        public void 우선순위는_정기_손님에피소드_성장통_순서이고_턴당_2개까지()
        {
            var ctx = NewContext();
            ctx.State.Calendar.Season = "autumn";       // 축제(정기)
            ctx.State.Child.Fatigue = 85;               // 지친 아이(성장통)
            ctx.State.GuestRelations["halmeoni"] = 3;   // 할머니 1단계 에피소드
            Queue(ctx, "ev_halmeoni_1");

            var played = EventScheduler.RunAfterSettle(ctx, First);

            // 부모 생일(기본 가을, 강제)은 개수에 세지 않고 가장 먼저
            CollectionAssert.AreEqual(new[] { "ev_parent_birthday", "ev_festival", "ev_halmeoni_1" }, played);
            Assert.IsFalse(ctx.State.World.EventLastTurn.ContainsKey("ev_tired"));
        }

        [Test]
        public void 생일은_강제로_가장_먼저_나오고_개수에_세지_않는다()
        {
            var ctx = NewContext();
            ctx.State.Calendar.Season = "summer";       // 생일(강제)
            ctx.State.Child.Fatigue = 85;               // 지친 아이(성장통)
            ctx.State.GuestRelations["halmeoni"] = 3;
            Queue(ctx, "ev_halmeoni_1");

            var played = EventScheduler.RunAfterSettle(ctx, First);

            CollectionAssert.AreEqual(new[] { "ev_birthday", "ev_halmeoni_1", "ev_tired" }, played);
        }

        [Test]
        public void 같은_종류면_우선순위_숫자와_예약_순서대로()
        {
            var ctx = NewContext();
            ctx.State.GuestRelations["dokkaebi"] = 7;
            ctx.State.GuestRelations["friend"] = 3;
            ctx.State.GuestRelations["halmeoni"] = 3;
            Queue(ctx, "ev_dokkaebi_1");
            Queue(ctx, "ev_friend_1");
            Queue(ctx, "ev_halmeoni_1");

            var played = EventScheduler.RunAfterSettle(ctx, First);

            CollectionAssert.AreEqual(new[] { "ev_dokkaebi_1", "ev_friend_1" }, played);
            Assert.AreEqual("ev_halmeoni_1", ctx.State.World.EventQueue.Single().EventId);   // 손님 에피소드는 이월
        }

        [Test]
        public void 손님_에피소드는_2턴까지만_이월된다()
        {
            var ctx = NewContext();
            ctx.State.GuestRelations["halmeoni"] = 3;
            ctx.State.Flags.Add("ev_halmeoni_1_seen");  // 조건을 일부러 막아 계속 밀리게 한다
            Queue(ctx, "ev_halmeoni_1");

            EventScheduler.RunAfterSettle(ctx, First);      // 예약한 턴
            Assert.AreEqual(1, ctx.State.World.EventQueue.Count);
            ctx.State.Calendar.Turn++;
            EventScheduler.RunAfterSettle(ctx, First);      // 1턴 이월
            Assert.AreEqual(1, ctx.State.World.EventQueue.Count);
            ctx.State.Calendar.Turn++;
            EventScheduler.RunAfterSettle(ctx, First);      // 2턴 이월 후 사라짐
            Assert.AreEqual(0, ctx.State.World.EventQueue.Count);
        }

        [Test]
        public void 손님_에피소드가_아닌_이벤트는_밀려도_이월되지_않는다()
        {
            var ctx = NewContext();
            ctx.State.Calendar.Season = "autumn";
            ctx.State.Child.Fatigue = 85;
            ctx.State.GuestRelations["dokkaebi"] = 3;
            ctx.State.GuestRelations["friend"] = 3;
            Queue(ctx, "ev_dokkaebi_1");
            Queue(ctx, "ev_friend_1");

            var played = EventScheduler.RunAfterSettle(ctx, First);

            CollectionAssert.AreEqual(new[] { "ev_parent_birthday", "ev_festival", "ev_dokkaebi_1" }, played);
            // 남은 큐에는 손님 에피소드만 있고, 밀린 성장통(지친 아이)은 들어가지 않는다
            CollectionAssert.AreEqual(new[] { "ev_friend_1" }, ctx.State.World.EventQueue.Select(q => q.EventId));
        }

        [Test]
        public void 한_번만_나오는_이벤트와_대기_턴()
        {
            var ctx = NewContext();
            ctx.State.Calendar.Season = "autumn";
            Assert.Contains("ev_festival", EventScheduler.RunAfterSettle(ctx, First));
            ctx.State.Flags.Remove("ev_festival_seen");     // 플래그가 없어도 once는 다시 나오지 않는다
            CollectionAssert.DoesNotContain(EventScheduler.RunAfterSettle(ctx, First), "ev_festival");

            // 공원 고양이: 대기 4턴(확률 40%라 재생될 때까지 시드를 바꿔 가며 굴린다)
            ctx.State.World.EventLastTurn["ev_park_cat"] = ctx.State.Calendar.Turn;
            for (int i = 0; i < 30; i++)
                Assert.IsFalse(EventScheduler.TryDuring(ctx, First, "park"), "대기 중에는 나오면 안 됨");
            ctx.State.Calendar.Turn += 4;
            bool played = false;
            for (int i = 0; i < 30 && !played; i++) played = EventScheduler.TryDuring(ctx, First, "park");
            Assert.IsTrue(played);
        }

        [Test]
        public void 방문_조건을_채우지_못한_손님은_오지_않는다()
        {
            var ctx = NewContext();
            ctx.Defs.Requests.Clear();
            var seen = new HashSet<string>();
            ctx.Bus.Subscribe<GuestVisited>(v => seen.Add(v.GuestId));
            for (int i = 0; i < 200; i++) GuestSystem.Visit(ctx, First, "dusk");
            CollectionAssert.DoesNotContain(seen, "dokkaebi");   // 가게 일 2회 전

            ctx.State.Counters["shop"] = 2;
            for (int i = 0; i < 200; i++) GuestSystem.Visit(ctx, First, "dusk");
            CollectionAssert.Contains(seen, "dokkaebi");
        }

        [Test]
        public void 저녁에는_요괴_손님이_낮보다_자주_온다()
        {
            var ctx = NewContext();
            ctx.Defs.Requests.Clear();
            ctx.State.Counters["shop"] = 2;
            var counts = new Dictionary<string, int> { ["afternoon"] = 0, ["dusk"] = 0 };
            string band = null;
            ctx.Bus.Subscribe<GuestVisited>(v => { if (v.GuestId == "dokkaebi") counts[band]++; });
            foreach (var b in new[] { "afternoon", "dusk" })
            {
                band = b;
                for (int i = 0; i < 600; i++) GuestSystem.Visit(ctx, First, b);
            }
            Assert.Greater(counts["dusk"], counts["afternoon"] * 2);
        }

        [Test]
        public void 의뢰_선택지는_조건을_채운_것만_고를_수_있다()
        {
            var ctx = NewContext();
            ChoicePrompt shown = null;
            var spy = new SpyDecider(p => { shown = p; return 0; });   // 막힌 첫 번째를 고르려 해도
            var req = ctx.Defs.Requests.First(r => r.Id == "req_halmeoni_teacup");

            int pick = ChoiceRunner.Present(ctx, spy, req.Id, req.Lines, req.Choices);

            Assert.IsFalse(shown.Options[0].Available);
            Assert.IsNotEmpty(shown.Options[0].Hint);
            Assert.AreEqual(1, pick);                                   // 고를 수 있는 것으로 바뀜
        }

        static void Open(GameContext ctx, string requestId, string guestId, int turn = 1) =>
            ctx.State.World.OpenRequests.Add(new OpenRequest { RequestId = requestId, GuestId = guestId, ReceivedTurn = turn });

        [Test]
        public void 손님은_의뢰를_의뢰함에_맡기고_간다()
        {
            var ctx = NewContext();
            for (int i = 0; i < 50; i++) GuestSystem.Visit(ctx, First, "afternoon");
            var open = ctx.State.World.OpenRequests;
            Assert.AreEqual(2, open.Count);                                       // 할머니·친구 1건씩(도깨비는 아직 못 옴)
            Assert.AreEqual(open.Count, open.Select(o => o.GuestId).Distinct().Count());   // 같은 손님은 한 번에 1건
            int first = ctx.Defs.Balance.Guest.IntimacyThresholds[1];
            Assert.IsFalse(ctx.State.GuestRelations.Any(r => r.Value > first));  // 처음 들른 만큼(1단계)만 오르고, 맡긴 의뢰가 바로 해결되지는 않음(04 278)
        }

        [Test]
        public void 의뢰함은_최대_건수까지만()
        {
            var ctx = NewContext();
            ctx.Defs.Balance.Request.MaxOpen = 1;
            for (int i = 0; i < 50; i++) GuestSystem.Visit(ctx, First, "afternoon");
            Assert.AreEqual(1, ctx.State.World.OpenRequests.Count);
        }

        [Test]
        public void 그냥_두면_기한에_부모가_해결한다()
        {
            var ctx = NewContext();
            Open(ctx, "req_halmeoni_teacup", "halmeoni", turn: 1);
            int money = ctx.State.Wallet.Money;

            ctx.State.Calendar.Turn = 2;
            Assert.IsEmpty(GuestSystem.ResolveDue(ctx));                          // 아직 1턴
            ctx.State.Calendar.Turn = 3;
            var done = GuestSystem.ResolveDue(ctx).Single();                      // 2턴 지남

            Assert.IsFalse(done.ByDaughter);
            Assert.AreEqual(money + 20, ctx.State.Wallet.Money);
            Assert.AreEqual(1, ctx.State.GuestRelations["halmeoni"]);
            Assert.IsEmpty(ctx.State.World.OpenRequests);
        }

        [Test]
        public void 딸에게_맡기면_보너스가_붙고_조건을_채우면_더_크다()
        {
            var ctx = NewContext();
            Open(ctx, "req_halmeoni_teacup", "halmeoni");
            int money = ctx.State.Wallet.Money;
            var done = GuestSystem.ResolveByDaughter(ctx, First, "req_halmeoni_teacup");   // 감정안 부족 → 서툴지만 해냄

            Assert.IsTrue(done.ByDaughter);
            Assert.AreEqual(1, done.Choice);
            Assert.AreEqual(money + 20, ctx.State.Wallet.Money);
            Assert.AreEqual(3, ctx.State.GuestRelations["halmeoni"]);            // 기본 보너스 +3
            Assert.AreEqual(3, ctx.State.Child.Stats["appraisal"]);              // 기본 성장
            Assert.AreEqual(1, ctx.State.Shop.ReputationPoints);

            var ctx2 = NewContext();
            ctx2.State.Child.Stats["appraisal"] = 30;
            Open(ctx2, "req_halmeoni_teacup", "halmeoni");
            Assert.AreEqual(0, GuestSystem.ResolveByDaughter(ctx2, First, "req_halmeoni_teacup").Choice);   // 잘 해냄
            Assert.AreEqual(5, ctx2.State.GuestRelations["halmeoni"]);           // +3 + 선택지 +2
            Assert.AreEqual(2, ctx2.State.Shop.ReputationPoints);
            Assert.AreEqual("ev_halmeoni_1", ctx2.State.World.EventQueue.Single().EventId);   // 1단계 에피소드 예약
        }

        [Test]
        public void 의뢰_맡기기는_의뢰함의_의뢰만_한_번씩_배치된다()
        {
            var ctx = NewContext();
            ctx.Defs.Balance.Guest.IdleVisitChance = 0;   // 정산 후 방문으로 새 의뢰가 들어오지 않게
            var game = new TurnController(ctx);
            Assert.AreEqual("맡길 의뢰가 없어요", ScheduleSystem.Place(ctx, game.Plan, "dusk", "delegate", "*"));

            Open(ctx, "req_halmeoni_teacup", "halmeoni");
            Assert.IsNotNull(ScheduleSystem.Place(ctx, game.Plan, "dusk", "delegate", "req_friend_gift"));   // 의뢰함에 없음
            Assert.IsNull(ScheduleSystem.Place(ctx, game.Plan, "afternoon", "delegate", "*"));
            Assert.IsNotNull(ScheduleSystem.Place(ctx, game.Plan, "dusk", "delegate", "req_halmeoni_teacup"));   // 이미 맡김
            Assert.IsNotNull(ScheduleSystem.Place(ctx, game.Plan, "morning", "delegate", "*"));                  // 아침엔 불가

            game.RunTurn();
            Assert.IsEmpty(ctx.State.World.OpenRequests);
            Assert.AreEqual(3, ctx.State.GuestRelations["halmeoni"]);
        }

        [Test]
        public void 친밀도_단계가_오르면_에피소드가_그_턴_정산에_재생된다()
        {
            var ctx = NewContext();
            ctx.State.Child.Stats["appraisal"] = 30;
            Open(ctx, "req_halmeoni_teacup", "halmeoni");
            GuestSystem.ResolveByDaughter(ctx, First, "req_halmeoni_teacup");
            CollectionAssert.Contains(EventScheduler.RunAfterSettle(ctx, First), "ev_halmeoni_1");
        }

        [Test]
        public void 가게_일이_없는_턴에는_만난_손님이_들를_수_있다()
        {
            var ctx = NewContext();
            ctx.Defs.Balance.Guest.IdleVisitChance = 100;
            Assert.IsNull(GuestSystem.IdleVisit(ctx, First));            // 아직 만난 손님이 없음
            ctx.State.GuestRelations["friend"] = 1;
            Assert.AreEqual("friend", GuestSystem.IdleVisit(ctx, First).GuestId);
        }

        [Test]
        public void 선물은_좋아하는_것이면_3_아니면_1()
        {
            var ctx = NewContext();
            Assert.IsNull(EconomySystem.Buy(ctx, "gift_tea"));
            Assert.IsNull(EconomySystem.Buy(ctx, "gift_tea"));
            Assert.AreEqual(70, ctx.State.Wallet.Money);
            Assert.IsNull(GuestSystem.GiveGift(ctx, "halmeoni", "gift_tea"));
            Assert.IsNull(GuestSystem.GiveGift(ctx, "friend", "gift_tea"));
            Assert.AreEqual(3, ctx.State.GuestRelations["halmeoni"]);
            Assert.AreEqual(1, ctx.State.GuestRelations["friend"]);
            Assert.IsNotNull(GuestSystem.GiveGift(ctx, "friend", "gift_tea"));   // 다 써서 없음
        }

        [Test]
        public void 선물은_같은_손님에게_한_턴에_정한_개수까지()
        {
            var ctx = NewContext();
            ctx.State.Wallet.Money = 500;
            for (int i = 0; i < 3; i++) Assert.IsNull(EconomySystem.Buy(ctx, "gift_tea"));
            ctx.Defs.Balance.Guest.GiftPerTurn = 1;
            Assert.IsNull(GuestSystem.GiveGift(ctx, "halmeoni", "gift_tea"));
            Assert.IsFalse(GuestSystem.CanGift(ctx, "halmeoni"));
            Assert.IsNotNull(GuestSystem.GiveGift(ctx, "halmeoni", "gift_tea"));   // 같은 손님은 거절, 물건은 그대로
            Assert.AreEqual(2, ctx.State.Inventory["gift_tea"]);
            Assert.IsNull(GuestSystem.GiveGift(ctx, "friend", "gift_tea"));        // 다른 손님은 됨
            ctx.State.World.GiftsThisTurn.Clear();                                  // 하루를 시작하면 다시 센다
            Assert.IsNull(GuestSystem.GiveGift(ctx, "halmeoni", "gift_tea"));
            ctx.Defs.Balance.Guest.GiftPerTurn = 0;                                 // 0이면 제한 없음
            Assert.IsTrue(GuestSystem.CanGift(ctx, "halmeoni"));
        }

        [Test]
        public void 손님_돕기는_1단계에_열리고_친밀도를_올린다()
        {
            var ctx = NewContext();
            ctx.Defs.Guests.ForEach(g => g.Weight = 0);
            var game = new TurnController(ctx);

            Assert.IsNotNull(ScheduleSystem.Place(ctx, game.Plan, "afternoon", "help_halmeoni"));   // 아직 만나지 않음
            Assert.IsNotNull(ScheduleSystem.Place(ctx, game.Plan, "dusk", "help_halmeoni"));        // 낮에만

            ctx.State.GuestRelations["halmeoni"] = 3;                                               // 1단계
            Assert.IsNull(ScheduleSystem.Place(ctx, game.Plan, "afternoon", "help_halmeoni"));
            Assert.IsNull(ScheduleSystem.Place(ctx, game.Plan, "afternoon", "help_halmeoni"));
            int money = ctx.State.Wallet.Money;
            game.RunTurn();

            Assert.AreEqual(7, ctx.State.GuestRelations["halmeoni"]);       // +2 × 2회 → 2단계
            Assert.AreEqual(money + 6 * 2 + 40 - 30, ctx.State.Wallet.Money);
            Assert.AreEqual(2, ctx.State.Counters["job"]);
            Assert.IsFalse(ctx.State.Counters.ContainsKey("shop"));          // 가게 일로 세지 않음
            Assert.IsTrue(ctx.State.World.EventLastTurn.ContainsKey("ev_halmeoni_2"));   // 2단계 에피소드가 그 턴 정산에 재생
        }

        [Test]
        public void 연령_전환을_뺀_이벤트가_모두_실제_플레이에서_발생할_수_있다()
        {
            var defs = TestData.Load();
            // 연령 전환·새 역할은 1년(4턴) 안에 나올 수 없어서 ProgressionTests·M7Tests에서, 부모 대화 풀은 대화 테스트에서 따로 확인한다.
            // 진학 상담은 청년기 진입 뒤라 MoneySinkTests에서 따로 확인한다(2026-11-24).
            var expected = defs.Events.Where(e => e.Kind != "age" && e.Kind != "role" && e.Kind != "talk" && e.Id != "ev_school_advance").Select(e => e.Id).ToList();
            var seen = new HashSet<string>();
            var rng = new System.Random(7);
            string[] plans =
            {
                "morning:study afternoon:display afternoon:serve dusk:serve dusk:display",
                "morning:exercise afternoon:park dusk:display dusk:serve",
                "morning:study afternoon:study dusk:serve dusk:display",
                "morning:rest morning:rest afternoon:display afternoon:serve dusk:serve dusk:display",
                "morning:exercise afternoon:exercise dusk:serve dusk:display",
                "afternoon:park afternoon:park dusk:park dusk:park",
                "morning:study afternoon:delegate@* dusk:delegate@*",
                "afternoon:help_halmeoni afternoon:help_friend dusk:help_dokkaebi dusk:serve",
                "morning:exercise afternoon:help_halmeoni afternoon:help_friend dusk:help_dokkaebi dusk:help_dokkaebi",
                "morning:rest afternoon:help_friend afternoon:help_friend dusk:delegate@*",
                "morning:study afternoon:serve afternoon:serve dusk:delegate@*",
            };
            for (uint seed = 1; seed <= 2000 && seen.Count < expected.Count; seed++)
            {
                var ctx = new GameContext(defs, TurnController.NewGameState(defs, seed), new MetaProgress());
                ctx.Bus.Subscribe<EventPlayed>(e => { if (expected.Contains(e.EventId)) seen.Add(e.EventId); });
                var game = new TurnController(ctx);
                while (game.Phase == TurnPhase.Planning)
                {
                    // 피로 때문에 줄어든 AP는 저녁 → 낮 → 아침 순서로 뺀다
                    foreach (var band in new[] { "dusk", "afternoon", "morning" })
                        while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign
                               && ScheduleSystem.AssignPenalty(ctx, game.Plan, band) == null) { }
                    foreach (var part in plans[rng.Next(plans.Length)].Split(' '))
                    {
                        var pair = part.Split(':');
                        var target = pair[1].Split('@');
                        ScheduleSystem.Place(ctx, game.Plan, pair[0], target[0], target.Length > 1 ? target[1] : null);
                    }
                    Assert.IsNull(game.RunTurn());
                }
            }
            CollectionAssert.AreEquivalent(expected, seen);
        }

        class SpyDecider : IDecisionMaker
        {
            readonly System.Func<ChoicePrompt, int> choose;
            public SpyDecider(System.Func<ChoicePrompt, int> choose) { this.choose = choose; }
            public int Choose(ChoicePrompt prompt) => choose(prompt);
        }
    }
}
