using System;
using MysteryShop.Common;

// 규칙 5: 정산의 수입·지출. 수업료와 수당은 활동을 실행할 때 ActivityResolver가 처리한다.
namespace MysteryShop.Rules
{
    public static class EconomySystem
    {
        // 가게 고정 수입 → 생활비 순서(규칙 2의 처리 순서)
        public static IncomeSettled Settle(GameContext ctx)
        {
            var economy = ctx.Defs.Balance.Economy;
            int bonus = Math.Min(Progress.ReputationLevel(ctx) * economy.IncomePerReputationLevel, economy.IncomePerReputationMax);
            // 가게 수입 보정(shop_income, 특성·시작 혜택, 규칙 11): × (1 + value), 반올림
            int income = (int)Math.Floor((economy.ShopBaseIncome + bonus) * Modifiers.Multiplier(ctx, Modifiers.ShopIncome) + 0.5);
            var result = new IncomeSettled { ShopIncome = income, LivingCost = economy.LivingCost };

            new AddMoney(result.ShopIncome).Apply(ctx);
            new AddMoney(-result.LivingCost).Apply(ctx);

            ctx.Bus.Publish(result);
            return result;
        }

        // 아이템 구매(시장, 규칙 5). 파는 조건(sell)을 채운 물건만 산다. 살 수 없으면 이유를 돌려준다.
        // 의상은 옷장에 들어가고(한 벌만), 가게 꾸미기(category decor)는 사는 즉시 use 효과를 적용한다(장식 조건이 읽음).
        public static string Buy(GameContext ctx, string itemId)
        {
            var item = System.Linq.Enumerable.FirstOrDefault(ctx.Defs.Items, i => i.Id == itemId);
            if (item == null) return $"알 수 없는 물건 '{itemId}'";
            if (item.Sell == null) return "시장에서 팔지 않는 물건이에요";   // 손님 선물 옷 등(2026-11-26)
            if (!EventRules.IsMet(ctx, item.Sell)) return "지금은 팔지 않아요";
            if (item.Outfit != null && ctx.State.Wardrobe.Owned.Contains(item.Outfit)) return "이미 가진 옷이에요";
            if (item.Category == DecorCategory && ctx.State.Inventory.TryGetValue(itemId, out int had) && had > 0) return "이미 꾸몄어요";
            if (ctx.State.Wallet.Money < item.Price) return "돈이 모자라요";
            new AddMoney(-item.Price).Apply(ctx);
            // 준비·서비스(service)는 사는 즉시 쓰고 소지품에 남기지 않는다(여러 번 살 수 있음, 2026-11-24)
            if (item.Category != ServiceCategory) new AddItem(itemId, 1).Apply(ctx);
            if (item.Outfit != null) ctx.State.Wardrobe.Owned.Add(item.Outfit);
            if (item.Category == DecorCategory || item.Category == ServiceCategory) EffectParser.Parse(item.Use, NameTable.From(ctx.Defs)).Apply(ctx);
            ctx.Bus.Publish(new ItemBought { ItemId = itemId, Price = item.Price });
            return null;
        }

        public const string DecorCategory = "decor";
        public const string ServiceCategory = "service";
    }
}
