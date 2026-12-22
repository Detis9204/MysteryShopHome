using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.Rules;
using UnityEngine;
using UnityEngine.UIElements;

// 딸의 상태(4-8, 시안 10)와 손님 도감(4-9, 시안 11), 가족 앨범 창.
namespace MysteryShop.Presentation.UI
{
    // 능력치 다각형 그래프(능력치 표 display = graph인 것). 값은 이번 연령 단계 상한에 대한 비율.
    public class RadarChart : VisualElement
    {
        readonly float[] values;
        static readonly Color Line = new Color32(0xD6, 0xC6, 0xA6, 0xFF);
        static readonly Color Fill = new Color32(0xE8, 0xC2, 0x8E, 0xE6);
        static readonly Color Edge = new Color32(0xA8, 0x5C, 0x1E, 0xFF);
        const float MinShown = 0.1f;

        public RadarChart(float[] values)
        {
            this.values = values;
            generateVisualContent += Draw;
        }

        public static Vector2 Corner(int i, int n, Vector2 center, float radius)
        {
            float angle = -Mathf.PI / 2 + i * 2 * Mathf.PI / n;
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        void Draw(MeshGenerationContext mgc)
        {
            int n = values.Length;
            if (n < 3) return;
            var rect = contentRect;
            var center = rect.center;
            float radius = Mathf.Min(rect.width, rect.height) / 2 - 4;
            var p = mgc.painter2D;
            p.lineWidth = 2;
            foreach (float ring in new[] { 1f, 0.5f })
            {
                p.strokeColor = Line;
                p.BeginPath();
                for (int i = 0; i < n; i++)
                {
                    var c = Corner(i, n, center, radius * ring);
                    if (i == 0) p.MoveTo(c); else p.LineTo(c);
                }
                p.ClosePath();
                p.Stroke();
            }
            p.fillColor = Fill;
            p.strokeColor = Edge;
            p.lineWidth = 3;
            p.BeginPath();
            for (int i = 0; i < n; i++)
            {
                // 값이 낮은 1년차에도 모양이 보이게 상한의 10%보다 작게 그리지 않는다(04 247, 화면 그리기 값)
                var c = Corner(i, n, center, radius * Mathf.Max(MinShown, Mathf.Clamp01(values[i])));
                if (i == 0) p.MoveTo(c); else p.LineTo(c);
            }
            p.ClosePath();
            p.Fill();
            p.Stroke();
        }
    }

    public partial class MainView
    {
        bool statusNumbers;   // 상태 화면의 ‘숫자로 보기’(설정의 ‘숫자 자세히’가 켜져 있으면 처음부터 켬)

        // ── 딸의 상태 ──

