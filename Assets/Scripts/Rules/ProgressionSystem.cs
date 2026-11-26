using System.Collections.Generic;
using System.Linq;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;

// 규칙 6·8·8-1: 연령 단계 전환, 장소 해금, 특성 부여. 턴이 끝나 달력이 넘어간 뒤에 부른다.
namespace MysteryShop.Rules
{
    public static class ProgressionSystem
    {
        // 턴 번호가 속한 연령 단계. 앞에서부터 단계의 턴 수를 더해 찾고, 목록을 넘으면 마지막 단계.
        public static string StageForTurn(GameDefinitions defs, int turn)
        {
            int end = 0;
            foreach (var stage in defs.Balance.Stages)
            {
                end += stage.Turns;
                if (turn <= end) return stage.Id;
            }
            return defs.Balance.Stages[defs.Balance.Stages.Count - 1].Id;
        }

        // 지금 턴에 맞게 연령 단계를 고친다. 단계가 바뀌었으면 true(연령 전환 이벤트는 진행자가 이어서 부른다).
        public static bool UpdateStage(GameContext ctx)
        {
            var calendar = ctx.State.Calendar;
            string stage = StageForTurn(ctx.Defs, calendar.Turn);
            if (stage == calendar.AgeStage) return false;
            string from = calendar.AgeStage;
            calendar.AgeStage = stage;
            ctx.Bus.Publish(new AgeStageChanged { From = from, To = stage, Age = calendar.Age });
            UpdateWardrobe(ctx);
            return true;
        }

        // 옷장(규칙 5): 이전 단계의 옷은 ‘작아진 옷’으로 옮기고, 새 단계의 기본 옷을 받는다. 새 게임에서도 부른다.
        public static void UpdateWardrobe(GameContext ctx)
        {
            var wardrobe = ctx.State.Wardrobe;
            string stage = ctx.State.Calendar.AgeStage;
            var outgrown = ctx.Defs.Outfits.Where(o => o.Stage != stage && wardrobe.Owned.Contains(o.Id)).Select(o => o.Id).ToList();
            foreach (var id in outgrown)
            {
                wardrobe.Owned.Remove(id);
                wardrobe.Outgrown.Add(id);
            }
            foreach (var outfit in ctx.Defs.Outfits.Where(o => o.Stage == stage && o.Source == OutfitDef.DefaultSource))
                wardrobe.Owned.Add(outfit.Id);
            if (outgrown.Count > 0) ctx.Bus.Publish(new OutfitsOutgrown { Outfits = outgrown });
        }

        // 옷장에서 옷을 고른다(규칙 5). null이면 계절 평상복으로 돌아간다(거절 없음).
        // 정해진 단계(사춘기)에는 외출복을 골라 주면 정해진 확률로 딸이 “이건 좀…” 하고 다른 외출복을 고른다.
        public static OutfitChosen Wear(GameContext ctx, string outfitId)
        {
            var state = ctx.State;
            var stage = state.Calendar.AgeStage;
            var result = new OutfitChosen { Asked = outfitId, Worn = outfitId };
            if (outfitId != null)
            {
                var outfit = ctx.Defs.Outfits.FirstOrDefault(o => o.Id == outfitId);
                if (outfit == null || !state.Wardrobe.Owned.Contains(outfitId) || outfit.Stage != stage)
                {
                    result.Problem = "지금 입을 수 있는 옷이 아니에요";
                    return result;
                }
                var balance = ctx.Defs.Balance.Wardrobe;
                var others = OwnedOutings(ctx).Where(id => id != outfitId).ToList();
                if (outfit.Kind == "outing" && others.Count > 0
                    && balance.RefuseStages.TryGetValue(stage, out int chance) && GameRandom.Roll(state, chance))   // [조정값] refuseStages
                {
                    result.Worn = others[GameRandom.Range(state, others.Count)];
                    result.Refused = true;
                }
            }
            state.Child.Outfit = result.Worn;
            ctx.Bus.Publish(result);
            return result;
        }

        // 딸에게 맡기기(정해진 단계부터): 가진 외출복과 계절 평상복 중에서 딸이 고른다.
        public static OutfitChosen LetChildChoose(GameContext ctx)
        {
            if (!CanLetChildChoose(ctx)) return new OutfitChosen { Problem = "아직은 옷을 골라 줘야 해요" };
            var choices = OwnedOutings(ctx).Cast<string>().Append(null).ToList();
            string pick = choices[GameRandom.Range(ctx.State, choices.Count)];
            ctx.State.Child.Outfit = pick;
            var result = new OutfitChosen { Asked = null, Worn = pick, ByChild = true };
            ctx.Bus.Publish(result);
            return result;
        }

        public static bool CanLetChildChoose(GameContext ctx)
        {
            var stages = ctx.Defs.Balance.Stages.Select(s => s.Id).ToList();
            return stages.IndexOf(ctx.State.Calendar.AgeStage) >= stages.IndexOf(ctx.Defs.Balance.Wardrobe.DelegateFrom);   // [조정값] delegateFrom
        }

        static System.Collections.Generic.List<string> OwnedOutings(GameContext ctx) =>
            ctx.Defs.Outfits
                .Where(o => o.Kind == "outing" && o.Stage == ctx.State.Calendar.AgeStage && ctx.State.Wardrobe.Owned.Contains(o.Id))
                .Select(o => o.Id).ToList();

        // 장소표의 해금 조건을 채운 장소를 연다. 조건이 빈 장소는 처음부터 열린다. 한 번 열린 장소는 닫지 않는다.
        public static void UnlockLocations(GameContext ctx, bool announce = true)
        {
            var names = NameTable.From(ctx.Defs);
            var unlocked = ctx.State.World.UnlockedLocations;
            foreach (var location in ctx.Defs.Locations)
            {
                if (unlocked.Contains(location.Id)) continue;
                if (!ConditionParser.Parse(location.Unlock, names).Root.IsMet(ctx)) continue;
                unlocked.Add(location.Id);
                if (announce && !string.IsNullOrWhiteSpace(location.Unlock))
                    ctx.Bus.Publish(new LocationUnlocked { LocationId = location.Id });
            }
        }

        // 특성표의 획득 조건을 채운 특성을 붙인다. 한 번 붙은 특성은 없어지지 않는다.
        public static void GrantTraits(GameContext ctx)
        {
            var names = NameTable.From(ctx.Defs);
            var traits = ctx.State.Child.Traits;
            foreach (var trait in ctx.Defs.Traits.Where(t => !traits.Contains(t.Id)))
            {
                if (!ConditionParser.Parse(trait.Gain, names).Root.IsMet(ctx)) continue;
                traits.Add(trait.Id);
                ctx.Bus.Publish(new TraitGained { TraitId = trait.Id });
            }
        }
    }
}
