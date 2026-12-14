using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MysteryShop.Presentation;
using MysteryShop.Presentation.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace MysteryShop.Tests
{
    // 그림 버튼(docs/08-ui.md 5-1): 바탕 그림 + 아이콘 그림 + 글자, 세 겹. 글자는 그림에 넣지 않는다.
    public class UiButtonTests
    {
        static readonly string[] IconNames = { "talk", "status", "dex", "market", "archive", "save", "settings" };

        [Test]
        public void 그림_버튼은_바탕_아이콘_글자가_따로다()
        {
            var icon = new Texture2D(4, 4);
            var button = Ui.ArtButton("icon", "이야기", icon, null);
            Assert.IsTrue(button.ClassListContains("art-button"));
            Assert.IsTrue(button.ClassListContains("art-button-icon"));
            Assert.AreEqual("", button.text, "글자는 버튼 자체가 아니라 따로 둔 글자 칸에");
            var children = button.Children().ToList();
            Assert.AreEqual(3, children.Count);
            Assert.IsTrue(children[0].ClassListContains("art-bg"));
            Assert.IsTrue(children[1].ClassListContains("art-icon"));
            Assert.AreEqual(icon, children[1].style.backgroundImage.value.texture);
            Assert.AreEqual("이야기", ((Label)children[2]).text);
            Assert.IsTrue(children.All(c => c.pickingMode == PickingMode.Ignore), "누르기는 버튼 전체가 받음");
            Object.DestroyImmediate(icon);
        }

        [Test]
        public void 아이콘이_없으면_글자만_있다()
        {
            var button = Ui.ArtButton("icon", "설정", null, null);
            Assert.AreEqual(2, button.childCount);
            Assert.AreEqual("설정", ((Label)button[1]).text);
        }

        [Test]
        public void 큰_진행_버튼은_아이콘_없이_바탕과_글자다()
        {
            var button = Ui.GoButton("이대로 보내기", null, "grow");
            Assert.IsTrue(button.ClassListContains("art-button-go"));
            Assert.IsTrue(button.ClassListContains("grow"), "줄에 넣을 때 쓰는 모양 이름도 그대로 붙는다");
            Assert.AreEqual("", button.text);
            Assert.AreEqual(2, button.childCount);
            Assert.IsTrue(button[0].ClassListContains("art-bg"));
            Assert.AreEqual("이대로 보내기", ((Label)button[1]).text);
        }

        [Test]
        public void 알약_버튼은_글자만_있고_고르면_켜짐_모양이_붙는다()
        {
            var button = Ui.PillButton("숫자 자세히", null);
            button.AddToClassList("pill-on");
            Assert.IsTrue(button.ClassListContains("art-button-pill"));
            Assert.AreEqual("", button.text);
            Assert.AreEqual(2, button.childCount);
            Assert.AreEqual("숫자 자세히", Ui.ArtLabel(button).text);
            StringAssert.Contains(".art-button-pill.pill-on > .art-bg", File.ReadAllText("Assets/UI/Game.uss"));
        }

        [Test]
        public void 대답_버튼은_글자_칸_위에_능력치_표를_얹을_수_있다()
        {
            var button = Ui.ChoiceButton("오늘 하루 어땠어?", null);
            Assert.IsTrue(button.ClassListContains("art-button-choice"));
            Assert.AreEqual("", button.text);
            Assert.AreEqual("오늘 하루 어땠어?", Ui.ArtLabel(button).text);
            button.Add(Ui.Box("pill"));   // 화면 코드가 오른쪽에 얹는 능력치 표
            Assert.AreEqual(3, button.childCount);
            Assert.AreEqual("오늘 하루 어땠어?", Ui.ArtLabel(button).text, "얹은 표가 글자 칸을 가리지 않는다");
        }

        [Test]
        public void 탭은_고른_것만_켜짐_모양이다()
        {
            var on = Ui.TabButton("공부", null, true);
            var off = Ui.TabButton("일", null);
            Assert.IsTrue(on.ClassListContains("art-button-tab"));
            Assert.IsTrue(on.ClassListContains("tab-on"));
            Assert.IsFalse(off.ClassListContains("tab-on"));
            Assert.AreEqual("공부", Ui.ArtLabel(on).text);
            StringAssert.Contains(".art-button-tab.tab-on > .art-bg", File.ReadAllText("Assets/UI/Game.uss"));
        }

        [Test]
        public void 카드는_틀_그림_위에_내용을_얹는다()
        {
            var card = Ui.CardButton(null, true, "dusk", "card-act");
            Assert.IsTrue(card.ClassListContains("art-button-card"));
            Assert.IsTrue(card.ClassListContains("card-on"));
            Assert.IsTrue(card.ClassListContains("card-dusk"));
            Assert.IsTrue(card.ClassListContains("card-act"));
            Assert.AreEqual(1, card.childCount, "틀 그림 칸만 있고 내용은 부르는 쪽이 얹는다");
            Assert.IsTrue(card[0].ClassListContains("art-bg"));
            Assert.AreEqual(PickingMode.Ignore, card[0].pickingMode);
        }

        [Test]
        public void 일반_버튼은_고른_것과_작은_것을_모양_이름으로_나눈다()
        {
            var small = Ui.PlainButton("닫기", null, "btn-small");
            Assert.IsTrue(small.ClassListContains("art-button-btn"));
            Assert.IsTrue(small.ClassListContains("btn-small"));
            Assert.AreEqual("닫기", Ui.ArtLabel(small).text);
            string uss = File.ReadAllText("Assets/UI/Game.uss");
            StringAssert.Contains(".art-button-btn.btn-on > .art-bg", uss);
            StringAssert.Contains(".art-button-btn.btn-small", uss);
        }

        [Test]
        public void 화면_코드에_예전_버튼_모양이_남지_않았다()
        {
            foreach (var path in Directory.GetFiles("Assets/Scripts/Presentation/UI", "*.cs"))
            {
                var code = File.ReadAllText(path);
                StringAssert.DoesNotContain("\"go-button\"", code, path);
                StringAssert.DoesNotContain("\"pill-button\"", code, path);
                StringAssert.DoesNotContain("\"answer\")", code, path);
                StringAssert.DoesNotContain("\"dark-tab", code, path);
                StringAssert.DoesNotContain("\"act-card", code, path);
                StringAssert.DoesNotContain("new Button(", code, path);
                StringAssert.DoesNotContain("Ui.Button(", code, path);   // 화면의 누르는 것은 모두 7종 그림 버튼
            }
        }

        [Test]
        public void 모양_파일이_가리키는_버튼_그림이_모두_있다()
        {
            string uss = File.ReadAllText("Assets/UI/Game.uss");
            var paths = Regex.Matches(uss, "url\\(\"/(Assets/Art/[^\"]+)\"\\)").Cast<Match>().Select(m => m.Groups[1].Value).ToList();
            Assert.IsNotEmpty(paths);
            foreach (var state in new[] { "normal", "hover", "pressed", "disabled" })
            {
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_icon_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_go_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_pill_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_choice_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_tab_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_card_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_card_dusk_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_slot_{state}.png");
                CollectionAssert.Contains(paths, $"Assets/Art/UI/ui_btn_btn_{state}.png");
            }
            CollectionAssert.Contains(paths, "Assets/Art/UI/ui_btn_pill_on.png");
            CollectionAssert.Contains(paths, "Assets/Art/UI/ui_btn_tab_on.png");
            foreach (var path in paths)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(path), path);
        }

        [Test]
        public void 쓰임별_글꼴은_영어_주_글꼴에_한글_대체_글꼴이_이어져_있다()
        {
            // docs/08-ui.md 5-2. 장면 만들기 도구(신비한 가게 → 플레이 장면 다시 만들기)가 Assets/Fonts/UiFont_*.asset을 만든다.
            string uss = File.ReadAllText("Assets/UI/Game.uss");
            var paths = Regex.Matches(uss, "url\\(\"/(Assets/Fonts/[^\"]+)\"\\)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { "Body", "Bold", "Title", "Read", "Letter" }.Select(r => $"Assets/Fonts/UiFont_{r}.asset"), paths);
            foreach (var path in paths)
            {
                var font = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
                Assert.IsNotNull(font, path);
                Assert.AreEqual(1, font.fallbackFontAssetTable.Count, path);
                var hangul = font.fallbackFontAssetTable[0];
                StringAssert.StartsWith("Hangul_NanumSquareRound", hangul.name, path);
                Assert.IsTrue(font.HasCharacter('A', false, true), $"{path}: 영어");
                Assert.IsTrue(hangul.HasCharacter('가', false, true), $"{path}: 한글");
                // 제목·읽는 글·편지는 한글 글꼴이 주 글꼴이라 한글도 직접 그린다(2026-12-14 글꼴 B안, 04 241)
                if (!path.EndsWith("Body.asset") && !path.EndsWith("Bold.asset"))
                    Assert.IsTrue(font.HasCharacter('가', false, true), $"{path}: 주 글꼴 한글");
            }
        }

        [Test]
        public void 그림_목록에_아이콘_버튼_그림이_있다()
        {
            // 장면 만들기 도구(신비한 가게 → 플레이 장면 다시 만들기)가 Assets/Art/UI/도 모은다.
            var art = AssetDatabase.LoadAssetAtPath<CharacterArt>("Assets/Art/CharacterArt.asset");
            Assert.IsNotNull(art);
            foreach (var name in IconNames)
                Assert.IsNotNull(art.Find($"ui_icon_{name}"), $"ui_icon_{name}");
        }
    }
}
