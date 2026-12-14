using System.IO;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine;

// 게임을 켜는 곳: 데이터 묶음을 읽고 저장 폴더를 정해 GameSession을 만든다. 화면은 모두 UI Toolkit(UI/MainView)이 그린다.
// 예전 M5 임시 IMGUI 화면은 2026-12-14 코드 정리 때 지웠다(M8에서 모든 화면을 옮긴 뒤 쓰이지 않음). 데이터 읽기 실패 글만 여기서 그린다.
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
        GUIStyle errorStyle;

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

        void Update() => session?.Update();

        // 데이터를 읽지 못했을 때만 그 이유를 글로 보인다(UI Toolkit 화면은 데이터가 있어야 뜨므로 여기서 직접 그린다).
        void OnGUI()
        {
            if (loadError == null) return;
            if (errorStyle == null)
            {
                // 한글이 보이도록 운영체제의 한글 글꼴을 쓴다.
                var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 18);
                errorStyle = new GUIStyle(GUI.skin.label) { font = font, fontSize = 17, wordWrap = true };
            }
            float scale = Mathf.Min(UnityEngine.Screen.width / Width, UnityEngine.Screen.height / Height);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.Label(new Rect(40, 40, Width - 80, 200), loadError, errorStyle);
        }

        // ── 화면 공통 낱말 ──

        internal static string SeasonName(string season) =>
            season == "spring" ? "봄" : season == "summer" ? "여름" : season == "autumn" ? "가을" : season == "winter" ? "겨울" : season;

        internal static string MoodName(string stage) => stage == "good" ? "좋음" : stage == "low" ? "처짐" : "보통";
    }
}
