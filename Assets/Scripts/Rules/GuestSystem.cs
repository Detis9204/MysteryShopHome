using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 4: 손님 방문 추첨, 의뢰, 선물. 친밀도 단계 상승과 에피소드 예약은 AddIntimacy 효과가 맡는다.
namespace MysteryShop.Rules
{
    public static class GuestSystem
    {
        // 가게 일 1회마다 손님 1명. 가중치 = 손님 기본 가중치 × 시간대의 손님 종류 가중치.
        public static GuestVisited Visit(GameContext ctx, IDecisionMaker decider, string band)
        {
            var kindWeights = ctx.Defs.Balance.Schedule.Bands.TryGetValue(band, out var def)
                ? def.GuestKindWeight : new Dictionary<string, int>();
            var guest = Draw(ctx, g => g.Weight * KindWeight(kindWeights, g.Kind));
            return guest == null ? null : Receive(ctx, decider, guest, band);
        }

        // 정산 후: 가게 일이 없던 턴에 이미 만난 손님(친밀도 포인트 > 0) 중 1명이 정해진 확률로 들른다.
        public static GuestVisited IdleVisit(GameContext ctx, IDecisionMaker decider)
        {
            if (!GameRandom.Roll(ctx.State, ctx.Defs.Balance.Guest.IdleVisitChance)) return null;
            var guest = Draw(ctx, g => ctx.State.GuestRelations.TryGetValue(g.Id, out int points) && points > 0 ? g.Weight : 0);
            return guest == null ? null : Receive(ctx, decider, guest, null);
        }

        // 선물: 좋아하는 선물이면 친밀도 +3, 아니면 +1. 인벤토리에 없으면 이유를 돌려준다.
        public static string GiveGift(GameContext ctx, string guestId, string itemId)
        {
            var guest = ctx.Defs.FindGuest(guestId);
            var item = ctx.Defs.Items.FirstOrDefault(i => i.Id == itemId);
            if (guest == null || item == null) return "알 수 없는 손님이나 물건";
            if (!ctx.State.Inventory.TryGetValue(itemId, out int count) || count <= 0) return $"{item.Name}이(가) 없어요";

            new AddItem(itemId, -1).Apply(ctx);
            var balance = ctx.Defs.Balance.Guest;
            int amount = item.LikedBy.Contains(guestId) ? balance.GiftLiked : balance.GiftNormal;
            new AddIntimacy(guestId, amount).Apply(ctx);
            ctx.Bus.Publish(new GiftGiven { GuestId = guestId, ItemId = itemId, Intimacy = amount });
            return null;
        }

        // 손님이 들러 의뢰를 맡기고 간다(규칙 4-2). 의뢰함이 가득 찼거나 그 손님의 의뢰가 이미 있으면 들르기만 한다.
        // 새 의뢰가 들어오는 방문만 응대 장면이고(턴당 최대 개수까지), 나머지는 알림으로 끝난다(규칙 4).
        static GuestVisited Receive(GameContext ctx, IDecisionMaker decider, GuestDef guest, string band)
        {
            var visit = new GuestVisited { GuestId = guest.Id, Band = band };
            var world = ctx.State.World;
            var open = world.OpenRequests;
            RequestDef request = null;
            if (open.Count < ctx.Defs.Balance.Request.MaxOpen && open.All(o => o.GuestId != guest.Id))   // [조정값] maxOpen
            {
                // 등장 조건을 채운 의뢰 중 하나(의뢰는 해결된 뒤 다시 나올 수 있다)
                var names = NameTable.From(ctx.Defs);
                var requests = ctx.Defs.Requests
                    .Where(r => r.Guest == guest.Id && ConditionParser.Parse(r.Appear, names).Root.IsMet(ctx))
                    .ToList();
                if (requests.Count > 0) request = requests[GameRandom.Range(ctx.State, requests.Count)];
            }
            if (request != null && world.GuestScenes < ctx.Defs.Balance.Guest.ScenesPerTurn)              // [조정값] scenesPerTurn
            {
                world.GuestScenes++;
                visit.Scene = true;
            }
            ctx.Bus.Publish(visit);

            if (request != null)
            {
                open.Add(new OpenRequest { RequestId = request.Id, GuestId = guest.Id, ReceivedTurn = ctx.State.Calendar.Turn });
                ctx.Bus.Publish(new RequestReceived { RequestId = request.Id, GuestId = guest.Id, Scene = visit.Scene });
            }
            return visit;
        }

