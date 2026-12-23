using System.Collections.Generic;
using System.Linq;
using MysteryShop.Definitions;

// 로더 검사. tools/validate_data.py와 같은 순서·같은 문구로 보고한다(docs/03-data-format.md "로더 검사").
namespace MysteryShop.Common
{
    public class ValidationReport
    {
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Warnings = new List<string>();

        public void Error(string where, string message) => Errors.Add($"[오류] {where}: {message}");
        public void Warn(string where, string message) => Warnings.Add($"[경고] {where}: {message}");
        public bool HasErrors => Errors.Count > 0;
    }

    public class DataValidator
    {
        static readonly string[] FlagPrefixes = { "ev_", "ch_", "trait_", "end_", "count_", "meta_" };
        static readonly string[] Timings = { "during", "after", "plan", "opening", "ending" };

        static bool SceneOutfitExists(GameDefinitions defs, string name) =>
            defs.Balance.Stages.Any(s => defs.Outfits.Any(o => o.Id == $"{s.Id}_{name}"));
        const string GladTag = "glad";

        readonly GameDefinitions defs;
        readonly NameTable names;
        readonly ValidationReport report = new ValidationReport();
        readonly Dictionary<string, string> flagsRead = new Dictionary<string, string>();
        readonly HashSet<string> flagsSet = new HashSet<string>();
        readonly HashSet<string> queuedEvents = new HashSet<string>();
        readonly Dictionary<string, HashSet<string>> ids;

        DataValidator(GameDefinitions defs)
        {
            this.defs = defs;
            names = NameTable.From(defs);
            ids = new Dictionary<string, HashSet<string>>
            {
                ["stat"] = Set(defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup).Select(s => s.Id)),
                ["gauge"] = Set(defs.Stats.Where(s => s.Group == GameDefinitions.GaugeGroup).Select(s => s.Id)
                    .Append(GameDefinitions.MoodId)),
                ["act"] = Set(defs.Activities.Select(a => a.Id)),
                ["cat"] = Set(defs.Activities.Select(a => a.Category)),
                ["guest"] = Set(defs.Guests.Select(g => g.Id)),
                ["event"] = Set(defs.Events.Select(e => e.Id)),
                ["item"] = Set(defs.Items.Select(i => i.Id)),
                ["trait"] = Set(defs.Traits.Select(t => t.Id)),
                ["loc"] = Set(defs.Locations.Select(l => l.Id)),
                ["ending"] = Set(defs.Endings.Select(e => e.Id)),
                ["decor"] = Set(defs.Decor.Select(d => d.Id)),
                ["outfit"] = Set(defs.Outfits.Select(o => o.Id)),
            };
        }

        static HashSet<string> Set(IEnumerable<string> items) => new HashSet<string>(items);

        public static ValidationReport Validate(GameDefinitions defs)
        {
            var validator = new DataValidator(defs);
            validator.Run();
            return validator.report;
        }

        void Run()
        {
            CheckDuplicates("activities", defs.Activities.Select(a => a.Id));
            CheckDuplicates("guests", defs.Guests.Select(g => g.Id));
            CheckDuplicates("requests", defs.Requests.Select(r => r.Id));
            CheckDuplicates("events", defs.Events.Select(e => e.Id));
            CheckDuplicates("items", defs.Items.Select(i => i.Id));
            CheckDuplicates("traits", defs.Traits.Select(t => t.Id));
            CheckDuplicates("perks", defs.Perks.Select(p => p.Id));
            CheckDuplicates("locations", defs.Locations.Select(l => l.Id));
            CheckDuplicates("endings", defs.Endings.Select(e => e.Id));
            CheckDuplicates("decor", defs.Decor.Select(d => d.Id));
            CheckDuplicates("outfits", defs.Outfits.Select(o => o.Id));
            CheckDuplicates("bubbles", defs.Bubbles.Select(b => b.Id));
            CheckDuplicates("seasons", defs.Seasons.Select(x => x.Id));

            CheckActivities();
            CheckGuests();
            CheckRequests();
            CheckEvents();
            CheckItemsTraitsLocations();
            CheckPerks();
            CheckEndings();
            CheckPresentationTables();
            CheckBalance();
            CheckReachability();
        }

        void CheckDuplicates(string table, IEnumerable<string> rowIds)
        {
            var seen = new HashSet<string>();
            foreach (var id in rowIds)
                if (!seen.Add(id)) report.Error(table, $"id 중복 '{id}'");
        }

