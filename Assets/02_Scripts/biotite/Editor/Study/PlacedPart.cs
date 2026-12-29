using UnityEngine;

namespace Study
{
    // 자리표: 어떤 기물이 어느 칸에 있는지 적고 쪽지 두 장을 붙인다 (실제: CastleSystem.PlacedPart)
    public class PlacedPart
    {
        public string Name { get; }
        public Vector2Int Position { get; }

        public PartRules Rules { get; } = new PartRules();
        public PartDuelState Duel { get; } = new PartDuelState();

        /// <summary>기물을 칸에 놓는다.</summary>
        /// <param name="name">기물 이름</param>
        /// <param name="position">놓을 칸</param>
        public PlacedPart(string name, Vector2Int position)
        {
            Name = name;
            Position = position;
        }
    }
}
