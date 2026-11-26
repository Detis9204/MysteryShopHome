using System;
using System.IO;
using System.Linq;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M5: 화면이 부르는 진행 담당(GameSession)만으로 1회차를 완주한다. 화면 버튼 하나가 메서드 호출 하나다.
    public class GameSessionTests
    {
        string folder;

        [SetUp]
        public void MakeFolder() => folder = Path.Combine(Path.GetTempPath(), "msh_session_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        GameSession NewSession() => new GameSession(TestData.Load(), new SaveStore(folder));

        // 버튼으로 할 수 있는 만큼 일정을 채운다: 대화 → AP 감소 배정 → 의뢰가 있으면 맡기기 → 남는 칸은 가게 일·쉬기
        static void PlanLikeAPlayer(GameSession s)
        {
            s.Talk("listen");
            var plan = s.Plan;
            foreach (var band in plan.Bands.AsEnumerable().Reverse())
                while (plan.PenaltyBands.Count < plan.PenaltyToAssign && s.AssignPenalty(band) == null) { }
            var free = s.FreeRequests("delegate");
            if (free.Count > 0) s.Place("dusk", "delegate", free[0].RequestId);
            foreach (var band in plan.Bands)
                foreach (var id in new[] { "serve", "display", "rest" })
                    while (s.ActivitiesFor(band).Any(a => a.Id == id) && s.Place(band, id) == null) { }
        }

        [Test]
        public void 새_게임부터_엔딩_선택과_갤러리까지_완주한다()
        {
            var s = NewSession();
            Assert.AreEqual(Page.Title, s.Page);
            s.NewGame("dad", "봄이", 5);
            Assert.AreEqual(Page.Planning, s.Page);
            Assert.AreEqual("봄이", s.Ctx.State.Profile.ChildName);

            int prompts = 0;
            while (s.Page == Page.Planning)
            {
                PlanLikeAPlayer(s);
                s.StartTurn();
                Assert.AreEqual(Page.Running, s.Page, s.Notice);
                // 선택지가 나오면 마지막으로 고를 수 있는 것을 누른다(첫 번째만 고르지 않는지 확인).
                s.WaitTurn(p => { prompts++; return p.Options.FindLastIndex(o => o.Available); });
                Assert.AreEqual(Page.Report, s.Page);
                Assert.IsNotEmpty(s.LogSnapshot());
                Assert.IsFalse(s.LogSnapshot().Any(l => l.StartsWith("[오류]") || l.StartsWith("[진행 불가]")),
                               string.Join("\n", s.LogSnapshot()));
                s.AfterReport();
            }
            Assert.Greater(prompts, 0, "선택지가 한 번도 나오지 않음");
            Assert.AreEqual(Page.Ending, s.Page);

            var open = s.EndingOptions().First(o => o.Open);
            Assert.IsNull(s.ChooseEnding(open.Id));
            Assert.AreEqual(Page.Retrospective, s.Page);
            StringAssert.Contains("봄이", s.EndingResult.ParentLine);

            s.Page = Page.Gallery;
            Assert.IsTrue(s.Gallery().Single(g => g.def.Id == open.Id).seen);

            // 다른 엔딩을 보려면 엔딩 직전 저장을 불러온다.
            s.ToTitle();
            Assert.IsNull(s.Load(SaveStore.EndingSlot));
            Assert.AreEqual(Page.Ending, s.Page);
            Assert.IsTrue(s.EndingOptions().Single(o => o.Id == open.Id).InGallery);
        }

        [Test]
        public void 수동_저장한_칸을_불러오면_그_턴의_일정_짜기로_돌아간다()
        {
            var s = NewSession();
            s.NewGame("mom", "", 9);
            Assert.AreEqual("하루", s.Ctx.State.Profile.ChildName);
            PlanLikeAPlayer(s);
            s.StartTurn();
            s.WaitTurn(p => p.Options.FindIndex(o => o.Available));
            s.AfterReport();

            Assert.IsNull(s.SaveManual(3));
            string saved = SaveStore.Serialize(s.Ctx.State);
            PlanLikeAPlayer(s);
            s.StartTurn();
            s.WaitTurn(p => 0);

            Assert.IsNull(s.Load(SaveStore.ManualSlot(3)));
            Assert.AreEqual(Page.Planning, s.Page);
            Assert.AreEqual(saved, SaveStore.Serialize(s.Ctx.State));
            Assert.IsNotNull(s.Load(SaveStore.ManualSlot(4)), "빈 칸은 불러올 수 없어야 함");
        }

        [Test]
        public void 일정이_미완성이면_턴을_시작하지_않고_이유를_보여준다()
        {
            var s = NewSession();
            s.NewGame("mom", "하루", 1);
            s.Plan.PenaltyToAssign = 1;   // 피로 때문에 AP를 빼야 하는 턴을 흉내 낸다
            s.StartTurn();
            Assert.AreEqual(Page.Planning, s.Page);
            StringAssert.Contains("시간대", s.Notice);
        }
    }
}
