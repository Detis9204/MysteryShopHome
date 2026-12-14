using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using MysteryShop.State;

// 표현 계층의 화면 진행 담당. Unity를 모르므로 EditMode 테스트로 1회차 완주를 확인할 수 있다.
// 화면(UI/MainView)은 이 클래스의 상태를 그리고, 버튼을 누르면 여기 메서드를 부른다.
namespace MysteryShop.Presentation
{
    public enum Page { Title, Planning, Running, Report, Ending, Retrospective, Gallery, Slots }

    public partial class GameSession
    {
        public readonly GameDefinitions Defs;
        public readonly SaveStore Saves;
        public MetaProgress Meta { get; private set; }
        public TurnController Game { get; private set; }
        // 진행자를 만드는 동안(오프닝 이벤트)에도 기록이 회차 정보를 쓸 수 있게 먼저 들고 있는다.
        GameContext starting;
        public GameContext Ctx => Game?.Context ?? starting;

        public Page Page = Page.Title;
        // 저장 칸 화면을 열기 전 화면과, 저장인지 불러오기인지
        public Page SlotsReturn = Page.Title;
        public bool SlotsForSave;
        // 짧은 알림(배치 거절 이유, 저장 완료 등)
        public string Notice = "";
        // 이번 턴의 부모 대화 결과 한 줄
        public string TalkResult = "";
        // 이번 턴에 딸이 꺼낸 이야기(대화가 열리지 않은 턴이면 빈 문자열)
        public string TalkLine = "";
        // 지난 정산 3줄(계절 정산 화면)
        public List<string> SeasonLines = new List<string>();

        readonly object gate = new object();
        readonly List<string> log = new List<string>();
        ChoicePrompt pendingPrompt;
        int answer = -1;
        readonly SemaphoreSlim answered = new SemaphoreSlim(0);
        volatile bool running;
        Thread worker;

        public GameSession(GameDefinitions defs, SaveStore saves)
        {
            Defs = defs;
            Saves = saves;
            Meta = saves.LoadMeta();
        }

        // ── 새 게임·불러오기 ──

        public void NewGame(string parent, string childName, uint seed) =>
            NewGame(new NewGameSetup { Parent = parent, ChildName = childName }, seed);

        // 새 게임 설정(docs/08-ui.md 2장 2번, 규칙 11). 비운 칸은 기본값.
        public void NewGame(NewGameSetup setup, uint seed)
        {
            var state = TurnController.NewGameState(Defs, seed);
            var profile = state.Profile;
            profile.Parent = setup.Parent == "dad" ? "dad" : "mom";
            profile.ChildName = string.IsNullOrWhiteSpace(setup.ChildName) ? "하루" : setup.ChildName.Trim();
            profile.ParentName = (setup.ParentName ?? "").Trim();
            if (Defs.Balance.Prototype.Seasons.Contains(setup.ParentBirthSeason)) profile.ParentBirthSeason = setup.ParentBirthSeason;
            if (Defs.Balance.Prototype.Seasons.Contains(setup.ChildBirthSeason)) profile.ChildBirthSeason = setup.ChildBirthSeason;
            profile.SkipFirstYear = setup.SkipFirstYear && CanSkipYear;
            TendencySystem.Start(Defs, state, setup.StartTendency);   // 시작 성향(규칙 11)
            pendingPerks = setup.Perks ?? new List<string>();   // 시작 혜택은 회차 문맥이 생긴 뒤 Start에서 적용(규칙 11)
            Start(state);
        }

        // 타이틀 그림(04 236): 이번에 켰을 때 처음 물을 때 한 번 고르고 meta.json에 남긴다(다음에 켜면 이 그림은 빼고 고름).
        // 타이틀로 돌아와도 같은 그림. 목록이 없으면 null(화면은 cg_title)
        string titleArt;
        bool titlePicked;
        public System.Random TitleRandom = new System.Random();

        public string TitleArt
        {
            get
            {
                if (titlePicked) return titleArt;
                titlePicked = true;
                titleArt = TitleArtPicker.Pick(Defs.Balance.Title?.Arts, Meta.LastTitleArt, TitleRandom);   // [조정값] title.arts
                if (titleArt != null && titleArt != Meta.LastTitleArt)
                {
                    Meta.LastTitleArt = titleArt;
                    Saves.SaveMeta(Meta);
                }
                return titleArt;
            }
        }

