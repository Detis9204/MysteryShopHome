using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M7: 감성 장치와 흐름 규칙(docs/01-game-design.md 규칙 3·4·7·8-1·9·10·11·12)
    public class M7FlowTests
    {
        static GameDefinitions Quiet()
        {
            // 손님 방문을 꺼서 다른 규칙만 보이게 한다
            var defs = TestData.Load();
            foreach (var guest in defs.Guests) guest.Weight = 0;
            defs.Balance.Guest.IdleVisitChance = 0;
            return defs;
        }

        static TurnController NewGame(GameDefinitions defs, MetaProgress meta = null, Action<GameState> setup = null,
                                      IDecisionMaker decider = null, SaveStore saves = null, Action<GameContext> subscribe = null)
        {
            var state = TurnController.NewGameState(defs, 1);
            setup?.Invoke(state);
            var ctx = new GameContext(defs, state, meta ?? new MetaProgress());
            subscribe?.Invoke(ctx);
            return new TurnController(ctx, decider, saves);
        }

        static void Run(TurnController game, string plan = "morning:rest afternoon:rest")
        {
            foreach (var slot in plan.Split(' '))
            {
                var pair = slot.Split(':');
                ScheduleSystem.Place(game.Context, game.Plan, pair[0], pair[1]);
            }
            Assert.IsNull(game.RunTurn());
        }

        // ── 규칙 3: 부모 대화 풀 ──

        [Test]
        public void 대화가_없는_턴이_길어지면_일상_대화를_연다()
        {
            var game = NewGame(Quiet());
            var topics = new List<string> { game.Context.State.World.TalkTopic };
            for (int i = 0; i < 3; i++)
            {
                Run(game);
                topics.Add(game.Context.State.World.TalkTopic);
            }
            // 1턴 첫 이야기 → 2·3턴 없음 → 4턴은 공백(maxGap 2)을 넘어 조건 없는 일상 대화
            CollectionAssert.AreEqual(new[] { "talk_first", null, null, "talk_daily" }, topics);
        }

        [Test]
        public void 대화를_하면_꺼낸_이야기의_효과와_재생_기록이_남는다()
        {
            var game = NewGame(Quiet());
            string topic = null;
            game.Context.Bus.Subscribe<ParentTalked>(t => topic = t.Topic);
            Assert.IsNull(game.Talk("listen"));
            Assert.AreEqual("talk_first", topic);
            Assert.AreEqual(1, game.Context.State.World.EventLastTurn["talk_first"]);
        }

        // ── 규칙 4: 응대 장면과 선물 ──

        [Test]
        public void 응대_장면은_턴당_정해진_횟수까지고_나머지는_알림이다()
        {
            var defs = TestData.Load();
            defs.Balance.Guest.ScenesPerTurn = 1;
            defs.Balance.Request.MaxOpen = 9;
            foreach (var g in defs.Guests) { g.Visit = ""; g.Weight = 1; }
            var received = new List<RequestReceived>();
            var visits = new List<GuestVisited>();
            var game = NewGame(defs, subscribe: c =>
            {
                c.Bus.Subscribe<RequestReceived>(received.Add);
                c.Bus.Subscribe<GuestVisited>(visits.Add);
            });
            Run(game, "afternoon:serve afternoon:serve dusk:serve dusk:serve");
            Assert.Greater(received.Count, 1, "의뢰가 둘 이상 들어오는 시드");
            Assert.AreEqual(1, received.Count(r => r.Scene));
            Assert.AreEqual(received.Count, game.Context.State.World.OpenRequests.Count, "알림으로 받아도 의뢰함에는 들어감");
            Assert.AreEqual(1, visits.Count(v => v.Scene));
        }

        [Test]
        public void 친밀도_단계에_이르면_선물을_받고_선반에는_친한_손님부터_놓는다()
        {
            var defs = Quiet();
            defs.Balance.Guest.GiftLevel = 1;
            defs.Balance.Guest.GiftShelf = 1;
            var gifts = new List<string>();
            var game = NewGame(defs, subscribe: c => c.Bus.Subscribe<GiftReceived>(g => gifts.Add(g.GuestId)));
            var state = game.Context.State;
            state.GuestRelations["halmeoni"] = 3;
            state.GuestRelations["friend"] = 5;
            Run(game);
            CollectionAssert.AreEquivalent(new[] { "halmeoni", "friend" }, gifts);
            CollectionAssert.Contains(state.ShopDecor.Visible, "gift_friend");
            CollectionAssert.DoesNotContain(state.ShopDecor.Visible, "gift_halmeoni");   // 선반 1칸: 친밀도 높은 윤서만

            Run(game);
            Assert.AreEqual(2, gifts.Count, "선물은 손님마다 한 번");
        }

        // ── 규칙 7: 손님 위기 에피소드 배분 ──

        [Test]
        public void 위기_에피소드는_두_턴_연속으로_나오지_않고_미뤄도_사라지지_않는다()
        {
            var game = NewGame(Quiet());
            var world = game.Context.State.World;
            Run(game);                                        // 2턴
            game.Context.State.GuestRelations["dokkaebi"] = 7; // 2단계
            world.CrisisLastTurn = 1;                          // 바로 앞 턴에 위기가 있었음
            world.EventQueue.Add(new ScheduledEvent { EventId = "ev_dokkaebi_2", QueuedTurn = 2 });
            Run(game);
            Assert.IsFalse(world.EventLastTurn.ContainsKey("ev_dokkaebi_2"));
            Assert.IsTrue(world.EventQueue.Any(q => q.EventId == "ev_dokkaebi_2"), "미뤄진 위기는 큐에 남음");

            world.CrisisLastTurn = 1;                          // 이제 2턴 전 → 연속이 아님
            Run(game);
            Assert.AreEqual(3, world.EventLastTurn["ev_dokkaebi_2"]);
            Assert.AreEqual(3, world.GuestCrisisTurn["dokkaebi"]);
            Assert.AreEqual(3, world.CrisisLastTurn);
        }

        [Test]
        public void 높은_화의_위기_에피소드는_마지막_연령_단계에만_나온다()
        {
            var defs = Quiet();
            defs.Balance.Crisis.YoungOnlyFrom = 2;   // 프로토타입은 2단계까지라 기준을 낮춰 확인
            var game = NewGame(defs);
            var world = game.Context.State.World;
            game.Context.State.GuestRelations["dokkaebi"] = 7;
            world.EventQueue.Add(new ScheduledEvent { EventId = "ev_dokkaebi_2", QueuedTurn = 1 });
            Run(game);
            Assert.IsFalse(world.EventLastTurn.ContainsKey("ev_dokkaebi_2"));
        }

        // ── 규칙 8-1: 오프닝, 새 역할, 옷장 ──

        [Test]
        public void 새_게임은_이사_온_날과_키_재기_첫_줄과_기본_옷으로_시작한다()
        {
            var game = NewGame(Quiet());
            var state = game.Context.State;
            Assert.IsTrue(state.World.EventLastTurn.ContainsKey("ev_age_moving"));
            CollectionAssert.AreEqual(new[] { 9 }, state.ShopDecor.HeightMarks);
            CollectionAssert.IsSupersetOf(state.Wardrobe.Owned, new[] { "child_casual_spring", "child_casual_winter", "child_work" });
            CollectionAssert.Contains(state.ShopDecor.Visible, "deco_spring_vase");
        }

        [Test]
        public void 새_역할은_그_나이의_첫_봄에_나온다()
        {
            var defs = Quiet();
            defs.Balance.Prototype.Turns = 5;
            var game = NewGame(defs);
            for (int i = 0; i < 5; i++) Run(game);
            Assert.AreEqual(5, game.Context.State.World.EventLastTurn["ev_role_counter"]);
            CollectionAssert.AreEqual(new[] { 9, 10 }, game.Context.State.ShopDecor.HeightMarks);
        }

        [Test]
        public void 단계가_바뀌면_이전_옷은_작아진_옷이_된다()
        {
            var defs = Quiet();
            defs.Balance.Stages = new List<StageBalance>
            {
                new StageBalance { Id = "child", Turns = 1 },
                new StageBalance { Id = "teen", Turns = 3 },
            };
            var game = NewGame(defs);
            Run(game);
            var wardrobe = game.Context.State.Wardrobe;
            Assert.IsEmpty(wardrobe.Owned);   // 프로토타입에는 사춘기 옷이 없음
            CollectionAssert.Contains(wardrobe.Outgrown, "child_casual_spring");
        }

        // ── 규칙 12: 정산 3줄, 앨범, 한마디 ──

        [Test]
        public void 정산이_끝나면_3줄을_일기에_남기고_보고는_최근_몇_턴만_둔다()
        {
            var defs = Quiet();
            defs.Balance.Highlight.KeepReports = 2;
            var summaries = new List<SeasonSummarized>();
            var game = NewGame(defs, subscribe: c => c.Bus.Subscribe<SeasonSummarized>(summaries.Add));
            Run(game, "morning:study afternoon:display");
            var state = game.Context.State;
            Assert.AreEqual(1, state.Diary.Count);
            Assert.That(state.Diary[0].Lines.Count, Is.InRange(1, defs.Balance.Highlight.Lines));
            StringAssert.Contains("지성", state.Diary[0].Lines[0]);   // 엔딩·평판·새 손님이 없으면 가장 많이 오른 능력치가 먼저
            Assert.AreEqual("wrap_spring_child", summaries[0].WrapUpImage);

            Run(game);
            Run(game);
            Assert.AreEqual(2, state.Reports.Count);
            Assert.AreEqual(3, state.Diary.Count);
        }

        [Test]
        public void 정산_3줄은_엔딩_열림을_가장_먼저_적는다()
        {
            var defs = Quiet();
            var ending = defs.Endings.First(e => e.Id == "end_young_appraiser");
            ending.Requires = "stat:appraisal>=1";   // 진열 한 번이면 열리게
            var lines = new List<string>();
            var game = NewGame(defs, subscribe: c => c.Bus.Subscribe<SeasonSummarized>(s => lines = s.Lines));
            Run(game, "morning:study afternoon:display");
            StringAssert.Contains(ending.Name, lines[0]);
        }

        [Test]
        public void 딸_생일_계절에_가족_앨범에_한_장을_남긴다()
        {
            var game = NewGame(Quiet());
            Run(game);   // 봄
            Assert.IsEmpty(game.Context.State.Album);
            Run(game);   // 여름 = 기본 생일 계절
            var photo = game.Context.State.Album.Single();
            Assert.AreEqual(9, photo.Age);
            Assert.AreEqual("summer", photo.Season);
            CollectionAssert.Contains(photo.Decor, "deco_summer_fan");
        }

        [Test]
        public void 한마디는_조건이_맞는_것_중_최근에_쓰지_않은_것을_고른다()
        {
            var game = NewGame(Quiet());
            Assert.AreEqual("bb_hello", game.MainBubble.BubbleId);
            Run(game);
            Assert.IsNull(game.MainBubble, "같은 한마디는 4턴 동안 다시 쓰지 않음");
            Assert.AreEqual("bb_plan", game.Bubble("schedule").BubbleId);
        }

        // 화면을 다시 그릴 때마다 다시 뽑으면 같은 저장이라도 뒤의 무작위 결과가 달라진다(04 252)
        [Test]
        public void 스케줄_한마디는_턴에_한_번만_고르고_난수를_더_쓰지_않는다()
        {
            var defs = Quiet();
            defs.Balance.Bubble.QuietStages["child"] = 50;
            var game = NewGame(defs);
            var first = game.Bubble("schedule");
            uint seed = game.Context.State.RngState;
            for (int i = 0; i < 20; i++)
                Assert.AreEqual(first?.BubbleId, game.Bubble("schedule")?.BubbleId, "같은 턴에는 같은 한마디");
            Assert.AreEqual(seed, game.Context.State.RngState, "다시 물어도 난수 상태가 그대로");
        }

        [Test]
        public void 말수가_줄어드는_단계는_확률로_한마디를_거른다()
        {
            var defs = Quiet();
            defs.Balance.Bubble.QuietStages["child"] = 0;
            Assert.IsNull(NewGame(defs).MainBubble);
        }

        [Test]
        public void 기억_조건과_생일_조건을_읽는다()
        {
            var ctx = TestData.NewContext();
            var names = TestData.Names(ctx);
            Assert.IsFalse(ConditionParser.Parse("mem:ev_park_cat", names).Root.IsMet(ctx));
            new AddMemory("ev_park_cat").Apply(ctx);
            Assert.IsTrue(ConditionParser.Parse("mem:ev_park_cat", names).Root.IsMet(ctx));
            ctx.State.Calendar.Season = ctx.State.Profile.ParentBirthSeason;
            Assert.IsTrue(ConditionParser.Parse("birthday:parent", names).Root.IsMet(ctx));
            Assert.IsFalse(ConditionParser.Parse("birthday:child", names).Root.IsMet(ctx));
        }

        // ── 규칙 9·10: 회고와 가까워진 엔딩 ──

        [Test]
        public void 회고는_앨범_후일담_떠나는_날_키_재기를_담는다()
        {
            var defs = Quiet();
            defs.Balance.Ending.AfterwordLevel = 1;
            var game = NewGame(defs);
            game.Context.State.GuestRelations["halmeoni"] = 3;
            while (game.Phase == TurnPhase.Planning) Run(game);
            string id = game.Endings().First(o => o.Open).Id;
            Assert.IsNull(game.ChooseEnding(id));
            var result = game.Ending;
            Assert.AreEqual(1, result.Album.Count);
            CollectionAssert.AreEqual(new[] { "halmeoni" }, result.Afterwords.Select(a => a.GuestId));
            Assert.IsNotEmpty(result.Farewell);
            CollectionAssert.AreEqual(new[] { 9, 10 }, result.HeightMarks);
        }

        [Test]
        public void 가까워진_엔딩은_정해진_단계부터_보인다()
        {
            var defs = Quiet();
            var game = NewGame(defs);
            Assert.IsNull(game.NearEndings(), "유년기에는 아직");
            defs.Balance.Hint.NearEndingFrom = "child";
            var near = game.NearEndings();
            Assert.IsTrue(near.Any(o => o.Open));
            Assert.AreEqual(defs.Balance.Hint.NearEndingCount, near.Count(o => !o.Open));
        }

        [Test]
        public void 조건을_채운_비율은_모두_조건의_조각으로_센다()
        {
            var ctx = TestData.NewContext();
            ctx.State.Child.Stats["social"] = 50;
            Assert.AreEqual(0.5, EventRules.MetRatio(ctx, "stat:social>=10 & stat:intellect>=10"), 1e-9);
            Assert.AreEqual(1.0, EventRules.MetRatio(ctx, ""), 1e-9);
        }

        // ── 규칙 11: 이사 후 1년 건너뛰기, 저장 ──

        [Test]
        public void 이사_후_1년_건너뛰기는_2회차부터_첫_해를_자동으로_진행한다()
        {
            var defs = Quiet();
            defs.Balance.Prototype.Turns = 8;
            var meta = new MetaProgress();
            meta.EndingGallery.Add("end_default");
            int skipped = 0;
            var game = NewGame(defs, meta, s => s.Profile.SkipFirstYear = true,
                               subscribe: c => c.Bus.Subscribe<YearSkipped>(y => skipped = y.Turns));
            Assert.AreEqual(4, skipped);
            Assert.AreEqual(5, game.Turn);
            Assert.AreEqual(TurnPhase.Planning, game.Phase);
            Assert.IsFalse(game.Context.State.Profile.SkipFirstYear);

            var first = NewGame(defs, null, s => s.Profile.SkipFirstYear = true);
            Assert.AreEqual(1, first.Turn, "1회차에는 건너뛸 수 없음");
        }

        class SavingDecider : IDecisionMaker
        {
            public TurnController Game;
            public string Problem = "not called";
            public int Choose(ChoicePrompt prompt)
            {
                Problem = Game.SaveManual(1);
                return 0;
            }
        }

        [Test]
        public void 하루_진행_중에는_저장할_수_없고_직접_저장에는_메모를_남긴다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_m7_" + Guid.NewGuid().ToString("N"));
            try
            {
                var saves = new SaveStore(folder);
                var decider = new SavingDecider();
                var game = NewGame(Quiet(), decider: decider, saves: saves);
                decider.Game = game;
                Run(game);   // 봄
                Run(game);   // 여름: 생일 이벤트(선택지)에서 저장을 시도
                Assert.IsNotNull(decider.Problem);
                Assert.AreNotEqual("not called", decider.Problem);

                Assert.IsNull(game.SaveManual(2, "숲 산책 열기 전"));
                var info = saves.Info(SaveStore.ManualSlot(2));
                Assert.AreEqual("숲 산책 열기 전", info.Memo);
                Assert.AreEqual(game.Context.State.Wallet.Money, info.Money);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 예전_세이브에_새_칸이_없어도_불러와_진행된다()
        {
            var defs = Quiet();
            var json = SaveStore.Serialize(TurnController.NewGameState(defs, 3));
            foreach (var key in new[] { "Reports", "Album", "Diary", "ShopDecor", "Wardrobe" })
                json = System.Text.RegularExpressions.Regex.Replace(json, $"\\\"{key}\\\":", $"\"Old{key}\":");
            var state = SaveStore.Deserialize(json);   // 모르는 칸(OldReports 등)은 무시하고 읽는다
            var game = new TurnController(new GameContext(defs, state, new MetaProgress()));
            Run(game);
            Assert.AreEqual(1, state.Diary.Count);
        }

        // ── 데이터 검사 ──

        [Test]
        public void 새_표와_새_열의_잘못을_검사기가_알린다()
        {
            var guests = DataValidator.Validate(TestData.LoadWith("guests", j => j.Replace("\"gift\": \"gift_friend\"", "\"gift\": \"gift_nobody\""))).Errors;
            CollectionAssert.Contains(guests, "[오류] guests/friend: 없는 장식 'gift_nobody'(gift)");

            var requests = DataValidator.Validate(TestData.LoadWith("requests", j => j.Replace("\"tag\": \"social\"", "\"tag\": \"sociall\""))).Errors;
            CollectionAssert.Contains(requests, "[오류] requests/req_friend_gift/선택지1: 알 수 없는 표시 'sociall'(tag)");

            var events = DataValidator.Validate(TestData.LoadWith("events", j => j.Replace("\"timing\": \"plan\"", "\"timing\": \"after\""))).Errors;
            CollectionAssert.Contains(events, "[오류] events/talk_first: 부모 대화(kind talk)는 timing plan으로만 씀");

            var outfits = DataValidator.Validate(TestData.LoadWith("outfits", j => j.Replace("\"season\": \"autumn\"", "\"season\": \"fall\""))).Errors;
            CollectionAssert.Contains(outfits, "[오류] outfits/child_casual_autumn: 평상복의 계절이 계절표에 없음 'fall'");

            var bubbles = DataValidator.Validate(TestData.LoadWith("bubbles", j => j.Replace("mem:ev_park_cat", "mem:ev_nothing"))).Errors;
            CollectionAssert.Contains(bubbles, "[오류] bubbles/bb_cat: 없는 event id 'ev_nothing'");

            var balance = DataValidator.Validate(TestData.LoadWith("balance", j => j.Replace("\"nearEndingFrom\": \"young\"", "\"nearEndingFrom\": \"adult\""))).Errors;
            CollectionAssert.Contains(balance, "[오류] balance/hint: 없는 나이대 'adult'");
        }

        [Test]
        public void 오프닝_이벤트에_선택지가_있으면_오류()
        {
            var defs = TestData.Load();
            defs.Events.First(e => e.Id == "ev_age_moving").Choices.Add(new ChoiceDef { Text = "x", Condition = "", Effects = "" });
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] events/ev_age_moving: 오프닝·떠나는 날 이벤트에는 선택지를 둘 수 없음");
        }
    }
}
