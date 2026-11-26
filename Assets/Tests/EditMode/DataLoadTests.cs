using MysteryShop.Common;
using MysteryShop.Definitions;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    public class DataLoadTests
    {
        [Test]
        public void 프로토타입_데이터_전체를_오류_0으로_읽는다()
        {
            var defs = TestData.Load();
            var report = DataValidator.Validate(defs);

            CollectionAssert.IsEmpty(report.Errors);
            CollectionAssert.IsEmpty(report.Warnings);
            Assert.AreEqual(6, defs.Stats.Count);
            Assert.AreEqual(11, defs.Activities.Count);   // +바깥 아르바이트 ‘시장 일손’(2026-11-20)
            Assert.AreEqual(3, defs.Guests.Count);
            Assert.AreEqual(3, defs.Requests.Count);
            Assert.AreEqual(24, defs.Events.Count);   // +진학 상담(2026-11-24)
            Assert.AreEqual(13, defs.Decor.Count);   // +가게 증축(2026-11-24)
            Assert.AreEqual(5, defs.Perks.Count);    // 시작 혜택(2026-11-20, 규칙 11)
            Assert.AreEqual(6, defs.Outfits.Count);
            Assert.AreEqual(6, defs.Bubbles.Count);
            Assert.AreEqual(4, defs.Seasons.Count);
            Assert.AreEqual(3, defs.Endings.Count);
        }

        [Test]
        public void 빠진_열은_로드_오류()
        {
            Assert.Throws<DataLoadException>(() =>
                TestData.LoadWith("guests", json => json.Replace("\"weight\": 3,", "")));
        }

        [Test]
        public void 오타_난_열은_로드_오류()
        {
            Assert.Throws<DataLoadException>(() =>
                TestData.LoadWith("guests", json => json.Replace("\"weight\": 3", "\"weight\": 3, \"wieght\": 3")));
        }

        static ValidationReport ValidateWith(string table, string from, string to)
        {
            var defs = TestData.LoadWith(table, json =>
            {
                Assert.IsTrue(json.Contains(from), $"{table}에 '{from}'이 없음");
                return json.Replace(from, to);
            });
            return DataValidator.Validate(defs);
        }

        [Test]
        public void 알_수_없는_조건_타입()
        {
            var report = ValidateWith("guests", "\"visit\": \"count:shop>=2\"", "\"visit\": \"wrong:x\"");
            CollectionAssert.Contains(report.Errors, "[오류] guests/dokkaebi: 알 수 없는 조건 'wrong:x'");
        }

        [Test]
        public void 알_수_없는_효과_타입()
        {
            var report = ValidateWith("items", "\"use\": \"gauge:mood+1\"", "\"use\": \"wrong+1\"");
            CollectionAssert.Contains(report.Errors, "[오류] items/gift_candy: 알 수 없는 효과 'wrong+1'");
        }

        [Test]
        public void 없는_id_참조()
        {
            var report = ValidateWith("guests", "\"likes\": \"gift_tea\"", "\"likes\": \"no_item\"");
            CollectionAssert.Contains(report.Errors, "[오류] guests/halmeoni: 없는 선물 'no_item'");

            report = ValidateWith("requests", "stat:appraisal>=20", "stat:nothing>=20");
            CollectionAssert.Contains(report.Errors, "[오류] requests/req_halmeoni_teacup/선택지1: 없는 stat id 'nothing'");

            report = ValidateWith("items", "\"use\": \"gauge:mood+1\"", "\"use\": \"queue:ev_none\"");
            CollectionAssert.Contains(report.Errors, "[오류] items/gift_candy: 없는 event id 'ev_none'");
        }

        [Test]
        public void 부_능력치는_주_능력치와_따로_범위를_읽는다()
        {
            var study = TestData.Load().FindActivity("study");
            Assert.AreEqual("appraisal", study.Secondary.Stat);
            Assert.AreEqual(2, study.Secondary.Min);
            Assert.AreEqual(4, study.Secondary.Max);
            Assert.IsNull(TestData.Load().FindActivity("rest").Secondary);
        }

        [Test]
        public void 부_능력치의_최소가_최대보다_크면_오류()
        {
            var report = ValidateWith("activities", "\"max\": 4", "\"max\": 0");
            CollectionAssert.Contains(report.Errors, "[오류] activities/study: 부 능력치 범위가 잘못됨(최소 2, 최대 0)");
        }

        [Test]
        public void 활동_id와_분류_이름이_겹치면_오류()
        {
            var report = ValidateWith("activities", "\"category\": \"relax\"", "\"category\": \"rest\"");
            CollectionAssert.Contains(report.Errors, "[오류] activities/rest: 활동 id 'rest'가 분류 이름과 겹침");
        }

        [Test]
        public void 시간대_검사()
        {
            var report = ValidateWith("activities", "\"dusk\"", "\"night\"");
            CollectionAssert.Contains(report.Errors, "[오류] activities/display: 알 수 없는 시간대 'night'");

            report = ValidateWith("activities", "\"ap\": 2,", "\"ap\": 3,");
            CollectionAssert.Contains(report.Errors, "[오류] activities/study: AP 3가 넣을 수 있는 시간대의 유년기 한도보다 큼");

            var defs = TestData.LoadWith("activities", json =>
                System.Text.RegularExpressions.Regex.Replace(json, "\"bands\": \\[[^\\]]*\\]", "\"bands\": []"));
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] activities/rest: 넣을 수 있는 시간대(bands)가 비어 있음");
        }

        [Test]
        public void 접두어_없는_플래그()
        {
            var report = ValidateWith("items", "\"use\": \"gauge:mood+1\"", "\"use\": \"flag:badflag\"");
            CollectionAssert.Contains(report.Errors, "[오류] items/gift_candy: 플래그 접두어 없음 'badflag'");
        }

        [Test]
        public void id_중복()
        {
            var report = ValidateWith("guests", "\"id\": \"friend\"", "\"id\": \"halmeoni\"");
            CollectionAssert.Contains(report.Errors, "[오류] guests: id 중복 'halmeoni'");
        }

        [Test]
        public void 기본_엔딩은_정확히_1개()
        {
            var report = ValidateWith("endings", "\"requires\": \"guest:dokkaebi>=2\"", "\"requires\": \"\"");
            CollectionAssert.Contains(report.Errors, "[오류] endings: 조건 없는 기본 엔딩이 2개(정확히 1개여야 함)");
        }

        [Test]
        public void 설정하는_곳_없는_플래그는_경고()
        {
            var report = ValidateWith("guests", "\"visit\": \"count:shop>=2\"", "\"visit\": \"flag:ch_never_set\"");
            CollectionAssert.IsEmpty(report.Errors);
            CollectionAssert.Contains(report.Warnings,
                "[경고] guests/dokkaebi: 플래그 'ch_never_set'를 설정하는 곳이 없음(영원히 열리지 않을 수 있음)");
        }

        [Test]
        public void 어느_장소에도_연결되지_않은_활동_중_이벤트는_경고()
        {
            var report = ValidateWith("locations", "\"ev_park_cat\"", "");
            CollectionAssert.Contains(report.Warnings,
                "[경고] events/ev_park_cat: 활동 중 이벤트인데 어느 장소에도 연결되지 않음");
        }

        [Test]
        public void 밸런스의_조건_효과_문자열도_확인한다()
        {
            var report = ValidateWith("balance", "\"gauge:bond+3\"", "\"bond+3\"");
            CollectionAssert.Contains(report.Errors, "[오류] balance/fatigue.collapseEffects: 알 수 없는 효과 'bond+3'");
        }
    }
}