        // 이사 후 1년 건너뛰기는 엔딩을 하나라도 본 뒤(2회차부터)
        public bool CanSkipYear => Meta.EndingGallery.Count > 0;

        // 이어하기: 가장 최근에 저장한 칸(자동 저장 포함)
        public SlotInfo LatestSlot() =>
            Slots().Where(s => s.Exists).OrderByDescending(s => s.Stamp).ThenByDescending(s => Saves.WrittenAt(s.Slot)).FirstOrDefault();

        public string Continue()
        {
            var latest = LatestSlot();
            return latest == null ? Report("이어 할 저장이 없어요") : Load(latest.Slot);
        }

        // 직접 저장 칸 지우기(자동 저장 칸은 지우지 않음)
        public string DeleteSlot(string slot)
        {
            if (!slot.StartsWith("manual")) return Report("자동 저장은 지울 수 없어요");
            Saves.Delete(slot);
            DeleteThumbnail(slot);
            return Report(null);
        }

        public string Load(string slot)
        {
            // 실패 이유는 Notice로도 남겨 화면에 보이게 한다
            if (Saves.IsTooNew(slot)) return Report("더 새로운 버전의 게임에서 저장한 칸이라 불러올 수 없어요");
            var state = Saves.Load(slot);
            if (state == null) return Report("빈 칸이에요");
            Start(state);
            return null;
        }

        List<string> pendingPerks;   // 새 게임에서 고른 시작 혜택(불러오기에는 없음)

        void Start(GameState state)
        {
            Meta = Saves.LoadMeta();
            thumbnail = null;   // 지난 회차·다른 저장의 메인 화면 그림이 새 저장 칸에 남지 않게
            var ctx = new GameContext(Defs, state, Meta);
            Game = null;
            starting = ctx;
            SubscribeLog(ctx);
            SubscribeStaging(ctx);
            ClearLog();
            if (pendingPerks != null) PerkSystem.Apply(ctx, pendingPerks);   // 시작 효과는 첫 턴 전에 한 번(규칙 11)
            pendingPerks = null;
            TalkResult = "";
            TalkLine = "";
            Notice = "";
            Game = new TurnController(ctx, new Decider(this), Saves);
            starting = null;
            Page = Game.Phase == TurnPhase.Ending ? Page.Ending : Page.Planning;
        }

        public void ToTitle()
        {
            Game = null;
            Meta = Saves.LoadMeta();
            Page = Page.Title;
            Notice = "";
        }

        // ── 일정 짜기 ──

        public SchedulePlan Plan => Game?.Plan;

        public string Place(string band, string activityId, string target = null) =>
            Report(ScheduleSystem.Place(Ctx, Plan, band, activityId, target));

        public string Remove(int index) => Report(ScheduleSystem.Remove(Plan, index));

        public string AssignPenalty(string band) => Report(ScheduleSystem.AssignPenalty(Ctx, Plan, band));

        public void ClearPenalty() => Plan.PenaltyBands.Clear();

        // 스케줄 화면(docs/08-ui.md 4-3): 예상 돈·피로와 딸의 표정, 지난 계절과 같게
        public SchedulePreview Preview() => ScheduleSystem.Preview(Ctx, Plan);
        public ActivityEstimate Estimate(ActivityDef activity, int repeat = 0) => ScheduleSystem.Estimate(Ctx, activity, repeat);   // 카드 효과 표시(08 4-3), 같은 활동 체감(규칙 1)

        // 일정의 index번째 칸보다 먼저 실행되는 같은 활동 수(같은 활동 체감 표시, 2026-12-09)
        public int RepeatBefore(int index)
        {
            var target = Plan.Placements[index];
            int count = 0;
            foreach (var p in ScheduleSystem.InOrder(Plan))
            {
                if (ReferenceEquals(p, target)) return count;
                if (p.ActivityId == target.ActivityId) count++;
            }
            return count;
        }

        // 이번 턴 일정에 이미 넣은 그 활동 수
        public int PlannedCount(string activityId) => Plan.Placements.Count(p => p.ActivityId == activityId);

        public string CopyLast()
        {
            if (Ctx.State.World.LastSchedule.Count == 0) return Report("아직 지난 계절 일정이 없어요");
            int placed = ScheduleSystem.CopyLast(Ctx, Plan);
            int all = Ctx.State.World.LastSchedule.Count;
            return Report(placed == all ? null : $"넣을 수 없는 {all - placed}칸은 비워 두었어요");
        }

