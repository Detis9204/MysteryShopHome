using System.Linq;
using MysteryShop.Definitions;

// 지금 입은 옷(규칙 5). 옷 고르기·가족 앨범·딸 그림 조합이 함께 쓴다.
// Child.Outfit이 비어 있으면 계절 평상복을 저절로 입고, 고른 옷이 이번 연령 단계의 가진 옷이 아니면(작아진 옷) 역시 계절 평상복이다.
namespace MysteryShop.Common
{
    public static class OutfitRules
    {
        public static OutfitDef CasualFor(GameDefinitions defs, string stage, string season) =>
            defs.Outfits.FirstOrDefault(o => o.Stage == stage && defs.OutfitKind(o.Kind).Seasonal && o.Season == season);

        // 장면 옷(이벤트표 outfit, wardrobe.sickOutfit): 지금 단계의 <단계>_<이름> 복장. 없으면 null(입은 옷 그대로)
        public static OutfitDef ForScene(GameDefinitions defs, string stage, string name) =>
            string.IsNullOrEmpty(name) ? null : defs.Outfits.FirstOrDefault(o => o.Id == $"{stage}_{name}");

        public static OutfitDef Worn(GameContext ctx)
        {
            var state = ctx.State;
            string chosen = state.Child.Outfit;
            var outfit = chosen == null ? null : ctx.Defs.Outfits.FirstOrDefault(o => o.Id == chosen);
            if (outfit != null && outfit.Stage == state.Calendar.AgeStage && state.Wardrobe.Owned.Contains(outfit.Id)) return outfit;
            return CasualFor(ctx.Defs, state.Calendar.AgeStage, state.Calendar.Season);
        }
    }
}
