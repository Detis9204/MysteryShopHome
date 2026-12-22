using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;

// 딸 그림 조합(docs/02-architecture.md 시스템 표, docs/06-art.md 레이어 구조). 표현 계층이라 상태를 바꾸지 않는다.
// 연령 베이스 + 입은 옷 + 표정을 그림 이름 목록으로 돌려준다. 레이어 그림이 다 있으면 겹쳐 그리고,
// 없으면 한 장짜리 스탠딩(stand) 이름을 차례로 찾는다.
namespace MysteryShop.Presentation
{
    public class DaughterLook
    {
        public string OutfitId;
        public string Face;
        public List<string> Layers = new List<string>();   // 아래부터: hairback, body, outfit, face, hairfront
        public List<string> Stands = new List<string>();   // 한 장짜리 스탠딩 후보(앞이 먼저)
        public string Blink;                               // 이 표정 위에 잠깐 얹는 감은 눈 조각 이름(그림이 있을 때만 깜빡임, 2026-12-22)
    }

    public static class AppearanceResolver
    {
        // sceneFace: 장면이 정한 표정(없으면 피로 → 기분 순서). outfitOverride: 시장 ‘입혀 보기’(복장 id).
        // sceneOutfit: 그 장면 동안만 입힐 옷(이벤트표 outfit, 예 event_hanbok). 없으면 앓아누운 동안은 wardrobe.sickOutfit, 아니면 입은 옷
        public static DaughterLook Daughter(GameContext ctx, string sceneFace = null, string outfitOverride = null, string sceneOutfit = null)
        {
            var defs = ctx.Defs;
            var cal = ctx.State.Calendar;
            var outfit = outfitOverride != null ? defs.Outfits.FirstOrDefault(o => o.Id == outfitOverride)
                : OutfitRules.ForScene(defs, cal.AgeStage, sceneOutfit)
                  ?? (ctx.State.World.LockedSlot != null ? OutfitRules.ForScene(defs, cal.AgeStage, defs.Balance.Wardrobe.SickOutfit) : null)
                  ?? OutfitRules.Worn(ctx);
            var look = new DaughterLook { OutfitId = outfit?.Id, Face = sceneFace ?? AutoFace(ctx) };

            string stage = ArtNames.Of(defs, ArtNames.Daughter, ("stage", cal.AgeStage));   // 이름 틀은 balance ui.artNames
            look.Layers.Add($"{stage}_hairback");
            look.Layers.Add($"{stage}_body");
            if (outfit != null) look.Layers.Add(outfit.Image);
            look.Layers.Add($"{stage}_face_{look.Face}");
            look.Layers.Add($"{stage}_hairfront");
            look.Blink = $"{stage}_blink_{look.Face}";

            // 한 장짜리: 옷 그림 이름의 outfit을 stand로 바꾼 것 → (평상복) 대신 찾을 계절 → 계절을 뺀 이름
            if (outfit != null) look.Stands.Add(outfit.Image.Replace("_outfit_", "_stand_"));
            // 입혀 보기가 아니면, 아직 그림이 없는 옷은 그 계절 평상복 그림으로 대신 보여 준다(2026-11-26)
            if (outfit == null || defs.OutfitKind(outfit.Kind).Seasonal || outfitOverride == null)
            {
                var casual = OutfitRules.CasualFor(defs, cal.AgeStage, cal.Season);
                if (outfit != null && !defs.OutfitKind(outfit.Kind).Seasonal && casual != null) look.Stands.Add(casual.Image.Replace("_outfit_", "_stand_"));
                string plain = ArtNames.Stand(defs.Balance.Wardrobe, cal.AgeStage, defs.Balance.Wardrobe.DefaultOutfit);
                var variant = defs.Balance.Wardrobe.SeasonVariant;
                if (variant != null && variant.TryGetValue(cal.Season, out var other))
                    look.Stands.Add($"{plain}_{other}");                  // [조정값] wardrobe.seasonVariant
                look.Stands.Add(plain);
            }
            look.Stands = look.Stands.Distinct().ToList();
            return look;
        }

        // 한마디가 정한 표정(04 267): 피로가 기준 이상이면 ‘지침’이 먼저, 한마디 표정이 없으면 피로 → 기분
        public static string SpokenFace(GameContext ctx, string spoken)
        {
            if (string.IsNullOrEmpty(spoken)) return AutoFace(ctx);
            return ctx.State.Child.Fatigue >= ctx.Defs.Balance.Growth.FatigueThreshold   // [조정값] growth.fatigueThreshold
                ? ctx.Defs.Balance.Presentation.Faces["tired"] : spoken;
        }

        // 표정: 피로가 기준 이상이면 ‘지침’, 아니면 기분(규칙 12, 표정 표는 balance.json presentation.faces)
        public static string AutoFace(GameContext ctx)
        {
            var faces = ctx.Defs.Balance.Presentation.Faces;
            if (ctx.State.Child.Fatigue >= ctx.Defs.Balance.Growth.FatigueThreshold) return faces["tired"];   // [조정값] growth.fatigueThreshold
            return faces[Progress.MoodStage(ctx)];
        }

        // 딸의 방 소품: 가장 높은 성장 능력치(docs/06-art.md ‘화면 원화’)
        public static string RoomProp(GameContext ctx)
        {
            var child = ctx.State.Child;
            var top = ctx.Defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup)
                .OrderByDescending(s => child.Stats.TryGetValue(s.Id, out int v) ? v : 0).ThenBy(s => s.Order).FirstOrDefault();
            return top == null ? null : ArtNames.Of(ctx.Defs, ArtNames.RoomProp, ("stat", top.Id));
        }

        public static string Room(GameContext ctx) => ArtNames.Of(ctx.Defs, ArtNames.Room, ("stage", ctx.State.Calendar.AgeStage));
    }
}
