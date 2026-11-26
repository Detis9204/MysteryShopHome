using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine.UIElements;

// 스케줄 편성(docs/08-ui.md 4-3, 시안 05). 빈칸을 누르면 그 시간대가 골라지고, 아래 그림 카드를 누르면 그 칸에 들어간다
// (누르기 방식, 끌어다 놓기는 나중에). 고른 카드에만 말로 된 설명이 뜨고, ‘숫자 자세히’를 켜면 숫자가 보인다.
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        const string AllTab = "";
        const float SlotsLeft = 696, SlotsWidth = 600, RowTop = 111, RowHeight = 144, RowGap = 15;

        string band;              // 카드를 넣을 시간대
        string tab = AllTab;      // 활동 분류 탭
        string focusActivity;     // 설명을 보여 줄 카드
        string pickingActivity;   // 대상을 고르는 중인 활동(의뢰 맡기기)
        BubbleShown scheduleBubble;

        void ResetSchedule()
        {
            band = null;
            tab = AllTab;
            focusActivity = null;
            pickingActivity = null;
            scheduleBubble = null;
        }

        int Room(string b) => S.Plan.Limit(b) - S.Plan.Used(S.Defs, b);

        VisualElement ScheduleScreen()
        {
            var plan = S.Plan;
            if (band == null || band == plan.LockedBand || Room(band) <= 0)
                band = plan.Bands.FirstOrDefault(b => b != plan.LockedBand && Room(b) > 0);
            if (scheduleBubble == null) scheduleBubble = S.Game.Bubble("schedule");
            var preview = S.Preview();

            var scene = Ui.Box("fill", "scene-wall");
            scene.Add(Backdrop());   // 흐린 가게 위에 스케줄 판(docs/08-ui.md 5-1-2)
            scene.Add(ScheduleHud(preview));

            // 왼쪽: 딸(칸을 채울 때마다 표정이 바뀜)과 한마디
            scene.Add(DaughterStage(280, preview.Face));
            if (scheduleBubble != null) scene.Add(Speech(scheduleBubble.Text, 40, 110, 500));

            // 가운데: 시간대 줄
            int maxSlots = plan.Bands.Max(b => plan.BaseLimits[b]);
            float slotWidth = (SlotsWidth - RowGap * (maxSlots - 1)) / maxSlots;
            for (int row = 0; row < plan.Bands.Count; row++)
                AddBandRow(scene, plan.Bands[row], RowTop + row * (RowHeight + RowGap + 15), slotWidth);

            scene.Add(Place(Describe(), 1320, 111, 570, 300));
            scene.Add(Place(CardPanel(), 585, 630, 1305, 300));

            var copy = Ui.PillButton("지난 계절과 같게", () => { S.CopyLast(); Refresh(); });
            scene.Add(Place(copy, 1310, 966, 295, 84));   // 글자 크게에서도 한 줄(2026-11-14)
            var go = Ui.GoButton("이대로 보내기", () => { S.StartTurn(); Refresh(); });
            scene.Add(Place(go, 1620, 966, 270, 84));
            if (S.Notice != "") scene.Add(Place(Ui.Box("toast").With(Ui.Text(S.Notice)), 585, 966, 705, 64));
            return scene;
        }

        VisualElement ScheduleHud(SchedulePreview preview)
        {
            var plan = S.Plan;
            var ctx = S.Ctx;
            var hud = Place(Ui.Box("hud"), 30, 27, 1860, 60);
            hud.Add(Pill($"{GameScreen.SeasonName(ctx.State.Calendar.Season)} 스케줄"));
            int used = plan.TotalUsed(S.Defs);
            string dots = new string('●', used) + new string('○', System.Math.Max(0, plan.TotalLimit - used));
            hud.Add(Pill($"AP  {dots}"));
            hud.Add(Ui.Box("spacer"));
            hud.Add(Pill($"돈 {ctx.State.Wallet.Money} → {preview.Money}"));
            hud.Add(Pill($"피로 {ctx.State.Child.Fatigue} → {preview.Fatigue}"));
            var numbers = Ui.PillButton("숫자 자세히", () => { S.SetShowNumbers(!S.ShowNumbers); Refresh(); });
            if (S.ShowNumbers) numbers.AddToClassList("pill-on");
            hud.Add(numbers);
            hud.Add(Ui.PillButton("메인으로", () => { view = View.Main; Refresh(); }));
            return hud;
        }

        void AddBandRow(VisualElement scene, string b, float top, float slotWidth)
        {
            var plan = S.Plan;
            bool dusk = b == plan.Bands.Last();
            var label = Place(Ui.Box("band-label").With(Ui.Text(S.BandName(b))), 585, top, 96, RowHeight);
            if (dusk) label.AddToClassList("band-label-dusk");
            if (b == band) label.AddToClassList("band-label-on");
            scene.Add(label);

            float x = SlotsLeft;
            for (int i = 0; i < plan.Placements.Count; i++)
            {
                var p = plan.Placements[i];
                if (p.Band != b) continue;
                var activity = S.Defs.FindActivity(p.ActivityId);
                float width = slotWidth * activity.Ap + RowGap * (activity.Ap - 1);
                int index = i;
                var slot = Ui.CardButton(() => { S.Remove(index); Refresh(); }, variant: dusk ? "dusk" : null);
                string target = p.Target != null ? $" · {TargetName(p.Target)}" : "";
                slot.Add(Ui.Box("card-art").With(Ui.Text(p.Locked ? "앓아누움" : "누르면 빼기" + Tail(activity.Card, " · "))));
                slot.Add(Ui.Box("card-name").With(Ui.Text(activity.Name + target)));
                if (p.Locked) slot.SetEnabled(false);
                scene.Add(Place(slot, x, top, width, RowHeight));
                x += width + RowGap;
            }
            for (int k = 0; k < Room(b); k++)
            {
                string target = b;
                var empty = Ui.CardButton(() => { band = target; pickingActivity = null; Refresh(); }, b == band, "slot");
                empty.Add(Ui.Text(b == band ? "여기에 넣어요" : "비워 두면 쉬어요"));
                scene.Add(Place(empty, x, top, slotWidth, RowHeight));
                x += slotWidth + RowGap;
            }
            int cut = plan.BaseLimits[b] - plan.Limit(b);
            for (int k = 0; k < cut; k++)
            {
                var tired = Ui.Box("sched-slot", "sched-slot-cut").With(Ui.Text("지쳐서 쉼", "text-soft", "text-center"));
                scene.Add(Place(tired, x, top, slotWidth, RowHeight));
                x += slotWidth + RowGap;
            }
        }

        // 고른 카드의 설명: 말로 된 설명이 기본이고, ‘숫자 자세히’를 켜면 AP·비용·변화량
        VisualElement Describe()
        {
            var card = Ui.Box("card", "col");
            var activity = focusActivity != null ? S.Defs.FindActivity(focusActivity) : null;
            if (activity == null)
            {
                card.Add(Ui.Heading("빈칸을 누르고, 아래 카드를 눌러 넣어요"));
                card.Add(Spaced(Ui.Text("넣은 카드를 누르면 다시 빼요. 비워 둔 칸은 쉬는 시간이 돼요.", "text-soft", "text-sub")));
                return card;
            }
            var head = Ui.Box("row");
            var cardPicture = Art(activity.Card);   // 카드 그림(활동표 card)이 있으면 그림, 없으면 이름 상자
            var art = cardPicture != null ? Picture(Ui.Box(), cardPicture) : Ui.Box("art-spot").With(Ui.Text(IdOr(activity.Card, "활동 그림"), "text-soft", "text-small", "text-center"));
            art.style.position = Position.Relative;
            art.style.width = 150;
            art.style.height = 140;
            art.style.marginRight = 20;
            head.Add(art);
            var words = Ui.Box("col", "grow");
            words.Add(Ui.Text(activity.Name, "text-head"));
            foreach (var line in Words(activity)) words.Add(Ui.Text(line, "text-sub"));
            head.Add(words);
            card.Add(head);
            if (S.ShowNumbers) card.Add(Spaced(Ui.Text(Numbers(activity), "text-soft", "text-sub")));
            return card;
        }

        // 말로 된 설명(활동표 summary + 돈 + 피로)
        IEnumerable<string> Words(ActivityDef activity)
        {
            yield return activity.Summary;
            var parts = new List<string>();
            if (activity.Cost > 0) parts.Add($"학비 {activity.Cost}");
            if (activity.Wage > 0) parts.Add($"수당 {activity.Wage}");
            if (activity.Fatigue >= 15) parts.Add("많이 피곤해요");
            else if (activity.Fatigue > 0) parts.Add("조금 피곤해요");
            else if (activity.Fatigue < 0) parts.Add("피로가 풀려요");
            if (parts.Count > 0) yield return string.Join(" · ", parts);
        }

        // 숫자 설명: AP, 주 능력치 기본값(성장 공식 전), 부 능력치 범위, 피로
        string Numbers(ActivityDef activity)
        {
            var parts = new List<string> { $"{activity.Ap}AP" };
            if (activity.Primary != null) parts.Add($"{S.StatName(activity.Primary.Stat)} +{activity.Primary.Amount}(기본)");
            if (activity.Secondary != null)
                parts.Add($"{S.StatName(activity.Secondary.Stat)} +{activity.Secondary.Min}~{activity.Secondary.Max}");
            foreach (var down in activity.Decrease) parts.Add($"{S.StatName(down.Stat)} −{down.Amount}");
            parts.Add($"피로 {(activity.Fatigue >= 0 ? "+" : "−")}{System.Math.Abs(activity.Fatigue)}");
            if (activity.Cost > 0) parts.Add($"돈 −{activity.Cost}");
            if (activity.Wage > 0) parts.Add($"돈 +{activity.Wage}");
            return string.Join(" · ", parts);
        }

        // 아래: 활동 카드 목록(분류 탭). 넣을 수 없는 카드는 회색 + 이유 한 줄.
        VisualElement CardPanel()
        {
            var plan = S.Plan;
            var panel = Ui.Box("dark-panel", "col");
            var header = Ui.Box("row");
            int penaltyLeft = plan.PenaltyToAssign - plan.PenaltyBands.Count;
            if (penaltyLeft > 0)
            {
                header.Add(Ui.Text($"지쳐서 AP가 {plan.PenaltyToAssign} 줄어요 — 뺄 시간대 (남은 {penaltyLeft})", "grow"));
                foreach (var b in plan.Bands.Where(b => b != plan.LockedBand))
                {
                    string target = b;
                    header.Add(Ui.TabButton(S.BandName(b), () => { S.AssignPenalty(target); Refresh(); }));
                }
                panel.Add(header);
                return panel;
            }

            header.Add(Ui.Text(band == null ? "빈칸이 없어요 — 넣은 카드를 누르면 빠져요" : $"활동 — {S.BandName(band)} 칸에 넣기", "grow"));
            if (plan.PenaltyBands.Count > 0) header.Add(Ui.TabButton("AP 뺄 곳 다시", () => { S.ClearPenalty(); Refresh(); }));
            var acts = band == null ? new List<ActivityDef>() : S.ActivitiesFor(band);
            var categories = acts.Select(a => a.Category).Distinct().ToList();
            if (tab != AllTab && !categories.Contains(tab)) tab = AllTab;
            header.Add(TabButton("전체", AllTab));
            foreach (var category in categories) header.Add(TabButton(ActivityCategories.Name(category), category));
            panel.Add(header);

            var list = new ScrollView(ScrollViewMode.Horizontal);
            list.style.marginTop = 14;
            list.contentContainer.style.flexDirection = FlexDirection.Row;
            int room = band == null ? 0 : Room(band);
            int spare = S.Ctx.State.Wallet.Money - plan.PlannedCost(S.Defs);
            foreach (var activity in acts.Where(a => tab == AllTab || a.Category == tab))
            {
                string reason = activity.Ap > room ? $"{room}AP만 남았어요"
                    : activity.Cost > spare ? "학비가 모자라요"
                    : activity.Targets == "request" && S.FreeRequests(activity.Id).Count == 0 ? "맡길 의뢰가 없어요"
                    : null;
                list.Add(ActivityCard(activity, reason));
            }
            panel.Add(list);
            return panel;
        }

        Button TabButton(string name, string category)
        {
            return Ui.TabButton(name, () => { tab = category; Refresh(); }, tab == category);
        }

        Button ActivityCard(ActivityDef activity, string reason)
        {
            var card = Ui.CardButton(() =>
            {
                focusActivity = activity.Id;
                if (activity.Targets == "request")
                {
                    pickingActivity = activity.Id;
                    Open(Window.Requests);
                    return;
                }
                S.Place(band, activity.Id);
                Refresh();
            }, focusActivity == activity.Id, null, "card-act");
            card.Add(Ui.Box("card-art").With(Ui.Text(reason ?? IdOr(activity.Card, ""))));
            card.Add(Ui.Box("card-name").With(Ui.Text(activity.Name)));
            card.Add(Ui.Box("ap-badge").With(Ui.Text($"{activity.Ap}")));
            if (reason != null) card.SetEnabled(false);
            return card;
        }

        string TargetName(string requestId)
        {
            var request = S.Defs.Requests.FirstOrDefault(r => r.Id == requestId);
            return request == null ? requestId : S.GuestName(request.Guest);
        }

        // 의뢰 맡기기: 어느 의뢰인지 고르는 작은 창
        VisualElement RequestPicker()
        {
            var dialog = Ui.Box("card", "col", "dialog");
            dialog.Add(Ui.Box("row").With(
                Ui.Text("어떤 의뢰를 맡길까요?", "text-head", "grow"),
                Ui.PlainButton("취소", () => { pickingActivity = null; Open(Window.None); }, "btn-small")));
            foreach (var open in S.FreeRequests(pickingActivity))
            {
                string id = open.RequestId;
                var request = S.Defs.Requests.First(r => r.Id == id);
                var choice = Ui.ChoiceButton($"{S.GuestName(open.GuestId)} · 보상 {request.Reward} — {S.Text(request.Lines.FirstOrDefault())}", () =>
                {
                    S.Place(band, pickingActivity, id);
                    pickingActivity = null;
                    Open(Window.None);
                });
                dialog.Add(Spaced(choice));
            }
            return Ui.Box("overlay").With(dialog);
        }

        static VisualElement Spaced(VisualElement e)
        {
            e.style.marginTop = 10;
            return e;
        }
    }
}
