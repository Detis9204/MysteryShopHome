using System;
using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 턴 흐름(State 패턴): 계획 → 실행 → 정산 → 이벤트 → 턴 넘김 → 연령 확인 → 다음 턴 / 끝.
// 시스템끼리는 서로 부르지 않고, 이 진행자가 순서대로 부른다.
namespace MysteryShop.Rules
{
    // Planning: 일정 짜기 / Ending: 마지막 턴이 끝나 엔딩을 고르는 중 / Finished: 엔딩을 골라 회차가 끝남
    public enum TurnPhase { Planning, Ending, Finished }

    public class TurnController
    {
        public readonly GameContext Context;
        public TurnPhase Phase { get; private set; }
        public SchedulePlan Plan { get; private set; }
        // 이벤트·의뢰 선택지를 고르는 쪽(화면, 텍스트 실행, 테스트)
        public IDecisionMaker Decider;
        // 저장소. 없으면 자동 저장을 하지 않는다(테스트·텍스트 실행).
        public readonly SaveStore Saves;
        // 고른 엔딩의 회고(Finished일 때)
        public EndingResult Ending { get; private set; }
        // 하루 진행(RunTurn) 중이면 true. 이때는 저장할 수 없다(규칙 11).
        public bool IsRunning { get; private set; }
        // 이번 턴 메인 화면의 딸 한마디(없으면 null)
        public BubbleShown MainBubble { get; private set; }

        // 새 회차든 불러온 회차든 GameState의 턴을 보고 계획 단계 또는 엔딩 선택 단계로 시작한다.
        public TurnController(GameContext context, IDecisionMaker decider = null, SaveStore saves = null)
        {
            Context = context;
            Decider = decider ?? new FirstAvailableDecider();
            Saves = saves;
            // 처음부터 열린 장소(조건이 빈 장소)를 연다. 장소 기록이 없는 예전 세이브도 여기서 맞춰진다.
            ProgressionSystem.UnlockLocations(Context, announce: false);
            // 1년을 건너뛰었으면 마지막 턴 진행이 이미 다음 턴을 시작해 두었다.
            if (Turn == 1 && Opening()) return;
            BeginTurn();
        }

        // 새 회차의 첫 턴 전(규칙 8-1·11·12): 기본 옷 받기 → ‘이사 온 날’ → 가게 장식과 키 재기 첫 줄.
        // 2회차부터 ‘이사 후 1년 건너뛰기’를 골랐으면 첫 몇 턴을 기본 일정으로 자동 진행한다.
        // 턴을 건너뛰었으면 true.
        bool Opening()
        {
            if (Context.State.World.TutorialSeenTurn == 0 && !Context.State.World.Tutorial) TutorialRules.Begin(Context);   // 새 회차: 튜토리얼을 할지(규칙 11)
            ProgressionSystem.UpdateWardrobe(Context);
            EventScheduler.RunOpening(Context, Decider);
            ShopDecorSystem.Update(Context);
            var profile = Context.State.Profile;
            if (!profile.SkipFirstYear) return false;
            profile.SkipFirstYear = false;
            if (Context.Meta.EndingGallery.Count == 0) return false;   // 엔딩을 하나라도 본 뒤(2회차부터)
            return SkipYear() > 0;
        }

        // 기본 일정(balance.json skipYear)으로 턴을 돌린다. 선택지는 고를 수 있는 첫 것, 장면은 화면이 건너뛴다.
        int SkipYear()
        {
            var balance = Context.Defs.Balance.SkipYear;
            var decider = Decider;
            Decider = new FirstAvailableDecider();
            int done = 0;
            for (int i = 0; i < balance.Turns && Turn <= Context.Defs.Balance.Prototype.Turns; i++)   // [조정값] skipYear.turns
            {
                Plan = ScheduleSystem.BeginPlan(Context);
                foreach (var band in Plan.Bands.AsEnumerable().Reverse().ToList())
                    while (Plan.PenaltyBands.Count < Plan.PenaltyToAssign && ScheduleSystem.AssignPenalty(Context, Plan, band) == null) { }
                foreach (var slot in balance.Schedule)                                                 // [조정값] skipYear.schedule
                {
                    var pair = slot.Split(':');
                    if (pair.Length == 2) ScheduleSystem.Place(Context, Plan, pair[0], pair[1]);
                }
                Phase = TurnPhase.Planning;
                if (RunTurn() != null) break;
                done++;
            }
            Decider = decider;
            Context.Bus.Publish(new YearSkipped { Turns = done });
            return done;
        }

