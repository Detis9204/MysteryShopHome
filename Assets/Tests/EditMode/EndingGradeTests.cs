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
    // 규칙 9-2 엔딩 등급(2026-11-26): 중심 능력치로 1~3단계, 단계별 엔딩 한 줄, 다회차 기록에 가장 높은 등급
    public class EndingGradeTests
    {
        static GameContext NewCtx(MetaProgress meta = null)
        {
            var defs = TestData.Load();
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, 5), meta ?? new MetaProgress());
            // 기본 엔딩에 등급을 붙여 확인한다(프로토타입 데이터에는 등급이 없음)
            var ending = defs.Endings.Single(e => e.Id == "end_default");
            ending.Grade = new EndingGradeDef { By = "stat:social", Steps = new List<int> { 100, 200 } };
            ending.EpilogueByGrade = new List<List<string>> { new List<string> { "하나" }, new List<string> { "둘" }, new List<string> { "셋" } };
            return ctx;
        }

        static EndingDef Default(GameContext ctx) => ctx.Defs.Endings.Single(e => e.Id == "end_default");

        [Test]
        public void 등급이_없는_엔딩은_언제나_1단계다()
        {
            var ctx = new GameContext(TestData.Load(), TurnController.NewGameState(TestData.Load(), 5), new MetaProgress());
            ctx.State.Child.Stats["social"] = 500;
            foreach (var e in ctx.Defs.Endings) Assert.AreEqual(1, EndingSystem.Grade(ctx, e), e.Id);
            Assert.AreEqual(Default(ctx).Epilogue, EndingSystem.EpilogueFor(Default(ctx), 2), "epilogueByGrade가 없으면 epilogue");
        }

        [Test]
        public void 점수가_기준을_넘을수록_등급이_오르고_문장이_바뀐다()
        {
            var ctx = NewCtx();
            var ending = Default(ctx);
            foreach (var (score, grade) in new[] { (0, 1), (99, 1), (100, 2), (199, 2), (200, 3), (500, 3) })
            {
                ctx.State.Child.Stats["social"] = score;
                Assert.AreEqual(grade, EndingSystem.Grade(ctx, ending), $"사교 {score}");
            }
            CollectionAssert.AreEqual(new[] { "셋" }, EndingSystem.EpilogueFor(ending, 3));
            Assert.AreEqual(3, EndingSystem.Evaluate(ctx).Single(o => o.Id == "end_default").Grade, "진로 상담 미리 보기");
        }

        [Test]
        public void 게이지로도_등급을_정한다()
        {
            var ctx = NewCtx();
            Default(ctx).Grade = new EndingGradeDef { By = "gauge:bond", Steps = new List<int> { 50, 80 } };
            ctx.State.Child.Bond = 60;
            Assert.AreEqual(2, EndingSystem.Grade(ctx, Default(ctx)));
        }

        [Test]
        public void 고르면_가장_높은_등급만_남고_회차_기록에도_남는다()
        {
            var ctx = NewCtx();
            int published = 0;
            ctx.Bus.Subscribe<EndingChosen>(e => published = e.Grade);
            ctx.State.Child.Stats["social"] = 250;
            var result = EndingSystem.Choose(ctx, "end_default");
            Assert.AreEqual(3, result.Grade);
            CollectionAssert.AreEqual(new[] { "셋" }, result.Epilogue);
            Assert.AreEqual(3, published);
            Assert.AreEqual(3, ctx.Meta.EndingGrades["end_default"]);
            Assert.AreEqual(3, ctx.Meta.RunRecords.Last().Grade);

            // 다음 회차에 낮은 등급으로 골라도 가장 높은 등급은 그대로
            var next = NewCtx(ctx.Meta);
            next.State.Child.Stats["social"] = 0;
            Assert.AreEqual(1, EndingSystem.Choose(next, "end_default").Grade);
            Assert.AreEqual(3, EndingSystem.BestGrade(next.Meta, "end_default"));
            Assert.AreEqual(1, next.Meta.RunRecords.Last().Grade);
        }

        [Test]
        public void 예전_기록의_본_엔딩은_1단계이고_못_본_엔딩은_0이다()
        {
            var meta = new MetaProgress();
            meta.EndingGallery.Add("end_default");
            meta.EndingGrades = null;   // 예전 meta.json
            Assert.AreEqual(1, EndingSystem.BestGrade(meta, "end_default"));
            Assert.AreEqual(0, EndingSystem.BestGrade(meta, "end_dokkaebi_friend"));
        }

        [Test]
        public void 가장_높은_등급은_다회차_파일에_저장된다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_grade_" + Guid.NewGuid().ToString("N"));
            try
            {
                var saves = new SaveStore(folder);
                var meta = new MetaProgress();
                meta.EndingGallery.Add("end_default");
                meta.EndingGrades["end_default"] = 2;
                saves.SaveMeta(meta);
                Assert.AreEqual(2, saves.LoadMeta().EndingGrades["end_default"]);
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        [Test]
        public void 등급이_잘못되면_검사기가_알린다()
        {
            var defs = TestData.Load();
            var ending = defs.Endings.Single(e => e.Id == "end_default");
            ending.Grade = new EndingGradeDef { By = "stat:dance", Steps = new List<int> { 200, 100 } };
            ending.EpilogueByGrade = new List<List<string>> { new List<string> { "하나" } };
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] endings/end_default: grade.by 'stat:dance'가 성장 능력치도 관리 게이지도 아님");
            CollectionAssert.Contains(errors, "[오류] endings/end_default: grade.steps는 오름차순 2개여야 함");
            CollectionAssert.Contains(errors, "[오류] endings/end_default: epilogueByGrade는 3단계여야 함");
        }

        [Test]
        public void 정식_묶음의_엔딩은_모두_등급과_3단계_문장이_있다()
        {
            var defs = TestData.LoadFull();
            foreach (var e in defs.Endings)
            {
                Assert.IsNotNull(e.Grade, e.Id);
                Assert.AreEqual(3, e.EpilogueByGrade.Count, e.Id);
                CollectionAssert.AreEqual(e.Epilogue, e.EpilogueByGrade[1], "2단계는 확정된 엔딩 한 줄: " + e.Id);
            }
        }
    }
}
