using System.Collections.Generic;
using System.Linq;
using MysteryShop.Definitions;

namespace MysteryShop.Common
{
    // 이름표(balance ui.names): 데이터에 적는 분류·종류 id의 화면 이름. 새 분류·종류는 데이터에 이름만 더하면 된다.
    // 이름이 없는 id는 id 그대로 돌려준다(검사기가 빠진 이름을 오류로 잡는다).
    public static class Words
    {
        public const string Mood = "mood", MoodWhen = "moodWhen", StageGroup = "stage", ParentGroup = "parent",
            ActivityCategory = "activityCategory", ItemCategory = "itemCategory", ItemLead = "itemLead", ItemEffectLead = "itemEffectLead",
            OutfitKind = "outfitKind", EventKind = "eventKind", GuestKind = "guestKind",
            TalkKind = "talkKind", TalkLine = "talkLine", TalkStaging = "talkStaging",
            Gauge = "gauge", GaugeUp = "gaugeUp", GaugeDown = "gaugeDown";

        public static bool TryOf(GameDefinitions defs, string group, string id, out string name)
        {
            name = null;
            var names = defs.Balance.Ui?.Names;
            return names != null && id != null && names.TryGetValue(group, out var table) && table != null && table.TryGetValue(id, out name);
        }

        public static string Of(GameDefinitions defs, string group, string id) => TryOf(defs, group, id, out var name) ? name : id;

        // 없으면 빈 글(앞말처럼 없어도 되는 묶음)
        public static string OrEmpty(GameDefinitions defs, string group, string id) => TryOf(defs, group, id, out var name) ? name : "";

        public static IEnumerable<string> Ids(GameDefinitions defs, string group) =>
            defs.Balance.Ui?.Names != null && defs.Balance.Ui.Names.TryGetValue(group, out var table) && table != null
                ? table.Keys : Enumerable.Empty<string>();

        public static string Stage(GameDefinitions defs, string id) => Of(defs, StageGroup, id);

        // 부모 호칭: 모르는 값은 이름표의 첫 줄(엄마)
        public static string Parent(GameDefinitions defs, string id) =>
            TryOf(defs, ParentGroup, id, out var name) ? name : Of(defs, ParentGroup, Ids(defs, ParentGroup).FirstOrDefault());

        public static string ChildName(GameDefinitions defs, string typed) =>
            string.IsNullOrWhiteSpace(typed) ? defs.Balance.Ui?.DefaultChildName ?? "" : typed.Trim();

        // 저녁 시간대인가(balance schedule.bands.<id>.dusk)
        public static bool IsDusk(GameDefinitions defs, string band) =>
            band != null && defs.Balance.Schedule.Bands.TryGetValue(band, out var def) && def.Dusk;
    }

    // 그림 이름 틀(balance ui.artNames): "bg_shop_{time}" 같은 틀의 {자리}를 채워 그림 이름을 만든다
    public static class ArtNames
    {
        public const string Daughter = "daughter", Room = "room", RoomProp = "roomProp", Shop = "shop", ShopBlur = "shopBlur",
            Place = "place", ItemProp = "itemProp", Object = "object", Icon = "icon", StatIcon = "statIcon", GaugeIcon = "gaugeIcon";
        public static readonly string[] Keys = { Daughter, Room, RoomProp, Shop, ShopBlur, Place, ItemProp, Object, Icon, StatIcon, GaugeIcon };

        public static string Fill(string pattern, params (string key, string value)[] parts)
        {
            string name = pattern ?? "";
            foreach (var (key, value) in parts) name = name.Replace("{" + key + "}", value ?? "");
            return name;
        }

        public static string Of(GameDefinitions defs, string key, params (string key, string value)[] parts) =>
            Fill(defs.Balance.Ui?.ArtNames != null && defs.Balance.Ui.ArtNames.TryGetValue(key, out var pattern) ? pattern : "", parts);

        // 딸 한 장짜리 그림(balance wardrobe.standName)
        public static string Stand(WardrobeBalance wardrobe, string stage, string outfit) =>
            Fill(wardrobe?.StandName, ("stage", stage), ("outfit", outfit));
    }
}
