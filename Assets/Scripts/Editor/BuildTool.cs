using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MysteryShop.EditorTools
{
    // 윈도우용 실행 파일을 만든다. 게임 데이터(data/prototype·data/full)는 빌드 폴더의 StreamingAssets/<묶음>에 복사한다.
    public static class BuildTool
    {
        const string DefaultOutput = "Builds/Windows/MysteryShopHome.exe";
        // 실행 파일 아이콘(임시: 나무 간판에 ‘상회’, 2026-11-28 04 182). 제품 이름은 ProjectSettings의 ‘신비한 가게의 집’
        const string IconPath = "Assets/Art/Icon/app_icon.png";

        [MenuItem("신비한 가게/윈도우용 실행 파일 만들기")]
        static void BuildFromMenu()
        {
            string problem = Build(DefaultOutput);
            if (problem == null) EditorUtility.RevealInFinder(DefaultOutput);
            else Debug.LogError(problem);
        }

        // 사용법: Unity.exe -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.BuildTool.BuildFromCommandLine [-output 경로.exe]
        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-output");
            string output = index >= 0 && index + 1 < args.Length ? args[index + 1] : DefaultOutput;
            string problem = Build(output);
            if (problem != null) Debug.LogError(problem);
            EditorApplication.Exit(problem == null ? 0 : 1);
        }

        static string Build(string output)
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded) return $"빌드 실패: {report.summary.result}";

            // 데이터 묶음(prototype·full)을 모두 StreamingAssets/<묶음>에 복사한다(docs/03 ‘데이터 묶음’)
            foreach (var set in new[] { "prototype", "full" })
            {
                if (!Directory.Exists(Path.Combine("data", set))) continue;
                string dataFolder = Path.Combine(Path.GetDirectoryName(output), Path.GetFileNameWithoutExtension(output) + "_Data",
                                                 "StreamingAssets", set);
                Directory.CreateDirectory(dataFolder);
                foreach (var file in Directory.GetFiles(Path.Combine("data", set), "*.json"))
                    File.Copy(file, Path.Combine(dataFolder, Path.GetFileName(file)), true);
            }
            Debug.Log($"빌드 완료: {output}");
            return null;
        }
    }
}
