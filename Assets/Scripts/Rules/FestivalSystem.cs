using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 7: 동네 축제. 축제 계절의 정산 뒤에 나이마다 한 번, 열린 부문 중 딸이 가장 자신 있는 부문에 나가 상을 받는다.
// 부문·기준·상 효과는 balance.json festival에 있다.
namespace MysteryShop.Rules
{
    public static class FestivalSystem
    {
        // 판정했으면 결과, 이번 턴에 축제가 없으면 null
        public static FestivalResult Run(GameContext ctx)
        {
            var festival = ctx.Defs.Balance.Festival;
            var calendar = ctx.State.Calendar;
            var results = ctx.State.World.FestivalResults;
            if (festival == null || festival.Entries == null || festival.Grades == null || festival.Grades.Count == 0) return null;
            if (calendar.Season != festival.Season || results.Any(r => r.Age == calendar.Age)) return null;

            var stages = ctx.Defs.Balance.Stages.Select(s => s.Id).ToList();
            int now = stages.IndexOf(calendar.AgeStage);
            var open = festival.Entries.Where(e => stages.IndexOf(e.FromStage) <= now).ToList();
            if (open.Count == 0) return null;

            // 가장 높은 능력치의 부문(같으면 표의 앞 부문)
            var entry = open.Aggregate((best, e) => Stat(ctx, e.Stat) > Stat(ctx, best.Stat) ? e : best);
            int score = Stat(ctx, entry.Stat) + GameRandom.Between(ctx.State, 0, festival.Luck);     // [조정값] festival.luck
            // 출품 준비(규칙 5 돈 쓸 곳): 준비 플래그가 있으면 점수를 더하고, 판정 뒤 준비는 사라진다
            if (!string.IsNullOrEmpty(festival.PrepFlag) && ctx.State.Flags.Remove(festival.PrepFlag))
                score += festival.PrepBonus;                                                              // [조정값] festival.prepBonus
            var grade = festival.Grades.Take(festival.Grades.Count - 1)
                .FirstOrDefault(g => g.Min != null && g.Min.TryGetValue(calendar.AgeStage, out int min) && score >= min)   // [조정값] grades.min
                ?? festival.Grades.Last();

            var previous = results.LastOrDefault();
            var result = new FestivalResult { Age = calendar.Age, Entry = entry.Id, Grade = grade.Id, Score = score };
            results.Add(result);
            EffectParser.Parse(grade.Effects, NameTable.From(ctx.Defs)).Apply(ctx);                     // [조정값] grades.effects

            var audience = ctx.Defs.Guests
                .Where(g => Progress.IntimacyLevel(ctx, g.Id) >= festival.AudienceLevel)                 // [조정값] festival.audienceLevel
                .Select(g => g.Id).ToList();
            ctx.Bus.Publish(new FestivalJudged
            {
                EntryId = entry.Id, GradeId = grade.Id, PrevGradeId = previous?.Grade, Score = score, Audience = audience,
            });
            return result;
        }

        static int Stat(GameContext ctx, string stat) => ctx.State.Child.Stats.TryGetValue(stat, out int v) ? v : 0;

        public static string EntryName(GameDefinitions defs, string id) =>
            defs.Balance.Festival?.Entries?.FirstOrDefault(e => e.Id == id)?.Name ?? id;

        public static string GradeName(GameDefinitions defs, string id) =>
            defs.Balance.Festival?.Grades?.FirstOrDefault(g => g.Id == id)?.Name ?? id;

        // 결과 알림 한 줄: ‘달리기 부문 · 은상 (작년 동상) · 관객: 복순 할머니’
        public static string Describe(GameDefinitions defs, FestivalJudged j)
        {
            string text = $"{EntryName(defs, j.EntryId)} 부문 · {GradeName(defs, j.GradeId)}";
            if (j.PrevGradeId != null) text += $" (작년 {GradeName(defs, j.PrevGradeId)})";
            if (j.Audience.Count > 0) text += " · 관객: " + string.Join(", ", j.Audience.Select(id => defs.FindGuest(id)?.Name ?? id));
            return text;
        }
    }
}
