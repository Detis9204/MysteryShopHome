using System;
using System.Linq;
using MysteryShop.Definitions;
using MysteryShop.State;

// 공통 계층: 효과 객체(Command). 규칙은 docs/03-data-format.md의 IEffect 표를 따른다.
namespace MysteryShop.Common
{
    public interface IEffect
    {
        void Apply(GameContext ctx);

        // 설명 두 가지(03 힌트 생성 규칙): numbers가 false면 말(‘지성이 올라요’), true면 숫자(‘지성 +5’). 화면에 보일 필요가 없으면 빈 문자열
        string Describe(GameContext ctx, bool numbers);
    }

    public class ModifyStat : IEffect
    {
        readonly string stat; readonly int amount;
        public ModifyStat(string stat, int amount) { this.stat = stat; this.amount = amount; }
        public string Stat => stat;      // 스케줄 효과 미리보기가 읽음(2026-12-04)
        public int Amount => amount;

        public string Describe(GameContext ctx, bool numbers) => numbers ? $"{Hangul.StatName(ctx, stat)} {NumberText.Signed(amount)}" : $"{Hangul.Subject(Hangul.StatName(ctx, stat))} {(amount >= 0 ? "올라요" : "내려가요")}";
        public void Apply(GameContext ctx)
        {
            var def = ctx.Defs.FindStat(stat);
            var stats = ctx.State.Child.Stats;
            stats.TryGetValue(stat, out int current);

            int upper = def.Max;
            if (def.Cap != null && def.Cap.TryGetValue(ctx.State.Calendar.AgeStage, out int cap)) upper = cap;
            // 이미 상한을 넘은 값을 깎아내리지는 않는다.
            upper = Math.Max(upper, current);

            stats[stat] = Math.Max(def.Min, Math.Min(upper, current + amount));
        }
    }

    public class ModifyGauge : IEffect
    {
        readonly string gauge; readonly int amount;
        public ModifyGauge(string gauge, int amount) { this.gauge = gauge; this.amount = amount; }

        public string Describe(GameContext ctx, bool numbers) => numbers ? $"{NumberText.Gauge(ctx, gauge)} {NumberText.Signed(amount)}" : NumberText.GaugeWords(gauge, amount);
        public void Apply(GameContext ctx)
        {
            int min, max;
            if (gauge == GameDefinitions.MoodId)
            {
                min = ctx.Defs.Balance.Mood.Min;
                max = ctx.Defs.Balance.Mood.Max;
            }
            else
            {
                var def = ctx.Defs.FindStat(gauge);
                min = def.Min;
                max = def.Max;
            }
            GaugeAccess.Set(ctx, gauge, Math.Max(min, Math.Min(max, GaugeAccess.Get(ctx, gauge) + amount)));
        }
    }

    public class ShiftTendency : IEffect
    {
        readonly string axis; readonly int amount;
        public ShiftTendency(string axis, int amount) { this.axis = axis; this.amount = amount; }

        public string Describe(GameContext ctx, bool numbers) => axis == "center" ? (numbers ? $"가장 치우친 성향 {NumberText.Signed(amount)}" : "성향이 가운데로 돌아와요") : numbers ? $"성향 {NumberText.Axis(ctx, axis)} {NumberText.Signed(amount)}" : $"{NumberText.AxisSide(ctx, axis, amount)} 쪽으로 기울어요";
        public void Apply(GameContext ctx)
        {
            var range = ctx.Defs.Balance.Tendency;
            var tendencies = ctx.State.Child.Tendencies;
            string target = axis;
            int delta = amount;
            if (axis == "center")   // 타이르기: 가장 치우친 축을 0 쪽으로 |amount|칸(같으면 tendency.axes의 앞 축)
            {
                target = null;
                int widest = 0;
                foreach (var a in range.Axes)
                {
                    tendencies.TryGetValue(a.Id, out int v);
                    if (Math.Abs(v) > widest) { widest = Math.Abs(v); target = a.Id; }
                }
                if (target == null) return;
                tendencies.TryGetValue(target, out int now);
                delta = -Math.Sign(now) * Math.Min(Math.Abs(amount), Math.Abs(now));
            }
            tendencies.TryGetValue(target, out int current);
            tendencies[target] = Math.Max(range.Min, Math.Min(range.Max, current + delta));
        }
    }

