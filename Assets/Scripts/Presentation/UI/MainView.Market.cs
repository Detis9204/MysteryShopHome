using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using UnityEngine;
using UnityEngine.UIElements;

// 시장·옷장·소지품(docs/08-ui.md 4-10, 시안 12). 일정을 짜는 중에도 열 수 있고 AP를 쓰지 않는다.
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        string marketTab = "market";
        string marketPick;       // 고른 물건(시장·소지품) 또는 옷(옷장)
        string tryOn;            // 입혀 보기 중인 옷
        string giftGuest;        // 소지품에서 선물할 손님

        static readonly (string id, string name)[] MarketTabs = { ("market", "시장"), ("wardrobe", "옷장"), ("items", "소지품") };

        VisualElement MarketScreen()
        {
            var ctx = S.Ctx;
            var scene = PaperScene();
            var hud = TopBar();
            foreach (var (id, name) in MarketTabs)
            {
                var tab = Ui.PillButton(name, () => { marketTab = id; marketPick = null; tryOn = null; Refresh(); });
                if (marketTab == id) tab.AddToClassList("pill-on");
                hud.Add(tab);
            }
            hud.Add(Ui.Box("spacer"));
            hud.Add(Pill($"돈 {ctx.State.Wallet.Money}", "pill-light"));
            hud.Add(Ui.PillButton("닫기", () => { tryOn = null; Open(Window.None); }));
            scene.Add(hud);

            var left = Place(new ScrollView(ScrollViewMode.Vertical), 48, 120, 1170, 920);
            left.AddToClassList("card");
            left.AddToClassList("card-main");   // 원목 틀은 이 판 하나(08 5-0-2)
            var right = Place(Ui.Box("card", "col"), 1242, 120, 630, 920);
            if (marketTab == "market") FillMarket(left, right);
            else if (marketTab == "wardrobe") FillWardrobe(left, right);
            else FillItems(left, right);
            if (S.Notice != "") right.Add(Spaced(Ui.Text(S.Notice, "text-sub", "text-accent")));
            scene.Add(left);
            scene.Add(right);
            return scene;
        }

        VisualElement Grid(VisualElement parent)
        {
            var grid = Ui.Box("row");
            grid.style.flexWrap = Wrap.Wrap;
            parent.Add(grid);
            return grid;
        }

        // figureStage: 옷장 카드(2026-12-09). 카드를 키우고 딸 그림의 위 빈 곳을 잘라 옷이 크게 보이게 한다
        Button ItemCard(string title, string line, string art, bool locked, System.Action click, bool picked, string figureStage = null)
        {
            var card = Ui.CardButton(click, picked, null, "card-act");
            card.style.width = 255;
            card.style.height = figureStage != null ? 330 : 230;
            card.style.marginBottom = 16;
            var picture = Art(art) ?? Art(CharacterArt.OutfitStandName(art));   // 복장 조각 그림이 없으면 그 옷의 스탠딩(04 209)
            var top = Ui.Box("card-art");
            if (picture != null && figureStage != null) FigurePicture(top, picture, figureStage);
            else if (picture != null) Picture(top, picture).style.position = Position.Relative;
            else top.Add(Ui.Text(locked ? "?" : IdOr(art, "")));
            card.Add(top);
            card.Add(Ui.Box("card-name", "col").With(Ui.Text(title), Ui.Text(line, "text-small")));
            if (locked) card.SetEnabled(false);
            return card;
        }

        // ── 시장: 고르면 오른쪽에 입혀 보기·값·사면 남는 돈 ──

        void FillMarket(VisualElement left, VisualElement right)
        {
            left.Add(Ui.Heading($"마을 시장 · {SeasonName(S.Ctx.State.Calendar.Season)} 상품"));
            left.Add(Ui.Text("스케줄 짜는 중에도 열 수 있어요 · AP를 쓰지 않아요", "text-soft", "text-small"));
            var grid = Grid(left);
            grid.style.marginTop = 14;
            foreach (var (item, locked, hint) in S.MarketItems())
            {
                string line = locked ? hint : $"{item.Price} · {CategoryName(item.Category)}";
                grid.Add(ItemCard(item.Name, line, ItemArt(item), locked, () => { marketPick = item.Id; tryOn = null; Refresh(); }, marketPick == item.Id));
            }

            var picked = S.Defs.Items.FirstOrDefault(i => i.Id == marketPick);
            if (picked == null)
            {
                right.Add(Ui.Text("물건을 고르면 여기에 자세히 보여요", "text-soft"));
                right.style.height = StyleKeyword.Auto;   // 고른 것이 없으면 내용만큼(04 214)
                return;
            }
            var head = Ui.Box("row");
            if (picked.Outfit != null) head.Add(InlineDaughter(tryOn));
            var info = Ui.Box("col", "grow").With(
                Ui.Text(picked.Name, "text-big"),
                Ui.Text(CategoryName(picked.Category), "text-soft", "text-sub"),
                Spaced(Ui.Text($"값 {picked.Price}", "text-sub")));
            // 효과 한 줄(03 설명 두 가지): ‘숫자 자세히’가 꺼져 있으면 말, 켜져 있으면 숫자
            string effect = ContentText.Effects(S.Ctx, picked.Use, S.ShowNumbers);
            var wornBonus = picked.Outfit != null ? S.Defs.Outfits.FirstOrDefault(o => o.Id == picked.Outfit)?.Modifier : null;
            if (wornBonus != null) effect = ContentText.Modifier(S.Ctx, wornBonus, S.ShowNumbers) + " (입고 있는 동안)";
            // 앞말은 이름표에서: itemLead는 혼자서도 보이고, itemEffectLead는 효과가 있을 때만 붙는다
            string lead = Words.OrEmpty(S.Defs, Words.ItemLead, picked.Category);
            if (lead == "" && effect != "") lead = Words.OrEmpty(S.Defs, Words.ItemEffectLead, picked.Category);
            string effectLine = lead == "" ? effect : effect == "" ? lead : $"{lead} · {effect}";
            if (effectLine != "") info.Add(Ui.Text(effectLine, "text-sub"));
            if (picked.LikedBy.Count > 0) info.Add(Ui.Text($"좋아하는 손님 · {string.Join(", ", picked.LikedBy.Select(S.GuestName))}", "text-sub"));
            head.Add(info);
            right.Add(head);
            int money = S.Ctx.State.Wallet.Money;
            // 08-ui 4-10: 지금 짠 일정대로라면 활동이 끝난 뒤 얼마가 남는지(일정 화면의 예상 돈과 같은 기준)도 함께
            var moneyCard = Ui.Box("wrap-card").With(Ui.Text($"사면 남는 돈 {money} → {money - picked.Price}", "text-sub"));
            if (S.Plan != null)
                moneyCard.Add(Ui.Text($"지금 일정대로라면 활동 뒤 {S.Preview().Money - picked.Price}", "text-soft", "text-small"));
            right.Add(Spaced(moneyCard));
            var buttons = Spaced(Ui.Box("row"));
            if (picked.Outfit != null)
                buttons.Add(Ui.PlainButton("입혀 보기만", () => { tryOn = picked.Outfit; Refresh(); }, "grow"));
            var buy = Ui.GoButton($"사기 · {picked.Price}", () => { S.Buy(picked.Id); Refresh(); }, "grow");
            buy.style.marginLeft = 12;
            buttons.Add(buy);
            right.Add(buttons);
        }

        string CategoryName(string category) => Word(Words.ItemCategory, category);

        string ItemArt(ItemDef item)
        {
            if (item.Outfit != null) return S.Defs.Outfits.FirstOrDefault(o => o.Id == item.Outfit)?.Image ?? item.Id;
            if (S.Defs.ItemCategory(item.Category).DecorArt)
            {
                var decor = S.Defs.Decor.FirstOrDefault(d => ContentUse.Feeds(S.Defs, item.Use, d.Condition));   // 물건이 켜는 것을 보는 장식
                return decor?.Image ?? item.Id;
            }
            return ArtName(ArtNames.ItemProp, ("item", item.Id));
        }

        VisualElement InlineDaughter(string outfit)
        {
            // 머리 위 빈 곳을 잘라 칸을 사람으로 채운다(04 264). 그림이 없으면 예전처럼 자리 표시
            var pictures = DaughterTextures(null, outfit);
            VisualElement box;
            if (pictures.Count > 0)
            {
                box = Place(Ui.Box("abs"), 0, 0, 380, 720);
                foreach (var picture in pictures) FigurePicture(box, picture, S.Ctx.State.Calendar.AgeStage);
            }
            else box = DaughterInBox(0, 0, 380, 640, null, outfit);
            box.style.position = Position.Relative;
            box.style.left = StyleKeyword.Auto;
            box.style.top = StyleKeyword.Auto;
            box.style.marginRight = 24;
            return box;
        }

        // ── 옷장: 이번 나이대의 가진 옷, 작아진 옷, 사춘기 거절, 청년기 딸에게 맡기기 ──

        void FillWardrobe(VisualElement left, VisualElement right)
        {
            var ctx = S.Ctx;
            var wardrobe = ctx.State.Wardrobe;
            string stage = ctx.State.Calendar.AgeStage;
            var worn = OutfitRules.Worn(ctx);
            left.Add(Ui.Heading($"{ctx.State.Profile.ChildName}의 옷장 · {Words.Stage(S.Defs, stage)}"));
            left.Add(Ui.Text("계절 평상복은 계절이 바뀌면 저절로 갈아입어요", "text-soft", "text-small"));
            var grid = Grid(left);
            grid.style.marginTop = 14;
            grid.Add(ItemCard("계절 평상복", ctx.State.Child.Outfit == null ? "입는 중 · 자동" : "자동", OutfitRules.CasualFor(S.Defs, stage, ctx.State.Calendar.Season)?.Image ?? "",
                false, () => { S.Wear(null); Refresh(); }, ctx.State.Child.Outfit == null, stage));
            foreach (var outfit in S.Defs.Outfits.Where(o => o.Stage == stage && wardrobe.Owned.Contains(o.Id) && !S.Defs.OutfitKind(o.Kind).Seasonal))
            {
                bool wearing = worn?.Id == outfit.Id;
                string id = outfit.Id;
                grid.Add(ItemCard(OutfitName(outfit), wearing ? "입는 중" : KindName(outfit), outfit.Image, false,
                    () => { S.Wear(id); Refresh(); }, wearing, outfit.Stage));
            }
            var small = S.Defs.Outfits.Where(o => wardrobe.Outgrown.Contains(o.Id)).ToList();
            if (small.Count > 0)
            {
                left.Add(Spaced(Ui.Text("작아진 옷", "text-sub", "text-accent")));
                var smallGrid = Grid(left);
                foreach (var outfit in small) smallGrid.Add(ItemCard(OutfitName(outfit), Words.Stage(S.Defs, outfit.Stage), outfit.Image, true, null, false, outfit.Stage));
            }

            right.Add(InlineDaughter(null));
            right.Add(Spaced(Ui.Text($"지금 입은 옷 · {(worn != null ? OutfitName(worn) : "없음")}", "text-sub")));
            if (S.Defs.Balance.Wardrobe.RefuseStages.ContainsKey(stage))
                right.Add(Ui.Text("이 나이에는 골라 준 옷 대신 다른 옷을 고를 때도 있어요", "text-soft", "text-small"));
            if (S.CanLetChildChoose)
                right.Add(Spaced(Ui.GoButton("딸에게 맡기기", () => { S.LetChildChoose(); Refresh(); })));
        }

        string KindName(OutfitDef o) => Word(Words.OutfitKind, o.Kind);

        string OutfitName(OutfitDef o)
        {
            if (!string.IsNullOrEmpty(o.Name)) return o.Name;
            var item = S.Defs.Items.FirstOrDefault(i => i.Outfit == o.Id);
            return item?.Name ?? (S.Defs.OutfitKind(o.Kind).Seasonal ? $"{SeasonName(o.Season)} {KindName(o)}" : KindName(o));
        }

        // ── 소지품: 선물·가게 꾸미기·손님에게 받은 물건, 선물 주기 ──

        void FillItems(VisualElement left, VisualElement right)
        {
            var ctx = S.Ctx;
            left.Add(Ui.Heading("소지품"));
            var grid = Grid(left);
            grid.style.marginTop = 14;
            foreach (var pair in ctx.State.Inventory.Where(p => p.Value > 0))
            {
                var item = S.Defs.Items.FirstOrDefault(i => i.Id == pair.Key);
                if (item == null) continue;
                string id = item.Id;
                grid.Add(ItemCard(item.Name, $"{CategoryName(item.Category)} · {pair.Value}개", ItemArt(item), false,
                    () => { marketPick = id; Refresh(); }, marketPick == id));
            }
            var gifts = ctx.State.ShopDecor.GiftsReceived;
            bool empty = grid.childCount == 0 && gifts.Count == 0;
            if (empty)
            {
                left.style.height = 220;
                right.style.height = StyleKeyword.Auto;
                left.Add(Ui.Text("아직 가진 물건이 없어요. 시장에서 선물을 사면 여기에 보여요.", "text-soft"));   // 빈 화면 안내(04 254)
            }
            if (gifts.Count > 0)
            {
                left.Add(Spaced(Ui.Text("손님에게 받은 물건", "text-sub", "text-accent")));
                var giftGrid = Grid(left);
                foreach (var guestId in gifts)
                {
                    var decor = S.Defs.Decor.FirstOrDefault(d => d.Id == S.Defs.FindGuest(guestId)?.Gift);
                    giftGrid.Add(ItemCard(S.GuestName(guestId), "선물", decor?.Image ?? "", false, null, false));
                }
            }

            var picked = empty ? null : S.Defs.Items.FirstOrDefault(i => i.Id == marketPick);
            if (picked == null || !S.Defs.ItemCategory(picked.Category).Giftable)
            {
                right.Add(Ui.Text("선물을 고르면 손님에게 줄 수 있어요", "text-soft"));
                return;
            }
            right.Add(Ui.Text(picked.Name, "text-big"));
            right.Add(Spaced(Ui.Text("누구에게 줄까요?", "text-sub")));
            foreach (var guest in S.Defs.Guests.Where(g => ctx.State.GuestRelations.TryGetValue(g.Id, out int p) && p > 0))
            {
                string id = guest.Id;
                bool can = S.CanGift(id);
                if (!can && giftGuest == id) giftGuest = null;
                var b = Ui.PlainButton($"{guest.Name}{(!can ? "   이번 계절엔 이미 줬어요" : picked.LikedBy.Contains(id) ? "   ♥ 좋아해요" : "")}", () => { giftGuest = id; Refresh(); });
                b.SetEnabled(can);
                if (giftGuest == id) b.AddToClassList("btn-on");
                right.Add(Spaced(b));
            }
            var give = Ui.GoButton("선물 주기", () => { if (giftGuest != null) { S.GiveGift(giftGuest, picked.Id); Refresh(); } });
            give.SetEnabled(giftGuest != null);
            right.Add(Spaced(give));
        }
    }
}