        void CheckActivities()
        {
            foreach (var a in defs.Activities)
            {
                string where = $"activities/{a.Id}";
                // count:<id>와 count:<분류>가 같은 이름이면 두 횟수가 섞인다
                if (ids["cat"].Contains(a.Id))
                    report.Error(where, $"활동 id '{a.Id}'가 분류 이름과 겹침");
                CheckCondition(a.Unlock, where);
                CheckEffects(a.Effects, where);
                // 활동이 미는 성향(규칙 6): "축+n, 축-n"
                if (!string.IsNullOrWhiteSpace(a.Tend))
                    foreach (var part in a.Tend.Split(new[] { ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries))
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(part.Trim(), @"^(\w+)([+-]\d+)$");
                        if (!m.Success) report.Error(where, $"성향 문법 오류 '{part.Trim()}'(예: extrovert+1)");
                        else if (!TendencyAxes().Contains(m.Groups[1].Value)) report.Error(where, $"없는 성향 축 '{m.Groups[1].Value}'");
                    }
                var parts = new[] { a.Primary?.Stat, a.Secondary?.Stat }.Concat(a.Decrease.Select(d => d.Stat));
                foreach (var stat in parts.Where(s => s != null))
                    if (!ids["stat"].Contains(stat) && !ids["gauge"].Contains(stat))
                        report.Error(where, $"없는 능력치 '{stat}'");
                if (!string.IsNullOrEmpty(a.Location) && !ids["loc"].Contains(a.Location))
                    report.Error(where, $"없는 장소 '{a.Location}'");
                if (a.Secondary != null && a.Secondary.Min > a.Secondary.Max)
                    report.Error(where, $"부 능력치 범위가 잘못됨(최소 {a.Secondary.Min}, 최대 {a.Secondary.Max})");
                CheckBands(a, where);
                if (a.Targets != null && a.Targets != "request")
                    report.Error(where, $"알 수 없는 targets '{a.Targets}'");
            }
        }

        // 시간대 이름, 빈 bands, 유년기 한도로도 넣을 수 없는 AP
        void CheckBands(ActivityDef a, string where)
        {
            var schedule = defs.Balance.Schedule;
            if (a.Bands.Count == 0)
            {
                report.Error(where, "넣을 수 있는 시간대(bands)가 비어 있음");
                return;
            }
            foreach (var band in a.Bands)
                if (!schedule.Bands.ContainsKey(band)) report.Error(where, $"알 수 없는 시간대 '{band}'");
            // 처음부터 열린 활동은 유년기 한도에, 열림 조건이 있는 활동은 어느 연령 한도든 하나에 들어가면 된다(2026-12-23, 04 279)
            bool Fits(Dictionary<string, int> limits) => a.Bands.Any(b => limits.TryGetValue(b, out int limit) && a.Ap <= limit);
            if (string.IsNullOrEmpty(a.Unlock))
            {
                if (!Fits(schedule.ApByStage["child"])) report.Error(where, $"AP {a.Ap}가 넣을 수 있는 시간대의 유년기 한도보다 큼");
            }
            else if (!schedule.ApByStage.Values.Any(Fits))
                report.Error(where, $"AP {a.Ap}가 넣을 수 있는 시간대의 어느 연령 한도보다도 큼");
        }

        void CheckGuests()
        {
            foreach (var g in defs.Guests)
            {
                string where = $"guests/{g.Id}";
                CheckCondition(g.Visit, where);
                if (!ids["item"].Contains(g.Likes)) report.Error(where, $"없는 선물 '{g.Likes}'");
                foreach (var episode in g.Episodes.Values)
                {
                    if (!ids["event"].Contains(episode)) report.Error(where, $"없는 에피소드 이벤트 '{episode}'");
                    queuedEvents.Add(episode);
                }
                if (defs.Requests.All(r => r.Guest != g.Id))
                    report.Warn(where, "의뢰가 하나도 없음(친밀도를 올릴 경로 확인 필요)");
                if (string.IsNullOrEmpty(g.Gift)) report.Warn(where, "선물 장식(gift)이 정해지지 않음");
                else if (!ids["decor"].Contains(g.Gift)) report.Error(where, $"없는 장식 '{g.Gift}'(gift)");
                if (!string.IsNullOrEmpty(g.MeetAt) && !ids["loc"].Contains(g.MeetAt)) report.Error(where, $"없는 장소 '{g.MeetAt}'(meetAt)");
            }
        }

        void CheckRequests()
        {
            foreach (var r in defs.Requests)
            {
                string where = $"requests/{r.Id}";
                if (!ids["guest"].Contains(r.Guest)) report.Error(where, $"없는 손님 '{r.Guest}'");
                CheckCondition(r.Appear, where);
                CheckEffects(r.Growth, where);
                CheckChoices(r.Choices, where);
                if (r.Choices.All(c => !string.IsNullOrEmpty(c.Condition)))
                    report.Warn(where, "조건 없는 선택지가 없음(막다른 화면 위험)");
            }
        }

        void CheckEvents()
        {
            foreach (var e in defs.Events)
            {
                string where = $"events/{e.Id}";
                CheckCondition(e.Condition, where);
                CheckEffects(e.Effects, where);
                CheckChoices(e.Choices, where);
                if (!string.IsNullOrEmpty(e.Speaker) && !ids["guest"].Contains(e.Speaker))
                    report.Error(where, $"없는 손님 '{e.Speaker}'(speaker)");
                // 손님 표정(2026-11-20): speaker가 있을 때만, presentation.guestFaces 안의 이름
                if (!string.IsNullOrEmpty(e.SpeakerFace))
                {
                    if (e.Speaker == null) report.Error(where, "speaker 없이 speakerFace만 있음");
                    else if (!(defs.Balance.Presentation.GuestFaces ?? new List<string>()).Contains(e.SpeakerFace))
                        report.Error(where, $"없는 손님 표정 '{e.SpeakerFace}'");
                }
                // 장면 옷(2026-11-26): 어느 단계에든 <단계>_<이름> 복장이 있어야 함
                if (!string.IsNullOrEmpty(e.Outfit) && !SceneOutfitExists(defs, e.Outfit))
                    report.Error(where, $"장면 옷 '{e.Outfit}'에 맞는 복장이 어느 단계에도 없음");
                if (e.Choices.Count > 0 && e.Choices.All(c => !string.IsNullOrEmpty(c.Condition)))
                    report.Warn(where, "조건 없는 선택지가 없음(막다른 화면 위험)");
                if (!Timings.Contains(e.Timing)) report.Error(where, $"알 수 없는 timing '{e.Timing}'");
                if ((e.Kind == "talk") != (e.Timing == "plan"))
                    report.Error(where, "부모 대화(kind talk)는 timing plan으로만 씀");
                if ((e.Timing == "opening" || e.Timing == "ending") && e.Choices.Count > 0)
                    report.Error(where, "오프닝·떠나는 날 이벤트에는 선택지를 둘 수 없음");
                // 딸의 편지(2026-12-09): 기억을 남기는 이벤트는 편지 문장이 있어야 회고 편지에 나온다
                if (e.Memory && string.IsNullOrWhiteSpace(e.Letter))
                    report.Warn(where, "기억을 남기는 이벤트인데 편지 문장(letter)이 비어 있음");
            }
        }