    // 성장통 시작(규칙 3-1): 이미 있으면 새 성장통은 시작하지 않는다
    public class StartGrowingPain : IEffect
    {
        readonly string pain;
        public StartGrowingPain(string pain) { this.pain = pain; }
        public string Describe(GameContext ctx, bool numbers) => numbers ? $"성장통 ‘{ctx.Defs.Balance.GrowingPains?.FirstOrDefault(p => p.Id == pain)?.Name ?? pain}’" : "마음이 조금 복잡해져요";
        public void Apply(GameContext ctx)
        {
            var child = ctx.State.Child;
            if (!string.IsNullOrEmpty(child.GrowingPain)) return;
            if (ctx.Defs.Balance.GrowingPains.All(p => p.Id != pain)) return;
            child.GrowingPain = pain;
            child.GrowingPainTurns = 0;
            ctx.Bus.Publish(new GrowingPainChanged(pain, true, false));
        }
    }

    // 타이르기로 성장통을 풂(규칙 3-1): 풀리면 그 종류의 resolveEffects
    public class ClearGrowingPain : IEffect
    {
        public string Describe(GameContext ctx, bool numbers) => "마음이 풀려요";
        public void Apply(GameContext ctx)
        {
            var child = ctx.State.Child;
            string pain = child.GrowingPain;
            if (string.IsNullOrEmpty(pain)) return;
            child.GrowingPain = null;
            child.GrowingPainTurns = 0;
            ctx.Bus.Publish(new GrowingPainChanged(pain, false, false));
            var def = ctx.Defs.Balance.GrowingPains.FirstOrDefault(p => p.Id == pain);
            if (def != null) EffectParser.Parse(def.ResolveEffects, NameTable.From(ctx.Defs)).Apply(ctx);   // [조정값] growingPains.resolveEffects
        }
    }

    public class AddMoney : IEffect
    {
        readonly int amount;
        public AddMoney(int amount) { this.amount = amount; }

        public string Describe(GameContext ctx, bool numbers) => numbers ? $"돈 {NumberText.Signed(amount)}" : amount >= 0 ? "돈이 생겨요" : "돈이 들어요";
        public void Apply(GameContext ctx)
        {
            int next = ctx.State.Wallet.Money + amount;
            if (next < 0)
            {
                ctx.Bus.Publish(new ContentWarning($"돈이 모자라 적용하지 않음: {amount} (보유 {ctx.State.Wallet.Money})"));
                return;
            }
            ctx.State.Wallet.Money = next;
        }
    }

    public class AddItem : IEffect
    {
        readonly string item; readonly int amount;
        public AddItem(string item, int amount) { this.item = item; this.amount = amount; }

        public string Describe(GameContext ctx, bool numbers) => numbers ? $"{ctx.Defs.Items.FirstOrDefault(i => i.Id == item)?.Name ?? item} {NumberText.Signed(amount)}" : $"{Hangul.Object(ctx.Defs.Items.FirstOrDefault(i => i.Id == item)?.Name ?? item)} {(amount >= 0 ? "얻어요" : "써요")}";
        public void Apply(GameContext ctx)
        {
            // 의상 아이템은 소지품 대신 옷장에 그 복장을 넣는다(손님 옷 선물, 2026-11-26)
            var outfit = ctx.Defs.Items.FirstOrDefault(i => i.Id == item && i.Category == "outfit")?.Outfit;
            if (outfit != null)
            {
                if (amount > 0 && !ctx.State.Wardrobe.Owned.Contains(outfit)) ctx.State.Wardrobe.Owned.Add(outfit);
                return;
            }
            ctx.State.Inventory.TryGetValue(item, out int current);
            int next = current + amount;
            if (next < 0)
            {
                ctx.Bus.Publish(new ContentWarning($"아이템이 모자라 적용하지 않음: {item} {amount} (보유 {current})"));
                return;
            }
            ctx.State.Inventory[item] = next;
        }
    }

    public class AddIntimacy : IEffect
    {
        readonly string guest; readonly int amount;
        public AddIntimacy(string guest, int amount) { this.guest = guest; this.amount = amount; }
        public string Guest => guest;    // 스케줄 효과 미리보기가 읽음(2026-12-04)
        public int Amount => amount;

        public string Describe(GameContext ctx, bool numbers) => numbers ? $"{Hangul.GuestName(ctx, guest)} 친밀도 {NumberText.Signed(amount)}" : $"{Hangul.With(Hangul.GuestName(ctx, guest))} {(amount >= 0 ? "가까워져요" : "조금 멀어져요")}";
        public void Apply(GameContext ctx)
        {
            var relations = ctx.State.GuestRelations;
            relations.TryGetValue(guest, out int before);
            int after = Math.Max(0, before + amount);
            relations[guest] = after;

            int levelBefore = Progress.IntimacyLevelOf(ctx, before);
            int levelAfter = Progress.IntimacyLevelOf(ctx, after);
            var def = ctx.Defs.FindGuest(guest);

            // 한 번에 두 단계가 올라도 단계별 에피소드를 모두 예약한다.
            for (int level = levelBefore + 1; level <= levelAfter; level++)
            {
                if (def.Episodes.TryGetValue(level.ToString(), out string episode))
                    EventQueueAccess.Enqueue(ctx, episode);
                ctx.Bus.Publish(new IntimacyLevelRaised(guest, level));
            }
        }
    }

