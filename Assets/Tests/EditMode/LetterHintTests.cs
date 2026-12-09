using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 딸의 편지·엔딩 힌트(규칙 9, 2026-12-09 기본안, 04 215~223)
    public class LetterHintTests
    {
        static GameContext NewCtx()
        {
            var ctx = TestData.NewContext();
            foreach (var key in ctx.State.Child.Stats.Keys.ToList()) ctx.State.Child.Stats[key] = 0;
            return ctx;
        }

        static string DefaultEnding(GameContext ctx) => ctx.Defs.Endings.First(e => string.IsNullOrWhiteSpace(e.Requires)).Id;
        static string Letter(GameContext ctx, string id) => TextVars.Apply(ctx, ctx.Defs.Events.First(e => e.Id == id).Letter);
        static string Hint(GameContext ctx, string text) => ConditionParser.Parse(text, TestData.Names(ctx)).Root.Describe(ctx);
        static ICondition Cond(GameContext ctx, string text) => ConditionParser.Parse(text, TestData.Names(ctx)).Root;

        [Test]
        public void 편지는_머리말_여는_말_기억_맺음말_순서()
        {
            var ctx = NewCtx();
            ctx.State.Child.Bond = 0;
            ctx.State.Calendar.AgeStage = "child";
            new AddMemory("ev_festival").Apply(ctx);
            var ending = ctx.Defs.Balance.Ending;

            var result = EndingSystem.Choose(ctx, DefaultEnding(ctx));
            CollectionAssert.AreEqual(new[]
            {
                TextVars.Apply(ctx, ending.LetterHead), "",
                TextVars.Apply(ctx, ending.LetterOpeners.First(o => o.Stage == "child").Text),
                Letter(ctx, "ev_festival"), "",
                TextVars.Apply(ctx, ending.LetterClosings.First(c => c.MinBond == 0).Text),
            }, result.Letter);
            StringAssert.DoesNotContain("{", string.Join("\n", result.Letter), "변수가 모두 바뀜");
        }

        [Test]
        public void 편지_문장이_빈_기억은_빠지고_그_단계의_여는_말도_빠진다()
        {
            var ctx = NewCtx();
            ctx.State.Calendar.AgeStage = "child";
            new AddMemory("ev_festival").Apply(ctx);
            ctx.Defs.Events.First(e => e.Id == "ev_festival").Letter = "";

            var result = EndingSystem.Choose(ctx, DefaultEnding(ctx));
            string opener = TextVars.Apply(ctx, ctx.Defs.Balance.Ending.LetterOpeners.First(o => o.Stage == "child").Text);
            CollectionAssert.DoesNotContain(result.Letter, opener);
            Assert.IsEmpty(result.Memories);
        }

        [Test]
        public void 맺음말은_유대가_넘은_가장_높은_줄()
        {
            var ctx = NewCtx();
            ctx.State.Child.Bond = 25;
            var result = EndingSystem.Choose(ctx, DefaultEnding(ctx));
            Assert.AreEqual(TextVars.Apply(ctx, ctx.Defs.Balance.Ending.LetterClosings.OrderByDescending(c => c.MinBond).First().Text), result.Letter.Last());
        }

        [Test]
        public void 능력치_힌트는_지금_값에_따라_세_단계()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["intellect"] = 170;
            Assert.AreEqual("지성이 조금만 더 있으면 돼요", Hint(ctx, "stat:intellect>=200"));
            ctx.State.Child.Stats["intellect"] = 120;
            Assert.AreEqual("지성이 꽤 더 필요해요", Hint(ctx, "stat:intellect>=200"));
            ctx.State.Child.Stats["intellect"] = 10;
            Assert.AreEqual("지성이 아직 한참 모자라요", Hint(ctx, "stat:intellect>=200"));
        }

        [Test]
        public void 닫힘_힌트는_가장_먼_조건부터_최대_두_개()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["intellect"] = 190;   // 거의 다 참
            ctx.State.Child.Stats["social"] = 0;        // 가장 멂
            ctx.State.Child.Stats["stamina"] = 60;      // 그다음
            var root = Cond(ctx, "stat:intellect>=200 & stat:social>=200 & stat:stamina>=200");
            string expected = Hint(ctx, "stat:social>=200") + " · " + Hint(ctx, "stat:stamina>=200");
            Assert.AreEqual(expected, HintText.Farthest(ctx, root, 2));
            Assert.AreEqual(Hint(ctx, "stat:social>=200"), HintText.Farthest(ctx, root, 1));
        }

        [Test]
        public void 숫자_자세히는_못_채운_조건의_지금_값과_필요_값()
        {
            var ctx = NewCtx();
            ctx.State.Child.Stats["intellect"] = 250;
            ctx.State.Child.Stats["social"] = 6;
            var root = Cond(ctx, "stat:intellect>=200 & stat:social>=200");
            Assert.AreEqual($"{ctx.Defs.FindStat("social").Name} 6 / 200", HintText.Progress(ctx, root));
        }

        [Test]
        public void 성향_힌트는_방향과_거리를_말한다()
        {
            var ctx = NewCtx();
            ctx.State.Child.Tendencies["extrovert"] = 0;
            var axis = ctx.Defs.Balance.Tendency.Axes.First(a => a.Id == "extrovert");
            Assert.AreEqual($"지금보다 조금 더 {axis.HighLike} 아이라면 어울려요", Hint(ctx, "tend:extrovert>=3"));
            Assert.AreEqual($"지금보다 훨씬 {axis.HighLike} 아이라면 어울려요", Hint(ctx, "tend:extrovert>=7"));
            Assert.AreEqual($"지금보다 훨씬 {axis.LowLike} 아이라면 어울려요", Hint(ctx, "tend:extrovert<=-6"));
        }

        [Test]
        public void 친밀도_힌트는_지금_단계를_붙인다()
        {
            var ctx = NewCtx();
            string name = ctx.Defs.FindGuest("halmeoni").Name;
            StringAssert.EndsWith("더 친해져요 (지금 0단계 / 3단계)", Hint(ctx, "guest:halmeoni>=3"));
            StringAssert.StartsWith(name, Hint(ctx, "guest:halmeoni>=3"));
        }

        [Test]
        public void 편지_힌트_균형값이_잘못되면_검사기가_알린다()
        {
            var defs = TestData.Load();
            defs.Events.First(e => e.Memory).Letter = "";
            defs.Balance.Hint.Levels = new System.Collections.Generic.List<HintLevel> { new HintLevel { AtLeast = 0.5, Text = "a" }, new HintLevel { AtLeast = 0.8, Text = "b" } };
            defs.Balance.Hint.MaxLines = 0;
            defs.Balance.Ending.LetterOpeners.Add(new LetterOpener { Stage = "adult", Text = "x" });
            defs.Balance.Ending.LetterClosings.Clear();
            var report = DataValidator.Validate(defs);
            Assert.IsTrue(report.Warnings.Any(w => w.Contains("편지 문장(letter)이 비어 있음")));
            CollectionAssert.Contains(report.Errors, "[오류] balance/hint: levels는 기준이 큰 것부터, 마지막 기준은 0");
            CollectionAssert.Contains(report.Errors, "[오류] balance/hint: maxLines는 1 이상");
            CollectionAssert.Contains(report.Errors, "[오류] balance/ending: 없는 나이대 'adult'(letterOpeners)");
            CollectionAssert.Contains(report.Errors, "[오류] balance/ending: letterClosings가 비어 있음");
        }

        [Test]
        public void 축제_그림은_단계마다_다르다()
        {
            var defs = TestData.Load();
            Assert.AreEqual("cg_ev_festival_child", defs.Balance.Festival.Cg["child"]);
            Assert.AreEqual("cg_festival", defs.Balance.Festival.Cg["young"]);
            defs.Balance.Festival.Cg["adult"] = "x";
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] balance/festival: 없는 나이대 'adult'(cg)");
        }
    }
}