        void CheckChoices(List<ChoiceDef> choices, string where)
        {
            for (int i = 0; i < choices.Count; i++)
            {
                string choiceWhere = $"{where}/선택지{i + 1}";
                CheckCondition(choices[i].Condition, choiceWhere);
                CheckEffects(choices[i].Effects, choiceWhere);
                string tag = choices[i].Tag;
                if (tag != null && tag != GladTag && !ids["stat"].Contains(tag))
                    report.Error(choiceWhere, $"알 수 없는 표시 '{tag}'(tag)");
            }
        }

        // 특성·시작 혜택 보정(규칙 6·11): activity_bonus(target = 활동 id 또는 분류), shop_income(target 없음)
        void CheckModifier(TraitModifier mod, string where)
        {
            if (mod == null) return;
            if (mod.Type == Modifiers.ActivityBonus)
            {
                if (!ids["act"].Contains(mod.Target) && !ids["cat"].Contains(mod.Target))
                    report.Error(where, $"보정 대상 '{mod.Target}'이 활동 id도 분류도 아님");
            }
            else if (mod.Type == Modifiers.ShopIncome)
            {
                if (!string.IsNullOrEmpty(mod.Target)) report.Error(where, "shop_income 보정에는 대상(target)을 두지 않음");
            }
            else report.Error(where, $"알 수 없는 보정 종류 '{mod.Type}'");
        }

        // 시작 혜택(규칙 11): 열림 조건은 다회차 조건만, 비용 0 이상, 시작 효과, 보정
        static readonly string[] PerkUnlockKinds = { "meta", "runs" };

        void CheckPerks()
        {
            foreach (var perk in defs.Perks)
            {
                string where = $"perks/{perk.Id}";
                CheckCondition(perk.Unlock, where);
                foreach (var atom in ConditionParser.Parse(perk.Unlock, names).Atoms)
                    if (!PerkUnlockKinds.Contains(atom.Kind))
                        report.Error(where, $"열림 조건에는 meta:·runs>=만 쓸 수 있음('{atom.Kind}')");
                if (perk.Cost < 0) report.Error(where, "비용(cost)은 0 이상");
                CheckEffects(perk.Start, where);
                CheckModifier(perk.Modifier, where);
            }
            var perks = defs.Balance.Perks;
            if (defs.Perks.Count > 0 && (perks == null || perks.PointsPerEnding < 1))
                report.Error("balance/perks", "pointsPerEnding은 1 이상");
        }

        void CheckItemsTraitsLocations()
        {
            foreach (var item in defs.Items)
            {
                string where = $"items/{item.Id}";
                CheckCondition(item.Sell, where);
                CheckEffects(item.Use, where);
                foreach (var guest in item.LikedBy)
                    if (!ids["guest"].Contains(guest)) report.Error(where, $"없는 손님 '{guest}'");
                if (item.Outfit != null && !ids["outfit"].Contains(item.Outfit))
                    report.Error(where, $"없는 복장 '{item.Outfit}'");
            }
            foreach (var trait in defs.Traits)
            {
                CheckCondition(trait.Gain, $"traits/{trait.Id}");
                CheckModifier(trait.Modifier, $"traits/{trait.Id}");
            }
            foreach (var location in defs.Locations)
            {
                string where = $"locations/{location.Id}";
                CheckCondition(location.Unlock, where);
                foreach (var ev in location.RandomEvents.Concat(location.DuskEvents ?? new List<string>()))
                {
                    if (!ids["event"].Contains(ev)) report.Error(where, $"없는 이벤트 '{ev}'");
                    else if (defs.Events.First(e => e.Id == ev).Timing != "during")
                        report.Error(where, $"활동 중 이벤트가 아님 '{ev}'");
                    queuedEvents.Add(ev);
                }
            }
        }

        const int EndingSystemGrades = 3;   // 엔딩 등급 단계 수(규칙 9-2)

