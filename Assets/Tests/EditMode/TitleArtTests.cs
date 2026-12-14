using System.Collections.Generic;
using System.IO;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 타이틀 그림 돌려쓰기(04 236): 켤 때마다 하나, 바로 전 그림은 빼고, 예전 meta.json에서도 돌아감
    public class TitleArtTests
    {
        static readonly List<string> Four = new List<string> { "cg_title_front", "cg_title_counter", "cg_title_night", "cg_title_snow" };

        [Test]
        public void 바로_전_그림은_고르지_않는다()
        {
            var random = new System.Random(1);
            string last = null;
            var seen = new HashSet<string>();
            for (int i = 0; i < 200; i++)
            {
                var pick = TitleArtPicker.Pick(Four, last, random);
                Assert.AreNotEqual(last, pick, $"{i}번째에 같은 그림이 연달아 나옴");
                Assert.Contains(pick, Four);
                seen.Add(pick);
                last = pick;
            }
            Assert.AreEqual(4, seen.Count, "200번이면 네 장이 다 나와야 함");
        }

        [Test]
        public void 한_장이면_그_그림_비었으면_null()
        {
            var random = new System.Random(1);
            Assert.AreEqual("a", TitleArtPicker.Pick(new List<string> { "a" }, "a", random));
            Assert.IsNull(TitleArtPicker.Pick(new List<string>(), null, random));
            Assert.IsNull(TitleArtPicker.Pick(null, "a", random));
        }

        [Test]
        public void 켤_때마다_고른_그림을_메타에_남기고_다음엔_빼고_고른다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "mysteryshop_title_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var defs = TestData.Load();
                defs.Balance.Title = new MysteryShop.Definitions.TitleBalance { Arts = new List<string>(Four) };
                string last = null;
                for (int i = 0; i < 20; i++)
                {
                    var session = new GameSession(defs, new SaveStore(folder)) { TitleRandom = new System.Random(i) };
                    var art = session.TitleArt;
                    Assert.AreNotEqual(last, art, $"{i}번째 켜기");
                    Assert.AreEqual(art, session.TitleArt, "한 번 켠 동안은 같은 그림");
                    Assert.AreEqual(art, new SaveStore(folder).LoadMeta().LastTitleArt);
                    last = art;
                }
                File.WriteAllText(Path.Combine(folder, "meta.json"), "{ \"Settings\": { \"ShowNumbers\": true } }");
                Assert.IsNull(new SaveStore(folder).LoadMeta().LastTitleArt, "예전 meta.json에는 칸이 없어 null");
                Assert.Contains(new GameSession(defs, new SaveStore(folder)).TitleArt, Four);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 데이터의_타이틀_그림은_네_장이다()
        {
            CollectionAssert.AreEqual(Four, TestData.Load().Balance.Title.Arts);
        }
    }
}
