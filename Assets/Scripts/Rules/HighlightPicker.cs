using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 12: 계절 정산 3줄과 기록. 이번 턴의 보고(TurnReport)를 만들고, 그중 위에서부터 몇 개를 부모의 일기 문장으로 바꿔
// 육아 일기에 남긴다. 고르는 순서: 엔딩 열림 > 평판 단계 상승 > 새 손님 > 처음 오른 숙련 > 처음 넘은 능력치 100 단위
// > 가장 많이 오른 능력치(나이대별 변형, 직전 턴과 다른 문장) > 돈 변화(평소와 다를 때만). 2026-12-09 반복 줄이기.
// 딸 생일 계절이면 가족 앨범에 사진 한 장(그때의 옷·계절·가게 장식)을 남긴다.
namespace MysteryShop.Rules
{
    // 턴을 시작할 때 찍어 두는 값(턴이 끝나면 비교해 보고를 만든다)
    public class TurnSnapshot
    {
        public int Turn;
        public string Season;
        public int Money;
        public int ReputationLevel;
        public Dictionary<string, int> Stats;
        public Dictionary<string, int> Mastery;
        public HashSet<string> MetGuests;
        public HashSet<string> OpenEndings;
    }

    public static class HighlightPicker
    {
        public static TurnSnapshot Snapshot(GameContext ctx, IEnumerable<string> openEndings)
        {
            var state = ctx.State;
            return new TurnSnapshot
            {
                Turn = state.Calendar.Turn,
                Season = state.Calendar.Season,
                Money = state.Wallet.Money,
                ReputationLevel = Progress.ReputationLevel(ctx),
                Stats = new Dictionary<string, int>(state.Child.Stats),
                Mastery = new Dictionary<string, int>(state.Child.Mastery),
                MetGuests = new HashSet<string>(state.GuestRelations.Where(p => p.Value > 0).Select(p => p.Key)),
                OpenEndings = new HashSet<string>(openEndings),
            };
        }

        // 턴이 끝날 때: 보고를 만들고 정산 3줄을 일기에 남긴다.
        public static TurnReport Summarize(GameContext ctx, TurnSnapshot before, IEnumerable<string> openEndingsNow,
                                           IEnumerable<string> activities)
        {
            var state = ctx.State;
            var balance = ctx.Defs.Balance.Highlight;
            var report = new TurnReport
            {
                Turn = before.Turn,
                Season = before.Season,
                MoneyBefore = before.Money,
                MoneyAfter = state.Wallet.Money,
                Activities = activities.ToList(),
            };
            foreach (var pair in state.Child.Stats)
            {
                int delta = pair.Value - (before.Stats.TryGetValue(pair.Key, out int old) ? old : 0);
                if (delta != 0) report.StatDelta[pair.Key] = delta;
            }
            int level = Progress.ReputationLevel(ctx);
            if (level > before.ReputationLevel) report.ReputationLevel = level;
            report.NewGuests = ctx.Defs.Guests
                .Where(g => state.GuestRelations.TryGetValue(g.Id, out int p) && p > 0 && !before.MetGuests.Contains(g.Id))
                .Select(g => g.Id).ToList();
            report.OpenedEndings = openEndingsNow.Where(id => !before.OpenEndings.Contains(id)).ToList();
            foreach (var pair in state.Child.Mastery)
                if (pair.Value > (before.Mastery != null && before.Mastery.TryGetValue(pair.Key, out int had) ? had : 1))
                    report.MasteryUp[pair.Key] = pair.Value;   // 숙련은 내려가지 않으므로 오른 단계는 늘 처음
            var marks = state.World.StatMilestones ?? (state.World.StatMilestones = new Dictionary<string, int>());
            foreach (var pair in state.Child.Stats)
            {
                int hundred = pair.Value / 100 * 100;
                if (hundred >= 100 && hundred > (marks.TryGetValue(pair.Key, out int mark) ? mark : 0))
                {
                    report.Milestones[pair.Key] = hundred;
                    marks[pair.Key] = hundred;
                }
            }
            // 돈 줄의 ‘평소’: 지금까지 남은 보고들의 평균 돈 변화(이번 보고를 넣기 전)
            var previous = state.Reports.ToList();
            var lastLines = state.Diary.Count > 0 ? state.Diary[state.Diary.Count - 1].Lines : new List<string>();

            state.Reports.Add(report);
            while (state.Reports.Count > balance.KeepReports) state.Reports.RemoveAt(0);               // [조정값] keepReports

            var lines = Lines(ctx, report, previous, lastLines).Take(balance.Lines).ToList();          // [조정값] lines
            state.Diary.Add(new DiaryEntry { Turn = report.Turn, Season = report.Season, Age = state.Calendar.Age, Lines = lines });
            var season = ctx.Defs.FindSeason(report.Season);
            string image = season != null && season.WrapUp.TryGetValue(state.Calendar.AgeStage, out var wrap) ? wrap : null;
            ctx.Bus.Publish(new SeasonSummarized { Turn = report.Turn, Lines = lines, WrapUpImage = image });
            return report;
        }