        void CheckEndings()
        {
            int defaults = defs.Endings.Count(e => string.IsNullOrWhiteSpace(e.Requires));
            if (defaults != 1) report.Error("endings", $"조건 없는 기본 엔딩이 {defaults}개(정확히 1개여야 함)");
            foreach (var e in defs.Endings)
            {
                string where = $"endings/{e.Id}";
                CheckCondition(e.Requires, where);
                CheckCondition(e.ChildWish, where);
                // 엔딩 등급(규칙 9-2)
                if (e.Grade?.Conditions != null)
                {
                    // 여러 조건 등급(2026-12-09): [2단계 조건, 3단계 조건]
                    if (e.Grade.By != null || e.Grade.Steps != null) report.Error(where, "grade에 conditions와 by·steps를 같이 씀");
                    if (e.Grade.Conditions.Count != EndingSystemGrades - 1) report.Error(where, $"grade.conditions는 {EndingSystemGrades - 1}개여야 함(2단계·3단계)");
                    foreach (var condition in e.Grade.Conditions) CheckCondition(condition, where);
                }
                else if (e.Grade != null)
                {
                    string by = e.Grade.By ?? "";
                    int colon = by.IndexOf(':');
                    string kind = colon < 0 ? "" : by.Substring(0, colon), id = colon < 0 ? "" : by.Substring(colon + 1);
                    if (!((kind == "stat" && ids["stat"].Contains(id)) || (kind == "gauge" && ids["gauge"].Contains(id))))
                        report.Error(where, $"grade.by '{by}'가 성장 능력치도 관리 게이지도 아님");
                    var steps = e.Grade.Steps;
                    if (steps == null || steps.Count != 2 || steps[0] >= steps[1]) report.Error(where, "grade.steps는 오름차순 2개여야 함");
                }
                if (e.EpilogueByGrade != null && e.EpilogueByGrade.Count != EndingSystemGrades)
                    report.Error(where, $"epilogueByGrade는 {EndingSystemGrades}단계여야 함");
            }
        }

        // 장식·복장·한마디·계절표(규칙 5·12)
        void CheckPresentationTables()
        {
            var stages = defs.Balance.Stages.Select(x => x.Id).ToList();
            var seasonIds = Set(defs.Seasons.Select(x => x.Id));
            var types = defs.Balance.Types ?? new TypesBalance();   // 종류의 동작 표: 표가 쓰는 종류는 모두 여기 있어야 한다
            foreach (var d in defs.Decor)
            {
                string where = $"decor/{d.Id}";
                CheckCondition(d.Condition, where);
                if (types.DecorKinds == null || types.DecorKinds.All(k => k.Id != d.Kind)) report.Error(where, $"알 수 없는 종류 '{d.Kind}'");
                if ((defs.Balance.Ui?.DecorSlots ?? new List<DecorSlotDef>()).All(x => x.Id != d.Slot)) report.Error(where, $"알 수 없는 칸 '{d.Slot}'");
            }
            foreach (var o in defs.Outfits)
            {
                string where = $"outfits/{o.Id}";
                if (string.IsNullOrEmpty(o.Name)) report.Error(where, "복장의 name이 비어 있음");
                if (o.Modifier != null && !defs.OutfitKind(o.Kind).Outing) report.Error(where, "외출복이 아닌 복장에 modifier가 있음");
                else CheckModifier(o.Modifier, where);
                if (!stages.Contains(o.Stage)) report.Error(where, $"없는 나이대 '{o.Stage}'");
                if (types.OutfitKinds == null || types.OutfitKinds.All(k => k.Id != o.Kind)) report.Error(where, $"알 수 없는 종류 '{o.Kind}'");
                if (defs.OutfitKind(o.Kind).Seasonal && (o.Season == null || !seasonIds.Contains(o.Season)))
                    report.Error(where, $"평상복의 계절이 계절표에 없음 '{o.Season}'");
                if (o.Source != OutfitDef.DefaultSource && !ids["item"].Contains(o.Source))
                    report.Error(where, $"얻는 방법(source)이 default도 아이템 id도 아님 '{o.Source}'");
            }
            foreach (var stage in defs.Outfits.Select(o => o.Stage).Distinct())
            {
                int casual = defs.Outfits.Count(o => o.Stage == stage && defs.OutfitKind(o.Kind).Seasonal);
                if (casual != defs.Seasons.Count) report.Warn("outfits", $"나이대 '{stage}'의 계절 평상복이 {casual}벌(계절마다 1벌)");
            }
            foreach (var b in defs.Bubbles)
            {
                string where = $"bubbles/{b.Id}";
                CheckCondition(b.Condition, where);
                if (!BubbleDef.Screens.Contains(b.Screen)) report.Error(where, $"알 수 없는 화면 '{b.Screen}'");
                if (!b.Once && System.Text.RegularExpressions.Regex.IsMatch(b.Condition ?? "", @"(?<!!)mem:"))
                    report.Warn(where, "기억 조건(mem:)을 쓰는 한마디인데 once가 아님");
            }
            foreach (var season in defs.Balance.Prototype.Seasons)
                if (!seasonIds.Contains(season)) report.Error("seasons", $"계절 '{season}'이 계절표에 없음");
            foreach (var season in seasonIds)
                if (!defs.Balance.Prototype.Seasons.Contains(season)) report.Error("seasons", $"prototype.seasons에 없는 계절 '{season}'");
        }

