using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine;
using UnityEngine.UIElements;

// 그림 중심 화면(docs/08-ui.md 4장, 시안 docs/ui-mockups/). 이 파일은 화면 바꾸기와 메인(4-1)을 맡는다.
// 스케줄 편성(4-3)은 .Schedule.cs, 부모와의 대화·설정·계절 정산은 .Windows.cs, 실행 연출·손님 응대·이벤트 대화는 .Running.cs,
// 딸의 상태·손님 도감은 .Status.cs, 타이틀·새 게임·저장·진로 상담·회고·기록실은 .Outer.cs에 있다.
// GameSession의 상태를 그리고 버튼 입력만 넘긴다. 배치할 수 있는지, 어떤 한마디를 보일지는 규칙 계층이 정한다.
namespace MysteryShop.Presentation.UI
{
    [RequireComponent(typeof(UIDocument))]
    public partial class MainView : MonoBehaviour
    {
        public StyleSheet Style;   // Assets/UI/Game.uss. 장면 만들기 도구가 넣는다.

        enum View { Main, Schedule }
        enum Window { None, Talk, Settings, Guests, Requests, SeasonDetail, Status, Album, Market }

        GameScreen screen;
        VisualElement layer, frame;
        Page? shownPage;

        // 화면에서만 쓰는 고른 상태
        View view = View.Main;
        Window window = Window.None;

        GameSession S => screen != null ? screen.Session : null;

        void Start()
        {
            screen = GetComponent<GameScreen>();
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            if (Style != null) root.styleSheets.Add(Style);

            layer = Ui.Box("screen");
            layer.style.position = Position.Absolute;
            layer.style.left = 0;
            layer.style.right = 0;
            layer.style.top = 0;
            layer.style.bottom = 0;
            frame = Ui.Box("frame");
            layer.Add(frame);
            layer.style.display = DisplayStyle.None;
            root.Add(layer);
            StartTourIfAsked();
        }

        // 이 화면이 모든 쪽을 그린다(M8). 회차가 필요한 쪽은 회차가 있을 때만.
        public static bool Draws(GameSession s) =>
            s.Page == Page.Title || s.Page == Page.Gallery || s.Page == Page.Slots || s.Game != null;

        float nextLiveRefresh;
        string liveStamp;   // 하루 진행 화면에 마지막으로 그린 내용의 표시(달라질 때만 다시 그림)

        // 하루 진행 화면이 보여 주는 것(컷·진행·이벤트·축제·선택지·알림)을 한 줄로. 같으면 다시 그릴 것이 없다.
        string LiveStamp()
        {
            int Id(object o) => o == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
            return $"{Id(S.Cut)}|{S.Step}/{S.Steps}|{S.StoryEvent}|{Id(S.Festival)}|{Id(S.PendingPrompt)}|{string.Join("/", S.Toasts())}";
        }
        int thumbTurn;
        const int ThumbWidth = 320, ThumbHeight = 180;

