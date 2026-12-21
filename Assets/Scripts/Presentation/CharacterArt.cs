using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using UnityEngine;

// 그림 목록(docs/06-art.md). 장면 만들기 도구가 Assets/Art/Characters/(캐릭터)와 Assets/Art/Screens/(배경·창밖·소품)의 그림을 모아 채운다.
// 그림은 파일 이름으로 찾는다. 없는 그림은 null이고, 화면은 그 자리에 상자를 그린다.
// 레이어가 다 없으면 한 장짜리 그림(stand)을 쓰고, 그 나이대 표정 조각(face)이 있으면 위에 얹는다.
namespace MysteryShop.Presentation
{
    [CreateAssetMenu(menuName = "신비한 가게/캐릭터 그림 목록")]
    public class CharacterArt : ScriptableObject
    {
        public List<Texture2D> Pictures = new List<Texture2D>();

        Dictionary<string, Texture2D> byName;

        public Texture2D Find(string name)
        {
            if (byName == null || byName.Count != Pictures.Count)
            {
                byName = new Dictionary<string, Texture2D>();
                foreach (var picture in Pictures)
                    if (picture != null) byName[picture.name] = picture;
            }
            return byName.TryGetValue(name, out var found) ? found : null;
        }

        // 딸: 나이대·의상·계절 옷 순서로 찾고, 계절 옷 그림이 없으면 계절 옷을 뺀 이름으로 찾는다.
        public Texture2D Daughter(string stage, string outfit, string season, WardrobeBalance wardrobe)
        {
            if (string.IsNullOrEmpty(outfit)) outfit = wardrobe?.DefaultOutfit;
            foreach (var name in DaughterNames(stage, outfit, season, wardrobe))
            {
                var picture = Find(name);
                if (picture != null) return picture;
            }
            return null;
        }

        public static IEnumerable<string> DaughterNames(string stage, string outfit, string season, WardrobeBalance wardrobe)
        {
            string baseName = ArtNames.Stand(wardrobe, stage, outfit);   // 이름 틀은 balance wardrobe.standName
            if (wardrobe?.SeasonVariant != null && season != null && wardrobe.SeasonVariant.TryGetValue(season, out var variant))
                yield return $"{baseName}_{variant}";
            yield return baseName;
        }

        // 장면 그림 이름(04 204, 2026-12-05): 나이 구분 없는 이벤트는 cg 칸에 나이대를 뺀 이름을 적는다.
        // <cg>_<지금 나이대>를 먼저, 없으면 <cg> 그대로. 둘 다 없으면 화면이 스탠딩으로 그린다
        public static IEnumerable<string> SceneNames(string cg, string stage)
        {
            if (string.IsNullOrEmpty(cg)) yield break;
            if (!string.IsNullOrEmpty(stage)) yield return $"{cg}_{stage}";
            yield return cg;
        }

        // 복장 카드 그림(2026-12-05, 04 209): 복장 조각 그림(daughter_<단계>_outfit_<이름>)이 없으면 그 옷을 입은 스탠딩(daughter_<단계>_stand_<이름>)
        public static string OutfitStandName(string outfitImage) =>
            outfitImage != null && outfitImage.StartsWith("daughter_") && outfitImage.Contains("_outfit_")
                ? outfitImage.Replace("_outfit_", "_stand_") : null;

        // 손님: 한 장짜리 스탠딩(<id>_stand), 없으면 표정을 뺀 전신(<id>_base, 06 손님 레이어)
        public Texture2D Guest(string guestId) => string.IsNullOrEmpty(guestId) ? null : Find($"{guestId}_stand") ?? Find($"{guestId}_base");

        // 손님 표정 조각(<id>_face_<표정>, 06 손님 레이어). 전신(base)을 쓸 때만 얹는다(한 장짜리 stand는 표정이 들어 있음).
        // 그 표정 조각이 없으면 normal, 그것도 없으면 null
        public Texture2D GuestFace(string guestId, string face = "normal")
        {
            if (string.IsNullOrEmpty(guestId) || Find($"{guestId}_stand") != null) return null;
            return Find($"{guestId}_face_{face}") ?? Find($"{guestId}_face_normal");
        }

        // 딸 그림(M9): 레이어가 하나도 빠짐없이 있으면 겹칠 순서대로, 아니면 한 장짜리 스탠딩 하나. 둘 다 없으면 빈 목록.
        public List<Texture2D> Daughter(DaughterLook look)
        {
            var layers = look.Layers.Select(Find).ToList();
            if (layers.Count > 0 && layers.All(t => t != null)) return layers;
            var stand = look.Stands.Select(Find).FirstOrDefault(t => t != null);
            if (stand == null) return new List<Texture2D>();
            // 표정 조각(같은 1200×2400 캔버스, 얼굴 타원만)이 있으면 한 장짜리 위에 얹는다(2026-11-20 유년기 표정 9종)
            var face = look.Layers.Select(Find).FirstOrDefault(t => t != null && t.name.Contains("_face_"));
            return face != null ? new List<Texture2D> { stand, face } : new List<Texture2D> { stand };
        }
    }
}
