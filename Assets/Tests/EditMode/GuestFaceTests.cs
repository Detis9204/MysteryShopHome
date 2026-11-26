using System.Linq;
using MysteryShop.Common;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 이벤트표 speakerFace(2026-11-20): 장면의 손님 표정, 비우면 normal. 검사기는 없는 표정·speaker 없는 표정을 알린다
    public class GuestFaceTests
    {
        [Test]
        public void 프로토타입_손님_장면에_표정이_적혀_있다()
        {
            var defs = TestData.Load();
            Assert.AreEqual("smile", defs.FindEvent("ev_halmeoni_1").SpeakerFace);
            Assert.AreEqual("sad", defs.FindEvent("ev_friend_2").SpeakerFace);
            Assert.IsNull(defs.FindEvent("ev_halmeoni_2").SpeakerFace, "비우면 normal");
            foreach (var ev in defs.Events.Where(e => e.SpeakerFace != null))
                CollectionAssert.Contains(defs.Balance.Presentation.GuestFaces, ev.SpeakerFace);
        }

        [Test]
        public void 없는_손님_표정은_검사기가_알린다()
        {
            var defs = TestData.LoadWith("events", json => json.Replace("\"speakerFace\": \"sad\"", "\"speakerFace\": \"crying\""));
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] events/ev_friend_2: 없는 손님 표정 'crying'");
        }

        [Test]
        public void speaker_없이_표정만_있으면_검사기가_알린다()
        {
            var defs = TestData.Load();
            var ev = defs.Events.First(e => e.Speaker == null);
            ev.SpeakerFace = "smile";
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, $"[오류] events/{ev.Id}: speaker 없이 speakerFace만 있음");
        }
    }
}
