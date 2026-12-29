using System.Collections.Generic;
using UnityEngine;

namespace CastleSystem
{
    // 성에 놓인 기물의 몸 모음: 조건에 맞는 기물을 찾는다
    public class PartLineup
    {
        private readonly List<PartBody> parts = new List<PartBody>();
        public IReadOnlyList<PartBody> All => parts;   // 판자를 뺀 기물의 몸
        public float FrontSide { get; set; } = -1f;    // 상대가 있는 쪽 (왼쪽 -1, 오른쪽 1)

        /// <summary>조립이 바뀌면 기물을 바꾼다.</summary>
        /// <param name="bodies">놓인 기물들</param>
        public void Set(IReadOnlyList<PartBody> bodies)
        {
            parts.Clear();
            parts.AddRange(bodies);
        }

        /// <summary>그 기물의 몸을 찾는다.</summary>
        /// <param name="part">기물</param>
        /// <returns>몸, 없으면 null</returns>
        public PartBody Find(PlacedPart part)
        {
            return parts.Find(body => body.Part == part);
        }

        /// <summary>기준으로 기물 하나를 고른다.</summary>
        /// <param name="pick">고르는 기준</param>
        /// <returns>기물, 없으면 null</returns>
        public PartBody Pick(EPick pick)
        {
            if (pick == EPick.Random) return parts.Count > 0 ? parts[Random.Range(0, parts.Count)] : null;
            PartBody best = null;
            foreach (PartBody body in parts) if (best == null || body.Part.Data.Price > best.Part.Data.Price) best = body;
            return best;
        }
    }
}
