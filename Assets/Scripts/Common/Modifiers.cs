using System.Collections.Generic;
using MysteryShop.Definitions;

// 회차 내 배율(규칙 6 특성 보정, 규칙 11 시작 혜택, 규칙 5 외출복). 특성·켠 혜택·입은 외출복의 보정을 한 목록으로 돌려준다.
// 활동 성장(ActivityResolver)과 가게 수입(EconomySystem)이 읽는다.
namespace MysteryShop.Common
{
    public static class Modifiers
    {
        public const string ActivityBonus = "activity_bonus";
        public const string ShopIncome = "shop_income";

        public static IEnumerable<TraitModifier> Active(GameContext ctx)
        {
            foreach (var traitId in ctx.State.Child.Traits)
            {
                var modifier = ctx.Defs.FindTrait(traitId)?.Modifier;
                if (modifier != null) yield return modifier;
            }
            foreach (var perkId in ctx.State.Perks)
            {
                var modifier = ctx.Defs.FindPerk(perkId)?.Modifier;
                if (modifier != null) yield return modifier;
            }
            // 입고 있는 외출복(규칙 5, 2026-11-24): 작아진 옷이면 Worn이 평상복을 돌려주므로 걸리지 않는다
            var worn = OutfitRules.Worn(ctx);
            if (worn != null && worn.Kind == OutfitDef.Outing && worn.Modifier != null) yield return worn.Modifier;
        }

        // 같은 종류(·대상)의 값을 곱해서 돌려준다. 없으면 1
        public static double Multiplier(GameContext ctx, string type, System.Func<TraitModifier, bool> matches = null)
        {
            double value = 1;
            foreach (var modifier in Active(ctx))
                if (modifier.Type == type && (matches == null || matches(modifier)))
                    value *= 1 + modifier.Value;   // [조정값] 특성표·시작 혜택표 modifier.value
            return value;
        }
    }
}
