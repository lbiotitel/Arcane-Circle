using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 창고에 있는 기물 하나: 산 기물이나 성에서 꺼낸 기물의 성장 횟수·쌓인 강화
    public class StoredPart
    {
        public PieceData Data { get; }
        public int Growth { get; } = 1;
        public IReadOnlyList<StatModifier> Boosts { get; } = new List<StatModifier>();   // 게임이 끝날 때까지 남는 강화

        /// <summary>새로 산 기물을 만든다.</summary>
        /// <param name="data">기물</param>
        public StoredPart(PieceData data)
        {
            Data = data;
        }

        /// <summary>저장한 기물의 상태로 만든다.</summary>
        /// <param name="data">기물</param>
        /// <param name="growth">성장 횟수</param>
        /// <param name="boosts">게임이 끝날 때까지 남는 강화</param>
        public StoredPart(PieceData data, int growth, IReadOnlyList<StatModifier> boosts)
        {
            Data = data;
            Growth = growth;
            Boosts = new List<StatModifier>(boosts);
        }

        /// <summary>성에서 꺼낸 기물의 상태를 그대로 옮긴다.</summary>
        /// <param name="part">꺼낸 기물</param>
        /// <param name="boosts">게임이 끝날 때까지 남는 강화</param>
        public StoredPart(PlacedPart part, IReadOnlyList<StatModifier> boosts)
        {
            Data = part.Data;
            Growth = part.Growth;
            Boosts = new List<StatModifier>(boosts);
        }

        /// <summary>한 묶음으로 보여 줘도 되는 똑같은 기물인지 확인한다 (성장하거나 강화된 기물은 따로 둔다).</summary>
        /// <param name="other">비교할 기물</param>
        /// <returns>같은지</returns>
        public bool IsSame(StoredPart other)
        {
            if (other == this) return true;
            return Data == other.Data && Growth == other.Growth && Boosts.Count == 0 && other.Boosts.Count == 0;
        }
    }
}
