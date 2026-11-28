using System;
using System.IO;
using System.Text;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEditor;
using UnityEngine;

namespace MysteryShop.EditorTools
{
    // 텍스트 실행 경로. 에디터 메뉴와 명령줄(-executeMethod) 둘 다 지원한다.
    public static class TextRunTool
    {
        const string DefaultFolder = "data/prototype";

        [MenuItem("신비한 가게/텍스트로 4턴 실행")]
        static void RunFromMenu()
        {
            Debug.Log(DebugTextRunner.Run(GameDefinitions.LoadFromFolder(FullPath(DefaultFolder)), 42));
        }

        // 사용법: Unity.exe -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.TextRunTool.RunFromCommandLine
        //              [-seed 숫자] [-plan "일정"] [-dataFolder 폴더] [-reportFile 결과파일]
        public static void RunFromCommandLine()
        {
            int exitCode = 0;
            string text;
            try
            {
                var defs = GameDefinitions.LoadFromFolder(FullPath(Argument("-dataFolder") ?? DefaultFolder));
                uint seed = uint.TryParse(Argument("-seed"), out uint s) ? s : 42;
                text = DebugTextRunner.Run(defs, seed, Argument("-plan") ?? DebugTextRunner.DefaultScript);
                if (!text.Contains("== 진로 상담")) exitCode = 2;   // 엔딩까지 가지 못함(verify가 실패로 봄)
            }
            catch (Exception e)
            {
                text = $"[오류] {e.Message}";
                exitCode = 1;
            }

            string reportFile = Argument("-reportFile");
            if (reportFile != null) File.WriteAllText(reportFile, text, new UTF8Encoding(false));
            Debug.Log(text);
            EditorApplication.Exit(exitCode);
        }

        static string FullPath(string folder) => Path.GetFullPath(folder, Path.GetDirectoryName(Application.dataPath));

        static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
