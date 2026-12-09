using System.Linq;
using MysteryShop.Definitions;
using MysteryShop.Presentation;
using NUnit.Framework;
using UnityEditor;

namespace MysteryShop.Tests
{
    // 그림 세션 1차 납품(2026-12-05): 이벤트 장면 그림 28장, 시장 선물 그림 9장, 아이콘 시트(08 4-3·4-6, 06-art.md)
    public class EventSceneArtTests
    {
        static CharacterArt LoadArt()
        {
            var art = AssetDatabase.LoadAssetAtPath<CharacterArt>("Assets/Art/CharacterArt.asset");
            Assert.IsNotNull(art);
            return art;
        }

        [Test]
        public void 이벤트_장면_그림_이름은_어느_나이대에서든_그림을_찾는다()
        {
            var art = LoadArt();
            foreach (var defs in new[] { TestData.Load(), TestData.LoadFull() })
                foreach (var ev in defs.Events.Where(e => !string.IsNullOrEmpty(e.Cg) && e.Cg.StartsWith("cg_ev_")))
                {
                    bool found = new[] { "child", "teen", "young" }
                        .Any(stage => CharacterArt.SceneNames(ev.Cg, stage).Any(name => art.Find(name) != null));
                    Assert.IsTrue(found, $"{ev.Id}: {ev.Cg}");
                }
        }

        [Test]
        public void 일차_납품_장면_그림은_정해진_이벤트에_들어갔다()
        {
            var defs = TestData.LoadFull();
            string Cg(string id) => defs.Events.First(e => e.Id == id).Cg;
            Assert.AreEqual("cg_ev_parentgift_child", Cg("ev_parents_day"));
            Assert.AreEqual("cg_ev_tired", Cg("ev_tired"), "나이 조건 없는 이벤트는 나이대를 뺀 이름(04 204)");
            Assert.AreEqual("cg_ev_advance_young", Cg("ev_school_advance"));
            Assert.AreEqual("cg_ev_festival_child", Cg("ev_festival"), "유년기 축제 그림(2026-12-09)");
            Assert.AreEqual(32, defs.Events.Count(e => e.Cg != null && e.Cg.StartsWith("cg_ev_")));   // 1차 31 + 축제 1(2026-12-09)
        }

        [Test]
        public void 시장_선물은_모두_물건_그림이_있다()
        {
            var art = LoadArt();
            foreach (var item in TestData.LoadFull().Items.Where(i => i.Id.StartsWith("gift_")))
                Assert.IsNotNull(art.Find($"prop_item_{item.Id}"), item.Id);
        }

        [Test]
        public void 효과_표시_아이콘은_능력치마다_있다()
        {
            var art = LoadArt();
            var defs = TestData.LoadFull();
            foreach (var stat in defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup))
                Assert.IsNotNull(art.Find($"ui_icon_stat_{stat.Id}@2x"), stat.Id);
            Assert.IsNotNull(art.Find("ui_icon_gauge_fatigue@2x"));
            Assert.IsNotNull(art.Find("ui_icon_gauge_money@2x"));
            Assert.IsNotNull(art.Find("ui_icon_gauge_bond@2x"), "유대(막대 능력치)는 gauge_ 이름");
        }

        // 그림 세션 2차 납품(2026-12-05): 딸의 방 배경 3장(상태 화면, AppearanceResolver.Room)
        [Test]
        public void 딸의_방_배경은_나이대마다_있다()
        {
            var art = LoadArt();
            foreach (var stage in new[] { "child", "teen", "young" })
                Assert.IsNotNull(art.Find($"bg_room_{stage}"), stage);
        }
    }
}