        // 딸에게 맡긴 의뢰: 보상 금액 + 기본 성장 + 친밀도·평판 보너스 + 고른 방식의 효과
        public static RequestResolved ResolveByDaughter(GameContext ctx, IDecisionMaker decider, string requestId)
        {
            var open = ctx.State.World.OpenRequests.FirstOrDefault(o => o.RequestId == requestId);
            if (open == null) return null;
            var request = ctx.Defs.Requests.First(r => r.Id == requestId);
            var balance = ctx.Defs.Balance.Request;
            var names = NameTable.From(ctx.Defs);

            ctx.State.World.OpenRequests.Remove(open);
            int choice = ChoiceRunner.Present(ctx, decider, request.Id, request.Lines, request.Choices);
            EffectParser.Parse(request.Growth, names).Apply(ctx);                       // [조정값] 의뢰표 growth
            new AddMoney(request.Reward).Apply(ctx);                                     // [조정값] 의뢰표 reward
            new AddIntimacy(request.Guest, balance.DaughterIntimacy).Apply(ctx);         // [조정값] daughterIntimacy
            new AddReputation(balance.DaughterReputation).Apply(ctx);                    // [조정값] daughterReputation

            var result = new RequestResolved
            {
                RequestId = request.Id, GuestId = request.Guest, ByDaughter = true, Reward = request.Reward, Choice = choice,
            };
            ctx.Bus.Publish(result);
            return result;
        }

        // 정산: 접수하고 정해진 턴이 지난 의뢰는 부모가 알아서 해결한다(보상 금액 + 친밀도 조금)
        public static List<RequestResolved> ResolveDue(GameContext ctx)
        {
            var resolved = new List<RequestResolved>();
            var turn = ctx.State.Calendar.Turn;
            foreach (var open in ctx.State.World.OpenRequests.ToList())
            {
                var request = ctx.Defs.Requests.First(r => r.Id == open.RequestId);
                if (turn - open.ReceivedTurn < request.Deadline) continue;              // [조정값] 의뢰표 deadline

                ctx.State.World.OpenRequests.Remove(open);
                new AddMoney(request.Reward).Apply(ctx);
                new AddIntimacy(request.Guest, ctx.Defs.Balance.Request.ParentIntimacy).Apply(ctx);   // [조정값] parentIntimacy
                var result = new RequestResolved
                {
                    RequestId = request.Id, GuestId = request.Guest, ByDaughter = false, Reward = request.Reward, Choice = -1,
                };
                ctx.Bus.Publish(result);
                resolved.Add(result);
            }
            return resolved;
        }

        static GuestDef Draw(GameContext ctx, System.Func<GuestDef, int> weightOf)
        {
            var names = NameTable.From(ctx.Defs);
            var pool = ctx.Defs.Guests
                .Where(g => ConditionParser.Parse(g.Visit, names).Root.IsMet(ctx))
                .Select(g => (guest: g, weight: weightOf(g)))
                .Where(p => p.weight > 0)
                .ToList();
            int total = pool.Sum(p => p.weight);
            if (total == 0) return null;
            int roll = GameRandom.Range(ctx.State, total);
            foreach (var (guest, weight) in pool)
            {
                if (roll < weight) return guest;
                roll -= weight;
            }
            return null;
        }

        // 시간대 가중치 표가 비어 있으면 모든 종류 1, 표에 없는 종류도 1
        static int KindWeight(Dictionary<string, int> weights, string kind) =>
            weights.Count == 0 || !weights.TryGetValue(kind, out int w) ? 1 : w;
    }
}
