using System.Collections.Generic;
using System.Linq;
using MysteryShop.Definitions;

// 공통 계층: 조건 객체. 표기와 힌트 문구는 docs/03-data-format.md의 ICondition 표를 따른다.
namespace MysteryShop.Common
{
    public interface ICondition
    {
        bool IsMet(GameContext ctx);

        // 힌트 문구(말로 된 설명). 빈 문자열이면 힌트에서 제외한다.
        string Describe(GameContext ctx);

        // 숫자 설명(‘지성 200 이상’, ‘숫자 자세히’를 켰을 때). 빈 문자열이면 보이지 않는다.
        string DescribeNumbers(GameContext ctx);
    }

    // 엔딩 힌트(규칙 9, 2026-12-09 기본안): 얼마나 모자란지(0~1, 클수록 멂)와 지금 값이 들어간 숫자 설명.
    // 능력치·성향·친밀도·관리 게이지만 낸다. 나머지 조건은 멀고 가까움을 셀 수 없어 뒤로 간다.
    public interface IHintDistance
    {
        float Shortfall(GameContext ctx);
        string DescribeProgress(GameContext ctx);
    }

    public static class HintText
    {
        static IEnumerable<ICondition> Parts(ICondition root) =>
            root is AllCondition all ? all.Parts : (IEnumerable<ICondition>)new[] { root };

        // 못 채운 조건을 가장 먼 것부터 최대 maxLines개 말로 잇는다
        public static string Farthest(GameContext ctx, ICondition root, int maxLines)
        {
            var lines = Parts(root)
                .Where(c => !c.IsMet(ctx))
                .Select((c, i) => (c, i, far: c is IHintDistance d ? d.Shortfall(ctx) : -1f))
                .OrderByDescending(p => p.far).ThenBy(p => p.i)
                .Select(p => p.c.Describe(ctx))
                .Where(s => s != "")
                .Distinct()
                .Take(System.Math.Max(1, maxLines));
            return string.Join(" · ", lines);
        }

        // ‘숫자 자세히’: 못 채운 조건마다 지금 값 / 필요 값(다 채웠으면 모두)
        public static string Progress(GameContext ctx, ICondition root)
        {
            var parts = Parts(root).ToList();
            var unmet = parts.Where(c => !c.IsMet(ctx)).ToList();
            return string.Join(" · ", (unmet.Count > 0 ? unmet : parts)
                .Select(c => c is IHintDistance d ? d.DescribeProgress(ctx) : c.DescribeNumbers(ctx))
                .Where(s => s != ""));
        }
    }

    public static class Hangul
    {
        // 앞말의 받침에 맞춰 조사를 고른다. 예: Subject("지성") → "지성이", Subject("체력") → "체력이"
        public static string Subject(string word)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char last = word[word.Length - 1];
            bool hasFinal = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
            return word + (hasFinal ? "이" : "가");
        }

