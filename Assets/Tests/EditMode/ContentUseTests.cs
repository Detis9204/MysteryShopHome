using System.Linq;
using MysteryShop.Common;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 조건·효과 글을 한 줄로 쓰는 도우미(07 코드 정리 4·8)
    public class ContentUseTests
    {
        GameContext ctx;

        [SetUp]
        public void SetUp() => ctx = TestData.NewContext();

        [Test]
        public void 능력치_필요값을_읽는다()
        {
            Assert.AreEqual(120, ContentUse.StatNeed(ctx.Defs, "stat:intellect>=120", "intellect"));
            Assert.AreEqual(80, ContentUse.StatNeed(ctx.Defs, "flag:a & stat:intellect>=80", "intellect"));
            Assert.IsNull(ContentUse.StatNeed(ctx.Defs, "stat:intellect>=80", "charm"));
            Assert.IsNull(ContentUse.StatNeed(ctx.Defs, "", "intellect"));
            Assert.IsNull(ContentUse.StatNeed(ctx.Defs, null, null));
        }

        [Test]
        public void 능력치_이름으로_적어도_읽는다()
        {
            var stat = ctx.Defs.Stats.First();
            Assert.AreEqual(50, ContentUse.StatNeed(ctx.Defs, $"stat:{stat.Name}>=50", stat.Id));
        }

        [Test]
        public void 효과가_켜는_것을_조건이_보는지()
        {
            Assert.IsTrue(ContentUse.Feeds(ctx.Defs, "rep+2; flag:ev_shop_extension", "flag:ev_shop_extension"));
            Assert.IsTrue(ContentUse.Feeds(ctx.Defs, "count:count_lamp+1", "count:count_lamp>=1"));
            Assert.IsFalse(ContentUse.Feeds(ctx.Defs, "count:count_lamp+1", "count:count_clock>=1"));
            Assert.IsFalse(ContentUse.Feeds(ctx.Defs, "gauge:mood+1", "season:summer"));
            Assert.IsFalse(ContentUse.Feeds(ctx.Defs, "", ""));
        }

        [Test]
        public void 물건과_상은_제_장식에_이어진다()
        {
            foreach (var item in ctx.Defs.Items.Where(i => i.Category == "decor"))
                Assert.AreEqual(1, ctx.Defs.Decor.Count(d => ContentUse.Feeds(ctx.Defs, item.Use, d.Condition)), item.Id);
            foreach (var grade in ctx.Defs.Balance.Festival.Grades.Where(g => g.Effects.Contains("flag:")))
                Assert.AreEqual(1, ctx.Defs.Decor.Count(d => d.Kind == "trophy" && ContentUse.Feeds(ctx.Defs, grade.Effects, d.Condition)), grade.Id);
        }

        [Test]
        public void 한_줄로_묻고_적용한다()
        {
            Assert.IsFalse(ContentUse.IsMet(ctx, "flag:test_flag"));
            ContentUse.Apply(ctx, "flag:test_flag");
            Assert.IsTrue(ContentUse.IsMet(ctx, "flag:test_flag"));
        }
    }
}
