using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 소리 자리(2026-11-28, 08 5-3, 04 184): 소리 목록은 데이터, 잘못 가리키면 검사기가 알린다
    public class SoundTests
    {
        [Test]
        public void 정식_묶음의_소리_목록이_화면과_이벤트를_가리킨다()
        {
            var defs = TestData.LoadFull();
            var sound = defs.Balance.Sound;
            Assert.IsNotNull(sound);
            Assert.AreEqual(12, sound.Cues.Count, "효과음 3 + 음악 5 + 계절 환경음 4");
            CollectionAssert.IsSubsetOf(new[] { "title", "planning", "running", "event", "festival", "ending" }, sound.Music.Keys.ToList());
            Assert.AreEqual("bell", sound.EventCues["ev_age_moving"]);
            Assert.AreEqual("bell", sound.EventCues["ev_age_leave"]);
            Assert.AreEqual(4, sound.Ambience.Count);
        }

        [Test]
        public void 소리_묶음의_잘못을_검사기가_알린다()
        {
            var defs = TestData.LoadFull();
            defs.Balance.Sound.Music["title"] = "music_none";
            defs.Balance.Sound.Music["lobby"] = "music_title";
            defs.Balance.Sound.Ambience["monsoon"] = "ambience_summer";
            defs.Balance.Sound.EventCues["ev_nothing"] = "bell";
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] balance/sound: 없는 소리 'music_none'(music)");
            CollectionAssert.Contains(errors, "[오류] balance/sound: 알 수 없는 화면 'lobby'(music)");
            CollectionAssert.Contains(errors, "[오류] balance/sound: 없는 계절 'monsoon'(ambience)");
            CollectionAssert.Contains(errors, "[오류] balance/sound: 없는 이벤트 'ev_nothing'(eventCues)");
        }

        [Test]
        public void 프로토타입은_소리_없이도_검사를_통과한다()
        {
            var defs = TestData.Load();
            Assert.IsNull(defs.Balance.Sound);
            CollectionAssert.IsEmpty(DataValidator.Validate(defs).Errors);
        }
    }
}
