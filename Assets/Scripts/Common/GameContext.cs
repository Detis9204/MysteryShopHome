using System;
using System.Collections.Generic;
using MysteryShop.Definitions;
using MysteryShop.State;

namespace MysteryShop.Common
{
    // 조건·효과가 읽고 쓰는 대상 묶음. 전역 대신 명시적으로 넘긴다.
    public class GameContext
    {
        public GameDefinitions Defs;
        public GameState State;
        public MetaProgress Meta;
        public GameEventBus Bus = new GameEventBus();

        public GameContext(GameDefinitions defs, GameState state, MetaProgress meta)
        {
            Defs = defs;
            State = state;
            Meta = meta;
        }
    }

    // 규칙 계층이 일어난 일을 알리는 창구(Observer). 화면은 구독만 한다.
    public class GameEventBus
    {
        readonly Dictionary<Type, List<Delegate>> handlers = new Dictionary<Type, List<Delegate>>();

        public void Subscribe<T>(Action<T> handler)
        {
            if (!handlers.TryGetValue(typeof(T), out var list))
                handlers[typeof(T)] = list = new List<Delegate>();
            list.Add(handler);
        }

        public void Publish<T>(T message)
        {
            if (!handlers.TryGetValue(typeof(T), out var list)) return;
            foreach (var handler in list.ToArray())
                ((Action<T>)handler)(message);
        }
    }

    public readonly struct ContentWarning
    {
        public readonly string Message;
        public ContentWarning(string message) { Message = message; }
    }

    // 성장통 상태가 바뀜(규칙 3-1): 시작 / 타이르기로 풀림 / 저절로 풀림
    public readonly struct GrowingPainChanged
    {
        public readonly string PainId;
        public readonly bool Started;
        public readonly bool Natural;
        public GrowingPainChanged(string painId, bool started, bool natural) { PainId = painId; Started = started; Natural = natural; }
    }

    public readonly struct ReputationLevelRaised
    {
        public readonly int Level;
        public ReputationLevelRaised(int level) { Level = level; }
    }

    public readonly struct IntimacyLevelRaised
    {
        public readonly string GuestId;
        public readonly int Level;
        public IntimacyLevelRaised(string guestId, int level) { GuestId = guestId; Level = level; }
    }

    // 포인트 → 단계, 난수처럼 조건과 효과가 함께 쓰는 계산.
    public static class Progress
    {
        public static int Level(int points, IList<int> thresholds, int maxLevel = int.MaxValue)
        {
            int level = 0;
            for (int i = 1; i < thresholds.Count && i <= maxLevel; i++)
                if (points >= thresholds[i]) level = i;
            return level;
        }

        public static int IntimacyLevel(GameContext ctx, string guestId)
        {
            ctx.State.GuestRelations.TryGetValue(guestId, out int points);
            return IntimacyLevelOf(ctx, points);
        }

        public static int IntimacyLevelOf(GameContext ctx, int points)
        {
            var balance = ctx.Defs.Balance;
            return Level(points, balance.Guest.IntimacyThresholds, balance.Prototype.IntimacyMaxLevel);
        }

        public static int ReputationLevel(GameContext ctx)
        {
            return Level(ctx.State.Shop.ReputationPoints, ctx.Defs.Balance.Guest.ReputationThresholds);
        }

        public static string MoodStage(GameContext ctx)
        {
            var mood = ctx.Defs.Balance.Mood;
            int value = ctx.State.Child.Mood;
            if (value >= mood.Good) return "good";
            if (value <= mood.Low) return "low";
            return "normal";
        }
    }

    // GameState의 RngState 하나만 쓰는 난수(xorshift32). 시드와 세이브로 결과가 재현된다.
    public static class GameRandom
    {
        public static uint Next(GameState state)
        {
            uint x = state.RngState == 0 ? 1u : state.RngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state.RngState = x;
            return x;
        }

        // 0 이상 max 미만의 정수
        public static int Range(GameState state, int max) => (int)(Next(state) % (uint)max);

        public static bool Roll(GameState state, int percent) => Range(state, 100) < percent;

        // min 이상 max 이하의 정수
        public static int Between(GameState state, int min, int max) => min + Range(state, max - min + 1);

        // 0 이상 1 미만의 실수
        public static double Unit(GameState state) => Next(state) / 4294967296.0;
    }
}
