using UnityEditor;

namespace MysteryShop.EditorTools
{
    // Assets/Art/Characters/의 스탠딩 그림 가져오기 설정(docs/06-art.md "Unity에 넣는 방법").
    // 공통 캔버스(1200 × 2400)를 줄이지 않고, 투명 배경 가장자리가 번지지 않게 한다.
    public class CharacterArtImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Art/Characters";
        public const string ScreensFolder = "Assets/Art/Screens";   // 화면 원화(배경·창밖·소품, docs/06-art.md)
        public const string UiFolder = "Assets/Art/UI";             // 버튼 바탕·아이콘(docs/06-art.md "UI 그림 파일 이름")

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) && !assetPath.StartsWith(ScreensFolder) && !assetPath.StartsWith(UiFolder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        }
    }
}