        // balance.json 안의 조건·효과 문자열도 같은 문법으로 확인한다.
        // 축제 판정(규칙 7)
        void CheckFestival(List<string> stageIds)
        {
            var festival = defs.Balance.Festival;
            if (festival == null) return;
            const string where = "balance/festival";
            if (defs.FindSeason(festival.Season) == null) report.Error(where, $"없는 계절 '{festival.Season}'");
            if (!string.IsNullOrEmpty(festival.PrepFlag)) CheckFlagPrefix(festival.PrepFlag, where);   // 출품 준비(규칙 5)
            foreach (var entry in festival.Entries ?? new List<FestivalEntry>())
            {
                if (!ids["stat"].Contains(entry.Stat)) report.Error(where, $"없는 능력치 '{entry.Stat}'");
                if (!stageIds.Contains(entry.FromStage)) report.Error(where, $"없는 나이대 '{entry.FromStage}'");
            }
            var grades = festival.Grades ?? new List<FestivalGrade>();
            for (int i = 0; i < grades.Count; i++)
            {
                CheckEffects(grades[i].Effects, $"{where}.{grades[i].Id}");
                foreach (var stage in (grades[i].Min ?? new Dictionary<string, int>()).Keys)
                    if (!stageIds.Contains(stage)) report.Error(where, $"없는 나이대 '{stage}'");
                if (i == grades.Count - 1 && grades[i].Min != null && grades[i].Min.Count > 0)
                    report.Error(where, "마지막 상(참가상)에는 기준(min)을 두지 않음");
            }
        }

