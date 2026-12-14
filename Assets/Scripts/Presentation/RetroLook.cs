using System.Collections.Generic;
using MysteryShop.Definitions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

// 옛 게임 색감(docs/08-ui.md 5-0-1, 2026-12-05 사용자 결정 ‘A 따뜻한 옛 게임 · 그림에 강하게, UI는 약하게’).
// 그림 층: 그림을 처음 보여 줄 때 셰이더(Resources/Shaders/RetroGrade)로 색감을 입힌 사본을 만들어 두고 쓴다.
//          화면 가득 그림(bg_·cg_·cut_)만 가장자리를 어둡게 한다.
// UI 층: 화면 전체(UI Toolkit filter tint)에 따뜻한 색을 약하게 곱한다. 그림 층에도 겹쳐 걸린다.
// 값은 balance.json ui.grade([조정값]), 켜고 끄기는 설정 ‘옛 게임 색감’(메타 설정).
namespace MysteryShop.Presentation
{
    public static class RetroLook
    {
        public enum Layer { Ui, Figure, Scene }

        static GradeBalance grade;
        static bool on;
        static Material material;
        static readonly Dictionary<Texture2D, RenderTexture> cache = new Dictionary<Texture2D, RenderTexture>();
        // 사본이 끝없이 쌓이지 않게(04 257): 화면을 다시 그릴 때마다 차례 번호를 올리고, 상한을 넘으면
        // 직전 화면에 쓰이지 않은 사본부터 지운다. 지금 화면에 걸린 사본은 건드리지 않는다.
        const int MaxCached = 64;
        static readonly Dictionary<Texture2D, int> usedAt = new Dictionary<Texture2D, int>();
        static int round;

        public static bool Active => on && grade != null;

        // 값이나 켜짐이 바뀌면 만들어 둔 사본을 버린다
        public static void Configure(GradeBalance values, bool enabled)
        {
            Trim();
            if (values == grade && enabled == on) return;
            grade = values;
            on = enabled;
            Clear();
        }

        // 그림 이름 앞머리로 층을 가른다(06 이름 규칙). ui_·app_는 UI 층, bg_·cg_·cut_는 화면 가득 그림, 나머지(인물·소품·카드 그림·창밖)는 그림 층
        public static Layer LayerOf(string name)
        {
            if (string.IsNullOrEmpty(name) || name.StartsWith("ui_") || name.StartsWith("app_")) return Layer.Ui;
            if (name.StartsWith("bg_") || name.StartsWith("cg_") || name.StartsWith("cut_")) return Layer.Scene;
            return Layer.Figure;
        }

        // UI 층에 곱할 색: 흰색에서 따뜻한 색 쪽으로 uiWarm만큼
        public static Color UiTint(GradeBalance values)
        {
            if (values == null || !ColorUtility.TryParseHtmlString(values.WarmColor, out var warm)) return Color.white;
            return Color.Lerp(Color.white, warm, (float)values.UiWarm);   // [조정값] ui.grade.uiWarm
        }

        // 그림 하나를 화면 바탕으로: 색감이 켜져 있으면 색감 입힌 사본, 아니면 원래 그림
        public static StyleBackground Of(Texture2D picture)
        {
            var graded = Graded(picture);
            return graded != null ? new StyleBackground(Background.FromRenderTexture(graded)) : new StyleBackground(picture);
        }

        // UI 층: 화면 맨 위 요소에 따뜻한 색 곱하기(글자·버튼·판 모두). 꺼져 있으면 지운다
        public static void ApplyUi(VisualElement root)
        {
            if (root == null) return;
            if (!Active || grade.UiWarm <= 0)
            {
                root.style.filter = StyleKeyword.Null;
                return;
            }
            var tint = new FilterFunction(FilterFunctionType.Tint);
            tint.AddParameter(new FilterParameter(UiTint(grade)));
            root.style.filter = new List<FilterFunction> { tint };
        }

        static RenderTexture Graded(Texture2D picture)
        {
            if (!Active || picture == null) return null;
            var layer = LayerOf(picture.name);
            if (layer == Layer.Ui || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            usedAt[picture] = round;
            if (cache.TryGetValue(picture, out var made) && made != null && made.IsCreated()) return made;
            if (material == null)
            {
                var shader = Resources.Load<Shader>("Shaders/RetroGrade");
                if (shader == null || !shader.isSupported) return null;
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }
            SetValues(material, grade, layer == Layer.Scene);
            var rt = new RenderTexture(picture.width, picture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default)
            {
                name = picture.name + "_retro",
                useMipMap = picture.mipmapCount > 1,
                autoGenerateMips = picture.mipmapCount > 1,
                filterMode = picture.filterMode,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = picture.anisoLevel,
            };
            rt.Create();
            Graphics.Blit(picture, rt, material);
            cache[picture] = rt;
            return rt;
        }

        static void SetValues(Material m, GradeBalance g, bool edges)
        {
            ColorUtility.TryParseHtmlString(g.WarmColor, out var warm);
            ColorUtility.TryParseHtmlString(g.VignetteColor, out var edge);
            m.SetFloat("_Saturation", (float)g.Saturation);   // [조정값] ui.grade.*
            m.SetColor("_WarmColor", warm);
            m.SetFloat("_Warm", (float)g.Warm);
            m.SetFloat("_LiftLow", g.LiftLow / 255f);
            m.SetFloat("_LiftHigh", g.LiftHigh / 255f);
            m.SetFloat("_Contrast", (float)g.Contrast);
            m.SetFloat("_Vignette", edges ? (float)g.Vignette : 0f);
            m.SetColor("_VignetteColor", edge);
            m.SetFloat("_Grain", (float)g.Grain);
        }

        static void Clear()
        {
            foreach (var rt in cache.Values)
                if (rt != null) { rt.Release(); if (Application.isPlaying) Object.Destroy(rt); else Object.DestroyImmediate(rt); }
            cache.Clear();
            usedAt.Clear();
        }

        // 화면을 다시 그리기 직전에 부른다(Configure). 상한을 넘었으면 직전 화면에 안 쓰인 사본을 지운다.
        static void Trim()
        {
            round++;
            if (cache.Count <= MaxCached) return;
            var stale = new List<Texture2D>();
            foreach (var pair in usedAt)
                if (pair.Value < round - 1) stale.Add(pair.Key);
            foreach (var picture in stale)
            {
                if (cache.TryGetValue(picture, out var rt) && rt != null) { rt.Release(); if (Application.isPlaying) Object.Destroy(rt); else Object.DestroyImmediate(rt); }
                cache.Remove(picture);
                usedAt.Remove(picture);
            }
        }
    }
}
