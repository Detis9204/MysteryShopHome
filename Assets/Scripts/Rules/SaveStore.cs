using System;
using System.Collections.Generic;
using System.IO;
using MysteryShop.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// 규칙 11: 저장. GameState(한 회차)와 MetaProgress(전 회차)를 따로 JSON 파일로 쓴다.
// 저장 칸: auto(턴 시작), ending(엔딩 선택 직전), manual1~manualN(수동).
namespace MysteryShop.Rules
{
    public class SaveFile
    {
        public int Version = SaveStore.Version;
        public string SavedAt;
        public string Memo;      // 직접 저장 칸의 메모(없으면 null)
        public long Stamp;       // 저장 순서(클수록 나중). 예전 세이브는 0
        public GameState State;
    }

    public class SlotInfo
    {
        public string Slot;
        public bool Exists;
        public int Turn;
        public string Season;
        public int Age;
        public string ChildName;
        public string SavedAt;
        public string Memo;
        public int Money;
        public long Stamp;
        public bool TooNew;      // 이 게임보다 새 버전이 쓴 파일(불러올 수 없음)
    }

    public class SaveStore
    {
        // 저장 파일 형식 버전(2026-11-28). 형식이 바뀌면 1 올리고, 예전 버전을 고치는 단계를 Migrations에 더한다.
        // 상태에 칸만 더한 것은 버전을 올리지 않는다(없는 칸은 기본값으로 읽힘). 칸 이름·뜻이 바뀔 때만 올린다.
        public const int Version = 1;

        // 버전 n → n+1로 고치는 단계(JSON 그대로 손봄). 아직 없음
        static readonly Dictionary<int, Action<JObject>> Migrations = new Dictionary<int, Action<JObject>>();
        public const string AutoSlot = "auto";
        public const string EndingSlot = "ending";
        const string MetaFile = "meta.json";

        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            // 새로 만든 GameState의 빈 목록에 덧붙이지 않고 저장된 값으로 바꿔 끼운다.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        public readonly string Folder;

        public SaveStore(string folder)
        {
            Folder = folder;
        }

        public static string ManualSlot(int number) => $"manual{number}";

        public static string Serialize(GameState state) => JsonConvert.SerializeObject(state, Settings);

        public static GameState Deserialize(string json) => JsonConvert.DeserializeObject<GameState>(json, Settings);

        public void Save(string slot, GameState state, string memo = null)
        {
            Directory.CreateDirectory(Folder);
            var file = new SaveFile { SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Memo = memo, Stamp = NextStamp(), State = state };
            WriteSafely(PathOf(slot), JsonConvert.SerializeObject(file, Settings));
        }

        // 없는 칸이거나, 깨졌거나, 이 게임보다 새 버전이 쓴 파일이면 null
        public GameState Load(string slot)
        {
            var file = Read(slot);
            return file == null || file.Version > Version ? null : file.State;
        }

        public bool IsTooNew(string slot)
        {
            var file = Read(slot);
            return file != null && file.Version > Version;
        }

        public bool Exists(string slot) => File.Exists(PathOf(slot));

        // 저장할 때마다 커지는 값. 시계가 같은 값을 주어도(같은 순간의 두 저장) 순서가 남는다.
        static long lastStamp;
        static readonly object stampGate = new object();

        static long NextStamp()
        {
            lock (stampGate)
            {
                lastStamp = Math.Max(DateTime.UtcNow.Ticks, lastStamp + 1);
                return lastStamp;
            }
        }

        // 저장한 때(파일 시각). 이어하기가 가장 최근 칸을 고를 때 쓴다.
        public DateTime WrittenAt(string slot) => Exists(slot) ? File.GetLastWriteTimeUtc(PathOf(slot)) : DateTime.MinValue;

        public void Delete(string slot)
        {
            if (Exists(slot)) File.Delete(PathOf(slot));
        }

        public SlotInfo Info(string slot)
        {
            var file = Read(slot);
            if (file == null) return new SlotInfo { Slot = slot };
            return new SlotInfo
            {
                Slot = slot,
                Exists = true,
                Turn = file.State.Calendar.Turn,
                Season = file.State.Calendar.Season,
                Age = file.State.Calendar.Age,
                ChildName = file.State.Profile.ChildName,
                SavedAt = file.SavedAt,
                Memo = file.Memo,
                Money = file.State.Wallet.Money,
                Stamp = file.Stamp,
                TooNew = file.Version > Version,
            };
        }

        public List<SlotInfo> AllSlots(int manualSlots)
        {
            var list = new List<SlotInfo> { Info(AutoSlot), Info(EndingSlot) };
            for (int i = 1; i <= manualSlots; i++) list.Add(Info(ManualSlot(i)));
            return list;
        }

        public void SaveMeta(MetaProgress meta)
        {
            Directory.CreateDirectory(Folder);
            WriteSafely(Path.Combine(Folder, MetaFile), JsonConvert.SerializeObject(meta, Settings));
        }

        // 파일이 없으면 빈 기록
        public MetaProgress LoadMeta()
        {
            string path = Path.Combine(Folder, MetaFile);
            if (!File.Exists(path)) return new MetaProgress();
            try
            {
                return JsonConvert.DeserializeObject<MetaProgress>(File.ReadAllText(path), Settings) ?? new MetaProgress();
            }
            catch (JsonException)
            {
                // 깨진 기록은 옆에 남겨 두고 빈 기록으로 시작한다(04 253). 게임이 켜지지 않는 것보다 낫다.
                string bad = path + ".bad";
                if (File.Exists(bad)) File.Delete(bad);
                File.Move(path, bad);
                return new MetaProgress();
            }
        }

        // 임시 파일에 다 쓴 뒤 바꿔 끼운다. 쓰는 중에 꺼져도 앞선 파일이 남는다.
        static void WriteSafely(string path, string text)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, text);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        SaveFile Read(string slot)
        {
            string path = PathOf(slot);
            if (!File.Exists(path)) return null;
            try
            {
                var json = JObject.Parse(File.ReadAllText(path));
                int version = json.Value<int?>("Version") ?? 1;
                if (version > Version) return new SaveFile { Version = version, State = json["State"]?.ToObject<GameState>(JsonSerializer.Create(Settings)) ?? new GameState() };
                for (int v = version; v < Version; v++)
                    if (Migrations.TryGetValue(v, out var migrate)) migrate(json);
                json["Version"] = Version;
                return json.ToObject<SaveFile>(JsonSerializer.Create(Settings));
            }
            catch (JsonException)
            {
                return null;   // 깨진 파일은 빈 칸으로 본다
            }
        }

        string PathOf(string slot) => Path.Combine(Folder, slot + ".json");
    }
}
