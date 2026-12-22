using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;

// 시장·옷장·소지품(docs/08-ui.md 4-10, 규칙 5)과 저장 칸 썸네일. 일정을 짜는 중에만 쓰고 AP를 쓰지 않는다.
namespace MysteryShop.Presentation
{
    public partial class GameSession
    {
        bool CanShop => Game != null && Game.Phase == TurnPhase.Planning && !running;

        // 지금 시장에 나온 물건(파는 조건 sell을 채운 것). 아직 열리지 않은 것은 locked
        public List<(ItemDef item, bool locked, string hint)> MarketItems()
        {
            return Defs.Items.Where(i => i.Sell != null).Select(i =>   // sell이 null이면 시장에 나오지 않음(손님 선물 옷, 2026-11-26)
            {
                var sell = ContentUse.Condition(Ctx, i.Sell);
                bool open = sell.IsMet(Ctx);
                return (i, !open, open ? "" : sell.Describe(Ctx));
            }).ToList();
        }

        public string Buy(string itemId) => CanShop ? Report(EconomySystem.Buy(Ctx, itemId)) : Report("지금은 시장에 갈 수 없어요");

        // 옷 고르기: 사춘기에는 딸이 다른 옷을 고를 수 있다(그때는 알림으로 알려 줌)
        public OutfitChosen Wear(string outfitId)
        {
            if (!CanShop) return new OutfitChosen { Problem = Report("지금은 옷을 갈아입을 수 없어요") };
            var result = ProgressionSystem.Wear(Ctx, outfitId);
            Notice = result.Problem ?? (result.Refused ? $"“이건 좀…” {Ctx.State.Profile.ChildName}가 다른 옷을 골랐어요" : "");
            return result;
        }

        public bool CanLetChildChoose => Game != null && ProgressionSystem.CanLetChildChoose(Ctx);

        public OutfitChosen LetChildChoose()
        {
            var result = ProgressionSystem.LetChildChoose(Ctx);
            Notice = result.Problem ?? $"{Ctx.State.Profile.ChildName}가 직접 골랐어요";
            return result;
        }

        // 이번 턴에 이 손님에게 선물을 더 줄 수 있는지(규칙 4, 턴당 개수)
        public bool CanGift(string guestId) => GuestSystem.CanGift(Ctx, guestId);

        public string GiveGift(string guestId, string itemId) =>
            CanShop ? Report(GuestSystem.GiveGift(Ctx, guestId, itemId)) : Report("지금은 선물할 수 없어요");

        // ── 저장 칸 썸네일: 화면이 메인 화면을 찍어 두면, 저장할 때 그 칸 이름으로 파일을 남긴다 ──

        byte[] thumbnail;
        // 자동 저장은 계절이 시작될 때 메인 화면보다 먼저 일어나므로, 같은 계절·같은 딸의 자동 저장이면 그 칸에도 남긴다(04 249)
        public void KeepThumbnail(byte[] png)
        {
            thumbnail = png;
            var auto = Saves.Info(SaveStore.AutoSlot);
            if (auto.Exists && Ctx != null && auto.Turn == Ctx.State.Calendar.Turn && auto.ChildName == Ctx.State.Profile.ChildName)
                WriteThumbnail(SaveStore.AutoSlot);
        }

        public string ThumbnailPath(string slot) => Path.Combine(Saves.Folder, slot + ".png");

        void WriteThumbnail(string slot)
        {
            var png = thumbnail;
            if (png == null) return;
            try
            {
                Directory.CreateDirectory(Saves.Folder);
                File.WriteAllBytes(ThumbnailPath(slot), png);
            }
            catch (IOException)
            {
                // 썸네일은 없어도 저장은 된다
            }
        }

        void DeleteThumbnail(string slot)
        {
            if (File.Exists(ThumbnailPath(slot))) File.Delete(ThumbnailPath(slot));
        }
    }
}
