using System.Linq;
using System.Text.RegularExpressions;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine.UIElements;

// 하루 진행: 실행 연출(4-4, 시안 06), 손님 응대·의뢰(4-5, 시안 07), 이벤트 대화(4-6, 시안 09).
// 작업 스레드가 턴을 돌리고, 선택지(PendingPrompt)나 선택지 없는 이벤트(StoryEvent)가 나오면 그 자리에서 기다린다.
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        VisualElement RunningScreen()
        {
            var prompt = S.PendingPrompt;
            if (prompt != null)
            {
                var request = S.Defs.Requests.FirstOrDefault(r => r.Id == prompt.SourceId);
                return request != null ? GuestScene(prompt, request) : EventScene(S.Defs.FindEvent(prompt.SourceId), prompt);
            }
            if (S.StoryEvent != null) return EventScene(S.Defs.FindEvent(S.StoryEvent), null);
            if (S.Festival != null) return FestivalScene(S.Festival);
            return CutScene();
        }

        // ── 실행 연출: 활동 컷이 화면 전체, 결과는 2초 알림 ──

        // 장소 배경: 저녁이면 bg_<장소>_dusk, 없으면 bg_<장소>_day(06 ‘가게 배경’ 이름 규칙). 장소 없는 활동이거나 그림이 없으면 null
        UnityEngine.Texture2D PlaceBackdrop(ActivityDef activity, string band)
        {
            if (string.IsNullOrEmpty(activity.Location)) return null;
            return (band == "dusk" ? Art($"bg_{activity.Location}_dusk") : null) ?? Art($"bg_{activity.Location}_day");
        }

        VisualElement CutScene()
        {
            var scene = Ui.Box("fill", "scene-wall");
            var cut = S.Cut;
            var activity = cut != null ? S.Defs.FindActivity(cut.ActivityId) : null;
            var art = Place(Ui.Box("art-spot"), 60, 60, 1800, 960);
            var cutPicture = Art(activity?.Cut);   // 활동 컷 그림(활동표 cut)이 있으면 화면 전체에 그림
            if (cutPicture != null)
            {
                art = Place(Ui.Box(), 0, 0, 1920, 1080);
                art.style.backgroundImage = RetroLook.Of(cutPicture);
            }
            else if (activity != null && PlaceBackdrop(activity, cut.Band) is UnityEngine.Texture2D placeArt)
            {
                // 외출에 컷 그림이 없으면 그 장소 배경 + 딸 스탠딩 + 활동 이름 카드(08 4-4, 04 181)
                var bg = Place(Ui.Box(), 0, 0, 1920, 1080);
                bg.style.backgroundImage = RetroLook.Of(placeArt);
                scene.Add(bg);
                scene.Add(DaughterStage(960));
                art = Place(Ui.Box("card", "col"), 1260, 120, 560, 140);
                art.Add(Ui.Text(activity.Name, "text-head", "text-center"));
                art.Add(Ui.Text(S.BandName(cut.Band), "text-sub", "text-center"));
            }
            else if (activity != null && Art("bg_shop_day") != null)
            {
                // 컷 그림이 없으면 그 시간대의 가게(저녁이면 저녁 가게) 위에 활동 이름 카드
                scene.Add(ShopBackdrop(cut.Band == "dusk" ? "dusk" : "day"));
                art = Place(Ui.Box("card", "col"), 560, 400, 800, 200);
                art.Add(Ui.Text(activity.Name, "text-head", "text-center"));
                art.Add(Ui.Text(S.BandName(cut.Band), "text-sub", "text-center"));
            }
            else if (activity != null)
            {
                art.Add(Ui.Text("활동 컷 — 화면 전체", "text-head", "text-center"));
                art.Add(Ui.Text($"{S.BandName(cut.Band)} · {activity.Name}{Tail(activity.Card, " · ")}", "text-sub", "text-center"));
            }
            else art.Add(Ui.Text("하루가 지나가는 중…", "text-head", "text-center"));
            scene.Add(art);

            var hud = Place(Ui.Box("hud"), 30, 27, 1860, 60);
            hud.Add(Pill(activity != null ? $"{S.BandName(cut.Band)}  {activity.Name}" : "하루 진행"));
            int steps = System.Math.Max(1, S.Steps);
            hud.Add(StepDots(System.Math.Min(S.Step, steps), steps));
            hud.Add(Ui.Box("spacer"));
            var fast = Ui.PillButton("2배속", () => { S.Speed = S.Speed > 1 ? 1 : 2; Refresh(); });
            if (S.Speed > 1) fast.AddToClassList("pill-on");
            hud.Add(fast);
            var skip = Ui.PillButton("결과만 보기", () => { S.ResultsOnly = true; S.ContinueStory(); Refresh(); });
            if (S.ResultsOnly) skip.AddToClassList("pill-on");
            hud.Add(skip);
            scene.Add(hud);

            float y = 1000;
            foreach (var toast in S.Toasts().AsEnumerable().Reverse().Take(4))
            {
                y -= 76;
                scene.Add(Place(Ui.Box("toast").With(Ui.Text(toast)), 60, y, 900, 64));
            }
            // 그림 위에서도 읽히게 어두운 띠 위에(04 245)
            var note = Ui.Box("note-band").With(Ui.Text("숫자는 2초 뒤 사라져요 · 계절 정산에서 모아서 다시 보여 줘요", "text-small", "text-center"));
            note.pickingMode = PickingMode.Ignore;
            scene.Add(Place(note, 1130, 1020, 760, 44));
            return scene;
        }

        // 진행 표시: 활동 수만큼 둥근 점. 지난 활동은 채운 점, 남은 활동은 빈 점(04 245)
        static VisualElement StepDots(int done, int steps)
        {
            var pill = Ui.Box("pill", "row");
            for (int i = 0; i < steps; i++)
                pill.Add(i < done ? Ui.Box("step-dot", "step-dot-on") : Ui.Box("step-dot"));
            return pill;
        }

        // ── 손님 응대·의뢰(시안 07): 손님을 크게, 계산대 뒤의 딸, 찾는 물건, 선택지는 능력치 이름 + 충족·부족 ──

        VisualElement GuestScene(ChoicePrompt prompt, RequestDef request)
        {
            var ctx = S.Ctx;
            var scene = Ui.Box("fill", "scene-wall");
            scene.Add(DevNote("[배경: 해거름 상회 계산대]", 36, 30, 600));
            scene.Add(GuestArt(request.Guest, 135, 75, 630, 1005));
            scene.Add(DaughterInBox(1350, 285, 420, 795, null));
            scene.Add(Place(Ui.Box("speech", "col").With(
                Ui.Text("의뢰", "text-small", "text-accent"),
                Ui.Text($"보상 {request.Reward} · {S.GuestName(request.Guest)}의 부탁")), 840, 225, 450, 110));
            scene.Add(Place(Choices(prompt), 840, 375, 560, 420));
            scene.Add(Dialogue(request.Guest, prompt.Lines, Hearts(request.Guest)));
            return scene;
        }

        // ── 축제 결과(08 4-5-1): 축제 그림 위에 결과 한 줄과 금·은 트로피 ──

        VisualElement FestivalScene(FestivalJudged judged)
        {
            var scene = Ui.Box("fill", "scene-dusk");
            var cgByStage = S.Defs.Balance.Festival.Cg;
            var cg = cgByStage != null && cgByStage.TryGetValue(S.Ctx.State.Calendar.AgeStage, out var cgName) ? Art(cgName) : null;   // 단계에 맞는 축제 그림
            if (cg != null)
            {
                var bg = Place(Ui.Box(), 0, 0, 1920, 1080);
                bg.style.backgroundImage = RetroLook.Of(cg);
                scene.Add(bg);
            }
            // 카드는 화면 아래쪽(그림 속 인물을 가리지 않게), 트로피는 카드 안 왼쪽, 리본은 카드 위 가운데(2026-12-01 화면 점검)
            var card = Place(Ui.Box("card", "card-main"), 460, 760, 1000, 250);
            card.Add(Place(Ui.Ribbon("가을 축제"), 340, -34, 320, 60));
            var trophy = TrophyFor(judged.GradeId);
            if (trophy != null) card.Add(Picture(Place(Ui.Box(), 40, 40, 170, 170), trophy));
            float textLeft = trophy != null ? 230 : 40;
            card.Add(Place(Ui.Text(FestivalSystem.Describe(S.Defs, judged), "text-head"), textLeft, 60, 960 - textLeft - 20, 110));
            card.Add(Place(Ui.GoButton("다음", () => { S.ContinueStory(); Refresh(); }), 760, 160, 200, 70));
            scene.Add(card);
            return scene;
        }

        // 그 상의 효과가 켜는 플래그로 보이는 장식표의 트로피 그림(없으면 null). 금·은상만 트로피가 있다.
        UnityEngine.Texture2D TrophyFor(string gradeId)
        {
            var grade = S.Defs.Balance.Festival.Grades.FirstOrDefault(g => g.Id == gradeId);
            if (grade == null || string.IsNullOrEmpty(grade.Effects)) return null;
            var decor = S.Defs.Decor.FirstOrDefault(d => d.Kind == "trophy" && d.Condition.StartsWith("flag:")
                                                        && grade.Effects.Contains(d.Condition));
            return decor != null ? Art(decor.Image) : null;
        }

        // 장면 그림(04 204): 나이대를 뺀 이름이면 지금 나이대를 붙인 그림부터, 없으면 적힌 이름 그대로
        UnityEngine.Texture2D SceneArt(string cg) =>
            screen.Art == null ? null
                : CharacterArt.SceneNames(cg, S.Ctx.State.Calendar.AgeStage).Select(Art).FirstOrDefault(t => t != null);

        // ── 이벤트 대화(시안 09): 인물 둘 + 대화창 + 선택지. 선택지가 없으면 ‘다음’ ──

        VisualElement EventScene(EventDef ev, ChoicePrompt prompt)
        {
            var scene = Ui.Box("fill");
            scene.AddToClassList("scene-dusk");   // 저녁 벽지 바탕(UI 테마 2차)
            scene.Add(Backdrop("dusk"));   // 흐린 가게 + 저녁 덮개(이벤트 배경 그림이 생기면 그것으로)
            if (ev == null) return scene;
            var hud = Place(Ui.Box("hud"), 30, 27, 1860, 60);
            hud.Add(Pill(KindName(ev.Kind), "pill-on"));
            var title = Ui.Text(EventTitle(ev), "text-head");
            Light(title);
            hud.Add(title);
            hud.Add(Ui.Box("spacer"));
            if (prompt == null) hud.Add(Ui.PillButton("결과만 보기", () => { S.ResultsOnly = true; S.ContinueStory(); Refresh(); }));
            scene.Add(hud);

            // 장면 그림(이벤트표 cg, 08 4-6·04 202)이 들어 있으면 화면 전체 바탕으로 깔고 인물은 세우지 않는다(그림 속에 있음).
            // 없으면 딸은 왼쪽에 크게(대화창이 다리를 가림), 손님은 오른쪽. 선택지는 딸 얼굴을 가리지 않게 오른쪽에서 대화창 위로 쌓는다.
            var cg = SceneArt(ev.Cg);
            if (cg != null)
            {
                var picture = Place(Ui.Box(), 0, 0, 1920, 1080);
                picture.style.backgroundImage = RetroLook.Of(cg);
                picture.pickingMode = PickingMode.Ignore;
                scene.Insert(scene.IndexOf(hud), picture);
            }
            else
            {
                scene.Add(DaughterStage(560, null, ev.Outfit));   // 장면 옷(설빔·생일 옷 등, 이벤트표 outfit)
                if (ev.Speaker != null) scene.Add(GuestArt(ev.Speaker, 1140, 135, 420, 660, ev.SpeakerFace));   // 장면의 손님 표정(비우면 normal)
                if (!string.IsNullOrEmpty(ev.Cg)) scene.Add(DevNote($"[CG: {ev.Cg}]", 36, 100, 600));   // 그림이 아직 안 들어옴
            }

            // 장면 그림이 있으면 그림 가운데(인물)를 덜 가리게 오른쪽으로 좁혀서(04 250)
            if (prompt != null) scene.Add(cg != null ? ChoicesAbove(prompt, 1120, 760, 820) : ChoicesAbove(prompt, 820, 1000, 820));
            var lines = prompt?.Lines ?? ev.Lines;
            var box = Dialogue(ev.Speaker, lines, ev.Speaker != null ? Hearts(ev.Speaker) : null);
            if (prompt == null)
                box.Add(Place(Ui.GoButton("다음", () => { S.ContinueStory(); Refresh(); }), 1560, 110, 200, 70));
            scene.Add(box);
            return scene;
        }

        // 선택지 묶음을 대화창 바로 위(bottom)에 붙여 쌓는다. 선택지 수가 달라도 대화창과의 간격이 같다.
        VisualElement ChoicesAbove(ChoicePrompt prompt, float left, float width, float bottom)
        {
            var list = Choices(prompt);
            list.style.position = Position.Absolute;
            list.style.left = left;
            list.style.width = width;
            list.style.bottom = 1080 - bottom;
            return list;
        }

        static string KindName(string kind) =>
            kind == "guest" ? "손님 이야기" : kind == "seasonal" ? "계절 행사" : kind == "growth" ? "성장통"
            : kind == "daily" ? "일상" : kind == "age" ? "자라는 날" : kind == "role" ? "새 역할" : kind;

        // 손님 에피소드면 ‘손님 · n화’
        string EventTitle(EventDef ev)
        {
            foreach (var guest in S.Defs.Guests)
                foreach (var pair in guest.Episodes)
                    if (pair.Value == ev.Id) return $"{guest.Name} · {pair.Key}화";
            return "";
        }

        string Hearts(string guestId)
        {
            int max = S.Defs.Balance.Guest.IntimacyThresholds.Count - 1;
            int level = Progress.IntimacyLevel(S.Ctx, guestId);
            return new string('♥', level) + new string('♡', System.Math.Max(0, max - level));
        }

        readonly DialoguePlayer dialogue = new DialoguePlayer();

        VisualElement Dialogue(string speaker, System.Collections.Generic.List<string> lines, string hearts)
        {
            var box = Place(Ui.Box("dialog-box", "col"), 60, 840, 1800, 200);
            // 말하는 손님이 없으면(이벤트 speaker 없음) 서술 문장이라 이름표를 달지 않는다(2026-11-14 확정, docs/08-ui.md 9-4).
            // 서술 안의 딸 말은 따옴표로 쓴다.
            if (speaker != null)
            {
                var head = Ui.Box("row");
                head.Add(Ui.Box("name-chip").With(Ui.Text(S.GuestName(speaker))));
                if (hearts != null)
                {
                    var h = Ui.Text("  " + hearts, "text-sub");
                    h.style.color = new StyleColor(new UnityEngine.Color32(0xE0, 0xA0, 0x4A, 0xFF));
                    head.Add(h);
                }
                box.Add(head);
            }
            else box.AddToClassList("dialog-narration");
            // 대사는 한 자씩 나오고, 대화창을 누르면 다 보인다(DialoguePlayer, 08 대화창)
            string full = string.Join("\n", lines.Select(S.Text));
            dialogue.CharsPerSecond = S.Defs.Balance.Presentation.TextSpeed;   // [조정값] presentation.textSpeed
            var label = Ui.Text(dialogue.Visible(full, UnityEngine.Time.realtimeSinceStartupAsDouble), "font-read");   // 대사는 읽는 글 글꼴(04 242)
            box.Add(label);
            if (!dialogue.IsDone(full))
                label.schedule.Execute(() => label.text = dialogue.Visible(full, UnityEngine.Time.realtimeSinceStartupAsDouble))
                    .Every(30).Until(() => dialogue.IsDone(full));
            box.RegisterCallback<ClickEvent>(_ => { dialogue.Complete(full); label.text = full; });
            return box;
        }

        // 선택지: 고를 수 없는 것은 회색. 오른쪽에 능력치 이름 + 충족·부족, ‘숫자 자세히’면 필요한 값도
        VisualElement Choices(ChoicePrompt prompt)
        {
            var list = Ui.Box("col");
            for (int i = 0; i < prompt.Options.Count; i++)
            {
                var option = prompt.Options[i];
                int index = i;
                var button = Ui.ChoiceButton(S.Text(option.Text), () => { S.Answer(index); Refresh(); });
                string chip = ChoiceChip(option);
                if (chip != null)
                {
                    var tag = Ui.Box("pill", option.Available ? "pill-light" : "pill").With(Ui.Text(chip));
                    tag.style.position = Position.Absolute;
                    tag.style.right = 14;
                    tag.style.top = 12;
                    tag.style.height = 52;
                    button.Add(tag);
                }
                if (!option.Available) button.SetEnabled(false);
                list.Add(button);
            }
            return list;
        }

        string ChoiceChip(ChoiceOption option)
        {
            if (option.Tag == null || option.Tag == "glad") return null;   // 반가운 대답은 표정으로만
            string name = S.StatName(option.Tag);
            string state = option.Available ? "충족" : "부족";
            if (!S.ShowNumbers) return $"{name} {state}";
            var need = Regex.Match(option.Condition ?? "", $@"stat:{option.Tag}>=(\d+)");
            return need.Success ? $"{name} {need.Groups[1].Value} {state}" : $"{name} {state}";
        }

        // 손님 전신 위에 표정 조각을 같은 크기로 겹친다(장면 표정은 이벤트표 speakerFace, 그 밖은 normal)
        void AddGuestFace(VisualElement box, string guestId, string face = "normal")
        {
            var picture = screen.Art != null ? screen.Art.GuestFace(guestId, face) : null;
            if (picture == null) return;
            var layer = Ui.Box("daughter-art", "fill");
            layer.style.position = Position.Absolute;
            layer.style.left = 0;
            layer.style.top = 0;
            layer.style.right = 0;
            layer.style.bottom = 0;
            layer.style.backgroundImage = RetroLook.Of(picture);
            layer.pickingMode = PickingMode.Ignore;
            box.Add(layer);
        }

        VisualElement GuestArt(string guestId, float left, float top, float width, float height, string face = null)
        {
            var picture = screen.Art != null ? screen.Art.Guest(guestId) : null;
            var box = Place(Ui.Box(picture != null ? "daughter-art" : "art-spot"), left, top, width, height);
            if (picture != null) box.style.backgroundImage = RetroLook.Of(picture);
            else box.Add(Ui.Text($"{S.GuestName(guestId)} — 크게", "text-head", "text-center"));
            AddGuestFace(box, guestId, string.IsNullOrEmpty(face) ? "normal" : face);
            return box;
        }
    }
}