    public class AddReputation : IEffect
    {
        readonly int amount;
        public AddReputation(int amount) { this.amount = amount; }

        public string Describe(GameContext ctx, bool numbers) => numbers ? $"평판 {NumberText.Signed(amount)}" : amount >= 0 ? "가게가 더 알려져요" : "가게 평판이 조금 내려가요";
        public void Apply(GameContext ctx)
        {
            int before = Progress.ReputationLevel(ctx);
            ctx.State.Shop.ReputationPoints = Math.Max(0, ctx.State.Shop.ReputationPoints + amount);
            int after = Progress.ReputationLevel(ctx);
            if (after > before) ctx.Bus.Publish(new ReputationLevelRaised(after));
        }
    }

    public class SetFlag : IEffect
    {
        readonly string flag;
        public SetFlag(string flag) { this.flag = flag; }
        public string Describe(GameContext ctx, bool numbers) => "";
        public void Apply(GameContext ctx) => ctx.State.Flags.Add(flag);
    }

    public class ClearFlag : IEffect
    {
        readonly string flag;
        public ClearFlag(string flag) { this.flag = flag; }
        public string Describe(GameContext ctx, bool numbers) => "";
        public void Apply(GameContext ctx) => ctx.State.Flags.Remove(flag);
    }

    public class AddCount : IEffect
    {
        readonly string key; readonly int amount;
        public AddCount(string key, int amount) { this.key = key; this.amount = amount; }

        public string Describe(GameContext ctx, bool numbers) => "";
        public void Apply(GameContext ctx)
        {
            ctx.State.Counters.TryGetValue(key, out int current);
            ctx.State.Counters[key] = current + amount;
        }
    }

    public class GrantTrait : IEffect
    {
        readonly string trait;
        public GrantTrait(string trait) { this.trait = trait; }
        public string Describe(GameContext ctx, bool numbers) => numbers ? $"특성 ‘{ctx.Defs.FindTrait(trait)?.Name ?? trait}’" : $"‘{ctx.Defs.FindTrait(trait)?.Name ?? trait}’ 특성이 생겨요";
        public void Apply(GameContext ctx) => ctx.State.Child.Traits.Add(trait);
    }

    public class UnlockLocation : IEffect
    {
        readonly string location;
        public UnlockLocation(string location) { this.location = location; }
        public string Describe(GameContext ctx, bool numbers) => $"‘{ctx.Defs.Locations.FirstOrDefault(l => l.Id == location)?.Name ?? location}’에 갈 수 있어요";
        public void Apply(GameContext ctx) => ctx.State.World.UnlockedLocations.Add(location);
    }

    public class ScheduleEvent : IEffect
    {
        readonly string eventId;
        public ScheduleEvent(string eventId) { this.eventId = eventId; }
        public string Describe(GameContext ctx, bool numbers) => "";
        public void Apply(GameContext ctx) => EventQueueAccess.Enqueue(ctx, eventId);
    }

    public class AddMemory : IEffect
    {
        readonly string tag;
        public AddMemory(string tag) { this.tag = tag; }

        public string Describe(GameContext ctx, bool numbers) => "";
        public void Apply(GameContext ctx)
        {
            if (ctx.State.MemoryLog.Contains(tag)) return;
            ctx.State.MemoryLog.Add(tag);
            ctx.State.MemoryStage[tag] = ctx.State.Calendar.AgeStage;
        }
    }

    public class LockSlot : IEffect
    {
        readonly string activity;
        public LockSlot(string activity) { this.activity = activity; }
        public string Describe(GameContext ctx, bool numbers) => $"다음 계절 아침은 ‘{ctx.Defs.FindActivity(activity)?.Name ?? activity}’";
        public void Apply(GameContext ctx) => ctx.State.World.LockedSlot = activity;
    }

    static class EventQueueAccess
    {
        // 이미 줄 서 있는 이벤트는 다시 넣지 않는다.
        public static void Enqueue(GameContext ctx, string eventId)
        {
            var queue = ctx.State.World.EventQueue;
            if (queue.Any(e => e.EventId == eventId)) return;
            queue.Add(new ScheduledEvent { EventId = eventId, QueuedTurn = ctx.State.Calendar.Turn });
        }
    }
}
