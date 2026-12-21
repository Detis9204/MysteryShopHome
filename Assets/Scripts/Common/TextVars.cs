using System.Linq;

namespace MysteryShop.Common
{
    // 대사 속 변수: {parent} → 엄마/아빠, {child} → 아이 이름 (docs/05-characters.md 호칭 규칙)
    // {dream} → 지금 가장 가까운 엔딩의 꿈 한 줄(엔딩표 dream, 규칙 10)
    public static class TextVars
    {
        public static string Apply(GameContext ctx, string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var profile = ctx.State.Profile;
            text = text
                .Replace("{parent}", Words.Parent(ctx.Defs, profile.Parent))
                .Replace("{child}", profile.ChildName);
            if (text.Contains("{dream}")) text = text.Replace("{dream}", Apply(ctx, DreamLine(ctx)));
            return text;
        }

        // 꿈 이야기 고르기(규칙 10, 기본안): 아이의 바람을 채운 엔딩(order 순) → 열림 조건을 가장 많이 채운 엔딩
        // (같으면 order 순, 조건이 빈 엔딩은 빼고) → 조건이 빈 기본 엔딩. 숨김 엔딩과 dream이 빈 엔딩은 빼고 고른다.
        public static string DreamLine(GameContext ctx)
        {
            var candidates = ctx.Defs.Endings
                .Where(e => !e.Hidden && !string.IsNullOrEmpty(e.Dream))
                .OrderBy(e => e.Order)
                .ToList();
            if (candidates.Count == 0) return "";
            var wished = candidates.FirstOrDefault(e => !string.IsNullOrEmpty(e.ChildWish) && EventRules.IsMet(ctx, e.ChildWish));
            if (wished != null) return wished.Dream;
            var nearest = candidates
                .Where(e => !string.IsNullOrEmpty(e.Requires))
                .Select(e => (ending: e, ratio: EventRules.MetRatio(ctx, e.Requires)))
                .Where(p => p.ratio > 0)
                .OrderByDescending(p => p.ratio)
                .Select(p => p.ending)
                .FirstOrDefault();   // OrderByDescending는 같은 값끼리 순서를 지키므로 order 순
            if (nearest != null) return nearest.Dream;
            return (candidates.FirstOrDefault(e => string.IsNullOrEmpty(e.Requires)) ?? candidates[0]).Dream;
        }
    }
}