        // 설정(회차와 상관없이 남음, meta.json)
        public bool ShowNumbers => Meta.Settings.ShowNumbers;
        public bool AutoSkipSeen => Meta.Settings.AutoSkipSeen;

        public void SetShowNumbers(bool on)
        {
            Meta.Settings.ShowNumbers = on;
            Saves.SaveMeta(Meta);
        }

        public void SetAutoSkipSeen(bool on)
        {
            Meta.Settings.AutoSkipSeen = on;
            Saves.SaveMeta(Meta);
        }

        // 글자 크게: 화면은 맨 위 칸에 text-large를 붙인다(docs/08-ui.md 9-4)
        public bool LargeText => Meta.Settings.LargeText;

        // 소리 음량(08 5-3): 설정이 비어 있으면 balance sound의 기본값. 0~100, 회차가 바뀌어도 남는다
        public int MusicVolume => Meta.Settings.MusicVolume ?? Defs.Balance.Sound?.MusicVolume ?? 0;     // [조정값] sound.musicVolume
        public int EffectsVolume => Meta.Settings.EffectsVolume ?? Defs.Balance.Sound?.EffectsVolume ?? 0; // [조정값] sound.effectsVolume

        public void SetVolumes(int musicVolume, int effectsVolume)
        {
            Meta.Settings.MusicVolume = System.Math.Max(0, System.Math.Min(100, musicVolume));
            Meta.Settings.EffectsVolume = System.Math.Max(0, System.Math.Min(100, effectsVolume));
            Saves.SaveMeta(Meta);
        }

        // 낼 효과음(소리 이름). 작업 스레드가 넣고 화면이 꺼내 튼다
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> SoundQueue = new System.Collections.Concurrent.ConcurrentQueue<string>();

        // 화면 동작(button·gift) → 효과음 이름(sound.hooks). 없으면 null
        public string HookCue(string hook) =>
            Defs.Balance.Sound != null && Defs.Balance.Sound.Hooks.TryGetValue(hook, out var cue) ? cue : null;

        // 튜토리얼 안내(규칙 11, 08 4-1): 그 턴 단계의 문구. 이미 닫았거나 튜토리얼이 아니면 null
        public string TutorialGuide =>
            Page == Page.Planning && Ctx != null && Ctx.State.World.TutorialSeenTurn != Ctx.State.Calendar.Turn
                ? TutorialRules.Step(Ctx)?.Guide : null;

        public void DismissTutorial()
        {
            if (Ctx != null) Ctx.State.World.TutorialSeenTurn = Ctx.State.Calendar.Turn;
        }

        // 움직임 줄이기(08 5-4): 계절 날리는 것·반짝임을 멈춘다. 회차가 바뀌어도 남는다
        public bool ReduceMotion => Meta.Settings.ReduceMotion;

        public void SetReduceMotion(bool on)
        {
            Meta.Settings.ReduceMotion = on;
            Saves.SaveMeta(Meta);
        }

        // 옛 게임 색감(08 5-0-1): 기본 켜짐, 회차가 바뀌어도 남는다
        public bool RetroColors => Meta.Settings.RetroColors;

        public void SetRetroColors(bool on)
        {
            Meta.Settings.RetroColors = on;
            Saves.SaveMeta(Meta);
        }

        public void SetLargeText(bool on)
        {
            Meta.Settings.LargeText = on;
            Saves.SaveMeta(Meta);
        }

        // 계절 정산 화면: 방금 끝난 턴의 보고와 마무리 그림 이름
        public string SeasonWrapImage = "";
        public TurnReport LastReport => Ctx?.State.Reports.LastOrDefault();

        public string Talk(string kind)
        {
            string problem = Game.Talk(kind);
            return Report(problem);
        }

        public string SaveManual(int number, string memo = null)
        {
            if (Game == null) return Report("저장할 회차가 없어요");
            string problem = Game.SaveManual(number, memo);
            Notice = problem ?? $"{number}번 칸에 저장했어요";
            return problem;
        }

        string Report(string problem)
        {
            Notice = problem ?? "";
            return problem;
        }

        // 이 시간대에 넣을 수 있는 활동(시간대가 맞고 해금된 것, 장소가 열린 것). AP·돈이 모자라도 목록에는 보인다.
        public List<ActivityDef> ActivitiesFor(string band) =>
            Defs.Activities
                .Where(a => a.Bands.Contains(band))
                .Where(a => ScheduleSystem.IsOpen(Ctx, a))
                .ToList();