        // 위에서부터 고르는 순서대로 일기 문장을 만든다.
        static IEnumerable<string> Lines(GameContext ctx, TurnReport report, List<TurnReport> previous, List<string> lastLines)
        {
            var highlight = ctx.Defs.Balance.Highlight;
            var templates = highlight.Templates;
            foreach (var id in report.OpenedEndings)
                yield return Fill(ctx, templates, "ending", ("name", ctx.Defs.Endings.First(e => e.Id == id).Name));
            if (report.ReputationLevel > 0)
                yield return Fill(ctx, templates, "reputation", ("level", report.ReputationLevel.ToString()));
            foreach (var id in report.NewGuests)
            {
                string guest = Hangul.GuestName(ctx, id);
                yield return Fill(ctx, templates, "newGuest", ("name", guest), ("with", Hangul.With(guest)));
            }
            foreach (var pair in report.MasteryUp)
            {
                string activity = ctx.Defs.FindActivity(pair.Key)?.Name ?? pair.Key;
                yield return Fill(ctx, templates, "masteryUp", ("activity", activity), ("level", pair.Value.ToString()));
            }
            foreach (var pair in report.Milestones)
            {
                string stat = Hangul.StatName(ctx, pair.Key);
                yield return Fill(ctx, templates, "statMilestone", ("name", stat), ("subject", Hangul.Subject(stat)), ("value", pair.Value.ToString()));
            }
            // 100 단위 줄로 이미 쓴 능력치는 빼고 가장 많이 오른 것
            var top = report.StatDelta.Where(p => p.Value > 0 && !report.Milestones.ContainsKey(p.Key)).OrderByDescending(p => p.Value).FirstOrDefault();
            if (top.Key != null)
                yield return StatLine(ctx, report, top.Key, lastLines);
            int delta = report.MoneyAfter - report.MoneyBefore;
            if (delta != 0 && UnusualMoney(highlight, delta, previous))
                yield return Fill(ctx, templates, delta > 0 ? "moneyUp" : "moneyDown",
                                  ("before", report.MoneyBefore.ToString()), ("after", report.MoneyAfter.ToString()));
        }

        // 능력치 줄: "<능력치>.<나이대>" 변형이 있으면 그것, 없으면 "<나이대>" 변형, 그것도 없으면 templates.stat.
        // 직전 턴 일기와 같은 문장은 빼고, 남은 것 중 턴 번호로 돌려 고른다(난수를 쓰지 않음).
        static string StatLine(GameContext ctx, TurnReport report, string statId, List<string> lastLines)
        {
            var highlight = ctx.Defs.Balance.Highlight;
            string stat = Hangul.StatName(ctx, statId);
            var values = new[] { ("name", stat), ("subject", Hangul.Subject(stat)), ("object", Hangul.Object(stat)) };
            string stage = ctx.State.Calendar.AgeStage;
            var lines = highlight.StatLines;   // [조정값] highlight.statLines
            List<string> variants = null;
            if (lines != null && !(lines.TryGetValue($"{statId}.{stage}", out variants) && variants.Count > 0))
                lines.TryGetValue(stage, out variants);
            if (variants == null || variants.Count == 0) return Fill(ctx, highlight.Templates, "stat", values);
            var filled = variants.Select(v => FillText(ctx, v, values)).ToList();
            var fresh = filled.Where(line => !lastLines.Contains(line)).ToList();
            if (fresh.Count == 0) fresh = filled;
            return fresh[report.Turn % fresh.Count];
        }

        // 돈 줄은 평소와 다를 때만: 지난 보고가 있고, 돈이 줄었거나 지난 평균 변화와 moneyUnusual 이상 다를 때
        static bool UnusualMoney(HighlightBalance highlight, int delta, List<TurnReport> previous)
        {
            if (previous.Count == 0) return false;
            if (delta < 0) return true;
            double usual = previous.Average(r => r.MoneyAfter - r.MoneyBefore);
            return System.Math.Abs(delta - usual) >= highlight.MoneyUnusual;   // [조정값] highlight.moneyUnusual
        }

        static string Fill(GameContext ctx, Dictionary<string, string> templates, string key, params (string name, string value)[] values)
        {
            if (!templates.TryGetValue(key, out var text)) return key;
            return FillText(ctx, text, values);
        }

        static string FillText(GameContext ctx, string text, params (string name, string value)[] values)
        {
            foreach (var (name, value) in values) text = text.Replace("{" + name + "}", value);
            return TextVars.Apply(ctx, text);
        }

        // 딸 생일 계절이면 가족 앨범에 한 장(그 나이에 한 번)
        public static void TakeBirthdayPhoto(GameContext ctx)
        {
            var state = ctx.State;
            var calendar = state.Calendar;
            if (calendar.Season != state.Profile.ChildBirthSeason || state.Album.Any(p => p.Age == calendar.Age)) return;
            state.Album.Add(new AlbumPhoto
            {
                Turn = calendar.Turn,
                Age = calendar.Age,
                Season = calendar.Season,
                AgeStage = calendar.AgeStage,
                Outfit = OutfitRules.Worn(ctx)?.Id ?? ctx.Defs.Balance.Wardrobe.DefaultOutfit,
                Decor = state.ShopDecor.Visible.ToList(),
            });
            ctx.Bus.Publish(new PhotoTaken { Age = calendar.Age });
        }
    }
}
