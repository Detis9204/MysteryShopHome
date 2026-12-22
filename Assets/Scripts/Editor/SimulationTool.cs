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
            // 몰아 하기 봇(2026-12-09, 규칙 1·9-2): 활동 하나만 넣고 남는 칸은 쉼. ‘한 활동 몰아 하기’가 최고 등급을 주지 않는지 본다.
            new SimulationStrategy { Name = "몰아 하기: 공부만", Prefs = { "study" } },
            new SimulationStrategy { Name = "몰아 하기: 운동만", Prefs = { "exercise" } },
            new SimulationStrategy { Name = "몰아 하기: 그림만", Prefs = { "drawing" } },
            new SimulationStrategy { Name = "몰아 하기: 진열만", Prefs = { "display" } },
            new SimulationStrategy { Name = "몰아 하기: 만들기만", Prefs = { "craft" } },
            new SimulationStrategy { Name = "몰아 하기: 공상만", Prefs = { "daydream" } },
            // 진로 하나를 노리는 사람처럼(2026-12-22): 배움 하나를 먼저 넣고 남는 칸은 가게 일로 돈을 번다.
            new SimulationStrategy { Name = "만들기 + 가게 일", Prefs = { "craft", "shop", "relax" } },
            new SimulationStrategy
            {
                Name = "만들기·그림 번갈아 + 가게 일",
                Rotation = new List<List<string>>
                {
                    new List<string> { "craft", "shop", "relax" },
                    new List<string> { "drawing", "shop", "relax" },
                },
            },
            new SimulationStrategy { Name = "공부 + 공상", Prefs = { "study", "daydream", "relax" } },
            new SimulationStrategy
            {
                Name = "수의사 노리기",
                Rotation = new List<List<string>>
                {
                    new List<string> { "study", "shop", "relax" },
                    new List<string> { "drawing", "shop", "relax" },
                    new List<string> { "study", "shop", "relax" },
                    new List<string> { "exercise", "shop", "relax" },
                },
            },
            new SimulationStrategy { Name = "기자 노리기", Prefs = { "study", "serve", "relax" } },
            new SimulationStrategy
            {
                Name = "민속학 노리기",
                Rotation = new List<List<string>>
                {
                    new List<string> { "study", "shop", "relax" },
                    new List<string> { "study", "daydream", "relax" },
                    new List<string> { "daydream", "shop", "relax" },
                },
            },
            // 영감이 있어야 보이는 손님(물음표 → 떠난 뒤 여로)을 저녁마다 돕고, 아침은 공상, 나머지는 접객.
            new SimulationStrategy { Name = "물음표·여로 노리기", Prefs = { "help_question", "help_yeoro", "serve", "daydream", "relax" } },
            new SimulationStrategy { Name = "도윤 노리기", Prefs = { "help_woodworker", "craft", "shop", "relax" } },
            // 늦게 오거나 조건이 있는 손님(물음표·여로·까망이·도윤)을 골라 돕는다. 아직 못 만났으면 뒤의 것으로 넘어간다.
            new SimulationStrategy
            {
                Name = "늦게 오는 손님 위주",
                Rotation = new List<List<string>>
                {
                    new List<string> { "help_question", "daydream", "relax" },
                    new List<string> { "help_yeoro", "serve", "park", "relax" },
                    new List<string> { "help_kkamang", "help_woodworker", "park", "serve", "relax" },
                },
            },
        };

        // 기본 엔딩(언제나 열림)을 뺀 열린 엔딩 중 가장 높은 등급. 열린 엔딩이 기본뿐이면 0
        public const string DefaultEnding = "end_default";
        public static int BestGrade(SimulationResult r) =>
            r.Grades.Where(g => g.Key != DefaultEnding).Select(g => g.Value).DefaultIfEmpty(0).Max();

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
            sb.AppendLine("## 등급과 만난 손님 (규칙 9-2·4)");
            sb.AppendLine();
            sb.AppendLine("최고 등급은 기본 엔딩을 뺀 열린 엔딩 중 가장 높은 등급(0 = 기본 엔딩만 열림). 만난 손님은 한 번이라도 들른 손님 수(손님 10명, 첫눈 손님은 2회차부터).");
            sb.AppendLine();
            sb.AppendLine("| 전략 | 최고 등급(평균) | 최고 등급(최대) | 3단계가 나온 회차 | 만난 손님(평균·최소~최대) | 친밀도 1단계 이상 손님(평균) |");
            sb.AppendLine("| --- | --- | --- | --- | --- | --- |");
            foreach (var g in results.GroupBy(r => r.Strategy))
            {
                var list = g.ToList();
                var best = list.Select(BestGrade).ToList();
                var met = list.Select(r => r.GuestsMet.Count).ToList();
                sb.AppendLine($"| {g.Key} | {best.Average():0.0} | {best.Max()} | {best.Count(b => b >= 3)}/{list.Count} | {met.Average():0.0} ({met.Min()}~{met.Max()}) | {list.Average(r => r.GuestLevel.Count(l => l.Value >= 1)):0.0} |");
            }
            sb.AppendLine();
            sb.AppendLine("## 엔딩별로 열린 횟수 (괄호는 평균 등급)");
            sb.AppendLine();
            var strategies = results.Select(r => r.Strategy).Distinct().ToList();
            sb.AppendLine("| 엔딩 | " + string.Join(" | ", strategies) + " | 합계 |");
            sb.AppendLine("| --- |" + string.Concat(strategies.Select(_ => " --- |")) + " --- |");
            foreach (var ending in defs.Endings)
            {
                var counts = strategies.Select(s => results.Count(r => r.Strategy == s && r.OpenEndings.Contains(ending.Id))).ToList();
                var cells = strategies.Select((s, i) =>
                {
                    var grades = results.Where(r => r.Strategy == s && r.Grades.ContainsKey(ending.Id)).Select(r => r.Grades[ending.Id]).ToList();
                    return grades.Count == 0 ? "0" : $"{counts[i]} (★{grades.Average():0.0})";
                });
                sb.AppendLine($"| {ending.Name} | " + string.Join(" | ", cells) + $" | {counts.Sum()} |");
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
            sb.AppendLine();
            sb.AppendLine("## 손님을 처음 만난 턴(평균) → 끝났을 때 친밀도 단계(평균)");
            sb.AppendLine();
            sb.AppendLine("| 손님 | " + string.Join(" | ", strategies) + " |");
            sb.AppendLine("| --- |" + string.Concat(strategies.Select(_ => " --- |")));
            foreach (var guest in defs.Guests)
            {
                var cells = strategies.Select(s =>
                {
                    var runs = results.Where(r => r.Strategy == s).ToList();
                    var met = runs.Where(r => r.GuestMetTurn.ContainsKey(guest.Id)).Select(r => r.GuestMetTurn[guest.Id]).ToList();
                    return met.Count == 0 ? "—" : $"{met.Average():0}턴 → {runs.Average(r => r.GuestLevel[guest.Id]):0.0}";
                });
                sb.AppendLine($"| {guest.Name} | " + string.Join(" | ", cells) + " |");
            }
            sb.AppendLine();
            sb.AppendLine("## 전략마다 많이 한 활동(회차 평균 횟수, 위에서 8개)");
            sb.AppendLine();
            foreach (var g in results.GroupBy(r => r.Strategy))
            {
                var top = defs.Activities
                    .Select(a => (a.Name, Runs: g.Average(r => r.ActivityRuns.TryGetValue(a.Id, out int n) ? n : 0)))
                    .Where(x => x.Runs > 0).OrderByDescending(x => x.Runs).Take(8);
                sb.AppendLine($"- {g.Key}: " + string.Join(", ", top.Select(x => $"{x.Name} {x.Runs:0.#}")));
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