        System.Collections.IEnumerator CaptureThumbnail()
        {
            yield return new WaitForEndOfFrame();
            // 화면 둘러보기는 화면이 아니라 그림판(tourTarget)에 그리므로 거기서 찍는다
            Texture2D shot = tourTarget == null ? ScreenCapture.CaptureScreenshotAsTexture() : null;
            var target = RenderTexture.GetTemporary(ThumbWidth, ThumbHeight);
            if (shot != null) Graphics.Blit(shot, target); else Graphics.Blit(tourTarget, target);
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var small = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, ThumbWidth, ThumbHeight), 0, 0);
            small.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            S?.KeepThumbnail(small.EncodeToPNG());
            if (shot != null) Destroy(shot);
            Destroy(small);
        }

        SoundPlayer sound;

        // 소리 자리(08 5-3): 화면에 맞는 음악·계절 환경음, 쌓인 효과음, 설정 음량
        void UpdateSound()
        {
            if (sound == null)
            {
                sound = gameObject.AddComponent<SoundPlayer>();
                sound.Init(S.Defs.Balance.Sound);
                Ui.Clicked = () => { var cue = S?.HookCue("button"); if (cue != null) sound.Play(cue); };
            }
            sound.MusicVolume = S.MusicVolume / 100f;
            sound.EffectsVolume = S.EffectsVolume / 100f;
            var balance = S.Defs.Balance.Sound;
            if (balance == null) return;
            string key = S.Page.ToString().ToLowerInvariant();
            if (S.Page == Page.Running && S.Festival != null) key = "festival";
            else if (S.Page == Page.Running && (S.StoryEvent != null || S.PendingPrompt != null)) key = "event";
            sound.SetMusic(balance.Music.TryGetValue(key, out var musicCue) ? musicCue : null);
            string season = S.Page == Page.Planning ? S.Ctx?.State.Calendar.Season : null;
            sound.SetAmbience(season != null && balance.Ambience.TryGetValue(season, out var ambienceCue) ? ambienceCue : null);
            while (S.SoundQueue.TryDequeue(out var cue)) sound.Play(cue);
        }

        void Update()
        {
            if (S == null || layer == null) return;
            S.Interactive = true;
            UpdateSound();
            Page? want = Draws(S) ? S.Page : (Page?)null;
            if (want != shownPage)
            {
                shownPage = want;
                layer.style.display = want != null ? DisplayStyle.Flex : DisplayStyle.None;
                if (want == null) return;
                view = View.Main;
                window = Window.None;
                thumbTurn = 0;   // 불러오기·새 게임 뒤에는 같은 턴 번호여도 메인 화면을 다시 찍는다
                ResetSchedule();
                ResetOuter();
                Refresh();
                return;
            }
            // 저장 칸 썸네일: 턴마다 메인 화면이 처음 보일 때 한 번 찍어 둔다(저장할 때 그 칸 이름으로 남김).
            if (want == Page.Planning && view == View.Main && window == Window.None && S.TutorialGuide == null && S.Ctx.State.Calendar.Turn != thumbTurn)   // 안내 카드가 떠 있으면 닫힌 뒤에(04 266)
            {
                thumbTurn = S.Ctx.State.Calendar.Turn;
                StartCoroutine(CaptureThumbnail());
            }
            // 하루 진행 중에는 작업 스레드가 바꾼 것(컷, 알림, 선택지)이 있을 때만 다시 그린다.
            // 0.1초마다 살펴보되, 달라진 것이 없으면 화면을 그대로 둔다(버튼 누름이 다시 그리기에 씹히지 않게).
            if (want == Page.Running && Time.unscaledTime >= nextLiveRefresh)
            {
                nextLiveRefresh = Time.unscaledTime + 0.1f;
                string stamp = LiveStamp();
                if (stamp != liveStamp)
                {
                    liveStamp = stamp;
                    Refresh();
                }
            }
            else if (want != Page.Running) liveStamp = null;
        }

        void Refresh()
        {
            if (S == null || !Draws(S)) return;
            // 설정 ‘글자 크게’: Game.uss 끝의 자동 생성 규칙(.text-large …)이 글자를 1.15배로
            GetComponent<UIDocument>().rootVisualElement.EnableInClassList("text-large", S.LargeText);
            // 옛 게임 색감(08 5-0-1): 그림 층은 RetroLook.Of가 색감 입힌 사본을, UI 층은 화면 전체에 약한 따뜻한 색
            RetroLook.Configure(S.Defs.Balance.Ui?.Grade, S.RetroColors);
            RetroLook.ApplyUi(frame);
            frame.Clear();
            switch (S.Page)
            {
                case Page.Title: frame.Add(TitleScreen()); return;
                case Page.Slots: frame.Add(SlotsScreen()); return;
                case Page.Gallery: frame.Add(ArchiveScreen()); return;
                case Page.Ending: frame.Add(CareerScreen()); return;
                case Page.Retrospective: frame.Add(RetrospectiveScreen()); return;
                case Page.Running: frame.Add(RunningScreen()); return;
                case Page.Report:
                    frame.Add(SeasonScreen());
                    if (window == Window.SeasonDetail) frame.Add(SeasonDetail());
                    return;
            }
            frame.Add(view == View.Schedule ? ScheduleScreen() : MainScreen());
            // 튜토리얼 안내 카드(첫 회차 1~4턴, 08 4-1): 메인 화면이 처음 보일 때 한 장
            if (view == View.Main && window == Window.None && S.TutorialGuide is string guide)
            {
                var dim = Ui.Box("dim");
                var card = Place(Ui.Box("card", "col"), 1120, 280, 760, 440);   // 딸이 가려지지 않게 오른쪽(2026-12-04 화면 점검)
                card.Add(Ui.Heading("처음 한 해"));
                card.Add(Spaced(Ui.Text(S.Text(guide))));
                card.Add(Place(Ui.GoButton("알겠어요", () => { S.DismissTutorial(); Refresh(); }), 520, 340, 220, 70));
                dim.Add(card);
                frame.Add(dim);
            }
            switch (window)
            {
                case Window.Talk: frame.Add(TalkWindow()); break;
                case Window.Settings: frame.Add(SettingsWindow()); break;
                case Window.Guests: frame.Add(GuestDex()); break;
                case Window.Requests: frame.Add(RequestPicker()); break;
                case Window.Status: frame.Add(StatusScreen()); break;
                case Window.Album: frame.Add(AlbumWindow()); break;
                case Window.Market: frame.Add(MarketScreen()); break;
            }
        }

        void Open(Window w)
        {
            window = w;
            Refresh();
        }

        // ── 메인(시안 03, 계절 변주 16~19) ──

        VisualElement MainScreen()
        {
            var ctx = S.Ctx;
            var scene = Ui.Box("fill", "scene-wall");
            scene.Add(ShopBackdrop());
            scene.Add(DaughterArt(AppearanceResolver.SpokenFace(ctx, S.Game.MainBubble?.Face)));   // 한마디의 표정(04 267)
            scene.Add(SeasonTint());
            scene.Add(Particles());

            var bubble = S.Game.MainBubble;
            // 말풍선은 얼굴 오른쪽, 창 앞까지의 벽에 좁게 둔다(창밖을 가리지 않게, 첫 원화 시험 2026-11-13)
            // 2026-12-09: 새 가게 바탕의 창틀(x 1288)과 겹치지 않게 오른쪽 끝을 창틀 20px 앞에서 멈춘다
            float bubbleX = BubbleX();
            if (bubble != null) scene.Add(Speech(bubble.Text, bubbleX, 330, Mathf.Min(MainBubbleWidth, ShopWindowLeft - 20 - bubbleX)));

            // 시안 C(docs/08-ui.md 4-1): 날짜 판 · 게이지 판 · 메뉴판 + 리본 · 깃발 진행 버튼 + 장부 그림
            scene.Add(DatePlaque());
            scene.Add(GaugeBoard());
            scene.Add(MenuBoard());
            var go = Ui.GoButton($"{SeasonName(ctx.State.Calendar.Season)} 스케줄 짜기", () =>
            {
                view = View.Schedule;
                ResetSchedule();
                Refresh();
            });
            var sub = Ui.Text("이번 계절 일정 정하기", "go-sub");
            sub.pickingMode = PickingMode.Ignore;
            go.Add(sub);
            go.AddToClassList("go-main");
            scene.Add(Place(go, 1530, 930, 360, 104));
            var ledger = Art("ui_obj_ledger");
            if (ledger != null) scene.Add(Picture(Place(Ui.Box(), 1484, 944, 96, 96), ledger));
            if (S.Notice != "") scene.Add(Place(Ui.Box("toast").With(Ui.Text(S.Notice)), 30, 880, 900, 64));
            return scene;
        }

        float BubbleX()
        {
            var place = CurrentPlace();
            return (place?.CenterX ?? 930) + 120;
        }

        // 날짜 판(왼쪽 위): 나무 틀 + 종이 속지, 계절 물건 그림, ‘n년차 계절’, ‘이름 · 나이 · 단계 · 턴’
        VisualElement DatePlaque()
        {
            var ctx = S.Ctx;
            var cal = ctx.State.Calendar;
            int total = S.Defs.Balance.Prototype.Turns;
            int seasons = S.Defs.Balance.Prototype.Seasons.Count;
            string season = SeasonName(cal.Season);
            string year = cal.Turn > total - seasons ? $"마지막 {season}" : $"{YearOf(cal.Turn)}년차 · {season}";
            var plaque = Place(Ui.Box("board", "row", "date-plaque"), 24, 18, 330, 120);
            var picture = Art("ui_obj_blossom");   // 계절별 물건 그림은 아직 봄(벚꽃 병) 하나
            var spot = Ui.Box("date-picture");
            if (picture != null) spot.style.backgroundImage = RetroLook.Of(picture);
            plaque.Add(spot);
            var words = Ui.Box("col", "grow");
            words.Add(Ui.Text(year, "date-year"));
            words.Add(Ui.Text($"{ctx.State.Profile.ChildName} · {cal.Age}세 · {Words.Stage(S.Defs, cal.AgeStage)} · {cal.Turn}/{total}", "date-sub"));
            plaque.Add(words);
            return plaque;
        }

        // 게이지 판(오른쪽 위): 돈(동전 주머니)·피로(찻잔) 메달이 막대 왼쪽 끝을 덮는다. 기분·평판·능력치 숫자는 없다(규칙 2·12).
        VisualElement GaugeBoard()
        {
            var ctx = S.Ctx;
            var frame = Place(Ui.Box("board", "row", "gauge-board"), 1428, 16, 470, 96);
            int money = ctx.State.Wallet.Money;
            float moneyRatio = Mathf.Clamp01(money / (float)System.Math.Max(1, S.Defs.Balance.Economy.StartMoney * 2));   // [조정값] 막대는 시작 자금의 2배를 가득으로(docs/04 임시 수치)
            frame.Add(Gauge("coin", $"{money}", moneyRatio, new Color32(0xE8, 0xC0, 0x6A, 0xFF)));
            frame.Add(Gauge("tea", "피로", ctx.State.Child.Fatigue / (float)S.Defs.Balance.Fatigue.CollapseAt, new Color32(0x9C, 0xC4, 0xB4, 0xFF)));
            return frame;
        }

        VisualElement Gauge(string icon, string text, float ratio, Color color)
        {
            var gauge = Ui.Box("gauge");
            var track = Ui.Box("gauge-track");
            var fill = Ui.Box("gauge-fill");
            fill.style.width = Length.Percent(Mathf.Clamp01(ratio) * 100f);
            fill.style.backgroundColor = new StyleColor(color);
            var fillArea = Ui.Box("gauge-fill-area");
            fillArea.Add(fill);
            track.Add(fillArea);
            track.Add(Ui.Text(text, "gauge-text"));
            gauge.Add(track);
            var medal = Ui.Box("gauge-medal");
            var picture = Art(ArtName(ArtNames.Object, ("name", icon)));
            if (picture != null)
            {
                var obj = Ui.Box("gauge-obj");
                obj.style.backgroundImage = RetroLook.Of(picture);
                medal.Add(obj);
            }
            gauge.Add(medal);
            return gauge;
        }

        // ── 여러 화면이 같이 쓰는 뼈대(07 코드 정리 8) ──

        // 종이 바탕 화면의 시작: 벽지 무늬 바탕 + 흐린 가게(08 5-1-2)
        VisualElement PaperScene()
        {
            var scene = Ui.Box("fill");
            scene.AddToClassList("scene-paper");
            scene.Add(Backdrop());
            return scene;
        }

        // 화면 위쪽 띠. 제목을 주면 왼쪽에 리본으로 붙인다(화면 제목 = 리본, 시안 C)
        VisualElement TopBar(string title = null)
        {
            var hud = Place(Ui.Box("hud"), 48, 33, 1824, 66);
            if (title == null) return hud;
            var ribbon = Ui.Ribbon(title);
            ribbon.style.marginRight = 24;
            hud.Add(ribbon);
            return hud;
        }

        // 작은 창: 머리 줄(제목 + 닫는 단추)까지 만든 상자. 덮개(overlay)에 넣는 일은 부르는 쪽이 한다
        static VisualElement Dialog(string title, string closeLabel, System.Action onClose)
        {
            var dialog = Ui.Box("card", "col", "dialog");
            dialog.Add(Ui.Box("row").With(Ui.Text(title, "text-head", "grow"), Ui.PlainButton(closeLabel, onClose, "btn-small")));
            return dialog;
        }

        // 그 턴이 몇 년차인지(1부터)
        // 화면 글은 데이터에서(2026-12-21, 코드 정리 5): 계절 이름 = 계절표 name, 나머지 = balance ui
        string SeasonName(string id) => Hangul.SeasonName(S.Defs, id);
        string MoodName(string stage) => Word(Words.Mood, stage);
        string Word(string group, string id) => Words.Of(S.Defs, group, id);   // 이름표(balance ui.names)
        bool IsDusk(string band) => Words.IsDusk(S.Defs, band);
        string ArtName(string key, params (string key, string value)[] parts) => ArtNames.Of(S.Defs, key, parts);   // 그림 이름 틀(balance ui.artNames)
        string ShopName => S.Defs.Balance.Ui?.ShopName ?? "";
        UiLines Lines => S.Defs.Balance.Ui?.Lines;

        int YearOf(int turn) => (turn - 1) / S.Defs.Balance.Prototype.Seasons.Count + 1;

        static VisualElement Pill(string text, params string[] classes) =>
            Ui.Box(new[] { "pill" }.Concat(classes).ToArray()).With(Ui.Text(text));

        // 메뉴판(왼쪽 아래, 시안 C): 나무 틀 + 종이 속지 + 리본 ‘가게 일 · 집안일’, 물건 그림 메달 7개
        static readonly (string label, string obj)[] MenuItems =
            { ("이야기", "talk"), ("상태", "status"), ("도감", "dex"), ("시장", "market"), ("기록실", "archive"), ("저장", "save"), ("설정", "settings") };

        VisualElement MenuBoard()
        {
            var holder = Ui.Box("fill");
            holder.pickingMode = PickingMode.Ignore;
            var board = Place(Ui.Box("board", "row", "menu-board"), 20, 915, 770, 150);
            bool canTalk = ConversationSystem.CanTalk(S.Ctx);
            foreach (var (label, name) in MenuItems)
            {
                System.Action click = name switch
                {
                    "talk" => () => Open(Window.Talk),
                    "status" => () => Open(Window.Status),
                    "dex" => () => Open(Window.Guests),
                    "market" => () => Open(Window.Market),
                    "archive" => () => { S.Page = Page.Gallery; },
                    "save" => () => S.OpenSlots(true),
                    _ => () => Open(Window.Settings),
                };
                var medal = Ui.MedalButton(label, Art(ArtName(ArtNames.Object, ("name", name))), click);
                if (name == "talk")
                {
                    medal.SetEnabled(canTalk);
                    if (canTalk) medal.Add(Ui.Box("icon-dot"));
                }
                board.Add(medal);
            }
            holder.Add(board);
            holder.Add(Place(Ui.Ribbon("가게 일 · 집안일"), 260, 896, 290, 44));   // 글자 크게에서도 한 줄(2026-12-01 화면 점검)
            return holder;
        }

        // ── 가게 안 배경(그림 전 임시: 벽·바닥·창·선반·기둥·계산대·간판). 원화가 생기면 레이어 그림으로 바꾼다(06 ‘화면 원화’) ──

        // time: "day" 또는 "dusk"(저녁 시간대 실행 연출). 저녁 그림이 없으면 낮 그림
        VisualElement ShopBackdrop(string time = "day")
        {
            var ctx = S.Ctx;
            var cal = ctx.State.Calendar;
            var seasonDef = S.Defs.FindSeason(cal.Season);
            var back = Ui.Box("fill");
            back.pickingMode = PickingMode.Ignore;

            // 레이어 1 창밖(계절표 window.day·dusk) → 레이어 2 가게 안 배경(bg_shop_day·dusk, 창 유리는 투명). 그림이 없으면 낮 그림, 그것도 없으면 색 상자.
            string windowArt = seasonDef != null && seasonDef.Window.TryGetValue(time, out var w) && Art(w) != null ? w
                : seasonDef != null && seasonDef.Window.TryGetValue("day", out var day) ? day : "";
            var windowPicture = Art(windowArt);
            var shopPicture = Art(ArtName(ArtNames.Shop, ("time", time))) ?? Art(ArtName(ArtNames.Shop, ("time", "day")));
            if (windowPicture != null) back.Add(Picture(Place(Ui.Box(), 1260, 70, 600, 460), windowPicture));
            if (shopPicture != null) back.Add(Picture(Ui.Box("fill"), shopPicture));
            else
            {
                back.Add(Place(Ui.Box("scene-floor"), 0, 645, 1920, 195));
                back.Add(Place(Ui.Box("scene-floor-low"), 0, 840, 1920, 240));
                var frameBox = Place(Ui.Box("window-frame"), 1310, 110, 500, 380);
                if (windowPicture != null) frameBox.style.backgroundColor = new StyleColor(Color.clear);
                else frameBox.With(Ui.Text($"창밖 · {SeasonName(cal.Season)} 풍경", "text-sub", "text-center"),
                                   Ui.Text(IdOr(windowArt, ""), "text-soft", "text-small", "text-center"));
                back.Add(frameBox);
            }

            // 간판과 평판 별
            int maxLevel = S.Defs.Balance.Guest.ReputationThresholds.Count - 1;
            int level = Progress.ReputationLevel(ctx);
            string stars = new string('★', level) + new string('☆', System.Math.Max(0, maxLevel - level));
            back.Add(Place(Ui.Box("sign").With(Ui.Text($"{ShopName}   {stars}")), 1363, 505, 394, 72));

            if (shopPicture == null)
            {
                back.Add(Place(Ui.Box("counter"), 1155, 690, 720, 180));                              // 계산대
                foreach (int y in new[] { 255, 420, 585 }) back.Add(Place(Ui.Box("wood"), 75, y, 435, 18));   // 선반 3단
                back.Add(Place(Ui.Box("wood"), 556, 60, 64, 780));                                      // 키 재기 기둥
            }
            // 선반: 위칸 = 계절 상품, 가운데칸 = 손님 선물, 아랫칸 = 배경
            var visible = ctx.State.ShopDecor.Visible.Select(id => S.Defs.Decor.FirstOrDefault(d => d.Id == id)).Where(d => d != null).ToList();
            // 칸의 자리는 balance ui.decorSlots(화면 그리기 값). 바탕 그림이 없으면 plainY·plainStep, 빈 칸 안내 글도 그때만
            foreach (var slot in S.Defs.Balance.Ui?.DecorSlots ?? new System.Collections.Generic.List<DecorSlotDef>())
            {
                var props = visible.Where(d => d.Slot == slot.Id).ToList();
                float y = shopPicture == null ? slot.PlainY ?? slot.Y : slot.Y;
                if (props.Count == 0 && shopPicture == null && !string.IsNullOrEmpty(slot.EmptyNote))
                    back.Add(Place(Ui.Text(slot.EmptyNote, "text-soft", "text-small"), slot.X + 65, y - 40, 300, 30));
                AddProps(back, props, y, slot.X, slot.Hanging, shopPicture == null ? slot.PlainStep ?? slot.Step : slot.Step);
            }

            // 키 재기 표시(해마다 한 줄, 규칙 12) — 그림 없이 코드로 긋는다
            foreach (int age in ctx.State.ShopDecor.HeightMarks)
            {
                float y = 705 - (age - S.Defs.Balance.Prototype.StartAge) * 39;
                // 기둥 위 진한 밤색 눈금 + 그 옆에 붙인 크림색 종이 쪽지(바탕 그림의 나무 위에서도 읽히게, PM 점검 2026-12-05)
                back.Add(Place(Ui.Box("mark-tick"), 556, y, 50, 5));
                back.Add(Place(Ui.Box("mark-tag").With(Ui.Text($"{age}세", "mark-label")), 608, y - 15, 72, 34));
            }
            return back;
        }

        void AddProps(VisualElement back, System.Collections.Generic.IEnumerable<DecorDef> props, float shelfY, float startX = 95, bool hanging = false, float step = 140)
        {
            float x = startX;
            foreach (var prop in props)
            {
                var picture = Art(prop.Image);
                // 벽에 거는 장식은 화면 위 끝에서 그림 윗부분(512 그림의 위 여백 73 → 약 16px)까지 끈을 잇는다
                if (hanging && picture != null) back.Add(Place(Ui.Box("wood-dark"), x + 59, 0, 3, shelfY - 110 + 20));
                back.Add(picture != null
                    ? Picture(Place(Ui.Box(), x, shelfY - 110, 120, 110), picture)
                    : Place(Ui.Box("prop").With(Ui.Text(prop.Image)), x, shelfY - 100, 130, 96));
                x += step;
            }
        }

        // 그림 목록에서 이름으로 찾기(없으면 null)
        Texture2D Art(string name) => screen.Art != null && !string.IsNullOrEmpty(name) ? screen.Art.Find(name) : null;

        // 스탠딩 그림을 사람 부분만 보이게 키운다(2026-12-09): 캔버스 위의 빈 곳(머리 위)을 잘라 칸 높이를 사람으로 채운다.
        // top은 캔버스 높이 대비 머리 위 끝, 아래 끝은 바닥선(standing.canvasFloor) 조금 아래. 칸은 넘치는 부분을 숨긴다.
        VisualElement FigurePicture(VisualElement box, Texture2D picture, string stage)
        {
            var standing = S.Defs.Balance.Standing;
            float top = standing.Daughter.TryGetValue(stage ?? "", out var place) ? place.FigureTop : 0f;   // [조정값] standing.daughter.<단계>.figureTop
            float bottom = Mathf.Min(1f, (standing.CanvasFloor + 60f) / picture.height);
            float zoom = 1f / Mathf.Max(0.2f, bottom - top);
            box.style.overflow = Overflow.Hidden;
            var inner = Ui.Box("daughter-art");
            inner.pickingMode = PickingMode.Ignore;
            inner.style.position = Position.Absolute;
            inner.style.width = Length.Percent(zoom * 100f);
            inner.style.height = Length.Percent(zoom * 100f);
            inner.style.left = Length.Percent(-(zoom - 1f) * 50f);
            inner.style.top = Length.Percent(-top * zoom * 100f);
            inner.style.backgroundImage = RetroLook.Of(picture);
            box.Add(inner);
            return box;
        }

        // 딸의 얼굴만(04 268): 스탠딩 캔버스에서 머리 부분을 잘라 둥근 칸에 넣는다. 그림이 없으면 null
        const float HeadShare = 0.15f;   // 캔버스 높이 대비 머리 높이(화면 그리기 값)
        VisualElement DaughterHead(string face, float size)
        {
            var pictures = DaughterTextures(face);
            var standing = S.Defs.Balance.Standing;
            if (pictures.Count == 0 || standing?.Daughter == null) return null;
            float top = standing.Daughter.TryGetValue(S.Ctx.State.Calendar.AgeStage, out var place) ? place.FigureTop : 0f;   // [조정값] standing.daughter.<단계>.figureTop
            float zoom = 1f / HeadShare;
            var box = Ui.Box("head-chip");
            box.style.width = size;
            box.style.height = size;
            box.pickingMode = PickingMode.Ignore;
            foreach (var picture in pictures)
            {
                float wide = zoom * picture.width / picture.height;   // 칸 너비 대비 그림 너비
                var layer = Ui.Box("daughter-art");
                layer.pickingMode = PickingMode.Ignore;
                layer.style.position = Position.Absolute;
                layer.style.width = Length.Percent(wide * 100f);
                layer.style.height = Length.Percent(zoom * 100f);
                layer.style.left = Length.Percent(-(wide - 1f) * 50f);
                layer.style.top = Length.Percent(-(top + 0.015f) * zoom * 100f);   // 머리 꼭대기 조금 아래부터(얼굴이 가운데 오게)
                layer.style.backgroundImage = RetroLook.Of(picture);
                box.Add(layer);
            }
            return box;
        }

        static VisualElement Picture(VisualElement box, Texture2D picture)
        {
            box.AddToClassList("daughter-art");   // 비율 유지(scale-to-fit), 바탕 투명
            box.style.position = Position.Absolute;
            box.style.backgroundImage = RetroLook.Of(picture);
            box.pickingMode = PickingMode.Ignore;
            return box;
        }

        // 계절 색 보정(계절표 tint). 날리는 효과(꽃잎·빛·낙엽·눈)는 그림 단계(M9)에서 붙인다.
        VisualElement SeasonTint()
        {
            var tint = Ui.Box("tint");
            tint.pickingMode = PickingMode.Ignore;
            var season = S.Defs.FindSeason(S.Ctx.State.Calendar.Season);
            if (season?.Tint != null && ColorUtility.TryParseHtmlString(season.Tint.Color, out var color))
            {
                color.a = (float)season.Tint.Opacity;   // [조정값] seasons.tint.opacity
                tint.style.backgroundColor = color;
            }
            return tint;
        }

        // 날리는 효과(계절표 particle: 꽃잎·빛·낙엽·눈). 그림 없이 작은 점을 코드로 떨어뜨린다.
        VisualElement Particles()
        {
            var layer = Ui.Box("fill");
            layer.pickingMode = PickingMode.Ignore;
            if (S.ReduceMotion) return layer;   // 움직임 줄이기(08 5-4): 날리는 것을 그리지 않음
            var season = S.Defs.FindSeason(S.Ctx.State.Calendar.Season);
            if (season == null || string.IsNullOrEmpty(season.Particle)) return layer;
            // 점의 색·모양은 balance ui.particles(화면 그리기 값). 표에 없는 이름이면 날리지 않는다
            ParticleLook look = null;
            if (S.Defs.Balance.Ui?.Particles?.TryGetValue(season.Particle, out look) != true || look == null
                || !ColorUtility.TryParseHtmlString(look.Color, out var tone)) return layer;
            var color = new Color(tone.r, tone.g, tone.b, (float)look.Alpha);
            var random = new System.Random(S.Ctx.State.Calendar.Turn);
            var flakes = new System.Collections.Generic.List<(VisualElement e, float x, float y, float speed, float sway)>();
            for (int i = 0; i < 24; i++)
            {
                float size = 8 + (float)random.NextDouble() * 10;
                var flake = Place(Ui.Box(), 0, 0, size, size * (float)look.Flat);
                flake.style.backgroundColor = new StyleColor(color);
                flake.style.borderTopLeftRadius = flake.style.borderBottomRightRadius = size / 2;
                flake.style.borderTopRightRadius = flake.style.borderBottomLeftRadius = look.Pointed ? 1 : size / 2;
                flake.pickingMode = PickingMode.Ignore;
                layer.Add(flake);
                flakes.Add((flake, (float)random.NextDouble() * 1920, (float)random.NextDouble() * 1080, 30 + (float)random.NextDouble() * 50, (float)random.NextDouble() * 6));
            }
            float start = Time.unscaledTime;
            layer.schedule.Execute(() =>
            {
                float t = Time.unscaledTime - start;
                foreach (var (e, x, y, speed, sway) in flakes)
                {
                    e.style.left = x + Mathf.Sin(t + sway) * 40;
                    e.style.top = (y + t * speed) % 1080;
                }
            }).Every(40);
            return layer;
        }

        // ── 딸 스탠딩 ──

        StandingPlace CurrentPlace()
        {
            var standing = S.Defs.Balance.Standing;
            return standing?.Daughter != null && standing.Daughter.TryGetValue(S.Ctx.State.Calendar.AgeStage, out var place) ? place : null;
        }

        // 딸 그림(AppearanceResolver): 레이어가 다 있으면 겹친 목록, 아니면 한 장짜리 하나, 없으면 빈 목록
        System.Collections.Generic.List<Texture2D> DaughterTextures(string face = null, string outfitOverride = null, string sceneOutfit = null) =>
            screen.Art != null
                ? screen.Art.Daughter(AppearanceResolver.Daughter(S.Ctx, face, outfitOverride, sceneOutfit))
                : new System.Collections.Generic.List<Texture2D>();

        // 그림 한 장 또는 겹친 레이어를 같은 상자 안에 쌓는다(모두 같은 공통 캔버스라 위치가 맞는다).
        static void Stack(VisualElement box, System.Collections.Generic.List<Texture2D> pictures)
        {
            foreach (var picture in pictures)
            {
                var layer = Ui.Box("fill", "daughter-art");
                layer.style.position = Position.Absolute;
                layer.style.backgroundImage = RetroLook.Of(picture);
                layer.pickingMode = PickingMode.Ignore;
                box.Add(layer);
            }
        }

        // 딸의 작은 움직임(08 5-5, 2026-12-22 시험): 발을 붙인 채 숨쉬기·아주 작은 기울기, 감은 눈 조각이 있으면 가끔 깜빡임.
        // 화면을 다시 그려도 끊기지 않게 시간은 게임 시계를 그대로 쓰고, 다음 깜빡임 시각은 화면 밖에 둔다.
        static float nextBlinkAt = -1f;

        void Enliven(VisualElement art, Texture2D blink, float floorRatio)
        {
            var motion = S.Defs.Balance.Presentation.Motion;   // [조정값] presentation.motion
            if (motion == null || S.ReduceMotion) return;      // 움직임 줄이기(08 5-4)
            art.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(floorRatio * 100f));
            VisualElement lids = null;
            if (blink != null)
            {
                lids = Ui.Box("fill", "daughter-art");
                lids.style.position = Position.Absolute;
                lids.style.backgroundImage = RetroLook.Of(blink);
                lids.style.opacity = 0f;
                lids.pickingMode = PickingMode.Ignore;
                art.Add(lids);
            }
            art.schedule.Execute(() =>
            {
                float now = Time.unscaledTime;
                float breath = motion.BreathSeconds > 0 ? Mathf.Sin(now * 2f * Mathf.PI / (float)motion.BreathSeconds) : 0f;
                float sway = motion.SwaySeconds > 0 ? Mathf.Sin(now * 2f * Mathf.PI / (float)motion.SwaySeconds) : 0f;
                float grow = (float)motion.BreathAmount * (0.5f + 0.5f * breath);
                art.style.scale = new Scale(new Vector2(1f - grow * 0.3f, 1f + grow));
                art.style.rotate = new Rotate(new Angle((float)motion.SwayDegrees * sway, AngleUnit.Degree));
                if (lids == null) return;
                if (nextBlinkAt < 0f || now > nextBlinkAt + (float)motion.BlinkSeconds)
                    nextBlinkAt = now + Random.Range((float)motion.BlinkMinSeconds, (float)motion.BlinkMaxSeconds);
                lids.style.opacity = now >= nextBlinkAt ? 1f : 0f;
            }).Every(33);
        }

        // 메인: 공통 캔버스를 나이대별 배율로 키우고 바닥선을 floorY에 맞춘다(balance.json standing, 화면 전체 기준). 아래로 나간 다리는 잘린다.
        VisualElement DaughterArt(string face = null)
        {
            var look = screen.Art != null ? AppearanceResolver.Daughter(S.Ctx, face) : null;
            var pictures = look != null ? screen.Art.Daughter(look) : new System.Collections.Generic.List<Texture2D>();
            var place = CurrentPlace();
            var standing = S.Defs.Balance.Standing;
            if (pictures.Count > 0 && place != null)
            {
                float width = pictures[0].width * place.Scale;   // [조정값] standing.daughter.<나이대>.scale
                float height = pictures[0].height * place.Scale;
                var art = Place(Ui.Box(), place.CenterX - width / 2, place.FloorY - standing.CanvasFloor * place.Scale, width, height);
                art.pickingMode = PickingMode.Ignore;
                Stack(art, pictures);
                Enliven(art, screen.Art.Find(look.Blink), standing.CanvasFloor / (float)pictures[0].height);
                return art;
            }
            return Place(Ui.Box("art-spot").With(
                Ui.Text("딸 스탠딩 자리", "text-head", "text-center"),
                Ui.Text($"{Words.Stage(S.Defs, S.Ctx.State.Calendar.AgeStage)} · 그림 없음", "text-soft", "text-sub", "text-center")),
                (place?.CenterX ?? 930) - 170, 250, 340, 830);
        }

        // 스케줄·대화 화면: 정해진 상자 안에 전신을 맞춰 넣는다. 표정 id를 넘기면 그림 대신 글로 적는다(지금은 넘기는 곳이 없다).
        VisualElement DaughterInBox(float left, float top, float width, float height, string face, string outfitOverride = null)
        {
            var pictures = DaughterTextures(face, outfitOverride);
            var box = Place(Ui.Box(pictures.Count > 0 ? "abs" : "art-spot"), left, top, width, height);
            if (pictures.Count > 0) Stack(box, pictures);
            else box.Add(Ui.Text(outfitOverride != null ? $"딸 스탠딩 + {outfitOverride}" : "딸 스탠딩", "text-head", "text-center"));
            if (!string.IsNullOrEmpty(face))
                box.Add(Place(Ui.Box("toast").With(Ui.Text($"표정: {FaceName(face)}")), 12, height - 60, width - 24, 48));
            return box;
        }

        // 장면 위에 창(docs/08-ui.md 5-1-2): 흐린 가게 안(그 계절) + 덮개(따뜻함/저녁) + 가장자리 어둡게.
        // 회차 전(새 게임·타이틀에서 연 저장 화면)에는 첫 계절 그림을 쓴다.
        VisualElement Backdrop(string mood = "warm")
        {
            var back = Ui.Box("fill");
            back.pickingMode = PickingMode.Ignore;
            string season = S.Game != null ? S.Ctx.State.Calendar.Season : S.Defs.Balance.Prototype.Seasons.FirstOrDefault();
            var picture = Art(ArtName(ArtNames.ShopBlur, ("season", season)));
            if (picture != null)
            {
                var pic = Ui.Box("fill", "backdrop-picture");
                pic.style.backgroundImage = RetroLook.Of(picture);
                pic.pickingMode = PickingMode.Ignore;
                back.Add(pic);
            }
            var cover = Ui.Box("fill", mood == "dusk" ? "backdrop-dusk" : "backdrop-warm");
            cover.pickingMode = PickingMode.Ignore;
            back.Add(cover);
            var vignette = Ui.Box("fill", "vignette");
            vignette.pickingMode = PickingMode.Ignore;
            back.Add(vignette);
            return back;
        }

        // 그림·데이터 id는 개발 중(에디터)에만 덧붙인다. 실행 파일에서는 플레이어에게 내부 이름을 보이지 않는다(docs/08-ui.md 9장).
        static string Tail(string id, string separator = " — ") =>
            Application.isEditor && !string.IsNullOrEmpty(id) ? separator + id : "";

        static string IdOr(string id, string shown) => Application.isEditor && !string.IsNullOrEmpty(id) ? id : shown;

        // 그림 자리 설명처럼 개발 중에만 필요한 글(실행 파일에서는 빈 상자)
        static VisualElement DevNote(string text, float left, float top, float width)
        {
            var note = Place(Ui.Text(text, "text-small", "dev-note"), left, top, width, 32);
            note.pickingMode = PickingMode.Ignore;
            if (!Application.isEditor) note.style.display = DisplayStyle.None;   // 실행 파일에서는 띠까지 숨김
            return note;
        }

        // 표정 id(balance.json presentation.faces의 값) → 그림 전 임시 표시용 한글 이름
        static readonly System.Collections.Generic.Dictionary<string, string> FaceNames = new System.Collections.Generic.Dictionary<string, string>
        {
            { "normal", "보통" }, { "smile", "웃음" }, { "worry", "걱정" }, { "tired", "지침" }, { "sad", "시무룩" },
        };

        static string FaceName(string face) => face != null && FaceNames.TryGetValue(face, out var name) ? name : face;

        // 대화·스케줄·상태 화면의 딸: 메인과 같은 배율·바닥선으로 크게 세우고 가로 위치만 바꾼다(다리는 화면 아래나 대화창에 가려짐).
        // 그림이 없으면 예전처럼 상자 안 자리 표시.
        VisualElement DaughterStage(float centerX, string face = null, string sceneOutfit = null)
        {
            var pictures = DaughterTextures(face, null, sceneOutfit);
            var place = CurrentPlace();
            var standing = S.Defs.Balance.Standing;
            if (pictures.Count == 0 || place == null) return DaughterInBox(centerX - 250, 165, 500, 900, face);
            float width = pictures[0].width * place.Scale;   // [조정값] standing.daughter.<나이대>.scale (메인과 같음)
            float height = pictures[0].height * place.Scale;
            var art = Place(Ui.Box(), centerX - width / 2, place.FloorY - standing.CanvasFloor * place.Scale, width, height);
            art.pickingMode = PickingMode.Ignore;
            Stack(art, pictures);
            var holder = Ui.Box("fill");
            holder.pickingMode = PickingMode.Ignore;
            holder.Add(art);
            if (!string.IsNullOrEmpty(face))
                holder.Add(Place(Ui.Box("toast").With(Ui.Text($"표정: {FaceName(face)}")), centerX - 150, 1000, 300, 56));
            return holder;
        }

        const float MainBubbleWidth = 250;   // 얼굴 오른쪽 끝(약 1050)부터 창틀 앞까지
        const float ShopWindowLeft = 1288;   // 가게 바탕(bg_shop_day·dusk, 2026-12-05 교체)의 창틀 왼쪽 끝

        VisualElement Speech(string text, float left, float top, float maxWidth = 560)
        {
            var speech = Ui.Box("speech", "abs").With(Ui.Text(text));
            var pin = Ui.Box("note-pin");   // 시안 C: 한마디는 핀으로 꽂은 종이 쪽지
            pin.pickingMode = PickingMode.Ignore;
            speech.Add(pin);
            speech.style.left = left;
            speech.style.top = top;
            speech.style.maxWidth = maxWidth;
            return speech;
        }

        static T Place<T>(T e, float left, float top, float width, float height) where T : VisualElement
        {
            e.style.position = Position.Absolute;
            e.style.left = left;
            e.style.top = top;
            e.style.width = width;
            e.style.height = height;
            return e;
        }
    }
}
