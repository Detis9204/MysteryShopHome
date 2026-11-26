using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 11 시작 혜택(2026-11-20): 엔딩마다 쌓이는 추억 포인트 안에서 새 게임마다 혜택을 골라 켠다.
// 열림 조건은 다회차 기록(meta:·runs>=)으로만 판정한다. 시작 효과는 새 게임 직후 한 번, 배율은 회차 내내(Modifiers가 읽음).
namespace MysteryShop.Rules
{
    public class PerkOption
    {
        public PerkDef Perk;
        public bool Open;
        public string Hint;   // 잠겼을 때 보일 말
    }

    public static class PerkSystem
    {
        // 추억 포인트가 있으면(2회차부터) 새 게임에 혜택 단계가 나온다
        public static bool HasStep(MetaProgress meta) => meta != null && meta.MemoryPoints > 0;

        // 혜택표 순서대로 열림 여부와 힌트
        // numbers: ‘숫자 자세히’면 잠긴 힌트를 숫자 설명으로(‘끝낸 이야기 2번 이상’)
        public static List<PerkOption> Options(GameDefinitions defs, MetaProgress meta, bool numbers = false)
        {
            var probe = new GameContext(defs, new GameState(), meta ?? new MetaProgress());
            var names = NameTable.From(defs);
            return defs.Perks.Select(perk =>
            {
                var unlock = ConditionParser.Parse(perk.Unlock, names).Root;
                bool open = unlock.IsMet(probe);
                return new PerkOption
                {
                    Perk = perk,
                    Open = open,
                    Hint = open ? "" : numbers ? unlock.DescribeNumbers(probe) : (string.IsNullOrWhiteSpace(perk.Hint) ? unlock.Describe(probe) : perk.Hint),
                };
            }).ToList();
        }

        public static int Cost(GameDefinitions defs, IEnumerable<string> perkIds) =>
            perkIds.Distinct().Select(defs.FindPerk).Where(p => p != null).Sum(p => p.Cost);

        public static int Remaining(GameDefinitions defs, MetaProgress meta, IEnumerable<string> perkIds) =>
            (meta?.MemoryPoints ?? 0) - Cost(defs, perkIds);

        // 고른 혜택 중 열린 것만, 비용 합이 총 포인트를 넘지 않게 앞에서부터 켠다. 켠 혜택 id를 돌려준다.
        public static List<string> Choose(GameDefinitions defs, MetaProgress meta, IEnumerable<string> perkIds)
        {
            var open = new HashSet<string>(Options(defs, meta).Where(o => o.Open).Select(o => o.Perk.Id));
            var chosen = new List<string>();
            int left = meta?.MemoryPoints ?? 0;
            foreach (var id in (perkIds ?? Enumerable.Empty<string>()).Distinct())
            {
                var perk = defs.FindPerk(id);
                if (perk == null || !open.Contains(id) || perk.Cost > left) continue;
                chosen.Add(id);
                left -= perk.Cost;
            }
            return chosen;
        }

        // 새 게임 직후: 켠 혜택을 회차 상태에 남기고 시작 효과를 한 번 적용한다.
        public static List<string> Apply(GameContext ctx, IEnumerable<string> perkIds)
        {
            var chosen = Choose(ctx.Defs, ctx.Meta, perkIds);
            if (chosen.Count == 0) return chosen;
            var names = NameTable.From(ctx.Defs);
            foreach (var id in chosen)
            {
                ctx.State.Perks.Add(id);
                EffectParser.Parse(ctx.Defs.FindPerk(id).Start, names).Apply(ctx);   // [조정값] 시작 혜택표 start
            }
            ctx.Bus.Publish(new PerksApplied { PerkIds = chosen });
            return chosen;
        }

        public static string Names(GameDefinitions defs, IEnumerable<string> perkIds) =>
            string.Join(", ", perkIds.Select(id => defs.FindPerk(id)?.Name ?? id));
    }
}
