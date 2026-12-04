using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Presentation;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MysteryShop.Tests
{
    // 옛 게임 색감(2026-12-05, docs/08-ui.md 5-0-1, 04 204~209): 값·검사·설정·층 가르기·글자 대비, 장면 그림 이름, 복장 카드 그림
    public class RetroLookTests
    {
        [Test]
        public void 색감_값은_두_데이터_묶음에_견본_A_그대로_있다()
        {
            foreach (var defs in new[] { TestData.Load(), TestData.LoadFull() })
            {
                var g = defs.Balance.Ui.Grade;
                Assert.IsNotNull(g);
                Assert.AreEqual(0.82, g.Saturation, 1e-9);
                Assert.AreEqual("#FFE8C4", g.WarmColor);
                Assert.AreEqual(0.55, g.Warm, 1e-9);
                Assert.AreEqual(22, g.LiftLow);
                Assert.AreEqual(246, g.LiftHigh);
                Assert.AreEqual(0.95, g.Contrast, 1e-9);
                Assert.AreEqual(0.35, g.Vignette, 1e-9);
                Assert.AreEqual("#281C14", g.VignetteColor);
                Assert.AreEqual(0.10, g.Grain, 1e-9);
                Assert.AreEqual(0.15, g.UiWarm, 1e-9);
                Assert.IsEmpty(DataValidator.Validate(defs).Errors);
            }
        }

        [Test]
        public void 범위를_벗어난_색감_값은_검사기가_잡는다()
        {
            var defs = TestData.LoadFull();
            var g = defs.Balance.Ui.Grade;
            g.Saturation = 3;
            g.Grain = 1.5;
            g.LiftLow = 250;
            g.WarmColor = "warm";
            var errors = DataValidator.Validate(defs).Errors;
            CollectionAssert.Contains(errors, "[오류] balance/ui: grade.saturation·contrast가 0~2 밖");
            CollectionAssert.Contains(errors, "[오류] balance/ui: grade.warm·vignette·grain·uiWarm이 0~1 밖");
            CollectionAssert.Contains(errors, "[오류] balance/ui: grade.liftLow·liftHigh가 0 ≤ low < high ≤ 255가 아님");
            CollectionAssert.Contains(errors, "[오류] balance/ui: grade.warmColor·vignetteColor가 #RRGGBB가 아님");
        }

        [Test]
        public void 옛_게임_색감은_기본_켜짐이고_메타에_남는다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "mysteryshop_retro_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveStore(folder);
                Assert.IsTrue(store.LoadMeta().Settings.RetroColors, "새 기록은 켜짐");
                var meta = new MetaProgress();
                meta.Settings.RetroColors = false;
                store.SaveMeta(meta);
                Assert.IsFalse(store.LoadMeta().Settings.RetroColors);
                File.WriteAllText(Path.Combine(folder, "meta.json"), "{ \"Settings\": { \"ShowNumbers\": true } }");
                Assert.IsTrue(store.LoadMeta().Settings.RetroColors, "예전 meta.json에는 칸이 없어 켜짐");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 그림_이름_앞머리로_층을_가른다()
        {
            Assert.AreEqual(RetroLook.Layer.Ui, RetroLook.LayerOf("ui_btn_go_normal"));
            Assert.AreEqual(RetroLook.Layer.Ui, RetroLook.LayerOf("app_icon"));
            Assert.AreEqual(RetroLook.Layer.Ui, RetroLook.LayerOf(""));
            Assert.AreEqual(RetroLook.Layer.Scene, RetroLook.LayerOf("bg_shop_day"));
            Assert.AreEqual(RetroLook.Layer.Scene, RetroLook.LayerOf("cg_festival"));
            Assert.AreEqual(RetroLook.Layer.Scene, RetroLook.LayerOf("cut_study"));
            Assert.AreEqual(RetroLook.Layer.Figure, RetroLook.LayerOf("daughter_child_stand_work"));
            Assert.AreEqual(RetroLook.Layer.Figure, RetroLook.LayerOf("card_study"));
            Assert.AreEqual(RetroLook.Layer.Figure, RetroLook.LayerOf("prop_item_lamp"));
        }

        [Test]
        public void 셰이더는_Resources에_있어_실행_파일에_들어간다()
        {
            Assert.IsNotNull(Resources.Load<Shader>("Shaders/RetroGrade"));
        }

        [Test]
        public void UI_층_색을_곱해도_고를_수_없는_탭_글자_대비가_4_5_이상이다()
        {
            var tint = RetroLook.UiTint(TestData.LoadFull().Balance.Ui.Grade);
            Assert.Less(tint.b, 1f, "따뜻한 쪽으로 기울어야 함");
            // 탭 고를 수 없음: 글자 #6B5D53, 바탕 ui_btn_pill_disabled 가운데(AccessibilityTests와 같은 짝)
            ColorUtility.TryParseHtmlString("#6B5D53", out var text);
            var image = new Texture2D(2, 2);
            Assert.IsTrue(image.LoadImage(File.ReadAllBytes("Assets/Art/UI/ui_btn_pill_disabled.png")));
            var back = image.GetPixel(image.width / 2, image.height / 2);
            Object.DestroyImmediate(image);
            Assert.GreaterOrEqual(Contrast(text * tint, back * tint), 4.5f);
            // 본문 잉크와 종이
            ColorUtility.TryParseHtmlString("#3B302A", out var ink);
            ColorUtility.TryParseHtmlString("#FFFAF1", out var paper);
            Assert.GreaterOrEqual(Contrast(ink * tint, paper * tint), 7f);
        }

        [Test]
        public void 나이대를_뺀_장면_그림은_지금_나이대부터_찾는다()
        {
            CollectionAssert.AreEqual(new[] { "cg_ev_rain_teen", "cg_ev_rain" }, CharacterArt.SceneNames("cg_ev_rain", "teen").ToArray());
            CollectionAssert.AreEqual(new[] { "cg_ev_rain_child_child", "cg_ev_rain_child" }, CharacterArt.SceneNames("cg_ev_rain_child", "child").ToArray());
            CollectionAssert.IsEmpty(CharacterArt.SceneNames(null, "child").ToArray());
        }

        [Test]
        public void 복장_카드는_조각_그림이_없으면_그_옷의_스탠딩을_쓴다()
        {
            Assert.AreEqual("daughter_child_stand_outing_onepiece", CharacterArt.OutfitStandName("daughter_child_outfit_outing_onepiece"));
            Assert.IsNull(CharacterArt.OutfitStandName("prop_item_lamp"));
            var art = AssetDatabase.LoadAssetAtPath<CharacterArt>("Assets/Art/CharacterArt.asset");
            Assert.IsNotNull(art);
            foreach (var outfit in TestData.LoadFull().Outfits)
                Assert.IsTrue(art.Find(outfit.Image) != null || art.Find(CharacterArt.OutfitStandName(outfit.Image)) != null, outfit.Id);
        }

        static float Luminance(Color c)
        {
            float F(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * F(c.r) + 0.7152f * F(c.g) + 0.0722f * F(c.b);
        }

        static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }
    }
}
