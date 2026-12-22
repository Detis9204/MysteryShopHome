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

        // 인사 방문(규칙 4, 2026-12-09): 처음 greetYears년 동안 정산 때 아직 못 만난 손님(친밀도 포인트 0) 한 명이 들러 친밀도 1단계가 된다.
        // 가게 일을 하지 않은 턴에도 온다. 1단계 에피소드가 소개 이벤트로 이어진다.
        public static GuestVisited GreetVisit(GameContext ctx)
        {
            var balance = ctx.Defs.Balance;
            if (ctx.State.Calendar.Turn > balance.Guest.GreetYears * balance.Prototype.Seasons.Count) return null;   // [조정값] guest.greetYears
            var guest = Draw(ctx, g => Unmet(ctx, g.Id) ? g.Weight : 0);
            return guest == null ? null : Meet(ctx, guest, null, GuestVisited.Greeting);
        }

        // 외출에서 처음 만나기(규칙 4, 2026-12-09): 손님표 meetAt이 이 장소인 못 만난 손님을 정해진 확률로 만난다(외출 한 번에 한 명).
        // 그 시간대의 손님 종류 가중치가 0이면 만나지 않는다(가게 방문과 같은 낮·저녁 구분).
        public static GuestVisited MeetOnOuting(GameContext ctx, string location, string band)
        {
            if (string.IsNullOrEmpty(location)) return null;
            var kindWeights = ctx.Defs.Balance.Schedule.Bands.TryGetValue(band, out var def)
                ? def.GuestKindWeight : new Dictionary<string, int>();
            if (!ctx.Defs.Guests.Any(g => g.MeetAt == location && Unmet(ctx, g.Id))) return null;
            if (!GameRandom.Roll(ctx.State, ctx.Defs.Balance.Guest.OutingMeetChance)) return null;   // [조정값] guest.outingMeetChance
            var guest = Draw(ctx, g => g.MeetAt == location && Unmet(ctx, g.Id) && KindWeight(kindWeights, g.Kind) > 0 ? g.Weight : 0);
            return guest == null ? null : Meet(ctx, guest, band, GuestVisited.Outing);
        }

        static bool Unmet(GameContext ctx, string guestId) =>
            !ctx.State.GuestRelations.TryGetValue(guestId, out int points) || points <= 0;

        // 처음 만남: 알린 뒤 친밀도를 1단계 기준까지 올린다(단계 에피소드 예약은 AddIntimacy가 맡음)
        static GuestVisited Meet(GameContext ctx, GuestDef guest, string band, string meeting)
        {
            var visit = new GuestVisited { GuestId = guest.Id, Band = band, Meeting = meeting };
            ctx.Bus.Publish(visit);
            RaiseToFirstLevel(ctx, guest);
            return visit;
        }

        static void RaiseToFirstLevel(GameContext ctx, GuestDef guest)
        {
            var thresholds = ctx.Defs.Balance.Guest.IntimacyThresholds;
            ctx.State.GuestRelations.TryGetValue(guest.Id, out int points);
            int need = (thresholds.Count > 1 ? thresholds[1] : 1) - points;
            if (need > 0) new AddIntimacy(guest.Id, need).Apply(ctx);
        }

        // 이번 턴에 이 손님에게 선물을 더 줄 수 있는지(규칙 4). 화면도 같은 판정을 쓴다.
        public static bool CanGift(GameContext ctx, string guestId)
        {
            int max = ctx.Defs.Balance.Guest.GiftPerTurn;   // [조정값] giftPerTurn, 0이면 제한 없음
            if (max <= 0) return true;
            var given = ctx.State.World.GiftsThisTurn;
            return given == null || !given.TryGetValue(guestId, out int gave) || gave < max;
        }

        // 선물: 좋아하는 선물이면 친밀도가 더 많이 오른다(값은 balance.json). 인벤토리에 없으면 이유를 돌려준다.
        public static string GiveGift(GameContext ctx, string guestId, string itemId)
        {
            var guest = ctx.Defs.FindGuest(guestId);
            var item = ctx.Defs.Items.FirstOrDefault(i => i.Id == itemId);
            if (guest == null || item == null) return "알 수 없는 손님이나 물건";
            if (!ctx.State.Inventory.TryGetValue(itemId, out int count) || count <= 0) return $"{item.Name}이(가) 없어요";

            var balance = ctx.Defs.Balance.Guest;
            if (!CanGift(ctx, guestId)) return $"{guest.Name}에게는 이번 계절에 이미 선물했어요";
            var given = ctx.State.World.GiftsThisTurn ??= new Dictionary<string, int>();
            given.TryGetValue(guestId, out int gave);
            given[guestId] = gave + 1;

            new AddItem(itemId, -1).Apply(ctx);
            int amount = item.LikedBy.Contains(guestId) ? balance.GiftLiked : balance.GiftNormal;
            new AddIntimacy(guestId, amount).Apply(ctx);
            ctx.Bus.Publish(new GiftGiven { GuestId = guestId, ItemId = itemId, Intimacy = amount });
            return null;
        }

        // 손님이 들러 의뢰를 맡기고 간다(규칙 4-2). 의뢰함이 가득 찼거나 그 손님의 의뢰가 이미 있으면 들르기만 한다.
        // 새 의뢰가 들어오는 방문만 응대 장면이고(턴당 최대 개수까지), 나머지는 알림으로 끝난다(규칙 4).
        static GuestVisited Receive(GameContext ctx, IDecisionMaker decider, GuestDef guest, string band)
        {
            // 가게에 처음 들른 손님도 인사 방문처럼 친밀도 1단계가 된다(규칙 4, 04 278): 인사 방문 기간 뒤에 오기 시작하는 손님과도 가까워질 수 있게
            bool first = Unmet(ctx, guest.Id);
            var visit = new GuestVisited { GuestId = guest.Id, Band = band, Meeting = first ? GuestVisited.Shop : null };
            var world = ctx.State.World;
            var open = world.OpenRequests;
            RequestDef request = null;
            if (open.Count < ctx.Defs.Balance.Request.MaxOpen && open.All(o => o.GuestId != guest.Id))   // [조정값] maxOpen
            {
                // 등장 조건을 채운 의뢰 중 하나(의뢰는 해결된 뒤 다시 나올 수 있다)
                var requests = ctx.Defs.Requests
                    .Where(r => r.Guest == guest.Id && ContentUse.IsMet(ctx, r.Appear))
                    .ToList();
                if (requests.Count > 0) request = requests[GameRandom.Range(ctx.State, requests.Count)];
            }
            if (request != null && world.GuestScenes < ctx.Defs.Balance.Guest.ScenesPerTurn)              // [조정값] scenesPerTurn
            {
                world.GuestScenes++;
                visit.Scene = true;
            }
            ctx.Bus.Publish(visit);
            if (first) RaiseToFirstLevel(ctx, guest);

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

            ctx.State.World.OpenRequests.Remove(open);
            int choice = ChoiceRunner.Present(ctx, decider, request.Id, request.Lines, request.Choices);
            ContentUse.Apply(ctx, request.Growth);                       // [조정값] 의뢰표 growth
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
            var pool = ctx.Defs.Guests
                .Where(g => ContentUse.IsMet(ctx, g.Visit))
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