        // 새 회차. 시드가 같으면 결과가 같다.
        public static GameState NewGameState(GameDefinitions defs, uint seed)
        {
            var prototype = defs.Balance.Prototype;
            var state = new GameState { RngState = seed == 0 ? 1u : seed };
            state.Calendar.Turn = 1;
            state.Calendar.Season = prototype.Seasons[0];
            state.Calendar.Age = prototype.StartAge;
            state.Calendar.AgeStage = ProgressionSystem.StageForTurn(defs, 1);
            state.Wallet.Money = defs.Balance.Economy.StartMoney;
            foreach (var stat in defs.Stats)
            {
                if (stat.Group != GameDefinitions.GaugeGroup) state.Child.Stats[stat.Id] = stat.Min;
                else if (stat.Id != GameDefinitions.FatigueId && stat.Id != GameDefinitions.BondId) state.Child.Gauges[stat.Id] = stat.Min;   // 표에 더한 게이지(04 269)
            }
            return state;
        }

        public int Turn => Context.State.Calendar.Turn;

        void BeginTurn()
        {
            if (Turn > Context.Defs.Balance.Prototype.Turns)
            {
                // 마지막 턴이 끝남 → 엔딩 선택 직전 저장(규칙 11)
                Phase = TurnPhase.Ending;
                Plan = null;
                Save(SaveStore.EndingSlot);
                Context.Bus.Publish(new EndingReached());
                return;
            }
            // 메인 한마디 → 딸이 할 말이 있으면 부모 대화(규칙 3·12) → 턴 시작 자동 저장. 일정 짜기는 화면이 부른다.
            // 한마디와 꺼낼 이야기는 턴마다 한 번만 고르므로, 불러와서 다시 시작해도 같다.
            Phase = TurnPhase.Planning;
            Context.State.World.GuestScenes = 0;
            Plan = ScheduleSystem.BeginPlan(Context);
            MainBubble = BubbleSystem.Main(Context);
            ConversationSystem.Prepare(Context);
            Save(SaveStore.AutoSlot);
        }

        void Save(string slot, string memo = null)
        {
            if (Saves == null) return;
            Saves.Save(slot, Context.State, memo);
            Context.Bus.Publish(new GameSaved { Slot = slot });
        }

        // 수동 저장: 일정 짜기·엔딩 선택 단계에서만(하루 진행·이벤트 중 불가). 칸마다 메모를 남길 수 있다. 할 수 없으면 이유를 돌려준다.
        public string SaveManual(int number, string memo = null)
        {
            if (Saves == null) return "저장소가 없어요";
            if (IsRunning) return "하루가 진행되는 동안에는 저장할 수 없어요";
            if (Phase == TurnPhase.Finished) return "회차가 끝나 저장할 수 없어요";
            if (number < 1 || number > Context.Defs.Balance.Save.ManualSlots) return "없는 저장 칸이에요";   // [조정값] 칸 수
            Save(SaveStore.ManualSlot(number), memo);
            return null;
        }

        // 스케줄·상태 화면을 열 때의 딸 한마디(규칙 12). 턴마다 화면당 한 번만 고른다. 없으면 null.
        public BubbleShown Bubble(string screen) => Phase == TurnPhase.Planning ? BubbleSystem.ForScreen(Context, screen) : null;

        // 상태 화면의 ‘가까워진 엔딩’(규칙 10). 아직 보일 때가 아니면 null.
        public List<EndingOption> NearEndings() => HintSystem.NearEndings(Context, EndingSystem.Evaluate(Context));

        // 부모 대화(규칙 3). 일정 짜기 단계에서 턴마다 1회.
        public string Talk(string kind)
        {
            if (Phase != TurnPhase.Planning) return "지금은 이야기를 나눌 수 없어요";
            return ConversationSystem.Talk(Context, kind, HintSystem.ListenPool(Context, EndingSystem.Evaluate(Context)));
        }

        // 엔딩 선택 화면의 목록
        public List<EndingOption> Endings() => EndingSystem.Evaluate(Context);

        // 열린 엔딩 하나를 고른다. 갤러리 기록을 저장하고 회차를 끝낸다. 고를 수 없으면 이유를 돌려준다.
        public string ChooseEnding(string endingId)
        {
            if (Phase != TurnPhase.Ending) return "아직 엔딩을 고를 때가 아니에요";
            var result = EndingSystem.Choose(Context, endingId);
            if (result == null) return "아직 열리지 않은 엔딩이에요";
            Saves?.SaveMeta(Context.Meta);
            Ending = result;
            Phase = TurnPhase.Finished;
            return null;
        }

        // 계획을 확정하고 턴을 끝까지 진행한다. 계획이 미완성이면 이유를 돌려주고 아무것도 하지 않는다.
        public string RunTurn()
        {
            if (Phase != TurnPhase.Planning) throw new InvalidOperationException("계획 단계가 아님");
            string problem = ScheduleSystem.Confirm(Plan);
            if (problem != null) return problem;
            IsRunning = true;
            try
            {
                Execute();
            }
            finally
            {
                IsRunning = false;
            }
            BeginTurn();
            return null;
        }