        // 아직 이번 턴에 맡기지 않은 의뢰
        public List<OpenRequest> FreeRequests(string activityId) =>
            Ctx.State.World.OpenRequests
                .Where(o => Plan.Placements.All(p => p.ActivityId != activityId || p.Target != o.RequestId))
                .ToList();

        // ── 턴 진행 (작업 스레드) ──

        public bool Running => running;

        public void StartTurn()
        {
            if (running || Game.Phase != TurnPhase.Planning) return;
            string problem = ScheduleSystem.Confirm(Plan);
            if (problem != null)
            {
                Notice = problem;
                return;
            }
            ClearLog();
            Notice = "";
            TalkResult = "";
            TalkLine = "";
            BeginStaging();
            running = true;
            Page = Page.Running;
            ResultsOnly = false;
            worker = new Thread(() =>
            {
                try
                {
                    string error = Game.RunTurn();
                    if (error != null) AddLog($"[진행 불가] {error}");
                }
                catch (Exception e)
                {
                    AddLog($"[오류] {e.Message}");
                }
                finally
                {
                    running = false;
                }
            }) { IsBackground = true, Name = "TurnWorker" };
            worker.Start();
        }

        // 화면이 매 프레임 부른다. 턴이 끝났으면 결과 화면으로 넘긴다.
        public void Update()
        {
            if (Page == Page.Running && !running) Page = Page.Report;
        }

        // 결과 화면에서 "다음"
        public void AfterReport()
        {
            Page = Game.Phase == TurnPhase.Ending ? Page.Ending : Page.Planning;
        }

        // 턴 진행 중 선택지가 나와 있으면 그 내용(없으면 null)
        public ChoicePrompt PendingPrompt
        {
            get { lock (gate) return pendingPrompt; }
        }

        public void Answer(int index)
        {
            lock (gate)
            {
                if (pendingPrompt == null) return;
                answer = index;
                pendingPrompt = null;
            }
            answered.Release();
        }

        // 테스트·마무리용: 작업 스레드가 끝날 때까지 기다린다. 선택지는 answerWith로 고른다.
        public void WaitTurn(Func<ChoicePrompt, int> answerWith, int timeoutMs = 10000)
        {
            var deadline = DateTime.Now.AddMilliseconds(timeoutMs);
            while (running)
            {
                var prompt = PendingPrompt;
                if (prompt != null) Answer(answerWith(prompt));
                if (DateTime.Now > deadline) throw new TimeoutException("턴 진행이 끝나지 않음");
                Thread.Sleep(1);
            }
            worker?.Join();
            Update();
        }

        class Decider : IDecisionMaker
        {
            readonly GameSession session;
            public Decider(GameSession session) { this.session = session; }

            public int Choose(ChoicePrompt prompt)
            {
                lock (session.gate)
                {
                    session.pendingPrompt = prompt;
                    session.answer = -1;
                }
                session.answered.Wait();
                lock (session.gate) return session.answer;
            }
        }

        // ── 기록 ──

        public List<string> LogSnapshot()
        {
            lock (gate) return log.ToList();
        }

        void AddLog(string line)
        {
            lock (gate) log.Add(line);
        }

        void ClearLog()
        {
            lock (gate) log.Clear();
        }

        public string Text(string raw) => Ctx == null ? raw : TextVars.Apply(Ctx, raw);

        public string GuestName(string id) => Defs.FindGuest(id)?.Name ?? id;
        string ItemName(string id) => Defs.Items.FirstOrDefault(i => i.Id == id)?.Name ?? id;

        // 선택지 창에 세울 손님: 의뢰는 의뢰표의 guest, 이벤트는 이벤트표의 speaker(docs/08-ui.md 4-3). 없으면 null.
        public string PromptGuest(ChoicePrompt prompt)
        {
            if (prompt == null) return null;
            var request = Defs.Requests.FirstOrDefault(r => r.Id == prompt.SourceId);
            if (request != null) return request.Guest;
            return Defs.Events.FirstOrDefault(e => e.Id == prompt.SourceId)?.Speaker;
        }

        public string StatName(string id) => Defs.FindStat(id)?.Name ?? id;

        public string BandName(string band) => ScheduleSystem.BandName(Ctx, band);

