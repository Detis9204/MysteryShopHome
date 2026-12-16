using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using UnityEngine.UIElements;

// 메인 위에 뜨는 창(부모와의 대화 4-2, 설정)과 계절 정산 화면(4-7).
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        // ── 부모와의 대화(시안 04): 딸이 할 말이 있는 턴에만 열린다(규칙 3) ──

        static readonly (string kind, string label)[] Answers =
        {
            ("praise", "칭찬하기 — “잘하고 있어.”"),
            ("scold", "타이르기 — “그건 다시 생각해 보자.”"),
            ("listen", "이야기 듣기 — “그래서 어떻게 됐어?”"),
        };

        VisualElement TalkWindow()
        {
            var ctx = S.Ctx;
            var dim = Ui.Box("dim");
            dim.AddToClassList("dim-deep");   // 뒤의 메인 글자가 비쳐 어지럽지 않게 더 어둡게
            dim.Add(DevNote(TalkStaging(ctx.State.Calendar.AgeStage), 36, 36, 900));
            dim.Add(DaughterStage(700));
            dim.Add(Place(Ui.PillButton("이번엔 넘어가기", () => Open(Window.None)), 1640, 27, 250, 60));

            bool talked = !ConversationSystem.CanTalk(ctx);
            var box = Place(Ui.Box("dialog-box", "col"), 60, 840, 1800, 195);
            box.Add(Ui.Box("name-chip").With(Ui.Text(ctx.State.Profile.ChildName)));
            box.Add(Ui.Text(talked && S.TalkResult != "" ? S.TalkResult : S.TalkLine));
            dim.Add(box);

            if (!talked)
            {
                var answers = Place(Ui.Box("col"), 1230, 375, 630, 300);
                foreach (var (kind, label) in Answers)
                    answers.Add(Ui.ChoiceButton(label, () => { S.Talk(kind); Refresh(); }));
                answers.Add(Ui.Text("반가운 대답은 딸의 표정으로만 드러나요", "text-small", "text-on-dark"));
                dim.Add(answers);
            }
            else dim.Add(Place(Ui.GoButton("닫기", () => Open(Window.None)), 1605, 690, 285, 96));
            return dim;
        }

        // 첫 연출은 나이마다 다르다(규칙 3). 그림이 생기기 전까지는 글로 적는다.
        static string TalkStaging(string stage) =>
            stage == "child" ? "[무릎에 앉아서 · 살림채 거실 · 저녁]"
            : stage == "teen" ? "[방문 너머로 · 저녁]"
            : "[차 한잔 · 가게 계산대 · 밤]";

        // ── 설정: ‘숫자 자세히’와 본 이벤트 자동 넘김은 회차가 바뀌어도 남는다(규칙 11) ──

        VisualElement SettingsWindow()
        {
            var dialog = Ui.Box("card", "col", "dialog");
            dialog.Add(Ui.Box("row").With(
                Ui.Text("설정", "text-head", "grow"),
                Ui.PlainButton("닫기", () => Open(Window.None), "btn-small")));
            dialog.Add(Spaced(Toggle("숫자 자세히 (모든 화면에서 숫자 보기)", S.ShowNumbers, on => S.SetShowNumbers(on))));
            dialog.Add(Spaced(Toggle("본 이벤트 자동 넘김 (다회차)", S.AutoSkipSeen, on => S.SetAutoSkipSeen(on))));
            dialog.Add(Spaced(Toggle("글자 크게 (모든 글자 1.15배)", S.LargeText, on => S.SetLargeText(on))));
            dialog.Add(Spaced(Toggle("움직임 줄이기 (날리는 것·반짝임 멈춤)", S.ReduceMotion, on => S.SetReduceMotion(on))));
            dialog.Add(Spaced(Toggle("옛 게임 색감 (따뜻하고 살짝 바랜 색)", S.RetroColors, on => S.SetRetroColors(on))));
            dialog.Add(Spaced(VolumeRow("음악", S.MusicVolume, v => S.SetVolumes(v, S.EffectsVolume))));
            dialog.Add(Spaced(VolumeRow("효과음", S.EffectsVolume, v => S.SetVolumes(S.MusicVolume, v))));
            if (S.Page != Page.Title)   // 타이틀에서 연 설정에는 ‘불러오기·타이틀로’가 필요 없다(04 243)
            {
                var row = Spaced(Ui.Box("row"));
                row.Add(Ui.PlainButton("불러오기", () => S.OpenSlots(false), "grow"));
                var title = Ui.PlainButton("타이틀로", () => S.ToTitle(), "grow");
                title.style.marginLeft = 12;
                row.Add(title);
                dialog.Add(row);
            }
            // 창 바깥(어두운 막)을 눌러도 닫힌다. 타이틀은 바탕이 어두워 막을 더 짙게(04 261)
            var overlay = Ui.Box("overlay").With(dialog);
            if (S.Page == Page.Title) overlay.AddToClassList("overlay-deep");
            overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) Open(Window.None); });
            return overlay;
        }

        // 음량 한 줄: 이름 · 값 · −/+ (10씩, 08 5-3)
        VisualElement VolumeRow(string label, int value, System.Action<int> set)
        {
            var row = Ui.Box("row");
            row.Add(Ui.Text($"{label} 음량  {value}", "grow"));
            row.Add(Ui.PlainButton("−", () => { set(value - 10); Refresh(); }, "btn-small"));
            var plus = Ui.PlainButton("+", () => { set(value + 10); Refresh(); }, "btn-small");
            plus.style.marginLeft = 8;
            row.Add(plus);
            return row;
        }

        VisualElement Toggle(string label, bool on, System.Action<bool> set)
        {
            // 스위치 모양(04 255): 오른쪽 끝에 길쭉한 칸 + 손잡이. 켜면 손잡이가 오른쪽
            var button = Ui.PlainButton(label, () => { set(!on); Refresh(); });
            var track = Ui.Box("switch");
            if (on) track.AddToClassList("switch-on");
            track.pickingMode = PickingMode.Ignore;
            track.Add(Ui.Box("switch-knob"));
            button.Add(track);
            return button;
        }

        // 그 계절에 가장 많이 한 활동의 실행 컷, 없으면 카드 그림(같은 횟수면 먼저 한 것)
        UnityEngine.Texture2D MostDoneActivityArt(TurnReport report)
        {
            if (report == null || report.Activities.Count == 0) return null;
            string id = report.Activities.GroupBy(a => a).OrderByDescending(g => g.Count()).First().Key;
            var activity = S.Defs.FindActivity(id);
            return activity == null ? null : Art(activity.Cut) ?? Art(activity.Card);
        }

        // ── 계절 정산(시안 08): 마무리 그림 + 3줄(부모의 일기), 숫자는 ‘자세히 보기’ ──

        VisualElement SeasonScreen()
        {
            var ctx = S.Ctx;
            var report = S.LastReport;
            var scene = Ui.Box("fill");
            scene.AddToClassList("scene-paper");   // 벽지 무늬 바탕(UI 테마 2차)
            scene.Add(Backdrop());   // 흐린 가게 위에 창(docs/08-ui.md 5-1-2)
            // 계절 마무리 그림(08 4-7): 그림이 있으면 그것, 없으면 그 계절에 가장 많이 한 활동의 실행 컷(없으면 카드 그림)을 크게(04 203)
            var wrap = Art(S.SeasonWrapImage) ?? MostDoneActivityArt(report);
            if (wrap != null) scene.Add(Picture(Place(Ui.Box(), 60, 60, 1050, 960), wrap));   // 그림만(종이 카드 테두리 없이, 08 5-0-2)
            else scene.Add(Place(Ui.Box("art-spot").With(
                Ui.Text("계절 마무리 그림", "text-head", "text-center"),
                Ui.Text(IdOr(S.SeasonWrapImage, ""), "text-soft", "text-sub", "text-center")), 60, 60, 1050, 960));

            int seasons = S.Defs.Balance.Prototype.Seasons.Count;
            int turn = report?.Turn ?? ctx.State.Calendar.Turn - 1;
            string season = GameScreen.SeasonName(report?.Season ?? ctx.State.Calendar.Season);
            var side = Place(Ui.Box("col"), 1170, 90, 690, 880);
            side.Add(Ui.Text($"{(turn - 1) / seasons + 1}년차 {season} · {turn}/{S.Defs.Balance.Prototype.Turns}", "text-sub"));
            var title = Ui.Text($"{Hangul.Subject(season)} 지나갔어요", "text-big");
            title.style.fontSize = 52;
            title.style.marginTop = 8;
            title.style.marginBottom = 28;
            side.Add(title);
            int i = 0;
            foreach (var line in S.SeasonLines)
            {
                side.Add(Ui.Box("wrap-card").With(
                    Ui.Box("wrap-icon").With(Ui.Text($"{++i}", "text-head")),
                    Ui.Text(line, "grow")));
            }
            if (S.SeasonLines.Count == 0) side.Add(Ui.Text("조용히 한 계절이 지나갔다.", "text-soft"));
            scene.Add(side);

            bool ending = S.Game.Phase == TurnPhase.Ending;
            string next = ending ? "진로 상담으로" : Hangul.Toward(GameScreen.SeasonName(ctx.State.Calendar.Season));
            scene.Add(Place(Ui.PillButton("자세히 보기", () => Open(Window.SeasonDetail)), 1330, 966, 250, 84));
            scene.Add(Place(Ui.GoButton(next, () => { S.AfterReport(); Refresh(); }), 1600, 966, 290, 84));
            return scene;
        }

        // 자세히 보기: 수입·지출과 능력치 변화(턴 기록 전체)
        VisualElement SeasonDetail()
        {
            var dialog = Ui.Box("card", "col", "dialog");
            dialog.style.width = 1200;
            dialog.style.height = 860;
            dialog.Add(Ui.Box("row").With(
                Ui.Text("이번 계절 자세히", "text-head", "grow"),
                Ui.PlainButton("닫기", () => Open(Window.None), "btn-small")));
            var report = S.LastReport;
            if (report != null)
            {
                // 위: 돈 변화와 능력치 변화를 이름표로(04 263)
                var summary = Spaced(Ui.Box("row", "detail-tags"));
                summary.Add(DetailTag($"돈 {report.MoneyBefore} → {report.MoneyAfter}"));
                foreach (var p in report.StatDelta) summary.Add(DetailTag($"{S.StatName(p.Key)} {(p.Value >= 0 ? "+" : "−")}{System.Math.Abs(p.Value)}"));
                dialog.Add(summary);
            }
            var list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("grow");
            list.style.marginTop = 12;
            foreach (var line in S.LogSnapshot()) list.Add(DetailLine(S.Text(line)));
            dialog.Add(list);
            return Ui.Box("overlay").With(dialog);
        }

        static VisualElement DetailTag(string text) => Ui.Box("detail-tag").With(Ui.Text(text, "text-small"));

        // 기록 한 줄을 모양만 나눠 보여 준다(04 263). 기록 글은 그대로 두고, 줄 머리로 종류를 가린다:
        // "[시간대] 활동 — 변화, 변화" = 활동 줄, 들여 쓴 줄 = 딸린 줄, ◆ = 이야기 줄
        static VisualElement DetailLine(string line)
        {
            string body = line.TrimStart();
            if (body.StartsWith("◆")) return Ui.Box("row", "detail-story").With(Ui.Text(body, "text-sub"));
            if (line.StartsWith(" ")) return Ui.Box("row", "detail-sub").With(Ui.Text(body, "text-small"));
            int close = line.IndexOf(']');
            int dash = line.IndexOf(" — ");
            if (line.StartsWith("[") && close > 0 && dash > close)
            {
                var row = Ui.Box("row", "detail-row");
                row.Add(Ui.Box("detail-band").With(Ui.Text(line.Substring(1, close - 1), "text-small", "text-center")));
                row.Add(Ui.Text(line.Substring(close + 1, dash - close - 1).Trim(), "text-head", "detail-name"));
                var tags = Ui.Box("row", "detail-tags", "grow");
                foreach (var part in line.Substring(dash + 3).Split(new[] { ", " }, System.StringSplitOptions.RemoveEmptyEntries)) tags.Add(DetailTag(part));
                row.Add(tags);
                return row;
            }
            return Ui.Box("row", "detail-row").With(Ui.Text(line, "text-sub"));
        }
    }
}
