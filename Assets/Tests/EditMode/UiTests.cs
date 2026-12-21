using System.Linq;
using MysteryShop.Common;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace MysteryShop.Tests
{
    // UI Toolkit 화면에 쓰는 이름표와 파일(docs/08-ui.md). 화면 진행 자체는 GameSessionTests가 확인한다.
    public class UiTests
    {
        [Test]
        public void 활동표의_분류는_모두_화면_이름이_있다()
        {
            var defs = TestData.Load();
            foreach (var category in defs.Activities.Select(a => a.Category).Distinct())
                Assert.IsTrue(Words.TryOf(defs, Words.ActivityCategory, category, out _), $"분류 '{category}'의 화면 이름이 없음");
            Assert.AreEqual("손님 돕기", Words.Of(defs, Words.ActivityCategory, "job"));
            Assert.AreEqual("unknown", Words.Of(defs, Words.ActivityCategory, "unknown"));
        }

        [Test]
        public void 목적격_조사는_받침에_맞춘다()
        {
            Assert.AreEqual("공부를", Hangul.Object("공부"));
            Assert.AreEqual("배움을", Hangul.Object("배움"));
            Assert.AreEqual("가게 일을", Hangul.Object("가게 일"));
        }

        [Test]
        public void 누적_횟수_힌트는_조사를_맞춘다()
        {
            var ctx = TestData.NewContext();
            var names = NameTable.From(ctx.Defs);
            Assert.AreEqual("공부를 더 해 봐요", ConditionParser.Parse("count:study>=3", names).Root.Describe(ctx));
            Assert.AreEqual("가게 일을 더 해 봐요", ConditionParser.Parse("count:shop>=3", names).Root.Describe(ctx));
        }

        [Test]
        public void 렌더_파이프라인은_URP다()
        {
            // 장면 만들기 도구(신비한 가게 → 플레이 장면 다시 만들기)가 연결한다.
            var pipeline = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            Assert.IsNotNull(pipeline, "렌더 파이프라인이 비어 있음(Built-in)");
            Assert.AreEqual("UniversalRenderPipelineAsset", pipeline.GetType().Name);
        }

        [Test]
        public void 화면_모양_파일을_읽을_수_있다()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Game.uss"), "Game.uss");
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/GameTheme.tss"), "GameTheme.tss");
        }
    }
}
