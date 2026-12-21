using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MysteryShop.Definitions;

// 조건·효과 문자열을 객체로 바꾼다. 문법은 docs/03-data-format.md, 정규식은 tools/validate_data.py와 같다.
namespace MysteryShop.Common
{
    // 문자열 안의 원자 하나. 검사기가 id 참조를 확인할 때 쓴다.
    public readonly struct ContentAtom
    {
        public readonly string Kind;
        public readonly string Target;
        public ContentAtom(string kind, string target) { Kind = kind; Target = target; }
    }

    public class ParsedCondition
    {
        public ICondition Root = AlwaysTrue.Instance;
        public readonly List<ContentAtom> Atoms = new List<ContentAtom>();
        public readonly List<string> Errors = new List<string>();
    }

    public class ParsedEffects
    {
        public readonly List<IEffect> Effects = new List<IEffect>();
        public readonly List<ContentAtom> Atoms = new List<ContentAtom>();
        public readonly List<string> Errors = new List<string>();

        public void Apply(GameContext ctx)
        {
            foreach (var effect in Effects) effect.Apply(ctx);
        }
    }

    // 표시 이름(한글)을 id로 통일한다. id나 모르는 이름은 그대로 돌려주어 검사기가 잡게 한다.
    public class NameTable
    {
        public static readonly NameTable Empty = new NameTable(new Dictionary<string, string>());

        readonly Dictionary<string, string> statNames;
        int statCount;
        NameTable(Dictionary<string, string> statNames) { this.statNames = statNames; }

        // 같은 정의 묶음이면 한 번 만든 표를 다시 쓴다(능력치 수가 바뀌면 새로 만든다)
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GameDefinitions, NameTable> Made =
            new System.Runtime.CompilerServices.ConditionalWeakTable<GameDefinitions, NameTable>();

        public static NameTable From(GameDefinitions defs)
        {
            if (Made.TryGetValue(defs, out var made) && made.statCount == defs.Stats.Count) return made;
            var names = defs.Stats.ToDictionary(s => s.Name, s => s.Id);
            foreach (string id in Words.Ids(defs, Words.Gauge)) names[Words.Of(defs, Words.Gauge, id)] = id;   // 능력치표에 없는 게이지(기분)
            var table = new NameTable(names) { statCount = defs.Stats.Count };
            Made.Remove(defs);
            Made.Add(defs, table);
            return table;
        }

        public string Resolve(string nameOrId) => statNames.TryGetValue(nameOrId, out var id) ? id : nameOrId;
    }

    public static class ConditionParser
    {
        delegate ICondition Factory(Match m, NameTable names);

        const string Num = @"-?\d+";

        static readonly (string kind, Regex pattern, bool stringTarget, Factory make)[] Atoms =
        {
            ("stat", Rx($@"^stat:(\w+)(>=|<=)({Num})$"), true, (m, n) => m.Groups[2].Value == ">="
                ? new StatAtLeast(n.Resolve(m.Groups[1].Value), Int(m, 3))
                : (ICondition)new StatAtMost(n.Resolve(m.Groups[1].Value), Int(m, 3))),
            ("top", Rx(@"^top:(\w+)$"), true, (m, n) => new StatHighest(n.Resolve(m.Groups[1].Value))),
            ("gauge", Rx($@"^gauge:(\w+)(>=|<=)({Num})$"), true, (m, n) =>
                new GaugeRange(n.Resolve(m.Groups[1].Value), m.Groups[2].Value == ">=", Int(m, 3))),
            ("tend", Rx($@"^tend:(\w+)(>=|<=)({Num})$"), true, (m, n) =>
                new TendencyRange(m.Groups[1].Value, m.Groups[2].Value == ">=", Int(m, 3))),
            ("age", Rx(@"^age:(child|teen|young)$"), true, (m, n) => new AgeStageIs(m.Groups[1].Value)),
            ("turn", Rx(@"^turn:(\d+)-(\d+)$"), false, (m, n) => new TurnIn(Int(m, 1), Int(m, 2))),
            ("season", Rx(@"^season:(spring|summer|autumn|winter)$"), true, (m, n) => new SeasonIs(m.Groups[1].Value)),
            ("flag", Rx(@"^flag:(\w+)$"), true, (m, n) => new FlagSet(m.Groups[1].Value)),
            ("count", Rx($@"^count:(\w+)>=({Num})$"), true, (m, n) => new CounterAtLeast(m.Groups[1].Value, Int(m, 2))),
            ("mastery", Rx($@"^mastery:(\w+)>=({Num})$"), true, (m, n) => new MasteryAtLeast(m.Groups[1].Value, Int(m, 2))),
            ("guest", Rx($@"^guest:(\w+)>=({Num})$"), true, (m, n) => new IntimacyAtLeast(m.Groups[1].Value, Int(m, 2))),
            ("rep", Rx($@"^rep>=({Num})$"), false, (m, n) => new ReputationAtLeast(Int(m, 1))),
            ("trait", Rx(@"^trait:(\w+)$"), true, (m, n) => new HasTrait(m.Groups[1].Value)),
            ("mood", Rx(@"^mood:(good|normal|low)$"), true, (m, n) => new MoodIs(m.Groups[1].Value)),
            ("money", Rx($@"^money>=({Num})$"), false, (m, n) => new MoneyAtLeast(Int(m, 1))),
            ("meta", Rx(@"^meta:(\w+)$"), true, (m, n) => new MetaSet(m.Groups[1].Value)),
            ("runs", Rx($@"^runs>=({Num})$"), false, (m, n) => new RunsAtLeast(Int(m, 1))),
            ("chance", Rx(@"^chance:(\d+)$"), false, (m, n) => new ChanceCondition(Int(m, 1))),
            ("birthday", Rx(@"^birthday:(parent|child)$"), true, (m, n) => new BirthdaySeason(m.Groups[1].Value)),
            ("mem", Rx(@"^mem:(\w+)$"), true, (m, n) => new MemoryHas(m.Groups[1].Value)),
            ("pain", Rx(@"^pain:(\w+)$"), true, (m, n) => new GrowingPainIs(m.Groups[1].Value)),
        };

