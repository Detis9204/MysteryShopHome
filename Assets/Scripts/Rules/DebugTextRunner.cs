using System;
using System.Linq;
using System.Text;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 화면 없이 규칙만으로 턴을 돌리는 디버그용 텍스트 실행 경로(CLAUDE.md 구조 규칙 4).
//
// 일정 문법: 턴마다 "시간대:활동"을 공백으로 나열하고, 턴 사이는 '/'로 나눈다.
//   예) "morning:study afternoon:display afternoon:serve dusk:rest / morning:exercise ..."
//   턴 수보다 짧으면 마지막 일정을 반복한다. "-dusk"는 피로 때문에 줄어든 AP를 저녁에서 뺀다는 뜻.
//   "dusk:delegate@req_x"는 의뢰함의 req_x를 딸에게 맡긴다. "@*"이면 아직 맡기지 않은 첫 의뢰.
//   줄일 AP를 적지 않으면 저녁 → 낮 → 아침 순서로 자동으로 뺀다.
//   "talk:praise"(칭찬하기) / "talk:scold"(타이르기) / "talk:listen"(이야기 듣기)은 그 턴의 부모 대화.
//   부모 대화는 딸이 할 말이 있는 턴에만 열린다(규칙 3). 없는 턴에 적으면 [배치 거절]로 이유가 찍힌다.
//   마지막 턴이 끝나면 열린 엔딩 중 "아이의 바람"이 붙은 것(없으면 첫 번째)을 고르고 회고를 출력한다.
namespace MysteryShop.Rules
{
    public static class DebugTextRunner
    {
        const string TalkPrefix = "talk:";

        public const string DefaultScript =
            "talk:praise morning:study afternoon:display afternoon:serve dusk:serve dusk:park" +
            " / morning:exercise afternoon:study dusk:delegate@*" +
            " / morning:study afternoon:study dusk:display dusk:rest" +
            " / talk:listen morning:study afternoon:help_halmeoni afternoon:park dusk:rest";

        public static string Run(GameDefinitions defs, uint seed, string script = DefaultScript)
        {
            var ctx = new GameContext(defs, TurnController.NewGameState(defs, seed), new MetaProgress());
            var log = new StringBuilder();
            Subscribe(ctx, log);

            var turns = script.Split('/').Select(t => t.Trim()).ToArray();
            var controller = new TurnController(ctx);
            log.AppendLine($"시드 {seed}, 시작 자금 {ctx.State.Wallet.Money}");

            while (controller.Phase == TurnPhase.Planning)
            {
                var state = ctx.State;
                log.AppendLine();
                log.AppendLine($"== {state.Calendar.Turn}턴 ({state.Calendar.Season}, {state.Calendar.Age}세, {Words.Stage(ctx.Defs, state.Calendar.AgeStage)}) ==");
                var step = TutorialRules.Step(ctx);
                if (step != null) log.AppendLine($"  [튜토리얼] {step.Guide}");
                string tokens = turns[Math.Min(state.Calendar.Turn - 1, turns.Length - 1)];
                FillPlan(controller, tokens, log);

                int moneyBefore = state.Wallet.Money;
                string problem = controller.RunTurn();
                if (problem != null)
                {
                    log.AppendLine($"  [진행 불가] {problem}");
                    break;
                }
                log.AppendLine($"  턴 수지 {Signed(state.Wallet.Money - moneyBefore)} → 보유금 {state.Wallet.Money}");
                log.AppendLine("  " + Summary(ctx));
            }

            if (controller.Phase == TurnPhase.Ending) RunEnding(controller, log);

            log.AppendLine();
            log.AppendLine("== 끝 ==");
            log.AppendLine(Summary(ctx));
            return log.ToString();
        }

