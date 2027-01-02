using System.Collections.Generic;

namespace CastleSystem
{
    // 효과 은행: 두 성에 놓인 기물마다 효과 통장을 하나씩 보관한다
    public class EffectBank
    {
        private readonly Dictionary<PlacedPart, EffectAccount> accounts = new Dictionary<PlacedPart, EffectAccount>();   // 놓인 기물마다 통장 하나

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
        public void Close(CastleBoard board)
        {
            foreach (PlacedPart part in board.Placed) Close(part);
        }

        /// <summary>그 기물에 걸리는 대결 시작 능력을 모은다, hoon의 BoardEval이 부르지 않게 되면 지운다.</summary>
        /// <param name="board">받는 기물이 놓인 바닥판</param>
        /// <param name="part">받는 기물</param>
        /// <returns>능력을 가진 기물과 그 바닥판</returns>
        public IEnumerable<(PlacedPart giver, PassiveAbility passive, CastleBoard home)> PassivesOn(CastleBoard board, PlacedPart part)
        {
            foreach (PlacedPart giver in board.Placed)
                foreach (TriggerAbility ability in giver.Data.Abilities)
                    if (ability.IsStart && ability.CanTarget(board, giver, part)) yield return (giver, null, board);
        }
    }
}
