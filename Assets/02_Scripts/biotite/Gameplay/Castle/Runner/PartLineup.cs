using System.Collections.Generic;

namespace CastleSystem
{
    // 성에 놓인 기물의 몸 모음: 조건에 맞는 기물을 찾는다
    public class PartLineup
    {
        private readonly List<PartBody> parts = new List<PartBody>();
        public IReadOnlyList<PartBody> All => parts;   // 기물의 몸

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
    }
}