        // 엔딩 선택: 열린 엔딩 중 "아이의 바람"이 붙은 것, 없으면 첫 번째를 고른다.
        static void RunEnding(TurnController controller, StringBuilder log)
        {
            log.AppendLine();
            log.AppendLine("== 진로 상담 (엔딩 선택) ==");
            var options = controller.Endings();
            foreach (var o in options)
                log.AppendLine($"  {(o.Open ? "[열림]" : "[닫힘]")} {o.Name}{(o.ChildWish ? " ★아이의 바람" : "")}" +
                               (o.Open ? "" : $" — {o.Hint}"));
            var pick = options.FirstOrDefault(o => o.Open && o.ChildWish) ?? options.First(o => o.Open);
            string problem = controller.ChooseEnding(pick.Id);
            if (problem != null)
            {
                log.AppendLine($"  [선택 불가] {problem}");
                return;
            }
            var ending = controller.Ending;
            log.AppendLine($"  ① ‘{ending.Name}’을(를) 골랐다 (CG {ending.Cg})");
            log.AppendLine($"  ② 가족 앨범 {ending.Album.Count}장: {string.Join(", ", ending.Album.Select(p => $"{p.Age}세 {p.Season}"))}");
            foreach (var a in ending.Afterwords) log.AppendLine($"  ③ (후일담) {a.Text}");
            foreach (var line in ending.Epilogue) log.AppendLine($"  ③ {line}");
            foreach (var line in ending.Farewell) log.AppendLine($"  ④ {line}");
            log.AppendLine($"  ④ 키 재기: {string.Join(" → ", ending.HeightMarks)}세");
            foreach (var line in ending.Letter.Where(l => l != "")) log.AppendLine($"  ⑤ (편지) {line}");
            log.AppendLine($"  ⑥ {ending.ParentLine}");
        }

        static void FillPlan(TurnController controller, string tokens, StringBuilder log)
        {
            var ctx = controller.Context;
            var plan = controller.Plan;
            if (plan.LockedBand != null)
                log.AppendLine($"  앓아누움: {ScheduleSystem.BandName(ctx, plan.LockedBand)}은 쉬기로 고정");

            var parts = tokens.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts.Where(p => p.StartsWith(TalkPrefix)))
                Report(log, part, controller.Talk(part.Substring(TalkPrefix.Length)));
            parts = parts.Where(p => !p.StartsWith(TalkPrefix)).ToArray();
            foreach (var part in parts.Where(p => p.StartsWith("-")))
                Report(log, part, ScheduleSystem.AssignPenalty(ctx, plan, part.Substring(1)));
            foreach (var band in plan.Bands.AsEnumerable().Reverse().ToList())
                while (plan.PenaltyBands.Count < plan.PenaltyToAssign && ScheduleSystem.AssignPenalty(ctx, plan, band) == null) { }
            if (plan.PenaltyToAssign > 0)
                log.AppendLine($"  피로 때문에 AP −{plan.PenaltyToAssign}: {string.Join(", ", plan.PenaltyBands.Select(b => ScheduleSystem.BandName(ctx, b)))}에서 뺌");

            foreach (var part in parts.Where(p => !p.StartsWith("-")))
            {
                var pair = part.Split(':');
                string problem = "형식은 시간대:활동[@대상]";
                if (pair.Length == 2)
                {
                    var target = pair[1].Split('@');
                    problem = ScheduleSystem.Place(ctx, plan, pair[0], target[0], target.Length > 1 ? target[1] : null);
                }
                Report(log, part, problem);
            }
            log.AppendLine("  AP " + string.Join(" / ", plan.Bands.Select(b =>
                $"{ScheduleSystem.BandName(ctx, b)} {plan.Used(ctx.Defs, b)}/{plan.Limit(b)}")) +
                $" | 의뢰함 {string.Join(", ", ctx.State.World.OpenRequests.Select(o => o.RequestId))}");
        }

        static void Report(StringBuilder log, string part, string problem)
        {
            if (problem != null) log.AppendLine($"  [배치 거절] {part}: {problem}");
        }

