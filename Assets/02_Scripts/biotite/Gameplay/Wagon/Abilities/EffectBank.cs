using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 효과 은행: 두 마차의 모든 기물에 지금 걸린 효과를 한곳에 보관하고, 배치가 바뀌면 패시브를 다시 계산해 넣는다 (강화는 사건 능력이 통장에 넣는다)
    public class EffectBank
    {
        private readonly Dictionary<PlacedPart, EffectAccount> accounts = new Dictionary<PlacedPart, EffectAccount>();   // 놓인 기물마다 통장 하나
        private readonly Dictionary<WagonBoard, WagonBoard> rivals = new Dictionary<WagonBoard, WagonBoard>();            // 대결 중인 바닥판과 그 상대
        private readonly List<StatModifier> buffer = new List<StatModifier>();

        #region 기물 통장 열고 닫기

        /// <summary>그 기물의 통장을 꺼낸다.</summary>
        /// <param name="part">기물</param>
        /// <returns>통장, 놓이지 않은 기물이면 보관하지 않는 빈 통장</returns>
        public EffectAccount Of(PlacedPart part)
        {
            return accounts.TryGetValue(part, out EffectAccount account) ? account : new EffectAccount(part);
        }

        /// <summary>놓인 기물의 통장을 연다.</summary>
        /// <param name="part">놓인 기물</param>
        public void Open(PlacedPart part)
        {
            accounts[part] = new EffectAccount(part);
        }

        /// <summary>치운 기물의 통장을 없앤다.</summary>
        /// <param name="part">치운 기물</param>
        public void Close(PlacedPart part)
        {
            accounts.Remove(part);
        }

        /// <summary>더 쓰지 않는 바닥판의 통장을 모두 없앤다.</summary>
        /// <param name="board">바닥판</param>
        public void Close(WagonBoard board)
        {
            foreach (PlacedPart part in board.Placed) Close(part);
            rivals.Remove(board);
        }

        #endregion

        #region 상대 마차

        /// <summary>대결 상대의 바닥판을 찾는다.</summary>
        /// <param name="board">바닥판</param>
        /// <returns>상대, 대결 중이 아니면 null</returns>
        public WagonBoard RivalOf(WagonBoard board)
        {
            return rivals.TryGetValue(board, out WagonBoard rival) ? rival : null;
        }

        /// <summary>대결 상대를 정하고 상대를 보는 패시브를 다시 계산한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="rival">상대 바닥판, 대결이 끝났으면 null</param>
        public void SetRival(WagonBoard board, WagonBoard rival)
        {
            if (rival != null) rivals[board] = rival;
            else rivals.Remove(board);
            RefreshPassives(board);
        }

        #endregion

        #region 패시브 다시 걸기

        /// <summary>그 바닥판 기물에 걸린 패시브를 비우고 지금 배치대로 다시 계산해 넣는다.</summary>
        /// <param name="board">바닥판</param>
        public void RefreshPassives(WagonBoard board)
        {
            foreach (PlacedPart part in board.Placed) Of(part).ClearPassives();
            AttachEffects(board, EEffectStep.Reach);
            AttachEffects(board, EEffectStep.Power);
            foreach (PlacedPart part in board.Placed) if (IsMimic(part.Data)) Of(part).Mimicked = FindMimicked(board, part);
            AttachEffects(board, EEffectStep.Normal);
            foreach (PlacedPart part in board.Placed) RefreshPartStats(board, part);
        }

        /// <summary>기물마다 걸리는 패시브를 찾아 그 차례의 효과를 건다 (셀 것이 하나도 없는 패시브는 뺀다).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="step">이번에 걸 효과의 차례</param>
        private void AttachEffects(WagonBoard board, EEffectStep step)
        {
            foreach (PlacedPart part in board.Placed)
            {
                foreach ((PlacedPart giver, PassiveAbility passive, WagonBoard home) in PassivesOn(board, part))
                {
                    double amount = passive.GetAmount(home, giver);
                    if (amount == 0d) continue;
                    foreach (PassiveEffect effect in passive.Effects) 
                        if (effect.Step == step) 
                            effect.Attach(Of(part), Of(giver), amount);
                }
            }
        }

        /// <summary>패시브·강화·기물 스탯을 모아 기물 몸에 남는 값을 정하게 한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="part">놓인 기물</param>
        private void RefreshPartStats(WagonBoard board, PlacedPart part)
        {
            EffectAccount account = Of(part);
            buffer.Clear();
            account.AppendOwnStats(buffer);
            buffer.RemoveAll(stat => stat.Type == EStatType.MaxHp);   // 기본 체력은 EffectAccount.MaxHp가 따로 더한다
            GetReceivedBonuses(board, part, buffer);
            account.PartBoosts.AppendTo(buffer);
            account.SetStats(buffer);
        }

        #endregion

        #region 걸린 패시브 찾기

        /// <summary>그 기물에 지금 걸리는 패시브를 모은다: 우리 남은 기물의 패시브와, 상대가 적에게 거는 패시브다.</summary>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="part">받는 기물</param>
        /// <returns>패시브를 가진 기물과 패시브, 그 기물이 놓인 바닥판</returns>
        private IEnumerable<(PlacedPart giver, PassiveAbility passive, WagonBoard home)> PassivesOn(WagonBoard board, PlacedPart part)
        {
            foreach (PlacedPart giver in board.Placed)
            {
                if (giver.PartDuelState.IsBroken) continue;
                foreach (PassiveAbility passive in PassivesOf(giver)) 
                    if (passive.Affects(giver, part, board)) 
                        yield return (giver, passive, board);
            }
            WagonBoard rival = RivalOf(board);
            if (rival == null) yield break;
            foreach (PlacedPart giver in rival.Placed)
            {
                if (giver.PartDuelState.IsBroken) continue;
                foreach (PassiveAbility passive in PassivesOf(giver)) 
                    if (passive.Area == ENeighborArea.Enemies && passive.Accepts(part, board)) 
                        yield return (giver, passive, rival);
            }
        }

        /// <summary>그 기물이 쓰는 패시브를 모은다 (따라 하는 기물이면 그 패시브까지).</summary>
        /// <param name="part">놓인 기물</param>
        /// <returns>패시브들</returns>
        private IEnumerable<PassiveAbility> PassivesOf(PlacedPart part)
        {
            foreach (PassiveAbility passive in part.Data.Passives) yield return passive;
            WagonPartData mimicked = Of(part).MimickedData;
            if (mimicked != null) foreach (PassiveAbility passive in mimicked.Passives) yield return passive;
        }

        /// <summary>남은 다른 기물이 그 기물에 거는 패시브를 모은다.</summary>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="part">받는 기물</param>
        /// <param name="result">준 기물과 패시브를 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedPassives(WagonBoard board, PlacedPart part, List<(PlacedPart giver, PassiveAbility passive)> result)
        {
            foreach (PlacedPart giver in board.Placed)
            {
                if (giver.PartDuelState.IsBroken || giver == part) continue;
                foreach (PassiveAbility passive in PassivesOf(giver)) if (passive.Affects(giver, part, board)) result.Add((giver, passive));
            }
        }

        /// <summary>따라 할 기물을 찾는다: 맞닿은 기물 중 가장 비싼 것 (타워·판자와 따라 하는 기물은 제외, 막사는 막사만 따라 한다).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="part">따라 하는 기물</param>
        /// <returns>따라 할 기물, 없으면 null</returns>
        private static PlacedPart FindMimicked(WagonBoard board, PlacedPart part)
        {
            PlacedPart model = null;
            foreach (PlacedPart other in board.Placed)
            {
                if (other.Data.IsPlank || other.Data.IsTower || IsMimic(other.Data)) continue;
                if (part.Data.Kind == EWagonPartKind.Barracks && other.Data.Kind != EWagonPartKind.Barracks) continue;
                if (board.IsInArea(part, other, ENeighborArea.Adjacent) && (model == null || other.Data.Price > model.Data.Price)) model = other;
            }
            return model;
        }

        /// <summary>다른 기물을 따라 하는 기물인지 확인한다.</summary>
        /// <param name="data">기물</param>
        /// <returns>따라 하는지</returns>
        private static bool IsMimic(WagonPartData data)
        {
            foreach (PassiveAbility passive in data.Passives) foreach (PassiveEffect effect in passive.Effects) if (effect.IsMimic) return true;
            return false;
        }

        #endregion

        #region 받은 스탯 모으기

        /// <summary>그 기물이 남은 기물의 패시브에서 받는 스탯을 모은다 (자기 패시브도 포함, 병사만 받는 것은 뺀다).</summary>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="part">받는 기물</param>
        /// <param name="result">받는 스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetReceivedBonuses(WagonBoard board, PlacedPart part, List<StatModifier> result)
        {
            CollectPassiveStats(board, part, false, result);
        }

        /// <summary>막사가 병사에게 줄 스탯을 모은다: 막사에 쌓인 강화와 패시브에서, 건물 몸에만 쓰는 것은 뺀다.</summary>
        /// <param name="board">막사가 놓인 바닥판</param>
        /// <param name="part">막사 기물</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public void GetUnitBonuses(WagonBoard board, PlacedPart part, List<StatModifier> result)
        {
            List<StatModifier> boosts = new List<StatModifier>();
            Of(part).PartBoosts.AppendTo(boosts);
            foreach (StatModifier boost in boosts) if (StatRoute.BoostReachesUnit(boost.Type)) result.Add(boost);
            CollectPassiveStats(board, part, true, result);
        }

        /// <summary>그 기물에 걸리는 패시브마다 효과가 주는 스탯을 모은다.</summary>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="part">받는 기물</param>
        /// <param name="isForUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        private void CollectPassiveStats(WagonBoard board, PlacedPart part, bool isForUnit, List<StatModifier> result)
        {
            foreach ((PlacedPart giver, PassiveAbility passive, WagonBoard home) in PassivesOn(board, part))
                foreach (PassiveEffect effect in passive.Effects) effect.CollectStats(passive, home, home == board ? RivalOf(board) : board, giver, isForUnit, result);
        }

        /// <summary>남은 기물에 남아 있는 그 스탯을 마차 전체에서 더한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="type">스탯</param>
        /// <returns>합</returns>
        public double SumStat(WagonBoard board, EStatType type)
        {
            double sum = 0d;
            foreach (PlacedPart part in board.Placed) if (!part.PartDuelState.IsBroken) sum += Of(part).Get(type);
            return sum;
        }

        #endregion
    }
}