        VisualElement StatusScreen()
        {
            var ctx = S.Ctx;
            var child = ctx.State.Child;
            var cal = ctx.State.Calendar;
            bool numbers = statusNumbers || S.ShowNumbers;
            var scene = Ui.Box("fill", "scene-wall");
            // 배경: 딸의 방(단계마다 1장)을 흐리게, 소품 칸은 가장 높은 능력치(시안 20). 그림이 없으면 안내 글.
            var room = Art(AppearanceResolver.Room(ctx));
            var prop = Art(AppearanceResolver.RoomProp(ctx));
            if (room == null) scene.Add(Backdrop());   // 딸의 방 그림 전에는 흐린 가게(docs/08-ui.md 5-1-2)
            if (room != null)
            {
                var back = Picture(Ui.Box("fill"), room);
                back.style.opacity = 0.45f;
                scene.Add(back);
            }
            if (room != null && prop != null) scene.Add(Picture(Place(Ui.Box(), 470, 640, 260, 260), prop));   // 소품은 방 그림 안에 놓이는 것이라 방 그림이 있을 때만(바닥 없이 뜨지 않게)
            if (room == null || prop == null)
                scene.Add(DevNote($"[배경: 딸의 방 · {Words.Stage(S.Defs, cal.AgeStage)} · 흐리게 — 소품 칸: {TopStatName()}]", 36, 100, 900));
            scene.Add(DaughterStage(375));

            var hud = Place(Ui.Box("hud"), 30, 27, 1860, 60);
            hud.Add(Pill($"{ctx.State.Profile.ChildName}  {cal.Age}세 · {Words.Stage(S.Defs, cal.AgeStage)}"));
            hud.Add(Ui.Box("spacer"));
            var toggle = Ui.PillButton("숫자로 보기", () => { statusNumbers = !statusNumbers; Refresh(); });
            if (numbers) toggle.AddToClassList("pill-on");
            hud.Add(toggle);
            hud.Add(Ui.PillButton("앨범", () => Open(Window.Album)));
            hud.Add(Ui.PillButton("닫기", () => Open(Window.None)));
            scene.Add(hud);

            // 가운데: 능력치 모양
            var graphStats = S.Defs.Stats.Where(s => s.Display == "graph").OrderBy(s => s.Order).ToList();
            var shape = Place(Ui.Box("card", "col", "card-main"), 735, 114, 675, 840);   // 원목 틀은 이 판 하나(08 5-0-2)
            shape.Add(Ui.Heading($"{ctx.State.Profile.ChildName}의 모양"));
            shape.Add(Ui.Text($"{TopStatName()} 쪽으로 자라는 중이에요", "text-soft", "text-sub"));
            var values = graphStats.Select(s =>
            {
                child.Stats.TryGetValue(s.Id, out int v);
                return v / (float)Cap(s, cal.AgeStage);
            }).ToArray();
            var chartArea = Ui.Box();
            chartArea.style.position = Position.Relative;
            chartArea.style.width = 600;
            chartArea.style.height = 560;
            chartArea.style.marginTop = 16;
            var chart = Place(new RadarChart(values), 120, 40, 360, 460);
            chartArea.Add(chart);
            var center = new Vector2(300, 270);
            for (int i = 0; i < graphStats.Count; i++)
            {
                var stat = graphStats[i];
                var at = RadarChart.Corner(i, graphStats.Count, center, 245);
                child.Stats.TryGetValue(stat.Id, out int v);
                string label = numbers ? $"{stat.Name} {v}/{Cap(stat, cal.AgeStage)}" : stat.Name;
                chartArea.Add(Place(Ui.Text(label, "text-sub", "text-center"), at.x - 90, at.y - 16, 180, 32));
            }
            shape.Add(chartArea);
            if (numbers) shape.Add(Ui.Text(NumberDetails(), "text-soft", "text-small"));
            else shape.Add(Ui.Text("‘숫자로 보기’를 켜면 값과 성향·특성·숙련이 나와요", "text-soft", "text-small"));
            scene.Add(shape);

            // 오른쪽: 컨디션, 가까워진 엔딩, 요즘 하루는
            var right = Place(Ui.Box("col"), 1440, 114, 435, 900);
            var condition = Ui.Box("card", "col", "card-narrow");
            condition.Add(Ui.Heading("컨디션"));
            condition.Add(Spaced(GaugeLine("피로", GameDefinitions.FatigueId, child.Fatigue, S.Defs.Balance.Fatigue.CollapseAt, new Color32(0xC9, 0x74, 0x3E, 0xFF), numbers)));
            condition.Add(GaugeLine("유대", GameDefinitions.BondId, child.Bond, System.Math.Max(100, child.Bond), new Color32(0x5B, 0x6F, 0xA8, 0xFF), numbers));
            // 능력치표에 더한 그 밖의 관리 게이지(04 269)
            foreach (var extra in S.Defs.Stats.Where(x => x.Group == GameDefinitions.GaugeGroup && x.Id != GameDefinitions.FatigueId && x.Id != GameDefinitions.BondId).OrderBy(x => x.Order))
                condition.Add(GaugeLine(extra.Name, extra.Id, GaugeAccess.Get(ctx, extra.Id), extra.Max, new Color32(0x5B, 0x6F, 0xA8, 0xFF), numbers));
            if (numbers) condition.Add(Ui.Text($"기분 {MoodName(Progress.MoodStage(ctx))} ({child.Mood})", "text-soft", "text-sub"));
            right.Add(condition);

            var near = Spaced(Ui.Box("card", "col", "card-narrow"));
            near.Add(Ui.Heading("가까워진 엔딩"));
            var nearList = S.Game.NearEndings();
            if (nearList == null)
                near.Add(Spaced(Ui.Text($"{Words.Stage(S.Defs, S.Defs.Balance.Hint.NearEndingFrom)}부터 보여요. 지금은 {ctx.State.Profile.ChildName}가 무엇을 좋아하는지 지켜봐 주세요.", "text-sub")));
            else
                foreach (var o in nearList) near.Add(Spaced(Ui.Text($"{(o.Open ? "● " : "○ ")}{o.Name}{(o.Open ? "" : $" — {(S.ShowNumbers ? o.HintNumbers : o.Hint)}")}", "text-sub")));
            right.Add(near);

            var days = Spaced(Ui.Box("card", "col", "card-narrow"));
            days.Add(Ui.Heading($"요즘 {ctx.State.Profile.ChildName}는"));
            days.Add(Spaced(Ui.Text(RecentDays(), "text-sub")));
            var pain = S.Defs.Balance.GrowingPains.Find(p => p.Id == ctx.State.Child.GrowingPain);   // 성장통(규칙 3-1): 이름만, 숫자 없이
            if (pain != null) days.Add(Spaced(Ui.Text(pain.Name, "text-sub", "text-accent")));
            right.Add(days);
            scene.Add(right);
            return scene;
        }

