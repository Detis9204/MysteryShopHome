using System.IO;
using System.Text.RegularExpressions;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;
using UnityEngine;

namespace MysteryShop.Tests
{
    // 접근성(2026-12-04): 움직임 줄이기 설정이 남는지, 고를 수 없는 탭 글자 대비가 4.5:1 이상인지(08 9-1 기준)
    public class AccessibilityTests
    {
        [Test]
        public void 움직임_줄이기는_메타에_남고_예전_파일은_꺼짐이다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "mysteryshop_motion_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveStore(folder);
                Assert.IsFalse(store.LoadMeta().Settings.ReduceMotion, "새 기록은 꺼짐");
                var meta = new MetaProgress();
                meta.Settings.ReduceMotion = true;
                store.SaveMeta(meta);
                Assert.IsTrue(store.LoadMeta().Settings.ReduceMotion);
                File.WriteAllText(Path.Combine(folder, "meta.json"), "{ \"Settings\": { \"ShowNumbers\": true } }");
                Assert.IsFalse(store.LoadMeta().Settings.ReduceMotion, "예전 meta.json에는 칸이 없어 꺼짐");
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 깨진_메타_파일은_옆에_두고_빈_기록으로_시작한다()
        {
            string folder = Path.Combine(Path.GetTempPath(), "mysteryshop_meta_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var store = new SaveStore(folder);
                var meta = new MetaProgress();
                meta.Settings.ReduceMotion = true;
                store.SaveMeta(meta);
                store.SaveMeta(meta);   // 두 번째는 있는 파일을 바꿔 끼운다
                Assert.IsTrue(store.LoadMeta().Settings.ReduceMotion);
                Assert.IsFalse(File.Exists(Path.Combine(folder, "meta.json.tmp")), "임시 파일이 남음");
                File.WriteAllText(Path.Combine(folder, "meta.json"), "{ \"Settings\": { \"Redu");
                Assert.IsFalse(store.LoadMeta().Settings.ReduceMotion, "깨진 기록은 빈 기록으로");
                Assert.IsTrue(File.Exists(Path.Combine(folder, "meta.json.bad")), "깨진 파일을 옆에 남김");
                Assert.IsFalse(File.Exists(Path.Combine(folder, "meta.json")));
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [Test]
        public void 고를_수_없는_탭의_글자_대비가_4_5_이상이다()
        {
            var uss = File.ReadAllText("Assets/UI/Game.uss");
            // 같은 규칙이 여러 번 있으면 뒤의 것이 이긴다(08 5-0 스타일 통일로 덮어씀)
            var labels = Regex.Matches(uss, @"\.art-button-tab:disabled > \.art-label \{ color: #([0-9A-Fa-f]{6});");
            var images = Regex.Matches(uss, @"\.art-button-tab:disabled > \.art-bg \{ background-image: url\(""/(Assets/Art/UI/[^""]+)""\)");
            Assert.Greater(labels.Count, 0, "탭 고를 수 없음 글자색");
            Assert.Greater(images.Count, 0, "탭 고를 수 없음 그림");
            var m = labels[labels.Count - 1];
            ColorUtility.TryParseHtmlString("#" + m.Groups[1].Value, out var text);
            var image = new Texture2D(2, 2);
            Assert.IsTrue(image.LoadImage(File.ReadAllBytes(images[images.Count - 1].Groups[1].Value)));
            var back = image.GetPixel(image.width / 2, image.height / 2);
            Assert.GreaterOrEqual(Contrast(text, back), 4.5f, $"글자 {m.Groups[1].Value} · 바탕 {ColorUtility.ToHtmlStringRGB(back)}");
            Object.DestroyImmediate(image);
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
