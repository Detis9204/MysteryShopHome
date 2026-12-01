using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// 화면 둘러보기 캡처(개발용, docs/08-ui.md 9장). 실행 파일을 `-uiTour <폴더>`로 켜면 새 게임을 스스로 진행하며
// 화면마다 1920×1080 그림을 남기고 끝난다. 저장은 그 폴더 안의 saves/에만 쓴다(사용자 저장·갤러리를 건드리지 않음).
// 화면을 눈으로 확인하기 위한 도구라 규칙 계층에는 아무것도 더하지 않는다.
namespace MysteryShop.Presentation.UI
{
    public partial class MainView
    {
        public static string TourFolder()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-uiTour");
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        RenderTexture tourTarget;
        int tourIndex;
        string tourFolder;

        void StartTourIfAsked()
        {
            tourFolder = TourFolder();
            if (tourFolder == null) return;
            Directory.CreateDirectory(tourFolder);
            tourTarget = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var panel = GetComponent<UIDocument>().panelSettings;
            panel.targetTexture = tourTarget;
            panel.clearColor = true;
            StartCoroutine(Tour());
        }

        IEnumerator Settle(int frames = 3)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        IEnumerator Shot(string name)
        {
            Refresh();
            yield return Settle();
            yield return new WaitForEndOfFrame();
            var previous = RenderTexture.active;
            RenderTexture.active = tourTarget;
            var picture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            picture.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(tourFolder, $"{++tourIndex:00}_{name}.png"), picture.EncodeToPNG());
            Destroy(picture);
        }

        IEnumerator GoPage(Page page)
        {
            S.Page = page;
            yield return Settle();
        }

        IEnumerator Tour()
        {
            while (S == null || frame == null) yield return null;
            // -uiLarge: 설정 ‘글자 크게’를 켠 채로 둘러본다(넘치는 곳 찾기). 저장은 둘러보기 폴더 안 meta.json에만
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-uiLarge") >= 0) S.SetLargeText(true);
            yield return Settle(10);
            yield return Shot("title");
            newGameStep = 1; yield return Shot("newgame_parent");
            newGameStep = 2; yield return Shot("newgame_child");
            newGameStep = 3; yield return Shot("newgame_confirm");
            newGameStep = 0;

            S.NewGame(new NewGameSetup(), 42);
            yield return Settle(10);
            int turn = 0;
            while (S.Game != null && turn < 10)
            {
                turn++;
                if (S.Page == Page.Running) yield return RunTurn(turn);
                if (S.Page == Page.Report)
                {
                    yield return Shot($"t{turn}_report");
                    window = Window.SeasonDetail; yield return Shot($"t{turn}_report_detail");
                    window = Window.None;
                    S.AfterReport();
                    yield return Settle();
                }
                if (S.Page == Page.Ending) break;
                if (S.Page != Page.Planning) continue;

                view = View.Main; window = Window.None;
                yield return Shot($"t{turn}_main");
                if (turn == 1)
                {
                    foreach (var w in new[] { Window.Talk, Window.Status, Window.Album, Window.Guests, Window.Settings })
                    {
                        window = w;
                        yield return Shot($"t{turn}_{w.ToString().ToLower()}");
                    }
                    window = Window.Market;
                    foreach (var tab in new[] { "market", "wardrobe", "items" })
                    {
                        marketTab = tab;
                        yield return Shot($"t{turn}_market_{tab}");
                    }
                    marketTab = "market";
                    window = Window.None;
                    yield return GoPage(Page.Gallery);
                    archiveTab = "endings"; yield return Shot("archive_endings");
                    archiveTab = "diary"; yield return Shot("archive_diary");
                    yield return GoPage(Page.Planning);
                    S.OpenSlots(true); yield return Settle(); yield return Shot("slots_save");
                    S.CloseSlots(); yield return Settle();
                }

                // 스케줄: 빈 화면 → 칸마다 넣을 수 있는 첫 활동을 넣은 화면
                view = View.Schedule; window = Window.None;
                ResetSchedule();
                yield return Shot($"t{turn}_schedule_empty");
                foreach (var b in S.Plan.Bands.ToList())
                    for (int k = 0; k < 4; k++)
                    {
                        var activity = S.ActivitiesFor(b).FirstOrDefault(a => a.Targets != "request");
                        if (activity == null || S.Place(b, activity.Id) != null) break;
                    }
                yield return Shot($"t{turn}_schedule_full");
                S.StartTurn();
                yield return Settle();
            }

            if (S.Page == Page.Ending)
            {
                yield return Shot("ending_career");
                var pick = S.EndingOptions().FirstOrDefault();
                if (pick != null)
                {
                    retroStep = 0;
                    S.ChooseEnding(pick.Id);
                    yield return Settle();
                    for (int step = 0; step < 6 && S.Page == Page.Retrospective; step++)
                    {
                        retroStep = step;
                        yield return Shot($"retro_{step + 1}");
                    }
                }
            }
            Debug.Log($"화면 둘러보기 끝: {tourIndex}장 → {tourFolder}");
            Application.Quit();
        }

        // 대사가 한 자씩 다 나올 때까지 기다린다(DialoguePlayer, 2026-11-28). 화면은 0.2초마다 다시 그려져 이어서 나온다
        IEnumerator WaitLine()
        {
            float until = Time.unscaledTime + 2.5f;
            while (Time.unscaledTime < until)
            {
                Refresh();
                yield return null;
            }
        }

        // 하루 진행: 컷·선택지·이벤트 대화를 찍고 넘긴다(한 턴에 최대 8장)
        IEnumerator RunTurn(int turn)
        {
            int shots = 0;
            float nextShot = 0;
            while (S.Page == Page.Running)
            {
                var prompt = S.PendingPrompt;
                if (prompt != null)
                {
                    if (shots < 8) { shots++; yield return WaitLine(); yield return Shot($"t{turn}_run_choice{shots}"); }
                    S.Answer(prompt.Options.FindIndex(o => o.Available) is int i && i >= 0 ? i : 0);
                }
                else if (S.StoryEvent != null)
                {
                    if (shots < 8) { shots++; yield return WaitLine(); yield return Shot($"t{turn}_run_story{shots}"); }
                    S.ContinueStory();
                }
                else if (S.Festival != null)   // 축제 결과 장면(08 4-5-1)도 찍고 넘긴다
                {
                    yield return Shot($"t{turn}_run_festival");
                    S.ContinueStory();
                }
                else if (Time.unscaledTime >= nextShot && shots < 8)
                {
                    shots++;
                    nextShot = Time.unscaledTime + 4f;
                    yield return Shot($"t{turn}_run_cut{shots}");
                }
                yield return null;
                S.Update();
            }
            yield return Settle();
        }
    }
}