        static int Cap(StatDef stat, string stage) =>
            stat.Cap != null && stat.Cap.TryGetValue(stage, out int c) ? c : stat.Max;

        string TopStatName()
        {
            var child = S.Ctx.State.Child;
            var top = S.Defs.Stats.Where(s => s.Group != GameDefinitions.GaugeGroup)
                .OrderByDescending(s => child.Stats.TryGetValue(s.Id, out int v) ? v : 0).FirstOrDefault();
            return top?.Name ?? "";
        }

        // 피로·유대 한 줄: 막대 + 말(기본) 또는 숫자(‘숫자로 보기’, 08 원칙·04 188)
        VisualElement GaugeLine(string name, string gauge, int value, int max, Color color, bool numbers)
        {
            var line = Ui.Box("stat-line", "condition-line").With(Ui.Text(name, "stat-name"), Ui.Bar(value, max, color));
            line.Add(Ui.Text(numbers ? $"{value}" : GaugeWord(gauge, value), "condition-value"));
            return line;
        }

        // balance presentation.gaugeWords에서 값이 넘는 가장 높은 말(없으면 빈 글)
        string GaugeWord(string gauge, int value)
        {
            var words = S.Defs.Balance.Presentation.GaugeWords;   // [조정값] presentation.gaugeWords
            if (words == null || !words.TryGetValue(gauge, out var list)) return "";
            return list.Where(w => value >= w.Min).OrderByDescending(w => w.Min).Select(w => w.Word).FirstOrDefault() ?? "";
        }

        // 최근 몇 턴 가장 많이 한 활동 두 가지를 말로
        string RecentDays()
        {
            var counts = S.Ctx.State.Reports.SelectMany(r => r.Activities)
                .GroupBy(id => id).OrderByDescending(g => g.Count()).Take(2)
                .Select(g => S.Defs.FindActivity(g.Key)?.Name).Where(n => n != null).ToList();
            return counts.Count == 0 ? "이제 막 이 동네에 왔어요" : $"{string.Join("과(와) ", counts)}를 자주 해요";
        }

        // 숫자로 보기: 성향·특성·숙련
        string NumberDetails()
        {
            var child = S.Ctx.State.Child;
            var parts = new List<string>();
            if (child.Tendencies.Count > 0) parts.Add("성향 " + string.Join(", ", child.Tendencies.Select(p => MysteryShop.Rules.TendencySystem.Describe(S.Defs, p.Key, p.Value))));
            parts.Add(child.Traits.Count > 0 ? "특성 " + string.Join(", ", child.Traits.Select(t => S.Defs.FindTrait(t)?.Name ?? t)) : "특성 없음");
            if (child.Mastery.Count > 0)
                parts.Add("숙련 " + string.Join(", ", child.Mastery.Select(p => $"{S.Defs.FindActivity(p.Key)?.Name ?? p.Key} {p.Value}단계")));
            return string.Join("\n", parts);
        }

        // ── 가족 앨범: 생일 사진 ──