        // 예: With("할머니") → "할머니와", With("골동품상") → "골동품상과"
        public static string With(string word)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char last = word[word.Length - 1];
            bool hasFinal = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
            return word + (hasFinal ? "과" : "와");
        }

        // 예: Object("공부") → "공부를", Object("배움") → "배움을"
        public static string Object(string word)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char last = word[word.Length - 1];
            bool hasFinal = last >= '가' && last <= '힣' && (last - '가') % 28 != 0;
            return word + (hasFinal ? "을" : "를");
        }

        // 예: Toward("봄") → "봄으로", Toward("가을") → "가을로"(ㄹ 받침), Toward("여름") → "여름으로"
        public static string Toward(string word)
        {
            if (string.IsNullOrEmpty(word)) return word;
            char last = word[word.Length - 1];
            if (last < '가' || last > '힣') return word + "(으)로";
            int final = (last - '가') % 28;
            return word + (final != 0 && final != 8 ? "으로" : "로");
        }

        public static string StatName(GameContext ctx, string id) => ctx.Defs.FindStat(id)?.Name ?? id;
        public static string GuestName(GameContext ctx, string id) => ctx.Defs.FindGuest(id)?.Name ?? id;
        // 계절 이름은 계절표의 name, 기분 단계 이름은 balance ui.moodNames(2026-12-21, 코드 정리 5)
        public static string SeasonName(GameDefinitions defs, string id) => defs.FindSeason(id ?? "")?.Name ?? id;
        public static string MoodName(GameDefinitions defs, string stage) =>
            defs.Balance.Ui?.MoodNames != null && defs.Balance.Ui.MoodNames.TryGetValue(stage ?? "", out var name) ? name : stage;
    }

    // 활동표 category의 화면 이름. 힌트 문구와 일정 화면의 분류 탭이 같이 쓴다.
    public static class ActivityCategories
    {
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "learn", "배움" }, { "shop", "가게 일" }, { "job", "손님 돕기" }, { "parttime", "바깥 아르바이트" },
            { "outing", "외출" }, { "relax", "쉼" }, { "request", "의뢰" },
        };

        public static bool TryName(string category, out string name) => Names.TryGetValue(category ?? "", out name);

        public static string Name(string category) => TryName(category, out var name) ? name : category;
    }

    public class AlwaysTrue : ICondition
    {
        public static readonly AlwaysTrue Instance = new AlwaysTrue();
        public bool IsMet(GameContext ctx) => true;
        public string Describe(GameContext ctx) => "";
        public string DescribeNumbers(GameContext ctx) => "";
    }

    public class AllCondition : ICondition
    {
        readonly List<ICondition> children;
        public AllCondition(List<ICondition> children) { this.children = children; }
        public IReadOnlyList<ICondition> Parts => children;
        public bool IsMet(GameContext ctx) => children.All(c => c.IsMet(ctx));
        public string Describe(GameContext ctx) =>
            children.Where(c => !c.IsMet(ctx)).Select(c => c.Describe(ctx)).FirstOrDefault(s => s != "") ?? "";
        public string DescribeNumbers(GameContext ctx) => string.Join(" · ", (children.Any(c => !c.IsMet(ctx)) ? children.Where(c => !c.IsMet(ctx)) : children).Select(c => c.DescribeNumbers(ctx)).Where(s => s != ""));
    }

    public class AnyCondition : ICondition
    {
        readonly List<ICondition> children;
        public AnyCondition(List<ICondition> children) { this.children = children; }
        public bool IsMet(GameContext ctx) => children.Any(c => c.IsMet(ctx));
        public string Describe(GameContext ctx) =>
            children.Select(c => c.Describe(ctx)).FirstOrDefault(s => s != "") ?? "";
        public string DescribeNumbers(GameContext ctx) => string.Join(" 또는 ", children.Select(c => c.DescribeNumbers(ctx)).Where(s => s != ""));
    }

    public class NotCondition : ICondition
    {
        readonly ICondition inner;
        public NotCondition(ICondition inner) { this.inner = inner; }
        public bool IsMet(GameContext ctx) => !inner.IsMet(ctx);
        public string Describe(GameContext ctx) => "";
        public string DescribeNumbers(GameContext ctx) => "";
    }

    public class StatAtLeast : ICondition, IHintDistance
    {
        readonly string stat; readonly int value;
        public StatAtLeast(string stat, int value) { this.stat = stat; this.value = value; }
        public string Stat => stat;
        public int Value => value;
        int Current(GameContext ctx) { ctx.State.Child.Stats.TryGetValue(stat, out int v); return v; }
        public bool IsMet(GameContext ctx) => Current(ctx) >= value;

        // 지금 ÷ 필요로 단계를 골라 문구를 붙인다(2026-12-09 기본안)
        public string Describe(GameContext ctx)
        {
            string subject = Hangul.Subject(Hangul.StatName(ctx, stat));
            var levels = ctx.Defs.Balance.Hint?.Levels;
            if (levels == null || levels.Count == 0 || value <= 0) return $"{subject} 조금 더 필요해요";
            double ratio = (double)Current(ctx) / value;
            var level = levels.FirstOrDefault(l => ratio >= l.AtLeast) ?? levels[levels.Count - 1];   // [조정값] hint.levels
            return $"{subject} {level.Text}";
        }

        public string DescribeNumbers(GameContext ctx) => $"{Hangul.StatName(ctx, stat)} {value} 이상";
        public float Shortfall(GameContext ctx) => value <= 0 ? 0f : System.Math.Max(0f, 1f - (float)Current(ctx) / value);
        public string DescribeProgress(GameContext ctx) => $"{Hangul.StatName(ctx, stat)} {Current(ctx)} / {value}";
    }

    public class StatAtMost : ICondition
    {
        readonly string stat; readonly int value;
        public StatAtMost(string stat, int value) { this.stat = stat; this.value = value; }
        public bool IsMet(GameContext ctx) { ctx.State.Child.Stats.TryGetValue(stat, out int v); return v <= value; }
        public string Describe(GameContext ctx) => $"{Hangul.Subject(Hangul.StatName(ctx, stat))} 너무 높아요";
        public string DescribeNumbers(GameContext ctx) => $"{Hangul.StatName(ctx, stat)} {value} 이하";
    }

    public class StatHighest : ICondition
    {
        readonly string stat;
        public StatHighest(string stat) { this.stat = stat; }

        public bool IsMet(GameContext ctx)
        {
            var stats = ctx.State.Child.Stats;
            stats.TryGetValue(stat, out int mine);
            // 동률이면 모두 최고로 친다. 게이지는 성장 능력치가 아니라 제외한다.
            return ctx.Defs.Stats
                .Where(s => s.Group != GameDefinitions.GaugeGroup)
                .All(s => { stats.TryGetValue(s.Id, out int v); return v <= mine; });
        }

        public string Describe(GameContext ctx) => $"{Hangul.StatName(ctx, stat)}을 가장 잘 키워 주세요";
        public string DescribeNumbers(GameContext ctx) => $"{Hangul.StatName(ctx, stat)} 가장 높게";
    }

    public class GaugeRange : ICondition, IHintDistance
    {
        readonly string gauge; readonly bool atLeast; readonly int value;
        public GaugeRange(string gauge, bool atLeast, int value) { this.gauge = gauge; this.atLeast = atLeast; this.value = value; }

        public bool IsMet(GameContext ctx)
        {
            int v = GaugeAccess.Get(ctx, gauge);
            return atLeast ? v >= value : v <= value;
        }

        public string Describe(GameContext ctx) => "더 많은 시간을 함께 보내요";
        public string DescribeNumbers(GameContext ctx) => $"{NumberText.Gauge(ctx, gauge)} {value} {(atLeast ? "이상" : "이하")}";
        public float Shortfall(GameContext ctx)
        {
            int v = GaugeAccess.Get(ctx, gauge);
            return atLeast && value > 0 ? System.Math.Max(0f, 1f - (float)v / value) : (v <= value ? 0f : 1f);
        }
        public string DescribeProgress(GameContext ctx) =>
            $"{NumberText.Gauge(ctx, gauge)} {GaugeAccess.Get(ctx, gauge)} / {value}{(atLeast ? "" : " 이하")}";
    }

    public class TendencyRange : ICondition, IHintDistance
    {
        readonly string axis; readonly bool atLeast; readonly int value;
        public TendencyRange(string axis, bool atLeast, int value) { this.axis = axis; this.atLeast = atLeast; this.value = value; }

        public bool IsMet(GameContext ctx)
        {
            ctx.State.Child.Tendencies.TryGetValue(axis, out int v);
            return atLeast ? v >= value : v <= value;
        }

        int Current(GameContext ctx) { ctx.State.Child.Tendencies.TryGetValue(axis, out int v); return v; }
        int Gap(GameContext ctx) => atLeast ? value - Current(ctx) : Current(ctx) - value;   // 남은 칸

        // 방향과 거리를 말한다(2026-12-09 기본안): ‘지금보다 훨씬 바깥을 좋아하는 아이라면 어울려요’
        public string Describe(GameContext ctx)
        {
            var axisDef = ctx.Defs.Balance.Tendency?.Axes?.FirstOrDefault(a => a.Id == axis);
            string like = axisDef == null ? null : atLeast ? axisDef.HighLike : axisDef.LowLike;
            if (string.IsNullOrEmpty(like)) return "성향이 조금 더 또렷해지면 어떨까요";
            string degree = Gap(ctx) >= (ctx.Defs.Balance.Hint?.TendencyFar ?? int.MaxValue) ? "훨씬" : "조금 더";   // [조정값] hint.tendencyFar
            return $"지금보다 {degree} {like} 아이라면 어울려요";
        }

        public string DescribeNumbers(GameContext ctx) => $"성향 {NumberText.Axis(ctx, axis)} {value} {(atLeast ? "이상" : "이하")}";

        public float Shortfall(GameContext ctx)
        {
            var t = ctx.Defs.Balance.Tendency;
            int span = t == null ? 1 : System.Math.Max(1, t.Max - t.Min);
            return System.Math.Max(0, Gap(ctx)) / (float)span;
        }

        public string DescribeProgress(GameContext ctx) =>
            $"성향 {NumberText.Axis(ctx, axis)} 지금 {Current(ctx)} / {value} {(atLeast ? "이상" : "이하")}";
    }

    public class AgeStageIs : ICondition
    {
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "child", "유년기" }, { "teen", "사춘기" }, { "young", "청년기" },
        };

        // 연령 단계 id의 표시 이름(모르는 id는 그대로)
        public static string NameOf(string stage) => stage != null && Names.TryGetValue(stage, out var name) ? name : stage;

        readonly string stage;
        public AgeStageIs(string stage) { this.stage = stage; }
        public bool IsMet(GameContext ctx) => ctx.State.Calendar.AgeStage == stage;
        public string Describe(GameContext ctx) => $"{Hangul.Subject(Names[stage])} 되면 열려요";
        public string DescribeNumbers(GameContext ctx) => NameOf(stage);
    }

    public class TurnIn : ICondition
    {
        readonly int from, to;
        public TurnIn(int from, int to) { this.from = from; this.to = to; }
        public bool IsMet(GameContext ctx) { int t = ctx.State.Calendar.Turn; return t >= from && t <= to; }
        public string Describe(GameContext ctx) => "때가 되면 열려요";
        public string DescribeNumbers(GameContext ctx) => $"{from}~{to}번째 계절";
    }

    public class SeasonIs : ICondition
    {
        readonly string season;
        public SeasonIs(string season) { this.season = season; }
        public bool IsMet(GameContext ctx) => ctx.State.Calendar.Season == season;
        public string Describe(GameContext ctx) => $"{Hangul.SeasonName(ctx.Defs, season)}에 열려요";
        public string DescribeNumbers(GameContext ctx) => Hangul.SeasonName(ctx.Defs, season);
    }

    public class FlagSet : ICondition
    {
        readonly string flag;
        public FlagSet(string flag) { this.flag = flag; }
        public bool IsMet(GameContext ctx) => ctx.State.Flags.Contains(flag);
        public string Describe(GameContext ctx) => "먼저 겪어야 할 일이 있어요";
        public string DescribeNumbers(GameContext ctx) => "";
    }

    public class CounterAtLeast : ICondition
    {
        readonly string key; readonly int value;
        public CounterAtLeast(string key, int value) { this.key = key; this.value = value; }
        public bool IsMet(GameContext ctx) { ctx.State.Counters.TryGetValue(key, out int v); return v >= value; }

        public string Describe(GameContext ctx)
        {
            string name = ActivityCategories.TryName(key, out var category)
                ? category
                : ctx.Defs.FindActivity(key)?.Name;
            return name == null ? "조금 더 경험이 필요해요" : $"{Hangul.Object(name)} 더 해 봐요";
        }
        public string DescribeNumbers(GameContext ctx) => $"{(ActivityCategories.TryName(key, out var category) ? category : ctx.Defs.FindActivity(key)?.Name ?? key)} {value}번 이상";
    }

    public class MasteryAtLeast : ICondition
    {
        readonly string activity; readonly int value;
        public MasteryAtLeast(string activity, int value) { this.activity = activity; this.value = value; }

        public bool IsMet(GameContext ctx)
        {
            // 한 번도 안 한 활동은 1단계다(규칙 1).
            return (ctx.State.Child.Mastery.TryGetValue(activity, out int v) ? v : 1) >= value;
        }

        public string Describe(GameContext ctx) => $"{ctx.Defs.FindActivity(activity)?.Name ?? activity}에 더 익숙해져요";
        public string DescribeNumbers(GameContext ctx) => $"{ctx.Defs.FindActivity(activity)?.Name ?? activity} 숙련 {value}단계 이상";
    }

    public class IntimacyAtLeast : ICondition, IHintDistance
    {
        readonly string guest; readonly int value;
        public IntimacyAtLeast(string guest, int value) { this.guest = guest; this.value = value; }
        public bool IsMet(GameContext ctx) => Progress.IntimacyLevel(ctx, guest) >= value;
        // 지금 단계를 붙인다(2026-12-09 기본안): ‘솔이와 더 친해져요 (지금 2단계 / 5단계)’
        public string Describe(GameContext ctx) =>
            $"{Hangul.With(Hangul.GuestName(ctx, guest))} 더 친해져요 (지금 {Progress.IntimacyLevel(ctx, guest)}단계 / {value}단계)";
        public string DescribeNumbers(GameContext ctx) => $"{Hangul.GuestName(ctx, guest)} 친밀도 {value}단계 이상";
        public float Shortfall(GameContext ctx) =>
            value <= 0 ? 0f : System.Math.Max(0, value - Progress.IntimacyLevel(ctx, guest)) / (float)value;
        public string DescribeProgress(GameContext ctx) =>
            $"{Hangul.GuestName(ctx, guest)} 친밀도 {Progress.IntimacyLevel(ctx, guest)} / {value}단계";
    }

    public class ReputationAtLeast : ICondition
    {
        readonly int value;
        public ReputationAtLeast(int value) { this.value = value; }
        public bool IsMet(GameContext ctx) => Progress.ReputationLevel(ctx) >= value;
        public string Describe(GameContext ctx) => "가게가 더 알려져야 해요";
        public string DescribeNumbers(GameContext ctx) => $"평판 {value}단계 이상";
    }

    public class HasTrait : ICondition
    {
        readonly string trait;
        public HasTrait(string trait) { this.trait = trait; }
        public bool IsMet(GameContext ctx) => ctx.State.Child.Traits.Contains(trait);
        public string Describe(GameContext ctx) => $"‘{ctx.Defs.FindTrait(trait)?.Name ?? trait}’이 되어야 해요";
        public string DescribeNumbers(GameContext ctx) => $"특성 ‘{ctx.Defs.FindTrait(trait)?.Name ?? trait}’";
    }

    public class MoodIs : ICondition
    {
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "good", "좋을" }, { "normal", "평온할" }, { "low", "처질" },
        };

        readonly string stage;
        public MoodIs(string stage) { this.stage = stage; }
        public bool IsMet(GameContext ctx) => Progress.MoodStage(ctx) == stage;
        public string Describe(GameContext ctx) => $"기분이 {Names[stage]} 때 열려요";
        public string DescribeNumbers(GameContext ctx) => $"기분 {Hangul.MoodName(ctx.Defs, stage)}";
    }

    public class MoneyAtLeast : ICondition
    {
        readonly int value;
        public MoneyAtLeast(int value) { this.value = value; }
        public bool IsMet(GameContext ctx) => ctx.State.Wallet.Money >= value;
        public string Describe(GameContext ctx) => "";
        public string DescribeNumbers(GameContext ctx) => $"돈 {value} 이상";
    }

    public class MetaSet : ICondition
    {
        readonly string key;
        public MetaSet(string key) { this.key = key; }
        // 본 엔딩·다회차 해금·기록된 특성(규칙 11)
        public bool IsMet(GameContext ctx) => ctx.Meta.EndingGallery.Contains(key) || ctx.Meta.Unlocks.Contains(key) || ctx.Meta.InheritableTraits.Contains(key);
        public string Describe(GameContext ctx) => "다른 결말을 보면 열려요";
        public string DescribeNumbers(GameContext ctx) => $"지난 이야기의 ‘{ctx.Defs.Endings.FirstOrDefault(e => e.Id == key)?.Name ?? ctx.Defs.FindTrait(key)?.Name ?? key}’";
    }

    // runs>=2 — 끝낸 회차 수(엔딩을 고른 횟수, 규칙 11)
    public class RunsAtLeast : ICondition
    {
        readonly int value;
        public RunsAtLeast(int value) { this.value = value; }
        public bool IsMet(GameContext ctx) => ctx.Meta.Runs >= value;
        public string Describe(GameContext ctx) => "이야기를 더 끝내 보면 열려요";
        public string DescribeNumbers(GameContext ctx) => $"끝낸 이야기 {value}번 이상";
    }

    // birthday:parent / birthday:child — 지금 계절이 그 사람의 생일 계절(새 게임 설정)
    public class BirthdaySeason : ICondition
    {
        readonly string who;
        public BirthdaySeason(string who) { this.who = who; }
        public bool IsMet(GameContext ctx)
        {
            var profile = ctx.State.Profile;
            return ctx.State.Calendar.Season == (who == "parent" ? profile.ParentBirthSeason : profile.ChildBirthSeason);
        }
        public string Describe(GameContext ctx) => "생일에 열려요";
        public string DescribeNumbers(GameContext ctx) => who == "parent" ? "부모 생일 계절" : "딸 생일 계절";
    }

    // mem:ev_x — 그 기억 태그가 남아 있음(기억 콜백 한마디, 규칙 12)
    // 성장통 상태(규칙 3-1): pain:<종류> 또는 pain:any
    public class GrowingPainIs : ICondition
    {
        readonly string pain;
        public GrowingPainIs(string pain) { this.pain = pain; }
        public bool IsMet(GameContext ctx)
        {
            string now = ctx.State.Child.GrowingPain;
            return !string.IsNullOrEmpty(now) && (pain == "any" || pain == now);
        }
        public string Describe(GameContext ctx) => "요즘 마음이 조금 복잡해요";
        public string DescribeNumbers(GameContext ctx) => pain == "any" ? "성장통" : $"성장통 ‘{ctx.Defs.Balance.GrowingPains?.FirstOrDefault(p => p.Id == pain)?.Name ?? pain}’";
    }

    public class MemoryHas : ICondition
    {
        readonly string tag;
        public MemoryHas(string tag) { this.tag = tag; }
        public bool IsMet(GameContext ctx) => ctx.State.MemoryLog.Contains(tag);
        public string Describe(GameContext ctx) => "먼저 겪어야 할 일이 있어요";
        public string DescribeNumbers(GameContext ctx) => "";
    }

    public class ChanceCondition : ICondition
    {
        readonly int percent;
        public ChanceCondition(int percent) { this.percent = percent; }
        public bool IsMet(GameContext ctx) => GameRandom.Roll(ctx.State, percent);
        public string Describe(GameContext ctx) => "";
        public string DescribeNumbers(GameContext ctx) => $"확률 {percent}%";
    }

    public static class GaugeAccess
    {
        public static int Get(GameContext ctx, string gauge)
        {
            var child = ctx.State.Child;
            switch (gauge)
            {
                case GameDefinitions.FatigueId: return child.Fatigue;
                case GameDefinitions.BondId: return child.Bond;
                case GameDefinitions.MoodId: return child.Mood;
                default: return 0;
            }
        }

        public static void Set(GameContext ctx, string gauge, int value)
        {
            var child = ctx.State.Child;
            switch (gauge)
            {
                case GameDefinitions.FatigueId: child.Fatigue = value; break;
                case GameDefinitions.BondId: child.Bond = value; break;
                case GameDefinitions.MoodId: child.Mood = value; break;
            }
        }
    }
}
