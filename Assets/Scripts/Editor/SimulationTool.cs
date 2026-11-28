using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEditor;
using UnityEngine;

namespace MysteryShop.EditorTools
{
    // 36턴 자동 시뮬레이션(2026-11-28). 일정 전략 5가지 × 시드 여러 개로 끝까지 돌리고 표(Logs/sim/report.md)로 낸다.
    // 사용법: Unity.exe -batchmode -projectPath . -executeMethod MysteryShop.EditorTools.SimulationTool.RunFromCommandLine
    //              [-dataFolder data/full] [-seeds 10] [-reportFile Logs/sim/report.md]
    public static class SimulationTool
    {
        // 전략: 앞에 있는 분류(또는 활동 id)부터 넣는다. 남는 칸은 쉼. 피로 60 이상이면 쉼을 먼저.
        public static List<SimulationStrategy> Strategies() => new List<SimulationStrategy>
        {
            new SimulationStrategy { Name = "배움 위주", Prefs = { "learn", "shop", "relax" } },
            new SimulationStrategy { Name = "가게 위주", Prefs = { "shop", "request", "job", "relax" } },
            new SimulationStrategy { Name = "손님 위주", Prefs = { "job", "request", "shop", "outing" } },
            new SimulationStrategy { Name = "외출·쉼 위주", Prefs = { "outing", "relax", "learn" } },
            new SimulationStrategy
            {
                Name = "고르게",
                Rotation = new List<List<string>>
                {
                    new List<string> { "learn", "shop", "relax" },
                    new List<string> { "shop", "request", "job" },
                    new List<string> { "job", "outing", "learn" },
                    new List<string> { "outing", "parttime", "shop", "relax" },
                },
            },
        };

        [MenuItem("신비한 가게/정식 묶음 36턴 시뮬레이션")]
        static void RunFromMenu()
        {
            string path = Run("data/full", 10, "Logs/sim/report.md");
            Debug.Log($"시뮬레이션 끝: {path}");
        }

        public static void RunFromCommandLine()
        {
            int exitCode = 0;
            try
            {
                int seeds = int.TryParse(Argument("-seeds"), out int n) ? n : 10;
                Run(Argument("-dataFolder") ?? "data/full", seeds, Argument("-reportFile") ?? "Logs/sim/report.md");
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                exitCode = 1;
            }
            EditorApplication.Exit(exitCode);
        }

        static string Run(string folder, int seeds, string reportFile)
        {
            var defs = GameDefinitions.LoadFromFolder(FullPath(folder));
            var results = new List<SimulationResult>();
            foreach (var strategy in Strategies())
                for (uint seed = 1; seed <= seeds; seed++)
                    results.Add(SimulationRunner.Run(defs, strategy, seed));

            string path = FullPath(reportFile);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Report(defs, results, folder, seeds), new UTF8Encoding(false));
            return path;
        }

        public static string Report(GameDefinitions defs, List<SimulationResult> results, string folder, int seeds)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# 36턴 자동 시뮬레이션 ({folder}, 전략마다 시드 {seeds}개)");
            sb.AppendLine();
            sb.AppendLine("선택지는 고를 수 있는 첫 번째, 부모 대화는 할 말이 있으면 칭찬·이야기 듣기를 번갈아. 목표: 열린 엔딩 3~5개(규칙 9), 부모 대화 18~24회(규칙 3).");
            sb.AppendLine();
            sb.AppendLine("| 전략 | 끝까지 | 열린 엔딩(평균·최소~최대, 기본 포함) | 대화 제안 | 대화 | 앓아눕기 | 이벤트 | 최저 돈 | 끝 돈 | 친밀도 5단계 손님(평균) |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |");
            foreach (var g in results.GroupBy(r => r.Strategy))
            {
                var list = g.ToList();
                var open = list.Select(r => r.OpenEndings.Count).ToList();
                sb.AppendLine($"| {g.Key} | {list.Count(r => r.Finished)}/{list.Count} | {open.Average():0.0} ({open.Min()}~{open.Max()}) | {list.Average(r => r.TalkOffers):0.0} | {list.Average(r => r.Talks):0.0} | {list.Average(r => r.Collapses):0.0} | {list.Average(r => r.EventsPlayed):0} | {list.Average(r => r.MoneyMin):0} | {list.Average(r => r.MoneyEnd):0} | {list.Average(r => r.GuestLevel5Turn.Count):0.0} |");
            }
            sb.AppendLine();
            sb.AppendLine("## 엔딩별로 열린 횟수");
            sb.AppendLine();
            var strategies = results.Select(r => r.Strategy).Distinct().ToList();
            sb.AppendLine("| 엔딩 | " + string.Join(" | ", strategies) + " | 합계 |");
            sb.AppendLine("| --- |" + string.Concat(strategies.Select(_ => " --- |")) + " --- |");
            foreach (var ending in defs.Endings)
            {
                var counts = strategies.Select(s => results.Count(r => r.Strategy == s && r.OpenEndings.Contains(ending.Id))).ToList();
                sb.AppendLine($"| {ending.Name} | " + string.Join(" | ", counts) + $" | {counts.Sum()} |");
            }
            sb.AppendLine();
            sb.AppendLine("## 끝났을 때 능력치 평균");
            sb.AppendLine();
            var stats = defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup).ToList();
            sb.AppendLine("| 전략 | " + string.Join(" | ", stats.Select(s => s.Name)) + " |");
            sb.AppendLine("| --- |" + string.Concat(stats.Select(_ => " --- |")));
            foreach (var g in results.GroupBy(r => r.Strategy))
                sb.AppendLine($"| {g.Key} | " + string.Join(" | ", stats.Select(s => g.Average(r => r.Stats[s.Id]).ToString("0"))) + " |");
            sb.AppendLine();
            sb.AppendLine("## 손님 친밀도 5단계에 닿은 턴(평균, 닿은 회차 수)");
            sb.AppendLine();
            sb.AppendLine("| 손님 | " + string.Join(" | ", strategies) + " |");
            sb.AppendLine("| --- |" + string.Concat(strategies.Select(_ => " --- |")));
            foreach (var guest in defs.Guests)
            {
                var cells = strategies.Select(s =>
                {
                    var turns = results.Where(r => r.Strategy == s && r.GuestLevel5Turn.ContainsKey(guest.Id)).Select(r => r.GuestLevel5Turn[guest.Id]).ToList();
                    return turns.Count == 0 ? "—" : $"{turns.Average():0}턴 ({turns.Count})";
                });
                sb.AppendLine($"| {guest.Name} | " + string.Join(" | ", cells) + " |");
            }
            return sb.ToString();
        }

        static string FullPath(string path) => Path.GetFullPath(path, Path.GetDirectoryName(Application.dataPath));

        static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