        VisualElement AlbumWindow()
        {
            var dialog = Dialog("가족 앨범", "닫기", () => Open(Window.Status));
            dialog.style.width = 1200;
            var album = S.Ctx.State.Album;
            if (album.Count == 0) dialog.Add(Spaced(Ui.Text("생일이 오면 첫 사진을 찍어요.", "text-soft")));
            var row = Spaced(Ui.Box("row"));
            row.style.flexWrap = Wrap.Wrap;
            foreach (var photo in album)
            {
                var card = PhotoCard(album, photo, 200);
                card.style.marginRight = 16;
                card.style.marginBottom = 16;
                row.Add(card);
            }
            dialog.Add(row);
            return Ui.Box("overlay").With(dialog);
        }

        // 생일 사진 칸(04 262): 그 계절의 흐린 가게 + 그날 옷의 딸(윗몸) 위에 즉석 사진 틀, 아래 여백에 나이. 틀 그림은 480×600, 사진 창은 왼 30·위 30·너비 420·높이 440
        VisualElement PhotoCard(IReadOnlyList<MysteryShop.State.AlbumPhoto> album, MysteryShop.State.AlbumPhoto photo, float width, bool tape = false)
        {
            var card = Ui.Box("photo-card");
            card.style.width = width;
            card.style.height = width * 600f / 480f;
            var window = Ui.Box("photo-window");
            var shop = Art(ArtName(ArtNames.ShopBlur, ("season", photo.Season)));
            if (shop != null)
            {
                var back = Ui.Box("fill", "backdrop-picture");
                back.style.backgroundImage = RetroLook.Of(shop);
                window.Add(back);
            }
            // 그날 가게에 보이던 장식(04 272): 딸 뒤 양옆 아래에 작게. 그림이 있는 것만, 새로 생긴 것 먼저(PhotoDecor.Pick)
            var props = PhotoDecor.Pick(S.Defs, album, photo)
                .Select(d => Art(d.Image)).Where(found => found != null)
                .Take(S.Defs.Balance.Presentation.PhotoDecorMax).ToList();   // [조정값] presentation.photoDecorMax
            for (int i = 0; i < props.Count; i++)
            {
                var prop = Ui.Box("photo-prop");
                prop.style.left = Length.Percent(i % 2 == 0 ? 1 : 77);
                prop.style.bottom = Length.Percent(2 + 23 * (i / 2));
                prop.style.backgroundImage = RetroLook.Of(props[i]);
                window.Add(prop);
            }
            // 그날 입은 옷의 스탠딩 → 그림이 없으면 그 계절 평상복 → 계절을 뺀 평상복(AppearanceResolver와 같은 순서)
            var worn = S.Defs.Outfits.FirstOrDefault(o => o.Id == photo.Outfit);
            var names = new List<string>();
            if (worn != null) names.Add(worn.Image.Replace("_outfit_", "_stand_"));
            var casual = OutfitRules.CasualFor(S.Defs, photo.AgeStage, photo.Season);
            if (casual != null) names.Add(casual.Image.Replace("_outfit_", "_stand_"));
            names.AddRange(CharacterArt.DaughterNames(photo.AgeStage, S.Defs.Balance.Wardrobe.DefaultOutfit, photo.Season, S.Defs.Balance.Wardrobe));
            var figure = names.Select(Art).FirstOrDefault(found => found != null);
            if (figure != null) window.Add(FigurePicture(Ui.Box("photo-figure"), figure, photo.AgeStage));
            card.Add(window);
            card.Add(Ui.Box("fill", "photo-frame"));
            card.Add(Ui.Box("photo-caption").With(Ui.Text($"{photo.Age}세 생일", width >= 200 ? "text-sub" : "text-small", "text-center")));
            if (tape) card.Add(Ui.Box("photo-tape"));
            card.pickingMode = PickingMode.Ignore;
            return card;
        }

        // ── 손님 도감(시안 11) ──

        string dexTab = "all";
        string dexGuest;