        void CheckBalance()
        {
            foreach (var talent in defs.Balance.Growth.Talent)
            {
                CheckCondition(talent.Condition, "balance/growth.talent");
                // 재능표(규칙 1): 분류·배율·숙련 승급
                if (talent.Category != null && !ids["cat"].Contains(talent.Category)) report.Error("balance/growth.talent", $"없는 활동 분류 '{talent.Category}'");
                if (talent.Multiplier <= 0) report.Error("balance/growth.talent", "multiplier는 0보다 커야 함");
                if (talent.MasteryStep < 0) report.Error("balance/growth.talent", "masteryStep은 0 이상");
            }
            CheckEffects(defs.Balance.Fatigue.CollapseEffects, "balance/fatigue.collapseEffects");
            foreach (var pair in defs.Balance.Conversation.Effects) CheckEffects(pair.Value, $"balance/conversation.{pair.Key}");
            foreach (var pain in defs.Balance.GrowingPains ?? new List<GrowingPainDef>())
            {
                string where = $"balance/growingPains.{pain.Id}";
                CheckEffects(pain.PerTurn, where);
                CheckEffects(pain.ResolveEffects, where);
                if (pain.MaxTurns < 1) report.Error(where, "maxTurns는 1 이상");
            }
            var stageIds = defs.Balance.Stages.Select(x => x.Id).ToList();
            CheckFestival(stageIds);
            if (!stageIds.Contains(defs.Balance.Hint.NearEndingFrom))
                report.Error("balance/hint", $"없는 나이대 '{defs.Balance.Hint.NearEndingFrom}'");
            foreach (var stage in (defs.Balance.Festival?.Cg ?? new Dictionary<string, string>()).Keys)
                if (!stageIds.Contains(stage)) report.Error("balance/festival", $"없는 나이대 '{stage}'(cg)");
            // 타이틀 그림 돌려쓰기(04 236)
            var titleArts = defs.Balance.Title?.Arts ?? new List<string>();
            if (titleArts.Any(string.IsNullOrWhiteSpace)) report.Error("balance/title", "빈 그림 이름");
            foreach (var art in titleArts.Where(a => !string.IsNullOrWhiteSpace(a)).GroupBy(a => a).Where(g => g.Count() > 1))
                report.Error("balance/title", $"겹친 그림 '{art.Key}'");
            // 엔딩 힌트·딸의 편지(2026-12-09)
            var levels = defs.Balance.Hint.Levels ?? new List<HintLevel>();
            if (levels.Count == 0 || levels[levels.Count - 1].AtLeast != 0 || levels.Zip(levels.Skip(1), (a, b) => a.AtLeast > b.AtLeast).Any(ok => !ok))
                report.Error("balance/hint", "levels는 기준이 큰 것부터, 마지막 기준은 0");
            if (defs.Balance.Hint.MaxLines < 1) report.Error("balance/hint", "maxLines는 1 이상");
            foreach (var opener in defs.Balance.Ending.LetterOpeners ?? new List<LetterOpener>())
                if (!stageIds.Contains(opener.Stage)) report.Error("balance/ending", $"없는 나이대 '{opener.Stage}'(letterOpeners)");
            if ((defs.Balance.Ending.LetterClosings?.Count ?? 0) == 0) report.Error("balance/ending", "letterClosings가 비어 있음");
            foreach (var stage in defs.Balance.Bubble.QuietStages.Keys)
                if (!stageIds.Contains(stage)) report.Error("balance/bubble", $"없는 나이대 '{stage}'");
            foreach (var stage in defs.Balance.Wardrobe.RefuseStages.Keys)
                if (!stageIds.Contains(stage)) report.Error("balance/wardrobe", $"없는 나이대 '{stage}'(refuseStages)");
            if (!stageIds.Contains(defs.Balance.Wardrobe.DelegateFrom))
                report.Error("balance/wardrobe", $"없는 나이대 '{defs.Balance.Wardrobe.DelegateFrom}'(delegateFrom)");
            if (!string.IsNullOrEmpty(defs.Balance.Wardrobe.SickOutfit) && !SceneOutfitExists(defs, defs.Balance.Wardrobe.SickOutfit))
                report.Error("balance/wardrobe", $"장면 옷 '{defs.Balance.Wardrobe.SickOutfit}'에 맞는 복장이 어느 단계에도 없음(sickOutfit)");
            foreach (var item in defs.Items)
                if (defs.Balance.Types?.ItemCategories == null || defs.Balance.Types.ItemCategories.All(c => c.Id != item.Category)) report.Error($"items/{item.Id}", $"알 수 없는 종류 '{item.Category}'");
                else if (defs.ItemCategory(item.Category).Wardrobe && item.Outfit == null) report.Error($"items/{item.Id}", "의상인데 outfit이 비어 있음");
            foreach (var key in new[] { "tired", "bias", "good", "normal", "low" })
                if (!defs.Balance.Presentation.Faces.ContainsKey(key))
                    report.Error("balance/presentation", $"표정 '{key}'가 faces에 없음");
            if (defs.Balance.Presentation.PhotoDecorMax < 0) report.Error("balance/presentation", "photoDecorMax는 0 이상이어야 함");
            if (defs.Balance.Guest.GiftPerTurn < 0) report.Error("balance/guest", "giftPerTurn는 0 이상이어야 함");
            if (defs.Balance.Presentation.TiredFatigue < 1) report.Error("balance/presentation", "tiredFatigue는 1 이상이어야 함");
            foreach (var slot in defs.Balance.SkipYear.Schedule)
            {
                var pair = slot.Split(':');
                if (pair.Length != 2 || !defs.Balance.Schedule.Bands.ContainsKey(pair[0]) || !ids["act"].Contains(pair[1]))
                    report.Error("balance/skipYear", $"일정 형식이 잘못됨 '{slot}'(시간대:활동)");
            }
            if (!ids["act"].Contains(defs.Balance.Fatigue.CollapseLock))
                report.Error("balance/fatigue.collapseLock", $"없는 act id '{defs.Balance.Fatigue.CollapseLock}'");
            var sound = defs.Balance.Sound;
            if (sound != null)
            {
                foreach (var part in new[] { ("music", sound.Music), ("ambience", sound.Ambience), ("hooks", sound.Hooks), ("eventCues", sound.EventCues) })
                    foreach (var cue in part.Item2.Values)
                        if (!sound.Cues.ContainsKey(cue)) report.Error("balance/sound", $"없는 소리 '{cue}'({part.Item1})");
                foreach (var key in sound.Music.Keys)
                    if (!SoundBalance.Screens.Contains(key)) report.Error("balance/sound", $"알 수 없는 화면 '{key}'(music)");
                foreach (var key in sound.Ambience.Keys)
                    if (!defs.Seasons.Any(x => x.Id == key)) report.Error("balance/sound", $"없는 계절 '{key}'(ambience)");
                foreach (var key in sound.EventCues.Keys)
                    if (!ids["event"].Contains(key)) report.Error("balance/sound", $"없는 이벤트 '{key}'(eventCues)");
            }
            // 반복 줄이기·손님 만남(2026-12-09)
            var repeat = defs.Balance.Growth.RepeatInTurn;
            if (repeat == null || repeat.Count == 0 || repeat[0] != 1.0 || repeat.Any(v => v < 0 || v > 1))
                report.Error("balance/growth", "repeatInTurn이 비었거나 첫 값이 1이 아니거나 0~1 밖");
            var guestBalance = defs.Balance.Guest;
            if (guestBalance.GreetYears < 0 || guestBalance.OutingMeetChance < 0 || guestBalance.OutingMeetChance > 100)
                report.Error("balance/guest", "greetYears·outingMeetChance가 0 미만이거나 확률이 100 초과");
            var stageList = defs.Balance.Stages.Select(x => x.Id).ToList();
            foreach (var key in (defs.Balance.Highlight.StatLines ?? new Dictionary<string, List<string>>()).Keys)
            {
                int dot = key.IndexOf('.');
                bool ok = dot < 0 ? stageList.Contains(key)
                    : ids["stat"].Contains(key.Substring(0, dot)) && stageList.Contains(key.Substring(dot + 1));
                if (!ok) report.Error("balance/highlight", $"statLines의 열쇠 '{key}'가 <나이대>·<능력치 id>.<나이대>가 아님");
            }
            var steps = defs.Balance.Ui?.ArrowSteps;
            if (steps != null && (steps.Count == 0 || steps[0] < 1 || steps.Zip(steps.Skip(1), (a, b) => b > a).Any(ok => !ok)))
                report.Error("balance/ui", "arrowSteps가 1 이상의 오름차순이 아님");
            var ui = defs.Balance.Ui;
            bool Blank(string text) => string.IsNullOrWhiteSpace(text);
            if (ui != null && (Blank(ui.ShopName) || Blank(ui.DefaultChildName)
                || ui.Lines == null || Blank(ui.Lines.NewGamePreview) || Blank(ui.Lines.ConsultWish) || Blank(ui.Lines.ConsultOther)))
                report.Error("balance/ui", "shopName·defaultChildName이 비었거나 lines(newGamePreview·consultWish·consultOther)에 빠진 칸이 있음");
            if (ui != null)
            {
                // 이름표: 표가 쓰는 분류·종류 id는 모두 화면 이름이 있어야 한다(새 분류는 이름만 더하면 됨)
                var moods = new[] { "good", "normal", "low" };
                var talkKinds = defs.Balance.Conversation.Effects.Keys.ToList();
                var gaugeIds = defs.Stats.Where(x => x.Group == GameDefinitions.GaugeGroup).Select(x => x.Id).Append(GameDefinitions.MoodId).ToList();
                var needed = new (string group, IEnumerable<string> used)[]
                {
                    (Words.Mood, moods), (Words.MoodWhen, moods), (Words.StageGroup, stageIds), (Words.TalkStaging, stageIds),
                    (Words.ParentGroup, new[] { "mom", "dad" }),
                    (Words.ActivityCategory, defs.Activities.Select(a => a.Category)), (Words.ItemCategory, defs.Items.Select(i => i.Category)),
                    (Words.OutfitKind, defs.Outfits.Select(o => o.Kind)), (Words.EventKind, defs.Events.Select(e => e.Kind)),
                    (Words.GuestKind, defs.Guests.Select(g => g.Kind)), (Words.TalkKind, talkKinds), (Words.TalkLine, talkKinds),
                    (Words.Gauge, new[] { GameDefinitions.MoodId }), (Words.GaugeUp, gaugeIds), (Words.GaugeDown, gaugeIds),
                };
                foreach (var (group, used) in needed)
                    foreach (string id in used.Where(x => x != null).Distinct())
                        if (!Words.TryOf(defs, group, id, out var word) || Blank(word))
                            report.Error("balance/ui", $"names.{group}에 '{id}'의 이름이 없음");
                foreach (string kind in defs.Guests.Select(g => g.Kind).Distinct())
                    if ((ui.GuestGroups ?? new List<GuestGroupDef>()).Count(x => x.Kinds != null && x.Kinds.Contains(kind)) != 1)
                        report.Error("balance/ui", $"guestGroups에 손님 종류 '{kind}'가 없거나 두 번 들어 있음");
                foreach (string key in ArtNames.Keys)
                    if (ui.ArtNames == null || !ui.ArtNames.TryGetValue(key, out var pattern) || Blank(pattern))
                        report.Error("balance/ui", $"artNames에 '{key}' 이름 틀이 없음");
                if (Blank(defs.Balance.Wardrobe.StandName)) report.Error("balance/wardrobe", "standName(딸 그림 이름 틀)이 비어 있음");
                var looks = ui.Particles ?? new Dictionary<string, ParticleLook>();
                foreach (var season in defs.Seasons.Where(x => !string.IsNullOrEmpty(x.Particle) && !looks.ContainsKey(x.Particle)))
                    report.Error($"seasons/{season.Id}", $"ui.particles에 없는 날림 효과 '{season.Particle}'");
                foreach (var pair in looks)
                    if (pair.Value == null || pair.Value.Color == null || !System.Text.RegularExpressions.Regex.IsMatch(pair.Value.Color, "^#[0-9A-Fa-f]{6}$")
                        || pair.Value.Alpha < 0 || pair.Value.Alpha > 1 || pair.Value.Flat <= 0 || pair.Value.Flat > 1)
                        report.Error("balance/ui", $"particles.{pair.Key}의 color가 #RRGGBB가 아니거나 alpha가 0~1 밖이거나 flat이 0 초과 1 이하가 아님");
            }
            var grade = defs.Balance.Ui?.Grade;
            if (grade != null)
            {
                bool Out(double v, double max) => v < 0 || v > max;
                bool NotColor(string c) => c == null || !System.Text.RegularExpressions.Regex.IsMatch(c, "^#[0-9A-Fa-f]{6}$");
                if (Out(grade.Saturation, 2) || Out(grade.Contrast, 2)) report.Error("balance/ui", "grade.saturation·contrast가 0~2 밖");
                if (Out(grade.Warm, 1) || Out(grade.Vignette, 1) || Out(grade.Grain, 1) || Out(grade.UiWarm, 1))
                    report.Error("balance/ui", "grade.warm·vignette·grain·uiWarm이 0~1 밖");
                if (grade.LiftLow < 0 || grade.LiftLow >= grade.LiftHigh || grade.LiftHigh > 255)
                    report.Error("balance/ui", "grade.liftLow·liftHigh가 0 ≤ low < high ≤ 255가 아님");
                if (NotColor(grade.WarmColor) || NotColor(grade.VignetteColor)) report.Error("balance/ui", "grade.warmColor·vignetteColor가 #RRGGBB가 아님");
            }
            var tutorial = defs.Balance.Tutorial;
            if (tutorial != null)
            {
                CheckCondition(tutorial.When, "balance/tutorial");
                var categories = defs.Activities.Select(a => a.Category).Distinct().ToList();
                var seen = new HashSet<string>();
                foreach (var step in tutorial.Steps)
                {
                    if (step.Turn < 1) report.Error("balance/tutorial", $"턴이 1보다 작음 '{step.Turn}'");
                    if (string.IsNullOrWhiteSpace(step.Guide)) report.Error("balance/tutorial", $"{step.Turn}턴 안내 문구가 비어 있음");
                    foreach (var key in step.Open)
                    {
                        if (key != TutorialRules.Talk && !categories.Contains(key)) report.Error("balance/tutorial", $"알 수 없는 분류 '{key}'(open)");
                        if (!seen.Add(key)) report.Error("balance/tutorial", $"같은 분류가 두 단계에 있음 '{key}'");
                    }
                }
            }
            if (defs.Balance.Stages.Count == 0) report.Error("balance/stages", "연령 단계가 비어 있음");
            foreach (var stage in defs.Balance.Stages)
            {
                if (!defs.Balance.Schedule.ApByStage.ContainsKey(stage.Id))
                    report.Error("balance/stages", $"'{stage.Id}'의 AP 한도가 schedule.apByStage에 없음");
                if (stage.Turns < 1) report.Error("balance/stages", $"'{stage.Id}'의 턴 수가 1보다 작음");
            }
            foreach (var season in defs.Balance.Wardrobe.SeasonVariant.Keys)
                if (!defs.Balance.Prototype.Seasons.Contains(season))
                    report.Error("balance/wardrobe", $"없는 계절 '{season}'");
            foreach (var pair in defs.Balance.Standing.Daughter)
            {
                if (!defs.Balance.Stages.Any(stage => stage.Id == pair.Key))
                    report.Error("balance/standing", $"없는 나이대 '{pair.Key}'");
                if (pair.Value.Scale <= 0)
                    report.Error("balance/standing", $"'{pair.Key}'의 배율이 0 이하");
            }
        }

