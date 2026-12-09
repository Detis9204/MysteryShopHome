using MysteryShop.Common;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    public class ConditionTests
    {
        GameContext ctx;

        [SetUp]
        public void SetUp() => ctx = TestData.NewContext();

        bool Met(string text)
        {
            var parsed = ConditionParser.Parse(text, TestData.Names(ctx));
            Assert.IsEmpty(parsed.Errors, text);
            return parsed.Root.IsMet(ctx);
        }

        void AssertError(string text, string expected)
        {
            var parsed = ConditionParser.Parse(text, TestData.Names(ctx));
            CollectionAssert.Contains(parsed.Errors, expected);
        }

        [TestCase("")]
        [TestCase("   ")]
        public void 빈_조건은_항상_참(string text) => Assert.IsTrue(Met(text));

        [Test]
        public void 능력치_이상_이하()
        {
            ctx.State.Child.Stats["intellect"] = 200;
            Assert.IsTrue(Met("stat:intellect>=200"));
            Assert.IsFalse(Met("stat:intellect>=201"));
            Assert.IsTrue(Met("stat:intellect<=200"));
            Assert.IsFalse(Met("stat:intellect<=199"));
        }

        [Test]
        public void 한글_표시_이름은_id로_통일된다()
        {
            ctx.State.Child.Stats["intellect"] = 10;
            ctx.State.Child.Mood = 2;
            Assert.IsTrue(Met("stat:지성>=10"));
            Assert.IsTrue(Met("gauge:기분>=2"));
            var parsed = ConditionParser.Parse("stat:지성>=10", TestData.Names(ctx));
            Assert.AreEqual("intellect", parsed.Atoms[0].Target);
        }

        [Test]
        public void 최고_능력치는_성장_능력치끼리_비교하고_동률도_참()
        {
            ctx.State.Child.Stats["appraisal"] = 30;
            ctx.State.Child.Stats["intellect"] = 30;
            ctx.State.Child.Stats["social"] = 10;
            ctx.State.Child.Fatigue = 90;
            Assert.IsTrue(Met("top:appraisal"));
            Assert.IsTrue(Met("top:intellect"));
            Assert.IsFalse(Met("top:social"));
        }

        [Test]
        public void 게이지와_성향()
        {
            ctx.State.Child.Fatigue = 80;
            ctx.State.Child.Bond = 5;
            ctx.State.Child.Tendencies["extrovert"] = 5;
            Assert.IsTrue(Met("gauge:fatigue>=80"));
            Assert.IsTrue(Met("gauge:bond<=5"));
            Assert.IsTrue(Met("tend:extrovert>=5"));
            Assert.IsFalse(Met("tend:extrovert<=4"));
        }

        [Test]
        public void 연령_턴_계절()
        {
            ctx.State.Calendar.AgeStage = "teen";
            ctx.State.Calendar.Turn = 17;
            ctx.State.Calendar.Season = "autumn";
            Assert.IsTrue(Met("age:teen"));
            Assert.IsFalse(Met("age:child"));
            Assert.IsTrue(Met("turn:17-28"));
            Assert.IsFalse(Met("turn:18-28"));
            Assert.IsTrue(Met("season:autumn"));
            Assert.IsFalse(Met("season:spring"));
        }

        [Test]
        public void 플래그_누적_숙련()
        {
            ctx.State.Flags.Add("ev_x_seen");
            ctx.State.Counters["shop"] = 10;
            ctx.State.Child.Mastery["display"] = 2;
            Assert.IsTrue(Met("flag:ev_x_seen"));
            Assert.IsFalse(Met("flag:ev_y_seen"));
            Assert.IsTrue(Met("count:shop>=10"));
            Assert.IsFalse(Met("count:shop>=11"));
            Assert.IsTrue(Met("mastery:display>=2"));
            Assert.IsFalse(Met("mastery:display>=3"));
        }

        [Test]
        public void 한_번도_안_한_활동의_숙련은_1단계()
        {
            Assert.IsTrue(Met("mastery:study>=1"));
            Assert.IsFalse(Met("mastery:study>=2"));
        }

        [Test]
        public void 친밀도는_포인트가_아니라_단계로_비교한다()
        {
            ctx.State.GuestRelations["dokkaebi"] = 2;
            Assert.IsFalse(Met("guest:dokkaebi>=1"));
            ctx.State.GuestRelations["dokkaebi"] = 3;
            Assert.IsTrue(Met("guest:dokkaebi>=1"));
            ctx.State.GuestRelations["dokkaebi"] = 7;
            Assert.IsTrue(Met("guest:dokkaebi>=2"));
        }

        [Test]
        public void 평판도_단계로_비교한다()
        {
            ctx.State.Shop.ReputationPoints = 4;
            Assert.IsFalse(Met("rep>=1"));
            ctx.State.Shop.ReputationPoints = 5;
            Assert.IsTrue(Met("rep>=1"));
        }

        [TestCase(1, "good")]
        [TestCase(2, "good")]
        [TestCase(0, "normal")]
        [TestCase(-1, "low")]
        [TestCase(-2, "low")]
        public void 기분_단계(int mood, string stage)
        {
            ctx.State.Child.Mood = mood;
            Assert.IsTrue(Met($"mood:{stage}"));
        }

        [Test]
        public void 특성_돈_다회차()
        {
            ctx.State.Child.Traits.Add("regular_darling");
            ctx.State.Wallet.Money = 50;
            ctx.Meta.EndingGallery.Add("end_default");
            Assert.IsTrue(Met("trait:regular_darling"));
            Assert.IsTrue(Met("money>=50"));
            Assert.IsFalse(Met("money>=51"));
            Assert.IsTrue(Met("meta:end_default"));
            Assert.IsFalse(Met("meta:end_young_appraiser"));
        }

        [Test]
        public void 확률_0과_100은_확정이고_시드가_같으면_결과가_같다()
        {
            ctx.State.RngState = 12345;
            Assert.IsFalse(Met("chance:0"));
            Assert.IsTrue(Met("chance:100"));

            var first = new GameState { RngState = 777 };
            var second = new GameState { RngState = 777 };
            for (int i = 0; i < 100; i++)
                Assert.AreEqual(GameRandom.Roll(first, 40), GameRandom.Roll(second, 40));
        }

        [Test]
        public void 우선순위는_부정_그리고_또는_순서()
        {
            // a | b & c 는 a | (b & c) 로 읽힌다.
            ctx.State.Flags.Add("ev_a");
            Assert.IsTrue(Met("flag:ev_a | flag:ev_b & flag:ev_c"));
            Assert.IsFalse(Met("(flag:ev_a | flag:ev_b) & flag:ev_c"));
            // !a & b 는 (!a) & b 로 읽힌다.
            ctx.State.Flags.Clear();
            ctx.State.Flags.Add("ev_b");
            Assert.IsTrue(Met("!flag:ev_a & flag:ev_b"));
            Assert.IsFalse(Met("!(flag:ev_b & flag:ev_c) & flag:ev_c"));
            Assert.IsTrue(Met("!!flag:ev_b"));
        }

        [Test]
        public void 문서의_조건_예시()
        {
            const string text = "stat:appraisal>=120 & (guest:dokkaebi>=2 | trait:regular_darling) & !flag:ev_dokkaebi_3_seen";
            ctx.State.Child.Stats["appraisal"] = 120;
            Assert.IsFalse(Met(text));
            ctx.State.Child.Traits.Add("regular_darling");
            Assert.IsTrue(Met(text));
            ctx.State.Flags.Add("ev_dokkaebi_3_seen");
            Assert.IsFalse(Met(text));
        }

        [TestCase("stat:intellect>200", "알 수 없는 조건 'stat:intellect>200'")]
        [TestCase("wrong:thing", "알 수 없는 조건 'wrong:thing'")]
        [TestCase("age:baby", "알 수 없는 조건 'age:baby'")]
        [TestCase("flag:ev_a flag:ev_b", "알 수 없는 조건 'flag:ev_a flag:ev_b'")]
        [TestCase("(flag:ev_a", "괄호가 맞지 않음: (flag:ev_a")]
        [TestCase("flag:ev_a)", "괄호가 맞지 않음: flag:ev_a)")]
        [TestCase("& flag:ev_a", "연산자 위치 오류: & flag:ev_a")]
        [TestCase("flag:ev_a & & flag:ev_b", "연산자 위치 오류: flag:ev_a & & flag:ev_b")]
        [TestCase("flag:ev_a |", "연산자 위치 오류: flag:ev_a |")]
        [TestCase("flag:ev_a (flag:ev_b)", "연산자 위치 오류: flag:ev_a (flag:ev_b)")]
        [TestCase("()", "연산자 위치 오류: ()")]
        public void 문법_오류를_보고한다(string text, string expected) => AssertError(text, expected);

        [Test]
        public void 힌트_문구()
        {
            string Hint(string text) => ConditionParser.Parse(text, TestData.Names(ctx)).Root.Describe(ctx);

            ctx.State.Child.Stats["intellect"] = 0;
            ctx.State.Child.Stats["social"] = 0;
            Assert.AreEqual("지성이 아직 한참 모자라요", Hint("stat:intellect>=200"));   // 지금÷필요 단계(hint.levels)
            Assert.AreEqual("사교가 아직 한참 모자라요", Hint("stat:social>=200"));
            Assert.AreEqual("가을에 열려요", Hint("season:autumn"));
            Assert.AreEqual("사춘기가 되면 열려요", Hint("age:teen"));
            // Not, Chance, MoneyAtLeast는 힌트에서 제외한다.
            Assert.AreEqual("", Hint("!flag:ev_a"));
            Assert.AreEqual("", Hint("chance:30"));
            Assert.AreEqual("", Hint("money>=50"));
            // 묶음은 못 채운 첫 조건의 문구를 쓴다.
            ctx.State.Child.Stats["intellect"] = 200;
            Assert.AreEqual("사교가 아직 한참 모자라요", Hint("stat:intellect>=200 & stat:social>=200"));
        }
    }
}
