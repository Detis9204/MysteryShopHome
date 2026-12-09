using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 9: 엔딩 판정(선택형). 열린 엔딩 목록을 만들고, 고른 엔딩만 갤러리에 등록한 뒤 회고를 돌려준다.
namespace MysteryShop.Rules
{
    public class EndingOption
    {
        public string Id;
        public string Name;
        public string Group;
        public bool Open;
        public bool ChildWish;   // "아이의 바람" 표시
        public string Hint;      // 못 연 엔딩의 한 줄 힌트(가장 먼 조건부터 hint.maxLines개)
        public string HintNumbers;   // ‘숫자 자세히’용: 못 채운 조건마다 지금 값 / 필요 값(2026-12-09)
        public bool InGallery;   // 이전 회차에 이미 본 엔딩(아니면 화면에 ‘처음’ 표시)
        public int Grade;        // 지금 고르면 받을 등급 1~3(열린 엔딩만, 규칙 9-2)
        public int BestGrade;    // 이전 회차까지 본 가장 높은 등급(못 봤으면 0)
    }

    public class GuestAfterword
    {
        public string GuestId;
        public string Text;
    }

    // 회고 6단계(규칙 9): ① Cg → ② Album → ③ Afterwords(+Epilogue) → ④ Farewell·HeightMarks → ⑤ Memories(딸의 편지) → ⑥ ParentLine
    public class EndingResult
    {
        public string EndingId;
        public string Name;
        public string Cg;
        public int Grade = 1;    // 엔딩 등급(규칙 9-2)
        public List<AlbumPhoto> Album = new List<AlbumPhoto>();
        public List<GuestAfterword> Afterwords = new List<GuestAfterword>();
        public List<string> Epilogue = new List<string>();
        public List<string> Farewell = new List<string>();    // ‘떠나는 날’(키 재기 마지막 줄)
        public List<int> HeightMarks = new List<int>();
        public List<string> Memories = new List<string>();    // 딸의 편지에 담긴 기억 문장(이벤트표 letter)
        public List<string> Letter = new List<string>();      // 딸의 편지 전체(머리말·여는 말·기억·맺음말, ""는 문단 사이)
        public string ParentLine;
    }

    public static class EndingSystem
    {
        // 선택 화면 표시 순서(규칙 9): 특수 → 손님 관계 → 능력치 계열 → 기본
        static readonly string[] GroupOrder = { "special", "guest", "stat", "default" };

        public static List<EndingOption> Evaluate(GameContext ctx)
        {
            var names = NameTable.From(ctx.Defs);
            var list = new List<EndingOption>();
            foreach (var ending in Ordered(ctx.Defs))
            {
                var requires = ConditionParser.Parse(ending.Requires, names).Root;
                bool open = requires.IsMet(ctx);
                if (ending.Hidden && !open) continue;
                bool wish = open && !string.IsNullOrWhiteSpace(ending.ChildWish)
                            && ConditionParser.Parse(ending.ChildWish, names).Root.IsMet(ctx);
                list.Add(new EndingOption
                {
                    Id = ending.Id,
                    Name = ending.Name,
                    Group = ending.Group,
                    Open = open,
                    ChildWish = wish,
                    Hint = open ? "" : (string.IsNullOrWhiteSpace(ending.Hint) ? HintText.Farthest(ctx, requires, ctx.Defs.Balance.Hint.MaxLines) : ending.Hint),   // [조정값] hint.maxLines
                    HintNumbers = open ? "" : HintText.Progress(ctx, requires),
                    InGallery = ctx.Meta.EndingGallery.Contains(ending.Id),
                    Grade = open ? Grade(ctx, ending) : 0,
                    BestGrade = BestGrade(ctx.Meta, ending.Id),
                });
            }
            return list;
        }

        // 엔딩 등급(규칙 9-2): conditions가 있으면 앞에서부터 채운 조건 수 + 1(3단계는 2단계 조건도 채워야 함, 2026-12-09).
        // 없으면 예전 방식: grade.by의 지금 값이 steps[0] 이상이면 2단계, steps[1] 이상이면 3단계. 둘 다 없으면 1단계
        public const int MaxGrade = 3;

        public static int Grade(GameContext ctx, EndingDef ending)
        {
            var grade = ending.Grade;
            if (grade?.Conditions != null && grade.Conditions.Count > 0)
            {
                var names = NameTable.From(ctx.Defs);
                int level = 1;
                foreach (var condition in grade.Conditions)   // [조정값] endings.grade.conditions
                {
                    if (!ConditionParser.Parse(condition, names).Root.IsMet(ctx)) break;
                    level++;
                }
                return System.Math.Min(level, MaxGrade);
            }
            if (grade == null || grade.Steps == null || string.IsNullOrWhiteSpace(grade.By)) return 1;
            int score = GradeScore(ctx, grade.By);
            return 1 + grade.Steps.Count(step => score >= step);   // [조정값] endings.grade.steps
        }

