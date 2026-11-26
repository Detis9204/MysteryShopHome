using System;
using System.IO;
using System.Linq;
using System.Text;
using MysteryShop.Common;
using MysteryShop.Definitions;
using UnityEditor;
using UnityEngine;

namespace MysteryShop.EditorTools
{
    // 데이터 검사 실행 경로. 에디터 메뉴와 명령줄(-executeMethod) 둘 다 지원한다.
    public static class DataCheckTool
    {
        const string DefaultFolder = "data/prototype";

        [MenuItem("신비한 가게/데이터 검사")]
        static void RunFromMenu()
        {
            string summary = Check(FullPath(DefaultFolder), out bool ok);
            if (ok) Debug.Log(summary);
            else Debug.LogError(summary);
        }

        // 사용법: Unity.exe -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.DataCheckTool.RunFromCommandLine
        //              [-dataFolder 폴더] [-reportFile 결과파일]
        public static void RunFromCommandLine()
        {
            string folder = Argument("-dataFolder") ?? DefaultFolder;
            string summary = Check(FullPath(folder), out bool ok);

            string reportFile = Argument("-reportFile");
            if (reportFile != null) File.WriteAllText(reportFile, summary, new UTF8Encoding(false));
            Debug.Log(summary);

            EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Check(string folder, out bool ok)
        {
            GameDefinitions defs;
            try
            {
                defs = GameDefinitions.LoadFromFolder(folder);
            }
            catch (Exception e) when (e is DataLoadException || e is IOException)
            {
                ok = false;
                return $"[오류] 표를 읽지 못함: {e.Message}\n\n검사 완료: 오류 1건, 경고 0건";
            }

            var report = DataValidator.Validate(defs);
            ok = !report.HasErrors;

            var text = new StringBuilder();
            foreach (var line in report.Errors.Concat(report.Warnings)) text.AppendLine(line);
            text.AppendLine();
            text.Append($"검사 완료: 오류 {report.Errors.Count}건, 경고 {report.Warnings.Count}건 " +
                        $"(활동 {defs.Activities.Count}, 손님 {defs.Guests.Count}, 의뢰 {defs.Requests.Count}, " +
                        $"이벤트 {defs.Events.Count}, 엔딩 {defs.Endings.Count})");
            return text.ToString();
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
