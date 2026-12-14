using System.Collections.Generic;

namespace RunSystem
{
    // 판마다 섞은 지역 순서, 지역마다 정해진 거리를 달리면 그 땅의 보스가 나온다
    public class RegionRoute
    {
        private readonly IReadOnlyList<RunnerRegion> regions;
        private readonly float regionLength;   // 지역 하나의 길이 (m), 끝에서 보스
        private readonly List<RunnerRegion> order = new List<RunnerRegion>();
        private readonly System.Random random = new System.Random();
        private int index;

        public RunnerRegion Current => order.Count > 0 ? order[index % order.Count] : null;
        public float BossDistance { get; private set; }   // 지금 지역 보스가 나오는 거리 (m)

        /// <summary>지역 후보와 지역 길이를 받는다.</summary>
        /// <param name="regions">지역 후보</param>
        /// <param name="regionLength">지역 하나의 길이 (m)</param>
        public RegionRoute(IReadOnlyList<RunnerRegion> regions, float regionLength)
        {
            this.regions = regions;
            this.regionLength = regionLength;
        }

        /// <summary>지역을 섞고 첫 지역 보스 거리를 정한다.</summary>
        /// <param name="startDistance">출발 거리 (m)</param>
        public void Begin(float startDistance)
        {
            order.Clear();
            order.AddRange(regions);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            index = 0;
            BossDistance = startDistance + regionLength;
        }

        /// <summary>다음 지역으로 넘기고 그 보스 거리를 정한다.</summary>
        /// <param name="distance">지금 거리 (m)</param>
        public void Advance(float distance)
        {
            index++;
            BossDistance = distance + regionLength;
        }
    }
}