        static readonly Regex Splitter = new Regex(@"\s*([&|!()])\s*", RegexOptions.Compiled);

        internal static Regex Rx(string pattern) => new Regex(pattern, RegexOptions.Compiled);
        internal static int Int(Match m, int group) => int.Parse(m.Groups[group].Value);

        public static ParsedCondition Parse(string text, NameTable names)
        {
            var result = new ParsedCondition();
            if (string.IsNullOrWhiteSpace(text)) return result;

            var tokens = Splitter.Split(text.Trim()).Where(t => t != "").ToList();
            result.Root = new Reader(tokens, text, names, result).ReadAll();
            return result;
        }

        // 우선순위 ! > & > | 를 재귀 하강으로 읽는다. 오류가 나도 끝까지 읽어 전부 보고한다.
        class Reader
        {
            readonly List<string> tokens;
            readonly string text;
            readonly NameTable names;
            readonly ParsedCondition result;
            int position;

            public Reader(List<string> tokens, string text, NameTable names, ParsedCondition result)
            {
                this.tokens = tokens;
                this.text = text;
                this.names = names;
                this.result = result;
            }

            string Peek => position < tokens.Count ? tokens[position] : null;

            public ICondition ReadAll()
            {
                var root = ReadOr();
                while (Peek != null)
                {
                    if (Peek == ")") result.Errors.Add($"괄호가 맞지 않음: {text}");
                    else result.Errors.Add($"연산자 위치 오류: {text}");
                    position++;
                    if (Peek != null && Peek != ")" && Peek != "&" && Peek != "|") ReadOr();
                    else if (Peek == "&" || Peek == "|") { position++; ReadOr(); }
                }
                return root;
            }

            ICondition ReadOr()
            {
                var items = new List<ICondition> { ReadAnd() };
                while (Peek == "|")
                {
                    position++;
                    items.Add(ReadAnd());
                }
                return items.Count == 1 ? items[0] : new AnyCondition(items);
            }

            ICondition ReadAnd()
            {
                var items = new List<ICondition> { ReadUnary() };
                while (Peek == "&")
                {
                    position++;
                    items.Add(ReadUnary());
                }
                return items.Count == 1 ? items[0] : new AllCondition(items);
            }

            ICondition ReadUnary()
            {
                string token = Peek;
                if (token == "!")
                {
                    position++;
                    return new NotCondition(ReadUnary());
                }
                if (token == "(")
                {
                    position++;
                    var inner = ReadOr();
                    if (Peek == ")") position++;
                    else result.Errors.Add($"괄호가 맞지 않음: {text}");
                    return inner;
                }
                if (token == null || token == "&" || token == "|" || token == ")")
                {
                    // 피연산자 자리에 연산자가 왔거나 식이 끝났다. 토큰은 호출한 쪽이 처리한다.
                    result.Errors.Add($"연산자 위치 오류: {text}");
                    return AlwaysTrue.Instance;
                }

                position++;
                return ReadAtom(token);
            }

