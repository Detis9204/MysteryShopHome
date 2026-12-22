using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine;
using UnityEngine.UIElements;

// 스케줄 편성(docs/08-ui.md 4-3, 시안 22 ‘스케줄 개편’, 2026-12-04). 딸 스탠딩 없이
// 왼쪽 ‘이번 계절 시간표’ + ‘이번 계절이 지나면’(넣은 활동 합계), 오른쪽 활동 카드 판, 아래 설명 줄.
// 넣는 법은 그대로 누르기 방식: 빈칸(또는 시간대 이름)을 누르면 그 시간대가 골라지고, 카드를 누르면 들어간다.
// 효과는 화살표(▲▲·▲·▼)로 보이고, 숫자는 ‘숫자 자세히’에서만(돈은 늘 숫자). 합계 예상은 규칙 쪽 미리보기(ScheduleSystem)가 준다.
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        const string AllTab = "";
        const string UpColor = "#4F7A3A", DownColor = "#B0574A";   // 08 5-0 늘어남·줄어듦(모양으로도 구분)

        string band;              // 카드를 넣을 시간대
        string tab = AllTab;      // 활동 분류 탭
        string focusActivity;     // 설명 줄에 보여 줄 카드
        string pickingActivity;   // 대상을 고르는 중인 활동(의뢰 맡기기)
        BubbleShown scheduleBubble;
        Label describeLine;       // 설명 줄(카드에 마우스를 올리면 바로 바뀜)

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
            scene.Add(Backdrop());   // 흐린 가게 위에 판(08 5-1-2)
            scene.Add(ScheduleHud(preview));
            scene.Add(Timetable(preview));
            var activityBoard = ActivityBoard();
            scene.Add(activityBoard);
            scene.Add(DescribeBar());

            var copy = Ui.PillButton("지난 계절과 같게", () => { S.CopyLast(); Refresh(); });
            scene.Add(Place(copy, 1232, 970, 300, 84));
            var go = Ui.GoButton("이대로 보내기", () => { S.StartTurn(); Refresh(); });   // 진행 버튼은 화면에 하나(08 5-0)
            scene.Add(Place(go, 1550, 966, 340, 88));
            // 알림은 활동 판 안쪽 아래(판 아래 끝에서 80px 위). 판이 줄어도 판 안에 있게(04 214)
            // 다 채운 뒤에는 남아 있던 ‘칸이 모자라요’ 알림을 보이지 않는다(04 246)
            bool allFull = band == null && plan.PenaltyToAssign - plan.PenaltyBands.Count <= 0;
            if (S.Notice != "" && !allFull) activityBoard.Add(Place(Ui.Box("toast").With(Ui.Text(S.Notice)), 30, activityBoard.style.height.value.value - 80, 1080, 56));
            return scene;
        }

        // ── 위쪽 줄: 제목 · 할 수 있는 만큼(AP) · 돈·피로 메달 막대 · 숫자 자세히 · 메인으로 ──
        VisualElement ScheduleHud(SchedulePreview preview)
        {
            var plan = S.Plan;
            var ctx = S.Ctx;
            var cal = ctx.State.Calendar;
            var hud = Place(Ui.Box("hud"), 30, 22, 1860, 70);
            hud.Add(Pill($"{YearOf(cal.Turn)}년차 {SeasonName(cal.Season)} · 스케줄"));
            int used = plan.TotalUsed(S.Defs);
            int left = System.Math.Max(0, plan.TotalLimit - used);
            hud.Add(Pill($"할 수 있는 만큼  {new string('●', used)}{new string('○', left)}  {(left > 0 ? $"{left}칸 남음" : "다 찼어요")}"));
            hud.Add(Ui.Box("spacer"));
            float moneyRatio = Mathf.Clamp01(preview.Money / (float)System.Math.Max(1, S.Defs.Balance.Economy.StartMoney * 2));   // [조정값] 메인 게이지판과 같은 기준
            hud.Add(Gauge("coin", $"{preview.Money}", moneyRatio, new Color32(0xE8, 0xC0, 0x6A, 0xFF)));
            string tired = S.ShowNumbers ? $"피로 {preview.Fatigue}" : FatigueWord(preview.Fatigue);
            var tea = Gauge("tea", tired, preview.Fatigue / (float)S.Defs.Balance.Fatigue.CollapseAt, new Color32(0x9C, 0xC4, 0xB4, 0xFF));
            tea.style.width = 300;   // 피로 한마디(‘조금 피곤해요’)가 메달에 겹치지 않게 넓힘(2026-12-05 화면 점검)
            hud.Add(tea);
            var numbers = Ui.PillButton("숫자 자세히", () => { S.SetShowNumbers(!S.ShowNumbers); Refresh(); });
            if (S.ShowNumbers) numbers.AddToClassList("pill-on");
            hud.Add(numbers);
            hud.Add(Ui.PillButton("메인으로", () => { view = View.Main; Refresh(); }));
            return hud;
        }

        // ── 왼쪽 판: 이번 계절 시간표 + 이번 계절이 지나면 ──
        VisualElement Timetable(SchedulePreview preview)
        {
            var plan = S.Plan;
            var board = Place(Ui.Box("board", "card-main"), 30, 112, 700, 840);   // 원목 틀은 이 판 하나(08 5-0-2)
            board.Add(Place(Ui.Ribbon("이번 계절 시간표"), 190, -22, 320, 56));
            // 표정 미리보기(규칙 12, 04 268): 한마디 왼쪽의 작은 얼굴. 칸을 넣고 뺄 때마다 예상 표정으로 바뀐다
            var faceChip = DaughterHead(preview.Face, 76);
            if (faceChip != null) board.Add(Place(faceChip, 36, 20, 76, 76));
            if (scheduleBubble != null)
            {
                float bubbleLeft = faceChip != null ? 124 : 40;
                var bubble = Place(Ui.Box("sched-bubble").With(Ui.Text(scheduleBubble.Text, "text-small")), bubbleLeft, 44, 660 - bubbleLeft, 0);
                bubble.style.height = StyleKeyword.Auto;
                board.Add(bubble);
            }

            int maxSlots = plan.Bands.Max(b => plan.BaseLimits[b]);
            const float tileWidth = 92, gap = 10, rowHeight = 128, slotsLeft = 40 + tileWidth + gap, slotsWidth = 620 - tileWidth - gap;
            float slotWidth = (slotsWidth - gap * (maxSlots - 1)) / maxSlots;
            for (int row = 0; row < plan.Bands.Count; row++)
                AddBandRow(board, plan.Bands[row], 100 + row * (rowHeight + 12), tileWidth, rowHeight, slotsLeft, slotWidth, gap);

            // 이번 계절이 지나면(지금 넣은 활동을 모두 합친 모습)
            float top = 100 + plan.Bands.Count * (rowHeight + 12) + 4;
            board.Add(Place(Ui.Box("sched-rule"), 40, top, 620, 2));
            var head = Place(Ui.Box("row"), 40, top + 12, 620, 40);
            head.Add(Ui.Text("이번 계절이 지나면", "text-head"));
            var sub = Ui.Text("  지금 넣은 활동을 모두 합친 모습", "text-small", "text-soft");
            sub.style.alignSelf = Align.FlexEnd;
            head.Add(sub);
            board.Add(head);

            var chips = Place(Ui.Box("row", "sched-chips"), 40, top + 62, 620, 120);
            var growth = S.Defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup).OrderBy(s => s.Order).ToList();
            foreach (var stat in growth)
            {
                preview.Stats.TryGetValue(stat.Id, out int delta);
                chips.Add(Chip(stat.Name, Arrows(delta)));
            }
            foreach (var guest in preview.Guests.Where(g => g.Value > 0))
                chips.Add(Chip(S.GuestName(guest.Key), $"<color={UpColor}>♥</color>"));
            board.Add(chips);

            var note = Place(Ui.Box("sched-note").With(Ui.Text(FatigueNote(preview.Fatigue))), 40, top + 196, 620, 60);
            board.Add(note);
            return board;
        }

        VisualElement Chip(string name, string arrows)
        {
            var chip = Ui.Box("sched-chip", "row");
            chip.Add(Ui.Text(name, "grow"));
            chip.Add(Ui.Text(arrows));
            return chip;
        }

        void AddBandRow(VisualElement board, string b, float top, float tileWidth, float rowHeight, float slotsLeft, float slotWidth, float gap)
        {
            var plan = S.Plan;
            bool dusk = IsDusk(b);
            string target = b;
            var tile = Ui.CardButton(() => { if (Room(target) > 0) { band = target; pickingActivity = null; Refresh(); } }, b == band, dusk ? "dusk" : null, "band-tile");
            tile.Add(Ui.Text(S.BandName(b), "text-head", "text-center"));
            board.Add(Place(tile, 40, top, tileWidth, rowHeight));

            float x = slotsLeft;
            for (int i = 0; i < plan.Placements.Count; i++)
            {
                var p = plan.Placements[i];
                if (p.Band != b) continue;
                var activity = S.Defs.FindActivity(p.ActivityId);
                float width = slotWidth * activity.Ap + gap * (activity.Ap - 1);
                int index = i;
                var slot = Ui.CardButton(() => { S.Remove(index); Refresh(); }, false, dusk ? "dusk" : null, "sched-slot-card");
                var row = Ui.Box("row", "fill-row");
                var picture = Art(activity.Card);
                bool narrow = width < 260;   // 좁은 칸(1칸짜리가 3칸 줄에 들어갈 때)은 이름 옆에 작은 그림
                if (picture != null && !narrow)
                {
                    var art = Ui.Box("sched-thumb");
                    art.style.backgroundImage = RetroLook.Of(picture);
                    row.Add(art);
                }
                var words = Ui.Box("col", "grow");
                string target2 = p.Target != null ? $" · {TargetName(p.Target)}" : "";
                var nameRow = Ui.Box("row");
                nameRow.style.alignItems = Align.Center;
                if (picture != null && narrow)
                {
                    var small = Ui.Box("sched-thumb", "sched-thumb-small");
                    small.style.backgroundImage = RetroLook.Of(picture);
                    nameRow.Add(small);
                }
                nameRow.Add(Ui.Text(p.Locked ? "앓아눕기" : activity.Name + target2, "sched-name"));
                words.Add(nameRow);
                int repeat = S.RepeatBefore(index);
                if (!p.Locked)
                {
                    var effects = EffectRow(S.Estimate(activity, repeat));
                    words.Add(effects);
                    if (repeat > 0)
                    {
                        var note = Ui.Text(RepeatNote(repeat, narrow), "sched-line");
                        (narrow ? effects : words).Add(note);
                    }
                }
                row.Add(words);
                slot.Add(row);
                if (p.Locked) slot.SetEnabled(false);
                board.Add(Place(slot, x, top, width, rowHeight));
                x += width + gap;
            }
            for (int k = 0; k < Room(b); k++)
            {
                bool chosen = b == band && k == 0;
                var empty = Ui.CardButton(() => { band = target; pickingActivity = null; Refresh(); }, chosen, dusk ? "dusk" : null, "sched-empty-on");
                empty.Add(Ui.Text(chosen ? "여기에 넣어요" : "비워 두면 쉬어요", chosen ? "sched-empty-text-on" : "text-soft"));
                board.Add(Place(empty, x, top, slotWidth, rowHeight));
                x += slotWidth + gap;
            }
            int cut = plan.BaseLimits[b] - plan.Limit(b);
            for (int k = 0; k < cut; k++)
            {
                var tired = Ui.Box("sched-empty").With(Ui.Text("지쳐서 쉼", "text-soft", "text-center"));
                board.Add(Place(tired, x, top, slotWidth, rowHeight));
                x += slotWidth + gap;
            }
        }

        // ── 오른쪽 판: ○ 칸에 넣을 활동(분류 탭 + 카드 5열) ──
        VisualElement ActivityBoard()
        {
            var plan = S.Plan;
            var board = Place(Ui.Box("board"), 750, 112, 1140, 840);
            int penaltyLeft = plan.PenaltyToAssign - plan.PenaltyBands.Count;
            string title = penaltyLeft > 0 ? "지쳐서 줄어드는 칸" : band == null ? "다 넣었어요" : $"{S.BandName(band)} 칸에 넣을 활동";
            board.Add(Place(Ui.Ribbon(title), 380, -22, 380, 56));

            if (penaltyLeft > 0)
            {
                var box = Place(Ui.Box("col"), 40, 80, 1060, 300);
                box.Add(Ui.Text($"많이 지쳐서 이번 계절은 {plan.PenaltyToAssign}칸을 쉬어야 해요. 쉴 시간대를 골라 주세요(남은 {penaltyLeft}칸).", "text-head"));
                var row = Spaced(Ui.Box("row"));
                foreach (var b in plan.Bands.Where(b => b != plan.LockedBand))
                {
                    string target = b;
                    var pick = Ui.PlainButton(S.BandName(b), () => { S.AssignPenalty(target); Refresh(); });   // 08 5-0: 작은 탭 대신 일반 버튼(04 209)
                    pick.style.width = 220;
                    pick.style.marginRight = 16;
                    row.Add(pick);
                }
                box.Add(row);
                board.Add(box);
                return board;
            }

            var acts = band == null ? new List<ActivityDef>() : S.ActivitiesFor(band);
            var categories = acts.Select(a => a.Category).Distinct().ToList();
            if (tab != AllTab && !categories.Contains(tab)) tab = AllTab;
            var tabs = Place(Ui.Box("row"), 40, 52, 1060, 52);
            tabs.Add(TabButton("전체", AllTab));
            foreach (var category in categories) tabs.Add(TabButton(Word(Words.ActivityCategory, category), category));
            if (plan.PenaltyBands.Count > 0) tabs.Add(Ui.PlainButton("쉴 칸 다시 고르기", () => { S.ClearPenalty(); Refresh(); }, "btn-small"));
            if (band != null || plan.PenaltyBands.Count > 0) board.Add(tabs);   // 다 채웠을 때는 탭 없이 안내만(04 246). ‘쉴 칸 다시 고르기’가 있으면 남김

            var list = new ScrollView(ScrollViewMode.Vertical);
            list.contentContainer.style.flexDirection = FlexDirection.Row;
            list.contentContainer.style.flexWrap = Wrap.Wrap;
            int room = band == null ? 0 : Room(band);
            int spare = S.Ctx.State.Wallet.Money - plan.PlannedCost(S.Defs);
            if (band == null)
            {
                list.Add(Ui.Text("시간표를 다 채웠어요. 바꾸려면 시간표의 카드를 눌러 빼 주세요.", "text-soft"));   // 04 246
                board.style.height = 260;   // 다 찼을 때 빈 큰 판 대신 안내만(04 214). 알림 한 줄이 들어갈 높이
            }
            foreach (var activity in acts.Where(a => tab == AllTab || a.Category == tab))
            {
                string reason = activity.Ap > room ? $"{room}칸만 남았어요"
                    : activity.Cost > spare ? "학비가 모자라요"
                    : activity.Targets == "request" && S.FreeRequests(activity.Id).Count == 0 ? "맡길 의뢰가 없어요"
                    : null;
                list.Add(ActivityCard(activity, reason));
            }
            board.Add(Place(list, 36, 116, 1072, 690));
            return board;
        }

        // 같은 활동 n번째 표시(규칙 1, 2026-12-09). repeat = 앞선 같은 활동 수
        static string RepeatNote(int repeat, bool narrow) =>
            narrow ? $"{repeat + 1}번째 · 줄어듦" : $"같은 활동 {repeat + 1}번째 · 효과 줄어듦";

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
            }, focusActivity == activity.Id, activity.Bands.All(IsDusk) ? "dusk" : null, "sched-card");

            // 위: 카드 그림 + 분류 이름표 + AP
            var art = Ui.Box("sched-card-art");
            var picture = Art(activity.Card);
            if (picture != null) art.style.backgroundImage = RetroLook.Of(picture);
            art.Add(Ui.Box("cat-tag", $"cat-{activity.Category}").With(Ui.Text(Word(Words.ActivityCategory, activity.Category))));
            art.Add(Ui.Box("ap-tag").With(Ui.Text($"AP {activity.Ap}")));
            card.Add(art);

            // 아래: 이름, 넣을 수 있는 시간대, 효과 표시
            var body = Ui.Box("col", "sched-card-body");
            body.Add(Ui.Text(activity.Name, "sched-name"));
            body.Add(Ui.Text(string.Join(" · ", activity.Bands.Select(S.BandName)), "sched-line"));
            int planned = S.PlannedCount(activity.Id);
            body.Add(reason != null ? (VisualElement)Ui.Text(reason, "sched-line") : EffectRow(S.Estimate(activity, planned)));
            if (reason == null && planned > 0) body.Add(Ui.Text(RepeatNote(planned, false), "sched-line"));
            card.Add(body);

            card.RegisterCallback<PointerEnterEvent>(_ => { if (describeLine != null) describeLine.text = DescribeText(activity); });
            if (reason != null) card.SetEnabled(false);
            return card;
        }

        // ── 아래 설명 줄: 마우스를 올리거나 고른 카드의 한 줄 설명 ──
        VisualElement DescribeBar()
        {
            var bar = Place(Ui.Box("sched-describe", "row"), 30, 966, 1186, 92);
            var activity = focusActivity != null ? S.Defs.FindActivity(focusActivity) : null;
            describeLine = Ui.Text(activity != null ? DescribeText(activity) : "빈칸을 누르고 오른쪽 카드를 눌러 넣어요. 넣은 카드를 누르면 빠지고, 비워 둔 칸은 쉬는 시간이 돼요.", "grow");
            bar.Add(describeLine);
            var legend = Ui.Text(S.ShowNumbers ? $"<color={UpColor}>▲▲</color> 많이 · <color={UpColor}>▲</color> 조금 · <color={DownColor}>▼</color> 줄어요"
                                               : $"<color={UpColor}>▲▲</color> 많이 · <color={UpColor}>▲</color> 조금 · <color={DownColor}>▼</color> 줄어요\n숫자는 ‘숫자 자세히’에서", "text-small", "text-soft");
            legend.style.marginLeft = 16;
            bar.Add(legend);
            return bar;
        }

        string DescribeText(ActivityDef activity)
        {
            string head = $"{activity.Name} · {Word(Words.ActivityCategory, activity.Category)} · AP {activity.Ap} · {string.Join("/", activity.Bands.Select(S.BandName))}";
            string words = string.Join(" ", EffectWords(activity));
            if (S.ShowNumbers) words += "  (" + Numbers(activity) + ")";
            return head + "\n" + words;
        }

        // ── 효과 표시: 능력치 ▲▲·▲·▼, 피로(찻잔) ▲/▼, 돈 ±, 손님 ♥ (08 4-3) ──
        // 능력치·피로·돈은 아이콘 그림(ui_icon_stat_<능력치 id>(막대 능력치는 ui_icon_gauge_<id>)·ui_icon_gauge_fatigue·ui_icon_gauge_money, @2x가 있으면 그것) + 화살표.
        // 아이콘 그림이 없으면 예전처럼 이름 글자(2026-12-05 아이콘 시트)
        VisualElement EffectRow(ActivityEstimate estimate)
        {
            var row = Ui.Box("row", "sched-effects");
            void Item(string icon, string name, string tail)
            {
                var item = Ui.Box("row", "sched-effect");
                var picture = Art(ArtName(ArtNames.Icon, ("name", icon)) + "@2x") ?? Art(ArtName(ArtNames.Icon, ("name", icon)));
                if (picture != null)
                {
                    var mark = Ui.Box("sched-icon");
                    mark.style.backgroundImage = RetroLook.Of(picture);
                    item.Add(mark);
                }
                item.Add(Ui.Text(picture != null ? tail : name + tail, "sched-line"));
                row.Add(item);
            }
            foreach (var stat in estimate.Stats.Where(s => s.Value != 0).OrderByDescending(s => s.Value))
                Item(ArtName(S.Defs.FindStat(stat.Key)?.Group == GameDefinitions.GaugeGroup ? ArtNames.GaugeIcon : ArtNames.StatIcon, ("stat", stat.Key)),   // 유대처럼 막대 능력치는 gauge_
                     S.StatName(stat.Key), Arrows(stat.Value));
            foreach (var guest in estimate.Guests.Where(g => g.Value > 0))
            {
                var item = Ui.Box("row", "sched-effect");
                item.Add(Ui.Text($"<color={UpColor}>\u2665</color>{S.GuestName(guest.Key)}", "sched-line"));
                row.Add(item);
            }
            if (estimate.Fatigue != 0) Item("gauge_fatigue", "피로", Arrows(estimate.Fatigue, true));
            if (estimate.Money != 0) Item("gauge_money", "돈 ", $"{(estimate.Money > 0 ? "+" : "\u2212")}{System.Math.Abs(estimate.Money)}");
            if (row.childCount == 0) row.Add(Ui.Text("변화 없음", "sched-line"));
            return row;
        }

        // 변화량 → 화살표 개수(balance ui.arrowSteps 경계). 피로는 늘어나는 게 나쁜 쪽이라 색을 뒤집는다. 숫자 자세히면 값도
        string Arrows(int delta, bool badWhenUp = false)
        {
            if (delta == 0) return "<color=#8C8279>–</color>";
            var steps = S.Defs.Balance.Ui?.ArrowSteps ?? new List<int> { 1 };   // [조정값] ui.arrowSteps
            int count = System.Math.Max(1, steps.Count(s => System.Math.Abs(delta) >= s));
            bool up = delta > 0;
            string color = up != badWhenUp ? UpColor : DownColor;
            string arrows = new string(up ? '▲' : '▼', count);
            string number = S.ShowNumbers ? $"{(up ? "+" : "−")}{System.Math.Abs(delta)}" : "";
            return $"<color={color}>{arrows}</color>{number}";
        }

        // 예상 피로 → 한마디(balance ui.fatigueNotes), 위쪽 막대 옆 짧은 말(상태 화면 gaugeWords)
        string FatigueNote(int fatigue)
        {
            var notes = S.Defs.Balance.Ui?.FatigueNotes;   // [조정값] ui.fatigueNotes
            return notes?.Where(n => fatigue >= n.Min).OrderByDescending(n => n.Min).Select(n => n.Text).FirstOrDefault() ?? "";
        }

        string FatigueWord(int fatigue)
        {
            var words = S.Defs.Balance.Presentation.GaugeWords;   // [조정값] presentation.gaugeWords
            if (words == null || !words.TryGetValue(GameDefinitions.FatigueId, out var list)) return "피로";
            return list.Where(w => fatigue >= w.Min).OrderByDescending(w => w.Min).Select(w => w.Word).FirstOrDefault() ?? "피로";
        }

        // 말로 된 설명(활동표 summary + 돈 + 피로)
        IEnumerable<string> EffectWords(ActivityDef activity)
        {
            yield return activity.Summary;
            var parts = new List<string>();
            if (activity.Cost > 0) parts.Add($"학비 {activity.Cost}");
            if (activity.Wage > 0) parts.Add($"수당 {activity.Wage}");
            if (activity.Fatigue >= S.Defs.Balance.Presentation.TiredFatigue) parts.Add("많이 피곤해요");   // [조정값] presentation.tiredFatigue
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

        string TargetName(string requestId)
        {
            var request = S.Defs.Requests.FirstOrDefault(r => r.Id == requestId);
            return request == null ? requestId : S.GuestName(request.Guest);
        }

        // 의뢰 맡기기: 어느 의뢰인지 고르는 작은 창
        VisualElement RequestPicker()
        {
            var dialog = Dialog("어떤 의뢰를 맡길까요?", "취소", () => { pickingActivity = null; Open(Window.None); });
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
