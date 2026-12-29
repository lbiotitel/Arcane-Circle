using System;
using System.Collections.Generic;
using UnityEngine;
using CastleSystem;
using Random = System.Random;

namespace RunSystem
{
    // 매칭: 저장해 둔 배치 중 그 판에 맞는 상대를 하나 뽑는다
    public class EnemyMatcher
    {
        private readonly IReadOnlyList<CastleSnapshot> castles;
        private readonly Random random = new Random();
        private readonly List<CastleSnapshot> candidates = new List<CastleSnapshot>();
        private CastleSnapshot last;   // 방금 만난 상대, 다른 후보가 있으면 다시 뽑지 않는다

        /// <summary>뽑을 배치 전체를 받는다.</summary>
        /// <param name="castles">저장된 배치</param>
        public EnemyMatcher(IReadOnlyList<CastleSnapshot> castles)
        {
            this.castles = castles;
        }

        /// <summary>상대를 찾아 알린다 (지금은 로컬 배치에서 바로 찾는다).</summary>
        /// <param name="round">판 번호</param>
        /// <param name="found">찾은 배치를 받을 콜백, 배치가 하나도 없으면 null을 준다</param>
        public void Find(int round, Action<CastleSnapshot> found)
        {
            Collect(round);
            if (candidates.Count > 1) candidates.Remove(last);
            last = candidates.Count > 0 ? candidates[random.Next(candidates.Count)] : null;
            found(last);
        }

        /// <summary>판 번호가 가장 가까운 배치들을 후보에 모은다.</summary>
        /// <param name="round">판 번호</param>
        private void Collect(int round)
        {
            candidates.Clear();
            int nearest = int.MaxValue;
            foreach (CastleSnapshot castle in castles)
            {
                int gap = Mathf.Abs(castle.Round - round);
                if (gap > nearest) continue;
                if (gap < nearest) candidates.Clear();
                nearest = gap;
                candidates.Add(castle);
            }
        }
    }
}
