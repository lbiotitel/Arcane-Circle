using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 바닥판에 놓인 기물끼리, 그리고 대결 상대가 거는 패시브를 찾아 기물마다 걸고, 패시브가 주는 스탯을 모은다
    public class PassiveResolver
    {
        private readonly WagonBoard board;
        private readonly List<StatModifier> buffer = new List<StatModifier>();

        public WagonBoard Rival { get; private set; }   // 대결 상대의 바닥판, 대결 중이 아니면 null

        /// <summary>규칙을 계산할 바닥판을 받아 만든다.</summary>
        /// <param name="board">바닥판</param>
        public PassiveResolver(WagonBoard board)
        {
            this.board = board;
        }

        /// <summary>대결 상대를 정하고 상대를 보는 규칙을 다시 계산한다.</summary>
        /// <param name="rival">상대 바닥판, 대결이 끝났으면 null</param>
        public void SetRival(WagonBoard rival)
        {
            Rival = rival;
            Refresh();
        }

        /// <summary>기물마다 걸린 효과와 기물 몸에 남는 스탯을 다시 계산한다.</summary>
        public void Refresh()
        {
            foreach (PlacedPart part in board.Placed) part.Rules.Clear();
            AttachEffects(EEffectStep.Reach);
            AttachEffects(EEffectStep.Power);
            foreach (PlacedPart part in board.Placed) if (IsMimic(part.Data)) part.Rules.Model = FindModel(part);
            AttachEffects(EEffectStep.Normal);
            foreach (PlacedPart part in board.Placed) RefreshPartStats(part);
        }

        /// <summary>기물마다 걸리는 규칙을 찾아 그 차례의 효과를 건다 (셀 것이 하나도 없는 규칙은 뺀다).</summary>
        /// <param name="step">이번에 걸 효과의 차례</param>
        private void AttachEffects(EEffectStep step)
        {
            foreach (PlacedPart part in board.Placed)
            {
                foreach ((PlacedPart giver, PassiveAbility rule, WagonBoard home) in RulesOn(part))
                {
                    double amount = rule.GetAmount(home, giver);
                    if (amount == 0d) continue;
                    foreach (PassiveEffect effect in rule.Effects) if (effect.Step == step) effect.Attach(part, giver, amount);
                }
            }
        }

        /// <summary>그 기물에 지금 걸리는 규칙을 모은다: 우리 남은 기물의 규칙과, 상대가 적에게 거는 규칙이다.</summary>
        /// <param name="part">받는 기물</param>
        /// <returns>규칙을 가진 기물과 규칙, 그 기물이 놓인 바닥판</returns>
        private IEnumerable<(PlacedPart giver, PassiveAbility rule, WagonBoard home)> RulesOn(PlacedPart part)
        {
            foreach (PlacedPart giver in board.Placed)
            {
                if (giver.Duel.IsBroken) continue;
                foreach (PassiveAbility rule in RulesOf(giver)) if (rule.Affects(giver, part, board)) yield return (giver, rule, board);
            }
            if (Rival == null) yield break;
            foreach (PlacedPart giver in Rival.Placed)
            {
                if (giver.Duel.IsBroken) continue;
                foreach (PassiveAbility rule in RulesOf(giver)) if (rule.Area == ENeighborArea.Enemies && rule.Accepts(part, board)) yield return (giver, rule, Rival);
            }
        }

        /// <summary>규칙·강화·기물 스탯을 모아 기물 몸에 남는 값을 정하게 한다.</summary>
        /// <param name="part">놓인 기물</param>
        private void RefreshPartStats(PlacedPart part)
        {
            buffer.Clear();
            part.AppendStats(buffer);
            buffer.RemoveAll(stat => stat.Type == EStatType.MaxHp);   // 기본 체력은 PlacedPart.MaxHp가 따로 더한다
            GetReceivedBonuses(part, buffer);
            part.Boosts.AppendTo(buffer);
            part.Rules.SetStats(buffer);
        }

        /// <summary>따라 할 기물을 찾는다: 맞닿은 기물 중 가장 비싼 것 (타워·판자와 따라 하는 기물은 제외, 막사는 막사만 따라 한다).</summary>
        /// <param name="part">따라 하는 기물</param>
        /// <returns>따라 할 기물, 없으면 null</returns>
        private PlacedPart FindModel(PlacedPart part)
        {
            PlacedPart model = null;
            foreach (PlacedPart other in board.Placed)
            {
                if (other.Data.Kind == EWagonPartKind.Plank || other.Data.IsTower || IsMimic(other.Data)) continue;
                if (part.Data.Kind == EWagonPartKind.Barracks && other.Data.Kind != EWagonPartKind.Barracks) continue;
                if (PieceArea.IsInArea(part, other, ENeighborArea.Adjacent) && (model == null || other.Data.Price > model.Data.Price)) model = other;
            }
            return model;
        }

        /// <summary>그 기물이 쓰는 규칙을 모은다 (따라 하는 기물이면 그 규칙까지).</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>규칙들</returns>
        private static IEnumerable<PassiveAbility> RulesOf(PlacedPart part)
        {
            foreach (PassiveAbility rule in part.Data.Rules) yield return rule;
            if (part.Rules.Model != null) foreach (PassiveAbility rule in part.Rules.Model.Data.Rules) yield return rule;
        }

        /// <summary>다른 기물을 따라 하는 기물인지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>따라 하는지</returns>
        private static bool IsMimic(WagonPartData data)
        {
            foreach (PassiveAbility rule in data.Rules) foreach (PassiveEffect effect in rule.Effects) if (effect.IsMimic) return true;
            return false;
        }

        /// <summary>그 기물이 남은 기물의 규칙에서 받는 스탯을 모은다 (자기 규칙도 포함, 병사만 받는 것은 뺀다).</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">받는 스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedBonuses(PlacedPart part, List<StatModifier> result)
        {
            CollectRuleStats(part, false, result);
        }

        /// <summary>막사가 병사에게 줄 스탯을 모은다: 막사에 쌓인 강화와 규칙에서, 건물 몸에만 쓰는 것은 뺀다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetUnitBonuses(PlacedPart part, List<StatModifier> result)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            part.Boosts.AppendTo(boosts);
            foreach (StatModifier boost in boosts) if (!AppliedPassives.IsPartStat(boost.Type) || boost.Type == EStatType.MaxHp) result.Add(boost);
            CollectRuleStats(part, true, result);
        }

        /// <summary>그 기물에 걸리는 규칙마다 효과가 주는 스탯을 모은다.</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="toUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        private void CollectRuleStats(PlacedPart part, bool toUnit, List<StatModifier> result)
        {
            foreach ((PlacedPart giver, PassiveAbility rule, WagonBoard home) in RulesOn(part))
                foreach (PassiveEffect effect in rule.Effects) effect.CollectStats(rule, home, home == board ? Rival : board, giver, toUnit, result);
        }

        /// <summary>남은 다른 기물이 그 기물에 거는 규칙을 모은다.</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">준 기물과 규칙을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedRules(PlacedPart part, List<(PlacedPart giver, PassiveAbility rule)> result)
        {
            foreach (PlacedPart giver in board.Placed)
            {
                if (giver.Duel.IsBroken || giver == part) continue;
                foreach (PassiveAbility rule in RulesOf(giver)) if (rule.Affects(giver, part, board)) result.Add((giver, rule));
            }
        }

        /// <summary>남은 기물에 남아 있는 그 스탯을 마차 전체에서 더한다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>합</returns>
        public double SumStat(EStatType type)
        {
            double sum = 0d;
            foreach (PlacedPart part in board.Placed) if (!part.Duel.IsBroken) sum += part.Rules.Get(type);
            return sum;
        }
    }
}
