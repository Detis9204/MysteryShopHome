using System.Collections.Generic;
using MysteryShop.Common;
using MysteryShop.Definitions;

// 이벤트·의뢰의 선택지. 규칙 계층은 누가 고르는지 모른다(화면, 텍스트 실행, 테스트가 각자 IDecisionMaker를 넘긴다).
namespace MysteryShop.Rules
{
    public class ChoiceOption
    {
        public string Text;
        public bool Available;
        public string Hint;      // 고를 수 없을 때 보여 줄 한 줄(숫자 없음)
        public string Tag;       // 화면 표시: 능력치 id면 ‘○○ 충족·부족’, glad면 반가운 대답(데이터 선택지 tag)
        public string Condition; // 원래 조건 문자열(‘숫자 자세히’에서 숫자를 보일 때)
    }

    public class ChoicePrompt
    {
        public string SourceId;  // 이벤트 id 또는 의뢰 id
        public List<string> Lines = new List<string>();
        public List<ChoiceOption> Options = new List<ChoiceOption>();
    }

    public interface IDecisionMaker
    {
        // 고를 선택지 번호(0부터). 고를 수 없는 번호를 돌려주면 첫 번째로 고를 수 있는 것으로 바뀐다.
        int Choose(ChoicePrompt prompt);
    }

    // 고를 수 있는 첫 선택지를 고른다(텍스트 실행·테스트 기본값). 데이터는 조건 있는 좋은 선택지를 앞에 둔다.
    public class FirstAvailableDecider : IDecisionMaker
    {
        public int Choose(ChoicePrompt prompt) => prompt.Options.FindIndex(o => o.Available);
    }

    public static class ChoiceRunner
    {
        // 선택지를 보여 주고 고른 것의 효과를 적용한다. 고른 번호를 돌려준다(선택지가 없거나 모두 막혔으면 -1).
        public static int Present(GameContext ctx, IDecisionMaker decider, string sourceId, List<string> lines,
                                  List<ChoiceDef> choices)
        {
            if (choices.Count == 0) return -1;

            var names = NameTable.From(ctx.Defs);
            var prompt = new ChoicePrompt { SourceId = sourceId, Lines = lines };
            foreach (var choice in choices)
            {
                var condition = ConditionParser.Parse(choice.Condition, names).Root;
                bool available = condition.IsMet(ctx);
                prompt.Options.Add(new ChoiceOption
                {
                    Text = choice.Text,
                    Available = available,
                    Hint = available ? "" : condition.Describe(ctx),
                    Tag = choice.Tag,
                    Condition = choice.Condition,
                });
            }

            int first = prompt.Options.FindIndex(o => o.Available);
            if (first < 0)
            {
                ctx.Bus.Publish(new ContentWarning($"{sourceId}: 고를 수 있는 선택지가 없음"));
                return -1;
            }
            int pick = decider.Choose(prompt);
            if (pick < 0 || pick >= prompt.Options.Count || !prompt.Options[pick].Available) pick = first;

            EffectParser.Parse(choices[pick].Effects, names).Apply(ctx);
            return pick;
        }
    }
}
