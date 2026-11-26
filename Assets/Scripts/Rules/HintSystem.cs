using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;

// 규칙 10: 진행 안내. 조건의 Describe()로 만든 힌트 문장을 모은다. 상태를 바꾸지 않는다.
namespace MysteryShop.Rules
{
    public static class HintSystem
    {
        // 가까워진 엔딩(상태 화면): 열린 엔딩 + 못 연 엔딩 중 조건을 많이 채운 것. 정해진 연령 단계부터 보인다.
        // 아직 보일 때가 아니면 null.
        public static List<EndingOption> NearEndings(GameContext ctx, List<EndingOption> options)
        {
            var balance = ctx.Defs.Balance.Hint;
            var stages = ctx.Defs.Balance.Stages.Select(s => s.Id).ToList();
            if (stages.IndexOf(ctx.State.Calendar.AgeStage) < stages.IndexOf(balance.NearEndingFrom)) return null;   // [조정값] nearEndingFrom
            var near = options.Where(o => o.Open).ToList();
            near.AddRange(options
                .Where(o => !o.Open)
                .Select(o => (option: o, ratio: EventRules.MetRatio(ctx, ctx.Defs.Endings.First(e => e.Id == o.Id).Requires)))
                .OrderByDescending(p => p.ratio)
                .Take(balance.NearEndingCount)                                                    // [조정값] nearEndingCount
                .Select(p => p.option));
            return near;
        }

        // 손님 도감의 다음 친밀도 단계 힌트(규칙 10): 무엇을 하면 더 가까워지는지 말로. numbers면 남은 점수도.
        // 손님 돕기 활동(효과에 guest:<id>+가 있는 활동)과 좋아하는 선물을 데이터에서 찾는다.
        public static List<string> NextIntimacy(GameContext ctx, string guestId, bool numbers)
        {
            var hints = new List<string>();
            var guest = ctx.Defs.FindGuest(guestId);
            if (guest == null) return hints;
            var balance = ctx.Defs.Balance;
            int level = Progress.IntimacyLevel(ctx, guestId);
            if (level >= balance.Prototype.IntimacyMaxLevel)
            {
                hints.Add("더없이 가까운 사이가 되었어요");
                return hints;
            }
            hints.Add(new IntimacyAtLeast(guestId, level + 1).Describe(ctx));
            var help = ctx.Defs.Activities.FirstOrDefault(a => (a.Effects ?? "").Contains($"guest:{guestId}+"));
            hints.Add(help != null ? $"‘{help.Name}’{Particle(help.Name)} 하면 더 가까워져요" : "가게 일을 하다 자주 만나면 가까워져요");
            var liked = ctx.Defs.Items.FirstOrDefault(i => i.Id == guest.Likes);
            if (liked != null) hints.Add($"좋아하는 선물 ‘{liked.Name}’{Particle(liked.Name)} 주면 더 기뻐해요");
            if (numbers)
            {
                ctx.State.GuestRelations.TryGetValue(guestId, out int points);
                var thresholds = balance.Guest.IntimacyThresholds;
                if (level + 1 < thresholds.Count) hints.Add($"다음 단계까지 {thresholds[level + 1] - points}");
            }
            return hints;
        }

        static string Particle(string word) => Hangul.Object(word).Substring(word.Length);   // 을/를만

        // 이야기 듣기 힌트 후보: 아직 못 연 엔딩의 힌트 + 만난 손님의 다음 친밀도 단계 힌트
        public static List<string> ListenPool(GameContext ctx, IEnumerable<EndingOption> endings)
        {
            var hints = endings.Where(o => !o.Open && o.Hint != "").Select(o => $"‘{o.Name}’: {o.Hint}").ToList();
            int maxLevel = ctx.Defs.Balance.Prototype.IntimacyMaxLevel;
            foreach (var guest in ctx.Defs.Guests)
            {
                if (!ctx.State.GuestRelations.TryGetValue(guest.Id, out int points) || points <= 0) continue;
                int level = Progress.IntimacyLevel(ctx, guest.Id);
                if (level < maxLevel) hints.Add(new IntimacyAtLeast(guest.Id, level + 1).Describe(ctx));
            }
            return hints;
        }
    }
}
