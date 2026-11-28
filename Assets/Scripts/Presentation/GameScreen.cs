using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine;

// M5 최소 화면. Unity IMGUI로 코드만으로 그린 임시 화면이다. UI Toolkit 화면(UI/)으로 한 화면씩 옮기는 중이다(docs/08-ui.md 8장).
// 화면은 GameSession의 상태를 그리고 버튼 입력만 넘긴다. 규칙 판단은 하지 않는다.
namespace MysteryShop.Presentation
{
    public class GameScreen : MonoBehaviour
    {
        const float Width = 1280f, Height = 720f;   // 기준 해상도. 창 크기에 맞춰 늘이고 줄인다.

        public CharacterArt Art;   // 캐릭터 스탠딩 그림 목록. 장면 만들기 도구가 넣는다.
        // 게임이 읽는 데이터 묶음(docs/03 ‘데이터 묶음’): prototype(4턴) 또는 full(정식 36턴). 정식 1차 콘텐츠를 다 넣어 2026-11-28부터 full
        public string DataSet = "full";

        GameSession session;
        public GameSession Session => session;
        string loadError;
        string parentChoice = "mom";
        string childName = "하루";
        Vector2 logScroll, planScroll, endingScroll, galleryScroll, slotScroll;
        bool styled;
        GUIStyle title, subtitle, header, body, small, note, dim, box, wrap;

        void Awake()
        {
            try
            {
                var defs = GameDefinitions.LoadFromFolder(DataFolder(DataSet));
                // 화면 둘러보기(-uiTour)일 때는 그 폴더에만 저장해 사용자 저장·갤러리를 건드리지 않는다
                string tour = UI.MainView.TourFolder();
                // 저장·갤러리는 묶음마다 따로 둔다(엔딩·이벤트 id가 달라 섞이면 읽을 수 없음). 프로토타입은 예전 이름 saves 그대로
                string saveFolder = DataSet == "prototype" ? "saves" : $"saves_{DataSet}";
                var saves = new SaveStore(Path.Combine(tour ?? Application.persistentDataPath, saveFolder));
                session = new GameSession(defs, saves);
            }
            catch (System.Exception e)
            {
                loadError = $"데이터를 읽지 못했어요: {e.Message}";
            }
        }

        // 에디터에서는 프로젝트의 data/<묶음>을 바로 읽고, 빌드에서는 StreamingAssets/<묶음>을 읽는다.
        static string DataFolder(string set)
        {
            if (string.IsNullOrWhiteSpace(set)) set = "prototype";
            string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", set));
            return Directory.Exists(project) ? project : Path.Combine(Application.streamingAssetsPath, set);
        }

        bool hasMainView;

        void Start() => hasMainView = GetComponent<UI.MainView>() != null;

        void Update() => session?.Update();

        void OnGUI()
        {
            SetupStyles();
            float scale = Mathf.Min(UnityEngine.Screen.width / Width, UnityEngine.Screen.height / Height);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));

            if (loadError != null)
            {
                GUI.Label(new Rect(40, 40, Width - 80, 200), loadError, wrap);
                return;
            }

