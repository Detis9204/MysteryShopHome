using System.Collections.Generic;
using System.Linq;
using MysteryShop.Definitions;

// 조건·효과 글을 한 줄로 쓰는 곳(풀어서 묻기·적용하기)과, 두 글이 서로 이어지는지 묻는 곳.
// 화면·규칙 코드가 글을 직접 뜯어 보지 않게 여기에 모은다(07 코드 정리 4·8).
namespace MysteryShop.Common
{
    public static class ContentUse
    {
        public static ICondition Condition(GameContext ctx, string text) =>
            ConditionParser.Parse(text, NameTable.From(ctx.Defs)).Root;

        public static bool IsMet(GameContext ctx, string text) => Condition(ctx, text).IsMet(ctx);

        public static void Apply(GameContext ctx, string text) =>
            EffectParser.Parse(text, NameTable.From(ctx.Defs)).Apply(ctx);

        // 조건 글이 그 능력치에 바라는 ‘이상’ 값(없으면 null). ‘또는’·‘아님’ 안쪽은 보지 않는다.
        public static int? StatNeed(GameDefinitions defs, string condition, string stat)
        {
            var names = NameTable.From(defs);
            string id = names.Resolve(stat ?? "");
            return Needs(ConditionParser.Parse(condition, names).Root)
                .Where(n => n.Stat == id).Select(n => (int?)n.Value).FirstOrDefault();
        }

        static IEnumerable<StatAtLeast> Needs(ICondition root)
        {
            if (root is StatAtLeast need) yield return need;
            else if (root is AllCondition all)
                foreach (var part in all.Parts)
                    foreach (var inner in Needs(part)) yield return inner;
        }

        // 효과 글이 켜거나 올리는 것(플래그·횟수)을 조건 글이 보고 있는가. 물건·상과 그 장식을 잇는 데 쓴다.
        public static bool Feeds(GameDefinitions defs, string effects, string condition)
        {
            var names = NameTable.From(defs);
            var given = EffectParser.Parse(effects, names).Atoms.Where(a => Linked(a.Kind)).ToList();
            if (given.Count == 0) return false;
            return ConditionParser.Parse(condition, names).Atoms
                .Any(c => Linked(c.Kind) && given.Any(g => g.Kind == c.Kind && g.Target == c.Target));
        }

        static bool Linked(string kind) => kind == "flag" || kind == "count";
    }
}
