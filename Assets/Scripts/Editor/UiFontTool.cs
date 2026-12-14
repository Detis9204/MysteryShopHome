using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace MysteryShop.EditorTools
{
    // 쓰임별 글꼴 묶음(docs/08-ui.md 5-2): 영어 글꼴을 주 글꼴로, 한글 글꼴을 대체 글꼴로 이어 Assets/Fonts/UiFont_<쓰임>.asset을 만든다.
    // 공통 모양 파일(Game.uss)이 이 파일들을 모양 이름(font-bold·font-title·font-read)으로 고른다. 장면 만들기 도구가 부른다.
    public static class UiFontTool
    {
        public const string Folder = "Assets/Fonts";

        // (쓰임, 주 글꼴 파일, 대체 글꼴 파일) — 파일은 tools/make_fonts.py가 Assets/Fonts/에 둔다
        // 본문·강조는 영어 글꼴 + 한글 대체. 제목·읽는 글·편지는 한글 글꼴이 영어·숫자까지 그리고(04 241),
        // 나눔스퀘어라운드는 그 글꼴에 없는 기호(★▲ 등)만 채운다(2026-12-14 글꼴 B안, 08 5-2).
        public static readonly (string role, string latin, string hangul)[] Roles =
        {
            ("Body", "Nunito-Regular", "NanumSquareRoundR"),
            ("Bold", "Nunito-Bold", "NanumSquareRoundB"),
            ("Title", "GowunBatang-Bold", "NanumSquareRoundEB"),
            ("Read", "GowunDodum-Regular", "NanumSquareRoundR"),
            ("Letter", "Gaegu-Regular", "NanumSquareRoundR"),
        };

        public static string RolePath(string role) => $"{Folder}/UiFont_{role}.asset";
        static string HangulPath(string hangul) => $"{Folder}/Hangul_{hangul}.asset";

        // 없으면 만들고, 대체 글꼴 연결은 매번 다시 맞춘다. 만든 개수를 돌려준다.
        public static int EnsureFontAssets()
        {
            int made = 0;
            foreach (var (role, latin, hangul) in Roles)
            {
                var hangulAsset = Load(hangul, HangulPath(hangul), ref made);
                var roleAsset = Load(latin, RolePath(role), ref made);
                if (roleAsset == null || hangulAsset == null) continue;
                roleAsset.fallbackFontAssetTable = new List<FontAsset> { hangulAsset };
                EditorUtility.SetDirty(roleAsset);
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        static FontAsset Load(string fontFile, string path, ref int made)
        {
            var asset = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Folder}/{fontFile}.ttf");
            if (asset != null)
            {
                // 쓰임의 글꼴 파일이 바뀌었으면(예: 2026-12-14 제목 Fredoka → 고운바탕) 묶음을 새로 만든다
                if (font == null || asset.sourceFontFile == font) return asset;
                AssetDatabase.DeleteAsset(path);
            }
            if (font == null)
            {
                Debug.LogWarning($"글꼴 파일이 없어요: {Folder}/{fontFile}.ttf (python -I tools/make_fonts.py)");
                return null;
            }
            // 쓰는 글자만 그때그때 채우는 방식(한글 11,172자를 미리 다 굽지 않음)
            asset = FontAsset.CreateFontAsset(font);
            if (asset == null)
            {
                Debug.LogWarning($"글꼴 묶음을 만들지 못했어요: {fontFile}");
                return null;
            }
            asset.name = System.IO.Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path);
            if (asset.material != null)
            {
                asset.material.name = asset.name + " Material";
                AssetDatabase.AddObjectToAsset(asset.material, asset);
            }
            foreach (var texture in asset.atlasTextures)
            {
                if (texture == null) continue;
                texture.name = asset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(texture, asset);
            }
            EditorUtility.SetDirty(asset);
            made++;
            return asset;
        }
    }
}
