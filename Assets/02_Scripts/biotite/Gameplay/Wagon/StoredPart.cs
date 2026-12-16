using System.Collections.Generic;

namespace WagonSystem
{
    // 창고에 있는 기물 하나: 산 기물이나 마차에서 꺼낸 기물의 레벨·성장 횟수·쌓인 강화
    public class StoredPart
    {
        public WagonPartData Data { get; }
        public int Level { get; } = 1;
        public int Growth { get; } = 1;
        public IReadOnlyList<EquipmentStat> Boosts { get; } = new List<EquipmentStat>();   // 판이 끝날 때까지 남는 강화

        /// <summary>새로 산 레벨 1 기물을 만든다.</summary>
        /// <param name="data">기물</param>
        public StoredPart(WagonPartData data)
        {
            Data = data;
        }

        /// <summary>마차에서 꺼낸 기물의 상태를 그대로 옮긴다.</summary>
        /// <param name="part">꺼낸 기물</param>
        public StoredPart(PlacedPart part)
        {
            Data = part.Data;
            Level = part.Level;
            Growth = part.Growth;
            Boosts = new List<EquipmentStat>(part.Boosts.Run);
        }

        /// <summary>한 묶음으로 보여 줘도 되는 똑같은 기물인지 확인한다 (성장하거나 강화된 기물은 따로 둔다).</summary>
        /// <param name="other">비교할 기물</param>
        /// <returns>같은지</returns>
        public bool IsSame(StoredPart other)
        {
            if (other == this) return true;
            return Data == other.Data && Level == other.Level && Growth == other.Growth && Boosts.Count == 0 && other.Boosts.Count == 0;
        }
    }
}
