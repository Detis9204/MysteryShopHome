using System;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M4 완료 기준: 열린 엔딩 중 선택, 고른 것만 갤러리 등록, 엔딩 직전 저장에서 다시 고르기, 세이브·로드 후 상태 일치
    public class EndingSaveTests
    {
        string folder;

        [SetUp]
        public void MakeFolder()
        {
            folder = Path.Combine(Path.GetTempPath(), "msh_save_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        static TurnController NewGame(uint seed = 1, SaveStore saves = null, MetaProgress meta = null)
        {
            var defs = TestData.Load();
            return new TurnController(new GameContext(defs, TurnController.NewGameState(defs, seed), meta ?? new MetaProgress()),
                                      null, saves);
        }

        // 빈 일정으로 마지막 턴까지 진행(피로 걱정 없이 엔딩까지 가는 가장 짧은 길)
        static void PlayToEnding(TurnController game)
        {
            while (game.Phase == TurnPhase.Planning)
            {
                while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign)
                    ScheduleSystem.AssignPenalty(game.Context, game.Plan, game.Plan.Bands.Last());
                Assert.IsNull(game.RunTurn());
            }
            Assert.AreEqual(TurnPhase.Ending, game.Phase);
        }

        static void MakeAppraiserOpen(GameContext ctx)
        {
            ctx.State.Child.Stats["appraisal"] = 40;
            ctx.State.Child.Stats["intellect"] = 30;
        }

        [Test]
        public void 기본_엔딩은_항상_열리고_손님_능력치_기본_순서로_나온다()
        {
            var game = NewGame();
            var options = EndingSystem.Evaluate(game.Context);

            CollectionAssert.AreEqual(new[] { "end_dokkaebi_friend", "end_young_appraiser", "end_default" },
                                      options.Select(o => o.Id).ToArray());
            Assert.IsTrue(options.Single(o => o.Id == "end_default").Open);
            foreach (var closed in options.Where(o => !o.Open))
                Assert.IsNotEmpty(closed.Hint, $"{closed.Id}에 힌트가 없음");
        }

        [Test]
        public void 숨김_엔딩은_열리기_전에는_목록에_없다()
        {
            var game = NewGame();
            game.Context.Defs.Endings.First(e => e.Id == "end_young_appraiser").Hidden = true;

            Assert.IsFalse(EndingSystem.Evaluate(game.Context).Any(o => o.Id == "end_young_appraiser"));
            MakeAppraiserOpen(game.Context);
            Assert.IsTrue(EndingSystem.Evaluate(game.Context).Single(o => o.Id == "end_young_appraiser").Open);
        }

        [Test]
        public void 아이의_바람은_childWish를_채운_열린_엔딩에_붙는다()
        {
            var game = NewGame();
            MakeAppraiserOpen(game.Context);
            var options = EndingSystem.Evaluate(game.Context);

            Assert.IsTrue(options.Single(o => o.Id == "end_young_appraiser").ChildWish);
            Assert.IsFalse(options.Single(o => o.Id == "end_default").ChildWish);
        }

        [Test]
        public void 고른_엔딩만_갤러리에_등록되고_닫힌_엔딩은_고를_수_없다()
        {
            var game = NewGame();
            Assert.IsNotNull(game.ChooseEnding("end_default"), "엔딩 전에 고를 수 있으면 안 됨");
            PlayToEnding(game);
            MakeAppraiserOpen(game.Context);

            Assert.IsNotNull(game.ChooseEnding("end_dokkaebi_friend"));
            Assert.AreEqual(TurnPhase.Ending, game.Phase);
            Assert.IsNull(game.ChooseEnding("end_default"));

            Assert.AreEqual(TurnPhase.Finished, game.Phase);
            CollectionAssert.AreEquivalent(new[] { "end_default" }, game.Context.Meta.EndingGallery);
            Assert.IsNotEmpty(game.Ending.Epilogue);
            Assert.IsNotEmpty(game.Ending.ParentLine);
            StringAssert.DoesNotContain("{child}", game.Ending.ParentLine);
        }

        [Test]
        public void 엔딩_직전_저장에서_불러와_다른_엔딩을_고를_수_있다()
        {
            var saves = new SaveStore(folder);
            var game = NewGame(7, saves);
            PlayToEnding(game);
            MakeAppraiserOpen(game.Context);
            Assert.IsTrue(saves.Exists(SaveStore.EndingSlot));
            // 능력치를 바꾼 상태로 다시 저장해 두고(엔딩 선택 단계의 수동 저장도 허용) 기본 엔딩을 고른다.
            Assert.IsNull(game.SaveManual(1));
            Assert.IsNull(game.ChooseEnding("end_default"));

            // 다시 시작: 다회차 기록은 파일에서, 회차 상태는 엔딩 직전 칸(수동 1)에서
            var meta = saves.LoadMeta();
            CollectionAssert.AreEquivalent(new[] { "end_default" }, meta.EndingGallery);
            var again = new TurnController(new GameContext(game.Context.Defs, saves.Load(SaveStore.ManualSlot(1)), meta), null, saves);
            Assert.AreEqual(TurnPhase.Ending, again.Phase);
            Assert.IsTrue(again.Endings().Single(o => o.Id == "end_default").InGallery);
            Assert.IsNull(again.ChooseEnding("end_young_appraiser"));

            CollectionAssert.AreEquivalent(new[] { "end_default", "end_young_appraiser" }, saves.LoadMeta().EndingGallery);
        }

        [Test]
        public void 세이브_로드_후_상태가_같고_이어서_진행한_결과도_같다()
        {
            const string plan = "morning:study afternoon:display afternoon:serve dusk:serve dusk:rest";
            var saves = new SaveStore(folder);
            var original = NewGame(42, saves);
            for (int i = 0; i < 2; i++)
            {
                Place(original, plan);
                Assert.IsNull(original.RunTurn());
            }

            // 턴 시작 자동 저장이 지금 상태와 같다.
            string now = SaveStore.Serialize(original.Context.State);
            var loadedState = saves.Load(SaveStore.AutoSlot);
            Assert.AreEqual(now, SaveStore.Serialize(loadedState));

            var loaded = new TurnController(new GameContext(original.Context.Defs, loadedState, new MetaProgress()));
            foreach (var game in new[] { original, loaded })
                while (game.Phase == TurnPhase.Planning)
                {
                    while (game.Plan.PenaltyBands.Count < game.Plan.PenaltyToAssign)
                        ScheduleSystem.AssignPenalty(game.Context, game.Plan, game.Plan.Bands.Last());
                    if (game.Plan.LockedBand == null) Place(game, "morning:study dusk:rest");
                    Assert.IsNull(game.RunTurn());
                }
            Assert.AreEqual(SaveStore.Serialize(original.Context.State), SaveStore.Serialize(loaded.Context.State));
        }

        [Test]
        public void 수동_저장은_칸_범위_안에서만_되고_칸_정보를_읽을_수_있다()
        {
            var saves = new SaveStore(folder);
            var game = NewGame(3, saves);
            game.Context.State.Profile.ChildName = "봄이";
            int slots = game.Context.Defs.Balance.Save.ManualSlots;

            Assert.IsNotNull(game.SaveManual(0));
            Assert.IsNotNull(game.SaveManual(slots + 1));
            Assert.IsNull(game.SaveManual(slots));

            var info = saves.AllSlots(slots).Single(s => s.Slot == SaveStore.ManualSlot(slots));
            Assert.IsTrue(info.Exists);
            Assert.AreEqual("봄이", info.ChildName);
            Assert.AreEqual(1, info.Turn);
            Assert.IsFalse(saves.Info(SaveStore.ManualSlot(1)).Exists);
        }

        [Test]
        public void 부모_대화는_할_말이_있는_턴에_한_번이다()
        {
            // 1턴은 talk_first(turn:1-1)가 열린다. 2턴은 조건이 맞는 이야기가 없고 공백도 짧아 열리지 않는다(규칙 3).
            var game = NewGame();
            var child = game.Context.State.Child;
            Assert.AreEqual("talk_first", game.Context.State.World.TalkTopic);
            Assert.IsNull(game.Talk("praise"));
            Assert.AreEqual(1, child.Mood);
            Assert.AreEqual(2, child.Bond);
            Assert.IsNotNull(game.Talk("listen"));

            Assert.IsNull(game.RunTurn());
            Assert.IsNull(game.Context.State.World.TalkTopic);
            Assert.IsNotNull(game.Talk("listen"));
            Assert.IsNotNull(game.Talk("unknown_kind_on_new_turn"));
        }

        [Test]
        public void 이야기_듣기는_못_연_엔딩이나_손님_힌트를_한_줄_준다()
        {
            var game = NewGame();
            string hint = null;
            game.Context.Bus.Subscribe<ParentTalked>(t => hint = t.Hint);
            Assert.IsNull(game.Talk("listen"));
            Assert.IsNotEmpty(hint);
        }

        static void Place(TurnController game, string plan)
        {
            foreach (var p in plan.Split(' '))
            {
                var pair = p.Split(':');
                ScheduleSystem.Place(game.Context, game.Plan, pair[0], pair[1]);
            }
        }
    }
}