        static IEnumerable<string> OpenEndingIds(List<EndingOption> options) => options.Where(o => o.Open).Select(o => o.Id);

        void Execute()
        {
            ScheduleSystem.Remember(Context, Plan);
            var snapshot = HighlightPicker.Snapshot(Context, OpenEndingIds(EndingSystem.Evaluate(Context)));

            // 실행: 아침 → 낮 → 저녁. 가게 일은 손님을 부르고, 장소가 있는 활동은 활동 중 이벤트를 굴린다(턴당 최대 개수까지).
            Context.State.World.LockedSlot = null;
            Context.State.World.RunsThisTurn = new Dictionary<string, int>();   // 같은 활동 체감은 턴마다 새로 센다(규칙 1)
            Context.State.World.GiftsThisTurn = new Dictionary<string, int>();  // 선물도 턴마다 새로 센다(규칙 4)
            bool workedShop = false;
            int duringPlayed = 0;
            foreach (var placement in ScheduleSystem.InOrder(Plan))
            {
                ActivityResolver.Execute(Context, placement);
                var activity = Context.Defs.FindActivity(placement.ActivityId);
                if (activity.DrawsGuest)
                {
                    workedShop = true;
                    GuestSystem.Visit(Context, Decider, placement.Band);
                }
                if (activity.Targets == "request")
                    GuestSystem.ResolveByDaughter(Context, Decider, placement.Target);
                if (!string.IsNullOrEmpty(activity.Location))
                    GuestSystem.MeetOnOuting(Context, activity.Location, placement.Band);   // 외출 장소에서 처음 만나기(규칙 4)
                if (!string.IsNullOrEmpty(activity.Location) && duringPlayed < Context.Defs.Balance.Events.MaxDuring
                    && EventScheduler.TryDuring(Context, Decider, activity.Location, placement.Band))
                    duringPlayed++;
            }

            // 성향(규칙 6): 이번 턴에 한 활동의 tend 합으로 축마다 최대 1칸
            TendencySystem.ApplyTurn(Context, Plan.Placements.Select(p => p.ActivityId));

            // 정산: 남긴 AP의 피로 회복 → 가게 수입 → 생활비 → 피로 100 판정
            ConditionSystem.RecoverUnusedAp(Context, Plan.TotalLimit - Plan.TotalUsed(Context.Defs));
            EconomySystem.Settle(Context);
            bool collapsed = ConditionSystem.CheckCollapse(Context);
            if (!workedShop) GuestSystem.IdleVisit(Context, Decider);
            GuestSystem.GreetVisit(Context);   // 처음 몇 년의 인사 방문(규칙 4, 2026-12-09)
            GuestSystem.ResolveDue(Context);   // 기한이 된 의뢰는 부모가 해결(친밀도 단계 에피소드가 아래 이벤트에서 나올 수 있게)

            // 축제(규칙 7): 축제 계절이면 이벤트보다 먼저 한 번 판정
            FestivalSystem.Run(Context);

            // 이벤트: 우선순위대로 최대 개수(피로 조건은 턴 회복 전 값으로 판정)
            EventScheduler.RunAfterSettle(Context, Decider);

            // 정산 마무리(규칙 12): 가게 장식(선물 진열·키 재기) → 정산 3줄과 육아 일기 → 생일이면 가족 앨범
            ShopDecorSystem.Update(Context);
            HighlightPicker.Summarize(Context, snapshot, OpenEndingIds(EndingSystem.Evaluate(Context)),
                                      Plan.Placements.Select(p => p.ActivityId));
            HighlightPicker.TakeBirthdayPhoto(Context);

            // 턴 넘김: 피로 −10, 기분 복귀 → 달력(나이·계절)
            ConditionSystem.EndTurn(Context, collapsed);
            int ended = Turn;
            AdvanceCalendar();
            Context.Bus.Publish(new TurnEnded { Turn = ended });

            // 연령 확인(규칙 8-1): 단계 전환과 연령 전환 이벤트 → 장소 해금 → 특성 부여
            if (ProgressionSystem.UpdateStage(Context))
                EventScheduler.RunStageChange(Context, Decider);
            ProgressionSystem.UnlockLocations(Context);
            ProgressionSystem.GrantTraits(Context);
        }

        void AdvanceCalendar()
        {
            var calendar = Context.State.Calendar;
            var prototype = Context.Defs.Balance.Prototype;
            calendar.Turn++;
            int index = calendar.Turn - 1;
            calendar.Season = prototype.Seasons[index % prototype.Seasons.Count];
            calendar.Age = prototype.StartAge + index / prototype.Seasons.Count;
        }
    }
}