            ICondition ReadAtom(string token)
            {
                foreach (var atom in Atoms)
                {
                    var match = atom.pattern.Match(token);
                    if (!match.Success) continue;
                    string target = atom.stringTarget ? names.Resolve(match.Groups[1].Value) : null;
                    result.Atoms.Add(new ContentAtom(atom.kind, target));
                    return atom.make(match, names);
                }
                result.Errors.Add($"알 수 없는 조건 '{token}'");
                return AlwaysTrue.Instance;
            }
        }
    }

    public static class EffectParser
    {
        delegate IEffect Factory(Match m, NameTable names);

        static readonly (string kind, Regex pattern, bool stringTarget, Factory make)[] Atoms =
        {
            ("stat", Rx(@"^stat:(\w+)([+-]\d+)$"), true, (m, n) => new ModifyStat(n.Resolve(m.Groups[1].Value), Int(m, 2))),
            ("gauge", Rx(@"^gauge:(\w+)([+-]\d+)$"), true, (m, n) => new ModifyGauge(n.Resolve(m.Groups[1].Value), Int(m, 2))),
            ("tend", Rx(@"^tend:(\w+)([+-]\d+)$"), true, (m, n) => new ShiftTendency(m.Groups[1].Value, Int(m, 2))),
            ("money", Rx(@"^money([+-]\d+)$"), false, (m, n) => new AddMoney(Int(m, 1))),
            ("item", Rx(@"^item:(\w+)([+-]\d+)$"), true, (m, n) => new AddItem(m.Groups[1].Value, Int(m, 2))),
            ("guest", Rx(@"^guest:(\w+)([+-]\d+)$"), true, (m, n) => new AddIntimacy(m.Groups[1].Value, Int(m, 2))),
            ("rep", Rx(@"^rep([+-]\d+)$"), false, (m, n) => new AddReputation(Int(m, 1))),
            ("flag", Rx(@"^(!?)flag:(\w+)$"), false, (m, n) => m.Groups[1].Value == "!"
                ? new ClearFlag(m.Groups[2].Value)
                : (IEffect)new SetFlag(m.Groups[2].Value)),
            ("count", Rx(@"^count:(\w+)([+-]\d+)$"), true, (m, n) => new AddCount(m.Groups[1].Value, Int(m, 2))),
            ("trait", Rx(@"^trait:(\w+)$"), true, (m, n) => new GrantTrait(m.Groups[1].Value)),
            ("loc", Rx(@"^loc:(\w+)$"), true, (m, n) => new UnlockLocation(m.Groups[1].Value)),
            ("queue", Rx(@"^queue:(\w+)$"), true, (m, n) => new ScheduleEvent(m.Groups[1].Value)),
            ("memory", Rx(@"^memory:(\w+)$"), true, (m, n) => new AddMemory(m.Groups[1].Value)),
            ("lock", Rx(@"^lock:(\w+)$"), true, (m, n) => new LockSlot(m.Groups[1].Value)),
            ("pain", Rx(@"^pain:(\w+)$"), true, (m, n) => m.Groups[1].Value == "clear" ? new ClearGrowingPain() : (IEffect)new StartGrowingPain(m.Groups[1].Value)),
        };

        static Regex Rx(string pattern) => ConditionParser.Rx(pattern);
        static int Int(Match m, int group) => ConditionParser.Int(m, group);

        public static ParsedEffects Parse(string text, NameTable names)
        {
            var result = new ParsedEffects();
            if (string.IsNullOrWhiteSpace(text)) return result;

            foreach (var part in text.Split(';').Select(p => p.Trim()).Where(p => p != ""))
            {
                bool matched = false;
                foreach (var atom in Atoms)
                {
                    var match = atom.pattern.Match(part);
                    if (!match.Success) continue;
                    string target = atom.kind == "flag"
                        ? match.Groups[2].Value
                        : atom.stringTarget ? names.Resolve(match.Groups[1].Value) : null;
                    result.Atoms.Add(new ContentAtom(atom.kind, target));
                    result.Effects.Add(atom.make(match, names));
                    matched = true;
                    break;
                }
                if (!matched) result.Errors.Add($"알 수 없는 효과 '{part}'");
            }
            return result;
        }
    }
}
