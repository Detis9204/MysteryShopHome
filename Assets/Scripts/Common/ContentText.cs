using System.Linq;
using MysteryShop.Definitions;

// 조건·효과 설명 두 가지(03 힌트 생성 규칙, 2026-11-24): 말로 된 설명과 숫자 설명.
// 화면은 ‘숫자 자세히’가 꺼져 있으면 말, 켜져 있으면 숫자를 쓴다.
namespace MysteryShop.Common
{
    public static class ContentText
    {
        // 조건 문자열의 설명(못 채운 것 중심). 비면 ""
        public static string Condition(GameContext ctx, string text, bool numbers)
        {
            var root = ConditionParser.Parse(text, NameTable.From(ctx.Defs)).Root;
            return numbers ? root.DescribeNumbers(ctx) : root.Describe(ctx);
        }

        // 회차 내 배율 설명: 말 ‘외출에서 조금 더 자라요’ / 숫자 ‘외출 +5%’
        public static string Modifier(GameContext ctx, Definitions.TraitModifier mod, bool numbers)
        {
            if (mod == null) return "";
            int percent = (int)System.Math.Round(mod.Value * 100);
            if (mod.Type == Modifiers.ShopIncome) return numbers ? $"가게 수입 {NumberText.Signed(percent)}%" : "가게 수입이 조금 늘어요";
            string target = Words.TryOf(ctx.Defs, Words.ActivityCategory, mod.Target, out var category) ? category : ctx.Defs.FindActivity(mod.Target)?.Name ?? mod.Target;
            return numbers ? $"{target} {NumberText.Signed(percent)}%" : $"{target}에서 조금 더 자라요";
        }

        // 효과 문자열의 설명: 보일 것만 ‘ · ’로 잇는다(같은 말은 한 번)
        public static string Effects(GameContext ctx, string text, bool numbers) =>
            string.Join(" · ", EffectParser.Parse(text, NameTable.From(ctx.Defs)).Effects
                .Select(e => e.Describe(ctx, numbers)).Where(s => !string.IsNullOrEmpty(s)).Distinct());
    }

    // 설명에 쓰는 이름·부호 도우미
    public static class NumberText
    {
        public static string Signed(int amount) => amount >= 0 ? $"+{amount}" : $"{amount}";

        public static string Gauge(GameContext ctx, string id) => id == "mood" ? "기분" : Hangul.StatName(ctx, id);

        public static string GaugeWords(string id, int amount)
        {
            switch (id)
            {
                case GameDefinitions.FatigueId: return amount >= 0 ? "조금 피곤해져요" : "피로가 풀려요";
                case GameDefinitions.MoodId: return amount >= 0 ? "기분이 좋아져요" : "기분이 처져요";
                case GameDefinitions.BondId: return amount >= 0 ? "더 가까워져요" : "조금 서먹해져요";
                default: return "";
            }
        }

        // 성향 축의 양 끝 이름(‘내향·외향’)
        public static string Axis(GameContext ctx, string id)
        {
            var axis = ctx.Defs.Balance.Tendency?.Axes?.FirstOrDefault(a => a.Id == id);
            return axis == null ? id : $"{axis.Low}·{axis.High}";
        }

        // 이동하는 쪽 이름(+면 high, −면 low)
        public static string AxisSide(GameContext ctx, string id, int amount)
        {
            var axis = ctx.Defs.Balance.Tendency?.Axes?.FirstOrDefault(a => a.Id == id);
            return axis == null ? id : amount >= 0 ? axis.High : axis.Low;
        }
    }
}