        static int GradeScore(GameContext ctx, string by)
        {
            int colon = by.IndexOf(':');
            if (colon < 0) return 0;
            string kind = by.Substring(0, colon), id = by.Substring(colon + 1);
            if (kind == "gauge") return GaugeAccess.Get(ctx, id);
            return ctx.State.Child.Stats.TryGetValue(id, out int value) ? value : 0;
        }

        // 다회차 기록의 가장 높은 등급. 등급이 생기기 전에 본 엔딩은 1단계, 못 본 엔딩은 0
        public static int BestGrade(MetaProgress meta, string endingId)
        {
            if (meta.EndingGrades != null && meta.EndingGrades.TryGetValue(endingId, out int best) && best > 0) return best;
            return meta.EndingGallery.Contains(endingId) ? 1 : 0;
        }

        // 단계에 맞는 엔딩 한 줄(없으면 epilogue)
        public static List<string> EpilogueFor(EndingDef ending, int grade)
        {
            var byGrade = ending.EpilogueByGrade;
            if (byGrade != null && grade >= 1 && grade <= byGrade.Count && byGrade[grade - 1] != null && byGrade[grade - 1].Count > 0)
                return byGrade[grade - 1];
            return ending.Epilogue ?? new List<string>();
        }

        // 이 회차를 한 권으로: 앨범·일기장 복사 + 요약(능력치 상위, 친해진 손님, 가장 많이 한 활동)
        public static RunRecord RecordRun(GameContext ctx, string endingId)
        {
            var state = ctx.State;
            int top = ctx.Defs.Balance.Archive?.TopStats ?? 3;   // [조정값] archive.topStats
            var record = new RunRecord
            {
                Run = ctx.Meta.Runs,
                EndingId = endingId,
                ChildName = state.Profile.ChildName,
                Parent = state.Profile.Parent,
                ParentName = state.Profile.ParentName,
                Album = state.Album.Select(p => new AlbumPhoto
                {
                    Turn = p.Turn, Age = p.Age, Season = p.Season, AgeStage = p.AgeStage, Outfit = p.Outfit, Decor = p.Decor.ToList(),
                }).ToList(),
                Diary = state.Diary.Select(d => new DiaryEntry { Turn = d.Turn, Season = d.Season, Age = d.Age, Lines = d.Lines.ToList() }).ToList(),
            };
            foreach (var stat in ctx.Defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup)
                         .OrderByDescending(s => state.Child.Stats.TryGetValue(s.Id, out int v) ? v : 0).ThenBy(s => s.Order).Take(top))
                record.TopStats[stat.Id] = state.Child.Stats.TryGetValue(stat.Id, out int value) ? value : 0;
            record.CloseGuests = ctx.Defs.Guests
                .Where(g => Progress.IntimacyLevel(ctx, g.Id) >= ctx.Defs.Balance.Ending.AfterwordLevel)   // [조정값] ending.afterwordLevel
                .Select(g => g.Id).ToList();
            record.TopActivity = ctx.Defs.Activities
                .Select(a => (id: a.Id, count: state.Counters.TryGetValue(a.Id, out int c) ? c : 0))
                .Where(p => p.count > 0)
                .OrderByDescending(p => p.count)
                .Select(p => p.id)
                .FirstOrDefault();
            return record;
        }