            // UI Toolkit 화면(UI/MainView)이 있으면 모든 화면을 그쪽이 그린다(M8). 임시 화면은 그 화면이 없는 장면에서만 쓴다.
            if (hasMainView) return;
            switch (session.Page)
            {
                case Page.Title: DrawTitle(); break;
                // 메인(일정 짜기)은 UI Toolkit 화면(UI/MainView)이 그린다. 이 화면이 없는 장면에서만 임시 화면을 쓴다.
                case Page.Planning: if (!hasMainView) DrawPlanning(); break;
                case Page.Running: DrawRunning(); break;
                case Page.Report: if (!hasMainView) DrawReport(); break;   // 계절 정산도 UI Toolkit이 그린다(M8)
                case Page.Ending: DrawEnding(); break;
                case Page.Retrospective: DrawRetrospective(); break;
                case Page.Gallery: DrawGallery(); break;
                case Page.Slots: DrawSlots(); break;
            }
        }

        // ── 타이틀 ──

        void DrawTitle()
        {
            GUI.Label(new Rect(0, 90, Width, 60), "신비한 가게의 집", title);
            GUI.Label(new Rect(0, 150, Width, 30), "프로토타입 · 1년 4턴", subtitle);

            float x = Width / 2 - 200;
            GUI.Label(new Rect(x, 220, 400, 30), "나는…", header);
            if (Toggle(new Rect(x, 255, 190, 44), parentChoice == "mom", "엄마")) parentChoice = "mom";
            if (Toggle(new Rect(x + 210, 255, 190, 44), parentChoice == "dad", "아빠")) parentChoice = "dad";

            GUI.Label(new Rect(x, 315, 400, 30), "딸의 이름", header);
            childName = GUI.TextField(new Rect(x, 350, 400, 40), childName, 8, box);

            if (GUI.Button(new Rect(x, 420, 400, 52), "새로 시작"))
                session.NewGame(parentChoice, childName, (uint)System.Environment.TickCount);
            if (GUI.Button(new Rect(x, 482, 195, 44), "불러오기")) session.OpenSlots(false);
            if (GUI.Button(new Rect(x + 205, 482, 195, 44), "엔딩 갤러리")) session.Page = Page.Gallery;
            GUI.Label(new Rect(x, 540, 400, 30), $"모은 엔딩 {session.Meta.EndingGallery.Count} / {session.Defs.Endings.Count}", dim);
        }

        bool Toggle(Rect rect, bool on, string label)
        {
            var old = GUI.backgroundColor;
            if (on) GUI.backgroundColor = new Color(1f, 0.85f, 0.6f);
            bool clicked = GUI.Button(rect, on ? $"● {label}" : label);
            GUI.backgroundColor = old;
            return clicked;
        }

        // ── 일정 짜기 ──

        void DrawPlanning()
        {
            var ctx = session.Ctx;
            var cal = ctx.State.Calendar;
            var plan = session.Plan;
            DrawTopBar($"{cal.Turn}턴 / {session.Defs.Balance.Prototype.Turns}  ·  {SeasonName(cal.Season)}  ·  {ctx.State.Profile.ChildName} {cal.Age}세 ({AgeStageIs.NameOf(cal.AgeStage)})",
                       true);
            DrawStatus(new Rect(10, 60, 300, 650));

            // 가운데: 시간대별 일정
            var area = new Rect(320, 60, 600, 650);
            GUI.Box(area, "", box);
            planScroll = GUI.BeginScrollView(new Rect(area.x + 5, area.y + 5, area.width - 10, area.height - 10), planScroll,
                                             new Rect(0, 0, area.width - 30, 900));
            float y = 0;
            if (plan.PenaltyToAssign > 0)
            {
                int left = plan.PenaltyToAssign - plan.PenaltyBands.Count;
                GUI.Label(new Rect(0, y, 560, 26), left > 0
                    ? $"지쳐서 이번 턴 AP가 {plan.PenaltyToAssign} 줄어요. 뺄 시간대를 골라 주세요 (남은 {left})"
                    : $"AP 감소: {string.Join(", ", plan.PenaltyBands.Select(session.BandName))}", wrap);
                y += 28;
                float bx = 0;
                foreach (var band in plan.Bands)
                {
                    if (left > 0 && GUI.Button(new Rect(bx, y, 120, 30), $"{session.BandName(band)}에서 빼기")) session.AssignPenalty(band);
                    bx += 126;
                }
                if (plan.PenaltyBands.Count > 0 && GUI.Button(new Rect(bx, y, 100, 30), "다시 고르기")) session.ClearPenalty();
                y += 40;
            }

            foreach (var band in plan.Bands)
            {
                int used = plan.Used(session.Defs, band), limit = plan.Limit(band);
                GUI.Label(new Rect(0, y, 560, 28), $"{session.BandName(band)}   AP {used} / {limit}", header);
                y += 30;

                // 넣은 활동(누르면 뺌)
                float px = 0;
                for (int i = 0; i < plan.Placements.Count; i++)
                {
                    var p = plan.Placements[i];
                    if (p.Band != band) continue;
                    var activity = session.Defs.FindActivity(p.ActivityId);
                    string label = activity.Name + (p.Target != null ? $"({TargetName(p.Target)})" : "") + (p.Locked ? " (고정)" : "  ×");
                    if (GUI.Button(new Rect(px, y, 180, 30), label) && !p.Locked) session.Remove(i);
                    px += 186;
                }
                if (px == 0) GUI.Label(new Rect(0, y, 300, 30), "(비어 있음)", dim);
                y += 36;

                // 넣을 수 있는 활동
                if (band != plan.LockedBand)
                {
                    float ax = 0;
                    foreach (var activity in session.ActivitiesFor(band))
                    {
                        if (ax > 420) { ax = 0; y += 34; }
                        string cost = activity.Cost > 0 ? $" −{activity.Cost}" : activity.Wage > 0 ? $" +{activity.Wage}" : "";
                        bool fits = used + activity.Ap <= limit;
                        GUI.enabled = fits;
                        if (GUI.Button(new Rect(ax, y, 138, 30), $"{activity.Name} {activity.Ap}AP{cost}", small))
                            PlaceActivity(band, activity);
                        GUI.enabled = true;
                        ax += 142;
                    }
                    y += 34;
                }

                // 의뢰 맡기기를 고른 뒤 대상 고르기
                if (pickingBand == band)
                {
                    GUI.Label(new Rect(0, y, 560, 26), "어떤 의뢰를 맡길까요?", body);
                    y += 26;
                    foreach (var request in session.FreeRequests(pickingActivity))
                    {
                        if (GUI.Button(new Rect(0, y, 560, 30), RequestLine(request.RequestId), small))
                        {
                            session.Place(band, pickingActivity, request.RequestId);
                            pickingBand = null;
                        }
                        y += 32;
                    }
                    if (GUI.Button(new Rect(0, y, 100, 28), "취소")) pickingBand = null;
                    y += 34;
                }
                y += 12;
            }
            GUI.EndScrollView();

            // 오른쪽: 대화, 의뢰함, 진행
            DrawRightPanel(new Rect(930, 60, 340, 650));
        }

        string pickingBand, pickingActivity;

        void PlaceActivity(string band, ActivityDef activity)
        {
            if (activity.Targets == "request")
            {
                if (session.FreeRequests(activity.Id).Count == 0)
                {
                    session.Notice = "맡길 의뢰가 없어요";
                    return;
                }
                pickingBand = band;
                pickingActivity = activity.Id;
                return;
            }
            session.Place(band, activity.Id);
        }

        string TargetName(string requestId)
        {
            var request = session.Defs.Requests.FirstOrDefault(r => r.Id == requestId);
            return request == null ? requestId : session.GuestName(request.Guest);
        }

        string RequestLine(string requestId)
        {
            var request = session.Defs.Requests.FirstOrDefault(r => r.Id == requestId);
            return request == null ? requestId : session.Text(request.Lines.FirstOrDefault());
        }

        void DrawRightPanel(Rect area)
        {
            var ctx = session.Ctx;
            GUI.Box(area, "", box);
            float x = area.x + 10, w = area.width - 20, y = area.y + 10;

            GUI.Label(new Rect(x, y, w, 26), "딸과 이야기하기 (턴마다 1번)", header);
            y += 30;
            bool canTalk = ConversationSystem.CanTalk(ctx);
            GUI.enabled = canTalk;
            float bw = (w - 10) / 3;
            if (GUI.Button(new Rect(x, y, bw, 32), "칭찬하기")) session.Talk("praise");
            if (GUI.Button(new Rect(x + bw + 5, y, bw, 32), "타이르기")) session.Talk("scold");
            if (GUI.Button(new Rect(x + 2 * (bw + 5), y, bw, 32), "이야기 듣기")) session.Talk("listen");
            GUI.enabled = true;
            y += 36;
            if (session.TalkResult != "")
            {
                GUI.Label(new Rect(x, y, w, 60), session.TalkResult, wrap);
                y += 60;
            }

            y += 6;
            var requests = ctx.State.World.OpenRequests;
            GUI.Label(new Rect(x, y, w, 26), $"의뢰함 ({requests.Count}/{session.Defs.Balance.Request.MaxOpen})", header);
            y += 28;
            if (requests.Count == 0)
            {
                GUI.Label(new Rect(x, y, w, 24), "맡은 의뢰가 없어요", dim);
                y += 26;
            }
            foreach (var open in requests)
            {
                var def = session.Defs.Requests.First(r => r.Id == open.RequestId);
                int left = open.ReceivedTurn + def.Deadline - ctx.State.Calendar.Turn;
                GUI.Label(new Rect(x, y, w, 44),
                          $"{session.GuestName(open.GuestId)} · 보상 {def.Reward} · {(left > 0 ? $"{left}턴 뒤 내가 처리" : "이번 턴 내가 처리")}\n{RequestLine(open.RequestId)}",
                          note);
                y += 48;
            }
            GUI.Label(new Rect(x, y, w, 40), "‘의뢰 맡기기’를 일정에 넣으면 딸이 해결하고 보너스를 받아요.", dim);

            var plan = session.Plan;
            int unused = plan.TotalLimit - plan.TotalUsed(session.Defs);
            float by = area.yMax - 150;
            GUI.Label(new Rect(x, by, w, 24), $"남은 AP {unused}" + (unused > 0 ? $" (1당 피로 {session.Defs.Balance.Schedule.UnusedApFatigue})" : ""), body);
            GUI.Label(new Rect(x, by + 24, w, 24), $"수업료 합계 {plan.PlannedCost(session.Defs)}", body);
            if (session.Notice != "") GUI.Label(new Rect(x, by + 50, w, 40), session.Notice, wrap);
            if (GUI.Button(new Rect(x, area.yMax - 56, w, 46), "이번 턴 진행"))
            {
                pickingBand = null;
                session.StartTurn();
            }
        }

        void DrawTopBar(string text, bool canSave)
        {
            GUI.Box(new Rect(0, 0, Width, 50), "", box);
            GUI.Label(new Rect(16, 10, 760, 30), text, header);
            if (canSave && GUI.Button(new Rect(Width - 330, 9, 100, 32), "저장")) session.OpenSlots(true);
            if (GUI.Button(new Rect(Width - 220, 9, 100, 32), "불러오기")) session.OpenSlots(false);
            if (GUI.Button(new Rect(Width - 110, 9, 100, 32), "타이틀")) session.ToTitle();
        }

        void DrawStatus(Rect area)
        {
            var ctx = session.Ctx;
            var child = ctx.State.Child;
            GUI.Box(area, "", box);
            float x = area.x + 10, w = area.width - 20, y = area.y + 10;
            GUI.Label(new Rect(x, y, w, 26), "능력치", header);
            y += 30;
            foreach (var stat in session.Defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup).OrderBy(s => s.Order))
            {
                child.Stats.TryGetValue(stat.Id, out int v);
                Line(x, ref y, w, stat.Name, v.ToString());
            }
            y += 8;
            Line(x, ref y, w, "피로", $"{child.Fatigue} / {session.Defs.Balance.Fatigue.CollapseAt}");
            Line(x, ref y, w, "유대", child.Bond.ToString());
            Line(x, ref y, w, "기분", MoodName(Progress.MoodStage(ctx)));
            y += 8;
            Line(x, ref y, w, "돈", ctx.State.Wallet.Money.ToString());
            Line(x, ref y, w, "가게 평판", $"{Progress.ReputationLevel(ctx)}단계");
            y += 12;
            GUI.Label(new Rect(x, y, w, 26), "손님", header);
            y += 30;
            foreach (var guest in session.Defs.Guests)
            {
                ctx.State.GuestRelations.TryGetValue(guest.Id, out int points);
                Line(x, ref y, w, guest.Name, $"친밀도 {Progress.IntimacyLevel(ctx, guest.Id)}단계 ({points})");
            }
        }

        void Line(float x, ref float y, float w, string label, string value)
        {
            GUI.Label(new Rect(x, y, w * 0.55f, 24), label, body);
            GUI.Label(new Rect(x + w * 0.55f, y, w * 0.45f, 24), value, body);
            y += 24;
        }

        // ── 턴 진행·결과 ──

        void DrawRunning()
        {
            DrawLog("하루가 지나가는 중…");
            var prompt = session.PendingPrompt;
            if (prompt == null) return;

            // 손님 스탠딩(표정 변화 없는 한 장짜리)을 창 왼쪽에 세운다. 공통 캔버스(1:2)를 그대로 맞춘다.
            string guest = session.PromptGuest(prompt);
            var picture = Art != null ? Art.Guest(guest) : null;
            var panel = picture != null ? new Rect(380, 300, Width - 420, 380) : new Rect(140, 300, Width - 280, 380);
            if (picture != null)
            {
                GUI.DrawTexture(new Rect(40, 40, 320, 640), picture, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(40, 680, 320, 30), session.GuestName(guest), header);
            }
            GUI.Box(panel, "", box);
            GUI.Box(panel, "", box);
            float x = panel.x + 20, w = panel.width - 40, y = panel.y + 16;
            foreach (var line in prompt.Lines)
            {
                GUI.Label(new Rect(x, y, w, 50), session.Text(line), wrap);
                y += 50;
            }
            y += 10;
            for (int i = 0; i < prompt.Options.Count; i++)
            {
                var option = prompt.Options[i];
                GUI.enabled = option.Available;
                string label = session.Text(option.Text) + (option.Available ? "" : $"   ({option.Hint})");
                if (GUI.Button(new Rect(x, y, w, 40), label)) session.Answer(i);
                GUI.enabled = true;
                y += 46;
            }
        }

        void DrawReport()
        {
            DrawLog("이번 턴에 있었던 일");
            bool ending = session.Game.Phase == TurnPhase.Ending;
            if (GUI.Button(new Rect(Width - 260, Height - 66, 240, 50), ending ? "진로 상담으로" : "다음 턴으로"))
                session.AfterReport();
        }

        void DrawLog(string caption)
        {
            GUI.Box(new Rect(0, 0, Width, 50), "", box);
            GUI.Label(new Rect(16, 10, 760, 30), caption, header);
            var lines = session.LogSnapshot();
            var area = new Rect(40, 64, Width - 80, Height - 150);
            GUI.Box(area, "", box);
            float h = Mathf.Max(area.height - 20, lines.Count * 28);
            logScroll = GUI.BeginScrollView(new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20), logScroll,
                                            new Rect(0, 0, area.width - 40, h));
            for (int i = 0; i < lines.Count; i++)
                GUI.Label(new Rect(0, i * 28, area.width - 40, 28), lines[i], body);
            GUI.EndScrollView();
        }

        // ── 엔딩 ──

        void DrawEnding()
        {
            DrawTopBar("진로 상담 — 어떤 길을 함께 고를까요?", true);
            var options = session.EndingOptions();
            var area = new Rect(140, 70, Width - 280, Height - 90);
            GUI.Box(area, "", box);
            endingScroll = GUI.BeginScrollView(new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20), endingScroll,
                                               new Rect(0, 0, area.width - 40, options.Count * 70 + 60));
            float y = 0, w = area.width - 40;
            GUI.Label(new Rect(0, y, w, 50), "고른 엔딩만 갤러리에 남아요. 엔딩 직전은 자동으로 저장되어 있어서, 나중에 불러와 다른 길을 고를 수도 있어요.", wrap);
            y += 56;
            foreach (var o in options)
            {
                GUI.enabled = o.Open;
                string label = o.Open
                    ? $"{o.Name}  (등급 {o.Grade}){(o.ChildWish ? "   ★ 아이의 바람" : "")}{(o.InGallery ? "   (본 엔딩)" : "")}"
                    : $"{o.Name}   — {o.Hint}";
                if (GUI.Button(new Rect(0, y, w, 60), label)) session.ChooseEnding(o.Id);
                GUI.enabled = true;
                y += 70;
            }
            GUI.EndScrollView();
            if (session.Notice != "") GUI.Label(new Rect(140, Height - 20, 800, 20), session.Notice, small);
        }

        void DrawRetrospective()
        {
            var result = session.EndingResult;
            GUI.Label(new Rect(0, 30, Width, 50), result.Name, title);
            var cg = new Rect(Width / 2 - 240, 100, 480, 200);
            GUI.Box(cg, $"[엔딩 그림 자리: {result.Cg}]", box);

            float y = 320, x = 200, w = Width - 400;
            foreach (var line in result.Epilogue)
            {
                GUI.Label(new Rect(x, y, w, 50), line, wrap);
                y += 52;
            }
            if (result.Memories.Count > 0)
            {
                GUI.Label(new Rect(x, y, w, 26), "기억 속 장면", header);
                y += 28;
                foreach (var memory in result.Memories)
                {
                    GUI.Label(new Rect(x + 10, y, w - 10, 44), "· " + memory, wrap);
                    y += 44;
                }
            }
            y += 8;
            GUI.Label(new Rect(x, y, w, 50), result.ParentLine, wrap);

            if (GUI.Button(new Rect(Width / 2 - 250, Height - 70, 240, 50), "엔딩 갤러리")) session.Page = Page.Gallery;
            if (GUI.Button(new Rect(Width / 2 + 10, Height - 70, 240, 50), "타이틀로")) session.ToTitle();
        }

        void DrawGallery()
        {
            GUI.Box(new Rect(0, 0, Width, 50), "", box);
            GUI.Label(new Rect(16, 10, 760, 30), $"엔딩 갤러리 ({session.Meta.EndingGallery.Count} / {session.Defs.Endings.Count})", header);
            if (GUI.Button(new Rect(Width - 110, 9, 100, 32), "타이틀")) session.ToTitle();

            var entries = session.Gallery();
            var area = new Rect(140, 70, Width - 280, Height - 90);
            galleryScroll = GUI.BeginScrollView(area, galleryScroll, new Rect(0, 0, area.width - 20, entries.Count * 90));
            float y = 0, w = area.width - 20;
            foreach (var (def, seen, hint) in entries)
            {
                GUI.Box(new Rect(0, y, w, 80), "", box);
                if (seen)
                {
                    GUI.Label(new Rect(16, y + 10, w - 32, 28), def.Name, header);
                    GUI.Label(new Rect(16, y + 40, w - 32, 36), session.Text(def.Epilogue.FirstOrDefault() ?? ""), note);
                }
                else
                {
                    GUI.Label(new Rect(16, y + 10, w - 32, 28), "???", header);
                    GUI.Label(new Rect(16, y + 40, w - 32, 36), hint == "" ? "아직 알 수 없어요" : $"힌트: {hint}", dim);
                }
                y += 90;
            }
            GUI.EndScrollView();
        }

        // ── 저장 칸 ──

        void DrawSlots()
        {
            GUI.Box(new Rect(0, 0, Width, 50), "", box);
            GUI.Label(new Rect(16, 10, 760, 30), session.SlotsForSave ? "어느 칸에 저장할까요?" : "어느 칸을 불러올까요?", header);
            if (GUI.Button(new Rect(Width - 110, 9, 100, 32), "돌아가기")) session.CloseSlots();

            var slots = session.Slots();
            var area = new Rect(240, 70, Width - 480, Height - 110);
            slotScroll = GUI.BeginScrollView(area, slotScroll, new Rect(0, 0, area.width - 20, slots.Count * 52));
            float y = 0, w = area.width - 20;
            foreach (var slot in slots)
            {
                bool manual = slot.Slot.StartsWith("manual");
                string name = slot.Slot == SaveStore.AutoSlot ? "자동(턴 시작)"
                    : slot.Slot == SaveStore.EndingSlot ? "자동(엔딩 직전)"
                    : $"{slot.Slot.Substring("manual".Length)}번";
                string info = slot.Exists
                    ? $"{name}   {slot.ChildName} · {Mathf.Min(slot.Turn, session.Defs.Balance.Prototype.Turns + 1)}턴 · {SeasonName(slot.Season)} · {slot.Age}세   ({slot.SavedAt})"
                    : $"{name}   비어 있음";
                bool usable = session.SlotsForSave ? manual : slot.Exists;
                GUI.enabled = usable;
                if (GUI.Button(new Rect(0, y, w, 46), info, small))
                {
                    if (session.SlotsForSave)
                    {
                        if (session.SaveManual(int.Parse(slot.Slot.Substring("manual".Length))) == null) session.CloseSlots();
                    }
                    else session.Load(slot.Slot);
                }
                GUI.enabled = true;
                y += 52;
            }
            GUI.EndScrollView();
            if (session.Notice != "") GUI.Label(new Rect(240, Height - 34, 800, 26), session.Notice, body);
        }

        // ── 글자 모양 ──

        internal static string SeasonName(string season) =>
            season == "spring" ? "봄" : season == "summer" ? "여름" : season == "autumn" ? "가을" : season == "winter" ? "겨울" : season;

        internal static string MoodName(string stage) => stage == "good" ? "좋음" : stage == "low" ? "처짐" : "보통";

        void SetupStyles()
        {
            if (styled) return;
            styled = true;
            // 한글이 보이도록 운영체제의 한글 글꼴을 쓴다.
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 18);
            GUI.skin.font = font;
            GUI.skin.button.fontSize = 17;
            GUI.skin.button.wordWrap = true;
            GUI.skin.textField.fontSize = 20;

            var ink = new Color(0.25f, 0.2f, 0.18f);
            // 줄 높이가 좁아도 글자 아래가 잘리지 않게 위아래 여백을 없애고 넘쳐도 그린다.
            body = new GUIStyle(GUI.skin.label)
            {
                font = font, fontSize = 17, padding = new RectOffset(2, 2, 0, 0), clipping = TextClipping.Overflow,
            };
            body.normal.textColor = ink;
            wrap = new GUIStyle(body) { wordWrap = true };
            small = new GUIStyle(GUI.skin.button) { font = font, fontSize = 14, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            dim = new GUIStyle(body) { fontSize = 15, wordWrap = true };
            dim.normal.textColor = new Color(0.5f, 0.45f, 0.42f);
            header = new GUIStyle(body) { fontSize = 20, fontStyle = FontStyle.Bold };
            title = new GUIStyle(body) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            subtitle = new GUIStyle(dim) { alignment = TextAnchor.MiddleCenter };
            note = new GUIStyle(body) { fontSize = 14, wordWrap = true };

            var paper = new Texture2D(1, 1);
            paper.SetPixel(0, 0, new Color(1f, 0.97f, 0.92f, 0.92f));
            paper.Apply();
            box = new GUIStyle(GUI.skin.box) { font = font, fontSize = 18, alignment = TextAnchor.MiddleCenter };
            box.normal.background = paper;
            box.normal.textColor = ink;
        }
    }
}
