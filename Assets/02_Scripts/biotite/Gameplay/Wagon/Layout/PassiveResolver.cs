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

        /// <summary>패시브를 계산할 바닥판을 받아 만든다.</summary>
        /// <param name="board">바닥판</param>
        public PassiveResolver(WagonBoard board)
        {
            this.board = board;
        }

        /// <summary>대결 상대를 정하고 상대를 보는 패시브를 다시 계산한다.</summary>
        /// <param name="rival">상대 바닥판, 대결이 끝났으면 null</param>
        public void SetRival(WagonBoard rival)
        {
            Rival = rival;
            Refresh();
        }

        /// <summary>기물마다 걸린 효과와 기물 몸에 남는 스탯을 다시 계산한다.</summary>
        public void Refresh()
        {
            foreach (PlacedPart part in board.Placed) part.Applied.Clear();
            AttachEffects(EEffectStep.Reach);
            AttachEffects(EEffectStep.Power);
            foreach (PlacedPart part in board.Placed) if (IsMimic(part.Data)) part.Applied.Mimicked = FindMimicked(part);
            AttachEffects(EEffectStep.Normal);
            foreach (PlacedPart part in board.Placed) RefreshPartStats(part);
        }

        /// <summary>기물마다 걸리는 패시브를 찾아 그 차례의 효과를 건다 (셀 것이 하나도 없는 패시브는 뺀다).</summary>
        /// <param name="step">이번에 걸 효과의 차례</param>
        private void AttachEffects(EEffectStep step)
        {
            foreach (PlacedPart part in board.Placed)
            {
                foreach ((PlacedPart giver, PassiveAbility passive, WagonBoard home) in PassivesOn(part))
                {
                    double amount = passive.GetAmount(home, giver);
                    if (amount == 0d) continue;
                    foreach (PassiveEffect effect in passive.Effects) 
                        if (effect.Step == step) 
                            effect.Attach(part, giver, amount);
                }
            }
        }

        /// <summary>그 기물에 지금 걸리는 패시브를 모은다: 우리 남은 기물의 패시브와, 상대가 적에게 거는 패시브다.</summary>
        /// <param name="part">받는 기물</param>
        /// <returns>패시브를 가진 기물과 패시브, 그 기물이 놓인 바닥판</returns>
        private IEnumerable<(PlacedPart giver, PassiveAbility passive, WagonBoard home)> PassivesOn(PlacedPart part)
        {
            foreach (PlacedPart giver in board.Placed)
            {
                if (giver.PartDuelState.IsBroken) continue;
                foreach (PassiveAbility passive in PassivesOf(giver)) 
                    if (passive.Affects(giver, part, board)) 
                        yield return (giver, passive, board);
            }
            if (Rival == null) yield break;
            foreach (PlacedPart giver in Rival.Placed)
            {
                if (giver.PartDuelState.IsBroken) continue;
                foreach (PassiveAbility passive in PassivesOf(giver)) 
                    if (passive.Area == ENeighborArea.Enemies && passive.Accepts(part, board)) 
                        yield return (giver, passive, Rival);
            }
        }

        /// <summary>패시브·강화·기물 스탯을 모아 기물 몸에 남는 값을 정하게 한다.</summary>
        /// <param name="part">놓인 기물</param>
        private void RefreshPartStats(PlacedPart part)
        {
            buffer.Clear();
            part.AppendStats(buffer);
            buffer.RemoveAll(stat => stat.Type == EStatType.MaxHp);   // 기본 체력은 PlacedPart.MaxHp가 따로 더한다
            GetReceivedBonuses(part, buffer);
            part.Boosts.AppendTo(buffer);
            part.Applied.SetStats(buffer);
        }

        /// <summary>따라 할 기물을 찾는다: 맞닿은 기물 중 가장 비싼 것 (타워·판자와 따라 하는 기물은 제외, 막사는 막사만 따라 한다).</summary>
        /// <param name="part">따라 하는 기물</param>
        /// <returns>따라 할 기물, 없으면 null</returns>
        private PlacedPart FindMimicked(PlacedPart part)
        {
            PlacedPart model = null;
            foreach (PlacedPart other in board.Placed)
            {
                if (other.Data.IsPlank || other.Data.IsTower || IsMimic(other.Data)) continue;
                if (part.Data.Kind == EWagonPartKind.Barracks && other.Data.Kind != EWagonPartKind.Barracks) continue;
                if (PieceArea.IsInArea(part, other, ENeighborArea.Adjacent) && (model == null || other.Data.Price > model.Data.Price)) model = other;
            }
            return model;
        }

        /// <summary>그 기물이 쓰는 패시브를 모은다 (따라 하는 기물이면 그 패시브까지).</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>패시브들</returns>
        private static IEnumerable<PassiveAbility> PassivesOf(PlacedPart part)
        {
            foreach (PassiveAbility passive in part.Data.Passives) yield return passive;
            if (part.MimickedData != null) foreach (PassiveAbility passive in part.MimickedData.Passives) yield return passive;
        }

        /// <summary>다른 기물을 따라 하는 기물인지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>따라 하는지</returns>
        private static bool IsMimic(WagonPartData data)
        {
            foreach (PassiveAbility passive in data.Passives) foreach (PassiveEffect effect in passive.Effects) if (effect.IsMimic) return true;
            return false;
        }

        /// <summary>그 기물이 남은 기물의 패시브에서 받는 스탯을 모은다 (자기 패시브도 포함, 병사만 받는 것은 뺀다).</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">받는 스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedBonuses(PlacedPart part, List<StatModifier> result)
        {
            CollectPassiveStats(part, false, result);
        }

        /// <summary>막사가 병사에게 줄 스탯을 모은다: 막사에 쌓인 강화와 패시브에서, 건물 몸에만 쓰는 것은 뺀다.</summary>
        /// <param name="part">막사 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetUnitBonuses(PlacedPart part, List<StatModifier> result)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            part.Boosts.AppendTo(boosts);
            foreach (StatModifier boost in boosts) if (StatRoute.BoostReachesUnit(boost.Type)) result.Add(boost);
            CollectPassiveStats(part, true, result);
        }

        /// <summary>그 기물에 걸리는 패시브마다 효과가 주는 스탯을 모은다.</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="isForUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        private void CollectPassiveStats(PlacedPart part, bool isForUnit, List<StatModifier> result)
        {
            foreach ((PlacedPart giver, PassiveAbility passive, WagonBoard home) in PassivesOn(part))
                foreach (PassiveEffect effect in passive.Effects) effect.CollectStats(passive, home, home == board ? Rival : board, giver, isForUnit, result);
        }

        /// <summary>남은 다른 기물이 그 기물에 거는 패시브를 모은다.</summary>
        /// <param name="part">받는 기물</param>
        /// <param name="result">준 기물과 패시브를 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedPassives(PlacedPart part, List<(PlacedPart giver, PassiveAbility passive)> result)
        {
            foreach (PlacedPart giver in board.Placed)
            {
                if (giver.PartDuelState.IsBroken || giver == part) continue;
                foreach (PassiveAbility passive in PassivesOf(giver)) if (passive.Affects(giver, part, board)) result.Add((giver, passive));
            }
        }

        /// <summary>남은 기물에 남아 있는 그 스탯을 마차 전체에서 더한다.</summary>
        /// <param name="type">스탯</param>
        /// <returns>합</returns>
        public double SumStat(EStatType type)
        {
            double sum = 0d;
            foreach (PlacedPart part in board.Placed) if (!part.PartDuelState.IsBroken) sum += part.Applied.Get(type);
            return sum;
        }
    }
}
