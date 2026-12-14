using System.Collections.Generic;
using System.Linq;

// 타이틀 그림 돌려쓰기(docs/04-roadmap.md 236, 2026-12-10 확정): 게임을 켤 때마다 목록에서 하나를 무작위로 고르되,
// 바로 전에 보인 그림은 고르지 않는다. 목록이 한 장이면 그 그림, 비었으면 null(화면은 cg_title을 쓴다).
namespace MysteryShop.Presentation
{
    public static class TitleArtPicker
    {
        public static string Pick(IList<string> arts, string last, System.Random random)
        {
            var list = (arts ?? new List<string>()).Where(a => !string.IsNullOrEmpty(a)).Distinct().ToList();
            if (list.Count == 0) return null;
            if (list.Count == 1) return list[0];
            var choices = list.Where(a => a != last).ToList();
            return choices[random.Next(choices.Count)];
        }
    }
}