        // 도감 묶음은 balance ui.guestGroups(탭·제목·잘 오는 때·손님 종류). 어느 묶음에도 없는 종류는 마지막 묶음으로
        const string DexAll = "all";
        System.Collections.Generic.List<GuestGroupDef> DexGroups => S.Defs.Balance.Ui?.GuestGroups ?? new System.Collections.Generic.List<GuestGroupDef>();
        GuestGroupDef DexGroup(GuestDef g) => DexGroups.FirstOrDefault(x => x.Kinds.Contains(g.Kind)) ?? DexGroups.LastOrDefault();

        bool Met(GuestDef g) => S.Ctx.State.GuestRelations.TryGetValue(g.Id, out int p) && p > 0 || S.Meta.GuestDex.Contains(g.Id);

        VisualElement GuestDex()
        {
            var guests = S.Defs.Guests;
            var scene = PaperScene();
            var hud = TopBar("손님 도감");
            foreach (var (id, name) in new[] { (DexAll, "전체") }.Concat(DexGroups.Select(x => (x.Id, x.Tab))))
            {
                string label = id == DexAll ? $"{name} {guests.Count(Met)}/{guests.Count}" : name;
                var tabButton = Ui.PillButton(label, () => { dexTab = id; Refresh(); });
                if (dexTab == id) tabButton.AddToClassList("pill-on");
                hud.Add(tabButton);
            }
            hud.Add(Ui.Box("spacer"));
            hud.Add(Ui.PillButton("닫기", () => Open(Window.None)));
            scene.Add(hud);

            var left = Place(new ScrollView(ScrollViewMode.Vertical), 48, 120, 900, 920);
            left.AddToClassList("card");
            left.AddToClassList("card-main");   // 원목 틀은 이 판 하나(08 5-0-2)
            foreach (var (group, groupName) in DexGroups.Select(x => (x.Id, x.Name)))
            {
                if (dexTab != DexAll && dexTab != group) continue;
                var members = guests.Where(g => DexGroup(g)?.Id == group).ToList();
                if (members.Count == 0) continue;
                left.Add(Ui.Text(groupName, "text-sub", "dex-heading"));
                var row = Ui.Box("row");
                row.style.flexWrap = Wrap.Wrap;
                foreach (var g in members) row.Add(DexCard(g));
                left.Add(row);
            }
            scene.Add(left);
            var detail = Place(DexDetail(), 975, 120, 897, 920);
            if (dexGuest == null) detail.style.height = StyleKeyword.Auto;   // 고른 손님이 없으면 내용만큼(04 214)
            scene.Add(detail);
            return scene;
        }

        Button DexCard(GuestDef g)
        {
            bool met = Met(g);
            var card = Ui.CardButton(() => { dexGuest = g.Id; Refresh(); }, dexGuest == g.Id, null, "card-act");
            card.style.width = 154;
            card.style.height = 226;
            card.style.marginRight = 6;
            card.style.marginBottom = 8;
            string condition = met ? $"친밀 {Progress.IntimacyLevel(S.Ctx, g.Id)}"
                : ContentText.Condition(S.Ctx, g.Visit, false);
            var art = Ui.Box("card-art");
            art.style.overflow = Overflow.Hidden;
            // 손님 전신 그림(2026-12-09): 아직 못 만난 손님은 어두운 실루엣으로. 글자 아래 칸에만 깐다
            var picture = screen.Art != null ? screen.Art.Guest(g.Id) : null;
            if (picture != null)
            {
                var figure = Ui.Box("daughter-art");
                figure.pickingMode = PickingMode.Ignore;
                figure.style.position = Position.Absolute;
                figure.style.left = 0; figure.style.right = 0; figure.style.bottom = 0;
                // 몸이 작아 투명 여백이 큰 그림(까망이)은 도감에서만 따로 키운다: balance ui.dexFigures(그림 이름 → 높이·바닥)
                var fit = S.Defs.Balance.Ui.DexFigures;
                if (fit != null && fit.TryGetValue(picture.name, out var own))
                {
                    figure.style.height = own.Height;
                    figure.style.bottom = own.Bottom;
                }
                else figure.style.top = Length.Percent(42);
                figure.style.backgroundImage = RetroLook.Of(picture);
                if (!met) figure.style.unityBackgroundImageTintColor = new Color(0.24f, 0.18f, 0.15f, 0.85f);
                art.Add(figure);
            }
            var note = Ui.Text(met ? condition : (condition == "" ? "가게 일을 해 봐요" : condition));
            note.style.position = Position.Absolute;
            note.style.left = 10; note.style.right = 8; note.style.top = 6;
            art.Add(note);
            card.Add(art);
            card.Add(Ui.Box("card-name").With(Ui.Text(met ? g.Name : "???")));
            return card;
        }