        void CheckReachability()
        {
            foreach (var pair in flagsRead)
                if (!flagsSet.Contains(pair.Key))
                    report.Warn(pair.Value, $"플래그 '{pair.Key}'를 설정하는 곳이 없음(영원히 열리지 않을 수 있음)");
            foreach (var e in defs.Events)
            {
                string where = $"events/{e.Id}";
                if (e.Timing == "during" && !queuedEvents.Contains(e.Id))
                    report.Warn(where, "활동 중 이벤트인데 어느 장소에도 연결되지 않음");
                if (e.Kind == "guest" && !queuedEvents.Contains(e.Id))
                    report.Warn(where, "손님 에피소드인데 손님표에 연결되지 않음");
            }
        }

        void CheckCondition(string text, string where)
        {
            var parsed = ConditionParser.Parse(text, names);
            foreach (var error in parsed.Errors) report.Error(where, error);
            foreach (var atom in parsed.Atoms)
            {
                string table = ConditionTable(atom.Kind);
                if (table != null && !ids[table].Contains(atom.Target))
                    report.Error(where, $"없는 {table} id '{atom.Target}'");

                switch (atom.Kind)
                {
                    case "tend":
                        if (!TendencyAxes().Contains(atom.Target))
                            report.Error(where, $"없는 성향 축 '{atom.Target}'");
                        break;
                    case "pain":
                        if (atom.Target != "any" && !PainIds().Contains(atom.Target))
                            report.Error(where, $"없는 성장통 '{atom.Target}'");
                        break;
                    case "count":
                        if (!ids["act"].Contains(atom.Target) && !ids["cat"].Contains(atom.Target) && !atom.Target.StartsWith("count_"))
                            report.Warn(where, $"자동 기록되지 않는 누적 키 '{atom.Target}'(직접 count 효과로 올려야 함)");
                        break;
                    case "flag":
                        CheckFlagPrefix(atom.Target, where);
                        if (!flagsRead.ContainsKey(atom.Target)) flagsRead[atom.Target] = where;
                        break;
                    case "meta":
                        if (!ids["ending"].Contains(atom.Target) && !ids["trait"].Contains(atom.Target))
                            report.Warn(where, $"meta 대상 '{atom.Target}'이 엔딩 id도 특성 id도 아님");
                        break;
                }
            }
        }

