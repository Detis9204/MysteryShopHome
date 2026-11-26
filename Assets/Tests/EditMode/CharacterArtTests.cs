using System;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using NUnit.Framework;
using UnityEditor;

namespace MysteryShop.Tests
{
    // 캐릭터 스탠딩 그림 연결(docs/06-art.md "게임에 넣는 스탠딩", docs/08-ui.md 4-1·4-3).
    public class CharacterArtTests
    {
        const string ArtPath = "Assets/Art/CharacterArt.asset";

        [Test]
        public void 딸_그림은_계절_옷_이름부터_찾는다()
        {
            var wardrobe = TestData.Load().Balance.Wardrobe;
            CollectionAssert.AreEqual(
                new[] { "daughter_child_stand_casual_summer", "daughter_child_stand_casual" },
                CharacterArt.DaughterNames("child", "casual", "summer", wardrobe).ToArray());
            CollectionAssert.AreEqual(
                new[] { "daughter_teen_stand_casual_winter", "daughter_teen_stand_casual" },
                CharacterArt.DaughterNames("teen", "casual", "autumn", wardrobe).ToArray());
        }

        [Test]
        public void 그림_목록에_프로토타입_캐릭터가_모두_있다()
        {
            // 장면 만들기 도구(신비한 가게 → 플레이 장면 다시 만들기)가 모은다.
            var art = AssetDatabase.LoadAssetAtPath<CharacterArt>(ArtPath);
            Assert.IsNotNull(art, ArtPath);
            var defs = TestData.Load();
            foreach (var guest in defs.Guests)
                Assert.IsNotNull(art.Guest(guest.Id), $"손님 '{guest.Id}'의 스탠딩이 없음");
            foreach (var season in defs.Balance.Prototype.Seasons)
            {
                var picture = art.Daughter("child", null, season, defs.Balance.Wardrobe);
                Assert.IsNotNull(picture, $"{season} 유년기 딸 스탠딩이 없음");
                Assert.AreEqual(2400, picture.height, "공통 캔버스 높이");
            }
            Assert.AreEqual("daughter_child_stand_casual_summer", art.Daughter("child", null, "summer", defs.Balance.Wardrobe).name);
            Assert.AreEqual("daughter_child_stand_casual_winter", art.Daughter("child", null, "spring", defs.Balance.Wardrobe).name);
            foreach (var stage in new[] { "teen", "young" })   // 2026-11-20 사춘기·청년기 계절 평상복
                foreach (var season in defs.Balance.Prototype.Seasons)
                {
                    var picture = art.Daughter(stage, null, season, defs.Balance.Wardrobe);
                    Assert.IsNotNull(picture, $"{stage} {season} 딸 스탠딩이 없음");
                    Assert.AreEqual(2400, picture.height, "공통 캔버스 높이");
                }
        }

        [Test]
        public void 선택지_창의_손님은_의뢰와_이벤트에서_정한다()
        {
            var session = new GameSession(TestData.Load(), new SaveStore(Path.Combine(Path.GetTempPath(), "msh_art_" + Guid.NewGuid().ToString("N"))));
            Assert.AreEqual("friend", session.PromptGuest(new ChoicePrompt { SourceId = "req_friend_gift" }));
            Assert.AreEqual("dokkaebi", session.PromptGuest(new ChoicePrompt { SourceId = "ev_dokkaebi_1" }));
            Assert.IsNull(session.PromptGuest(new ChoicePrompt { SourceId = "ev_birthday" }));
            Assert.IsNull(session.PromptGuest(null));
        }

        [Test]
        public void 없는_손님을_speaker로_쓰면_오류()
        {
            var defs = TestData.LoadWith("events", json => json.Replace("\"speaker\": \"friend\"", "\"speaker\": \"nobody\""));
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] events/ev_friend_1: 없는 손님 'nobody'(speaker)");
        }

        [Test]
        public void 없는_계절의_계절_옷은_오류()
        {
            var defs = TestData.LoadWith("balance", json => json.Replace("\"spring\": \"winter\"", "\"spirng\": \"winter\""));
            CollectionAssert.Contains(DataValidator.Validate(defs).Errors, "[오류] balance/wardrobe: 없는 계절 'spirng'");
        }

        [Test]
        public void 딸_스탠딩_자리는_모든_나이대에_있다()
        {
            var balance = TestData.Load().Balance;
            foreach (var stage in balance.Stages)
            {
                Assert.IsTrue(balance.Standing.Daughter.TryGetValue(stage.Id, out var place), $"'{stage.Id}' 자리가 없음");
                Assert.Greater(place.Scale, 0f);
            }
        }

        [Test]
        public void 스탠딩_자리의_나이대와_배율을_검사한다()
        {
            var defs = TestData.Load();
            var daughter = defs.Balance.Standing.Daughter;
            daughter["tean"] = daughter["teen"];
            daughter["child"].Scale = 0;
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] balance/standing: 없는 나이대 'tean'");
            CollectionAssert.Contains(errors, "[오류] balance/standing: 'child'의 배율이 0 이하");
        }

        [Test]
        public void 손님_그림은_스탠딩이_없으면_전신_base를_쓴다()
        {
            var art = UnityEngine.ScriptableObject.CreateInstance<CharacterArt>();
            var t = new UnityEngine.Texture2D(2, 2) { name = "sori_base" };
            art.Pictures.Add(t);
            Assert.AreSame(t, art.Guest("sori"));
            var stand = new UnityEngine.Texture2D(2, 2) { name = "sori_stand" };
            art.Pictures.Add(stand);
            Assert.AreSame(stand, art.Guest("sori"), "한 장짜리 스탠딩이 먼저");
        }

        [Test]
        public void 손님_표정_조각은_전신을_쓸_때만_얹는다()
        {
            var art = UnityEngine.ScriptableObject.CreateInstance<CharacterArt>();
            UnityEngine.Texture2D Tex(string name) { var t = new UnityEngine.Texture2D(2, 2); t.name = name; art.Pictures.Add(t); return t; }
            Tex("yeoro_base");
            var normal = Tex("yeoro_face_normal");
            var joy = Tex("yeoro_face_joy");
            Assert.AreSame(joy, art.GuestFace("yeoro", "joy"));
            Assert.AreSame(normal, art.GuestFace("yeoro", "shy"), "없는 표정이면 normal");
            Tex("yeoro_stand");
            Assert.IsNull(art.GuestFace("yeoro", "joy"), "한 장짜리 스탠딩에는 얹지 않음");
        }

        [Test]
        public void 한_장짜리_스탠딩_위에_표정_조각을_얹는다()
        {
            var art = UnityEngine.ScriptableObject.CreateInstance<CharacterArt>();
            UnityEngine.Texture2D Tex(string name) { var t = new UnityEngine.Texture2D(2, 2); t.name = name; return t; }
            art.Pictures.Add(Tex("daughter_child_stand_casual_spring"));
            var look = new DaughterLook();
            look.Layers.AddRange(new[] { "daughter_child_hairback", "daughter_child_body", "daughter_child_face_smile", "daughter_child_hairfront" });
            look.Stands.Add("daughter_child_stand_casual_spring");
            CollectionAssert.AreEqual(new[] { "daughter_child_stand_casual_spring" }, art.Daughter(look).Select(t => t.name).ToArray(), "표정 조각이 없으면 스탠딩만");
            art.Pictures.Add(Tex("daughter_child_face_smile"));
            CollectionAssert.AreEqual(new[] { "daughter_child_stand_casual_spring", "daughter_child_face_smile" }, art.Daughter(look).Select(t => t.name).ToArray());
        }
    }
}