        static void Subscribe(GameContext ctx, StringBuilder log)
        {
            ctx.Bus.Subscribe<ActivityResolved>(r =>
            {
                var activity = ctx.Defs.FindActivity(r.ActivityId);
                var parts = r.Changes.Where(c => c.Delta != 0).Select(c => $"{StatName(ctx, c.Stat)} {Signed(c.Delta)}").ToList();
                parts.Add($"피로 {Signed(r.FatigueDelta)}");
                if (r.MoneyDelta != 0) parts.Add($"돈 {Signed(r.MoneyDelta)}");
                log.AppendLine($"  [{ScheduleSystem.BandName(ctx, r.Band)}] {activity.Name}{(r.Locked ? "(앓아누움)" : "")}: " +
                               $"{string.Join(", ", parts)} (숙련 {r.MasteryLevel}{(r.RepeatIndex > 0 ? $", 같은 활동 {r.RepeatIndex + 1}번째" : "")})");
            });
            ctx.Bus.Subscribe<UnusedApRecovered>(r =>
            {
                if (r.Ap > 0) log.AppendLine($"  남긴 AP {r.Ap} → 피로 {Signed(r.FatigueDelta)}");
            });
            ctx.Bus.Subscribe<IncomeSettled>(r =>
                log.AppendLine($"  정산: 가게 수입 +{r.ShopIncome}, 생활비 −{r.LivingCost}"));
            ctx.Bus.Subscribe<ChildCollapsed>(_ =>
                log.AppendLine("  피로 100! 앓아누웠다. 다음 턴 아침은 쉬기로 고정, 간병 효과 적용"));
            ctx.Bus.Subscribe<ApPenaltyScheduled>(r =>
                log.AppendLine($"  피로가 높은 채로 턴이 끝남 → 다음 턴 AP −{r.Amount}"));
            ctx.Bus.Subscribe<ContentWarning>(w => log.AppendLine($"  [경고] {w.Message}"));
            ctx.Bus.Subscribe<GuestVisited>(v =>
                log.AppendLine(v.Meeting == GuestVisited.Greeting ? $"    손님: {ctx.Defs.FindGuest(v.GuestId).Name} (인사하러 들름, 처음 만남)"
                    : v.Meeting == GuestVisited.Outing ? $"    손님: {ctx.Defs.FindGuest(v.GuestId).Name} (외출에서 처음 만남)"
                    : $"    손님: {ctx.Defs.FindGuest(v.GuestId).Name}{(v.Band == null ? " (정산 후 들름)" : "")}{(v.Meeting == GuestVisited.Shop ? " (가게에 처음 들름)" : "")}" +
                      (v.Scene ? " [응대 장면]" : " [알림: 다녀갔어요]")));
            ctx.Bus.Subscribe<RequestReceived>(r =>
                log.AppendLine($"    의뢰 접수 {r.RequestId} (의뢰함 {ctx.State.World.OpenRequests.Count}건){(r.Scene ? "" : " — 장면 없이 알림")}"));
            ctx.Bus.Subscribe<RequestResolved>(r =>
            {
                var request = ctx.Defs.Requests.First(q => q.Id == r.RequestId);
                string how = !r.ByDaughter ? "부모가 해결"
                    : r.Choice >= 0 ? $"딸이 해결: \"{request.Choices[r.Choice].Text}\"" : "딸이 해결";
                log.AppendLine($"    의뢰 {r.RequestId} {how}, 보상 +{r.Reward}");
            });
            ctx.Bus.Subscribe<EventPlayed>(e =>
            {
                var ev = ctx.Defs.Events.First(x => x.Id == e.EventId);
                string pick = e.Choice >= 0 ? $" → \"{ev.Choices[e.Choice].Text}\"" : "";
                log.AppendLine($"  [이벤트{(e.Timing == "during" ? "·활동 중" : "")}] {ev.Id}: {TextVars.Apply(ctx, ev.Lines.FirstOrDefault())}{pick}");
            });
            ctx.Bus.Subscribe<AgeStageChanged>(e =>
                log.AppendLine($"  [연령] {Words.Stage(ctx.Defs, e.From)} → {Words.Stage(ctx.Defs, e.To)} ({e.Age}세)"));
            ctx.Bus.Subscribe<LocationUnlocked>(e =>
                log.AppendLine($"  [장소 열림] {ctx.Defs.Locations.First(l => l.Id == e.LocationId).Name}"));
            ctx.Bus.Subscribe<TraitGained>(e =>
                log.AppendLine($"  [특성] {ctx.Defs.FindTrait(e.TraitId).Name}"));
            ctx.Bus.Subscribe<EventDropped>(e => log.AppendLine($"  [이벤트 넘어감] {e.EventId}: {e.Reason}"));
            ctx.Bus.Subscribe<IntimacyLevelRaised>(e =>
                log.AppendLine($"    {ctx.Defs.FindGuest(e.GuestId).Name}와(과) 친밀도 {e.Level}단계"));
            ctx.Bus.Subscribe<ReputationLevelRaised>(e => log.AppendLine($"    평판 {e.Level}단계"));
            ctx.Bus.Subscribe<ParentTalked>(t =>
                log.AppendLine($"  [대화] {TalkName(ctx.Defs, t.Kind)}{(t.Hint != "" ? $" → 힌트: {t.Hint}" : "")}"));
            ctx.Bus.Subscribe<EndingChosen>(e =>
                log.AppendLine($"  갤러리 {(e.NewInGallery ? "새로 등록" : "이미 있음")}: {e.EndingId} (등급 {e.Grade})"));
            ctx.Bus.Subscribe<TalkOffered>(t => log.AppendLine($"  [딸이 할 말] {t.Line}"));
            ctx.Bus.Subscribe<BubbleShown>(b => log.AppendLine($"  [한마디·{b.Screen}] {b.Text} ({b.Face})"));
            ctx.Bus.Subscribe<FestivalJudged>(j => log.AppendLine($"  [축제] {FestivalSystem.Describe(ctx.Defs, j)} (점수 {j.Score})"));
            ctx.Bus.Subscribe<PerksApplied>(p => log.AppendLine($"  [시작 혜택] {PerkSystem.Names(ctx.Defs, p.PerkIds)}"));
            ctx.Bus.Subscribe<GiftReceived>(g => log.AppendLine($"  [선물] {ctx.Defs.FindGuest(g.GuestId).Name}의 선물 {g.DecorId}"));
            ctx.Bus.Subscribe<DecorChanged>(d => log.AppendLine(
                $"  [가게 장식] {(d.Added.Count > 0 ? "+" + string.Join(", +", d.Added) : "")}" +
                $"{(d.Removed.Count > 0 ? " −" + string.Join(", −", d.Removed) : "")}"));
            ctx.Bus.Subscribe<HeightMarked>(h => log.AppendLine($"  [키 재기] 기둥에 {h.Age}세 줄"));
            ctx.Bus.Subscribe<SeasonSummarized>(s =>
            {
                log.AppendLine($"  [정산 3줄] (그림 {s.WrapUpImage})");
                foreach (var line in s.Lines) log.AppendLine($"    · {line}");
            });
            ctx.Bus.Subscribe<PhotoTaken>(p => log.AppendLine($"  [가족 앨범] {p.Age}세 생일 사진"));
            ctx.Bus.Subscribe<OutfitsOutgrown>(o => log.AppendLine($"  [옷장] 작아진 옷: {string.Join(", ", o.Outfits)}"));
            ctx.Bus.Subscribe<GrowingPainChanged>(p => log.AppendLine(p.Started ? $"  [성장통] {PainName(ctx, p.PainId)} 시작"
                : p.Natural ? $"  [성장통] {PainName(ctx, p.PainId)} 저절로 풀림" : $"  [성장통] 타일러서 풀림 ({PainName(ctx, p.PainId)})"));
            ctx.Bus.Subscribe<TendencyShifted>(t => log.AppendLine($"  [성향] {TendencySystem.Describe(ctx.Defs, t.Axis, t.Value)} ({(t.Delta > 0 ? "+" : "")}{t.Delta})"));
            ctx.Bus.Subscribe<YearSkipped>(y => log.AppendLine($"  [이사 후 1년 건너뛰기] {y.Turns}턴을 자동으로 진행"));
            ctx.Bus.Subscribe<ItemBought>(b => log.AppendLine($"  [시장] {b.ItemId} 삼 (돈 -{b.Price})"));
            ctx.Bus.Subscribe<GiftGiven>(g => log.AppendLine($"  [선물 주기] {ctx.Defs.FindGuest(g.GuestId)?.Name ?? g.GuestId}에게 {g.ItemId} (친밀도 +{g.Intimacy})"));
            ctx.Bus.Subscribe<TurnEnded>(t => log.AppendLine($"  [턴 끝] {t.Turn}"));
            ctx.Bus.Subscribe<EndingReached>(_ => log.AppendLine("  [육성 끝] 진로 상담으로"));
        }

        static string Summary(GameContext ctx)
        {
            var child = ctx.State.Child;
            var stats = ctx.Defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup)
                .Select(s => $"{s.Name} {(child.Stats.TryGetValue(s.Id, out int v) ? v : 0)}");
            var guests = ctx.Defs.Guests.Select(g =>
                $"{g.Name} {(ctx.State.GuestRelations.TryGetValue(g.Id, out int pt) ? pt : 0)}");
            return $"{string.Join(", ", stats)} | 피로 {child.Fatigue}, 유대 {child.Bond}, 기분 {child.Mood} | 돈 {ctx.State.Wallet.Money}" +
                   $" | 친밀도 {string.Join(", ", guests)} | 평판 {ctx.State.Shop.ReputationPoints}";
        }

        public static string TalkName(GameDefinitions defs, string kind) => Words.Of(defs, Words.TalkKind, kind);

        static string StatName(GameContext ctx, string id) => ctx.Defs.FindStat(id)?.Name ?? id;

        static string Signed(int value) => value >= 0 ? $"+{value}" : $"−{-value}";
    
        static string PainName(GameContext ctx, string id) => ctx.Defs.Balance.GrowingPains.Find(p => p.Id == id)?.Name ?? id;
    }
}
