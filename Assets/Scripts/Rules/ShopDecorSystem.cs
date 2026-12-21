using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;

// 규칙 4·12: 가게 장식. 정산이 끝날 때 손님 선물을 받고, 선반에 놓을 선물을 고르고, 지금 보이는 장식과 키 재기 표시를 고친다.
// 무엇이 언제 보이는지는 장식표(decor)의 조건으로 정한다. 손님 선물은 받은 뒤 선반 칸 안에 들 때만 보인다.
namespace MysteryShop.Rules
{
    public static class ShopDecorSystem
    {
        public static void Update(GameContext ctx)
        {
            var decor = ctx.State.ShopDecor;
            var balance = ctx.Defs.Balance.Guest;

            // 1) 친밀도 단계에 이른 손님이 선물을 준다(손님마다 한 번)
            foreach (var guest in ctx.Defs.Guests)
            {
                if (string.IsNullOrEmpty(guest.Gift) || decor.GiftsReceived.Contains(guest.Id)) continue;
                if (Progress.IntimacyLevel(ctx, guest.Id) < balance.GiftLevel) continue;               // [조정값] giftLevel
                decor.GiftsReceived.Add(guest.Id);
                ctx.Bus.Publish(new GiftReceived { GuestId = guest.Id, DecorId = guest.Gift });
            }

            // 2) 선반: 받은 선물 중 친밀도가 높은 손님부터, 같으면 먼저 받은 순서로 칸 수만큼
            var shelf = decor.GiftsReceived
                .Select((guestId, order) => (guestId, order))
                .OrderByDescending(p => ctx.State.GuestRelations.TryGetValue(p.guestId, out int points) ? points : 0)
                .ThenBy(p => p.order)
                .Take(balance.GiftShelf)                                                               // [조정값] giftShelf
                .Select(p => ctx.Defs.FindGuest(p.guestId)?.Gift)
                .ToList();

            // 3) 지금 보이는 장식
            var slotOrder = (ctx.Defs.Balance.Ui?.DecorSlots ?? new List<DecorSlotDef>()).Select(x => x.Id).ToList();   // 칸 순서는 ui.decorSlots에 적힌 순서
            var visible = ctx.Defs.Decor
                .Where(d => ctx.Defs.DecorKind(d.Kind).Shelf ? shelf.Contains(d.Id) : EventRules.IsMet(ctx, d.Condition))
                .OrderBy(d => slotOrder.IndexOf(d.Slot))
                .ThenBy(d => d.Order)
                .Select(d => d.Id)
                .ToList();
            var changed = new DecorChanged
            {
                Added = visible.Except(decor.Visible).ToList(),
                Removed = decor.Visible.Except(visible).ToList(),
            };
            decor.Visible = visible;
            if (changed.Added.Count > 0 || changed.Removed.Count > 0) ctx.Bus.Publish(changed);

            // 4) 키 재기: 올해 나이의 줄이 없으면 긋는다(이사 온 날 9세 첫 줄, 해마다 봄에 한 줄)
            int age = ctx.State.Calendar.Age;
            if (!decor.HeightMarks.Contains(age))
            {
                decor.HeightMarks.Add(age);
                ctx.Bus.Publish(new HeightMarked { Age = age });
            }
        }
    }
}
