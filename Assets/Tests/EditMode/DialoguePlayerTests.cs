using MysteryShop.Presentation;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 대사 연출(2026-11-28): 한 자씩 나오고, 누르면 다 보이고, 같은 대사면 다시 그려도 이어서 나온다
    public class DialoguePlayerTests
    {
        [Test]
        public void 대사는_시간에_따라_한_자씩_나온다()
        {
            var player = new DialoguePlayer { CharsPerSecond = 10 };
            string line = "오늘은 가게 정리 도와줄까?";
            Assert.AreEqual("", player.Visible(line, 0));
            Assert.AreEqual("오늘은 ", player.Visible(line, 0.45));
            Assert.IsFalse(player.IsDone(line));
            Assert.AreEqual(line, player.Visible(line, 100));
            Assert.IsTrue(player.IsDone(line));
        }

        [Test]
        public void 누르면_다_보이고_새_대사는_처음부터()
        {
            var player = new DialoguePlayer { CharsPerSecond = 10 };
            player.Visible("첫 대사", 0);
            player.Complete("첫 대사");
            Assert.AreEqual("첫 대사", player.Visible("첫 대사", 0.1));
            Assert.AreEqual("", player.Visible("둘째 대사", 5));
        }

        [Test]
        public void 빠르기가_0이면_한꺼번에_보인다()
        {
            var player = new DialoguePlayer { CharsPerSecond = 0 };
            Assert.AreEqual("한꺼번에", player.Visible("한꺼번에", 0));
            Assert.IsTrue(player.IsDone("한꺼번에"));
        }
    }
}
