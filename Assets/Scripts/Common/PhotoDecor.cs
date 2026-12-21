using System.Collections.Generic;
using System.Linq;
using MysteryShop.Definitions;
using MysteryShop.State;

namespace MysteryShop.Common
{
    // 가족 앨범 사진에 놓을 가게 장식의 순서(04 272): 지난 사진 뒤에 새로 생긴 장식 → 전부터 있던 장식 → 계절 상품.
    // 같은 순위 안에서는 장식표 순서. 몇 개를 놓을지와 그림이 있는지는 화면이 정한다.
    public static class PhotoDecor
    {
        public static List<DecorDef> Pick(GameDefinitions defs, IReadOnlyList<AlbumPhoto> album, AlbumPhoto photo)
        {
            var shown = photo.Decor ?? new List<string>();
            var before = (album ?? new List<AlbumPhoto>()).Where(p => p.Turn < photo.Turn).OrderByDescending(p => p.Turn).FirstOrDefault();
            var old = new HashSet<string>(before?.Decor ?? new List<string>());
            return defs.Decor.Where(d => shown.Contains(d.Id))
                .OrderBy(d => defs.DecorKind(d.Kind).Seasonal ? 2 : old.Contains(d.Id) ? 1 : 0)   // OrderBy는 같은 순위의 표 순서를 지킨다
                .ToList();
        }
    }
}
