using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Rules;
using MysteryShop.State;
using UnityEngine;
using UnityEngine.UIElements;

// 회차 바깥 화면: 타이틀(시안 01), 새 게임 3단계(02), 저장·불러오기(15), 진로 상담(13), 회고 6단계(4-12), 기록실(14).
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        int newGameStep;                         // 0 = 타이틀, 1 = 나, 2 = 딸, 3 = 확인
        NewGameSetup setup = new NewGameSetup();
        string slotPick;                         // 저장 화면에서 고른 칸
        string slotMemo = "";
        string careerPick;                       // 진로 상담에서 미리 보는 엔딩
        bool showClosedEndings;
        int retroStep;
        string archiveTab = "endings";
        string archivePick;
        int archiveRun = -1;   // 키운 기록에서 고른 회차(-1 = 지금 이야기, 그 밖은 RunRecords 순번)

        void ResetOuter()
        {
            newGameStep = 0;
            slotPick = null;
            slotMemo = "";
            careerPick = null;
            showClosedEndings = false;
            retroStep = 0;
            archivePick = null;
        }

        static readonly string[] SeasonIds = { "spring", "summer", "autumn", "winter" };

        // ── 타이틀 ──

        VisualElement TitleScreen()
        {
            if (newGameStep > 0) return NewGameScreen();
            var scene = Ui.Box("fill", "scene-title");   // 짙은 밤색 + 가장자리 어둡게(레퍼런스 타이틀, docs/08-ui.md 5-1-2)
            scene.Add(Sparkles());
            var left = Place(Ui.Box("col"), 108, 140, 600, 900);
            left.Add(Light(Ui.Text("현 대 판 타 지  ·  힐 링 육 성", "text-sub")));
            var name = Light(Ui.Text("신비한\n가게의 집", "font-title"));
            name.style.fontSize = 96;
            name.style.marginTop = 10;
            left.Add(name);
            left.Add(Light(Ui.Text("해거름 상회에서 딸과 함께 보내는 아홉 해", "text-sub")));

            var latest = S.LatestSlot();
            var buttons = Ui.Box("col");
            buttons.style.marginTop = 50;
            var cont = TitleButton("이어하기", latest != null ? $"{latest.ChildName} · {latest.Turn}/{S.Defs.Balance.Prototype.Turns}" : "", () => S.Continue());
            cont.AddToClassList("pill-on");
            cont.SetEnabled(latest != null);
            buttons.Add(cont);
            buttons.Add(TitleButton("새로 시작", "", () => { setup = new NewGameSetup(); newGameStep = 1; Refresh(); }));
            buttons.Add(TitleButton("불러오기", "", () => S.OpenSlots(false)));
            buttons.Add(TitleButton("기록실", $"엔딩 {S.Meta.EndingGallery.Count} / {S.Defs.Endings.Count}", () => { S.Page = Page.Gallery; }));
            // 설정 항목은 메뉴에 늘어놓지 않고 ‘설정’ 하나로(게임 안과 같은 설정 창, 04 243)
            var row = Ui.Box("row");
            row.Add(TitleButton("설정", "", () => Open(Window.Settings)));
            row.Add(TitleButton("끝내기", "", Application.Quit));
            buttons.Add(row);
            left.Add(buttons);
            if (S.Notice != "") left.Add(Light(Ui.Text(S.Notice, "text-sub")));
            scene.Add(left);
            // 키 아트: 나무 틀 액자 안에 타이틀 그림. 켤 때마다 title.arts 중 하나(04 236), 없으면 cg_title(2026-12-09), 그것도 없으면 글자 자리.
            // 돌려쓰는 그림은 화면 전체(16:9)로 그려서, 로비 개편 전까지는 액자를 채우게 가운데를 자른다(04 238)
            var rotating = Art(S.TitleArt);
            var keyArt = rotating ?? Art("cg_title");
            if (keyArt != null)
            {
                var frame = Place(Ui.Box("board", "key-art", "card-main"), 780, 90, 1050, 900);
                var picture = Picture(Place(Ui.Box(), 22, 22, 1006, 856), keyArt);
                if (rotating != null) picture.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                frame.Add(picture);
                scene.Add(frame);
            }
            else
                scene.Add(Place(Ui.Box("board", "col", "key-art", "card-main").With(
                    Ui.Text("키 아트 — 해거름 상회 외관 · 저녁 노을", "text-head", "text-center"),
                    Ui.Text("가게 앞에 선 딸(유년기) + 등불 아래 요괴 손님 실루엣", "text-sub", "text-soft", "text-center")), 780, 90, 1050, 900));
            if (window == Window.Settings) scene.Add(SettingsWindow());
            return scene;
        }

        // 타이틀의 반짝이는 점(코드): 금빛 점 몇 개가 천천히 깜빡인다
        VisualElement Sparkles()
        {
            var layer = Ui.Box("fill");
            layer.pickingMode = PickingMode.Ignore;
            var random = new System.Random(7);
            var dots = new System.Collections.Generic.List<(VisualElement e, float phase)>();
            // 제목·메뉴 칸(왼쪽)과 그림 액자(오른쪽)를 피해 그 사이와 가장자리에만 놓는다(04 244)
            var keepOut = new[] { new Rect(90, 120, 640, 940), new Rect(764, 74, 1082, 932) };
            for (int i = 0; i < 16; i++)
            {
                float size = 6 + (float)random.NextDouble() * 8;
                Vector2 at;
                do at = new Vector2((float)random.NextDouble() * 1880, (float)random.NextDouble() * 1040);
                while (keepOut.Any(r => r.Overlaps(new Rect(at.x, at.y, size, size))));
                var dot = Place(Ui.Box("sparkle"), at.x, at.y, size, size);
                dot.Round(size / 2);
                dot.pickingMode = PickingMode.Ignore;
                layer.Add(dot);
                dots.Add((dot, (float)random.NextDouble() * 6f));
            }
            if (S != null && S.ReduceMotion)   // 움직임 줄이기(08 5-4): 깜빡이지 않고 멈춘 채로
            {
                foreach (var (e, _) in dots) e.style.opacity = 0.6f;
                return layer;
            }
            float start = Time.unscaledTime;
            layer.schedule.Execute(() =>
            {
                float t = Time.unscaledTime - start;
                foreach (var (e, phase) in dots) e.style.opacity = 0.25f + 0.75f * (0.5f + 0.5f * Mathf.Sin(t * 1.3f + phase));
            }).Every(60);
            return layer;
        }

        static T Light<T>(T e) where T : VisualElement
        {
            e.style.color = new StyleColor(new Color32(0xFF, 0xFA, 0xF1, 0xFF));
            return e;
        }

        Button TitleButton(string label, string note, System.Action click)
        {
            var button = Ui.PillButton(label, click);
            button.style.height = 64;          // 2026-11-14 줄이 6개일 때 72에서 줄임. 지금은 5줄(04 243)
            button.style.marginBottom = 12;
            button.style.marginLeft = 0;
            button.style.marginRight = 12;
            var text = Ui.ArtLabel(button);
            text.style.unityTextAlign = TextAnchor.MiddleLeft;
            text.style.fontSize = 32;
            if (note != "")
            {
                var n = Ui.Text(note, "text-sub", "title-note");   // 종이 알약 위라 진한 글자(시안 C)
                n.style.position = Position.Absolute;
                n.style.right = 24;
                n.style.top = 20;
                button.Add(n);
            }
            return button;
        }

        // 시작 성향 고르기: 고르지 않음 + 축마다 양 끝(balance.json tendency.axes의 이름)
        (string id, string label)[] StartTendencies()
        {
            var list = new System.Collections.Generic.List<(string, string)> { ("", "고르지 않음") };
            foreach (var axis in S.Defs.Balance.Tendency.Axes)
            {
                list.Add((axis.Id + "+", axis.High));
                list.Add((axis.Id + "-", axis.Low));
            }
            return list.ToArray();
        }

        // ── 새 게임 3단계: 나 → 딸 → 확인 ──

        VisualElement NewGameScreen()
        {
            var scene = Ui.Box("fill");
            scene.AddToClassList("scene-paper");   // 벽지 무늬 바탕(UI 테마 2차)
            scene.Add(Backdrop());   // 흐린 가게 위에 창(docs/08-ui.md 5-1-2)
            scene.Add(Place(Ui.Ribbon("새로 시작"), 60, 46, 300, 60));   // 화면 제목 = 리본(시안 C 전 화면)
            // 2회차부터 ‘시작 혜택’ 단계가 딸 다음에 들어간다(규칙 11)
            bool perkStep = PerkSystem.HasStep(S.Meta);
            int lastStep = perkStep ? 4 : 3;
            var stepLabels = perkStep ? new[] { (1, "나"), (2, "딸"), (3, "혜택"), (4, "확인") } : new[] { (1, "나"), (2, "딸"), (3, "확인") };
            var steps = Place(Ui.Box("hud"), perkStep ? 1150 : 1300, 55, perkStep ? 710 : 560, 60);
            foreach (var (n, label) in stepLabels)
                steps.Add(Pill($"{n}  {label}", newGameStep == n ? "pill-on" : "pill-light"));
            scene.Add(steps);

            var form = Place(Ui.Box("card", "col", "card-main"), 72, 150, 840, 780);   // 원목 틀은 이 판 하나(08 5-0-2)
            if (newGameStep <= 2) form.style.height = StyleKeyword.Auto;   // 나·딸 단계는 내용만큼(04 251)
            if (newGameStep == 1)
            {
                form.Add(Ui.Heading("나 — 해거름 상회의 주인"));
                form.Add(Spaced(Ui.Text("성별 (딸이 부르는 호칭이 바뀝니다)", "text-soft", "text-sub")));
                form.Add(ChoiceRow(new[] { ("mom", "엄마"), ("dad", "아빠") }, setup.Parent, v => setup.Parent = v));
                form.Add(Spaced(Ui.Text("내 이름 (손님들이 부르는 이름)", "text-soft", "text-sub")));
                form.Add(Field(setup.ParentName, v => setup.ParentName = v));
                form.Add(Spaced(Ui.Text("내 생일 계절 (딸이 생일을 챙겨 줘요)", "text-soft", "text-sub")));
                form.Add(SeasonRow(setup.ParentBirthSeason ?? S.Defs.Balance.Prototype.Seasons[2], v => setup.ParentBirthSeason = v));
            }
            else if (newGameStep == 2)
            {
                form.Add(Ui.Heading("딸"));
                form.Add(Spaced(Ui.Text("이름", "text-soft", "text-sub")));
                form.Add(Field(setup.ChildName, v => setup.ChildName = v));
                form.Add(Spaced(Ui.Text("생일 계절 (생일마다 가족 앨범에 한 장)", "text-soft", "text-sub")));
                form.Add(SeasonRow(setup.ChildBirthSeason ?? S.Defs.Balance.Prototype.Seasons[1], v => setup.ChildBirthSeason = v));
                form.Add(Spaced(Ui.Text("시작 성향 (고른 쪽으로 조금 기울어서 시작해요)", "text-soft", "text-sub")));
                form.Add(ChoiceRow(StartTendencies(), setup.StartTendency ?? "", v => setup.StartTendency = v));
            }
            else if (perkStep && newGameStep == 3)
            {
                // 시작 혜택: 추억 포인트 안에서 켜고 끈다. 잠긴 혜택은 힌트만(규칙 11)
                setup.Perks ??= new List<string>();
                int left = PerkSystem.Remaining(S.Defs, S.Meta, setup.Perks);
                form.Add(Ui.Heading("시작 혜택"));
                form.Add(Spaced(Ui.Text($"추억 포인트  남은 {left} / 모은 {S.Meta.MemoryPoints}  (엔딩을 볼 때마다 쌓여요. 새로 시작할 때마다 다시 골라요)", "text-soft", "text-sub")));
                foreach (var option in PerkSystem.Options(S.Defs, S.Meta, S.ShowNumbers))
                {
                    var perk = option.Perk;
                    bool on = setup.Perks.Contains(perk.Id);
                    string label = option.Open
                        ? $"{(on ? "● " : "○ ")}{perk.Name} · {perk.Cost}포인트"
                        : $"(잠김) {perk.Name} · {perk.Cost}포인트";
                    var button = Ui.PlainButton(label, () =>
                    {
                        if (setup.Perks.Contains(perk.Id)) setup.Perks.Remove(perk.Id);
                        else setup.Perks.Add(perk.Id);
                        Refresh();
                    });
                    button.SetEnabled(option.Open && (on || perk.Cost <= left));
                    form.Add(Spaced(button));
                    form.Add(Ui.Text(option.Open ? perk.Description : option.Hint, "text-soft", "text-small"));
                }
            }
            else
            {
                form.Add(Ui.Heading("확인"));
                form.Add(Spaced(Ui.Text($"나: {(setup.Parent == "dad" ? "아빠" : "엄마")} {setup.ParentName} · 생일 {SeasonOf(setup.ParentBirthSeason, 2)}", "text-sub")));
                form.Add(Spaced(Ui.Text($"딸: {(string.IsNullOrWhiteSpace(setup.ChildName) ? "하루" : setup.ChildName)} · 생일 {SeasonOf(setup.ChildBirthSeason, 1)} · 시작 성향 {StartTendencies().FirstOrDefault(t => t.id == (setup.StartTendency ?? "")).label}", "text-sub")));
                var skip = Ui.PlainButton($"이사 후 1년 건너뛰기   {(setup.SkipFirstYear ? "켜짐" : "꺼짐")}", () => { setup.SkipFirstYear = !setup.SkipFirstYear; Refresh(); });
                skip.SetEnabled(S.CanSkipYear);
                form.Add(Spaced(skip));
                form.Add(Ui.Text(S.CanSkipYear ? "첫해 4계절을 기본 일정으로 자동 진행해요" : "엔딩을 하나 본 뒤(2회차부터) 고를 수 있어요", "text-soft", "text-small"));
                if (perkStep)
                {
                    var chosen = PerkSystem.Choose(S.Defs, S.Meta, setup.Perks);
                    form.Add(Spaced(Ui.Text("시작 혜택: " + (chosen.Count > 0 ? PerkSystem.Names(S.Defs, chosen) : "없음"), "text-sub")));
                }
            }
            scene.Add(form);

            var preview = Place(Ui.Box("card", "col"), 948, 150, 900, 780);
            preview.Add(Ui.Heading("미리 보기"));
            var row = Spaced(Ui.Box("row"));
            // 시작 계절의 유년기 평상복 그림이 있으면 그것을, 없으면 자리 표시(회차 전이라 AppearanceResolver 대신 이름으로 찾음)
            var startPicture = Art($"daughter_child_stand_casual_{S.Defs.Balance.Prototype.Seasons.FirstOrDefault()}") ?? Art("daughter_child_stand_casual");
            // 2026-12-09: 판 높이에 맞게 키우고, 그림 위의 빈 곳을 잘라 사람이 칸을 채우게
            var art = startPicture != null
                ? FigurePicture(Ui.Box(), startPicture, "child")
                : Ui.Box("art-spot").With(Ui.Text("딸 스탠딩\n9세 · 평상복", "text-soft", "text-center"));
            art.style.position = Position.Relative;
            art.style.width = 330;
            art.style.height = 600;
            art.style.marginRight = 24;
            row.Add(art);
            string parentWord = setup.Parent == "dad" ? "아빠" : "엄마";
            row.Add(Ui.Box("col", "grow").With(
                Ui.Box("speech").With(Ui.Text($"{(string.IsNullOrWhiteSpace(setup.ChildName) ? "하루" : setup.ChildName)}\n{parentWord}, 오늘부터 여기가 우리 집이야?")),
                Spaced(Ui.Text($"시작 시점 · 1년차 봄, 딸 {S.Defs.Balance.Prototype.StartAge}세\n게임 길이 · {S.Defs.Balance.Prototype.Turns}계절\n시작 자금 · {S.Defs.Balance.Economy.StartMoney}", "text-sub"))));
            preview.Add(row);
            scene.Add(preview);

            scene.Add(Place(Ui.PlainButton(newGameStep == 1 ? "타이틀로" : "이전", () => { newGameStep--; Refresh(); }), 1260, 966, 240, 84));
            string next = newGameStep == 1 ? "다음 · 딸 정하기"
                : newGameStep == lastStep ? "시작하기"
                : newGameStep == 2 && perkStep ? "다음 · 시작 혜택"
                : "다음 · 확인";
            scene.Add(Place(Ui.GoButton(next, () =>
            {
                if (newGameStep < lastStep) { newGameStep++; Refresh(); return; }
                newGameStep = 0;
                S.NewGame(setup, (uint)System.Environment.TickCount);
            }), 1520, 966, 330, 84));
            return scene;
        }

        string SeasonOf(string season, int fallback) => GameScreen.SeasonName(season ?? S.Defs.Balance.Prototype.Seasons[fallback]);

        VisualElement ChoiceRow((string id, string label)[] options, string current, System.Action<string> set)
        {
            var row = Ui.Box("row");
            row.style.marginTop = 8;
            foreach (var (id, label) in options)
            {
                var b = Ui.PlainButton(label, () => { set(id); Refresh(); }, "grow");
                b.style.marginRight = 10;
                if (current == id) b.AddToClassList("btn-on");
                row.Add(b);
            }
            return row;
        }

        VisualElement SeasonRow(string current, System.Action<string> set) =>
            ChoiceRow(SeasonIds.Select(s => (s, GameScreen.SeasonName(s))).ToArray(), current, set);

        static TextField Field(string value, System.Action<string> set)
        {
            var field = new TextField { value = value ?? "", maxLength = 8 };
            field.style.marginTop = 8;
            field.style.fontSize = 30;
            field.RegisterValueChangedCallback(e => set(e.newValue));
            return field;
        }

        // ── 저장·불러오기(시안 15) ──

        VisualElement SlotsScreen()
        {
            bool saving = S.SlotsForSave;
            var scene = Ui.Box("fill");
            scene.AddToClassList("scene-paper");   // 벽지 무늬 바탕(UI 테마 2차)
            scene.Add(Backdrop());   // 흐린 가게 위에 창(docs/08-ui.md 5-1-2)
            var hud = Place(Ui.Box("hud"), 48, 33, 1824, 66);
            var title = Ui.Ribbon("저장 · 불러오기");   // 화면 제목 = 리본(시안 C 전 화면)
            title.style.marginRight = 24;
            hud.Add(title);
            var saveTab = Ui.PillButton("저장", () => { S.SlotsForSave = true; Refresh(); });
            if (saving) saveTab.AddToClassList("pill-on");
            saveTab.SetEnabled(S.Game != null && S.Game.Phase != TurnPhase.Finished);
            hud.Add(saveTab);
            var loadTab = Ui.PillButton("불러오기", () => { S.SlotsForSave = false; Refresh(); });
            if (!saving) loadTab.AddToClassList("pill-on");
            hud.Add(loadTab);
            hud.Add(Ui.Box("spacer"));
            hud.Add(Ui.PillButton("닫기", () => S.CloseSlots()));
            scene.Add(hud);

            var list = Place(new ScrollView(ScrollViewMode.Vertical), 48, 120, 1230, 930);
            list.Add(Ui.Box("section-tag").With(Ui.Text("자동 저장 (덮어쓰기 불가 · 불러오기만)", "text-sub")));   // 흐린 바탕 위라 종이 띠에 얹음
            var slots = S.Slots();
            foreach (var slot in slots.Where(x => !x.Slot.StartsWith("manual"))) list.Add(SlotCard(slot, saving));
            list.Add(Spaced(Ui.Box("section-tag").With(Ui.Text("직접 저장", "text-sub"))));
            foreach (var slot in slots.Where(x => x.Slot.StartsWith("manual"))) list.Add(SlotCard(slot, saving));
            scene.Add(list);

            var side = Place(Ui.Box("card", "col"), 1308, 120, 564, 560);
            side.Add(Ui.Heading("저장 규칙"));
            side.Add(Spaced(Ui.Text($"· 계절이 시작될 때마다 자동 저장\n· 진로 상담 직전에 ‘엔딩 직전 저장’을 따로 만들어요\n· 직접 저장은 메인 화면에서 언제든 ({S.Defs.Balance.Save.ManualSlots}칸)\n· 하루가 진행되는 중에는 저장할 수 없어요", "text-sub")));
            var pick = slots.FirstOrDefault(x => x.Slot == slotPick);
            if (pick != null)
            {
                bool manual = pick.Slot.StartsWith("manual");
                if (saving && manual)
                {
                    side.Add(Spaced(Ui.Text($"{SlotName(pick.Slot)}에 메모 달기", "text-soft", "text-sub")));
                    side.Add(Field(slotMemo, v => slotMemo = v));
                    var row = Spaced(Ui.Box("row"));
                    var erase = Ui.PlainButton("지우기", () => { S.DeleteSlot(pick.Slot); Refresh(); }, "grow");
                    erase.SetEnabled(pick.Exists);
                    row.Add(erase);
                    var write = Ui.GoButton(pick.Exists ? "여기에 덮어쓰기" : "여기에 저장", () =>
                    {
                        S.SaveManual(int.Parse(pick.Slot.Substring("manual".Length)), slotMemo);   // 실패 이유는 S.Notice로 보인다
                        Refresh();
                    }, "grow");
                    write.style.marginLeft = 12;
                    row.Add(write);
                    side.Add(row);
                }
                else if (!saving)
                {
                    var load = Ui.GoButton("이 칸 불러오기", () => S.Load(pick.Slot));
                    load.SetEnabled(pick.Exists);
                    side.Add(Spaced(load));
                }
            }
            if (S.Notice != "") side.Add(Spaced(Ui.Text(S.Notice, "text-sub", "text-accent")));
            scene.Add(side);
            return scene;
        }

        // 저장 칸 썸네일(파일 시각이 바뀌면 다시 읽음)
        readonly System.Collections.Generic.Dictionary<string, (System.DateTime at, Texture2D picture)> thumbs =
            new System.Collections.Generic.Dictionary<string, (System.DateTime, Texture2D)>();

        Texture2D Thumbnail(string slot)
        {
            string path = S.ThumbnailPath(slot);
            if (!System.IO.File.Exists(path)) return null;
            var at = System.IO.File.GetLastWriteTimeUtc(path);
            if (thumbs.TryGetValue(path, out var cached) && cached.at == at) return cached.picture;
            if (cached.picture != null) Destroy(cached.picture);
            var picture = new Texture2D(2, 2);
            if (!picture.LoadImage(System.IO.File.ReadAllBytes(path)))
            {
                Destroy(picture);   // 깨진 그림이면 만든 것을 버린다(그릴 때마다 한 장씩 새지 않게)
                thumbs.Remove(path);
                return null;
            }
            thumbs[path] = (at, picture);
            return picture;
        }

        static string SlotName(string slot) =>
            slot == SaveStore.AutoSlot ? "자동" : slot == SaveStore.EndingSlot ? "엔딩 직전" : $"{slot.Substring("manual".Length)}번";

        VisualElement SlotCard(SlotInfo slot, bool saving)
        {
            var card = Ui.CardButton(() => { slotPick = slot.Slot; slotMemo = slot.Memo ?? ""; Refresh(); }, slotPick == slot.Slot, null, "card-wide");
            card.style.height = 110;
            var picture = slot.Exists ? Thumbnail(slot.Slot) : null;
            var thumb = Ui.Box("art-spot");
            if (picture != null) thumb.style.backgroundImage = RetroLook.Of(picture);
            else thumb.Add(Ui.Text(slot.Exists ? "메인 화면 축소" : "빈칸", "text-soft", "text-small", "text-center"));
            thumb.style.position = Position.Relative;
            thumb.style.width = 180;
            thumb.style.height = 90;
            thumb.style.marginRight = 24;
            card.Add(thumb);
            var text = Ui.Box("col", "grow");
            if (slot.Exists)
            {
                int seasons = S.Defs.Balance.Prototype.Seasons.Count;
                int turn = System.Math.Min(slot.Turn, S.Defs.Balance.Prototype.Turns);
                text.Add(Ui.Text($"{SlotName(slot.Slot)} · {(turn - 1) / seasons + 1}년차 {GameScreen.SeasonName(slot.Season)} · {turn}/{S.Defs.Balance.Prototype.Turns}", "text-head"));
                text.Add(Ui.Text($"{slot.ChildName} {slot.Age}세 · 돈 {slot.Money}{(string.IsNullOrEmpty(slot.Memo) ? "" : $" · 메모: {slot.Memo}")}", "text-soft", "text-sub"));
            }
            else text.Add(Ui.Text($"{SlotName(slot.Slot)} · 비어 있음", "text-head"));
            card.Add(text);
            card.Add(Ui.Text(slot.SavedAt ?? "", "text-soft", "text-small"));
            bool usable = saving ? slot.Slot.StartsWith("manual") : slot.Exists;
            card.SetEnabled(usable);
            return card;
        }

        // ── 진로 상담(시안 13): 고른 엔딩 CG를 화면 전체로 미리 보고 아래 썸네일로 고른다 ──

        VisualElement CareerScreen()
        {
            var ctx = S.Ctx;
            var options = S.EndingOptions();
            var open = options.Where(o => o.Open).ToList();
            var pick = open.FirstOrDefault(o => o.Id == careerPick) ?? open.FirstOrDefault(o => o.ChildWish) ?? open.FirstOrDefault();
            var ending = pick != null ? S.Defs.Endings.First(e => e.Id == pick.Id) : null;

            var scene = Ui.Box("fill");
            scene.style.backgroundColor = new StyleColor(new Color32(0x5E, 0x4A, 0x5C, 0xFF));
            var endingArt = Art(ending?.Cg);   // 고른 엔딩의 그림을 화면 전체에(08 4-8, 2026-12-09 그림 연결)
            if (endingArt != null)
            {
                var back = Place(Ui.Box("backdrop-picture"), 0, 0, 1920, 1080);
                back.style.backgroundImage = RetroLook.Of(endingArt);
                back.pickingMode = PickingMode.Ignore;
                scene.Add(back);
            }
            else scene.Add(Place(Ui.Box("art-spot").With(Light(Ui.Text($"고른 엔딩의 그림이 화면 전체에 미리 보임{Tail(ending?.Cg)}", "text-sub", "text-center"))), 0, 0, 1920, 1080));
            // 엔딩 그림 위의 제목·안내 글이 읽히게 위아래에 반투명 띠
            scene.Add(Place(Ui.Box("scrim"), 0, 0, 1920, 300));
            scene.Add(Place(Ui.Box("scrim"), 0, 850, 1920, 230));
            var hud = Place(Ui.Box("hud"), 30, 27, 1860, 60);
            var cal = ctx.State.Calendar;
            hud.Add(Pill($"진로 상담  ·  {GameScreen.SeasonName(cal.Season)} · 마지막 계절"));
            hud.Add(Ui.Box("spacer"));
            int closed = options.Count(o => !o.Open);
            hud.Add(Ui.PillButton($"못 연 엔딩 {closed}개 보기", () => { showClosedEndings = !showClosedEndings; Refresh(); }));
            scene.Add(hud);

            if (pick != null)
            {
                var head = Place(Ui.Box("col"), 60, 140, 1100, 300);
                if (pick.ChildWish) head.Add(Ui.Box("name-chip").With(Ui.Text("아이의 바람")));
                var name = Light(Ui.Text($"{pick.Name}  {GradeStars(pick.Grade)}", "text-big"));
                name.style.fontSize = 66;
                head.Add(name);
                var epilogue = EndingSystem.EpilogueFor(ending, pick.Grade);   // 등급에 맞는 엔딩 한 줄(규칙 9-2)
                head.Add(Light(Ui.Text((epilogue.FirstOrDefault() != null ? S.Text(epilogue[0]) : "") +
                                       (pick.InGallery ? "" : "  처음 보는 엔딩이에요."), "text-sub")));
                scene.Add(head);
                var say = Place(Ui.Box("dialog-box", "col"), 60, 630, 1140, 130);
                say.Add(Ui.Box("name-chip").With(Ui.Text(ctx.State.Profile.ChildName)));
                say.Add(Ui.Text(S.Text(pick.ChildWish ? "{parent}, 나는 이 길로 가 보고 싶어." : "이 길도 좋을 것 같아. {parent} 생각은 어때?")));
                scene.Add(say);
            }

            var thumbs = Place(Ui.Box("row"), 60, 870, 1300, 160);
            foreach (var o in open)
            {
                var t = Ui.CardButton(() => { careerPick = o.Id; Refresh(); }, pick != null && o.Id == pick.Id, null, "card-act");
                t.style.width = 225;
                t.style.height = 140;
                // 엔딩 그림을 작게(2026-12-09). 별·‘처음’은 종이 쪽지에 올려 그림 위에서도 읽히게
                var thumbArt = Ui.Box("card-art", "ending-thumb");
                var thumbPicture = Art(S.Defs.Endings.First(e => e.Id == o.Id).Cg);
                if (thumbPicture != null) thumbArt.style.backgroundImage = RetroLook.Of(thumbPicture);
                thumbArt.Add(Ui.Box("thumb-chip").With(Ui.Text((o.InGallery ? "" : "처음  ") + GradeStars(o.Grade))));
                t.Add(thumbArt);
                t.Add(Ui.Box("card-name").With(Ui.Text(o.Name)));
                thumbs.Add(t);
            }
            scene.Add(thumbs);
            scene.Add(Place(Light(Ui.Text("고르기 전 ‘엔딩 직전 저장’이 자동으로 만들어져요", "text-small")), 1440, 900, 450, 30));
            var go = Ui.GoButton("이 길로 정하기", () => { if (pick != null) { retroStep = 0; S.ChooseEnding(pick.Id); } });
            go.SetEnabled(pick != null);
            scene.Add(Place(go, 1590, 942, 300, 108));

            if (showClosedEndings)
            {
                // 못 연 엔딩(04 260): 이름은 굵게, 모자란 조건은 아래 작은 글씨로. 넓은 창에 두 칸
                var dialog = Ui.Box("card", "col", "dialog", "dialog-wide");
                dialog.Add(Ui.Box("row").With(Ui.Text("아직 열리지 않은 엔딩", "text-head", "grow"),
                    Ui.PlainButton("닫기", () => { showClosedEndings = false; Refresh(); }, "btn-small")));
                var closedList = Spaced(Ui.Box("row", "closed-list"));
                foreach (var o in options.Where(o => !o.Open))
                    closedList.Add(Ui.Box("col", "closed-item").With(
                        Ui.Text(o.Name, "text-head"),
                        Ui.Text(S.ShowNumbers ? o.HintNumbers : o.Hint, "text-small")));
                dialog.Add(closedList);   // ‘숫자 자세히’면 지금 값 / 필요 값
                scene.Add(Ui.Box("overlay").With(dialog));
            }
            return scene;
        }

        // ── 회고 6단계(규칙 9): 누르면 다음 ──

        static readonly string[] RetroSteps = { "엔딩", "가족 앨범", "손님 후일담", "떠나는 날", "딸의 편지", "마지막 말" };

        VisualElement RetrospectiveScreen()
        {
            var result = S.EndingResult;
            var scene = Ui.Box("fill");
            scene.style.backgroundColor = new StyleColor(new Color32(0x2F, 0x2B, 0x3A, 0xFF));
            if (result == null) return scene;
            // 뒤 그림(04 259): ①은 엔딩 그림을 따로 크게 보여 주므로 깔지 않는다. ④는 낮의 가게, ⑥은 고른 엔딩 그림, 나머지는 흐린 가게
            if (retroStep == 1) scene.Add(Ui.Box("fill", "album-page"));   // ② 앨범 속지(04 262)
            else if (retroStep > 0)
            {
                var backArt = retroStep == 5 ? Art(result.Cg) : retroStep == 3 ? Art("bg_shop_day") : null;
                if (backArt != null)
                {
                    var pic = Ui.Box("fill", "backdrop-picture");
                    pic.style.backgroundImage = RetroLook.Of(backArt);
                    pic.pickingMode = PickingMode.Ignore;
                    scene.Add(pic);
                }
                else scene.Add(Backdrop("dusk"));
                var veil = Ui.Box("fill", "retro-veil");
                veil.pickingMode = PickingMode.Ignore;
                scene.Add(veil);
            }
            var hud = Place(Ui.Box("hud"), 30, 27, 1860, 60);
            for (int i = 0; i < RetroSteps.Length; i++) hud.Add(Pill($"{i + 1} {RetroSteps[i]}", i == retroStep ? "pill-on" : "pill"));
            scene.Add(hud);

            var body = Place(Ui.Box("col"), 160, 140, 1600, 760);
            switch (retroStep)
            {
                case 0:
                    var resultArt = Art(result.Cg);
                    body.Add(resultArt != null ? Picture(Place(Ui.Box(), 0, 0, 1600, 640), resultArt)
                        : Place(Ui.Box("art-spot").With(Light(Ui.Text($"엔딩 그림{Tail(result.Cg)}", "text-head", "text-center"))), 0, 0, 1600, 640));
                    var n = Light(Ui.Text($"{result.Name}  {GradeStars(result.Grade)}", "text-big", "text-center"));
                    n.style.position = Position.Absolute;
                    n.style.top = 670;
                    n.style.width = 1600;
                    body.Add(n);
                    break;
                case 1:
                    var row = Ui.Box("row");
                    row.style.flexWrap = Wrap.Wrap;
                    row.style.justifyContent = Justify.Center;
                    body.style.justifyContent = Justify.Center;
                    for (int i = 0; i < result.Album.Count; i++)
                    {
                        // 앨범 속지 위에 조금씩 기울여 테이프로 붙인 사진(04 262)
                        var card = PhotoCard(result.Album[i], 240, true);
                        card.style.marginLeft = 16;
                        card.style.marginRight = 16;
                        card.style.marginBottom = 28;
                        card.style.rotate = new Rotate(i % 3 - 1);
                        row.Add(card);
                    }
                    if (result.Album.Count == 0) row.Add(Light(Ui.Text("앨범이 비어 있어요", "text-sub")));
                    body.Add(row);
                    break;
                case 2:
                    body.style.justifyContent = Justify.Center;
                    foreach (var a in result.Afterwords)
                    {
                        // 손님 그림 + 이름 + 후일담 한 줄(04 259)
                        var line = Spaced(Ui.Box("row", "retro-guest"));
                        var face = Ui.Box("retro-guest-art");
                        var guestArt = screen.Art != null ? screen.Art.Guest(a.GuestId) : null;
                        if (guestArt != null) face.style.backgroundImage = RetroLook.Of(guestArt);
                        line.Add(face);
                        line.Add(Ui.Box("col", "grow").With(
                            Light(Ui.Text(S.GuestName(a.GuestId), "text-head")),
                            Light(Ui.Text(a.Text, "font-read"))));
                        body.Add(line);
                    }
                    foreach (var line in result.Epilogue) body.Add(Spaced(Light(Ui.Text(line, "font-read"))));
                    break;
                case 3:
                    body.style.justifyContent = Justify.Center;
                    foreach (var line in result.Farewell) body.Add(Spaced(Light(Ui.Text(line, "text-head"))));
                    body.Add(Spaced(Light(Ui.Text("키 재기 기둥: " + string.Join(" → ", result.HeightMarks.Select(a => $"{a}세")), "text-sub"))));
                    break;
                case 4:
                    // 딸의 편지(규칙 9, 2026-12-09): 머리말·여는 말·기억·맺음말을 그대로, ""는 문단 사이 빈 줄. 종이 카드(편지지) 위에
                    var letter = Place(Ui.Box("card", "col", "letter-paper"), 230, 0, 1140, 0);
                    letter.style.height = StyleKeyword.Auto;
                    for (int i = 0; i < result.Letter.Count; i++)
                    {
                        string line = result.Letter[i];
                        if (line == "") { var gap = Ui.Box(); gap.style.height = 14; letter.Add(gap); continue; }
                        letter.Add(i == 0 ? Ui.Text(line, "text-head") : Ui.Text(line, "text-sub", "font-letter"));   // 본문은 손글씨 편지 글꼴(04 242)
                    }
                    body.Add(letter);
                    break;
                default:
                    body.style.justifyContent = Justify.Center;
                    body.Add(Light(Ui.Text(result.ParentLine, "text-big", "text-center")));
                    break;
            }
            scene.Add(body);

            if (retroStep < RetroSteps.Length - 1)
                scene.Add(Place(Ui.GoButton("다음", () => { retroStep++; Refresh(); }), 1620, 942, 270, 96));
            else
            {
                scene.Add(Place(Ui.PillButton("기록실", () => { S.Page = Page.Gallery; }), 1320, 960, 250, 72));
                scene.Add(Place(Ui.GoButton("타이틀로", () => S.ToTitle()), 1600, 942, 290, 96));
            }
            return scene;
        }

        // ── 기록실(시안 14): 엔딩 15칸, 키운 기록 ──

        VisualElement ArchiveScreen()
        {
            var scene = Ui.Box("fill");
            scene.AddToClassList("scene-paper");   // 벽지 무늬 바탕(UI 테마 2차)
            scene.Add(Backdrop());   // 흐린 가게 위에 창(docs/08-ui.md 5-1-2)
            var entries = S.Gallery();
            var hud = Place(Ui.Box("hud"), 48, 33, 1824, 66);
            var title = Ui.Ribbon("기록실");   // 화면 제목 = 리본(시안 C 전 화면)
            title.style.marginRight = 24;
            hud.Add(title);
            foreach (var (id, name) in new[] { ("endings", $"엔딩 {S.Meta.EndingGallery.Count}/{entries.Count}"), ("diary", "키운 기록") })
            {
                var tab = Ui.PillButton(name, () => { archiveTab = id; Refresh(); });
                if (archiveTab == id) tab.AddToClassList("pill-on");
                hud.Add(tab);
            }
            hud.Add(Ui.Box("spacer"));
            hud.Add(Ui.PillButton("닫기", () =>
            {
                S.Page = S.Game != null && S.Game.Phase == TurnPhase.Planning ? Page.Planning : Page.Title;
                if (S.Page == Page.Title) S.ToTitle();
            }));
            scene.Add(hud);

            if (archiveTab == "diary")
            {
                // 키운 기록(규칙 12, 2026-11-24): 왼쪽 회차 목록(지금 이야기 + 지난 회차 최근 것부터), 오른쪽 요약·앨범·일기장
                var records = S.Meta.RunRecords;
                var runs = Place(new ScrollView(ScrollViewMode.Vertical), 48, 120, 420, 920);
                runs.AddToClassList("card");
                runs.AddToClassList("card-main");
                if (S.Ctx != null)
                {
                    var now = Ui.PlainButton("지금 이야기", () => { archiveRun = -1; Refresh(); });
                    if (archiveRun == -1) now.AddToClassList("btn-on");
                    runs.Add(Spaced(now));
                }
                for (int k = records.Count - 1; k >= 0; k--)
                {
                    int index = k;
                    var record = records[k];
                    var button = Ui.PlainButton($"{record.Run}회차 · {record.ChildName}\n{EndingName(record.EndingId)}", () => { archiveRun = index; Refresh(); });
                    if (archiveRun == index) button.AddToClassList("btn-on");
                    runs.Add(Spaced(button));
                }
                if (S.Ctx == null && records.Count == 0) runs.Add(Ui.Text("엔딩을 고르면 그 회차의 앨범과 일기장이 여기 한 권으로 남아요.", "text-soft"));
                scene.Add(runs);

                var book = Place(new ScrollView(ScrollViewMode.Vertical), 498, 120, 1374, 920);
                book.AddToClassList("card");
                book.AddToClassList("card-main");
                RunRecord run = archiveRun >= 0 && archiveRun < records.Count ? records[archiveRun] : null;
                if (run == null && S.Ctx == null && records.Count > 0) run = records[records.Count - 1];
                var album = run != null ? run.Album : S.Ctx?.State.Album;
                var diary = run != null ? run.Diary : S.Ctx?.State.Diary;
                if (run != null)
                {
                    book.Add(Ui.Text(RunTitle(run), "text-big"));
                    book.Add(Spaced(Ui.Text($"고른 엔딩 · {EndingName(run.EndingId)}", "text-sub")));
                    if (run.TopStats.Count > 0)
                        book.Add(Ui.Text("가장 자란 능력치 · " + string.Join(", ", run.TopStats.Select(p => S.ShowNumbers ? $"{S.StatName(p.Key)} {p.Value}" : S.StatName(p.Key))), "text-sub"));
                    if (run.CloseGuests.Count > 0)
                        book.Add(Ui.Text("친해진 손님 · " + string.Join(", ", run.CloseGuests.Select(S.GuestName)), "text-sub"));
                    if (run.TopActivity != null)
                        book.Add(Ui.Text("가장 많이 한 일 · " + (S.Defs.FindActivity(run.TopActivity)?.Name ?? run.TopActivity), "text-sub"));
                }
                else book.Add(Ui.Text("지금 이야기", "text-big"));

                // 사진도 일기도 없으면 안내 한 장만(04 265)
                if ((album == null || album.Count == 0) && (diary == null || diary.Count == 0))
                {
                    var empty = Ui.Box("col", "empty-note");
                    empty.Add(Ui.Text("아직 남은 기록이 없어요", "text-head", "text-center"));
                    empty.Add(Spaced(Ui.Text("계절이 지나면 일기 세 줄이, 생일이 오면 사진 한 장이 여기에 쌓여요.", "text-soft", "text-center")));
                    book.Add(empty);
                    scene.Add(book);
                    return scene;
                }
                // 가족 앨범: 생일 사진 칸(나이·계절)
                book.Add(Spaced(Ui.Text("가족 앨범", "text-head")));
                var photos = Ui.Box("row");
                photos.style.flexWrap = Wrap.Wrap;
                if (album == null || album.Count == 0) photos.Add(Ui.Text("생일마다 사진이 한 장씩 늘어요.", "text-soft"));
                else foreach (var photo in album)
                {
                    var frame = PhotoCard(photo, 176);
                    frame.style.marginRight = 12;
                    frame.style.marginBottom = 12;
                    photos.Add(frame);
                }
                book.Add(photos);

                book.Add(Spaced(Ui.Text("육아 일기", "text-head")));
                if (diary == null || diary.Count == 0) book.Add(Ui.Text("회차를 진행하면 계절마다 일기 세 줄이 남아요.", "text-soft"));
                else foreach (var entry in diary)
                {
                    book.Add(Spaced(Ui.Text($"{entry.Age}세 {GameScreen.SeasonName(entry.Season)}", "text-head")));
                    foreach (var line in entry.Lines) book.Add(Ui.Text("· " + line, "text-sub", "font-read"));
                }
                scene.Add(book);
                return scene;
            }

            var grid = Place(Ui.Box("card", "row", "card-main"), 48, 120, 1200, 920);   // 원목 틀은 이 판 하나(08 5-0-2)
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.alignContent = Align.FlexStart;
            grid.style.alignItems = Align.FlexStart;   // 카드가 칸 가운데로 내려가지 않게 위에서부터
            foreach (var (def, seen, hint) in entries)
            {
                var card = Ui.CardButton(() => { archivePick = def.Id; Refresh(); }, archivePick == def.Id, null, "card-act");
                card.style.width = 205;
                card.style.height = 250;
                card.style.marginBottom = 16;
                if (seen)
                {
                    card.Add(Ui.Box("card-art").With(Ui.Text("엔딩 그림")));
                    card.Add(Ui.Box("card-name").With(Ui.Text($"{def.Name}\n{GradeStars(EndingSystem.BestGrade(S.Meta, def.Id))}")));
                }
                else
                {
                    // 못 본 엔딩: 어두운 실루엣 칸 + 큰 ‘?’, 이름 자리에 힌트 한 줄(04 248)
                    // 모양은 Game.uss의 card-art-unseen(힌트 줄 수가 달라도 그림 칸 높이가 같게 고정)
                    var mark = Ui.Text("?", "text-center");
                    mark.style.fontSize = 72;   // 화면 코드가 정한 큰 글자(‘글자 크게’ 자동 규칙 밖)
                    card.Add(Ui.Box("card-art", "card-art-unseen").With(mark));
                    string line = def.Hidden ? "숨은 엔딩" : string.IsNullOrWhiteSpace(hint) ? "어떤 길로 자라도 닿아요" : hint;
                    card.Add(Ui.Box("card-name", "card-name-hint").With(Ui.Text(line, "text-small")));
                }
                grid.Add(card);
            }
            scene.Add(grid);

            var side = Place(Ui.Box("card", "col"), 1278, 120, 594, 920);
            var picked = entries.FirstOrDefault(e => e.def.Id == archivePick);
            if (picked.def == null || !picked.seen)
            {
                side.Add(Ui.Text("고른 엔딩만 등록돼요. 못 본 엔딩은 어느 쪽인지 한 줄 힌트가 보여요.", "text-soft"));
                side.style.height = StyleKeyword.Auto;   // 고른 것이 없으면 내용만큼(04 214)
            }
            else
            {
                var cg = Art(picked.def.Cg);   // 엔딩 그림(있으면)
                var art = cg != null ? Picture(Ui.Box(), cg) : Ui.Box("art-spot").With(Ui.Text($"엔딩 그림 크게{Tail(picked.def.Cg)}", "text-soft", "text-center"));
                art.style.position = Position.Relative;
                art.style.height = 300;
                side.Add(art);
                int best = EndingSystem.BestGrade(S.Meta, picked.def.Id);
                side.Add(Spaced(Ui.Text($"{picked.def.Name}  {GradeStars(best)}", "text-big")));
                // 이 엔딩을 고른 가장 최근 회차(규칙 12, 2026-11-24)
                int last = S.Meta.RunRecords.FindLastIndex(r => r.EndingId == picked.def.Id);
                if (last >= 0)
                {
                    side.Add(Ui.Text(RunTitle(S.Meta.RunRecords[last]), "text-sub"));
                    side.Add(Spaced(Ui.PlainButton("이 회차의 9년 돌아보기", () => { archiveTab = "diary"; archiveRun = last; Refresh(); })));
                }
                foreach (var line in EndingSystem.EpilogueFor(picked.def, best)) side.Add(Spaced(Ui.Text(S.Text(line), "text-sub", "font-read")));
            }
            scene.Add(side);
            return scene;
        }

        // ‘2회차 · 하루 · 엄마(윤정)와 함께’
        static string RunTitle(RunRecord r)
        {
            string parent = r.Parent == "dad" ? "아빠" : "엄마";
            string name = string.IsNullOrWhiteSpace(r.ParentName) ? "" : $"({r.ParentName})";
            return $"{r.Run}회차 · {r.ChildName} · {parent}{name}와 함께  {GradeStars(System.Math.Max(1, r.Grade))}";
        }

        // 엔딩 등급 별(규칙 9-2): ★★☆
        static string GradeStars(int grade)
        {
            grade = System.Math.Max(0, System.Math.Min(EndingSystem.MaxGrade, grade));
            return new string('★', grade) + new string('☆', EndingSystem.MaxGrade - grade);
        }

        string EndingName(string id) => S.Defs.Endings.FirstOrDefault(e => e.Id == id)?.Name ?? id;
    }
}
