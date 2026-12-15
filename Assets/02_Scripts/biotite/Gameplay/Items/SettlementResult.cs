using System.Collections.Generic;

namespace Items
{
    // 한 판을 정산한 결과: 탐험 시간, 전리품, 쓰러졌는지
    public readonly struct SettlementResult
    {
        public readonly float Duration;     // 탐험 시간 (초)
        public readonly IReadOnlyList<(LootData loot, int count)> Loot;
        public readonly bool Defeated;      // 체력 0으로 끝났는지

        /// <summary>정산 결과 값을 묶는다.</summary>
        /// <param name="duration">탐험 시간 (초)</param>
        /// <param name="loot">얻은 전리품과 개수</param>
        /// <param name="defeated">쓰러져서 끝났는지</param>
        public SettlementResult(float duration, IReadOnlyList<(LootData loot, int count)> loot, bool defeated)
        {
            Duration = duration;
            Loot = loot;
            Defeated = defeated;
        }
    }
}