        // 열린 엔딩을 고른다. 고른 것만 갤러리에 등록한다. 고를 수 없으면 null.
        public static EndingResult Choose(GameContext ctx, string endingId)
        {
            var option = Evaluate(ctx).FirstOrDefault(o => o.Id == endingId);
            if (option == null || !option.Open) return null;
            var ending = ctx.Defs.Endings.First(e => e.Id == endingId);

            int grade = Grade(ctx, ending);
            bool isNew = ctx.Meta.EndingGallery.Add(endingId);
            if (ctx.Meta.EndingGrades == null) ctx.Meta.EndingGrades = new Dictionary<string, int>();
            ctx.Meta.EndingGrades[endingId] = System.Math.Max(grade, BestGrade(ctx.Meta, endingId));   // 가장 높은 등급만 남김
            foreach (var guest in ctx.State.GuestRelations.Keys) ctx.Meta.GuestDex.Add(guest);
            foreach (var trait in ctx.State.Child.Traits) ctx.Meta.InheritableTraits.Add(trait);   // 특성 기록(규칙 11, 시작 혜택을 엶)
            // 추억 포인트와 끝낸 회차 수(규칙 11 시작 혜택)
            var perks = ctx.Defs.Balance.Perks;
            if (perks != null) ctx.Meta.MemoryPoints += perks.PointsPerEnding + (isNew ? perks.NewEndingBonus : 0);   // [조정값] perks.pointsPerEnding·newEndingBonus
            ctx.Meta.Runs++;
            var record = RecordRun(ctx, endingId);
            record.Grade = grade;
            ctx.Meta.RunRecords.Add(record);   // 지난 회차 모으기(규칙 12)
            ctx.Bus.Publish(new EndingChosen { EndingId = endingId, NewInGallery = isNew, Grade = grade });

            var result = new EndingResult
            {
                EndingId = ending.Id,
                Name = ending.Name,
                Cg = ending.Cg,
                Grade = grade,
                Epilogue = EpilogueFor(ending, grade).Select(line => TextVars.Apply(ctx, line)).ToList(),
                Album = ctx.State.Album.ToList(),
            };

            // 손님 후일담: 정해진 친밀도 단계 이상인 손님
            foreach (var guest in ctx.Defs.Guests)
                if (!string.IsNullOrEmpty(guest.Afterword)
                    && Progress.IntimacyLevel(ctx, guest.Id) >= ctx.Defs.Balance.Ending.AfterwordLevel)   // [조정값] afterwordLevel
                    result.Afterwords.Add(new GuestAfterword { GuestId = guest.Id, Text = TextVars.Apply(ctx, guest.Afterword) });

            // 떠나는 날: 키 재기 기둥의 마지막 줄(timing ending인 연령 전환 이벤트의 대사)
            foreach (var ev in ctx.Defs.Events.Where(e => e.Kind == "age" && e.Timing == "ending"))
                result.Farewell.AddRange(ev.Lines.Select(l => TextVars.Apply(ctx, l)));
            result.HeightMarks = ctx.State.ShopDecor.HeightMarks.ToList();
            if (!result.HeightMarks.Contains(ctx.State.Calendar.Age)) result.HeightMarks.Add(ctx.State.Calendar.Age);

            // 딸의 편지(규칙 9, 2026-12-09 기본안): 머리말 → 연령 단계마다 여는 말 + letter가 있는 최근 기억 → 유대에 따른 맺음말.
            // letter가 빈 기억은 빼고, 그 단계에 쓸 문장이 없으면 여는 말도 뺀다.
            var balance = ctx.Defs.Balance.Ending;
            if (!string.IsNullOrWhiteSpace(balance.LetterHead)) result.Letter.Add(TextVars.Apply(ctx, balance.LetterHead));   // [조정값] ending.letterHead
            foreach (var stage in ctx.Defs.Balance.Stages)
            {
                var letters = ctx.State.MemoryLog
                    .Where(tag => StageOf(ctx, tag) == stage.Id)
                    .Select(tag => ctx.Defs.Events.FirstOrDefault(e => e.Id == tag)?.Letter)
                    .Where(text => !string.IsNullOrWhiteSpace(text))
                    .ToList();
                var picked = letters.Skip(System.Math.Max(0, letters.Count - balance.MemoryCount))   // [조정값] 단계마다 기억 수
                    .Select(text => TextVars.Apply(ctx, text)).ToList();
                if (picked.Count == 0) continue;
                result.Letter.Add("");
                var opener = balance.LetterOpeners?.FirstOrDefault(o => o.Stage == stage.Id);         // [조정값] ending.letterOpeners
                if (opener != null && !string.IsNullOrWhiteSpace(opener.Text)) result.Letter.Add(TextVars.Apply(ctx, opener.Text));
                result.Letter.AddRange(picked);
                result.Memories.AddRange(picked);
            }
            var closing = ByBond(ctx, balance.LetterClosings);                                          // [조정값] ending.letterClosings
            if (closing != null)
            {
                result.Letter.Add("");
                result.Letter.Add(TextVars.Apply(ctx, closing.Text));
            }

            // 유대에 따른 부모의 마지막 대사: 기준을 넘은 것 중 가장 높은 줄
            result.ParentLine = TextVars.Apply(ctx, ByBond(ctx, balance.BondLines)?.Text ?? "");
            return result;
        }

        // 유대가 minBond 이상인 줄 중 기준이 가장 높은 것(없으면 null)
        static BondLine ByBond(GameContext ctx, List<BondLine> lines) =>
            (lines ?? new List<BondLine>())
                .Where(l => ctx.State.Child.Bond >= l.MinBond)
                .OrderByDescending(l => l.MinBond)
                .FirstOrDefault();

        // 단계가 기록되지 않은 기억(단계 기록이 생기기 전의 세이브)은 첫 단계로 본다.
        static string StageOf(GameContext ctx, string tag) =>
            ctx.State.MemoryStage.TryGetValue(tag, out var stage) ? stage : ctx.Defs.Balance.Stages[0].Id;

        static IEnumerable<EndingDef> Ordered(GameDefinitions defs) =>
            defs.Endings
                .OrderBy(e => { int i = System.Array.IndexOf(GroupOrder, e.Group); return i < 0 ? GroupOrder.Length : i; })
                .ThenBy(e => e.Order);
    }
}
