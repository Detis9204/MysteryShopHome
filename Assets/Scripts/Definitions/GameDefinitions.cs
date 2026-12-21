using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace MysteryShop.Definitions
{
    // 표 전체를 한 묶음으로 들고 다니는 읽기 전용 정의 묶음.
    public class GameDefinitions
    {
        public const string MoodId = "mood";
        public const string FatigueId = "fatigue";
        public const string BondId = "bond";
        public const string GaugeGroup = "gauge";

        public List<StatDef> Stats { get; private set; }
        public List<ActivityDef> Activities { get; private set; }
        public List<GuestDef> Guests { get; private set; }
        public List<RequestDef> Requests { get; private set; }
        public List<EventDef> Events { get; private set; }
        public List<ItemDef> Items { get; private set; }
        public List<TraitDef> Traits { get; private set; }
        public List<PerkDef> Perks { get; private set; }
        public List<LocationDef> Locations { get; private set; }
        public List<EndingDef> Endings { get; private set; }
        public List<FlagPrefixDef> Flags { get; private set; }
        public List<DecorDef> Decor { get; private set; }
        public List<OutfitDef> Outfits { get; private set; }
        public List<BubbleDef> Bubbles { get; private set; }
        public List<SeasonDef> Seasons { get; private set; }
        public BalanceDef Balance { get; private set; }

        public StatDef FindStat(string id) => Stats.FirstOrDefault(s => s.Id == id);
        public GuestDef FindGuest(string id) => Guests.FirstOrDefault(g => g.Id == id);
        public TraitDef FindTrait(string id) => Traits.FirstOrDefault(t => t.Id == id);
        public PerkDef FindPerk(string id) => Perks.FirstOrDefault(p => p.Id == id);
        public ActivityDef FindActivity(string id) => Activities.FirstOrDefault(a => a.Id == id);
        public EventDef FindEvent(string id) => Events.FirstOrDefault(e => e.Id == id);
        public SeasonDef FindSeason(string id) => Seasons.FirstOrDefault(s => s.Id == id);

        // 종류의 동작(balance types). 표에 없는 종류는 아무 표시도 없는 것으로 본다(물건은 소지품에 남김)
        static readonly ItemCategoryDef PlainItem = new ItemCategoryDef { Keep = true };
        static readonly OutfitKindDef PlainOutfit = new OutfitKindDef();
        static readonly DecorKindDef PlainDecor = new DecorKindDef();
        public ItemCategoryDef ItemCategory(string id) => Balance.Types?.ItemCategories?.FirstOrDefault(c => c.Id == id) ?? PlainItem;
        public OutfitKindDef OutfitKind(string id) => Balance.Types?.OutfitKinds?.FirstOrDefault(k => k.Id == id) ?? PlainOutfit;
        public DecorKindDef DecorKind(string id) => Balance.Types?.DecorKinds?.FirstOrDefault(k => k.Id == id) ?? PlainDecor;

        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            // 표에 오타 난 열 이름이 조용히 무시되지 않게 한다.
            MissingMemberHandling = MissingMemberHandling.Error,
        };

        public static GameDefinitions LoadFromFolder(string folder)
        {
            return Load(table => File.ReadAllText(Path.Combine(folder, table + ".json")));
        }

        // readTable: 표 이름을 받아 JSON 문자열을 돌려준다. 테스트에서는 내용을 바꿔 끼운다.
        public static GameDefinitions Load(Func<string, string> readTable)
        {
            return new GameDefinitions
            {
                Stats = Read<List<StatDef>>(readTable, "stats"),
                Activities = Read<List<ActivityDef>>(readTable, "activities"),
                Guests = Read<List<GuestDef>>(readTable, "guests"),
                Requests = Read<List<RequestDef>>(readTable, "requests"),
                Events = Read<List<EventDef>>(readTable, "events"),
                Items = Read<List<ItemDef>>(readTable, "items"),
                Traits = Read<List<TraitDef>>(readTable, "traits"),
                Perks = Read<List<PerkDef>>(readTable, "perks"),
                Locations = Read<List<LocationDef>>(readTable, "locations"),
                Endings = Read<List<EndingDef>>(readTable, "endings"),
                Flags = Read<List<FlagPrefixDef>>(readTable, "flags"),
                Decor = Read<List<DecorDef>>(readTable, "decor"),
                Outfits = Read<List<OutfitDef>>(readTable, "outfits"),
                Bubbles = Read<List<BubbleDef>>(readTable, "bubbles"),
                Seasons = Read<List<SeasonDef>>(readTable, "seasons"),
                Balance = Read<BalanceDef>(readTable, "balance"),
            };
        }

        static T Read<T>(Func<string, string> readTable, string table)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(readTable(table), Settings);
            }
            catch (JsonException e)
            {
                throw new DataLoadException($"{table}.json: {e.Message}", e);
            }
        }
    }

    public class DataLoadException : Exception
    {
        public DataLoadException(string message, Exception inner) : base(message, inner) { }
    }
}