        void SubscribeLog(GameContext ctx)
        {
            var bus = ctx.Bus;
            bus.Subscribe<ActivityResolved>(r =>
            {
                var activity = Defs.FindActivity(r.ActivityId);
                var parts = r.Changes.Where(c => c.Delta != 0).Select(c => $"{StatName(c.Stat)} {Signed(c.Delta)}").ToList();
                if (r.FatigueDelta != 0) parts.Add($"피로 {Signed(r.FatigueDelta)}");
                if (r.MoneyDelta != 0) parts.Add($"돈 {Signed(r.MoneyDelta)}");
                AddLog($"[{BandName(r.Band)}] {activity.Name}{(r.Locked ? " (앓아누움)" : "")}{(r.RepeatIndex > 0 ? $" (같은 활동 {r.RepeatIndex + 1}번째)" : "")} — {string.Join(", ", parts)}");
            });
            bus.Subscribe<GrowingPainChanged>(p =>
            {
                string name = Defs.Balance.GrowingPains.Find(x => x.Id == p.PainId)?.Name ?? p.PainId;
                AddLog(p.Started ? $"    {Ctx.State.Profile.ChildName}: {name}" : p.Natural ? "    마음이 조금 풀린 것 같아요" : "    타이른 덕에 마음이 풀렸어요");
            });
            bus.Subscribe<TendencyShifted>(t => AddLog($"    성향: {TendencySystem.Describe(Defs, t.Axis, t.Value)}"));
            bus.Subscribe<GuestVisited>(v =>
                AddLog(v.Meeting == GuestVisited.Greeting ? $"    {Hangul.Subject(GuestName(v.GuestId))} 인사하러 들렀어요"
                    : v.Meeting == GuestVisited.Outing ? $"    밖에서 {Hangul.With(GuestName(v.GuestId))} 처음 만났어요"
                    : v.Scene ? $"    손님: {GuestName(v.GuestId)}" : $"    단골 {Hangul.Subject(GuestName(v.GuestId))} 다녀갔어요"));
            bus.Subscribe<RequestReceived>(r =>
            {
                var request = Defs.Requests.First(q => q.Id == r.RequestId);
                AddLog($"    {GuestName(r.GuestId)}의 의뢰를 받았다 — {Text(request.Lines.FirstOrDefault())}");
            });
            bus.Subscribe<RequestResolved>(r =>
            {
                string who = r.ByDaughter ? Hangul.Subject(Ctx.State.Profile.ChildName) : "내가";
                AddLog($"    {who} {GuestName(r.GuestId)}의 의뢰를 해결했다 (보상 +{r.Reward})");
            });
            bus.Subscribe<EventPlayed>(e =>
            {
                var ev = Defs.Events.First(x => x.Id == e.EventId);
                string pick = e.Choice >= 0 ? $" → {Text(ev.Choices[e.Choice].Text)}" : "";
                AddLog($"  ◆ {Text(ev.Lines.FirstOrDefault())}{pick}");
            });
            bus.Subscribe<UnusedApRecovered>(r =>
            {
                if (r.Ap > 0 && r.FatigueDelta != 0) AddLog($"남긴 AP {r.Ap} → 피로 {Signed(r.FatigueDelta)}");
            });
            bus.Subscribe<IncomeSettled>(r => AddLog($"정산: 가게 수입 +{r.ShopIncome}, 생활비 −{r.LivingCost}"));
            bus.Subscribe<ChildCollapsed>(_ => AddLog("피로가 쌓여 앓아누웠다. 다음 턴 아침은 쉬어야 한다."));
            bus.Subscribe<ApPenaltyScheduled>(r => AddLog($"많이 지친 채로 하루가 끝났다. 다음 턴 AP −{r.Amount}"));
            bus.Subscribe<IntimacyLevelRaised>(e => AddLog($"    {Hangul.With(GuestName(e.GuestId))} 더 가까워졌다 (친밀도 {e.Level}단계)"));
            bus.Subscribe<ReputationLevelRaised>(e => AddLog($"    가게 평판이 올랐다 ({e.Level}단계)"));
            bus.Subscribe<AgeStageChanged>(e => AddLog($"{Hangul.Subject(Ctx.State.Profile.ChildName)} {e.Age}살, {AgeStageIs.NameOf(e.To)}에 들어섰다"));
            bus.Subscribe<LocationUnlocked>(e => AddLog($"새로 갈 수 있는 곳: {Defs.Locations.First(l => l.Id == e.LocationId).Name}"));
            bus.Subscribe<TraitGained>(e => AddLog($"특성을 얻었다: {Defs.FindTrait(e.TraitId).Name}"));
            bus.Subscribe<ContentWarning>(w => AddLog($"[데이터 경고] {w.Message}"));
            bus.Subscribe<ParentTalked>(t =>
                TalkResult = $"{DebugTextRunner.TalkName(t.Kind)}를 했다." + (t.Hint != "" ? $" 「{t.Hint}」" : ""));
            bus.Subscribe<GameSaved>(s =>
            {
                WriteThumbnail(s.Slot);
                if (s.Slot == SaveStore.EndingSlot) AddLog("(엔딩 선택 직전을 저장했다)");
            });
            bus.Subscribe<TalkOffered>(t => TalkLine = t.Line);
            bus.Subscribe<FestivalJudged>(j => AddLog($"    가을 축제 · {FestivalSystem.Describe(Defs, j)}"));
            bus.Subscribe<PerksApplied>(p => AddLog($"    시작 혜택 · {PerkSystem.Names(Defs, p.PerkIds)}"));
            bus.Subscribe<GiftReceived>(_ => { var cue = HookCue("gift"); if (cue != null) SoundQueue.Enqueue(cue); });
            bus.Subscribe<EventPlayed>(e =>
            {
                if (Defs.Balance.Sound != null && Defs.Balance.Sound.EventCues.TryGetValue(e.EventId, out var cue)) SoundQueue.Enqueue(cue);
            });
            bus.Subscribe<GiftReceived>(g => AddLog($"    {Hangul.Subject(GuestName(g.GuestId))} 고맙다며 선물을 두고 갔다. 가게 선반에 올려 두었다."));
            bus.Subscribe<HeightMarked>(h => AddLog($"가게 기둥에 {h.Age}살 키를 표시했다."));
            // 시장·선물(04 256): 기록에 한 줄
            bus.Subscribe<ItemBought>(b => AddLog($"시장에서 산 것: {ItemName(b.ItemId)} (돈 −{b.Price})"));
            bus.Subscribe<GiftGiven>(g => AddLog($"{GuestName(g.GuestId)}에게 준 선물: {ItemName(g.ItemId)} (친밀도 +{g.Intimacy})"));
            bus.Subscribe<SeasonSummarized>(s =>
            {
                SeasonLines = s.Lines.ToList();
                SeasonWrapImage = s.WrapUpImage ?? "";
            });
            bus.Subscribe<PhotoTaken>(p => AddLog($"{p.Age}살 생일 사진을 앨범에 넣었다."));
            bus.Subscribe<YearSkipped>(y => AddLog($"이사 후 첫해({y.Turns}계절)를 건너뛰었다."));
        }

