using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;

// 규칙 3: 부모와의 대화. 딸이 할 말이 있을 때만 열린다(대화 풀 = 이벤트표 kind talk, timing plan).
// 대화 3종의 효과는 balance.json의 conversation.effects, 꺼내는 이야기는 이벤트표의 대사·효과를 따른다.
namespace MysteryShop.Rules
{
    public static class ConversationSystem
    {
        public const string Listen = "listen";
        public const string TalkKind = "talk";

        // 계획 단계 시작: 이번 턴에 딸이 꺼낼 이야기를 고른다. 없으면 이번 턴엔 대화가 열리지 않는다.
        // 조건이 있는 이야기 중 우선순위가 높은 것. 대화 없이 정해진 턴을 넘기면 조건 없는 일상 대화를 연다.
        public static string Prepare(GameContext ctx)
        {
            var world = ctx.State.World;
            int turn = ctx.State.Calendar.Turn;
            if (world.TalkOfferedTurn == turn) return world.TalkTopic;   // 이번 턴에 이미 골랐음(불러오기)
            world.TalkTopic = null;
            if (TutorialRules.IsLocked(ctx, TutorialRules.Talk)) return null;   // 튜토리얼: 대화가 열리는 턴 전(규칙 11)

            var talks = ctx.Defs.Events
                .Where(e => e.Kind == TalkKind && EventRules.Ready(ctx, e))
                .OrderBy(e => e.Priority)
                .ToList();
            var pick = talks.FirstOrDefault(e => !string.IsNullOrWhiteSpace(e.Condition) && EventRules.IsMet(ctx, e));
            if (pick == null && turn - world.TalkOfferedTurn > ctx.Defs.Balance.Conversation.MaxGap)   // [조정값] maxGap
                pick = talks.FirstOrDefault(e => string.IsNullOrWhiteSpace(e.Condition));
            if (pick == null) return null;

            world.TalkTopic = pick.Id;
            world.TalkOfferedTurn = turn;
            ctx.Bus.Publish(new TalkOffered
            {
                EventId = pick.Id,
                Line = TextVars.Apply(ctx, pick.Lines.FirstOrDefault() ?? ""),
                AgeStage = ctx.State.Calendar.AgeStage,
            });
            return pick.Id;
        }

        public static bool CanTalk(GameContext ctx) =>
            ctx.State.World.TalkTopic != null && ctx.State.World.TalkedTurn != ctx.State.Calendar.Turn;

        // 대화를 한다. 이야기 듣기면 hintPool에서 힌트 1줄을 무작위로 고른다. 할 수 없으면 이유를, 했으면 null을 돌려준다.
        public static string Talk(GameContext ctx, string kind, IList<string> hintPool)
        {
            var world = ctx.State.World;
            if (world.TalkTopic == null) return "지금은 딸이 꺼낼 이야기가 없어요";
            if (!CanTalk(ctx)) return "이번 턴에는 이미 이야기를 나눴어요";
            if (!ctx.Defs.Balance.Conversation.Effects.TryGetValue(kind, out var effects)) return $"알 수 없는 대화 '{kind}'";

            var names = NameTable.From(ctx.Defs);
            EffectParser.Parse(effects, names).Apply(ctx);
            var topic = ctx.Defs.FindEvent(world.TalkTopic);
            if (topic != null) EffectParser.Parse(topic.Effects, names).Apply(ctx);
            world.TalkedTurn = ctx.State.Calendar.Turn;
            world.EventLastTurn[world.TalkTopic] = ctx.State.Calendar.Turn;
            string hint = kind == Listen && hintPool.Count > 0 ? hintPool[GameRandom.Range(ctx.State, hintPool.Count)] : "";
            ctx.Bus.Publish(new ParentTalked { Kind = kind, Hint = hint, Topic = world.TalkTopic });
            return null;
        }
    }
}
