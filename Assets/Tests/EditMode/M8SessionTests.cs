using System;
using System.IO;
using System.Linq;
using System.Threading;
using MysteryShop.Common;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // M8-2 화면이 쓰는 진행(docs/08-ui.md 4-4~4-14): 새 게임 3단계, 이어하기, 저장 칸, 실행 연출, 선택지 표시
    public class M8SessionTests
    {
        string folder;

        [SetUp]
        public void MakeFolder() => folder = Path.Combine(Path.GetTempPath(), "msh_m8s_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        GameSession NewSession(Action<MysteryShop.Definitions.GameDefinitions> edit = null)
        {
            var defs = TestData.Load();
            edit?.Invoke(defs);
            return new GameSession(defs, new SaveStore(folder));
        }

        [Test]
        public void 새_게임_설정이_프로필에_들어가고_1년_건너뛰기는_2회차부터다()
        {
            var s = NewSession();
            s.NewGame(new NewGameSetup
            {
                Parent = "dad", ParentName = "윤정", ParentBirthSeason = "winter",
                ChildName = "봄이", ChildBirthSeason = "spring", SkipFirstYear = true,
            }, 7);
            var profile = s.Ctx.State.Profile;
            Assert.AreEqual("dad", profile.Parent);
            Assert.AreEqual("윤정", profile.ParentName);
            Assert.AreEqual("winter", profile.ParentBirthSeason);
            Assert.AreEqual("spring", profile.ChildBirthSeason);
            Assert.AreEqual(1, s.Ctx.State.Calendar.Turn, "1회차는 건너뛰지 않음");

            var again = NewSession();
            again.NewGame(new NewGameSetup { ParentBirthSeason = "fall" }, 7);   // 없는 계절은 기본값
            Assert.AreEqual("autumn", again.Ctx.State.Profile.ParentBirthSeason);
        }

        [Test]
        public void 이어하기는_가장_최근_저장을_불러오고_직접_저장만_지운다()
        {
            var s = NewSession();
            Assert.IsNotNull(s.Continue(), "저장이 없으면 이유");
            s.NewGame("mom", "하루", 3);
            Assert.IsNull(s.SaveManual(2, "메모"));
            Assert.AreEqual("manual2", s.LatestSlot().Slot, "자동 저장보다 나중");
            s.ToTitle();
            Assert.IsNull(s.Continue());
            Assert.AreEqual(Page.Planning, s.Page);

            Assert.IsNotNull(s.DeleteSlot(SaveStore.AutoSlot));
            Assert.IsNull(s.DeleteSlot("manual2"));
            Assert.IsFalse(s.Saves.Exists("manual2"));
        }

        [Test]
        public void 하루_진행은_결과_알림을_남기고_화면이_없으면_멈추지_않는다()
        {
            var s = NewSession();
            s.NewGame("mom", "하루", 3);
            s.Place("morning", "study");
            s.StartTurn();
            s.WaitTurn(p => 0);
            Assert.AreEqual(Page.Report, s.Page);
            Assert.IsTrue(s.Toasts().Any(t => t.StartsWith("공부")));
            Assert.AreEqual(1, s.Step);
            Assert.AreEqual(1, s.Steps);
        }

        [Test]
        public void 화면이_있으면_선택지_없는_이벤트에서_다음을_누를_때까지_멈춘다()
        {
            var s = NewSession(d => d.Balance.Presentation.CutSeconds = 0);
            s.NewGame("mom", "하루", 3);
            s.Interactive = true;
            for (int i = 0; i < 2; i++)
            {
                s.Place("morning", "rest");
                s.StartTurn();
                RunUntilDone(s, null);
                s.AfterReport();
            }
            // 3턴(가을) = 부모 생일(선택지 없음, 강제)
            s.Place("morning", "rest");
            s.StartTurn();
            var paused = new System.Collections.Generic.List<string>();
            RunUntilDone(s, id => paused.Add(id));
            Assert.AreEqual("ev_parent_birthday", paused.First(id => id != "festival"));
            CollectionAssert.Contains(paused, "festival", "가을 축제 결과 장면에서도 멈춤");
        }

        // 선택지는 첫 번째로, 이야기 멈춤은 기록하고 넘긴다.
        static void RunUntilDone(GameSession s, Action<string> onStory)
        {
            var deadline = DateTime.Now.AddSeconds(10);
            while (s.Running)
            {
                if (s.PendingPrompt != null) s.Answer(0);
                if (s.StoryEvent != null)
                {
                    onStory?.Invoke(s.StoryEvent);
                    s.ContinueStory();
                }
                if (s.Festival != null)   // 축제 결과 장면(08 4-5-1)도 ‘다음’을 누를 때까지 멈춘다
                {
                    onStory?.Invoke("festival");
                    s.ContinueStory();
                }
                if (DateTime.Now > deadline) Assert.Fail("턴이 끝나지 않음");
                Thread.Sleep(1);
            }
            s.Update();
        }

        [Test]
        public void 선택지는_표시용_능력치와_조건을_함께_넘긴다()
        {
            var ctx = TestData.NewContext();
            var request = ctx.Defs.Requests.First(r => r.Id == "req_friend_gift");
            ChoicePrompt seen = null;
            ChoiceRunner.Present(ctx, new Capture(p => seen = p), request.Id, request.Lines, request.Choices);
            Assert.AreEqual("social", seen.Options[0].Tag);
            Assert.AreEqual("stat:social>=20", seen.Options[0].Condition);
            Assert.IsFalse(seen.Options[0].Available);
            Assert.IsNull(seen.Options[1].Tag);
        }

        class Capture : IDecisionMaker
        {
            readonly Action<ChoicePrompt> got;
            public Capture(Action<ChoicePrompt> got) { this.got = got; }
            public int Choose(ChoicePrompt prompt) { got(prompt); return 1; }
        }
    }
}
