using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace MysteryShop.Tests
{
    // UI 다듬기(docs/08-ui.md 9장): 한글 줄바꿈, 글자 대비, 내부 이름 숨기기.
    public class UiPolishTests
    {
        [Test]
        public void 한글은_띄어쓰기_단위로_줄을_바꾼다()
        {
            // 장면 만들기 도구(신비한 가게 → 플레이 장면 다시 만들기)가 글자 설정을 만들고 화면 설정에 연결한다.
            var text = AssetDatabase.LoadAssetAtPath<PanelTextSettings>("Assets/UI/GameTextSettings.asset");
            Assert.IsNotNull(text);
            var flag = new SerializedObject(text).FindProperty("m_UnicodeLineBreakingRules.m_UseModernHangulLineBreakingRules");
            Assert.IsNotNull(flag);
            Assert.IsTrue(flag.boolValue);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanel.asset");
            Assert.AreEqual(text, panel.textSettings);
        }

        [Test]
        public void 고를_수_없는_글자도_바탕과_대비가_충분하다()
        {
            string uss = File.ReadAllText("Assets/UI/Game.uss");
            Color Var(string name) => Parse(Regex.Match(uss, $"--{name}:\\s*(#[0-9A-Fa-f]{{6}})").Groups[1].Value);
            // 본문·흐린 글자·고를 수 없는 글자(XAG 102: 4.5:1 이상)
            Assert.GreaterOrEqual(Contrast(Var("ink"), Var("paper")), 4.5);
            Assert.GreaterOrEqual(Contrast(Var("ink-soft"), Var("paper")), 4.5);
            Assert.GreaterOrEqual(Contrast(Var("off-ink"), Var("off-bg")), 4.5);
            // 고를 수 없는 대답 칸 글자 / 바탕(ui_btn_choice_disabled 색)
            var choiceInk = Parse(Regex.Match(uss, "\\.art-button-choice:disabled > \\.art-label \\{ color: (#[0-9A-Fa-f]{6})").Groups[1].Value);
            Assert.GreaterOrEqual(Contrast(choiceInk, Parse("#D9D3C8")), 4.5);
        }

        [Test]
        public void 화면_코드는_그림_id를_그대로_보이지_않는다()
        {
            // 그림·데이터 id는 Tail/IdOr/DevNote를 거쳐 에디터에서만 보인다.
            foreach (var path in Directory.GetFiles("Assets/Scripts/Presentation/UI", "MainView*.cs"))
            {
                string code = File.ReadAllText(path);
                StringAssert.DoesNotContain("({activity.Card})", code, path);
                StringAssert.DoesNotContain("[CG: {ev.Cg}]\", \"text-small\")", code, path);
                StringAssert.DoesNotContain("Ui.Text(activity.Card", code, path);
            }
        }

        [Test]
        public void 글자_크게_규칙이_모든_글자_크기에_있다()
        {
            // tools/make_large_text_uss.py가 Game.uss 끝에 만든다. 글자 크기를 바꾸고 도구를 안 돌렸으면 개수가 어긋난다.
            string uss = File.ReadAllText("Assets/UI/Game.uss");
            const string begin = "/* ── 글자 크게(자동 생성";
            Assert.IsTrue(uss.Contains(begin), "글자 크게 규칙이 없음");
            string main = Regex.Replace(uss.Substring(0, uss.IndexOf(begin)), "/\\*.*?\\*/", "", RegexOptions.Singleline);
            string large = uss.Substring(uss.IndexOf(begin));
            int sized = Regex.Matches(main, "\\{[^{}]*font-size:\\s*\\d+px[^{}]*\\}").Count
                        - Regex.Matches(main, "\\.sign[^{}]*\\{[^{}]*font-size").Count;   // 간판 글자는 키우지 않음(EXCLUDE)
            int scaled = Regex.Matches(large, "\\.text-large[^{}]*\\{ font-size: \\d+px; \\}").Count;
            Assert.Greater(sized, 0);
            Assert.AreEqual(sized, scaled, "python tools/make_large_text_uss.py를 다시 돌릴 것");
            StringAssert.Contains(".text-large { font-size: 30px; }", large, "본문 26px → 30px");
        }

        [Test]
        public void 글자_크게_설정은_회차와_상관없이_남는다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "msh_large_" + System.Guid.NewGuid().ToString("N"));
            var session = new MysteryShop.Presentation.GameSession(TestData.Load(), new MysteryShop.Rules.SaveStore(folder));
            Assert.IsFalse(session.LargeText, "기본은 꺼짐");
            session.SetLargeText(true);
            var again = new MysteryShop.Presentation.GameSession(TestData.Load(), new MysteryShop.Rules.SaveStore(folder));
            Assert.IsTrue(again.LargeText, "meta.json에 남음");
            Directory.Delete(folder, true);
        }

        [Test]
        public void 판_제목에는_장식_구분선이_붙는다()
        {
            // UI 테마 2차(docs/06-art.md): 제목 글자 + 선 ─ 놋쇠 마름모 ─ 선
            var heading = MysteryShop.Presentation.UI.Ui.Heading("가까워진 엔딩");
            Assert.AreEqual(2, heading.childCount);
            Assert.AreEqual("가까워진 엔딩", ((Label)heading[0]).text);
            Assert.IsTrue(heading[1].ClassListContains("divider"));
            Assert.AreEqual(3, heading[1].childCount);
            Assert.IsTrue(heading[1][1].ClassListContains("divider-ornament"));
            StringAssert.Contains("ui_ornament.png", File.ReadAllText("Assets/UI/Game.uss"));
        }

        [Test]
        public void 시안C_메달_버튼과_리본은_그림과_글자가_따로다()
        {
            // docs/08-ui.md 4-1(시안 C): 메달 바탕 + 물건 그림 + 이름, 리본 바탕 + 글자
            var picture = new Texture2D(4, 4);
            var medal = MysteryShop.Presentation.UI.Ui.MedalButton("시장", picture, null);
            Assert.IsTrue(medal.ClassListContains("art-button-medal"));
            Assert.AreEqual(3, medal.childCount);
            Assert.AreEqual("시장", MysteryShop.Presentation.UI.Ui.ArtLabel(medal).text);
            var ribbon = MysteryShop.Presentation.UI.Ui.Ribbon("가게 일 · 집안일");
            Assert.IsTrue(ribbon.ClassListContains("ribbon"));
            Assert.AreEqual("가게 일 · 집안일", ((Label)ribbon[0]).text);
            string uss = File.ReadAllText("Assets/UI/Game.uss");
            foreach (var part in new[] { "ui_board", "ui_medal_normal", "ui_ribbon", "ui_note", "ui_pin", "ui_gauge_track" })
                StringAssert.Contains(part + ".png", uss);
            Object.DestroyImmediate(picture);
        }

        static Color Parse(string hex)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var c), hex);
            return c;
        }

        static double Contrast(Color a, Color b)
        {
            double la = Luminance(a), lb = Luminance(b);
            return (System.Math.Max(la, lb) + 0.05) / (System.Math.Min(la, lb) + 0.05);
        }

        static double Luminance(Color c)
        {
            double Ch(float v) => v <= 0.03928 ? v / 12.92 : System.Math.Pow((v + 0.055) / 1.055, 2.4);
            return 0.2126 * Ch(c.r) + 0.7152 * Ch(c.g) + 0.0722 * Ch(c.b);
        }
    }
}
