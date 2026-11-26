using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 12: 계절 정산 3줄과 기록. 이번 턴의 보고(TurnReport)를 만들고, 그중 위에서부터 몇 개를 부모의 일기 문장으로 바꿔
// 육아 일기에 남긴다. 고르는 순서: 엔딩 열림 > 평판 단계 상승 > 새 손님 > 가장 많이 오른 능력치 > 돈 변화.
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

            state.Reports.Add(report);
            while (state.Reports.Count > balance.KeepReports) state.Reports.RemoveAt(0);               // [조정값] keepReports

            var lines = Lines(ctx, report).Take(balance.Lines).ToList();                              // [조정값] lines
            state.Diary.Add(new DiaryEntry { Turn = report.Turn, Season = report.Season, Age = state.Calendar.Age, Lines = lines });
            var season = ctx.Defs.FindSeason(report.Season);
            string image = season != null && season.WrapUp.TryGetValue(state.Calendar.AgeStage, out var wrap) ? wrap : null;
            ctx.Bus.Publish(new SeasonSummarized { Turn = report.Turn, Lines = lines, WrapUpImage = image });
            return report;
        }

        // 위에서부터 고르는 순서대로 일기 문장을 만든다.
        static IEnumerable<string> Lines(GameContext ctx, TurnReport report)
        {
            var templates = ctx.Defs.Balance.Highlight.Templates;
            foreach (var id in report.OpenedEndings)
                yield return Fill(ctx, templates, "ending", ("name", ctx.Defs.Endings.First(e => e.Id == id).Name));
            if (report.ReputationLevel > 0)
                yield return Fill(ctx, templates, "reputation", ("level", report.ReputationLevel.ToString()));
            foreach (var id in report.NewGuests)
            {
                string guest = Hangul.GuestName(ctx, id);
                yield return Fill(ctx, templates, "newGuest", ("name", guest), ("with", Hangul.With(guest)));
            }
            var top = report.StatDelta.Where(p => p.Value > 0).OrderByDescending(p => p.Value).FirstOrDefault();
            if (top.Key != null)
            {
                string stat = Hangul.StatName(ctx, top.Key);
                yield return Fill(ctx, templates, "stat", ("name", stat), ("subject", Hangul.Subject(stat)));
            }
            if (report.MoneyAfter != report.MoneyBefore)
                yield return Fill(ctx, templates, report.MoneyAfter > report.MoneyBefore ? "moneyUp" : "moneyDown",
                                  ("before", report.MoneyBefore.ToString()), ("after", report.MoneyAfter.ToString()));
        }

        static string Fill(GameContext ctx, Dictionary<string, string> templates, string key, params (string name, string value)[] values)
        {
            if (!templates.TryGetValue(key, out var text)) return key;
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
