using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 효과 은행: 두 성의 모든 기물에 지금 걸린 효과를 한곳에 보관하고, 배치가 바뀌면 다음에 통장을 꺼낼 때 패시브를 다시 계산해 넣는다 (강화는 사건 능력이 통장에 넣는다)
    public class EffectBank
    {
        private readonly Dictionary<PlacedPart, EffectAccount> accounts = new Dictionary<PlacedPart, EffectAccount>();   // 놓인 기물마다 통장 하나
        private readonly Dictionary<CastleBoard, CastleBoard> rivals = new Dictionary<CastleBoard, CastleBoard>();            // 대결 중인 바닥판과 그 상대
        private readonly List<CastleBoard> staleBoards = new List<CastleBoard>();   // 배치가 바뀌었지만 패시브를 아직 다시 계산하지 않은 바닥판, 바뀐 순서
        private readonly Dictionary<CastleBoard, List<(PlacedPart part, PassiveAbility passive)>> givers = new Dictionary<CastleBoard, List<(PlacedPart part, PassiveAbility passive)>>();   // 바닥판마다 패시브를 가진 기물과 그 패시브, 배치가 바뀌면 버린다
        private readonly List<StatModifier> buffer = new List<StatModifier>();

        #region 기물 통장 열고 닫기

        /// <summary>밀린 패시브를 먼저 계산하고 그 기물의 통장을 꺼낸다.</summary>
        /// <param name="part">기물</param>
        /// <returns>통장, 놓이지 않은 기물이면 보관하지 않는 빈 통장</returns>
        public EffectAccount Of(PlacedPart part)
        {
            RefreshStale();
            return Find(part);
        }

        /// <summary>패시브를 계산하지 않고 그 기물의 통장을 찾는다.</summary>
        /// <param name="part">기물</param>
        /// <returns>통장, 놓이지 않은 기물이면 보관하지 않는 빈 통장</returns>
        private EffectAccount Find(PlacedPart part)
        {
            return accounts.TryGetValue(part, out EffectAccount account) ? account : new EffectAccount(part);
        }

        /// <summary>놓인 기물의 통장을 연다.</summary>
        /// <param name="part">놓인 기물</param>
        public void Open(PlacedPart part)
        {
            accounts[part] = new EffectAccount(part);
            givers.Clear();
        }

        /// <summary>치운 기물의 통장을 없앤다.</summary>
        /// <param name="part">치운 기물</param>
        public void Close(PlacedPart part)
        {
            accounts.Remove(part);
            givers.Clear();
        }

        /// <summary>더 쓰지 않는 바닥판의 통장을 모두 없앤다.</summary>
        /// <param name="board">바닥판</param>
        public void Close(CastleBoard board)
        {
            foreach (PlacedPart part in board.Placed) Close(part);
            rivals.Remove(board);
            staleBoards.Remove(board);
            givers.Remove(board);
        }

        #endregion

        #region 상대 성

        /// <summary>대결 상대의 바닥판을 찾는다.</summary>
        /// <param name="board">바닥판</param>
        /// <returns>상대, 대결 중이 아니면 null</returns>
        public CastleBoard RivalOf(CastleBoard board)
        {
            return rivals.TryGetValue(board, out CastleBoard rival) ? rival : null;
        }

        /// <summary>대결 상대를 정하고 상대를 보는 패시브를 다시 계산한다.</summary>
        /// <param name="board">바닥판</param>
        /// <param name="rival">상대 바닥판, 대결이 끝났으면 null</param>
        public void SetRival(CastleBoard board, CastleBoard rival)
        {
            if (rival != null) rivals[board] = rival;
            else rivals.Remove(board);
            RefreshPassives(board);
        }

        #endregion

        #region 패시브 다시 걸기

        /// <summary>배치가 바뀐 것을 적어 두고, 다음에 통장을 꺼낼 때 패시브를 다시 계산하게 한다.</summary>
        /// <param name="board">바뀐 바닥판</param>
        public void MarkStale(CastleBoard board)
        {
            staleBoards.Remove(board);
            staleBoards.Add(board);
        }

        /// <summary>밀린 바닥판의 패시브를 바뀐 순서대로 다시 계산한다.</summary>
        private void RefreshStale()
        {
            while (staleBoards.Count > 0)
            {
                CastleBoard board = staleBoards[0];
                staleBoards.RemoveAt(0);
                Recalculate(board);
            }
        }

        /// <summary>그 바닥판의 패시브를 지금 바로 다시 계산한다.</summary>
        /// <param name="board">바닥판</param>
        public void RefreshPassives(CastleBoard board)
        {
            RefreshStale();
            Recalculate(board);
        }

        /// <summary>그 바닥판 기물에 걸린 패시브를 비우고 지금 배치대로 다시 계산해 넣는다.</summary>
        /// <param name="board">바닥판</param>
        private void Recalculate(CastleBoard board)
        {
            givers.Remove(board);   // 다른 막사를 따라 하면 배치가 그대로여도 패시브가 바뀐다
            foreach (PlacedPart part in board.Placed) Find(part).ClearPassives();
            AttachEffects(board, EEffectStep.Power);
            AttachEffects(board, EEffectStep.Normal);
            foreach (PlacedPart part in board.Placed) RefreshPartStats(part);
        }

        /// <summary>기물마다 걸리는 패시브를 찾아 그 차례의 효과를 건다 (셀 것이 하나도 없는 패시브는 뺀다).</summary>
        /// <param name="board">바닥판</param>
        /// <param name="step">이번에 걸 효과의 차례</param>
        private void AttachEffects(CastleBoard board, EEffectStep step)
        {
            foreach (PlacedPart part in board.Placed)
            {
                foreach ((PlacedPart giver, PassiveAbility passive, CastleBoard home) in PassivesOn(board, part))
                {
                    double amount = passive.GetAmount(home, giver);
                    if (amount == 0d) continue;
                    foreach (PassiveEffect effect in passive.Effects) 
                        if (effect.Step == step) 
                            effect.Attach(Find(part), Find(giver), amount, home, RivalOf(home));
                }
            }
        }

        /// <summary>패시브·강화·기물 스탯을 모아 기물 몸에 남는 값을 정하게 한다.</summary>
        /// <param name="part">놓인 기물</param>
        private void RefreshPartStats(PlacedPart part)
        {
            EffectAccount account = Find(part);
            buffer.Clear();
            account.AppendOwnStats(buffer);
            buffer.RemoveAll(stat => stat.Type == EStatType.MaxHp);   // 기본 체력은 EffectAccount.MaxHp가 따로 더한다
            account.AppendPieceStats(buffer);
            account.SetStats(buffer);
        }

        #endregion

        #region 걸린 패시브 찾기

        /// <summary>그 기물에 지금 걸리는 패시브를 모은다: 우리 기물의 패시브와, 상대가 적에게 거는 패시브다.</summary>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="part">받는 기물</param>
        /// <returns>패시브를 가진 기물과 패시브, 그 기물이 놓인 바닥판</returns>
        public IEnumerable<(PlacedPart giver, PassiveAbility passive, CastleBoard home)> PassivesOn(CastleBoard board, PlacedPart part)
        {
            foreach ((PlacedPart giver, PassiveAbility passive) in GiversOf(board))
                if (passive.Affects(giver, part, board)) yield return (giver, passive, board);
            CastleBoard rival = RivalOf(board);
            if (rival == null) yield break;
            foreach ((PlacedPart giver, PassiveAbility passive) in GiversOf(rival))
                if (passive.Area == ENeighborArea.Enemies && passive.Accepts(part, board)) yield return (giver, passive, rival);
        }

        /// <summary>그 바닥판에서 패시브를 가진 기물을 모으고, 배치가 바뀔 때까지 다시 쓴다.</summary>
        /// <param name="board">바닥판</param>
        /// <returns>기물과 패시브, 놓은 순서</returns>
        private List<(PlacedPart part, PassiveAbility passive)> GiversOf(CastleBoard board)
        {
            if (givers.TryGetValue(board, out List<(PlacedPart part, PassiveAbility passive)> found)) return found;
            found = new List<(PlacedPart part, PassiveAbility passive)>();
            foreach (PlacedPart part in board.Placed) foreach (PassiveAbility passive in Find(part).Passives) found.Add((part, passive));
            givers[board] = found;
            return found;
        }

        #endregion
    }
}