        void CheckEffects(string text, string where)
        {
            var parsed = EffectParser.Parse(text, names);
            foreach (var error in parsed.Errors) report.Error(where, error);
            foreach (var atom in parsed.Atoms)
            {
                string table = EffectTable(atom.Kind);
                if (table != null && !ids[table].Contains(atom.Target))
                    report.Error(where, $"없는 {table} id '{atom.Target}'");

                if (atom.Kind == "flag")
                {
                    CheckFlagPrefix(atom.Target, where);
                    flagsSet.Add(atom.Target);
                }
                if (atom.Kind == "queue") queuedEvents.Add(atom.Target);
                if (atom.Kind == "tend" && atom.Target != "center" && !TendencyAxes().Contains(atom.Target))
                    report.Error(where, $"없는 성향 축 '{atom.Target}'");
                if (atom.Kind == "pain" && atom.Target != "clear" && !PainIds().Contains(atom.Target))
                    report.Error(where, $"없는 성장통 '{atom.Target}'");
            }
        }

        // 성장통 종류(balance.json growingPains, 규칙 3-1)
        HashSet<string> PainIds() =>
            new HashSet<string>((defs.Balance.GrowingPains ?? new List<GrowingPainDef>()).Select(p => p.Id));

        // 성향 축(balance.json tendency.axes, 규칙 6)
        HashSet<string> TendencyAxes() =>
            new HashSet<string>((defs.Balance.Tendency?.Axes ?? new List<TendencyAxis>()).Select(a => a.Id));

        void CheckFlagPrefix(string flag, string where)
        {
            if (!FlagPrefixes.Any(flag.StartsWith)) report.Error(where, $"플래그 접두어 없음 '{flag}'");
        }

        static string ConditionTable(string kind)
        {
            switch (kind)
            {
                case "stat": case "top": return "stat";
                case "gauge": return "gauge";
                case "guest": return "guest";
                case "trait": return "trait";
                case "mastery": return "act";
                case "mem": return "event";
                default: return null;
            }
        }

        static string EffectTable(string kind)
        {
            switch (kind)
            {
                case "stat": return "stat";
                case "gauge": return "gauge";
                case "item": return "item";
                case "guest": return "guest";
                case "trait": return "trait";
                case "loc": return "loc";
                case "queue": case "memory": return "event";
                case "lock": return "act";
                default: return null;
            }
        }
    }
}
