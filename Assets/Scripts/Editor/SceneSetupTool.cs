using MysteryShop.Presentation;
using MysteryShop.Presentation.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace MysteryShop.EditorTools
{
    // 플레이 장면(Assets/Scenes/Main.unity)을 코드로 만든다. 카메라와 GameScreen(임시 IMGUI 화면 + UI Toolkit 화면) 하나뿐이다.
    public static class SceneSetupTool
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string PanelPath = "Assets/UI/GamePanel.asset";
        const string ThemePath = "Assets/UI/GameTheme.tss";
        const string StylePath = "Assets/UI/Game.uss";
        const string PipelinePath = "Assets/Settings/URP-2D.asset";
        const string RendererPath = "Assets/Settings/URP-2D-Renderer.asset";
        const string ArtPath = "Assets/Art/CharacterArt.asset";
        public const string TextSettingsPath = "Assets/UI/GameTextSettings.asset";

        [MenuItem("신비한 가게/플레이 장면 다시 만들기")]
        static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            EditorSceneManager.OpenScene(ScenePath);
        }

        // 사용법: Unity.exe -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.SceneSetupTool.BuildFromCommandLine
        public static void BuildFromCommandLine()
        {
            Build();
            EditorApplication.Exit(0);
        }

        static void Build()
        {
            SetupRenderPipeline();
            // 글꼴 묶음을 만든 뒤 공통 모양 파일을 다시 읽어 글꼴 연결이 끊기지 않게 한다(docs/08-ui.md 5-2)
            if (UiFontTool.EnsureFontAssets() > 0) AssetDatabase.ImportAsset(StylePath, ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.96f, 0.9f, 0.86f);

            var screen = new GameObject("GameScreen");
            screen.AddComponent<GameScreen>().Art = CharacterArtAsset();

            // UI Toolkit 화면(옮긴 화면부터 차례로). 화면 크기 설정과 공통 모양을 연결한다.
            var document = screen.AddComponent<UIDocument>();
            document.panelSettings = PanelAsset();
            var main = screen.AddComponent<MainView>();
            main.Style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (main.Style == null) Debug.LogWarning($"공통 모양 파일이 없어요: {StylePath}");

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"장면을 만들었어요: {ScenePath}");
        }

        // 렌더 파이프라인: URP 2D 렌더러(docs/02-architecture.md "Unity 구성"). 파일이 없으면 만들고 프로젝트 기본값으로 둔다.
        static void SetupRenderPipeline()
        {
            System.IO.Directory.CreateDirectory("Assets/Settings");
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(RendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                    ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
                    EditorUtility.SetDirty(renderer);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            AssetDatabase.SaveAssets();
        }

        // 캐릭터 그림 목록: Assets/Art/Characters/ 아래 그림을 모두 모은다(docs/06-art.md "게임에 넣는 스탠딩").
        public static CharacterArt CharacterArtAsset()
        {
            System.IO.Directory.CreateDirectory(CharacterArtImport.Folder);
            System.IO.Directory.CreateDirectory(CharacterArtImport.ScreensFolder);
            System.IO.Directory.CreateDirectory(CharacterArtImport.UiFolder);
            var art = AssetDatabase.LoadAssetAtPath<CharacterArt>(ArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<CharacterArt>();
                AssetDatabase.CreateAsset(art, ArtPath);
            }
            art.Pictures.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CharacterArtImport.Folder, CharacterArtImport.ScreensFolder, CharacterArtImport.UiFolder }))
                art.Pictures.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid)));
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log($"캐릭터 그림 {art.Pictures.Count}장을 모았어요: {ArtPath}");
            return art;
        }

        // 글자 설정: 한글은 글자마다가 아니라 띄어쓰기 단위로 줄을 바꾼다(낱말 가운데서 줄이 바뀌지 않게, docs/08-ui.md 9장).
        public static PanelTextSettings TextSettingsAsset()
        {
            var text = AssetDatabase.LoadAssetAtPath<PanelTextSettings>(TextSettingsPath);
            if (text == null)
            {
                text = ScriptableObject.CreateInstance<PanelTextSettings>();
                AssetDatabase.CreateAsset(text, TextSettingsPath);
            }
            var serialized = new SerializedObject(text);
            var hangul = serialized.FindProperty("m_UnicodeLineBreakingRules.m_UseModernHangulLineBreakingRules");
            if (hangul != null)
            {
                hangul.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            else Debug.LogWarning("한글 줄바꿈 설정을 찾지 못했어요(m_UseModernHangulLineBreakingRules)");
            EditorUtility.SetDirty(text);
            return text;
        }

        // 화면 크기 설정: 기준 1920 × 1080, 창 크기가 달라도 비율을 지키고 남는 곳은 여백(docs/08-ui.md 1장).
        static PanelSettings PanelAsset()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            panel.textSettings = TextSettingsAsset();
            EditorUtility.SetDirty(panel);
            return panel;
        }
    }
}
