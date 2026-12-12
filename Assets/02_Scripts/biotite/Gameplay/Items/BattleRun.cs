using System.Collections.Generic;

namespace Items
{
    // 이번 판의 기록: 모은 전리품, 얻은 정수, 시작 시각. 정산하면 전리품을 보관함으로 옮긴다
    public class BattleRun
    {
        private float startTime;

        public LootContainer Loot { get; } = new LootContainer();   // 판이 바뀌어도 같은 인스턴스, 정산하면 비워진다
        public double Essence { get; private set; }

        /// <summary>새 판을 시작한다.</summary>
        /// <param name="time">시작 시각 (초)</param>
        public void Begin(float time)
        {
            startTime = time;
            Essence = 0d;
        }

        /// <summary>얻은 정수를 기록한다.</summary>
        /// <param name="amount">얻은 정수</param>
        public void AddEssence(double amount)
        {
            if (amount > 0d && !double.IsInfinity(amount)) Essence += amount;
        }

        /// <summary>전리품을 보관함으로 모두 옮기고 이번 판 결과를 돌려준다.</summary>
        /// <param name="storage">옮겨 받을 플레이어 보관함</param>
        /// <param name="time">끝난 시각 (초)</param>
        /// <param name="defeated">쓰러져서 끝났는지</param>
        /// <returns>정산 결과</returns>
        public SettlementResult Settle(LootContainer storage, float time, bool defeated)
        {
            List<(LootData loot, int count)> moved = new List<(LootData loot, int count)>();
            Loot.MoveAllTo(storage, moved);
            return new SettlementResult(time - startTime, Essence, moved, defeated);
        }
    }
}