        VisualElement DexDetail()
        {
            var card = Ui.Box("card", "col");
            var g = S.Defs.Guests.FirstOrDefault(x => x.Id == dexGuest);
            if (g == null || !Met(g))
            {
                bool anyMet = S.Defs.Guests.Any(Met);
                card.Add(Ui.Text(g != null ? "아직 만나지 못한 손님이에요" : anyMet ? "왼쪽에서 손님을 골라요" : "아직 만난 손님이 없어요", "text-head"));
                if (!anyMet)   // 빈 화면 안내(04 254)
                    card.Add(Spaced(Ui.Text("가게 일을 하다 보면 손님을 만나요. 만난 손님은 여기에서 이야기를 다시 볼 수 있어요.", "text-soft")));
                return card;
            }
            var head = Ui.Box("row");
            head.Add(GuestArtInline(g.Id));
            var info = Ui.Box("col", "grow");
            info.Add(Ui.Text(g.Name, "text-big"));
            info.Add(Ui.Text(GuestKindName(g.Kind), "text-soft", "text-sub"));
            info.Add(Spaced(Ui.Text($"친밀도 {Hearts(g.Id)}", "text-sub")));
            var liked = S.Defs.Items.FirstOrDefault(i => i.Id == g.Likes);
            info.Add(Ui.Text($"좋아하는 것 · {(liked?.Name ?? "?")}", "text-sub"));
            info.Add(Ui.Text($"잘 오는 때 · {DexGroup(g)?.When}", "text-sub"));
            head.Add(info);
            card.Add(head);

            // 다음 친밀도 단계 힌트(규칙 10). 숫자는 ‘숫자 자세히’를 켰을 때만
            var next = Spaced(Ui.Box("wrap-card"));
            foreach (var hint in HintSystem.NextIntimacy(S.Ctx, g.Id, S.ShowNumbers)) next.Add(Ui.Text(hint, "text-sub"));
            card.Add(next);

            card.Add(Spaced(Ui.Heading("이야기")));
            var world = S.Ctx.State.World;
            foreach (var pair in g.Episodes.OrderBy(p => int.Parse(p.Key)))
            {
                var ev = S.Defs.FindEvent(pair.Value);
                bool seen = world.EventLastTurn.ContainsKey(pair.Value) || S.Meta.SeenEvents.Contains(pair.Value);
                string first = ev?.Lines.FirstOrDefault() ?? "";
                string line = seen ? $"{pair.Key}화  「{Short(S.Text(first))}」" : $"{pair.Key}화 · ???   친밀도 {pair.Key}에서 열림";
                card.Add(Spaced(Ui.Box("wrap-card").With(Ui.Text(line, seen ? "text-sub" : "text-soft"))));
            }
            int total = S.Defs.Requests.Count(r => r.Guest == g.Id);
            int open = world.OpenRequests.Count(o => o.GuestId == g.Id);
            card.Add(Spaced(Ui.Text($"받은 의뢰 · 진행 중 {open} / 이 손님의 의뢰 {total}", "text-sub")));
            return card;
        }

        static string Short(string text) => text.Length > 22 ? text.Substring(0, 22) + "…" : text;

        string GuestKindName(string kind) => Word(Words.GuestKind, kind);

        VisualElement GuestArtInline(string guestId)
        {
            var picture = screen.Art != null ? screen.Art.Guest(guestId) : null;
            var box = Ui.Box(picture != null ? "daughter-art" : "art-spot");
            box.style.position = Position.Relative;
            box.style.width = 220;
            box.style.height = 300;
            box.style.marginRight = 24;
            if (picture != null) box.style.backgroundImage = RetroLook.Of(picture);
            else box.Add(Ui.Text(S.GuestName(guestId), "text-center"));
            AddGuestFace(box, guestId);
            return box;
        }
    }
}