        static string Signed(int value) => value >= 0 ? $"+{value}" : $"−{-value}";

        // ── 엔딩·갤러리 ──

        public List<EndingOption> EndingOptions() => Game.Endings();

        public string ChooseEnding(string endingId)
        {
            string problem = Game.ChooseEnding(endingId);
            if (problem != null) return Report(problem);
            Meta = Ctx.Meta;
            Page = Page.Retrospective;
            return null;
        }

        public EndingResult EndingResult => Game?.Ending;

        // 갤러리: 모든 엔딩. 본 것은 이름, 못 본 것은 힌트(숨김 엔딩은 이름도 힌트도 숨김)
        public List<(EndingDef def, bool seen, string hint)> Gallery()
        {
            var probe = new GameContext(Defs, TurnController.NewGameState(Defs, 1), Meta);
            var names = NameTable.From(Defs);
            return Defs.Endings.OrderBy(e => e.Order).Select(e =>
            {
                bool seen = Meta.EndingGallery.Contains(e.Id);
                string hint = seen || e.Hidden ? "" :
                    !string.IsNullOrWhiteSpace(e.Hint) && !ShowNumbers ? e.Hint
                    : ShowNumbers ? ConditionParser.Parse(e.Requires, names).Root.DescribeNumbers(probe)   // ‘숫자 자세히’면 숫자 설명
                    : ConditionParser.Parse(e.Requires, names).Root.Describe(probe);
                return (e, seen, hint);
            }).ToList();
        }

        // ── 저장 칸 화면 ──

        public void OpenSlots(bool forSave)
        {
            SlotsForSave = forSave;
            SlotsReturn = Page;
            Page = Page.Slots;
            Notice = "";
        }

        public void CloseSlots() => Page = SlotsReturn;

        public List<SlotInfo> Slots() => Saves.AllSlots(Defs.Balance.Save.ManualSlots);
    }
}
